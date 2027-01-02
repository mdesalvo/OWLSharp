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
using System.Linq;
using OWLSharp.Ontology;

namespace OWLSharp.Entailer
{
    /// <summary>
    /// OWLEntailmentQuestion is what an OWLEntailmentChecker is asked: whether all of its axioms follow from an ontology.
    /// </summary>
    /// <remarks>An anonymous individual of the axioms stands for some individual, the same one in every axiom naming it.</remarks>
    public sealed class OWLEntailmentQuestion
    {
        #region Properties
        /// <summary>
        /// The axioms that must all follow from the ontology
        /// </summary>
        public List<OWLAxiom> Axioms { get; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a question asking whether the given axiom follows from an ontology
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLEntailmentQuestion(OWLAxiom axiom) : this(new List<OWLAxiom> { axiom }) { }

        /// <summary>
        /// Builds a question asking whether the given axioms follow together from an ontology
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLEntailmentQuestion(List<OWLAxiom> axioms)
        {
            #region Guards
            if (axioms == null)
                throw new OWLException($"Cannot create OWLEntailmentQuestion because given '{nameof(axioms)}' parameter is null");
            if (axioms.Any(axiom => axiom == null))
                throw new OWLException($"Cannot create OWLEntailmentQuestion because given '{nameof(axioms)}' parameter contains a null axiom");
            #endregion

            //The question keeps its own axioms, so that it still asks the same thing if the caller goes on working on the given ones
            Axioms = axioms.ToList();
        }
        #endregion
    }
}