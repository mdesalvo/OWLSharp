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
public class OWLSchemaEquivalentClassesEntailmentTest
{
    #region Tests
    [TestMethod]
    public void ShouldEntailEquivalentClassesCase()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Mankind"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Humans"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/EarthMan")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Mankind")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Humans"))]),
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Humans")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/EarthMan"))])
            ]
        };
        List<OWLInference> inferences = OWLSchemaEquivalentClassesEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLEquivalentClasses inf
                                          && string.Equals(inf.ClassExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Mankind")
                                          && string.Equals(inf.ClassExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/EarthMan")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLEquivalentClasses inf1
                                          && string.Equals(inf1.ClassExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Humans")
                                          && string.Equals(inf1.ClassExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Mankind")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLEquivalentClasses inf2
                                          && string.Equals(inf2.ClassExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/EarthMan")
                                          && string.Equals(inf2.ClassExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Humans")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLEquivalentClasses inf3
                                          && string.Equals(inf3.ClassExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/EarthMan")
                                          && string.Equals(inf3.ClassExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Mankind")));
    }

    [TestMethod]
    public void ShouldEntailEquivalentClassesFromMutualSubClassOfCase()
    {
        //Car, Automobile and Motorcar include each other through a cycle of inclusions, while Vehicle only includes Car
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://example.org/Car"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://example.org/Automobile"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://example.org/Motorcar"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://example.org/Vehicle")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("http://example.org/Car")), new OWLClass(new RDFResource("http://example.org/Automobile"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("http://example.org/Automobile")), new OWLClass(new RDFResource("http://example.org/Motorcar"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("http://example.org/Motorcar")), new OWLClass(new RDFResource("http://example.org/Car"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("http://example.org/Car")), new OWLClass(new RDFResource("http://example.org/Vehicle")))
            ]
        };
        List<OWLInference> inferences = OWLSchemaEquivalentClassesEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        //Every ordered pair of the cycle is equivalent, Vehicle with none of them
        Assert.HasCount(6, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference && inf.Axiom is OWLEquivalentClasses));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLEquivalentClasses inf
                                          && string.Equals(inf.ClassExpressions[0].GetIRI().ToString(), "http://example.org/Car")
                                          && string.Equals(inf.ClassExpressions[1].GetIRI().ToString(), "http://example.org/Automobile")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLEquivalentClasses inf
                                          && string.Equals(inf.ClassExpressions[0].GetIRI().ToString(), "http://example.org/Car")
                                          && string.Equals(inf.ClassExpressions[1].GetIRI().ToString(), "http://example.org/Motorcar")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLEquivalentClasses inf
                                          && string.Equals(inf.ClassExpressions[0].GetIRI().ToString(), "http://example.org/Automobile")
                                          && string.Equals(inf.ClassExpressions[1].GetIRI().ToString(), "http://example.org/Motorcar")));
        Assert.IsFalse(inferences.Any(i => i.Axiom is OWLEquivalentClasses inf
                                           && inf.ClassExpressions.Any(cex => string.Equals(cex.GetIRI().ToString(), "http://example.org/Vehicle"))));
    }

    [TestMethod]
    public void ShouldNotEntailEquivalentClassesFromOneWaySubClassOfCase()
    {
        //Car is included in Vehicle, which is not included in Car
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://example.org/Car"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://example.org/Vehicle")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("http://example.org/Car")), new OWLClass(new RDFResource("http://example.org/Vehicle"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("http://example.org/Car")), new OWLClass(new RDFResource("http://example.org/Car")))
            ]
        };
        List<OWLInference> inferences = OWLSchemaEquivalentClassesEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        //Neither the one-way inclusion nor the reflexive one makes an equivalence
        Assert.IsEmpty(inferences);
    }
    #endregion
}