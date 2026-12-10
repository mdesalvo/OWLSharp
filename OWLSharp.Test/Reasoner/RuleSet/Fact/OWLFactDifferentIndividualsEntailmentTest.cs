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
using OWLSharp.Reasoner;
using RDFSharp.Model;
using System.Collections.Generic;
using System.Linq;

namespace OWLSharp.Test.Reasoner;

[TestClass]
public class OWLDifferentIndividualEntailmentTest
{
    #region Tests
    [TestMethod]
    public void ShouldEntailDifferentIndividualsCase()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")))
            ],
            AssertionAxioms = [
                new OWLDifferentIndividuals([
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))
                ])
            ]
        };
        List<OWLInference> inferences = OWLFactDifferentIndividualsEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
    }

    [TestMethod]
    public void ShouldEntailDifferentIndividualsOnUndeclaredIndividualsCase()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLDifferentIndividuals([
                    new OWLNamedIndividual(new RDFResource("http://example.org/a")),
                    new OWLNamedIndividual(new RDFResource("http://example.org/b")),
                    new OWLAnonymousIndividual("x")
                ])
            ]
        };
        List<OWLInference> inferences = OWLFactDifferentIndividualsEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.HasCount(6, inferences);
        Assert.IsTrue(inferences.Any(inf => inf.Axiom is OWLDifferentIndividuals diffIdvs
                                            && string.Equals(diffIdvs.IndividualExpressions[0].GetIRI().ToString(), "bnode:x")
                                            && string.Equals(diffIdvs.IndividualExpressions[1].GetIRI().ToString(), "http://example.org/a")));
    }
    #endregion
}