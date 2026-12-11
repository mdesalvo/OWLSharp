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

namespace OWLSharp.Reasoner
{
    internal static class OWLFactHasSelfEntailment
    {
        internal static readonly string rulename = nameof(OWLEnums.OWLReasonerRules.FactHasSelfEntailment);

        internal static List<OWLInference> ExecuteRule(OWLOntology ontology, OWLKnowledgeContext knowledgeContext)
        {
            List<OWLInference> inferences = new List<OWLInference>();

            //Every ObjectHasSelf the ontology writes, even nested in another class expression: one asserted only under a complement
            //must get its members as well, or the contradiction with the complement is never met (#163)
            foreach (OWLObjectHasSelf hasSelf in knowledgeContext.GetClassExpressionsOfType<OWLObjectHasSelf>())
            {
                //ObjectInverseOf(OP) relates an individual to itself exactly as OP does, so the assertions are those of OP itself
                OWLObjectPropertyExpression selfProperty = hasSelf.ObjectPropertyExpression is OWLObjectInverseOf objInvOfHasSelf
                                                            ? objInvOfHasSelf.ObjectProperty : hasSelf.ObjectPropertyExpression;

                //ClassAssertion(ObjectHasSelf(OP),I) -> ObjectPropertyAssertion(OP,I,I), with the individuals of its equivalent classes
                //and of its subclasses bound at once: SubClassOf(C,ObjectHasSelf(OP)) ^ ClassAssertion(C,I) -> ObjectPropertyAssertion(OP,I,I)
                foreach (OWLIndividualExpression individual in knowledgeContext.GetAssertedMembers(hasSelf))
                {
                    //The bound individual is related to itself by the restricted property
                    OWLObjectPropertyAssertion inference = new OWLObjectPropertyAssertion(selfProperty, individual, individual) { IsInference=true };
                    inference.GetXML();
                    inferences.Add(new OWLInference(rulename, inference));
                }

                //ObjectPropertyAssertion(OP,I,I) -> ClassAssertion(ObjectHasSelf(OP),I)
                foreach (OWLObjectPropertyAssertion opAsn in knowledgeContext.GetObjectAssertions(selfProperty))
                {
                    //Only an individual related to itself belongs to the restriction, whichever way the property is read
                    if (!opAsn.SourceIndividualExpression.GetIRI().Equals(opAsn.TargetIndividualExpression.GetIRI()))
                        continue;

                    //The individual related to itself by the restricted property belongs to the restriction
                    OWLClassAssertion inference = new OWLClassAssertion(hasSelf) { IndividualExpression=opAsn.SourceIndividualExpression, IsInference=true };
                    inference.GetXML();
                    inferences.Add(new OWLInference(rulename, inference));
                }
            }

            return inferences;
        }
    }
}