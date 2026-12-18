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
public class OWLABoxHasValueEntailmentTest
{
    #region Tests
    [TestMethod]
    public void ShouldEntailObjectHasValueCase()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://frede.gat/stuff#ClassWithValueRestriction"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://frede.gat/stuff#propObj"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemAny"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemDefinedByClassRestrictions")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLClass(new RDFResource("http://frede.gat/stuff#ClassWithValueRestriction")),
                    new OWLObjectHasValue(
                        new OWLObjectProperty(new RDFResource("http://frede.gat/stuff#propObj")),
                        new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemAny"))))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("http://frede.gat/stuff#ClassWithValueRestriction")),
                    new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemDefinedByClassRestrictions")))
            ]
        };
        List<OWLInference> inferences = OWLABoxHasValueEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf
                                          && string.Equals(inf.ObjectPropertyExpression.GetIRI().ToString(), "http://frede.gat/stuff#propObj")
                                          && string.Equals(inf.SourceIndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemDefinedByClassRestrictions")
                                          && string.Equals(inf.TargetIndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemAny")));
    }

    [TestMethod]
    public void ShouldEntailObjectHasValueWithInverseObjectHasValueCase()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://frede.gat/stuff#ClassWithValueRestriction"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://frede.gat/stuff#propObj"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemAny"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemDefinedByClassRestrictions")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLClass(new RDFResource("http://frede.gat/stuff#ClassWithValueRestriction")),
                    new OWLObjectHasValue(
                        new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("http://frede.gat/stuff#propObj"))),
                        new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemAny"))))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("http://frede.gat/stuff#ClassWithValueRestriction")),
                    new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemDefinedByClassRestrictions")))
            ]
        };
        List<OWLInference> inferences = OWLABoxHasValueEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf
                                          && string.Equals(inf.ObjectPropertyExpression.GetIRI().ToString(), "http://frede.gat/stuff#propObj")
                                          && string.Equals(inf.SourceIndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemAny")
                                          && string.Equals(inf.TargetIndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemDefinedByClassRestrictions")));
    }

    [TestMethod]
    public void ShouldEntailDataHasValueCase()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://frede.gat/stuff#ClassWithValueRestriction"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("http://frede.gat/stuff#propData"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemDefinedByClassRestrictions")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLClass(new RDFResource("http://frede.gat/stuff#ClassWithValueRestriction")),
                    new OWLDataHasValue(
                        new OWLDataProperty(new RDFResource("http://frede.gat/stuff#propData")),
                        new OWLLiteral(new RDFTypedLiteral("44", RDFModelEnums.RDFDatatypes.XSD_INTEGER))))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("http://frede.gat/stuff#ClassWithValueRestriction")),
                    new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemDefinedByClassRestrictions")))
            ]
        };
        List<OWLInference> inferences = OWLABoxHasValueEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDataPropertyAssertion inf
                                          && string.Equals(inf.DataProperty.GetIRI().ToString(), "http://frede.gat/stuff#propData")
                                          && string.Equals(inf.IndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemDefinedByClassRestrictions")
                                          && string.Equals(inf.Literal.GetLiteral().ToString(), "44^^http://www.w3.org/2001/XMLSchema#integer")));
    }
    [TestMethod]
    public void ShouldEntailObjectHasValueFromClassAssertionOfRestrictionCase()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://frede.gat/stuff#propObj"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemAny"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemDefinedByRestriction")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLObjectHasValue(
                        new OWLObjectProperty(new RDFResource("http://frede.gat/stuff#propObj")),
                        new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemAny"))),
                    new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemDefinedByRestriction")))
            ]
        };
        List<OWLInference> inferences = OWLABoxHasValueEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf
                                          && string.Equals(inf.ObjectPropertyExpression.GetIRI().ToString(), "http://frede.gat/stuff#propObj")
                                          && string.Equals(inf.SourceIndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemDefinedByRestriction")
                                          && string.Equals(inf.TargetIndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemAny")));
    }

    [TestMethod]
    public void ShouldEntailObjectHasValueFromClassAssertionOfInverseRestrictionCase()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://frede.gat/stuff#propObj"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemAny"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemDefinedByRestriction")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLObjectHasValue(
                        new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("http://frede.gat/stuff#propObj"))),
                        new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemAny"))),
                    new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemDefinedByRestriction")))
            ]
        };
        List<OWLInference> inferences = OWLABoxHasValueEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf
                                          && inf.ObjectPropertyExpression is OWLObjectProperty
                                          && string.Equals(inf.ObjectPropertyExpression.GetIRI().ToString(), "http://frede.gat/stuff#propObj")
                                          && string.Equals(inf.SourceIndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemAny")
                                          && string.Equals(inf.TargetIndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemDefinedByRestriction")));
    }

    [TestMethod]
    public void ShouldEntailDataHasValueFromClassAssertionOfRestrictionCase()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLDataProperty(new RDFResource("http://frede.gat/stuff#propData"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemDefinedByRestriction")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLDataHasValue(
                        new OWLDataProperty(new RDFResource("http://frede.gat/stuff#propData")),
                        new OWLLiteral(new RDFTypedLiteral("44", RDFModelEnums.RDFDatatypes.XSD_INTEGER))),
                    new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemDefinedByRestriction")))
            ]
        };
        List<OWLInference> inferences = OWLABoxHasValueEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDataPropertyAssertion inf
                                          && string.Equals(inf.DataProperty.GetIRI().ToString(), "http://frede.gat/stuff#propData")
                                          && string.Equals(inf.IndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemDefinedByRestriction")
                                          && string.Equals(inf.Literal.GetLiteral().ToString(), "44^^http://www.w3.org/2001/XMLSchema#integer")));
    }

    [TestMethod]
    public void ShouldEntailObjectHasValueReverseCase()
    {
        //cls-hv2: ObjectPropertyAssertion(P,x,v) ^ ObjectHasValue(P,v) [referenced] -> ClassAssertion(ObjectHasValue(P,v), x)
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://frede.gat/stuff#ClassWithValueRestriction"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://frede.gat/stuff#propObj"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemAny"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemUser")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLClass(new RDFResource("http://frede.gat/stuff#ClassWithValueRestriction")),
                    new OWLObjectHasValue(
                        new OWLObjectProperty(new RDFResource("http://frede.gat/stuff#propObj")),
                        new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemAny"))))
            ],
            AssertionAxioms = [
                //ItemUser already has the property pointing to ItemAny: it must be classified as ObjectHasValue(propObj, ItemAny)
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://frede.gat/stuff#propObj")),
                    new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemUser")),
                    new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemAny")))
            ]
        };
        List<OWLInference> inferences = OWLABoxHasValueEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLClassAssertion inf
                                          && inf.ClassExpression is OWLObjectHasValue ohv
                                          && string.Equals(ohv.ObjectPropertyExpression.GetIRI().ToString(), "http://frede.gat/stuff#propObj")
                                          && string.Equals(ohv.IndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemAny")
                                          && string.Equals(inf.IndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemUser")));
    }

    [TestMethod]
    public void ShouldEntailObjectHasValueReverseWithInverseObjectPropertyCase()
    {
        //cls-hv2 inverse: ObjectPropertyAssertion(P,v,x) ^ ObjectHasValue(inverse(P),v) [referenced] -> ClassAssertion(ObjectHasValue(inverse(P),v), x)
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://frede.gat/stuff#ClassWithValueRestriction"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://frede.gat/stuff#propObj"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemAny"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemUser")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLClass(new RDFResource("http://frede.gat/stuff#ClassWithValueRestriction")),
                    new OWLObjectHasValue(
                        new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("http://frede.gat/stuff#propObj"))),
                        new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemAny"))))
            ],
            AssertionAxioms = [
                //inverse(propObj)(ItemUser, ItemAny) means propObj(ItemAny, ItemUser): ItemAny is the source
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://frede.gat/stuff#propObj")),
                    new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemAny")),
                    new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemUser")))
            ]
        };
        List<OWLInference> inferences = OWLABoxHasValueEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLClassAssertion inf
                                          && inf.ClassExpression is OWLObjectHasValue ohv
                                          && ohv.ObjectPropertyExpression is OWLObjectInverseOf
                                          && string.Equals(inf.IndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemUser")));
    }

    [TestMethod]
    public void ShouldEntailDataHasValueReverseCase()
    {
        //cls-hv2 data: DataPropertyAssertion(DP,x,lit) ^ DataHasValue(DP,lit) [referenced] -> ClassAssertion(DataHasValue(DP,lit), x)
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://frede.gat/stuff#ClassWithValueRestriction"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("http://frede.gat/stuff#propData"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemUser")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLClass(new RDFResource("http://frede.gat/stuff#ClassWithValueRestriction")),
                    new OWLDataHasValue(
                        new OWLDataProperty(new RDFResource("http://frede.gat/stuff#propData")),
                        new OWLLiteral(new RDFTypedLiteral("44", RDFModelEnums.RDFDatatypes.XSD_INTEGER))))
            ],
            AssertionAxioms = [
                //ItemUser already has the data property set to 44: it must be classified as DataHasValue(propData, 44)
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("http://frede.gat/stuff#propData")),
                    new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemUser")),
                    new OWLLiteral(new RDFTypedLiteral("44", RDFModelEnums.RDFDatatypes.XSD_INTEGER)))
            ]
        };
        List<OWLInference> inferences = OWLABoxHasValueEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLClassAssertion inf
                                          && inf.ClassExpression is OWLDataHasValue dhv
                                          && string.Equals(dhv.DataProperty.GetIRI().ToString(), "http://frede.gat/stuff#propData")
                                          && string.Equals(dhv.Literal.GetLiteral().ToString(), "44^^http://www.w3.org/2001/XMLSchema#integer")
                                          && string.Equals(inf.IndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemUser")));
    }

    [TestMethod]
    public void ShouldEntailObjectHasValueReverseOnRestrictionNestedInComplementCase()
    {
        //#163: the restriction is written only under the complement asserted to the individual, which still gets its membership
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:p"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:a")))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:p")),
                    new OWLNamedIndividual(new RDFResource("ex:a")),
                    new OWLNamedIndividual(new RDFResource("ex:a"))),
                new OWLClassAssertion(
                    new OWLObjectComplementOf(new OWLObjectHasValue(new OWLObjectProperty(new RDFResource("ex:p")), new OWLNamedIndividual(new RDFResource("ex:a")))),
                    new OWLNamedIndividual(new RDFResource("ex:a")))
            ]
        };
        List<OWLInference> inferences = OWLABoxHasValueEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLClassAssertion inf
                                          && inf.ClassExpression is OWLObjectHasValue objHasValue
                                          && string.Equals(objHasValue.IndividualExpression.GetIRI().ToString(), "ex:a")
                                          && string.Equals(inf.IndividualExpression.GetIRI().ToString(), "ex:a")));
    }

    [TestMethod]
    public void ShouldEntailDataHasValueReverseOnRestrictionNestedInIntersectionCase()
    {
        //#163: the restriction is written only inside an intersection, which still makes it referenced
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("ex:A"))),
                new OWLDeclaration(new OWLClass(new RDFResource("ex:B"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:dp"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:a")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLObjectIntersectionOf([
                        new OWLClass(new RDFResource("ex:A")),
                        new OWLDataHasValue(new OWLDataProperty(new RDFResource("ex:dp")), new OWLLiteral(new RDFPlainLiteral("v"))) ]),
                    new OWLClass(new RDFResource("ex:B")))
            ],
            AssertionAxioms = [
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:dp")),
                    new OWLNamedIndividual(new RDFResource("ex:a")),
                    new OWLLiteral(new RDFPlainLiteral("v")))
            ]
        };
        List<OWLInference> inferences = OWLABoxHasValueEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLClassAssertion inf
                                          && inf.ClassExpression is OWLDataHasValue
                                          && string.Equals(inf.IndividualExpression.GetIRI().ToString(), "ex:a")));
    }

    [TestMethod]
    public void ShouldEntailObjectHasValueThroughSubClassChainCase()
    {
        //The individual of a class two steps under the restriction is bound at once, without waiting for its intermediate membership
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("ex:A"))),
                new OWLDeclaration(new OWLClass(new RDFResource("ex:B"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:p"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:a"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:v")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:A")), new OWLClass(new RDFResource("ex:B"))),
                new OWLSubClassOf(
                    new OWLClass(new RDFResource("ex:B")),
                    new OWLObjectHasValue(new OWLObjectProperty(new RDFResource("ex:p")), new OWLNamedIndividual(new RDFResource("ex:v"))))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:A")), new OWLNamedIndividual(new RDFResource("ex:a")))
            ]
        };
        List<OWLInference> inferences = OWLABoxHasValueEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf
                                          && string.Equals(inf.ObjectPropertyExpression.GetIRI().ToString(), "ex:p")
                                          && string.Equals(inf.SourceIndividualExpression.GetIRI().ToString(), "ex:a")
                                          && string.Equals(inf.TargetIndividualExpression.GetIRI().ToString(), "ex:v")));
    }

    [TestMethod]
    public void ShouldMeetTheRequiredValueUnderAnotherLiteral()
    {
        OWLDataProperty dp = new OWLDataProperty(new RDFResource("ex:dp"));
        OWLNamedIndividual mark = new OWLNamedIndividual(new RDFResource("ex:Mark"));
        OWLLiteral shortPrice = new OWLLiteral(new RDFTypedLiteral("14.5", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
        OWLLiteral longPrice = new OWLLiteral(new RDFTypedLiteral("14.50", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [ new OWLSubClassOf(new OWLDataHasValue(dp, shortPrice), new OWLClass(new RDFResource("ex:C"))) ],
            AssertionAxioms = [ new OWLDataPropertyAssertion(dp, mark, longPrice) ]
        };
        Assert.IsTrue(OWLABoxHasValueEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology)).Exists(inference => inference.Axiom is OWLClassAssertion { ClassExpression: OWLDataHasValue }));
    }
    #endregion
}