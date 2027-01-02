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
using System.Linq;

namespace OWLSharp.Test.Validator;

[TestClass]
public class OWLTopBottomAnalysisTest
{
    #region Tests
    [TestMethod]
    public void ShouldAnalyzeTopBottomT1Case()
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
        List<OWLIssue> issues = OWLTopBottomAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLTopBottomAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Description, "Detected object property axioms causing reserved owl:topObjectProperty property to not be the root object property of the ontology")));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLTopBottomAnalysis.rulesuggT1)));
    }

    [TestMethod]
    public void ShouldAnalyzeTopBottomT2Case()
    {
        OWLOntology ontology = new OWLOntology
        {
            DataPropertyAxioms = [
                new OWLSubDataPropertyOf(
                    new OWLDataProperty(RDFVocabulary.OWL.TOP_DATA_PROPERTY),
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLDataProperty(RDFVocabulary.OWL.TOP_DATA_PROPERTY)),
                new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE))
            ]
        };
        List<OWLIssue> issues = OWLTopBottomAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLTopBottomAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Description, "Detected data property axioms causing reserved owl:topDataProperty property to not be the root data property of the ontology")));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLTopBottomAnalysis.rulesuggT2)));
    }

    [TestMethod]
    public void ShouldAnalyzeTopBottomB1Case()
    {
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLObjectProperty(RDFVocabulary.OWL.BOTTOM_OBJECT_PROPERTY))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.OWL.BOTTOM_OBJECT_PROPERTY)),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS))
            ]
        };
        List<OWLIssue> issues = OWLTopBottomAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLTopBottomAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Description, "Detected object property axioms causing reserved owl:bottomObjectProperty property to not be the bottom object property of the ontology")));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLTopBottomAnalysis.rulesuggB1)));
    }

    [TestMethod]
    public void ShouldAnalyzeTopBottomB2Case()
    {
        OWLOntology ontology = new OWLOntology
        {
            DataPropertyAxioms = [
                new OWLSubDataPropertyOf(
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                    new OWLDataProperty(RDFVocabulary.OWL.BOTTOM_DATA_PROPERTY))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLDataProperty(RDFVocabulary.OWL.BOTTOM_DATA_PROPERTY)),
                new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE))
            ]
        };
        List<OWLIssue> issues = OWLTopBottomAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLTopBottomAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Description, "Detected data property axioms causing reserved owl:bottomDataProperty property to not be the bottom data property of the ontology")));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLTopBottomAnalysis.rulesuggB2)));
    }

    [TestMethod]
    public void ShouldAnalyzeTopBottomB3Case()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.OWL.BOTTOM_OBJECT_PROPERTY),
                    new OWLNamedIndividual(new RDFResource("ex:Idv1")),
                    new OWLNamedIndividual(new RDFResource("ex:Idv2")))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Idv1"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Idv2"))),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.OWL.BOTTOM_OBJECT_PROPERTY))
            ]
        };
        List<OWLIssue> issues = OWLTopBottomAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLTopBottomAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Description, "Detected object property assertion having owl:bottomObjectProperty as predicate: this is not allowed")));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLTopBottomAnalysis.rulesuggB3)));
    }

    [TestMethod]
    public void ShouldAnalyzeTopBottomB4Case()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(RDFVocabulary.OWL.BOTTOM_DATA_PROPERTY),
                    new OWLNamedIndividual(new RDFResource("ex:Idv1")),
                    new OWLLiteral(new RDFPlainLiteral("hello")))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Idv1"))),
                new OWLDeclaration(new OWLDataProperty(RDFVocabulary.OWL.BOTTOM_DATA_PROPERTY))
            ]
        };
        List<OWLIssue> issues = OWLTopBottomAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLTopBottomAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Description, "Detected data property assertion having owl:bottomDataProperty as predicate: this is not allowed")));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLTopBottomAnalysis.rulesuggB4)));
    }

    [TestMethod]
    public void ShouldAnalyzeTopBottomRestrictions()
    {
        OWLClass c = new OWLClass(new RDFResource("ex:C"));
        OWLClass d = new OWLClass(new RDFResource("ex:D"));
        OWLClass thing = new OWLClass(RDFVocabulary.OWL.THING);
        OWLClass nothing = new OWLClass(RDFVocabulary.OWL.NOTHING);
        OWLObjectProperty op = new OWLObjectProperty(new RDFResource("ex:op"));
        OWLObjectProperty topObjectProperty = new OWLObjectProperty(RDFVocabulary.OWL.TOP_OBJECT_PROPERTY);
        OWLObjectProperty bottomObjectProperty = new OWLObjectProperty(RDFVocabulary.OWL.BOTTOM_OBJECT_PROPERTY);
        OWLDataProperty dp = new OWLDataProperty(new RDFResource("ex:dp"));
        OWLDataProperty bottomDataProperty = new OWLDataProperty(RDFVocabulary.OWL.BOTTOM_DATA_PROPERTY);
        OWLDatatype literal = new OWLDatatype(RDFVocabulary.RDFS.LITERAL);

        //Each case gives a class expression and the suggestions of the contradictions that an individual brings into it
        (string Title, OWLClassExpression Restriction, string[] Suggestions)[] cases =
        [
            ("some value of the bottom object property", new OWLObjectSomeValuesFrom(bottomObjectProperty, c), [OWLTopBottomAnalysis.rulesuggB5]),
            ("some value of its inverse", new OWLObjectSomeValuesFrom(new OWLObjectInverseOf(bottomObjectProperty), c), [OWLTopBottomAnalysis.rulesuggB5]),
            ("minimum of the bottom object property", new OWLObjectMinCardinality(bottomObjectProperty, 1), [OWLTopBottomAnalysis.rulesuggB5]),
            ("exact number of the bottom object property", new OWLObjectExactCardinality(bottomObjectProperty, 2, c), [OWLTopBottomAnalysis.rulesuggB5]),
            ("some value of the bottom data property", new OWLDataSomeValuesFrom(bottomDataProperty, literal), [OWLTopBottomAnalysis.rulesuggB5]),
            ("minimum of the bottom data property", new OWLDataMinCardinality(bottomDataProperty, 1), [OWLTopBottomAnalysis.rulesuggB5]),
            ("exact number of the bottom data property", new OWLDataExactCardinality(bottomDataProperty, 1, literal), [OWLTopBottomAnalysis.rulesuggB5]),
            ("some filler in owl:Nothing", new OWLObjectSomeValuesFrom(op, nothing), [OWLTopBottomAnalysis.rulesuggB6]),
            ("minimum of fillers in owl:Nothing", new OWLObjectMinCardinality(op, 1, nothing), [OWLTopBottomAnalysis.rulesuggB6]),
            ("exact number of fillers in owl:Nothing", new OWLObjectExactCardinality(op, 1, nothing), [OWLTopBottomAnalysis.rulesuggB6]),
            ("some value of the bottom object property in owl:Nothing", new OWLObjectSomeValuesFrom(bottomObjectProperty, nothing), [OWLTopBottomAnalysis.rulesuggB5, OWLTopBottomAnalysis.rulesuggB6]),
            ("no value of the top object property", new OWLObjectComplementOf(new OWLObjectSomeValuesFrom(topObjectProperty, thing)), [OWLTopBottomAnalysis.rulesuggT3]),
            ("operand of an intersection", new OWLObjectIntersectionOf([ d, new OWLObjectSomeValuesFrom(op, nothing) ]), [OWLTopBottomAnalysis.rulesuggB6]),

            //No contradiction
            ("zero values of the bottom object property", new OWLObjectExactCardinality(bottomObjectProperty, 0), []),
            ("zero values of the bottom data property", new OWLDataMinCardinality(bottomDataProperty, 0), []),
            ("zero fillers in owl:Nothing", new OWLObjectMinCardinality(op, 0, nothing), []),
            ("maximum of the bottom object property", new OWLObjectMaxCardinality(bottomObjectProperty, 1), []),
            ("only fillers in owl:Nothing", new OWLObjectAllValuesFrom(op, nothing), []),
            ("no value of the bottom object property", new OWLObjectComplementOf(new OWLObjectSomeValuesFrom(bottomObjectProperty, thing)), []),
            ("no value of the top object property in a class", new OWLObjectComplementOf(new OWLObjectSomeValuesFrom(topObjectProperty, c)), []),
            ("some value of other properties", new OWLObjectIntersectionOf([ new OWLObjectSomeValuesFrom(op, c), new OWLDataSomeValuesFrom(dp, literal) ]), [])
        ];

        foreach ((string title, OWLClassExpression restriction, string[] suggestions) in cases)
        {
            //The same restriction is written in the T-Box as well: its contradiction is told once
            OWLOntology ontology = new OWLOntology
            {
                ClassAxioms = [ new OWLSubClassOf(d, restriction) ],
                AssertionAxioms = [ new OWLClassAssertion(restriction, new OWLNamedIndividual(new RDFResource("ex:I"))) ]
            };
            List<OWLIssue> issues = OWLTopBottomAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));
            Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error && string.Equals(iss.RuleName, OWLTopBottomAnalysis.rulename)), title);
            Assert.AreEqual(string.Join(" ", suggestions), string.Join(" ", issues.Select(iss => iss.Suggestion)), title);

            //Without individuals the restriction is legal
            ontology.AssertionAxioms.Clear();
            Assert.IsEmpty(OWLTopBottomAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology)), title);
        }
    }

    [TestMethod]
    public void ShouldAnalyzeTopBottomRestrictionOfClass()
    {
        OWLClass c = new OWLClass(new RDFResource("ex:C"));
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [ new OWLSubClassOf(c, new OWLObjectSomeValuesFrom(new OWLObjectProperty(new RDFResource("ex:op")), new OWLClass(RDFVocabulary.OWL.NOTHING))) ],
            AssertionAxioms = [ new OWLClassAssertion(c, new OWLNamedIndividual(new RDFResource("ex:I"))) ]
        };
        List<OWLIssue> issues = OWLTopBottomAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLTopBottomAnalysis.rulesuggB6, issues[0].Suggestion);
    }
    #endregion
}