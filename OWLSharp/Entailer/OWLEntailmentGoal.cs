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
    /// OWLEntailmentGoal is the part of a question that is proven on its own: an axiom, or the axioms sharing the same anonymous individuals.
    /// </summary>
    internal sealed class OWLEntailmentGoal
    {
        #region Properties
        /// <summary>
        /// The axioms of the question that the goal proves
        /// </summary>
        internal List<OWLAxiom> Axioms { get; }

        /// <summary>
        /// The negations of the goal, which follows when the ontology contradicts each of them: none is left when the goal already holds
        /// </summary>
        internal List<OWLEntailmentRefutation> Refutations { get; } = new List<OWLEntailmentRefutation>();

        /// <summary>
        /// Indicates that the goal neither holds already nor has a negation made of assertions, so it stays unproven
        /// </summary>
        internal bool IsBeyondRefutation { get; set; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a goal proving the given axioms of the question
        /// </summary>
        internal OWLEntailmentGoal(List<OWLAxiom> axioms)
            => Axioms = axioms;
        #endregion
    }
}