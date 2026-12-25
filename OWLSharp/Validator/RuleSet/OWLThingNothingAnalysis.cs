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

namespace OWLSharp.Validator
{
    /// <summary>
    /// <para>W3C OWL2 RL/RDF: cls-thing, cls-nothing1 (owl:Thing/owl:Nothing root/bottom-position checks), cls-nothing2 (individuals in owl:Nothing check)</para>
    /// </summary>
    internal static class OWLThingNothingAnalysis
    {
        internal static readonly string rulename = nameof(OWLEnums.OWLValidatorRules.ThingNothingAnalysis);
        internal const string rulesuggT1 = "There should not be any direct or indirect SubClassOf axioms having reserved owl:Thing class in position of subclass: this class should be the root entity!";
        internal const string rulesuggN1 = "There should not be any direct or indirect SubClassOf axioms having reserved owl:Nothing class in position of superclass: this class should be the bottom entity!";
        internal const string rulesuggN2 = "There should not be any direct or indirect ClassAssertion axioms having reserved owl:Nothing class: this class cannot contain individuals by design!";

        internal static List<OWLIssue> ExecuteRule(OWLOntology ontology, OWLKnowledgeContext knowledgeContext)
        {
            List<OWLIssue> issues = new List<OWLIssue>();

            if (knowledgeContext.GetSuperClassesView(RDFVocabulary.OWL.THING.ToEntity<OWLClass>()).Count > 0)
                issues.Add(new OWLIssue(
                    OWLEnums.OWLIssueSeverity.Warning,
                    rulename,
                    "Detected class axioms causing reserved owl:Thing class to not be the root entity of the ontology",
                    rulesuggT1));

            if (knowledgeContext.GetTBoxView(RDFVocabulary.OWL.NOTHING.ToEntity<OWLClass>()).SubClsExprs.Count > 0)
                issues.Add(new OWLIssue(
                    OWLEnums.OWLIssueSeverity.Warning,
                    rulename,
                    "Detected class axioms causing reserved owl:Nothing class to not be the bottom entity of the ontology",
                    rulesuggN1));

            //One member is enough to violate owl:Nothing: the individuals equal to it would tell nothing more
            if (ontology.GetIndividualsOf(RDFVocabulary.OWL.NOTHING.ToEntity<OWLClass>(), false, knowledgeContext).Count > 0)
                issues.Add(new OWLIssue(
                    OWLEnums.OWLIssueSeverity.Error,
                    rulename,
                    "Violated owl:Nothing class having individuals",
                    rulesuggN2));

            return issues;
        }
    }
}