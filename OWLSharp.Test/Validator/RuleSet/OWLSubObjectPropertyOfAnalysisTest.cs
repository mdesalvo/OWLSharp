/*
  Copyright 2014-2026 Marco De Salvo
  Licensed under the Apache License, Version 2.0 (the "License");
  you may not use this file except in compliance with the License.
  You may obtain a copy of the License at
    http://www.apache.org/licenses/LICENSE-2.0
  Unless required by applicable law or agreed to in writing, software
  distributed under the License is distributed on an "AS IS" BASIS,
  WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
  See the License for the specific languKNOWS governing permissions and
  limitations under the License.
*/

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using OWLSharp.Validator;
using RDFSharp.Model;
using System.Collections.Generic;

namespace OWLSharp.Test.Validator;

[TestClass]
public class OWLSubObjectPropertyOfAnalysisTest
{
    #region Tests
    [TestMethod]
    public void ShouldNotAnalyzeSubObjectPropertyOfMutualSubObjectPropertyOfCase()
    {
        //Mutual SubObjectPropertyOf is a common, deliberate idiom for expressing property equivalence without an
        //explicit EquivalentObjectProperties axiom: it is redundant, not contradictory, so it must not be flagged at all
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLObjectProperty(new RDFResource("ex:knows")) ),
                new OWLSubObjectPropertyOf(
                    new OWLObjectProperty(new RDFResource("ex:knows")),
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:knows")))
            ]
        };
        List<OWLIssue> issues = OWLSubObjectPropertyOfAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.IsEmpty(issues);
    }

    [TestMethod]
    public void ShouldNotAnalyzeSubObjectPropertyOfEquivalentObjectPropertiesCase()
    {
        //SubObjectPropertyOf restating one direction of an already-declared EquivalentObjectProperties is redundant, not contradictory
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLObjectProperty(new RDFResource("ex:knows")) ),
                new OWLEquivalentObjectProperties([
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLObjectProperty(new RDFResource("ex:knows")) ])
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:knows")))
            ]
        };
        List<OWLIssue> issues = OWLSubObjectPropertyOfAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.IsEmpty(issues);
    }

    [TestMethod]
    public void ShouldAnalyzeSubObjectPropertyOfDisjointObjectPropertiesCase()
    {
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
        List<OWLIssue> issues = OWLSubObjectPropertyOfAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLSubObjectPropertyOfAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLSubObjectPropertyOfAnalysis.rulesugg)));
    }
    #endregion
}