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
using System;
using System.Collections.Generic;

namespace OWLSharp.Test.Reasoner;

[TestClass]
public class OWLFactTransitiveObjectPropertyEntailmentTest
{
    #region Tests
    [TestMethod]
    public void ShouldEntailSimpleTransitiveObjectPropertiesCase()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jenny"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Helen")))
            ],
            ObjectPropertyAxioms = [
                new OWLTransitiveObjectProperty(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jenny"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jenny")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Helen")))
            ]
        };
        bool shouldAddMoreAsns = new Random().NextDouble() > 0.5;
        if (shouldAddMoreAsns)
        {
            ontology.AssertionAxioms.Add(new OWLObjectPropertyAssertion(
                new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Helen")),
                new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))));
            ontology.AssertionAxioms.Add(new OWLObjectPropertyAssertion(
                new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Helen")),
                new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))));
        }
        List<OWLInference> inferences = OWLFactTransitiveObjectPropertyEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
    }

    [TestMethod]
    public void ShouldEntailTransitiveObjectPropertyWithInverseTransitivePropertyCase()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jenny"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Helen")))
            ],
            ObjectPropertyAxioms = [
                new OWLTransitiveObjectProperty(new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jenny")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Helen")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jenny")))
            ]
        };
        List<OWLInference> inferences = OWLFactTransitiveObjectPropertyEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
    }

    [TestMethod]
    public void ShouldEntailTransitiveObjectPropertyWithInverseObjectAssertionCase()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jenny"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Helen")))
            ],
            ObjectPropertyAxioms = [
                new OWLTransitiveObjectProperty(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jenny"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jenny")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Helen")))
            ]
        };
        bool shouldAddMoreAsns = new Random().NextDouble() > 0.5;
        if (shouldAddMoreAsns)
        {
            ontology.AssertionAxioms.Add(new OWLObjectPropertyAssertion(
                new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Helen")),
                new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))));
            ontology.AssertionAxioms.Add(new OWLObjectPropertyAssertion(
                new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Helen"))));
        }
        List<OWLInference> inferences = OWLFactTransitiveObjectPropertyEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
    }

    [TestMethod]
    public void ShouldEntailTransitiveObjectPropertyWithInverseTransitivePropertyAndInverseObjectAssertionCase()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jenny"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Helen")))
            ],
            ObjectPropertyAxioms = [
                new OWLTransitiveObjectProperty(new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jenny"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jenny")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Helen")))
            ]
        };
        bool shouldAddMoreAsns = new Random().NextDouble() > 0.5;
        if (shouldAddMoreAsns)
        {
            ontology.AssertionAxioms.Add(new OWLObjectPropertyAssertion(
                new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Helen")),
                new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))));
            ontology.AssertionAxioms.Add(new OWLObjectPropertyAssertion(
                new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Helen"))));
        }
        List<OWLInference> inferences = OWLFactTransitiveObjectPropertyEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
    }

    [TestMethod]
    public void ShouldEntailTransitiveObjectPropertyWithSourceIndividualOfManyAssertionsCase()
    {
        //Mark is the source of 2 assertions, each with its own instance of the individual (#139)
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLTransitiveObjectProperty(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Helen")))
            ]
        };
        List<OWLInference> inferences = OWLFactTransitiveObjectPropertyEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.Exists(inf => inf.Axiom is OWLObjectPropertyAssertion asn
                                                && asn.SourceIndividualExpression.GetIRI().Equals(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))
                                                && asn.TargetIndividualExpression.GetIRI().Equals(new RDFResource("http://xmlns.com/foaf/0.1/Helen"))));
    }
    #endregion
}