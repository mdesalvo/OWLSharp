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
    internal static class OWLABoxMinCardinalityEntailment
    {
        internal static readonly string rulename = nameof(OWLEnums.OWLReasonerRules.ABoxMinCardinalityEntailment);

        internal static List<OWLInference> ExecuteRule(OWLOntology ontology, OWLKnowledgeContext knowledgeContext)
        {
            List<OWLInference> inferences = new List<OWLInference>();

            //A minimum cardinality is materialized wherever the ontology writes it, even nested in another class expression:
            //a complement of it asserted to an individual is met by the validator only if the restriction gets its members
            IEnumerable<OWLClassExpression> referencedMinCardinalities = knowledgeContext.GetClassExpressionsOfType<OWLObjectMinCardinality>()
                                                                                         .Concat<OWLClassExpression>(knowledgeContext.GetClassExpressionsOfType<OWLDataMinCardinality>());

            //ObjectMinCardinality(N,OP[,C]) ^ N fillers of OP [in C] for I, known to be different -> ClassAssertion(ObjectMinCardinality(N,OP[,C]),I)
            //DataMinCardinality(N,DP[,DR]) ^ N values of DP [in DR] for I -> ClassAssertion(DataMinCardinality(N,DP[,DR]),I)
            foreach (OWLClassExpression minCardinality in referencedMinCardinalities)
                //Whoever reaches the minimum is found by counting: names count apart only when stated different, literals only when their values differ
                foreach (OWLIndividualExpression memberIdv in ontology.GetIndividualsOf(minCardinality, false, knowledgeContext))
                {
                    OWLClassAssertion inference = new OWLClassAssertion(minCardinality) { IndividualExpression=memberIdv, IsInference=true };
                    inference.GetXML();
                    inferences.Add(new OWLInference(rulename, inference));
                }

            return inferences;
        }
    }
}