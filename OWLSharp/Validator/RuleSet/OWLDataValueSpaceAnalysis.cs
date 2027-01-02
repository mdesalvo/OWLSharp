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
using OWLSharp.Reasoner;
using System.Collections.Generic;
using System.Linq;

namespace OWLSharp.Validator
{
    internal static class OWLDataValueSpaceAnalysis
    {
        internal static readonly string rulename = nameof(OWLEnums.OWLValidatorRules.DataValueSpaceAnalysis);
        internal const string rulesugg = "There should not be individuals violating DataSomeValuesFrom, DataMinCardinality or DataExactCardinality constraints: the data ranges and the denied values of the property leave them too few literals!";
        internal const string rulesugg2 = "There should not be individuals violating DataAllValuesFrom constraints within DataPropertyAssertion axioms!";

        internal static List<OWLIssue> ExecuteRule(OWLOntology ontology, OWLKnowledgeContext knowledgeContext)
        {
            List<OWLIssue> issues = new List<OWLIssue>();

            //ClassAssertion(DataMinCardinality(N,DP,DR),I) ^ [less than N values are allowed for DP on I] -> ERROR
            foreach (OWLABoxDataValueSpaceEntailment.MemberLiterals memberLiterals in OWLABoxDataValueSpaceEntailment.GetAllowedLiteralsOfMembers(ontology, knowledgeContext))
            {
                if (memberLiterals.AllowedLiterals.Count < memberLiterals.RequiredCount)
                    issues.Add(new OWLIssue(
                        OWLEnums.OWLIssueSeverity.Error,
                        rulename,
                        $"Individual '{memberLiterals.MemberIdv.GetIRI()}' requires at least {memberLiterals.RequiredCount} literals of data property '{memberLiterals.DataProperty.GetIRI()}' but its data ranges and its denied values leave {memberLiterals.AllowedLiterals.Count}",
                        rulesugg));
            }

            //ClassAssertion(DataAllValuesFrom(DP,DR),I) ^ DataPropertyAssertion(DP,I,LIT) ^ [LIT is not in DR] -> ERROR
            foreach (OWLDataAllValuesFrom allValuesFrom in knowledgeContext.GetClassExpressionsOfType<OWLDataAllValuesFrom>())
            {
                //Only the members of the restriction have their literals limited by it
                HashSet<long> memberIDs = new HashSet<long>(knowledgeContext.GetAssertedMembers(allValuesFrom).Select(idv => idv.GetIRI().PatternMemberID));
                foreach (OWLDataPropertyAssertion dpAsn in knowledgeContext.GetDataAssertions(allValuesFrom.DataProperty))
                {
                    if (memberIDs.Contains(dpAsn.IndividualExpression.GetIRI().PatternMemberID) && !ontology.CheckIsLiteralOf(allValuesFrom.DataRangeExpression, dpAsn.Literal))
                        issues.Add(new OWLIssue(
                            OWLEnums.OWLIssueSeverity.Error,
                            rulename,
                            $"Violated DataAllValuesFrom restriction with signature: '{allValuesFrom.GetXML()}' by assertion: '{dpAsn.GetXML()}'",
                            rulesugg2));
                }
            }

            return issues;
        }
    }
}