/*
   Copyright 2014-2026 Marco De Salvo
   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at
     http://www.apache.org/licenses/LICENSE-2.0
   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
*/

#if !NET8_0_OR_GREATER
using Dasync.Collections;
#endif
using System;
using OWLSharp.Ontology;
using OWLSharp.Profiler;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OWLSharp.Reasoner
{
    /// <summary>
    /// OWLReasoner is an inference engine that processes an ontology by analyzing its
    /// T-BOX (terminological/schema knowledge about classes and properties),
    /// A-BOX (assertional knowledge about individuals and their relationships), and
    /// R-BOX (rules for additional inference patterns).
    /// The reasoner applies logical deduction to derive implicit knowledge that is entailed
    /// but not explicitly stated, such as inferring class memberships and property relationships
    /// or computing class hierarchies, thereby materializing
    /// the full logical consequences of the ontology's axioms and rules.
    /// </summary>
    public sealed class OWLReasoner
    {
        #region Properties
        /// <summary>
        /// A predefined reasoner including all available OWL2 reasoner rules (TBox + ABox)
        /// </summary>
        public static readonly OWLReasoner Default = new OWLReasoner {
            Rules = Enum.GetValues(typeof(OWLEnums.OWLReasonerRules)).Cast<OWLEnums.OWLReasonerRules>().ToList() };

        /// <summary>
        /// The set of rules to be applied by the reasoner
        /// </summary>
        public List<OWLEnums.OWLReasonerRules> Rules { get; internal set; } = new List<OWLEnums.OWLReasonerRules>();
        #endregion

        #region Methods
        /// <summary>
        /// Adds the given rule to the reasoner
        /// </summary>
        /// <returns>The reasoner itself</returns>
        public OWLReasoner AddRule(OWLEnums.OWLReasonerRules rule)
        {
            Rules.Add(rule);
            return this;
        }

        /// <summary>
        /// Applies the reasoner to the given ontology, using the eventually specified options.<br/><br/>
        /// Execution is organized in two sequential phases:<br/>
        /// 1) <b>TBox phase</b> - runs once, before anything else, applying only the selected TBox-tier rules and
        /// looping internally until no new TBox-tier inference is produced (a real fixpoint, not a capped approximation:
        /// no Reasoner rule derives a T-Box axiom from an A-Box fact, so the TBox tier is acyclic with respect to the
        /// ABox tier and therefore never needs to be revisited once closed).<br/>
        /// 2) <b>ABox phase</b> - runs afterwards, applying only the selected ABox-tier rules (plus any SWRL rules
        /// configured on the ontology) against the ontology whose T-Box is now closed, under the existing iterative/capped
        /// fixpoint logic (see <see cref="OWLReasonerOptions"/>). If <see cref="OWLReasonerOptions.ForceRLFixpointConvergence"/>
        /// is explicitly opted into, see <see cref="DetermineMaxAllowedIterationsAsync"/> for how the ABox-phase cap
        /// is (or isn't) relaxed.<br/><br/>
        /// Every inference of the report is merged into the given ontology.
        /// </summary>
        /// <returns>The report collecting the discovered inferences and the ABox-phase fixpoint iteration metrics</returns>
        public Task<OWLReasonerReport> ApplyToOntologyAsync(OWLOntology ontology, OWLReasonerOptions reasonerOptions=null)
            => ApplyToOntologyAsync(ontology, reasonerOptions, null);

        /// <summary>
        /// Applies the reasoner to the given ontology, starting from what the given context already knows of it (nothing, if null)
        /// </summary>
        internal async Task<OWLReasonerReport> ApplyToOntologyAsync(OWLOntology ontology, OWLReasonerOptions reasonerOptions, OWLKnowledgeContext knowledgeContext)
        {
            if (reasonerOptions == null)
                reasonerOptions = new OWLReasonerOptions();

            // Initialize structures and counters for the two-phase reasoning: T-Box, then A-Box
            List<OWLInference> tboxInferences = new List<OWLInference>();
            uint tboxClosureRounds = 0;
            List<OWLInference> aboxInferences = new List<OWLInference>();
            uint aboxIterationsPerformed = 0;
            bool aboxReachedFixpoint = true;

            #region Execute
            if (ontology != null)
            {
                OWLEvents.RaiseInfo($"Launching two-phase reasoner on ontology '{ontology.IRI}'...");

                // Ensure to deduplicate ontology aspects before proceeding
                await ontology.DeduplicateAsync();

                // What the rules learn about the ontology is kept across rounds and phases: each merge tells the context what changed
                if (knowledgeContext == null)
                    knowledgeContext = new OWLKnowledgeContext(ontology);

                // Deduplicate the rule set
                Rules = Rules.Distinct().ToList();
                // Separate the rule tiers
                List<OWLEnums.OWLReasonerRules> tboxRules = Rules.Where(rule => rule.ToString().StartsWith("TBox", StringComparison.Ordinal)).ToList();
                List<OWLEnums.OWLReasonerRules> aboxRules = Rules.Where(rule => rule.ToString().StartsWith("ABox", StringComparison.Ordinal)).ToList();

                #region TBox phase
                if (tboxRules.Count > 0)
                {
                    OWLEvents.RaiseInfo("Launching TBox phase (T-Box closure)...");

                    // Run the rounds of T-Box closure reasoning: the first one always happens and the
                    // following ones only if iterative reasoning is enabled and the previous round found something new.
                    // Every round merges its inferences into the ontology, so the next round sees them and the
                    // ontology holds every T-Box inference of the report even when the loop stops after one round
                    List<OWLInference> roundInferences;
                    do
                    {
                        roundInferences = await ExecuteRulesAsync(ontology, knowledgeContext, tboxRules, includeSWRLRules: false);
                        tboxClosureRounds++;
                        tboxInferences.AddRange(roundInferences);
                        MergeInferences(ontology, knowledgeContext, roundInferences);
                    }
                    while (reasonerOptions.EnableIterativeReasoning && roundInferences.Count > 0);

                    OWLEvents.RaiseInfo($"Completed TBox phase in {tboxClosureRounds} round(s) => {tboxInferences.Count} inferences");
                }
                #endregion

                #region ABox phase
                if (aboxRules.Count > 0 || ontology.Rules.Count > 0)
                {
                    OWLEvents.RaiseInfo("Launching ABox phase (assertion/individual-level propagation and SWRL rules)...");

                    // Adjust options for customizing the ABox phase on the given preferences
                    OWLReasonerOptions aboxPhaseOptions = new OWLReasonerOptions
                    {
                        EnableIterativeReasoning = reasonerOptions.EnableIterativeReasoning,
                        ForceRLFixpointConvergence = reasonerOptions.ForceRLFixpointConvergence,
                        MaxAllowedIterations = await DetermineMaxAllowedIterationsAsync(ontology, reasonerOptions)
                    };

                    // Run the ABox phase and capture its outcome: the inferences it produced, how many iterations
                    // it actually performed and whether it stopped because it hit a real fixpoint or the cap
                    (List<OWLInference> Inferences, uint IterationsPerformed, bool ReachedFixpoint) aboxResult =
                        await IterateABoxPhaseAsync(ontology, knowledgeContext, aboxPhaseOptions, aboxRules);
                    aboxInferences = aboxResult.Inferences;
                    aboxIterationsPerformed = aboxResult.IterationsPerformed;
                    aboxReachedFixpoint = aboxResult.ReachedFixpoint;

                    OWLEvents.RaiseInfo($"Completed ABox phase in {aboxIterationsPerformed} iteration(s) => {aboxInferences.Count} inferences");
                }
                #endregion

                OWLEvents.RaiseInfo($"Completed two-phase reasoner on ontology '{ontology.IRI}' => {tboxInferences.Count + aboxInferences.Count} total inferences");
            }
            #endregion

            // Collect inferences from the two-phase reasoning: T-Box, then A-Box
            List<OWLInference> allInferences = new List<OWLInference>(tboxInferences.Count + aboxInferences.Count);
            allInferences.AddRange(tboxInferences);
            allInferences.AddRange(aboxInferences);

            // Give the report of the reasoning process
            return new OWLReasonerReport
            {
                Inferences = allInferences,
                IterationsPerformed = aboxIterationsPerformed,
                ReachedFixpoint = aboxReachedFixpoint,
                TBoxClosureRounds = tboxClosureRounds
            };
        }

        /// <summary>
        /// Determines the value of <see cref="OWLReasonerOptions.MaxAllowedIterations"/> that governs the ABox phase,
        /// checking OWL2-RL compliance and relaxing the cap only if the caller opted into <see cref="OWLReasonerOptions.ForceRLFixpointConvergence"/>.<br/>
        /// </summary>
        private static async Task<uint> DetermineMaxAllowedIterationsAsync(OWLOntology ontology, OWLReasonerOptions reasonerOptions)
        {
            // If we are not forced into RL-checking, we must honour the preference for maximum allowed iterations
            if (!reasonerOptions.ForceRLFixpointConvergence)
                return reasonerOptions.MaxAllowedIterations;

            // Otherwise, before effetively pursuing RL-compliance, we can directly honour an explicitly customized limit
            uint defaultMaxAllowedIterations = new OWLReasonerOptions().MaxAllowedIterations;
            if (reasonerOptions.MaxAllowedIterations != defaultMaxAllowedIterations)
                return reasonerOptions.MaxAllowedIterations;

            // At last we have to check for RL-compliance: if we detect this is an OWL2/RL ontology we can unset the limit
            return (await ontology.CheckProfileAsync(OWLEnums.OWLProfiles.RL)).IsCompliant ? uint.MaxValue : defaultMaxAllowedIterations;
        }

        /// <summary>
        /// Executes a single ABox-tier (+ SWRL) reasoning iteration, merges its inferences into the ontology and,
        /// if iterative reasoning is enabled and new knowledge was found, recurses until fixpoint or <see cref="OWLReasonerOptions.MaxAllowedIterations"/> is reached.
        /// </summary>
        private static async Task<(List<OWLInference> Inferences, uint IterationsPerformed, bool ReachedFixpoint)> IterateABoxPhaseAsync(
            OWLOntology ontology, OWLKnowledgeContext knowledgeContext, OWLReasonerOptions reasonerOptions, List<OWLEnums.OWLReasonerRules> aboxRules)
        {
            // Run one ABox-tier (+ SWRL) round against the ontology's current state (T-Box already closed, plus
            // whatever the previous ABox-phase rounds have merged in so far)
            List<OWLInference> inferences = await ExecuteRulesAsync(ontology, knowledgeContext, aboxRules, includeSWRLRules: true);

            OWLEvents.RaiseInfo($"Merging inferences after ABox-phase iteration {reasonerOptions.CurrentIteration}...");

            // Fold this round's inferences into the ontology after every iteration: the next round sees them as regular
            // axioms (e.g. a freshly inferred ClassAssertion becoming usable by another ABox rule) and the ontology
            // holds every inference of the report even when the phase stops at this round
            MergeInferences(ontology, knowledgeContext, inferences);

            //This iteration is the one currently in progress: record it as the (so far) last performed iteration
            uint iterationsPerformed = reasonerOptions.CurrentIteration;
            bool reachedFixpoint;

            // Keep recursing only if: (1) the caller allows iteration at all, (2) this round actually found
            // something new (no point recursing on an empty round) and (3) the cap hasn't been reached yet
            if (reasonerOptions.EnableIterativeReasoning
                 && inferences.Count > 0
                 && reasonerOptions.CurrentIteration < reasonerOptions.MaxAllowedIterations)
            {
                // Advance the iteration counter before recursing into the next round
                reasonerOptions.CurrentIteration++;

                // Recurse into the next round on the merged ontology; the whole chain of recursive calls
                // unwinds back into a single (Inferences, IterationsPerformed, ReachedFixpoint) result once it stops
                (List<OWLInference> Inferences, uint IterationsPerformed, bool ReachedFixpoint) nextIterationResult =
                    await IterateABoxPhaseAsync(ontology, knowledgeContext, reasonerOptions, aboxRules);

                // Accumulate: the final Inferences list carries everything found across every round, not just this one
                inferences.AddRange(nextIterationResult.Inferences);

                //Propagate the deepest iteration's counters: they reflect where the recursion actually stopped
                iterationsPerformed = nextIterationResult.IterationsPerformed;
                reachedFixpoint = nextIterationResult.ReachedFixpoint;
            }
            else
            {
                //The loop stops here: either iterative reasoning is disabled, this iteration found nothing new
                //(genuine fixpoint), or the iteration cap was hit while inferences were still being produced
                reachedFixpoint = inferences.Count == 0;
            }

            return (inferences, iterationsPerformed, reachedFixpoint);
        }

        /// <summary>
        /// Executes a single round of the given OWL2 reasoner rules (a subset of either tier) against the ontology in
        /// its current state, optionally alongside the ontology's SWRL rules and returns the deduplicated inferences
        /// discovered in that round (i.e. inferences not already asserted as axioms in the ontology). This is the unit
        /// of work shared by both the TBox phase's internal fixpoint loop and the ABox phase's iterative core: neither
        /// mutates the ontology itself here (that is the caller's responsibility, via <see cref="MergeInferences"/>),
        /// so this method is safe to call repeatedly without side effects beyond reading the ontology's current axioms.
        /// </summary>
        private static async Task<List<OWLInference>> ExecuteRulesAsync(OWLOntology ontology, OWLKnowledgeContext knowledgeContext, List<OWLEnums.OWLReasonerRules> owl2Rules, bool includeSWRLRules)
        {
            List<OWLInference> inferences = new List<OWLInference>();

            #region Init registry & context
            // Initialize structures and counters for this round of reasoning (which may include SWRL)
            int swrlRuleCount = includeSWRLRules ? ontology.Rules.Count : 0;
            Dictionary<string, List<OWLInference>> inferenceRegistry = new Dictionary<string, List<OWLInference>>(owl2Rules.Count + swrlRuleCount);
            owl2Rules.ForEach(owl2Rule => inferenceRegistry.Add(owl2Rule.ToString(), null));
            if (includeSWRLRules)
                ontology.Rules.ForEach(swrlRule => inferenceRegistry.Add(swrlRule.ToString(), null));

            // Initialize axioms XML (required for inference deduplication)
            Task<HashSet<string>> clsAsnAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetAssertionAxiomsOfType<OWLClassAssertion>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> dtPropAsnAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetAssertionAxiomsOfType<OWLDataPropertyAssertion>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> opPropAsnAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetAssertionAxiomsOfType<OWLObjectPropertyAssertion>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> sameIdvsAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetAssertionAxiomsOfType<OWLSameIndividual>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> diffIdvsAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetAssertionAxiomsOfType<OWLDifferentIndividuals>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> dsjClsAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetClassAxiomsOfType<OWLDisjointClasses>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> eqvClsAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetClassAxiomsOfType<OWLEquivalentClasses>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> subClsAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetClassAxiomsOfType<OWLSubClassOf>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> dsjDtPropAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetDataPropertyAxiomsOfType<OWLDisjointDataProperties>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> eqvDtPropAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetDataPropertyAxiomsOfType<OWLEquivalentDataProperties>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> subDtPropAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetDataPropertyAxiomsOfType<OWLSubDataPropertyOf>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> dsjOpPropAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetObjectPropertyAxiomsOfType<OWLDisjointObjectProperties>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> eqvOpPropAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetObjectPropertyAxiomsOfType<OWLEquivalentObjectProperties>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> subOpPropAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetObjectPropertyAxiomsOfType<OWLSubObjectPropertyOf>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> invOpPropAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetObjectPropertyAxiomsOfType<OWLInverseObjectProperties>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> opDomainAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetObjectPropertyAxiomsOfType<OWLObjectPropertyDomain>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> opRangeAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetObjectPropertyAxiomsOfType<OWLObjectPropertyRange>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> dtDomainAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetDataPropertyAxiomsOfType<OWLDataPropertyDomain>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> dtRangeAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetDataPropertyAxiomsOfType<OWLDataPropertyRange>().Select(asn => asn.GetXML())));
            Task<HashSet<string>> annAsnAxiomsTask = Task.Run(() => new HashSet<string>(ontology.GetAnnotationAxiomsOfType<OWLAnnotationAssertion>().Select(asn => asn.GetXML())));
            #endregion

            #region Process rules
            // Execute OWL2 reasoner rules (only the ones belonging to the tier/subset selected for this round)
            Parallel.ForEach(owl2Rules, rule =>
            {
                string ruleString = rule.ToString();
                OWLEvents.RaiseInfo($"Launching OWL2 rule {ruleString}...");

                switch (rule)
                {
                    // TBox tier (T-Box -> T-Box)
                    case OWLEnums.OWLReasonerRules.TBoxClassEntailment:
                        inferenceRegistry[OWLTBoxClassEntailment.rulename] = OWLTBoxClassEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.TBoxDisjointClassesEntailment:
                        inferenceRegistry[OWLTBoxDisjointClassesEntailment.rulename] = OWLTBoxDisjointClassesEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.TBoxDisjointDataPropertiesEntailment:
                        inferenceRegistry[OWLTBoxDisjointDataPropertiesEntailment.rulename] = OWLTBoxDisjointDataPropertiesEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.TBoxDisjointObjectPropertiesEntailment:
                        inferenceRegistry[OWLTBoxDisjointObjectPropertiesEntailment.rulename] = OWLTBoxDisjointObjectPropertiesEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.TBoxEquivalentClassesEntailment:
                        inferenceRegistry[OWLTBoxEquivalentClassesEntailment.rulename] = OWLTBoxEquivalentClassesEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.TBoxEquivalentDataPropertiesEntailment:
                        inferenceRegistry[OWLTBoxEquivalentDataPropertiesEntailment.rulename] = OWLTBoxEquivalentDataPropertiesEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.TBoxEquivalentObjectPropertiesEntailment:
                        inferenceRegistry[OWLTBoxEquivalentObjectPropertiesEntailment.rulename] = OWLTBoxEquivalentObjectPropertiesEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.TBoxHasValueEntailment:
                        inferenceRegistry[OWLTBoxHasValueEntailment.rulename] = OWLTBoxHasValueEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.TBoxObjectAllValuesFromEntailment:
                        inferenceRegistry[OWLTBoxObjectAllValuesFromEntailment.rulename] = OWLTBoxObjectAllValuesFromEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.TBoxObjectPropertyEntailment:
                        inferenceRegistry[OWLTBoxObjectPropertyEntailment.rulename] = OWLTBoxObjectPropertyEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.TBoxObjectSomeValuesFromEntailment:
                        inferenceRegistry[OWLTBoxObjectSomeValuesFromEntailment.rulename] = OWLTBoxObjectSomeValuesFromEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.TBoxObjectUnionOfEntailment:
                        inferenceRegistry[OWLTBoxObjectUnionOfEntailment.rulename] = OWLTBoxObjectUnionOfEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.TBoxPropertyDomainEntailment:
                        inferenceRegistry[OWLTBoxPropertyDomainEntailment.rulename] = OWLTBoxPropertyDomainEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.TBoxPropertyRangeEntailment:
                        inferenceRegistry[OWLTBoxPropertyRangeEntailment.rulename] = OWLTBoxPropertyRangeEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.TBoxDataPropertyEntailment:
                        inferenceRegistry[OWLTBoxDataPropertyEntailment.rulename] = OWLTBoxDataPropertyEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.TBoxSubClassOfEntailment:
                        inferenceRegistry[OWLTBoxSubClassOfEntailment.rulename] = OWLTBoxSubClassOfEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.TBoxSubDataPropertyOfEntailment:
                        inferenceRegistry[OWLTBoxSubDataPropertyOfEntailment.rulename] = OWLTBoxSubDataPropertyOfEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.TBoxSubObjectPropertyOfEntailment:
                        inferenceRegistry[OWLTBoxSubObjectPropertyOfEntailment.rulename] = OWLTBoxSubObjectPropertyOfEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;

                    // ABox tier (assertion/individual-level propagation)
                    case OWLEnums.OWLReasonerRules.ABoxClassAssertionEntailment:
                        inferenceRegistry[OWLABoxClassAssertionEntailment.rulename] = OWLABoxClassAssertionEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxDataPropertyDomainEntailment:
                        inferenceRegistry[OWLABoxDataPropertyDomainEntailment.rulename] = OWLABoxDataPropertyDomainEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxDifferentIndividualsEntailment:
                        inferenceRegistry[OWLABoxDifferentIndividualsEntailment.rulename] = OWLABoxDifferentIndividualsEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxEquivalentDataPropertiesEntailment:
                        inferenceRegistry[OWLABoxEquivalentDataPropertiesEntailment.rulename] = OWLABoxEquivalentDataPropertiesEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxEquivalentObjectPropertiesEntailment:
                        inferenceRegistry[OWLABoxEquivalentObjectPropertiesEntailment.rulename] = OWLABoxEquivalentObjectPropertiesEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxFunctionalObjectPropertyEntailment:
                        inferenceRegistry[OWLABoxFunctionalObjectPropertyEntailment.rulename] = OWLABoxFunctionalObjectPropertyEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxHasKeyEntailment:
                        inferenceRegistry[OWLABoxHasKeyEntailment.rulename] = OWLABoxHasKeyEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxHasSelfEntailment:
                        inferenceRegistry[OWLABoxHasSelfEntailment.rulename] = OWLABoxHasSelfEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxHasValueEntailment:
                        inferenceRegistry[OWLABoxHasValueEntailment.rulename] = OWLABoxHasValueEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxInverseFunctionalObjectPropertyEntailment:
                        inferenceRegistry[OWLABoxInverseFunctionalObjectPropertyEntailment.rulename] = OWLABoxInverseFunctionalObjectPropertyEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxInverseObjectPropertiesEntailment:
                        inferenceRegistry[OWLABoxInverseObjectPropertiesEntailment.rulename] = OWLABoxInverseObjectPropertiesEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxMinCardinalityEntailment:
                        inferenceRegistry[OWLABoxMinCardinalityEntailment.rulename] = OWLABoxMinCardinalityEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxObjectAllValuesFromEntailment:
                        inferenceRegistry[OWLABoxObjectAllValuesFromEntailment.rulename] = OWLABoxObjectAllValuesFromEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxObjectMaxCardinalityEntailment:
                        inferenceRegistry[OWLABoxObjectMaxCardinalityEntailment.rulename] = OWLABoxObjectMaxCardinalityEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxObjectOneOfEntailment:
                        inferenceRegistry[OWLABoxObjectOneOfEntailment.rulename] = OWLABoxObjectOneOfEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxObjectPropertyChainEntailment:
                        inferenceRegistry[OWLABoxObjectPropertyChainEntailment.rulename] = OWLABoxObjectPropertyChainEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxObjectPropertyDomainEntailment:
                        inferenceRegistry[OWLABoxObjectPropertyDomainEntailment.rulename] = OWLABoxObjectPropertyDomainEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxObjectPropertyRangeEntailment:
                        inferenceRegistry[OWLABoxObjectPropertyRangeEntailment.rulename] = OWLABoxObjectPropertyRangeEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxObjectSomeValuesFromEntailment:
                        inferenceRegistry[OWLABoxObjectSomeValuesFromEntailment.rulename] = OWLABoxObjectSomeValuesFromEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxReflexiveObjectPropertyEntailment:
                        inferenceRegistry[OWLABoxReflexiveObjectPropertyEntailment.rulename] = OWLABoxReflexiveObjectPropertyEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxSameIndividualEntailment:
                        inferenceRegistry[OWLABoxSameIndividualEntailment.rulename] = OWLABoxSameIndividualEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxSubDataPropertyOfEntailment:
                        inferenceRegistry[OWLABoxSubDataPropertyOfEntailment.rulename] = OWLABoxSubDataPropertyOfEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxSubObjectPropertyOfEntailment:
                        inferenceRegistry[OWLABoxSubObjectPropertyOfEntailment.rulename] = OWLABoxSubObjectPropertyOfEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxSymmetricObjectPropertyEntailment:
                        inferenceRegistry[OWLABoxSymmetricObjectPropertyEntailment.rulename] = OWLABoxSymmetricObjectPropertyEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                    case OWLEnums.OWLReasonerRules.ABoxTransitiveObjectPropertyEntailment:
                        inferenceRegistry[OWLABoxTransitiveObjectPropertyEntailment.rulename] = OWLABoxTransitiveObjectPropertyEntailment.ExecuteRule(ontology, knowledgeContext.ForRule());
                        break;
                }

                OWLEvents.RaiseInfo($"Completed OWL2 rule {ruleString} => {inferenceRegistry[ruleString].Count} candidate inferences");
            });

            // Execute SWRL reasoner rules (only when this round is an ABox-phase round: SWRL reasons over individuals,
            // so it is always ABox-tier and must never run as part of the TBox phase's closure loop)
            if (includeSWRLRules)
            {
#if !NET8_0_OR_GREATER
                await ontology.Rules.ParallelForEachAsync(async (swrlRule, _) =>
#else
                await Parallel.ForEachAsync(ontology.Rules, async (swrlRule, _) =>
#endif
                {
                    string swrlRuleString = swrlRule.ToString();
                    OWLEvents.RaiseInfo($"Launching SWRL rule {swrlRuleString}...");

                    inferenceRegistry[swrlRuleString] = await swrlRule.ApplyToOntologyAsync(ontology);

                    OWLEvents.RaiseInfo($"Completed SWRL rule {swrlRuleString} => {inferenceRegistry[swrlRuleString].Count} candidate inferences");
                });
            }
            #endregion

            #region Deduplicate & finalize inferences
            // Deduplicate inferences (in order to not state already known knowledge)
            await Task.WhenAll(clsAsnAxiomsTask, dtPropAsnAxiomsTask, opPropAsnAxiomsTask, sameIdvsAxiomsTask, diffIdvsAxiomsTask, dsjClsAxiomsTask, eqvClsAxiomsTask, subClsAxiomsTask,
                dsjDtPropAxiomsTask, eqvDtPropAxiomsTask, subDtPropAxiomsTask, dsjOpPropAxiomsTask, eqvOpPropAxiomsTask, subOpPropAxiomsTask, invOpPropAxiomsTask, opDomainAxiomsTask, opRangeAxiomsTask,
                dtDomainAxiomsTask, dtRangeAxiomsTask, annAsnAxiomsTask);
            foreach (KeyValuePair<string, List<OWLInference>> inferenceRegistryEntry in inferenceRegistry.Where(ir => ir.Value?.Count > 0))
                inferenceRegistryEntry.Value.RemoveAll(inf =>
                {
                    switch (inf.Axiom.GetType().Name)
                    {
                        case nameof(OWLClassAssertion):
                            return clsAsnAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLDataPropertyAssertion):
                            return dtPropAsnAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLObjectPropertyAssertion):
                            return opPropAsnAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLSameIndividual):
                            return sameIdvsAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLDifferentIndividuals):
                            return diffIdvsAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLDisjointClasses):
                            return dsjClsAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLEquivalentClasses):
                            return eqvClsAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLSubClassOf):
                            return subClsAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLDisjointDataProperties):
                            return dsjDtPropAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLEquivalentDataProperties):
                            return eqvDtPropAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLSubDataPropertyOf):
                            return subDtPropAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLDisjointObjectProperties):
                            return dsjOpPropAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLEquivalentObjectProperties):
                            return eqvOpPropAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLSubObjectPropertyOf):
                            return subOpPropAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLInverseObjectProperties):
                            return invOpPropAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLObjectPropertyDomain):
                            return opDomainAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLObjectPropertyRange):
                            return opRangeAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLDataPropertyDomain):
                            return dtDomainAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLDataPropertyRange):
                            return dtRangeAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        case nameof(OWLAnnotationAssertion):
                            return annAsnAxiomsTask.Result.Contains(inf.Axiom.GetXML());
                        // Not explicitly handled inference type: just keep it
                        default: return false;
                    }
                });

            // Collect inferences
            IEnumerable<OWLInference> emptyInferenceSet = Enumerable.Empty<OWLInference>();
            inferences.AddRange(inferenceRegistry.SelectMany(ir => ir.Value ?? emptyInferenceSet).Distinct());
            #endregion

            return inferences;
        }

        /// <summary>
        /// Merges the given round's inferences back into the ontology's axiom lists, so that the next round reasons over the enriched ontology
        /// </summary>
        private static void MergeInferences(OWLOntology ontology, OWLKnowledgeContext knowledgeContext, List<OWLInference> inferences)
        {
            // The knowledge context keeps its T-Box views unless a T-Box axiom comes in, which only the TBox phase derives
            bool tboxChanged = inferences.Any(inf => !(inf.Axiom is OWLAssertionAxiom));

            // Each inference joins the list of its family as it is: the round already dropped what the ontology states
            // and what more than one rule found, so no copy comes in
            foreach (IGrouping<Type,OWLInference> inferenceGroupType in inferences.GroupBy(inf => inf.Axiom.GetType()))
            {
                switch (inferenceGroupType.Key.BaseType?.Name)
                {
                    case nameof(OWLAssertionAxiom):
                        ontology.AssertionAxioms.AddRange(inferenceGroupType.Select(g => (OWLAssertionAxiom)g.Axiom));
                        break;
                    case nameof(OWLClassAxiom):
                        ontology.ClassAxioms.AddRange(inferenceGroupType.Select(g => (OWLClassAxiom)g.Axiom));
                        break;
                    case nameof(OWLDataPropertyAxiom):
                        ontology.DataPropertyAxioms.AddRange(inferenceGroupType.Select(g => (OWLDataPropertyAxiom)g.Axiom));
                        break;
                    case nameof(OWLObjectPropertyAxiom):
                        ontology.ObjectPropertyAxioms.AddRange(inferenceGroupType.Select(g => (OWLObjectPropertyAxiom)g.Axiom));
                        break;
                    case nameof(OWLAnnotationAxiom):
                        ontology.AnnotationAxioms.AddRange(inferenceGroupType.Select(g => (OWLAnnotationAxiom)g.Axiom));
                        break;
                }
            }

            // The merged axioms change what the rules of the next round would learn: the context forgets what they make stale
            knowledgeContext.Refresh(tboxChanged);
        }
        #endregion
    }

    /// <summary>
    /// OWLReasonerOptions permits fine-tuning of the behavior of an OWLReasoner.<br/>
    /// Default configuration enables iterative reasoning with 3 maximum allowed iterations.
    /// </summary>
    public sealed class OWLReasonerOptions
    {
        #region Properties
        /// <summary>
        /// Enables the reasoner to iterate until no new inferences are discovered, or until the maximum number of iterations has been reached (default: true).<br/>
        /// Acts as a global switch for BOTH phases: when disabled, the TBox phase also stops after a single round
        /// (rather than looping to its own internal fixpoint), mirroring the pre-two-phase-refactor "single pass" behavior.
        /// </summary>
        public bool EnableIterativeReasoning { get; set; } = true;

        /// <summary>
        /// Allows the reasoner's ABox phase to execute at most this number of iterations (default: 3).<br/>
        /// This cap never applies to the TBox phase, which always closes to a real fixpoint by construction.
        /// </summary>
        public uint MaxAllowedIterations { get; set; } = 3;

        /// <summary>
        /// Opt-in switch (default: <b>false</b>): asks the reasoner to verify OWL2-RL compliance
        /// (<see cref="OWLProfiler.CheckProfileAsync"/>) and, only if compliant and <see cref="MaxAllowedIterations"/>
        /// was left at its default, run the ABox phase uncapped to its real fixpoint (RL/RDF closure is theoretically
        /// guaranteed to terminate in a finite number of rounds). Disabled by default: the compliance check has a
        /// real cost and no ontology should be assumed RL for a caller who didn't ask.<br/>
        /// If the ontology turns out not RL-compliant, or <see cref="MaxAllowedIterations"/> was customized, the
        /// configured cap applies as-is and there is no guarantee that the reported fixpoint is the real one.
        /// </summary>
        public bool ForceRLFixpointConvergence { get; set; }

        /// <summary>
        /// Indicates the number of the current ABox-phase iteration (default: 1)
        /// </summary>
        internal uint CurrentIteration { get; set; } = 1;
        #endregion

        #region Methods
        /// <summary>
        /// Gets the options under which the reasoner finds everything that follows from the given ontology, as far as this always comes to an end
        /// </summary>
        internal static OWLReasonerOptions GetClosureOptions(OWLOntology ontology)
            //The rules of OWL 2 always come to an end, while SWRL built-ins may compute new literals forever and keep the cap
            => ontology.Rules.Count > 0 ? new OWLReasonerOptions() : new OWLReasonerOptions { MaxAllowedIterations = uint.MaxValue };
        #endregion
    }
}