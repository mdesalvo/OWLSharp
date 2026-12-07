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

using OWLSharp.Ontology;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OWLSharp.Reasoner
{
    internal static class OWLFactSameIndividualEntailment
    {
        internal static readonly string rulename = nameof(OWLEnums.OWLReasonerRules.FactSameIndividualEntailment);

        internal static List<OWLInference> ExecuteRule(OWLOntology ontology)
        {
            List<OWLInference> inferences = new List<OWLInference>();
            if (ontology.GetAssertionAxiomsOfType<OWLSameIndividual>().Count == 0)
                return inferences;

            //The assertions of each individual, gathered once: the members of every equality class look up their own
            List<OWLObjectPropertyAssertion> opAsns = OWLAssertionAxiomHelper.CalibrateObjectAssertions(ontology);
            ILookup<long, OWLObjectPropertyAssertion> opAsnsBySource = opAsns.ToLookup(asn => asn.SourceIndividualExpression.GetIRI().PatternMemberID);
            ILookup<long, OWLObjectPropertyAssertion> opAsnsByTarget = opAsns.ToLookup(asn => asn.TargetIndividualExpression.GetIRI().PatternMemberID);
            ILookup<long, OWLDataPropertyAssertion> dpAsnsByIndividual = ontology.GetAssertionAxiomsOfType<OWLDataPropertyAssertion>()
                                                                                 .ToLookup(asn => asn.IndividualExpression.GetIRI().PatternMemberID);
            ILookup<long, OWLClassAssertion> clsAsnsByIndividual = ontology.GetAssertionAxiomsOfType<OWLClassAssertion>()
                                                                           .ToLookup(asn => asn.IndividualExpression.GetIRI().PatternMemberID);

            //The pairs of individuals already stated the same, in the order an inference would state them: those are not derived again
            HashSet<(long, long)> statedSamePairs = new HashSet<(long, long)>(
                ontology.GetAssertionAxiomsOfType<OWLSameIndividual>().Where(ax => ax.IndividualExpressions.Count == 2)
                                                                      .Select(ax => (ax.IndividualExpressions[0].GetIRI().PatternMemberID, ax.IndividualExpressions[1].GetIRI().PatternMemberID)));

            //The equality classes are drawn once from the SameIndividual axioms, each class handled once whichever of its members meets it first
            OWLAssertionAxiomHelper.IndividualsOfCache individualsOfCache = new OWLAssertionAxiomHelper.IndividualsOfCache();
            HashSet<List<OWLIndividualExpression>> handledClasses = new HashSet<List<OWLIndividualExpression>>();

            //Only individuals occurring in a SameIndividual axiom can have same individuals: taking them from
            //there, instead of from declarations, covers undeclared and anonymous individuals too (eq-sym, eq-trans, eq-rep)
            foreach (OWLIndividualExpression pivotIdv in ontology.GetAssertionAxiomsOfType<OWLSameIndividual>().SelectMany(ax => ax.IndividualExpressions))
            {
                List<OWLIndividualExpression> equalityClass = individualsOfCache.GetEqualityClass(ontology, pivotIdv);
                if (equalityClass.Count < 2 || !handledClasses.Add(equalityClass))
                    continue;

                /* SAMEAS SYMMETRY AND TRANSITIVITY */
                //SameIndividual(I1,I2) ^ SameIndividual(I2,I3) -> SameIndividual(I1,I3): every ordered pair of the class not stated yet
                foreach (OWLIndividualExpression leftIdv in equalityClass)
                    foreach (OWLIndividualExpression rightIdv in equalityClass)
                    {
                        long leftIdvID = leftIdv.GetIRI().PatternMemberID, rightIdvID = rightIdv.GetIRI().PatternMemberID;
                        if (leftIdvID != rightIdvID && !statedSamePairs.Contains((leftIdvID, rightIdvID)))
                            Infer(new OWLSameIndividual(new List<OWLIndividualExpression> { leftIdv, rightIdv }));
                    }

                /* SAMEAS ENTAILMENTS AND CLASS ASSERTION PROPAGATION */
                //SameIndividual(I1,I2) ^ ObjectPropertyAssertion(OP,I1,I3) -> ObjectPropertyAssertion(OP,I2,I3)
                InferMissingFacts(equalityClass, idvID => opAsnsBySource[idvID],
                    asn => $"{asn.ObjectPropertyExpression.GetXML()}>{asn.TargetIndividualExpression.GetIRI().PatternMemberID}",
                    (asn, sameIdv) => new OWLObjectPropertyAssertion(asn.ObjectPropertyExpression, sameIdv, asn.TargetIndividualExpression));
                //SameIndividual(I1,I2) ^ ObjectPropertyAssertion(OP,I3,I1) -> ObjectPropertyAssertion(OP,I3,I2)
                InferMissingFacts(equalityClass, idvID => opAsnsByTarget[idvID],
                    asn => $"{asn.ObjectPropertyExpression.GetXML()}<{asn.SourceIndividualExpression.GetIRI().PatternMemberID}",
                    (asn, sameIdv) => new OWLObjectPropertyAssertion(asn.ObjectPropertyExpression, asn.SourceIndividualExpression, sameIdv));
                //SameIndividual(I1,I2) ^ DataPropertyAssertion(DP,I1,LIT) -> DataPropertyAssertion(DP,I2,LIT)
                InferMissingFacts(equalityClass, idvID => dpAsnsByIndividual[idvID],
                    asn => $"{asn.DataProperty.GetXML()}={asn.Literal.GetXML()}",
                    (asn, sameIdv) => new OWLDataPropertyAssertion(asn.DataProperty, asn.Literal) { IndividualExpression=sameIdv });
                //SameIndividual(I1,I2) ^ ClassAssertion(C,I1) -> ClassAssertion(C,I2)
                InferMissingFacts(equalityClass, idvID => clsAsnsByIndividual[idvID],
                    asn => OWLClassAxiomHelper.GetEquivalenceKey(asn.ClassExpression),
                    (asn, sameIdv) => new OWLClassAssertion(asn.ClassExpression) { IndividualExpression=sameIdv });
            }

            #region Utilities
            //Records the given axiom as an inference of the rule, its OWL2/XML read now for the deduplication that follows the rules
            void Infer(OWLAxiom inferredAxiom)
            {
                inferredAxiom.IsInference = true;
                inferredAxiom.GetXML();
                inferences.Add(new OWLInference(rulename, inferredAxiom));
            }

            //Hands every member of the class the facts of the other members that it lacks. A fact is known by a key leaving the member out
            //(the property and the other end, the property and the literal, the class): the facts are copied across the class once, while
            //copying every fact of every member onto every other one, again at each iteration, would derive mostly known facts in a number
            //growing with the cube of the class
            void InferMissingFacts<TFact>(List<OWLIndividualExpression> equalityClass, Func<long, IEnumerable<TFact>> factsOf,
                Func<TFact, string> keyOf, Func<TFact, OWLIndividualExpression, OWLAxiom> factFor)
            {
                //The facts of the class (one for each key, whichever member holds it) together with the keys that each member already holds
                Dictionary<string, TFact> classFacts = new Dictionary<string, TFact>();
                Dictionary<long, HashSet<string>> memberFactKeys = new Dictionary<long, HashSet<string>>();
                foreach (OWLIndividualExpression memberIdv in equalityClass)
                {
                    HashSet<string> factKeys = new HashSet<string>();
                    foreach (TFact memberFact in factsOf(memberIdv.GetIRI().PatternMemberID))
                    {
                        string factKey = keyOf(memberFact);
                        if (factKeys.Add(factKey) && !classFacts.ContainsKey(factKey))
                            classFacts.Add(factKey, memberFact);
                    }
                    memberFactKeys[memberIdv.GetIRI().PatternMemberID] = factKeys;
                }

                //Each member gets the facts of the class it does not hold yet
                foreach (OWLIndividualExpression memberIdv in equalityClass)
                {
                    HashSet<string> factKeys = memberFactKeys[memberIdv.GetIRI().PatternMemberID];
                    foreach (KeyValuePair<string, TFact> classFact in classFacts.Where(classFact => !factKeys.Contains(classFact.Key)))
                        Infer(factFor(classFact.Value, memberIdv));
                }
            }
            #endregion

            return inferences;
        }
    }
}