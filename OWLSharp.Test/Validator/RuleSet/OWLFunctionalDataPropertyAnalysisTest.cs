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
public class OWLFunctionalDataPropertyAnalysisTest
{
    #region Tests
    [TestMethod]
    public void ShouldAnalyzeFunctionalDataProperty()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:dp1")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLLiteral(new RDFPlainLiteral("lit"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:dp1")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLLiteral(new RDFPlainLiteral("lit2"))), //clash with first data assertion
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:dp2")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLLiteral(new RDFPlainLiteral("lit"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:dp1")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLLiteral(new RDFPlainLiteral("lit"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:dp2")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLLiteral(new RDFPlainLiteral("lit")))
            ],
            DataPropertyAxioms = [
                new OWLFunctionalDataProperty(new OWLDataProperty(new RDFResource("ex:dp1"))),
                new OWLFunctionalDataProperty(new OWLDataProperty(new RDFResource("ex:dp2")))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:dp1"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:dp2"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Stiv")))
            ]
        };
        List<OWLIssue> issues = OWLFunctionalDataPropertyAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLFunctionalDataPropertyAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLFunctionalDataPropertyAnalysis.rulesugg)));
    }

    [TestMethod]
    public void ShouldCountLiteralsOfTheSameValueOnce()
    {
        OWLDataProperty dp = new OWLDataProperty(new RDFResource("ex:dp"));
        OWLNamedIndividual mark = new OWLNamedIndividual(new RDFResource("ex:Mark"));
        OWLLiteral shortPrice = new OWLLiteral(new RDFTypedLiteral("14.5", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
        OWLLiteral longPrice = new OWLLiteral(new RDFTypedLiteral("14.50", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
        OWLOntology ontology = new OWLOntology
        {
            DataPropertyAxioms = [ new OWLFunctionalDataProperty(dp) ],
            AssertionAxioms = [ new OWLDataPropertyAssertion(dp, mark, shortPrice), new OWLDataPropertyAssertion(dp, mark, longPrice) ]
        };
        Assert.IsEmpty(OWLFunctionalDataPropertyAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology)));

        ontology.AssertionAxioms.Add(new OWLDataPropertyAssertion(dp, mark, new OWLLiteral(new RDFTypedLiteral("15", RDFModelEnums.RDFDatatypes.XSD_INTEGER))));
        Assert.HasCount(1, OWLFunctionalDataPropertyAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology)));
    }
    #endregion
}