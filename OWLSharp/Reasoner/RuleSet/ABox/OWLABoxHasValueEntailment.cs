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

namespace OWLSharp.Reasoner
{
    internal static class OWLABoxHasValueEntailment
    {
        internal static readonly string rulename = nameof(OWLEnums.OWLReasonerRules.ABoxHasValueEntailment);

        internal static List<OWLInference> ExecuteRule(OWLOntology ontology, OWLKnowledgeContext knowledgeContext)
        {
            List<OWLInference> inferences = new List<OWLInference>();

            //Every ObjectHasValue the ontology writes, even nested in another class expression: one asserted only under a complement
            //must get its members as well, or the contradiction with the complement is never met (#163)
            foreach (OWLObjectHasValue objHasValue in knowledgeContext.GetClassExpressionsOfType<OWLObjectHasValue>())
            {
                //ClassAssertion(ObjectHasValue(OP,I2),I1) -> ObjectPropertyAssertion(OP,I1,I2), with the individuals of its equivalent classes
                //and of its subclasses bound at once: SubClassOf(C,ObjectHasValue(OP,I2)) ^ ClassAssertion(C,I1) -> ObjectPropertyAssertion(OP,I1,I2)
                foreach (OWLIndividualExpression individual in knowledgeContext.GetAssertedMembers(objHasValue))
                {
                    //ObjectHasValue(ObjectInverseOf(OP),I2) binds I1 as object of OP, so the assertion names OP itself with the roles swapped
                    OWLObjectPropertyAssertion inference = objHasValue.ObjectPropertyExpression is OWLObjectInverseOf objInvOfHasValue
                        ? new OWLObjectPropertyAssertion(objInvOfHasValue.ObjectProperty, objHasValue.IndividualExpression, individual) { IsInference=true }
                        : new OWLObjectPropertyAssertion(objHasValue.ObjectPropertyExpression, individual, objHasValue.IndividualExpression) { IsInference=true };
                    inference.GetXML();
                    inferences.Add(new OWLInference(rulename, inference));
                }

                //ObjectPropertyAssertion(OP,I1,I2) ^ ObjectHasValue(OP,I2) -> ClassAssertion(ObjectHasValue(OP,I2),I1)
                //ObjectPropertyAssertion(OP,I2,I1) ^ ObjectHasValue(ObjectInverseOf(OP),I2) -> ClassAssertion(ObjectHasValue(ObjectInverseOf(OP),I2),I1)
                bool isInverse = objHasValue.ObjectPropertyExpression is OWLObjectInverseOf;
                RDFResource hasValueIRI = objHasValue.IndividualExpression.GetIRI();
                foreach (OWLObjectPropertyAssertion opAsn in knowledgeContext.GetObjectAssertions(objHasValue.ObjectPropertyExpression))
                {
                    //The knowledge context gives every assertion on its named property, so the value sits on the target for OP
                    //and on the source for ObjectInverseOf(OP), while the member of the restriction sits on the other side
                    (OWLIndividualExpression valueIdv, OWLIndividualExpression memberIdv) = isInverse
                        ? (opAsn.SourceIndividualExpression, opAsn.TargetIndividualExpression)
                        : (opAsn.TargetIndividualExpression, opAsn.SourceIndividualExpression);
                    if (!valueIdv.GetIRI().Equals(hasValueIRI))
                        continue;

                    //The individual reaching the value of the restriction through its property belongs to the restriction (cls-hv2)
                    OWLClassAssertion inference = new OWLClassAssertion(objHasValue) { IndividualExpression=memberIdv, IsInference=true };
                    inference.GetXML();
                    inferences.Add(new OWLInference(rulename, inference));
                }
            }

            //Every DataHasValue the ontology writes, even nested in another class expression, for the same reason (#163)
            foreach (OWLDataHasValue dtHasValue in knowledgeContext.GetClassExpressionsOfType<OWLDataHasValue>())
            {
                //ClassAssertion(DataHasValue(DP,LIT),I) -> DataPropertyAssertion(DP,I,LIT), with the individuals of its equivalent classes
                //and of its subclasses bound at once: SubClassOf(C,DataHasValue(DP,LIT)) ^ ClassAssertion(C,I) -> DataPropertyAssertion(DP,I,LIT)
                foreach (OWLIndividualExpression individual in knowledgeContext.GetAssertedMembers(dtHasValue))
                {
                    //The literal of the restriction becomes the value of DP for the bound individual
                    OWLDataPropertyAssertion inference = new OWLDataPropertyAssertion(dtHasValue.DataProperty, dtHasValue.Literal) { IndividualExpression=individual, IsInference=true };
                    inference.GetXML();
                    inferences.Add(new OWLInference(rulename, inference));
                }

                //DataPropertyAssertion(DP,I,LIT) ^ DataHasValue(DP,LIT) -> ClassAssertion(DataHasValue(DP,LIT),I)
                RDFLiteral hasValueLiteral = dtHasValue.Literal.GetValueLiteral();
                foreach (OWLDataPropertyAssertion dpAsn in knowledgeContext.GetDataAssertions(dtHasValue.DataProperty))
                {
                    //Another literal of the same property leaves the individual out of the restriction
                    if (!dpAsn.Literal.GetValueLiteral().Equals(hasValueLiteral))
                        continue;

                    //The individual having the literal of the restriction through its property belongs to the restriction (cls-hv2)
                    OWLClassAssertion inference = new OWLClassAssertion(dtHasValue) { IndividualExpression=dpAsn.IndividualExpression, IsInference=true };
                    inference.GetXML();
                    inferences.Add(new OWLInference(rulename, inference));
                }
            }

            return inferences;
        }
    }
}