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
    internal static class OWLTBoxSubDataPropertyOfEntailment
    {
        internal static readonly string rulename = nameof(OWLEnums.OWLReasonerRules.TBoxSubDataPropertyOfEntailment);

        internal static List<OWLInference> ExecuteRule(OWLOntology ontology, OWLKnowledgeContext knowledgeContext)
        {
            List<OWLInference> inferences = new List<OWLInference>();

            //Cheap short-circuit: skip the O(data properties) scan below entirely when the R-Box has no SubDataPropertyOf axiom at all
            //(GetSuperDataPropertiesOf would just return empty lists for every property in that case)
            List<OWLSubDataPropertyOf> sdpofAxms = ontology.GetDataPropertyAxiomsOfType<OWLSubDataPropertyOf>();
            if (sdpofAxms.Count > 0)
            {
                foreach (OWLDataProperty tboxDataProperty in knowledgeContext.GetTBoxEntitiesOfType<OWLDataProperty>())
                {
                    //SubDataPropertyOf(P1,P2) ^ SubDataPropertyOf(P2,P3) -> SubDataPropertyOf(P1,P3)
                    //SubDataPropertyOf(P1,P2) ^ EquivalentDataProperties(P2,P3) -> SubDataPropertyOf(P1,P3)
                    List<OWLDataProperty> superDataProperties = ontology.GetSuperDataPropertiesOf(tboxDataProperty);
                    foreach (OWLDataProperty superDataProperty in superDataProperties)
                    {
                        OWLSubDataPropertyOf inference = new OWLSubDataPropertyOf(tboxDataProperty, superDataProperty) { IsInference=true };
                        inference.GetXML();
                        inferences.Add(new OWLInference(rulename, inference));
                    }
                }
            }

            return inferences;
        }
    }
}
