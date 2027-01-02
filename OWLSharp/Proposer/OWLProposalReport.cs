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

using System.Collections.Generic;
using OWLSharp.Ontology;
using OWLSharp.Validator;

namespace OWLSharp.Proposer
{
    /// <summary>
    /// OWLProposalReport tells what would happen to an ontology if each of the axioms proposed for it came in.
    /// </summary>
    public sealed class OWLProposalReport
    {
        #region Properties
        /// <summary>
        /// Indicates that no contradiction was found in the ontology itself, without which no proposed axiom is judged
        /// </summary>
        public bool IsOntologyConsistent { get; internal set; } = true;

        /// <summary>
        /// The axioms that bring no issue into the ontology, each one taken on its own
        /// </summary>
        /// <remarks>No contradiction was found with the ontology, which does not make them true.</remarks>
        public List<OWLAxiom> AcceptedAxioms { get; } = new List<OWLAxiom>();

        /// <summary>
        /// The axioms that already follow from the ontology
        /// </summary>
        public List<OWLAxiom> RedundantAxioms { get; } = new List<OWLAxiom>();

        /// <summary>
        /// The axioms that bring only warnings into the ontology, such as a class that can have no members
        /// </summary>
        public List<OWLProposalFinding> QuestionableAxioms { get; } = new List<OWLProposalFinding>();

        /// <summary>
        /// The axioms that bring at least one error into the ontology
        /// </summary>
        public List<OWLProposalFinding> RejectedAxioms { get; } = new List<OWLProposalFinding>();

        /// <summary>
        /// The issues that the accepted axioms bring into the ontology only when they come in all together
        /// </summary>
        public List<OWLIssue> JointIssues { get; internal set; } = new List<OWLIssue>();
        #endregion

        #region Ctors
        internal OWLProposalReport() { }
        #endregion
    }
}