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
using OWLSharp.Entailer;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using OWLSharp.Validator;

namespace OWLSharp.Proposer
{
    /// <summary>
    /// OWLProposalHelper judges the axioms proposed for an ontology, whoever proposes them, before any of them comes in
    /// </summary>
    public static class OWLProposalHelper
    {
        #region Methods
        /// <summary>
        /// Tells which of the given axioms the ontology could take in, judging each one against the ontology as it is and declaring the accepted ones to it only on request
        /// </summary>
        /// <param name="ontology">The ontology that the axioms are proposed for</param>
        /// <param name="axioms">The proposed axioms, whoever proposes them</param>
        /// <param name="reasoner">The reasoner working out what follows from the axioms</param>
        /// <param name="validator">The validator finding the issues that the axioms bring</param>
        /// <param name="reasonerOptions">The options of the reasoner (if null, it runs until it finds nothing new, unless the ontology has SWRL rules)</param>
        /// <param name="acceptValidAxioms">
        /// If true, the accepted axioms are declared to the T-BOX, A-BOX or R-BOX of the ontology that each one belongs to, but none of them if they bring joint issues.
        /// If false (default), the ontology is left untouched
        /// </param>
        /// <remarks>The rules of the reasoner and of the validator decide how deep the check goes: fewer rules find fewer contradictions, so they accept more.</remarks>
        /// <returns>The report sorting the axioms by what they would bring into the ontology</returns>
        /// <exception cref="OWLException"></exception>
        public static async Task<OWLProposalReport> CheckProposalAsync(this OWLOntology ontology, List<OWLAxiom> axioms, OWLReasoner reasoner, OWLValidator validator, OWLReasonerOptions reasonerOptions=null, bool acceptValidAxioms=false)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot check proposal because given '{nameof(ontology)}' parameter is null");
            if (axioms == null)
                throw new OWLException($"Cannot check proposal because given '{nameof(axioms)}' parameter is null");
            if (axioms.Any(axiom => axiom == null))
                throw new OWLException($"Cannot check proposal because given '{nameof(axioms)}' parameter contains a null axiom");
            if (reasoner == null)
                throw new OWLException($"Cannot check proposal because given '{nameof(reasoner)}' parameter is null");
            if (validator == null)
                throw new OWLException($"Cannot check proposal because given '{nameof(validator)}' parameter is null");
            #endregion

            OWLEvents.RaiseInfo($"Launching proposal check on ontology '{ontology.IRI}' for {axioms.Count} axioms...");

            //What follows from the ontology is worked out once, on a copy: every axiom is then judged from here instead of from the bare ontology
            if (reasonerOptions == null)
                reasonerOptions = OWLReasonerOptions.GetClosureOptions(ontology);
            OWLOntology closure = new OWLOntology(ontology);

            //What the reasoner learns of the closed T-Box goes on to the validator and to every attempt after it
            OWLKnowledgeContext closureContext = new OWLKnowledgeContext(closure);
            await reasoner.ApplyToOntologyAsync(closure, reasonerOptions, closureContext);

            //An axiom that already follows adds nothing, while a contradiction of the ontology itself would be blamed on every axiom
            OWLProposalReport proposalReport = new OWLProposalReport();
            OWLEntailmentReport entailmentReport = await new OWLEntailmentChecker(reasoner, validator, new OWLEntailmentQuestion(axioms))
                                                             .ApplyToClosureAsync(closure, closureContext, reasonerOptions);
            if (!entailmentReport.IsOntologyConsistent)
            {
                proposalReport.IsOntologyConsistent = false;
                return proposalReport;
            }
            HashSet<OWLAxiom> unprovenAxioms = new HashSet<OWLAxiom>(entailmentReport.UnprovenAxioms);
            proposalReport.RedundantAxioms.AddRange(axioms.Where(axiom => !unprovenAxioms.Contains(axiom)));

            //No T-Box axiom derives from an assertion, so assertions alone leave a closed T-Box as it is: only the ABox rules have something to say on them
            OWLReasoner aboxReasoner = new OWLReasoner
            {
                Rules = reasoner.Rules.Where(rule => rule.ToString().StartsWith("ABox", StringComparison.Ordinal)).ToList()
            };

            //The issues that the ontology has already are no fault of the axioms: they are looked for with the same depth of reasoning
            //that each axiom will get, so that those lying beyond the cap on the iterations are not blamed on the first one that comes
            HashSet<string> ontologyIssues = new HashSet<string>(StringComparer.Ordinal);
            ontologyIssues.UnionWith((await GetNewIssuesAsync(new List<OWLAxiom>())).Select(issue => issue.ToString()));

