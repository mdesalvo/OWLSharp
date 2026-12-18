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

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using OWLSharp.Validator;
using RDFSharp.Model;
using System.Collections.Generic;

namespace OWLSharp.Test.Validator;

[TestClass]
public class OWLNegativeDataAssertionsAnalysisTest
{
    #region Tests
    [TestMethod]
    public void ShouldAnalyzeNegativeDataAssertionsCase()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")))
            ],
            AssertionAxioms = [
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLLiteral(new RDFTypedLiteral("36", RDFModelEnums.RDFDatatypes.XSD_INTEGER))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")),
                    new OWLLiteral(new RDFTypedLiteral("36", RDFModelEnums.RDFDatatypes.XSD_INTEGER))),
                new OWLNegativeDataPropertyAssertion(
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLLiteral(new RDFTypedLiteral("36", RDFModelEnums.RDFDatatypes.XSD_INTEGER)))
            ]
        };
        List<OWLIssue> issues = OWLNegativeDataAssertionsAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLNegativeDataAssertionsAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLNegativeDataAssertionsAnalysis.rulesugg)));
    }

    [TestMethod]
    public void ShouldMeetTheDeniedValueUnderAnotherLiteral()
    {
        OWLDataProperty dp = new OWLDataProperty(new RDFResource("ex:dp"));
        OWLNamedIndividual mark = new OWLNamedIndividual(new RDFResource("ex:Mark"));
        OWLLiteral shortPrice = new OWLLiteral(new RDFTypedLiteral("14.5", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
        OWLLiteral longPrice = new OWLLiteral(new RDFTypedLiteral("14.50", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [ new OWLNegativeDataPropertyAssertion(dp, mark, shortPrice), new OWLDataPropertyAssertion(dp, mark, longPrice) ]
        };
        Assert.HasCount(1, OWLNegativeDataAssertionsAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology)));
    }
    #endregion
}