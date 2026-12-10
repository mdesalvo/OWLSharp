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
    internal static class OWLFactDifferentIndividualsEntailment
    {
        internal static readonly string rulename = nameof(OWLEnums.OWLReasonerRules.FactDifferentIndividualsEntailment);

        internal static List<OWLInference> ExecuteRule(OWLOntology ontology, OWLKnowledgeContext knowledgeContext)
        {
            List<OWLInference> inferences = new List<OWLInference>();

            if (ontology.AssertionAxioms.Any(asnAxm => asnAxm is OWLDifferentIndividuals))
            {
                //Only individuals occurring in a DifferentIndividuals axiom can have different individuals: taking them
                //from there, instead of from declarations, covers undeclared and anonymous individuals too
                List<OWLIndividualExpression> pivotIdvs = OWLExpressionHelper.RemoveDuplicates(
                    ontology.GetAssertionAxiomsOfType<OWLDifferentIndividuals>().SelectMany(ax => ax.IndividualExpressions).ToList());

                //AllDifferent(I1,I2,...IN) -> DifferentIndividuals(I1,I2) ^ DifferentIndividuals(I1,IN) ^ ...
                foreach (OWLIndividualExpression pivotIdv in pivotIdvs)
                  foreach (OWLIndividualExpression differentIdvExpr in ontology.GetDifferentIndividuals(pivotIdv))
                  {
                      OWLDifferentIndividuals inference = new OWLDifferentIndividuals(new List<OWLIndividualExpression> { pivotIdv, differentIdvExpr }) { IsInference=true };
                      inference.GetXML();
                      inferences.Add(new OWLInference(rulename, inference));
                  }
            }

            return inferences;
        }
    }
}