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

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLAxiomHelper simplifies axiom modeling with a set of facilities
    /// </summary>
    internal static class OWLAxiomHelper
    {
        #region Methods
        /// <summary>
        /// Declares the given axiom to the aspect of knowledge of the given ontology that its type belongs to
        /// </summary>
        /// <exception cref="OWLException"></exception>
        internal static void DeclareAxiom(this OWLOntology ontology, OWLAxiom axiom)
        {
            //Every type of axiom has one aspect of knowledge: one without it would be lost in silence, so it is refused
            switch (axiom)
            {
                case OWLDeclaration declaration:
                    ontology.DeclarationAxioms.Add(declaration);
                    break;
                case OWLClassAxiom classAxiom:
                    ontology.DeclareClassAxiom(classAxiom);
                    break;
                case OWLObjectPropertyAxiom objectPropertyAxiom:
                    ontology.DeclareObjectPropertyAxiom(objectPropertyAxiom);
                    break;
                case OWLDataPropertyAxiom dataPropertyAxiom:
                    ontology.DeclareDataPropertyAxiom(dataPropertyAxiom);
                    break;
                case OWLDatatypeDefinition datatypeDefinition:
                    ontology.DeclareDatatypeDefinition(datatypeDefinition);
                    break;
                case OWLHasKey hasKey:
                    ontology.DeclareHasKey(hasKey);
                    break;
                case OWLAssertionAxiom assertionAxiom:
                    ontology.DeclareAssertionAxiom(assertionAxiom);
                    break;
                case OWLAnnotationAxiom annotationAxiom:
                    ontology.DeclareAnnotationAxiom(annotationAxiom);
                    break;
                default:
                    throw new OWLException($"Cannot declare axiom because '{axiom?.GetType().Name}' belongs to no aspect of knowledge of an ontology");
            }
        }

        /// <summary>
        /// Removes the duplicate axioms from the given list
        /// </summary>
        internal static List<T> RemoveDuplicates<T>(List<T> axioms) where T : OWLAxiom
        {
            #region Guards
            if (axioms == null || axioms.Count == 0)
                return new List<T>();
            #endregion

#if NET8_0_OR_GREATER
            HashSet<string> lookup = new HashSet<string>(axioms.Count);
#else
            HashSet<string> lookup = new HashSet<string>();
#endif
            List<T> deduplicatedAxioms = new List<T>(axioms.Count);
            foreach (T axiom in axioms)
            {
                if (lookup.Add(axiom.GetXML()))
                    deduplicatedAxioms.Add(axiom);
            }
            return deduplicatedAxioms;
        }
        #endregion
    }
}