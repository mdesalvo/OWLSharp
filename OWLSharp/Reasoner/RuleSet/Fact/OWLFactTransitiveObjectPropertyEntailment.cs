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
using System.Collections.Generic;
using System.Linq;

namespace OWLSharp.Reasoner
{
    internal static class OWLFactTransitiveObjectPropertyEntailment
    {
        private static readonly List<OWLIndividualExpression> EmptyIdvExprList = Enumerable.Empty<OWLIndividualExpression>().ToList();
        internal static readonly string rulename = nameof(OWLEnums.OWLReasonerRules.FactTransitiveObjectPropertyEntailment);

        internal static List<OWLInference> ExecuteRule(OWLOntology ontology)
        {
            List<OWLInference> inferences = new List<OWLInference>();

            List<OWLTransitiveObjectProperty> transitiveObjProps = ontology.GetObjectPropertyAxiomsOfType<OWLTransitiveObjectProperty>();
            if (transitiveObjProps.Count > 0)
            {
                //Temporary working variables
                List<OWLObjectPropertyAssertion> opAsns = OWLAssertionAxiomHelper.CalibrateObjectAssertions(ontology);
                HashSet<string> visitContext = new HashSet<string>();

                //TransitiveObjectProperty(OP) ^ ObjectPropertyAssertion(OP,IDV1,IDV2) ^ ObjectPropertyAssertion(OP,IDV2,IDV3) -> ObjectPropertyAssertion(OP,IDV1,IDV3)
                foreach (OWLTransitiveObjectProperty transitiveObjProp in transitiveObjProps)
                {
                    OWLObjectProperty trnObjPropInvOfValue = (transitiveObjProp.ObjectPropertyExpression as OWLObjectInverseOf)?.ObjectProperty;

                    #region Recalibration
                    List <OWLObjectPropertyAssertion> transitiveObjPropAsns = OWLAssertionAxiomHelper.SelectObjectAssertionsByOPEX(opAsns, transitiveObjProp.ObjectPropertyExpression);
                    foreach (OWLObjectPropertyAssertion transitiveObjPropAsn in transitiveObjPropAsns)
                    {
                        //In case the transitive object property works under inverse logic, we must swap source/target of the object assertion
                        if (trnObjPropInvOfValue != null)
                        {
                            (transitiveObjPropAsn.SourceIndividualExpression, transitiveObjPropAsn.TargetIndividualExpression) = (transitiveObjPropAsn.TargetIndividualExpression, transitiveObjPropAsn.SourceIndividualExpression);
                            transitiveObjPropAsn.ObjectPropertyExpression = trnObjPropInvOfValue;
                        }
                    }
                    transitiveObjPropAsns = OWLAxiomHelper.RemoveDuplicates(transitiveObjPropAsns);
                    #endregion

                    #region Analysis
                    //Iterate object assertions to find inference opportunities (transitive closure)
                    List<IGrouping<string, OWLObjectPropertyAssertion>> trnObjPropAsnGroups = transitiveObjPropAsns.GroupBy(asn => asn.SourceIndividualExpression.GetIRI().ToString()).ToList();
                    foreach (IGrouping<string, OWLObjectPropertyAssertion> trnObjPropAsnGroup in trnObjPropAsnGroups)
                    {
                        OWLIndividualExpression trnObjPropAsnGroupIdvExpr = trnObjPropAsnGroup.First().SourceIndividualExpression;
                        foreach (OWLIndividualExpression transitiveRelatedIdvExpr in FindTransitiveRelatedIndividuals(trnObjPropAsnGroup.Key, trnObjPropAsnGroups, visitContext))
                        {
                            OWLObjectPropertyAssertion inference = new OWLObjectPropertyAssertion(trnObjPropInvOfValue ?? transitiveObjProp.ObjectPropertyExpression, trnObjPropAsnGroupIdvExpr, transitiveRelatedIdvExpr) { IsInference=true };
                            inference.GetXML();
                            inferences.Add(new OWLInference(rulename, inference));
                        }
                        visitContext.Clear();
                    }
                    #endregion
                }
            }

            return inferences;
        }

        private static List<OWLIndividualExpression> FindTransitiveRelatedIndividuals(string trnObjPropAsnGroupKey,
            List<IGrouping<string, OWLObjectPropertyAssertion>> trnObjPropAsnGroups, HashSet<string> visitContext)
        {
            List<OWLIndividualExpression> transitiveRelatedIdvExprs = new List<OWLIndividualExpression>();

            #region VisitContext
            if (!visitContext.Add(trnObjPropAsnGroupKey))
                return transitiveRelatedIdvExprs;
            #endregion

            //DIRECT
            transitiveRelatedIdvExprs.AddRange(trnObjPropAsnGroups.SingleOrDefault(grp => grp.Key.Equals(trnObjPropAsnGroupKey))
                                                                 ?.Select(asn => asn.TargetIndividualExpression) ?? EmptyIdvExprList);

            //INDIRECT (TRANSITIVE CLOSURE)
            foreach (OWLIndividualExpression transitiveRelatedIdvExpr in transitiveRelatedIdvExprs.ToList())
                transitiveRelatedIdvExprs.AddRange(FindTransitiveRelatedIndividuals(transitiveRelatedIdvExpr.GetIRI().ToString(), trnObjPropAsnGroups, visitContext));

            return transitiveRelatedIdvExprs;
        }
    }
}