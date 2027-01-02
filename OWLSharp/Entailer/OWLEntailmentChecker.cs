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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using OWLSharp.Validator;

namespace OWLSharp.Entailer
{
    /// <summary>
    /// OWLEntailmentChecker tells whether the axioms of a question follow from an ontology, by looking for a contradiction between the ontology and their negation.
    /// </summary>
    /// <remarks>The rules of the reasoner and of the validator decide how much it can prove: fewer rules prove less, never something false.</remarks>
    public sealed class OWLEntailmentChecker
    {
        #region Properties
        /// <summary>
        /// The reasoner working out what follows from the ontology and from each negation
        /// </summary>
        public OWLReasoner Reasoner { get; }

        /// <summary>
        /// The validator finding the contradictions
        /// </summary>
        public OWLValidator Validator { get; }

        /// <summary>
        /// The question to be answered
        /// </summary>
        public OWLEntailmentQuestion Question { get; }
        #endregion

        #region Fields
        //The errors of the validator on the restrictions of OWL 2 DL about simple properties and regular chains: they concern how an ontology
        //is written and leave it satisfiable, so counting them as contradictions would make the ontology entail everything
        private static readonly HashSet<string> structuralErrorSuggestions = new HashSet<string>(StringComparer.Ordinal)
        {
            OWLAsymmetricObjectPropertyAnalysis.rulesugg4,
            OWLDisjointObjectPropertiesAnalysis.rulesugg3,
            OWLFunctionalObjectPropertyAnalysis.rulesugg2,
            OWLInverseFunctionalObjectPropertyAnalysis.rulesugg2,
            OWLIrreflexiveObjectPropertyAnalysis.rulesugg3,
            OWLObjectPropertyChainAnalysis.rulesugg,
            OWLObjectPropertyChainAnalysis.rulesugg2,
            OWLSubClassOfAnalysis.rulesugg5
        };
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a checker answering the given question with the given reasoner and validator
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLEntailmentChecker(OWLReasoner reasoner, OWLValidator validator, OWLEntailmentQuestion question)
        {
            Reasoner = reasoner ?? throw new OWLException($"Cannot create OWLEntailmentChecker because given '{nameof(reasoner)}' parameter is null");
            Validator = validator ?? throw new OWLException($"Cannot create OWLEntailmentChecker because given '{nameof(validator)}' parameter is null");
            Question = question ?? throw new OWLException($"Cannot create OWLEntailmentChecker because given '{nameof(question)}' parameter is null");
        }
        #endregion

        #region Methods
        /// <summary>
        /// Answers the question about the given ontology, which is left as it is
        /// </summary>
        /// <returns>The report telling whether the axioms of the question follow from the ontology and which ones could not be proven</returns>
        /// <exception cref="OWLException"></exception>
        public async Task<OWLEntailmentReport> ApplyToOntologyAsync(OWLOntology ontology, OWLReasonerOptions reasonerOptions=null)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot check entailment because given '{nameof(ontology)}' parameter is null");
            #endregion

            OWLEvents.RaiseInfo($"Launching entailment checker on ontology '{ontology.IRI}' for {Question.Axioms.Count} axioms...");

            //The inferences go to a copy: a question must not change what it is asked about
            OWLOntology closure = new OWLOntology(ontology);

            //A fact left out by the cap on the iterations would be missing from every proof, so without options of the caller the closure is complete
            if (reasonerOptions == null)
                reasonerOptions = OWLReasonerOptions.GetClosureOptions(ontology);

            //Once the reasoner has closed the T-Box, it never changes: what is learned of it serves the validation of the closure and every proof after it
            OWLKnowledgeContext closureContext = new OWLKnowledgeContext(closure);
            await Reasoner.ApplyToOntologyAsync(closure, reasonerOptions, closureContext);
            return await ApplyToClosureAsync(closure, closureContext, reasonerOptions);
        }

