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
public class OWLHasKeyAnalysisTest
{
    #region Tests
    [TestMethod]
    public void ShouldAnalyzeObjectHasKeyCase()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Dad"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/isFatherOf"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glener"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glen"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Rose"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Abigail"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Henry")))
            ],
            KeyAxioms = [
                new OWLHasKey(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Dad")),
                    [ new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/isFatherOf")) ]
                )
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Dad")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glen"))
                ),
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Dad")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glener"))
                ),
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Dad")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Henry"))
                ),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/isFatherOf")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glen")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Rose"))
                ),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/isFatherOf")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glen")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Helen"))
                ),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/isFatherOf")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glener")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Abigail"))
                ),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/isFatherOf")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Henry")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Abigail"))
                ),
                new OWLDifferentIndividuals([
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Henry")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glener")) ]) //Will cause the validation error, since they conflict on computed key
            ]
        };
        List<OWLIssue> issues = OWLHasKeyAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLHasKeyAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLHasKeyAnalysis.rulesugg)));
    }

    [TestMethod]
    public void ShouldAnalyzeObjectHasKeyWithInversePropertyCase()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Child"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/isParentOf"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glen"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Rose"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Rosa")))
            ],
            KeyAxioms = [
                new OWLHasKey(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Child")),
                    [ new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/isParentOf"))) ]
                )
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Child")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Rose"))
                ),
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Child")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Rosa"))
                ),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/isParentOf")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glen")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Rose"))
                ),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/isParentOf")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glen")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Rosa"))
                ),
                new OWLDifferentIndividuals([
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Rose")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Rosa")) ]) //Will cause the validation error, since they conflict on computed key
            ]
        };
        List<OWLIssue> issues = OWLHasKeyAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLHasKeyAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLHasKeyAnalysis.rulesugg)));
    }

    [TestMethod]
    public void ShouldAnalyzeDataHasKeyCase()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Person"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFiscalCode"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glener"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glen"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Henry")))
            ],
            KeyAxioms = [
                new OWLHasKey(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Person")),
                    [ new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFiscalCode")) ]
                )
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Person")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glen"))
                ),
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Person")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glener"))
                ),
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Person")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Henry"))
                ),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFiscalCode")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glen")),
                    new OWLLiteral(new RDFPlainLiteral("GLN1"))
                ),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFiscalCode")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Henry")),
                    new OWLLiteral(new RDFPlainLiteral("HNR1"))
                ),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFiscalCode")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glener")),
                    new OWLLiteral(new RDFPlainLiteral("GLN1"))
                ),
                new OWLDifferentIndividuals([
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glen")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glener")) ]) //Will cause the validation error, since they conflict on computed key
            ]
        };
        List<OWLIssue> issues = OWLHasKeyAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLHasKeyAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLHasKeyAnalysis.rulesugg)));
    }

    [TestMethod]
    public void ShouldAnalyzeDataHasKeyOnThingCase()
    {
        //The key is given to owl:Thing, so it binds the individuals even though no class assertion names them
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLDataProperty(new RDFResource("http://example.org/hasSSN"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://example.org/Peter"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://example.org/Peter_Griffin")))
            ],
            KeyAxioms = [
                new OWLHasKey(new OWLClass(RDFVocabulary.OWL.THING), [ new OWLDataProperty(new RDFResource("http://example.org/hasSSN")) ])
            ],
            AssertionAxioms = [
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("http://example.org/hasSSN")),
                    new OWLNamedIndividual(new RDFResource("http://example.org/Peter")), new OWLLiteral(new RDFPlainLiteral("123-45-6789"))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("http://example.org/hasSSN")),
                    new OWLNamedIndividual(new RDFResource("http://example.org/Peter_Griffin")), new OWLLiteral(new RDFPlainLiteral("123-45-6789"))),
                new OWLDifferentIndividuals([ new OWLNamedIndividual(new RDFResource("http://example.org/Peter")),
                    new OWLNamedIndividual(new RDFResource("http://example.org/Peter_Griffin")) ])
            ]
        };
        List<OWLIssue> issues = OWLHasKeyAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
    }

    [TestMethod]
    public void ShouldCompareKeysByValue()
    {
        OWLDataProperty dp = new OWLDataProperty(new RDFResource("ex:dp"));
        OWLNamedIndividual mark = new OWLNamedIndividual(new RDFResource("ex:Mark"));
        OWLLiteral shortPrice = new OWLLiteral(new RDFTypedLiteral("14.5", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
        OWLLiteral longPrice = new OWLLiteral(new RDFTypedLiteral("14.50", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
        OWLNamedIndividual stiv = new OWLNamedIndividual(new RDFResource("ex:Stiv"));
        OWLClass person = new OWLClass(new RDFResource("ex:Person"));
        OWLOntology ontology = new OWLOntology
        {
            KeyAxioms = [ new OWLHasKey(person, [ dp ]) ],
            AssertionAxioms = [
                new OWLClassAssertion(person, mark), new OWLClassAssertion(person, stiv), new OWLDifferentIndividuals([ mark, stiv ]),
                //Mark has the value under 2 literals, which make one key value and not two
                new OWLDataPropertyAssertion(dp, mark, shortPrice), new OWLDataPropertyAssertion(dp, mark, longPrice), new OWLDataPropertyAssertion(dp, stiv, longPrice) ]
        };
        Assert.IsNotEmpty(OWLHasKeyAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology)));
    }
    #endregion
}