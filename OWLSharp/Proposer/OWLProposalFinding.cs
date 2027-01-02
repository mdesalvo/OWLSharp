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
    /// OWLProposalFinding is a proposed axiom together with the issues it would bring into the ontology.
    /// </summary>
    public sealed class OWLProposalFinding
    {
        #region Properties
        /// <summary>
        /// The proposed axiom
        /// </summary>
        public OWLAxiom Axiom { get; }

        /// <summary>
        /// The issues that the validator finds only when the axiom joins the ontology
        /// </summary>
        public List<OWLIssue> Issues { get; }
        #endregion

        #region Ctors
        internal OWLProposalFinding(OWLAxiom axiom, List<OWLIssue> issues)
        {
            Axiom = axiom;
            Issues = issues;
        }
        #endregion
    }
}