            //The other axioms are tried all together first: most proposals bring no issue at all and end here.
            //The assertions come last, so that a search by halves soon meets assertions alone, whose attempts keep the T-Box and cost far less
            List<OWLAxiom> newAxioms = axioms.Where(unprovenAxioms.Contains)
                                             .OrderBy(axiom => axiom is OWLAssertionAxiom)
                                             .ToList();
            if (newAxioms.Count > 0)
            {
                List<OWLIssue> proposalIssues = await GetNewIssuesAsync(newAxioms);
                await SortByIssuesAsync(newAxioms, proposalIssues);

                //Axioms accepted one by one may still contradict each other: when nothing was left out, the first attempt has already told it
                if (proposalReport.AcceptedAxioms.Count == newAxioms.Count)
                    proposalReport.JointIssues = proposalIssues;
                else if (proposalReport.AcceptedAxioms.Count > 1)
                    proposalReport.JointIssues = await GetNewIssuesAsync(proposalReport.AcceptedAxioms);
            }

            //Axioms in conflict with each other would break the ontology if they all came in: which ones to give up is not for the library to choose
            if (acceptValidAxioms && proposalReport.JointIssues.Count == 0)
                proposalReport.AcceptedAxioms.ForEach(ontology.DeclareAxiom);

            OWLEvents.RaiseInfo($"Completed proposal check on ontology '{ontology.IRI}' => {proposalReport.AcceptedAxioms.Count} accepted, {proposalReport.RedundantAxioms.Count} redundant, {proposalReport.QuestionableAxioms.Count} questionable, {proposalReport.RejectedAxioms.Count} rejected axioms");
            return proposalReport;

            #region Utilities
            //Puts each of the given axioms, which together bring the given issues, where the issues that it brings on its own place it in the report
            async Task SortByIssuesAsync(List<OWLAxiom> proposedAxioms, List<OWLIssue> proposedAxiomsIssues)
            {
                //Axioms that bring no issue together bring none on their own, so one attempt is enough for all of them
                if (proposedAxiomsIssues.Count == 0)
                    proposalReport.AcceptedAxioms.AddRange(proposedAxioms);

                //The issues of a single axiom are its own: an error keeps it out, while warnings leave the decision to whoever reads the report
                else if (proposedAxioms.Count == 1)
                {
                    bool hasErrors = proposedAxiomsIssues.Any(issue => issue.Severity == OWLEnums.OWLIssueSeverity.Error);
                    (hasErrors ? proposalReport.RejectedAxioms : proposalReport.QuestionableAxioms).Add(new OWLProposalFinding(proposedAxioms[0], proposedAxiomsIssues));
                }

                //The axioms to blame are searched for by halves, which clears many of the others at each attempt
                else
                {
                    int halfCount = proposedAxioms.Count / 2;
                    foreach (List<OWLAxiom> halfAxioms in new[] { proposedAxioms.GetRange(0, halfCount), proposedAxioms.GetRange(halfCount, proposedAxioms.Count - halfCount) })
                        await SortByIssuesAsync(halfAxioms, await GetNewIssuesAsync(halfAxioms));
                }
            }

            //Gives the issues that the ontology would have with the given axioms and does not have without them
            async Task<List<OWLIssue>> GetNewIssuesAsync(List<OWLAxiom> joiningAxioms)
            {
                //The axioms join the closure on a copy, leaving the closure to the next attempts
                OWLOntology enrichedClosure = new OWLOntology(closure);
                joiningAxioms.ForEach(enrichedClosure.DeclareAxiom);

                //What is known of the T-Box holds as long as it is closed and only assertions come in: a reasoner that does not iterate may leave it open
                bool keepsTBox = reasonerOptions.EnableIterativeReasoning && joiningAxioms.All(axiom => axiom is OWLAssertionAxiom);
                OWLKnowledgeContext enrichedContext = keepsTBox ? closureContext.ForOntology(enrichedClosure) : new OWLKnowledgeContext(enrichedClosure);

                //The validator reads only what is written, while a contradiction may lie in what follows from the axioms, by the SWRL rules of the ontology too
                await (keepsTBox ? aboxReasoner : reasoner).ApplyToOntologyAsync(enrichedClosure, reasonerOptions, enrichedContext);
                OWLValidatorReport validatorReport = await validator.ApplyToOntologyAsync(enrichedClosure, enrichedContext);
                return validatorReport.Issues.Where(issue => !ontologyIssues.Contains(issue.ToString())).ToList();
            }
            #endregion
        }
        #endregion
    }
}