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
    internal static class OWLSchemaDisjointObjectPropertiesEntailment
    {
        internal static readonly string rulename = nameof(OWLEnums.OWLReasonerRules.SchemaDisjointObjectPropertiesEntailment);

        internal static List<OWLInference> ExecuteRule(OWLOntology ontology, OWLKnowledgeContext knowledgeContext)
        {
            List<OWLInference> inferences = new List<OWLInference>();

            //Cheap short-circuit: skip the O(declaredObjectProperties) scan below entirely when the R-Box has no DisjointObjectProperties axiom at all
            if (ontology.ObjectPropertyAxioms.Any(opAxm => opAxm is OWLDisjointObjectProperties))
            {
                foreach (OWLObjectProperty declaredObjectProperty in ontology.GetDeclarationAxiomsOfType<OWLObjectProperty>()
                                                                             .Select(ax => (OWLObjectProperty)ax.Entity))
                {
                    List<OWLObjectPropertyExpression> disjointObjectPropertyExpressions = ontology.GetDisjointObjectProperties(declaredObjectProperty);

                    //AllDisjointProperties(OP1,OP2,...OPN) -> DisjointObjectProperties(OP1,OP2) ^ DisjointObjectProperties(OP1,OPN) ^ ...
                    foreach (OWLObjectProperty disjointObjectProperty in disjointObjectPropertyExpressions.OfType<OWLObjectProperty>())
                    {
                        //DisjointObjectProperties is symmetric but not auto-normalized: materialize both orderings so
                        //downstream lookups keyed on either property as the "first" operand still find the axiom
                        OWLDisjointObjectProperties inferenceA = new OWLDisjointObjectProperties(new List<OWLObjectPropertyExpression> { declaredObjectProperty, disjointObjectProperty }) { IsInference=true };
                        inferenceA.GetXML();
                        inferences.Add(new OWLInference(rulename, inferenceA));

                        OWLDisjointObjectProperties inferenceB = new OWLDisjointObjectProperties(new List<OWLObjectPropertyExpression> { disjointObjectProperty, declaredObjectProperty }) { IsInference=true };
                        inferenceB.GetXML();
                        inferences.Add(new OWLInference(rulename, inferenceB));
                    }
                    //Object properties are the only R-Box expressions that can appear negated as OWLObjectInverseOf, so disjointness
                    //with an inverse-typed expression needs its own OfType<> branch besides the plain OWLObjectProperty one above
                    foreach (OWLObjectInverseOf disjointObjectInverseOf in disjointObjectPropertyExpressions.OfType<OWLObjectInverseOf>())
                    {
                        OWLDisjointObjectProperties inferenceA = new OWLDisjointObjectProperties(new List<OWLObjectPropertyExpression> { declaredObjectProperty, disjointObjectInverseOf }) { IsInference=true };
                        inferenceA.GetXML();
                        inferences.Add(new OWLInference(rulename, inferenceA));

                        OWLDisjointObjectProperties inferenceB = new OWLDisjointObjectProperties(new List<OWLObjectPropertyExpression> { disjointObjectInverseOf, declaredObjectProperty }) { IsInference=true };
                        inferenceB.GetXML();
                        inferences.Add(new OWLInference(rulename, inferenceB));
                    }
                }
            }

            return inferences;
        }
    }
}