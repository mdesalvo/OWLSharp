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

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using OWLSharp.Validator;
using RDFSharp.Model;

namespace OWLSharp.Test.Validator;

[TestClass]
public class OWLValidatorTest
{
    #region Tests
    [TestMethod]
    public void ShouldCreateValidator()
    {
        OWLValidator validator = new OWLValidator();

        Assert.IsNotNull(validator);
        Assert.IsEmpty(validator.Rules);

        validator.AddRule(OWLEnums.OWLValidatorRules.AsymmetricObjectPropertyAnalysis);
        Assert.HasCount(1, validator.Rules);
    }

    [TestMethod]
    public async Task ShouldAnalyzeAsymmetricObjectPropertyAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")))
            ],
            ObjectPropertyAxioms = [
                new OWLAsymmetricObjectProperty(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/kicks")))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/kicks")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/kicks")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/kicks")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [ OWLEnums.OWLValidatorRules.AsymmetricObjectPropertyAnalysis, OWLEnums.OWLValidatorRules.AsymmetricObjectPropertyAnalysis ] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLAsymmetricObjectPropertyAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLAsymmetricObjectPropertyAnalysis.rulesugg2)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeIrreflexiveObjectPropertyAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/friendOf"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")))
            ],
            ObjectPropertyAxioms = [
                new OWLIrreflexiveObjectProperty(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/friendOf")))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/friendOf")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/friendOf")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/friendOf")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [ OWLEnums.OWLValidatorRules.IrreflexiveObjectPropertyAnalysis ] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLIrreflexiveObjectPropertyAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLIrreflexiveObjectPropertyAnalysis.rulesugg2)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeDeprecatedTermsAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            AnnotationAxioms = [
                new OWLAnnotationAssertion(
                    new OWLAnnotationProperty(RDFVocabulary.OWL.DEPRECATED),
                    new RDFResource("http://xmlns.com/foaf/0.1/Person"),
                    new OWLLiteral(RDFTypedLiteral.True))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Person"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Organization")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [ OWLEnums.OWLValidatorRules.TermsDeprecationAnalysis ] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLTermsDeprecationAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Description, "Detected presence of deprecated class with IRI: 'http://xmlns.com/foaf/0.1/Person'")));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLTermsDeprecationAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldBeConsistentWithOnlyWarningIssuesAsync()
    {
        //A report carrying exclusively Warning-severity issues (no Error) must still be considered consistent
        OWLOntology ontology = new OWLOntology
        {
            AnnotationAxioms = [
                new OWLAnnotationAssertion(
                    new OWLAnnotationProperty(RDFVocabulary.OWL.DEPRECATED),
                    new RDFResource("http://xmlns.com/foaf/0.1/Person"),
                    new OWLLiteral(RDFTypedLiteral.True))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Person"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Organization")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [ OWLEnums.OWLValidatorRules.TermsDeprecationAnalysis ] };
        OWLValidatorReport report = await validator.ApplyToOntologyAsync(ontology);

        Assert.IsNotNull(report);
        Assert.IsTrue(report.Issues.Count > 0);
        Assert.IsTrue(report.Issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(report.IsConsistent);
    }

    [TestMethod]
    public async Task ShouldAnalyzeDisjointTermsAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Person"))),
                new OWLDeclaration(new OWLDatatype(new RDFResource("http://xmlns.com/foaf/0.1/Person")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [ OWLEnums.OWLValidatorRules.TermsDisjointnessAnalysis ] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLTermsDisjointnessAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Description, "Detected clash on terms disjointness for class with IRI: 'http://xmlns.com/foaf/0.1/Person'")));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLTermsDisjointnessAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeThingNothingAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLClass(RDFVocabulary.OWL.THING),
                    new OWLClass(RDFVocabulary.FOAF.PERSON))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(RDFVocabulary.OWL.THING)),
                new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.ThingNothingAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLThingNothingAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Description, "Detected class axioms causing reserved owl:Thing class to not be the root entity of the ontology")));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLThingNothingAnalysis.rulesuggT1)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeTopBottomAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(
                    new OWLObjectProperty(RDFVocabulary.OWL.TOP_OBJECT_PROPERTY),
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.OWL.TOP_OBJECT_PROPERTY)),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.TopBottomAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLTopBottomAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Description, "Detected object property axioms causing reserved owl:topObjectProperty property to not be the root object property of the ontology")));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLTopBottomAnalysis.rulesuggT1)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeDifferentIndividualsAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Marco")))
            ],
            AssertionAxioms = [
                new OWLDifferentIndividuals([
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))]),
                new OWLDifferentIndividuals([
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Marco"))]),
                new OWLSameIndividual([
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Marco")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))])
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.DifferentIndividualsAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLDifferentIndividualsAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLDifferentIndividualsAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeNegativeDataAssertionsAsync()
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
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.NegativeDataAssertionsAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLNegativeDataAssertionsAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLNegativeDataAssertionsAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeNegativeObjectAssertionsAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLNegativeObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.NegativeObjectAssertionsAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLNegativeObjectAssertionsAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLNegativeObjectAssertionsAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeDisjointUnionAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLClass(RDFVocabulary.FOAF.PERSON),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLClassAssertion(
                    new OWLClass(RDFVocabulary.FOAF.ORGANIZATION),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLClassAssertion(
                    new OWLClass(RDFVocabulary.FOAF.PERSON),
                    new OWLNamedIndividual(new RDFResource("ex:John")))
            ],
            ClassAxioms = [
                new OWLDisjointUnion(
                    new OWLClass(RDFVocabulary.FOAF.AGENT),
                    [ new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION) ])
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
                new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:John")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.DisjointUnionAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLDisjointUnionAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLDisjointUnionAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeDisjointClassesAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLDisjointClasses([
                    new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION) ]),
                new OWLSubClassOf(
                    new OWLClass(RDFVocabulary.FOAF.PERSON),
                    new OWLClass(RDFVocabulary.FOAF.ORGANIZATION))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
                new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.ORGANIZATION))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.DisjointClassesAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLDisjointClassesAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLDisjointClassesAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeObjectPropertyChainWithDefaultValidatorAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasUncle"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFather"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasBrother")))
            ],
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(
                    new OWLObjectPropertyChain([
                        new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFather")),
                        new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasBrother"))]),
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasUncle")))
            ]
        };
        //Every rule runs next to the chain: the top and bottom analysis walks the super properties of each property
        OWLValidatorReport report = await OWLValidator.Default.ApplyToOntologyAsync(ontology);

        //A regular chain on its own breaks no rule
        Assert.IsTrue(report.IsConsistent);
        Assert.IsTrue(report.Issues.TrueForAll(iss => !string.Equals(iss.RuleName, OWLObjectPropertyChainAnalysis.rulename)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeObjectPropertyChainAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasUncle"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFather"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasBrother")))
            ],
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(
                    new OWLObjectPropertyChain([
                        new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFather")),
                        new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasBroher"))]),
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasUncle"))),
                new OWLAsymmetricObjectProperty(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasUncle")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.ObjectPropertyChainAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLObjectPropertyChainAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLObjectPropertyChainAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeEquivalentClassesAsync()
    {
        //EquivalentClasses+SubClassOf on the same pair is intentionally NOT flagged (redundant, not contradictory) --
        //this fixture instead exercises the still-flagged EquivalentClasses+DisjointClasses combination (Warning: forces
        //the involved classes to be equivalent to owl:Nothing)
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION) ]),
                new OWLDisjointClasses([
                    new OWLClass(RDFVocabulary.FOAF.PERSON),
                    new OWLClass(RDFVocabulary.FOAF.ORGANIZATION) ])
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
                new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.ORGANIZATION))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.EquivalentClassesAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLEquivalentClassesAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLEquivalentClassesAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeSubClassOfSubClassAsync()
    {
        //Mutual SubClassOf on the same pair is intentionally NOT flagged (redundant, not contradictory) -- this fixture
        //instead exercises the still-flagged SubClassOf+DisjointClasses combination (Warning: forces the subclass to be
        //equivalent to owl:Nothing)
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLClass(RDFVocabulary.FOAF.PERSON),
                    new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)),
                new OWLDisjointClasses([
                    new OWLClass(RDFVocabulary.FOAF.PERSON),
                    new OWLClass(RDFVocabulary.FOAF.ORGANIZATION) ])
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
                new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.ORGANIZATION))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.SubClassOfAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLSubClassOfAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLSubClassOfAnalysis.rulesugg1)));
    }

    [TestMethod]
    public async Task ShouldNotAnalyzeSubClassOfNothingAfterReasoningAsync()
    {
        //Two disjoint classes: the reasoner entails owl:Nothing as subclass of both of them
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLDisjointClasses([
                    new OWLClass(new RDFResource("ex:A")), new OWLClass(new RDFResource("ex:B")) ])
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("ex:A"))),
                new OWLDeclaration(new OWLClass(new RDFResource("ex:B")))
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.TBoxClassEntailment, OWLEnums.OWLReasonerRules.TBoxDisjointClassesEntailment] };
        await reasoner.ApplyToOntologyAsync(ontology);

        //The entailed SubClassOf of owl:Nothing is not a modeling smell: the validator must not report it
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.SubClassOfAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.IsEmpty(issues);
        Assert.IsTrue(ontology.GetClassAxiomsOfType<OWLSubClassOf>().Any(sco => sco.SubClassExpression is OWLClass subClass
                                                                                 && subClass.GetIRI().Equals(RDFVocabulary.OWL.NOTHING)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeDisjointDataPropertiesAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLLiteral(new RDFTypedLiteral("36", RDFModelEnums.RDFDatatypes.XSD_INTEGER))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                    new OWLNamedIndividual(new RDFResource("ex:John")),
                    new OWLLiteral(new RDFTypedLiteral("32", RDFModelEnums.RDFDatatypes.XSD_INTEGER))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLLiteral(new RDFTypedLiteral("32", RDFModelEnums.RDFDatatypes.XSD_INTEGER))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(RDFVocabulary.FOAF.NAME),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLLiteral(new RDFPlainLiteral("Mark"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(RDFVocabulary.FOAF.NAME),
                    new OWLNamedIndividual(new RDFResource("ex:John")),
                    new OWLLiteral(new RDFPlainLiteral("John"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:age")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLLiteral(new RDFTypedLiteral("36", RDFModelEnums.RDFDatatypes.XSD_INTEGER))) //conflicts with foaf:age
            ],
            DataPropertyAxioms = [
                new OWLDisjointDataProperties([
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                    new OWLDataProperty(RDFVocabulary.FOAF.NAME),
                    new OWLDataProperty(new RDFResource("ex:age")) ])
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
                new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.NAME)),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:age"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:John")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.DisjointDataPropertiesAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLDisjointDataPropertiesAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLDisjointDataPropertiesAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldNotReportDisjointDataPropertiesForAssertionStatedTwiceAsync()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareDataPropertyAxiom(new OWLDisjointDataProperties([new OWLDataProperty(RDFVocabulary.FOAF.AGE), new OWLDataProperty(RDFVocabulary.FOAF.NAME)]));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.FOAF.AGE), new OWLNamedIndividual(new RDFResource("ex:Mark")),
            new OWLLiteral(new RDFTypedLiteral("36", RDFModelEnums.RDFDatatypes.XSD_INTEGER))));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.FOAF.AGE), new OWLNamedIndividual(new RDFResource("ex:Mark")),
            new OWLLiteral(new RDFTypedLiteral("36", RDFModelEnums.RDFDatatypes.XSD_INTEGER))));
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.DisjointDataPropertiesAnalysis] };

        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        //One fact stated twice is one fact: no two disjoint properties relate Mark to 36
        Assert.IsEmpty(issues);
        Assert.HasCount(1, ontology.AssertionAxioms);
    }

    [TestMethod]
    public async Task ShouldAnalyzeDisjointObjectPropertiesAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLNamedIndividual(new RDFResource("ex:John")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.FOAF.AGENT),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.FOAF.AGENT),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLNamedIndividual(new RDFResource("ex:Lenny"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.FOAF.AGENT),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:John"))) //conflicts with foaf:knows
            ],
            ObjectPropertyAxioms = [
                new OWLDisjointObjectProperties([
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLObjectProperty(RDFVocabulary.FOAF.AGENT) ])
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.AGENT)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:John"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Lenny")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.DisjointObjectPropertiesAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLDisjointObjectPropertiesAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLDisjointObjectPropertiesAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeEquivalentDataPropertiesAsync()
    {
        //EquivalentDataProperties+SubDataPropertyOf on the same pair is intentionally NOT flagged (redundant, not
        //contradictory) -- this fixture instead exercises the still-flagged EquivalentDataProperties+DisjointDataProperties
        //combination (Warning: forces the involved properties to be equivalent to owl:bottomDataProperty)
        OWLOntology ontology = new OWLOntology
        {
            DataPropertyAxioms = [
                new OWLEquivalentDataProperties([
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                    new OWLDataProperty(new RDFResource("ex:age")) ]),
                new OWLDisjointDataProperties([
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                    new OWLDataProperty(new RDFResource("ex:age")) ])
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:age")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.EquivalentDataPropertiesAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLEquivalentDataPropertiesAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLEquivalentDataPropertiesAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeEquivalentObjectPropertiesAsync()
    {
        //EquivalentObjectProperties+SubObjectPropertyOf on the same pair is intentionally NOT flagged (redundant, not
        //contradictory) -- this fixture instead exercises the still-flagged EquivalentObjectProperties+DisjointObjectProperties
        //combination (Warning: forces the involved properties to be equivalent to owl:bottomObjectProperty)
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLEquivalentObjectProperties([
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLObjectProperty(new RDFResource("ex:knows")) ]),
                new OWLDisjointObjectProperties([
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLObjectProperty(new RDFResource("ex:knows")) ])
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:knows")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.EquivalentObjectPropertiesAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLEquivalentObjectPropertiesAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLEquivalentObjectPropertiesAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeSubDataPropertyOfAsync()
    {
        //Mutual SubDataPropertyOf on the same pair is intentionally NOT flagged (redundant, not contradictory) -- this
        //fixture instead exercises the still-flagged SubDataPropertyOf+DisjointDataProperties combination (Warning:
        //forces the sub-property to be equivalent to owl:bottomDataProperty)
        OWLOntology ontology = new OWLOntology
        {
            DataPropertyAxioms = [
                new OWLSubDataPropertyOf(
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                    new OWLDataProperty(new RDFResource("ex:age")) ),
                new OWLDisjointDataProperties([
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                    new OWLDataProperty(new RDFResource("ex:age")) ])
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:age")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.SubDataPropertyOfAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLSubDataPropertyOfAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLSubDataPropertyOfAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeSubObjectPropertyOfAsync()
    {
        //Mutual SubObjectPropertyOf on the same pair is intentionally NOT flagged (redundant, not contradictory) -- this
        //fixture instead exercises the still-flagged SubObjectPropertyOf+DisjointObjectProperties combination (Warning:
        //forces the sub-property to be equivalent to owl:bottomObjectProperty)
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLObjectProperty(new RDFResource("ex:knows")) ),
                new OWLDisjointObjectProperties([
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLObjectProperty(new RDFResource("ex:knows")) ])
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:knows")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.SubObjectPropertyOfAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLSubObjectPropertyOfAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLSubObjectPropertyOfAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeHasKeyAsync()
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
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.HasKeyAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLHasKeyAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLHasKeyAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeClassAssertionsAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("ex:Cls1")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("ex:Cls2")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLClassAssertion(
                    new OWLObjectComplementOf(new OWLClass(new RDFResource("ex:Cls1"))),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))), //clashing with first class assertion
                new OWLClassAssertion(
                    new OWLObjectComplementOf(new OWLClass(new RDFResource("ex:Cls1"))),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLClassAssertion(
                    new OWLObjectComplementOf(new OWLClass(new RDFResource("ex:Cls2"))),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Cls1"))),
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Cls2"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Stiv")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.ClassAssertionAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLClassAssertionAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLClassAssertionAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeFunctionalDataPropertyAsync()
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
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.FunctionalDataPropertyAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLFunctionalDataPropertyAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLFunctionalDataPropertyAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeFunctionalObjectPropertyAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op1")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op1")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:John"))), //clash with first object assertion (because john and stiv are different idvs)
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op2")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op1")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLNamedIndividual(new RDFResource("ex:John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op2")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLNamedIndividual(new RDFResource("ex:John"))),
                new OWLDifferentIndividuals([
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLNamedIndividual(new RDFResource("ex:John")) ])
            ],
            ObjectPropertyAxioms = [
                new OWLFunctionalObjectProperty(new OWLObjectProperty(new RDFResource("ex:op1"))),
                new OWLFunctionalObjectProperty(new OWLObjectProperty(new RDFResource("ex:op2")))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:op1"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:op2"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:John")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.FunctionalObjectPropertyAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLFunctionalObjectPropertyAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLFunctionalObjectPropertyAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeInverseFunctionalObjectPropertyAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op1")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op1")),
                    new OWLNamedIndividual(new RDFResource("ex:John")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))), //clash with first object assertion (because john and stiv are different idvs)
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op2")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op1")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLNamedIndividual(new RDFResource("ex:John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op2")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLNamedIndividual(new RDFResource("ex:John"))),
                new OWLDifferentIndividuals([
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLNamedIndividual(new RDFResource("ex:John")) ])
            ],
            ObjectPropertyAxioms = [
                new OWLInverseFunctionalObjectProperty(new OWLObjectProperty(new RDFResource("ex:op1"))),
                new OWLInverseFunctionalObjectProperty(new OWLObjectProperty(new RDFResource("ex:op2")))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:op1"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:op2"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:John")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.InverseFunctionalObjectPropertyAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLInverseFunctionalObjectPropertyAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLInverseFunctionalObjectPropertyAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeDataPropertyDomainAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLObjectComplementOf(new OWLClass(new RDFResource("ex:Cls1"))), //ex:Mark is explicitly incompatible with domain of ex:dp1
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("ex:Cls1")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:dp1")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLLiteral(new RDFPlainLiteral("lit2"))),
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
                    new OWLLiteral(new RDFPlainLiteral("lit"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:dp1")),
                    new OWLNamedIndividual(new RDFResource("ex:Helen")),
                    new OWLLiteral(new RDFPlainLiteral("lit")))
            ],
            DataPropertyAxioms = [
                new OWLDataPropertyDomain(
                    new OWLDataProperty(new RDFResource("ex:dp1")),
                    new OWLClass(new RDFResource("ex:Cls1")))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Cls1"))),
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Cls2"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:dp1"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:dp2"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Helen")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.DataPropertyDomainAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLDataPropertyDomainAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLDataPropertyDomainAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeDataPropertyRangeAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:dp1")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLLiteral(new RDFTypedLiteral("hello", RDFModelEnums.RDFDatatypes.XSD_STRING))), //clashes with range of ex:dp1
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:dp2")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLLiteral(new RDFPlainLiteral("lit"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:dp1")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLLiteral(new RDFTypedLiteral("32", RDFModelEnums.RDFDatatypes.XSD_INTEGER))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:dp2")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLLiteral(new RDFPlainLiteral("lit"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:dp1")),
                    new OWLNamedIndividual(new RDFResource("ex:Helen")),
                    new OWLLiteral(new RDFTypedLiteral("43", RDFModelEnums.RDFDatatypes.XSD_INTEGER)))
            ],
            DataPropertyAxioms = [
                new OWLDataPropertyRange(
                    new OWLDataProperty(new RDFResource("ex:dp1")),
                    new OWLDatatype(RDFVocabulary.XSD.INTEGER))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:dp1"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:dp2"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Helen")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.DataPropertyRangeAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLDataPropertyRangeAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLDataPropertyRangeAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeObjectPropertyDomainAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLObjectComplementOf(new OWLClass(new RDFResource("ex:Cls1"))), //ex:Mark is explicitly incompatible with domain of ex:op1
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("ex:Cls1")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op1")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op2")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op1")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLNamedIndividual(new RDFResource("ex:Helen"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op2")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLNamedIndividual(new RDFResource("ex:John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op1")),
                    new OWLNamedIndividual(new RDFResource("ex:Helen")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")))
            ],
            ObjectPropertyAxioms = [
                new OWLObjectPropertyDomain(
                    new OWLObjectProperty(new RDFResource("ex:op1")),
                    new OWLClass(new RDFResource("ex:Cls1")))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Cls1"))),
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Cls2"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:op1"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:op2"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:John"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Helen")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.ObjectPropertyDomainAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLObjectPropertyDomainAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLObjectPropertyDomainAnalysis.rulesugg)));
    }

    [TestMethod]
    public async Task ShouldAnalyzeObjectPropertyRangeAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLObjectComplementOf(new OWLClass(new RDFResource("ex:Cls1"))), //ex:Mark is explicitly incompatible with range of ex:op1
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("ex:Cls1")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op1")),
                    new OWLNamedIndividual(new RDFResource("ex:John")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op2")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op1")),
                    new OWLNamedIndividual(new RDFResource("ex:Helen")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op2")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLNamedIndividual(new RDFResource("ex:John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:op1")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Helen")))
            ],
            ObjectPropertyAxioms = [
                new OWLObjectPropertyRange(
                    new OWLObjectProperty(new RDFResource("ex:op1")),
                    new OWLClass(new RDFResource("ex:Cls1")))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Cls1"))),
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Cls2"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:op1"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:op2"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:John"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Helen")))
            ]
        };
        OWLValidator validator = new OWLValidator { Rules = [OWLEnums.OWLValidatorRules.ObjectPropertyRangeAnalysis] };
        List<OWLIssue> issues = (await validator.ApplyToOntologyAsync(ontology)).Issues;

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLObjectPropertyRangeAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLObjectPropertyRangeAnalysis.rulesugg)));
    }
    #endregion
}