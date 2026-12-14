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
using System.Threading.Tasks;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLAxiomDeduplicator drops the duplicates of an OWL2 axiom or a SWRL rule from an ontology
    /// </summary>
    public static class OWLAxiomDeduplicator
    {
        #region Methods
        /// <summary>
        /// Removes from the given ontology the duplicates of its axioms and rules
        /// </summary>
        public static Task DeduplicateAsync(this OWLOntology ontology)
            => Task.Run(() =>
                {
                    //A missing ontology holds no duplicates
                    if (ontology == null)
                        return;

                    //Deduplicate each aspect of the ontology
                    DeduplicateOntologyAspect(ontology.DeclarationAxioms);
                    DeduplicateOntologyAspect(ontology.ClassAxioms);
                    DeduplicateOntologyAspect(ontology.ObjectPropertyAxioms);
                    DeduplicateOntologyAspect(ontology.DataPropertyAxioms);
                    DeduplicateOntologyAspect(ontology.DatatypeDefinitionAxioms);
                    DeduplicateOntologyAspect(ontology.KeyAxioms);
                    DeduplicateOntologyAspect(ontology.AssertionAxioms);
                    DeduplicateOntologyAspect(ontology.AnnotationAxioms);
                    DeduplicateOntologyAspect(ontology.Rules);
                });

        /// <summary>
        /// Keeps each OWL2 axiom or SWRL rule of the given ontology aspect once, leaving the aspect untouched when it holds no duplicates
        /// </summary>
        private static void DeduplicateOntologyAspect<T>(List<T> ontologyAspect) where T : class
        {
            //The ontology aspect is deduplicated while it is read: each OWL2 axiom met for the first time moves up over the duplicates met so far in its order.
            //Its index in the deduplicated aspect is remembered, since a duplicate of stronger provenance can still take its place there
            Dictionary<string, int> ontologyAspectsLookup = new Dictionary<string, int>(ontologyAspect.Count);
            int ontologyAspectsCount = 0;
            for (int ontologyAspectIndex = 0; ontologyAspectIndex < ontologyAspect.Count; ontologyAspectIndex++)
            {
                //An axiom met for the first time joins the deduplicated aspect
                string ontologyAspectKey = GetOntologyAspectKey(ontologyAspect[ontologyAspectIndex]);
                if (!ontologyAspectsLookup.TryGetValue(ontologyAspectKey, out int deduplicatedAspectIndex))
                {
                    ontologyAspectsLookup.Add(ontologyAspectKey, ontologyAspectsCount);
                    if (ontologyAspectsCount != ontologyAspectIndex)
                        ontologyAspect[ontologyAspectsCount] = ontologyAspect[ontologyAspectIndex];
                    ontologyAspectsCount++;
                    continue;
                }

                //A duplicate goes away, but first it takes the place of its axiom in the deduplicated aspect when its provenance is stronger:
                //the rank grows as provenance weakens (asserted 0, imported 1, inferred 2), so a lower rank wins
                if (GetOntologyAspectProvenanceRank(ontologyAspect[ontologyAspectIndex]) < GetOntologyAspectProvenanceRank(ontologyAspect[deduplicatedAspectIndex]))
                    ontologyAspect[deduplicatedAspectIndex] = ontologyAspect[ontologyAspectIndex];
            }

            //The tail beyond the deduplicated aspect is cut: the ontology aspect is changed where it lives, so whoever holds it keeps seeing the real one
            if (ontologyAspectsCount < ontologyAspect.Count)
                ontologyAspect.RemoveRange(ontologyAspectsCount, ontologyAspect.Count - ontologyAspectsCount);
        }

        /// <summary>
        /// Gets the OWL2/XML under which the duplicates of the given OWL2 axiom or SWRL rule meet
        /// </summary>
        private static string GetOntologyAspectKey(object axiomOrRule)
        {
            switch (axiomOrRule)
            {
                //An axiom keeps its OWL2/XML once taken, so a clean ontology is checked without serializing it again
                case OWLAxiom axiom:
                    return axiom.GetXML();

                //A rule keeps no OWL2/XML of its own, so what it holds now is always what gets compared
                case SWRLRule rule:
                    return rule.GetXML();

                //Axioms and rules are all the knowledge an ontology holds
                default:
                    throw new OWLException($"Cannot deduplicate '{axiomOrRule?.GetType().Name}' because it is neither an OWL2 axiom nor a SWRL rule");
            }
        }

        /// <summary>
        /// Gets the provenance rank of the given OWL2 axiom or SWRL rule, growing as provenance weakens: asserted 0, imported 1, inferred 2
        /// </summary>
        private static int GetOntologyAspectProvenanceRank(object axiomOrRule)
        {
            switch (axiomOrRule)
            {
                //An axiom inferred in its own ontology and then imported is still materialized knowledge, the weakest of the duplicates
                case OWLAxiom axiom:
                    return axiom.IsInference ? 2 : axiom.IsImport ? 1 : 0;

                //A rule is never inferred: it is either written in the ontology or imported
                case SWRLRule rule:
                    return rule.IsImport ? 1 : 0;

                //Nothing else reaches here, since the deduplication key has already refused it
                default:
                    return 0;
            }
        }
        #endregion
    }
}