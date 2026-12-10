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
    internal static class OWLFactReflexiveObjectPropertyEntailment
    {
        internal static readonly string rulename = nameof(OWLEnums.OWLReasonerRules.FactReflexiveObjectPropertyEntailment);

        internal static List<OWLInference> ExecuteRule(OWLOntology ontology, OWLKnowledgeContext knowledgeContext)
        {
            List<OWLInference> inferences = new List<OWLInference>();

            List<OWLReflexiveObjectProperty> reflexiveObjProps = ontology.GetObjectPropertyAxiomsOfType<OWLReflexiveObjectProperty>();
            if (reflexiveObjProps.Count > 0)
            {
                //Under the Direct Semantics (2.3.2) a reflexive property relates every individual of the domain to itself,
                //not only one already asserted on the property
                List<OWLIndividualExpression> individuals = OWLAssertionAxiomHelper.GetIndividuals(ontology);

                //ReflexiveObjectProperty(OP) ^ [I individual of the ontology] -> ObjectPropertyAssertion(OP,I,I)
                foreach (OWLReflexiveObjectProperty refObjProp in reflexiveObjProps)
                {
                    //ObjectInverseOf(OP) relates an individual to itself exactly as OP does, so the assertion names OP itself
                    OWLObjectPropertyExpression selfProperty = refObjProp.ObjectPropertyExpression is OWLObjectInverseOf refObjInvOf
                                                                ? refObjInvOf.ObjectProperty : refObjProp.ObjectPropertyExpression;

                    //Relate each individual of the ontology to itself by the reflexive property
                    foreach (OWLIndividualExpression individual in individuals)
                    {
                        OWLObjectPropertyAssertion inference = new OWLObjectPropertyAssertion(selfProperty, individual, individual) { IsInference=true };
                        inference.GetXML();
                        inferences.Add(new OWLInference(rulename, inference));
                    }
                }
            }

            return inferences;
        }
    }
}