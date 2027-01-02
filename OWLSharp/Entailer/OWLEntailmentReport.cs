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

namespace OWLSharp.Entailer
{
    /// <summary>
    /// OWLEntailmentReport is the answer of an OWLEntailmentChecker to its question about an ontology.
    /// </summary>
    public sealed class OWLEntailmentReport
    {
        #region Properties
        /// <summary>
        /// Indicates that every axiom of the question was proven to follow from the ontology
        /// </summary>
        /// <remarks>When false, at least one axiom could not be proven: it may still follow in a way that the rules do not reach.</remarks>
        public bool IsEntailed
            => UnprovenAxioms.Count == 0;

        /// <summary>
        /// Indicates that no contradiction was found in the ontology itself, which would make every axiom follow from it
        /// </summary>
        public bool IsOntologyConsistent { get; internal set; } = true;

        /// <summary>
        /// The axioms of the question that could not be proven to follow from the ontology
        /// </summary>
        public List<OWLAxiom> UnprovenAxioms { get; internal set; } = new List<OWLAxiom>();
        #endregion

        #region Ctors
        internal OWLEntailmentReport() { }
        #endregion
    }
}