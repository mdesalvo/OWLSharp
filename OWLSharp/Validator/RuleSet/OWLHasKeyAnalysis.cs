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
using RDFSharp.Model;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OWLSharp.Validator
{
    /// <summary>
    /// <para>W3C OWL2 RL/RDF: prp-key (consistency-check form: flags when the sameAs inference would contradict an explicit DifferentIndividuals)</para>
    /// </summary>
    internal static class OWLHasKeyAnalysis
    {
        internal static readonly string rulename = nameof(OWLEnums.OWLValidatorRules.HasKeyAnalysis);
        internal const string rulesugg = "There should not be named individuals computing the same HasKey values while being related by DifferentFrom axioms!";

        internal static List<OWLIssue> ExecuteRule(OWLOntology ontology)
        {
            List<OWLIssue> issues = new List<OWLIssue>();

            if (ontology.KeyAxioms.Count > 0)
            {
                //Temporary working variables
                List<OWLClassAssertion> clsAsns = ontology.GetAssertionAxiomsOfType<OWLClassAssertion>();
                //The keyed classes of several HasKey axioms can be the same or share subclasses: their queries share what they learn,
                //the ontology not changing while the rule runs
                OWLAssertionAxiomHelper.IndividualsOfCache individualsOfCache = new OWLAssertionAxiomHelper.IndividualsOfCache();
                List<OWLObjectPropertyAssertion> opAsns = OWLAssertionAxiomHelper.CalibrateObjectAssertions(ontology);
                List<OWLDataPropertyAssertion> dpAsns = ontology.GetAssertionAxiomsOfType<OWLDataPropertyAssertion>();

                foreach (OWLHasKey hasKeyAxiom in ontology.KeyAxioms)
                {
                    //HasKey(C,OP) ^ ClassAssertion(C,I1) ^ ObjectPropertyAssertion(OP,I1,IX) ^ ClassAssertion(C,I2) ^  ObjectPropertyAssertion(OP,I2,IX) ^ DifferentIndividuals(I1,I2) -> ERROR
                    //HasKey(C,DP) ^ ClassAssertion(C,I1) ^ DataPropertyAssertion(DP,I1,LIT)  ^ ClassAssertion(C,I2) ^  DataPropertyAssertion(DP,I2,LIT) ^ DifferentIndividuals(I1,I2) -> ERROR
                    issues.AddRange(
                        AnalyzeKeyValues(ontology, hasKeyAxiom, ontology.GetIndividualsOf(hasKeyAxiom.ClassExpression, clsAsns, true, individualsOfCache), opAsns, dpAsns));
                }
            }

            return issues;
        }

        private static List<OWLIssue> AnalyzeKeyValues(OWLOntology ontology, OWLHasKey hasKeyAxiom, List<OWLIndividualExpression> hasKeyClassIdvs,
            List<OWLObjectPropertyAssertion> opAsns, List<OWLDataPropertyAssertion> dpAsns)
        {
            List<OWLIssue> issues = new List<OWLIssue>();

            //Temporary working variables
            Dictionary<string, List<OWLIndividualExpression>> objectKeyValueRegister = new Dictionary<string, List<OWLIndividualExpression>>();
            Dictionary<string, List<OWLIndividualExpression>> dataKeyValueRegister = new Dictionary<string, List<OWLIndividualExpression>>();

            #region Compute Keys
            //Iterate individuals of the HasKey axiom's class in order to calculate their key values
            foreach (OWLIndividualExpression idvExpr in hasKeyClassIdvs)
            {
                RDFResource idvExprIRI = idvExpr.GetIRI();

                #region Object Keys
                //Object and data keys are computed and matched independently: a HasKey axiom combining both kinds of
                //properties will flag a collision if EITHER the object-key signature OR the data-key signature collides,
                //not necessarily both together (this mirrors the OWL2 HasKey semantics, which are just a conjunction of
                //per-property equalities, not a single combined tuple)
                if (hasKeyAxiom.ObjectPropertyExpressions.Any(opex => opex is OWLObjectProperty || opex is OWLObjectInverseOf))
                {
                    //Calculate the object key values of the current individual
                    StringBuilder objSB = new StringBuilder();
                    foreach (OWLObjectPropertyExpression keyObjectProperty in hasKeyAxiom.ObjectPropertyExpressions)
                    {
                        //In case the key object property works under inverse logic, we must lookup by target and collect sources
                        //because CalibrateObjectAssertions already swapped source/target for inverse assertions
                        bool isInverse = keyObjectProperty is OWLObjectInverseOf;
                        List<OWLObjectPropertyAssertion> keyObjectPropertyAsns = OWLAssertionAxiomHelper.SelectObjectAssertionsByOPEX(opAsns, keyObjectProperty);
                        if (keyObjectPropertyAsns.Count > 0)
                        {
                            if (isInverse)
                                objSB.Append(string.Join("§§", keyObjectPropertyAsns.Where(asn => asn.TargetIndividualExpression.GetIRI().Equals(idvExprIRI))
                                                                                    .Select(asn => asn.SourceIndividualExpression.GetIRI().ToString())));
                            else
                                objSB.Append(string.Join("§§", keyObjectPropertyAsns.Where(asn => asn.SourceIndividualExpression.GetIRI().Equals(idvExprIRI))
                                                                                    .Select(asn => asn.TargetIndividualExpression.GetIRI().ToString())));
                        }
                    }

                    //Collect the object key values of the current individual into the register
                    string objSBValue = objSB.ToString();
                    if (!string.IsNullOrEmpty(objSBValue))
                    {
                        if (!objectKeyValueRegister.ContainsKey(objSBValue))
                            objectKeyValueRegister.Add(objSBValue, new List<OWLIndividualExpression>());
                        objectKeyValueRegister[objSBValue].Add(idvExpr);
                    }
                }
                #endregion

                #region Data Keys
                if (hasKeyAxiom.DataProperties.Count > 0)
                {
                    //Calculate the data key values of the current individual
                    StringBuilder dtSB = new StringBuilder();
                    foreach (OWLDataProperty keyDataProperty in hasKeyAxiom.DataProperties)
                    {
                        List<OWLDataPropertyAssertion> keyDataPropertyAsns = OWLAssertionAxiomHelper.SelectDataAssertionsByDPEX(dpAsns, keyDataProperty);
                        if (keyDataPropertyAsns.Count > 0)
                            dtSB.Append(string.Join("§§", keyDataPropertyAsns.Where(asn => asn.IndividualExpression.GetIRI().Equals(idvExprIRI))
                                                                             .Select(asn => asn.Literal.GetLiteral().ToString())));
                    }

                    //Collect the data key values of the current individual into the register
                    string dtSBValue = dtSB.ToString();
                    if (!string.IsNullOrEmpty(dtSBValue))
                    {
                        if (!dataKeyValueRegister.ContainsKey(dtSBValue))
                            dataKeyValueRegister.Add(dtSBValue, new List<OWLIndividualExpression>());
                        dataKeyValueRegister[dtSBValue].Add(idvExpr);
                    }
                }
                #endregion
            }
            #endregion

            #region Analyze Keys
            //There will be issues only if any object keys have been generated by 2+ individuals related by DifferentFrom axioms
            //HasKey(C,OP) ^ ClassAssertion(C,I1) ^ ObjectPropertyAssertion(OP,I1,IX) ^ ClassAssertion(C,I2) ^  ObjectPropertyAssertion(OP,I2,IX) ^ DifferentIndividuals(I1,I2) -> ERROR
            foreach (List<OWLIndividualExpression> collisionObjKeyValueRegister in objectKeyValueRegister.Where(kvr => kvr.Value.Count > 1)
                                                                                                         .Select(kv => kv.Value))
            {
                //Same key value shared by 2+ individuals is fine on its own (they could just be the same individual under
                //different names); it only becomes a violation if at least one pair among them is explicitly asserted DifferentFrom
                if (collisionObjKeyValueRegister.Any(outerIDV =>
                      collisionObjKeyValueRegister.Any(innerIDV => !outerIDV.GetIRI().Equals(innerIDV.GetIRI())
                                                                     && ontology.CheckAreDifferentIndividuals(outerIDV, innerIDV))))
                    issues.Add(new OWLIssue(
                        OWLEnums.OWLIssueSeverity.Error,
                        rulename,
                        $"Violated HasKey axiom with signature: '{hasKeyAxiom.GetXML()}'",
                        rulesugg));
            }

            //There will be issues only if any data keys have been generated by 2+ individuals related by DifferentFrom axioms
            //HasKey(C,DP) ^ ClassAssertion(C,I1) ^ DataPropertyAssertion(DP,I1,LIT)  ^ ClassAssertion(C,I2) ^  DataPropertyAssertion(DP,I2,LIT) ^ DifferentIndividuals(I1,I2) -> ERROR
            foreach (List<OWLIndividualExpression> collisionDtKeyValueRegister in dataKeyValueRegister.Where(kvr => kvr.Value.Count > 1)
                                                                                                      .Select(kv => kv.Value))
            {
                if (collisionDtKeyValueRegister.Any(outerIDV =>
                      collisionDtKeyValueRegister.Any(innerIDV => !outerIDV.GetIRI().Equals(innerIDV.GetIRI())
                                                                     && ontology.CheckAreDifferentIndividuals(outerIDV, innerIDV))))
                    issues.Add(new OWLIssue(
                        OWLEnums.OWLIssueSeverity.Error,
                        rulename,
                        $"Violated HasKey axiom with signature: '{hasKeyAxiom.GetXML()}'",
                        rulesugg));
            }
            #endregion

            return issues;
        }
    }
}