        /// <summary>
        /// Answers the question about the ontology whose closure is given, already worked out by the reasoner and known by the given context
        /// </summary>
        internal async Task<OWLEntailmentReport> ApplyToClosureAsync(OWLOntology closure, OWLKnowledgeContext closureContext, OWLReasonerOptions reasonerOptions)
        {
            OWLEntailmentReport report = new OWLEntailmentReport();

            //A contradiction of the ontology itself makes every axiom follow, which says nothing about the question: the report tells it apart
            if (await HasContradictionAsync(closure, closureContext))
            {
                OWLEvents.RaiseWarning($"Ontology '{closure.IRI}' is inconsistent, so it entails every axiom");
                report.IsOntologyConsistent = false;
                return report;
            }

            //A negation is made of assertions, from which no T-Box axiom derives: the closed T-Box is not worked out again
            OWLReasoner refutationReasoner = new OWLReasoner
            {
                Rules = Reasoner.Rules.Where(rule => rule.ToString().StartsWith("ABox", StringComparison.Ordinal)).ToList()
            };

            //The assertions are read by individual, so that each proof takes from the ontology only those that its negation can reach
            Dictionary<long, List<OWLAssertionAxiom>> closureAssertions = new Dictionary<long, List<OWLAssertionAxiom>>();
            foreach (OWLAssertionAxiom closureAssertion in closure.AssertionAxioms)
                foreach (long idvExprID in GetIndividualIDs(closureAssertion))
                {
                    //An individual gets its list at the first assertion naming it
                    if (!closureAssertions.TryGetValue(idvExprID, out List<OWLAssertionAxiom> idvAssertions))
                    {
                        idvAssertions = new List<OWLAssertionAxiom>();
                        closureAssertions.Add(idvExprID, idvAssertions);
                    }
                    idvAssertions.Add(closureAssertion);
                }

            //The individuals written inside class expressions may be reached by any other one, through a value restriction or an enumeration
            List<long> nominalIDs = closureContext.GetClassExpressionsOfType<OWLObjectHasValue>().Select(objHasValue => objHasValue.IndividualExpression)
                                                  .Concat(closureContext.GetClassExpressionsOfType<OWLObjectOneOf>().SelectMany(objOneOf => objOneOf.IndividualExpressions))
                                                  .Select(idvExpr => idvExpr.GetIRI().PatternMemberID).Distinct().ToList();

            //Each goal is proven on its own, so that the report names the axioms of those that are not
            foreach (OWLEntailmentGoal goal in new OWLEntailmentTranslator(closureContext).GetGoals(Question))
            {
                //The goal follows when the ontology contradicts all of its negations: the first one it can live with settles it
                bool isProven = !goal.IsBeyondRefutation;
                for (int refutationIndex = 0; isProven && refutationIndex < goal.Refutations.Count; refutationIndex++)
                    isProven = await IsContradictedAsync(goal.Refutations[refutationIndex]);
                if (!isProven)
                    report.UnprovenAxioms.AddRange(goal.Axioms);
            }

            OWLEvents.RaiseInfo($"Completed entailment checker on ontology '{closure.IRI}' => {report.UnprovenAxioms.Count} unproven axioms");
            return report;

            #region Utilities
            //Tells whether the ontology cannot hold together with the given negation
            async Task<bool> IsContradictedAsync(OWLEntailmentRefutation refutation)
            {
                //The negation joins the closure on a copy, leaving the closure to the next negations
                OWLOntology refutedOntology = new OWLOntology(closure) { AssertionAxioms = GetReachableAssertions(refutation) };
                refutedOntology.AssertionAxioms.AddRange(refutation.Assertions);
                for (int fillerRound = 0; ; fillerRound++)
                {
                    //SWRL rules and keys bind only the individuals that the ontology names, while a fresh one may be any element of the domain:
                    //letting them fire on it would prove what does not follow. The closure already holds what they say of the named ones
                    if (refutation.HasFreshIndividuals)
                    {
                        refutedOntology.Rules.Clear();
                        if (!refutation.HasNamedFreshIndividuals)
                            refutedOntology.KeyAxioms.Clear();
                    }

                    //The contradiction may need some reasoning to come out, as when the negation makes a class assertion follow
                    OWLKnowledgeContext refutationContext = closureContext.ForOntology(refutedOntology);
                    await refutationReasoner.ApplyToOntologyAsync(refutedOntology, reasonerOptions, refutationContext);
                    if (HasDeniedMember(refutation, refutationContext) || await HasContradictionAsync(refutedOntology, refutationContext))
                        return true;

                    //The fillers that the restrictions require bring out the contradictions lying beyond the individuals of the negation
                    if (fillerRound == refutation.FillerRounds || !refutation.AddFillers(refutedOntology))
                        return false;

                    //The new fillers have no name in any model, even where the individuals of the negation had one
                    refutation.HasNamedFreshIndividuals = false;
                }
            }

            //Gives the assertions of the closure on the individuals connected to those of the given negation: the closure has no contradiction
            //of its own and what it says of unconnected individuals cannot take part in one, so leaving it out loses no proof
            List<OWLAssertionAxiom> GetReachableAssertions(OWLEntailmentRefutation refutation)
            {
                //SWRL rules and keys on literals connect individuals that no assertion relates: with them every assertion counts
                if (closure.Rules.Count > 0 || closure.KeyAxioms.Any(keyAxiom => keyAxiom.DataProperties?.Count > 0))
                    return closure.AssertionAxioms.ToList();

                //The walk starts from the individuals that the negation names and from those that the ontology lets any individual reach
                Stack<long> pendingIdvIDs = new Stack<long>(refutation.Assertions.SelectMany(GetIndividualIDs).Concat(nominalIDs));
                HashSet<long> reachedIdvIDs = new HashSet<long>();
                HashSet<OWLAssertionAxiom> reachedAssertions = new HashSet<OWLAssertionAxiom>();
                while (pendingIdvIDs.Count > 0)
                {
                    //A fresh individual has no assertion in the closure, while one met before has already given its own
                    long idvExprID = pendingIdvIDs.Pop();
                    if (!reachedIdvIDs.Add(idvExprID) || !closureAssertions.TryGetValue(idvExprID, out List<OWLAssertionAxiom> idvAssertions))
                        continue;

                    //Each assertion leads to the other individuals it names
                    foreach (OWLAssertionAxiom idvAssertion in idvAssertions)
                        if (reachedAssertions.Add(idvAssertion))
                            foreach (long relatedIdvID in GetIndividualIDs(idvAssertion))
                                pendingIdvIDs.Push(relatedIdvID);
                }
                return reachedAssertions.ToList();
            }

            //Gives the identities of the individuals that the given assertion names, at its top or inside its class expression
            List<long> GetIndividualIDs(OWLAssertionAxiom assertion)
            {
                List<long> idvExprIDs = new List<long>();
                Stack<OWLExpression> pendingExpressions = new Stack<OWLExpression>();
                assertion.PushNestedExpressions(pendingExpressions);
                while (pendingExpressions.Count > 0)
                {
                    //An unqualified cardinality leaves an empty place where its filler class would be
                    OWLExpression pendingExpression = pendingExpressions.Pop();
                    if (pendingExpression is OWLIndividualExpression)
                        idvExprIDs.Add(pendingExpression.GetIRI().PatternMemberID);
                    pendingExpression?.PushNestedExpressions(pendingExpressions);
                }
                return idvExprIDs;
            }

            //Tells whether the validator finds a contradiction in the given ontology
            async Task<bool> HasContradictionAsync(OWLOntology reasonedOntology, OWLKnowledgeContext reasonedContext)
                => (await Validator.ApplyToOntologyAsync(reasonedOntology, reasonedContext)).Issues.Any(issue => issue.Severity == OWLEnums.OWLIssueSeverity.Error
                                                                                                 && !structuralErrorSuggestions.Contains(issue.Suggestion));

            //Tells whether an individual of the negation is denied a class expression that it satisfies: the validator sees only the memberships
            //written as assertions, while the reasoner does not write those of every expression that a question can bring in
            bool HasDeniedMember(OWLEntailmentRefutation refutation, OWLKnowledgeContext reasonedContext)
            {
                //The memberships under observation are those of the individuals that the negation talks about
                List<OWLClassAssertion> observedClsAsns = reasonedContext.ClassAssertions
                                                                         .Where(clsAsn => refutation.Individuals.Contains(clsAsn.IndividualExpression.GetIRI().ToString())).ToList();
                HashSet<string> observedMemberships = new HashSet<string>(observedClsAsns.Select(clsAsn => $"{clsAsn.IndividualExpression.GetIRI()} {clsAsn.ClassExpression.GetXML()}"), StringComparer.Ordinal);

                //One expression may be denied to every individual of the ontology, so its members are worked out once for all of them
                OWLKnowledgeContext deniedContext = reasonedContext.ForRule();
                Dictionary<string, HashSet<long>> deniedMembers = new Dictionary<string, HashSet<long>>(StringComparer.Ordinal);
                foreach (OWLClassAssertion clsAsn in observedClsAsns)
                {
                    //Only a complement denies a membership
                    if (!(clsAsn.ClassExpression is OWLObjectComplementOf objComplementOf))
                        continue;

                    //The same expression may be asserted through a copy of its own, recognized by its structure
                    OWLClassExpression deniedClsExpr = objComplementOf.ClassExpression;
                    string deniedClsExprKey = deniedClsExpr.GetXML();
                    if (observedMemberships.Contains($"{clsAsn.IndividualExpression.GetIRI()} {deniedClsExprKey}"))
                        return true;

                    //Otherwise the expression is evaluated on the facts at hand
                    if (!deniedMembers.TryGetValue(deniedClsExprKey, out HashSet<long> deniedMemberIDs))
                    {
                        deniedMemberIDs = new HashSet<long>(reasonedContext.Ontology.GetIndividualsOf(deniedClsExpr, true, deniedContext).Select(idvExpr => idvExpr.GetIRI().PatternMemberID));
                        deniedMembers.Add(deniedClsExprKey, deniedMemberIDs);
                    }
                    if (deniedMemberIDs.Contains(clsAsn.IndividualExpression.GetIRI().PatternMemberID))
                        return true;
                }
                return false;
            }
            #endregion
        }
        #endregion
    }
}