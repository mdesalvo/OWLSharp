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

            //Temporary working variables
            List<OWLObjectPropertyAssertion> opAsns = OWLAssertionAxiomHelper.CalibrateObjectAssertions(ontology);
            List<OWLDataPropertyAssertion> dpAsns = ontology.GetAssertionAxiomsOfType<OWLDataPropertyAssertion>();
            List<OWLClassAssertion> clsAsns = ontology.GetAssertionAxiomsOfType<OWLClassAssertion>();

            //Only individuals occurring in a SameIndividual axiom can have same individuals: taking them from
            //there, instead of from declarations, covers undeclared and anonymous individuals too (eq-sym, eq-trans, eq-rep)
            List<OWLIndividualExpression> pivotIdvs = OWLExpressionHelper.RemoveDuplicates(
                ontology.GetAssertionAxiomsOfType<OWLSameIndividual>().SelectMany(ax => ax.IndividualExpressions).ToList());
            foreach (OWLIndividualExpression pivotIdv in pivotIdvs)
            {
                List<OWLIndividualExpression> sameIdvs = ontology.GetSameIndividuals(pivotIdv);
                if (sameIdvs.Count == 0)
                    continue;

                //Temporary working variables (pivot individual)
                RDFResource pivotIdvIRI = pivotIdv.GetIRI();
                List<OWLObjectPropertyAssertion> pivotIdvSrcOpAsns = opAsns.Where(asn => asn.SourceIndividualExpression.GetIRI().Equals(pivotIdvIRI)).ToList();
                List<OWLObjectPropertyAssertion> pivotIdvTgtOpAsns = opAsns.Where(asn => asn.TargetIndividualExpression.GetIRI().Equals(pivotIdvIRI)).ToList();
                List<OWLDataPropertyAssertion> pivotIdvDpAsns = dpAsns.Where(asn => asn.IndividualExpression.GetIRI().Equals(pivotIdvIRI)).ToList();
                List<OWLClassAssertion> pivotIdvClsAsns = clsAsns.Where(asn => asn.IndividualExpression.GetIRI().Equals(pivotIdvIRI)).ToList();

                foreach (OWLIndividualExpression sameIdv in sameIdvs)
                {
                    //Temporary working variables (same individual)
                    RDFResource sameIdvIRI = sameIdv.GetIRI();
                    List<OWLObjectPropertyAssertion> sameIdvSrcOpAsns = opAsns.Where(asn => asn.SourceIndividualExpression.GetIRI().Equals(sameIdvIRI)).ToList();
                    List<OWLObjectPropertyAssertion> sameIdvTgtOpAsns = opAsns.Where(asn => asn.TargetIndividualExpression.GetIRI().Equals(sameIdvIRI)).ToList();
                    List<OWLDataPropertyAssertion> sameIdvDpAsns = dpAsns.Where(asn => asn.IndividualExpression.GetIRI().Equals(sameIdvIRI)).ToList();
                    List<OWLClassAssertion> sameIdvClsAsns = clsAsns.Where(asn => asn.IndividualExpression.GetIRI().Equals(sameIdvIRI)).ToList();

                    /* SAMEAS TRANSITIVITY */
                    //SameIndividual(I1,I2) ^ SameIndividual(I2,I3) -> SameIndividual(I1,I3)
                    OWLSameIndividual inferenceA = new OWLSameIndividual(new List<OWLIndividualExpression> { pivotIdv, sameIdv }) { IsInference=true };
                    inferenceA.GetXML();
                    inferences.Add(new OWLInference(rulename, inferenceA));
                    OWLSameIndividual inferenceB = new OWLSameIndividual(new List<OWLIndividualExpression> { sameIdv, pivotIdv }) { IsInference=true };
                    inferenceB.GetXML();
                    inferences.Add(new OWLInference(rulename, inferenceB));

                    /* SAMEAS ENTAILMENTS */
                    //SameIndividual(I1,I2) ^ ObjectPropertyAssertion(OP,I1,I3) -> ObjectPropertyAssertion(OP,I2,I3)
                    //SameIndividual(I1,I2) ^ ObjectPropertyAssertion(OP,I2,I3) -> ObjectPropertyAssertion(OP,I1,I3)
                    pivotIdvSrcOpAsns.ForEach(idvOpAsn =>
                    {
                        OWLObjectPropertyAssertion inference = new OWLObjectPropertyAssertion(idvOpAsn.ObjectPropertyExpression, sameIdv, idvOpAsn.TargetIndividualExpression) { IsInference=true };
                        inference.GetXML();
                        inferences.Add(new OWLInference(rulename, inference));
                    });
                    sameIdvSrcOpAsns.ForEach(idvOpAsn =>
                    {
                        OWLObjectPropertyAssertion inference = new OWLObjectPropertyAssertion(idvOpAsn.ObjectPropertyExpression, pivotIdv, idvOpAsn.TargetIndividualExpression) { IsInference=true };
                        inference.GetXML();
                        inferences.Add(new OWLInference(rulename, inference));
                    });
                    //SameIndividual(I1,I2) ^ ObjectPropertyAssertion(OP,I3,I1) -> ObjectPropertyAssertion(OP,I3,I2)
                    //SameIndividual(I1,I2) ^ ObjectPropertyAssertion(OP,I3,I2) -> ObjectPropertyAssertion(OP,I3,I1)
                    pivotIdvTgtOpAsns.ForEach(idvOpAsn =>
                    {
                        OWLObjectPropertyAssertion inference = new OWLObjectPropertyAssertion(idvOpAsn.ObjectPropertyExpression, idvOpAsn.SourceIndividualExpression, sameIdv) { IsInference=true };
                        inference.GetXML();
                        inferences.Add(new OWLInference(rulename, inference));
                    });
                    sameIdvTgtOpAsns.ForEach(idvOpAsn =>
                    {
                        OWLObjectPropertyAssertion inference = new OWLObjectPropertyAssertion(idvOpAsn.ObjectPropertyExpression, idvOpAsn.SourceIndividualExpression, pivotIdv) { IsInference=true };
                        inference.GetXML();
                        inferences.Add(new OWLInference(rulename, inference));
                    });
                    //SameIndividual(I1,I2) ^ DataPropertyAssertion(DP,I1,LIT) -> DataPropertyAssertion(DP,I2,LIT)
                    //SameIndividual(I1,I2) ^ DataPropertyAssertion(DP,I2,LIT) -> DataPropertyAssertion(DP,I1,LIT)
                    pivotIdvDpAsns.ForEach(idvDpAsn =>
                    {
                        OWLDataPropertyAssertion inference = new OWLDataPropertyAssertion(idvDpAsn.DataProperty, idvDpAsn.Literal) { IndividualExpression=sameIdv, IsInference=true };
                        inference.GetXML();
                        inferences.Add(new OWLInference(rulename, inference));
                    });
                    sameIdvDpAsns.ForEach(idvDpAsn =>
                    {
                        OWLDataPropertyAssertion inference = new OWLDataPropertyAssertion(idvDpAsn.DataProperty, idvDpAsn.Literal) { IndividualExpression=pivotIdv, IsInference=true };
                        inference.GetXML();
                        inferences.Add(new OWLInference(rulename, inference));
                    });

                    /* SAMEAS CLASS ASSERTION PROPAGATION */
                    //SameIndividual(I1,I2) ^ ClassAssertion(C,I1) -> ClassAssertion(C,I2)
                    //SameIndividual(I1,I2) ^ ClassAssertion(C,I2) -> ClassAssertion(C,I1)
                    pivotIdvClsAsns.ForEach(idvClsAsn =>
                    {
                        OWLClassAssertion inference = new OWLClassAssertion(idvClsAsn.ClassExpression) { IndividualExpression=sameIdv, IsInference=true };
                        inference.GetXML();
                        inferences.Add(new OWLInference(rulename, inference));
                    });
                    sameIdvClsAsns.ForEach(idvClsAsn =>
                    {
                        OWLClassAssertion inference = new OWLClassAssertion(idvClsAsn.ClassExpression) { IndividualExpression=pivotIdv, IsInference=true };
                        inference.GetXML();
                        inferences.Add(new OWLInference(rulename, inference));
                    });
                }
            }

            return inferences;
        }
    }
}