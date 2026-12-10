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
public class OWLSubDataPropertyOfAnalysisTest
{
    #region Tests
    [TestMethod]
    public void ShouldNotAnalyzeSubDataPropertyOfMutualSubDataPropertyOfCase()
    {
        //Mutual SubDataPropertyOf is a common, deliberate idiom for expressing property equivalence without an
        //explicit EquivalentDataProperties axiom: it is redundant, not contradictory, so it must not be flagged at all
        OWLOntology ontology = new OWLOntology
        {
            DataPropertyAxioms = [
                new OWLSubDataPropertyOf(
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                    new OWLDataProperty(new RDFResource("ex:age")) ),
                new OWLSubDataPropertyOf(
                    new OWLDataProperty(new RDFResource("ex:age")),
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE))
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:age")))
            ]
        };
        List<OWLIssue> issues = OWLSubDataPropertyOfAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.IsEmpty(issues);
    }

    [TestMethod]
    public void ShouldNotAnalyzeSubDataPropertyOfEquivalentDataPropertiesCase()
    {
        //SubDataPropertyOf restating one direction of an already-declared EquivalentDataProperties is redundant, not contradictory
        OWLOntology ontology = new OWLOntology
        {
            DataPropertyAxioms = [
                new OWLSubDataPropertyOf(
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                    new OWLDataProperty(new RDFResource("ex:age")) ),
                new OWLEquivalentDataProperties([
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                    new OWLDataProperty(new RDFResource("ex:age")) ])
            ],
            DeclarationAxioms = [
                new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:age")))
            ]
        };
        List<OWLIssue> issues = OWLSubDataPropertyOfAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.IsEmpty(issues);
    }

    [TestMethod]
    public void ShouldAnalyzeSubDataPropertyOfDisjointDataPropertiesCase()
    {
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
        List<OWLIssue> issues = OWLSubDataPropertyOfAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, OWLSubDataPropertyOfAnalysis.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, OWLSubDataPropertyOfAnalysis.rulesugg)));
    }
    #endregion
}