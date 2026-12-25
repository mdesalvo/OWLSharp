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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using OWLSharp.Validator;
using RDFSharp.Model;

namespace OWLSharp.Test.Ontology;

[TestClass]
public class OWLAssertionAxiomHelperTest
{
    #region Tests
    [TestMethod]
    public void ShouldGetAssertionAxioms()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(RDFVocabulary.FOAF.AGENT), new OWLNamedIndividual(new RDFResource("ex:Bob"))),
                new OWLDataPropertyAssertion(new OWLDataProperty(RDFVocabulary.FOAF.AGE), new OWLNamedIndividual(new RDFResource("ex:Bob")), new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER))),
                new OWLDifferentIndividuals([ new OWLNamedIndividual(new RDFResource("ex:Alice")), new OWLNamedIndividual(new RDFResource("ex:Bob")), new OWLNamedIndividual(new RDFResource("ex:Carl")) ]),
                new OWLNegativeDataPropertyAssertion(new OWLDataProperty(RDFVocabulary.FOAF.AGE), new OWLNamedIndividual(new RDFResource("ex:Bob")), new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER))),
                new OWLNegativeObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLNamedIndividual(new RDFResource("ex:Alice")), new OWLNamedIndividual(new RDFResource("ex:Bob"))),
                new OWLObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLNamedIndividual(new RDFResource("ex:Alice")), new OWLNamedIndividual(new RDFResource("ex:Bob"))),
                new OWLSameIndividual([ new OWLNamedIndividual(new RDFResource("ex:Alice")), new OWLNamedIndividual(new RDFResource("ex:Bob")), new OWLNamedIndividual(new RDFResource("ex:Carl")) ])
            ]
        };

        List<OWLClassAssertion> classAssertion = ontology.GetAssertionAxiomsOfType<OWLClassAssertion>();
        Assert.HasCount(1, classAssertion);

        List<OWLDataPropertyAssertion> dataPropertyAssertion = ontology.GetAssertionAxiomsOfType<OWLDataPropertyAssertion>();
        Assert.HasCount(1, dataPropertyAssertion);

        List<OWLDifferentIndividuals> differentIndividuals = ontology.GetAssertionAxiomsOfType<OWLDifferentIndividuals>();
        Assert.HasCount(1, differentIndividuals);

        List<OWLNegativeDataPropertyAssertion> negativeDataPropertyAssertion = ontology.GetAssertionAxiomsOfType<OWLNegativeDataPropertyAssertion>();
        Assert.HasCount(1, negativeDataPropertyAssertion);

        List<OWLNegativeObjectPropertyAssertion> negativeObjectPropertyAssertion = ontology.GetAssertionAxiomsOfType<OWLNegativeObjectPropertyAssertion>();
        Assert.HasCount(1, negativeObjectPropertyAssertion);

        List<OWLObjectPropertyAssertion> objectPropertyAssertion = ontology.GetAssertionAxiomsOfType<OWLObjectPropertyAssertion>();
        Assert.HasCount(1, objectPropertyAssertion);

        List<OWLSameIndividual> sameIndividual = ontology.GetAssertionAxiomsOfType<OWLSameIndividual>();
        Assert.HasCount(1, sameIndividual);

        Assert.IsEmpty((null as OWLOntology).GetAssertionAxiomsOfType<OWLClassAssertion>());
    }

    [TestMethod]
    public async Task ShouldDeclareAssertionAxiomAsync()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(
            new OWLClass(RDFVocabulary.FOAF.PERSON),
            new OWLNamedIndividual(new RDFResource("ex:Mark"))));

        Assert.HasCount(1, ontology.AssertionAxioms);
        Assert.IsTrue(ontology.CheckHasAssertionAxiom(new OWLClassAssertion(
            new OWLClass(RDFVocabulary.FOAF.PERSON),
            new OWLNamedIndividual(new RDFResource("ex:Mark")))));
        Assert.ThrowsExactly<OWLException>(() => ontology.DeclareAssertionAxiom<OWLAssertionAxiom>(null));

        ontology.DeclareAssertionAxiom(new OWLClassAssertion(
            new OWLClass(RDFVocabulary.FOAF.PERSON),
            new OWLNamedIndividual(new RDFResource("ex:Mark")))); //kept as a copy until the ontology is next used
        Assert.HasCount(2, ontology.AssertionAxioms);
        await ontology.DeduplicateAsync();
        Assert.HasCount(1, ontology.AssertionAxioms);
    }

    [TestMethod]
    public void ShouldGetSameIndividuals()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLSameIndividual([ new OWLNamedIndividual(new RDFResource("ex:Idv1")), new OWLNamedIndividual(new RDFResource("ex:Idv2")), new OWLNamedIndividual(new RDFResource("ex:Idv3")) ]),
                new OWLSameIndividual([ new OWLNamedIndividual(new RDFResource("ex:Idv1")), new OWLNamedIndividual(new RDFResource("ex:Idv4")) ]),
                new OWLSameIndividual([ new OWLNamedIndividual(new RDFResource("ex:Idv2")), new OWLNamedIndividual(new RDFResource("ex:Idv5")) ])
            ]
        };

        List<OWLIndividualExpression> sameIndividualsOfIdv1 = ontology.GetSameIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv1")));
        Assert.HasCount(4, sameIndividualsOfIdv1);
        Assert.IsTrue(ontology.CheckIsSameIndividual(new OWLNamedIndividual(new RDFResource("ex:Idv1")), new OWLNamedIndividual(new RDFResource("ex:Idv2"))));
        Assert.IsTrue(ontology.CheckIsSameIndividual(new OWLNamedIndividual(new RDFResource("ex:Idv2")), new OWLNamedIndividual(new RDFResource("ex:Idv1"))));
        Assert.IsTrue(ontology.CheckIsSameIndividual(new OWLNamedIndividual(new RDFResource("ex:Idv1")), new OWLNamedIndividual(new RDFResource("ex:Idv4"))));
        Assert.IsTrue(ontology.CheckIsSameIndividual(new OWLNamedIndividual(new RDFResource("ex:Idv4")), new OWLNamedIndividual(new RDFResource("ex:Idv1"))));
        Assert.IsTrue(ontology.CheckIsSameIndividual(new OWLNamedIndividual(new RDFResource("ex:Idv2")), new OWLNamedIndividual(new RDFResource("ex:Idv4"))));
        Assert.IsTrue(ontology.CheckIsSameIndividual(new OWLNamedIndividual(new RDFResource("ex:Idv4")), new OWLNamedIndividual(new RDFResource("ex:Idv2"))));
        Assert.IsTrue(ontology.CheckIsSameIndividual(new OWLNamedIndividual(new RDFResource("ex:Idv2")), new OWLNamedIndividual(new RDFResource("ex:Idv5"))));
        Assert.IsTrue(ontology.CheckIsSameIndividual(new OWLNamedIndividual(new RDFResource("ex:Idv5")), new OWLNamedIndividual(new RDFResource("ex:Idv2"))));
        Assert.IsTrue(ontology.CheckIsSameIndividual(new OWLNamedIndividual(new RDFResource("ex:Idv4")), new OWLNamedIndividual(new RDFResource("ex:Idv5"))));
        Assert.IsTrue(ontology.CheckIsSameIndividual(new OWLNamedIndividual(new RDFResource("ex:Idv5")), new OWLNamedIndividual(new RDFResource("ex:Idv4"))));
        Assert.IsTrue(ontology.CheckIsSameIndividual(new OWLNamedIndividual(new RDFResource("ex:Idv1")), new OWLNamedIndividual(new RDFResource("ex:Idv5"))));
        Assert.IsTrue(ontology.CheckIsSameIndividual(new OWLNamedIndividual(new RDFResource("ex:Idv5")), new OWLNamedIndividual(new RDFResource("ex:Idv1"))));

        List<OWLIndividualExpression> sameIndividualsOfIdv2 = ontology.GetSameIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv2")));
        Assert.HasCount(4, sameIndividualsOfIdv2);

        List<OWLIndividualExpression> sameIndividualsOfIdv3 = ontology.GetSameIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv3")));
        Assert.HasCount(4, sameIndividualsOfIdv3);

        List<OWLIndividualExpression> sameIndividualsOfIdv4 = ontology.GetSameIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv4")));
        Assert.HasCount(4, sameIndividualsOfIdv4);

        Assert.IsEmpty(ontology.GetSameIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv6"))));
        Assert.IsEmpty(ontology.GetSameIndividuals(null));
        Assert.IsFalse(ontology.CheckIsSameIndividual(null, new OWLNamedIndividual(new RDFResource("ex:Idv1"))));
        Assert.IsFalse(ontology.CheckIsSameIndividual(new OWLNamedIndividual(new RDFResource("ex:Idv1")), null));
        Assert.IsFalse((null as OWLOntology).CheckIsSameIndividual(new OWLNamedIndividual(new RDFResource("ex:Idv1")), new OWLNamedIndividual(new RDFResource("ex:Idv2"))));
        Assert.IsEmpty((null as OWLOntology).GetSameIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv1"))));
    }

    [TestMethod]
    public void ShouldGetDifferentIndividuals()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLDifferentIndividuals([ new OWLNamedIndividual(new RDFResource("ex:Idv1")), new OWLNamedIndividual(new RDFResource("ex:Idv2")), new OWLNamedIndividual(new RDFResource("ex:Idv3")) ]),
                new OWLDifferentIndividuals([ new OWLNamedIndividual(new RDFResource("ex:Idv1")), new OWLNamedIndividual(new RDFResource("ex:Idv4")) ]),
                new OWLDifferentIndividuals([ new OWLNamedIndividual(new RDFResource("ex:Idv2")), new OWLNamedIndividual(new RDFResource("ex:Idv5")) ])
            ]
        };

        List<OWLIndividualExpression> differentIndividualsOfIdv1 = ontology.GetDifferentIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv1")));
        Assert.HasCount(3, differentIndividualsOfIdv1);
        Assert.IsTrue(ontology.CheckAreDifferentIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv1")), new OWLNamedIndividual(new RDFResource("ex:Idv2"))));
        Assert.IsTrue(ontology.CheckAreDifferentIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv2")), new OWLNamedIndividual(new RDFResource("ex:Idv1"))));
        Assert.IsTrue(ontology.CheckAreDifferentIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv1")), new OWLNamedIndividual(new RDFResource("ex:Idv3"))));
        Assert.IsTrue(ontology.CheckAreDifferentIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv3")), new OWLNamedIndividual(new RDFResource("ex:Idv1"))));
        Assert.IsTrue(ontology.CheckAreDifferentIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv1")), new OWLNamedIndividual(new RDFResource("ex:Idv4"))));
        Assert.IsTrue(ontology.CheckAreDifferentIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv4")), new OWLNamedIndividual(new RDFResource("ex:Idv1"))));
        Assert.IsFalse(ontology.CheckAreDifferentIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv1")), new OWLNamedIndividual(new RDFResource("ex:Idv5"))));
        Assert.IsFalse(ontology.CheckAreDifferentIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv5")), new OWLNamedIndividual(new RDFResource("ex:Idv1"))));

        List<OWLIndividualExpression> differentIndividualsOfIdv2 = ontology.GetDifferentIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv2")));
        Assert.HasCount(3, differentIndividualsOfIdv2);

        List<OWLIndividualExpression> differentIndividualsOfIdv3 = ontology.GetDifferentIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv3")));
        Assert.HasCount(2, differentIndividualsOfIdv3);

        List<OWLIndividualExpression> differentIndividualsOfIdv4 = ontology.GetDifferentIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv4")));
        Assert.HasCount(1, differentIndividualsOfIdv4);

        Assert.IsEmpty(ontology.GetDifferentIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv6"))));
        Assert.IsEmpty(ontology.GetDifferentIndividuals(null));
        Assert.IsEmpty((null as OWLOntology).GetDifferentIndividuals(new OWLNamedIndividual(new RDFResource("ex:Idv1"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfSimpleClass()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Cat")), new OWLNamedIndividual(new RDFResource("ex:Felix"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Parrot")), new OWLNamedIndividual(new RDFResource("ex:Paco"))),
                new OWLSameIndividual([ new OWLNamedIndividual(new RDFResource("ex:Paco")), new OWLNamedIndividual(new RDFResource("ex:PaquitoTheParrot")) ])
            ],
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Parrot")), new OWLClass(new RDFResource("ex:Animal"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cat")), new OWLClass(new RDFResource("ex:Animal"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Animal")), new OWLClass(new RDFResource("ex:LivingEntity"))),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:Cat")), new OWLClass(new RDFResource("ex:DomesticFeline")) ])
            ]
        };

        List<OWLIndividualExpression> cats = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:Cat")));
        Assert.HasCount(1, cats);
        Assert.IsTrue(cats.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(ontology.CheckIsIndividualOf(new OWLClass(new RDFResource("ex:Cat")), new OWLNamedIndividual(new RDFResource("ex:Felix"))));

        List<OWLIndividualExpression> domesticFelines = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:DomesticFeline")));
        Assert.HasCount(1, domesticFelines);
        Assert.IsTrue(domesticFelines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));

        List<OWLIndividualExpression> parrots = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:Parrot")));
        Assert.HasCount(2, parrots);
        Assert.IsTrue(parrots.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(parrots.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));
        Assert.IsTrue(ontology.CheckIsIndividualOf(new OWLClass(new RDFResource("ex:Parrot")), new OWLNamedIndividual(new RDFResource("ex:PaquitoTheParrot"))));

        List<OWLIndividualExpression> animals = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:Animal")));
        Assert.HasCount(3, animals);
        Assert.IsTrue(animals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(animals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(animals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));

        List<OWLIndividualExpression> livingEntities = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:LivingEntity")));
        Assert.HasCount(3, livingEntities);
        Assert.IsTrue(livingEntities.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(livingEntities.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(livingEntities.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfEnumerateClass()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Cat")), new OWLNamedIndividual(new RDFResource("ex:Felix"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Parrot")), new OWLNamedIndividual(new RDFResource("ex:Paco"))),
                new OWLSameIndividual([ new OWLNamedIndividual(new RDFResource("ex:Paco")), new OWLNamedIndividual(new RDFResource("ex:PaquitoTheParrot")) ])
            ],
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Parrot")), new OWLClass(new RDFResource("ex:Animal"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cat")), new OWLClass(new RDFResource("ex:Animal"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Animal")), new OWLClass(new RDFResource("ex:LivingEntity"))),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:Cat")), new OWLClass(new RDFResource("ex:DomesticFeline")) ]),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:MyAnimals")), new OWLObjectOneOf([ new OWLNamedIndividual(new RDFResource("ex:Felix")), new OWLNamedIndividual(new RDFResource("ex:Paco")) ]) ])
            ]
        };

        List<OWLIndividualExpression> cats = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:Cat")));
        Assert.HasCount(1, cats);
        Assert.IsTrue(cats.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));

        List<OWLIndividualExpression> domesticFelines = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:DomesticFeline")));
        Assert.HasCount(1, domesticFelines);
        Assert.IsTrue(domesticFelines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));

        List<OWLIndividualExpression> parrots = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:Parrot")));
        Assert.HasCount(2, parrots);
        Assert.IsTrue(parrots.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(parrots.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));

        List<OWLIndividualExpression> animals = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:Animal")));
        Assert.HasCount(3, animals);
        Assert.IsTrue(animals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(animals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(animals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));

        List<OWLIndividualExpression> livingEntities = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:LivingEntity")));
        Assert.HasCount(3, livingEntities);
        Assert.IsTrue(livingEntities.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(livingEntities.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(livingEntities.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));

        List<OWLIndividualExpression> myAnimals = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:MyAnimals")));
        Assert.HasCount(3, myAnimals);
        Assert.IsTrue(myAnimals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(myAnimals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(myAnimals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfCompositeUnionClass()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:PersianCat")), new OWLNamedIndividual(new RDFResource("ex:PFelix"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Cat")), new OWLNamedIndividual(new RDFResource("ex:Felix"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Parrot")), new OWLNamedIndividual(new RDFResource("ex:Paco"))),
                new OWLSameIndividual([ new OWLNamedIndividual(new RDFResource("ex:Paco")), new OWLNamedIndividual(new RDFResource("ex:PaquitoTheParrot")) ])
            ],
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Parrot")), new OWLClass(new RDFResource("ex:Animal"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cat")), new OWLClass(new RDFResource("ex:Animal"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:PersianCat")), new OWLClass(new RDFResource("ex:Cat"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Animal")), new OWLClass(new RDFResource("ex:LivingEntity"))),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:Cat")), new OWLClass(new RDFResource("ex:DomesticFeline")) ]),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:MyAnimals")), new OWLObjectOneOf([ new OWLNamedIndividual(new RDFResource("ex:Felix")), new OWLNamedIndividual(new RDFResource("ex:Paco")) ]) ]),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:ParrotOrCat")), new OWLObjectUnionOf([new OWLClass(new RDFResource("ex:Parrot")), new OWLClass(new RDFResource("ex:Cat"))]) ])
            ]
        };

        List<OWLIndividualExpression> cats = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:Cat")));
        Assert.HasCount(2, cats);
        Assert.IsTrue(cats.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(cats.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PFelix"))));

        List<OWLIndividualExpression> domesticFelines = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:DomesticFeline")));
        Assert.HasCount(2, domesticFelines);
        Assert.IsTrue(domesticFelines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(domesticFelines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PFelix"))));

        List<OWLIndividualExpression> parrots = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:Parrot")));
        Assert.HasCount(2, parrots);
        Assert.IsTrue(parrots.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(parrots.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));

        List<OWLIndividualExpression> animals = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:Animal")));
        Assert.HasCount(4, animals);
        Assert.IsTrue(animals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PFelix"))));
        Assert.IsTrue(animals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(animals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(animals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));

        List<OWLIndividualExpression> livingEntities = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:LivingEntity")));
        Assert.HasCount(4, livingEntities);
        Assert.IsTrue(livingEntities.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PFelix"))));
        Assert.IsTrue(livingEntities.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(livingEntities.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(livingEntities.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));

        List<OWLIndividualExpression> myAnimals = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:MyAnimals")));
        Assert.HasCount(3, myAnimals);
        Assert.IsTrue(myAnimals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(myAnimals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(myAnimals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));

        List<OWLIndividualExpression> parrotsOrCats = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:ParrotOrCat")));
        Assert.HasCount(4, parrotsOrCats);
        Assert.IsTrue(parrotsOrCats.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PFelix"))));
        Assert.IsTrue(parrotsOrCats.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(parrotsOrCats.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(parrotsOrCats.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfCompositeIntersectionClass()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:PersianCat")), new OWLNamedIndividual(new RDFResource("ex:PFelix"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Cat")), new OWLNamedIndividual(new RDFResource("ex:Felix"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Parrot")), new OWLNamedIndividual(new RDFResource("ex:Paco"))),
                new OWLSameIndividual([ new OWLNamedIndividual(new RDFResource("ex:Paco")), new OWLNamedIndividual(new RDFResource("ex:PaquitoTheParrot")) ])
            ],
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Parrot")), new OWLClass(new RDFResource("ex:Animal"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cat")), new OWLClass(new RDFResource("ex:Animal"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:PersianCat")), new OWLClass(new RDFResource("ex:Cat"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Animal")), new OWLClass(new RDFResource("ex:LivingEntity"))),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:Cat")), new OWLClass(new RDFResource("ex:DomesticFeline")) ]),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:MyAnimals")), new OWLObjectOneOf([ new OWLNamedIndividual(new RDFResource("ex:Felix")), new OWLNamedIndividual(new RDFResource("ex:Paco")) ]) ]),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:ParrotAndMyAnymal")), new OWLObjectIntersectionOf([ new OWLClass(new RDFResource("ex:Parrot")), new OWLClass(new RDFResource("ex:MyAnimals")) ]) ])
            ]
        };

        List<OWLIndividualExpression> cats = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:Cat")));
        Assert.HasCount(2, cats);
        Assert.IsTrue(cats.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(cats.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PFelix"))));

        List<OWLIndividualExpression> domesticFelines = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:DomesticFeline")));
        Assert.HasCount(2, domesticFelines);
        Assert.IsTrue(domesticFelines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(domesticFelines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PFelix"))));

        List<OWLIndividualExpression> parrots = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:Parrot")));
        Assert.HasCount(2, parrots);
        Assert.IsTrue(parrots.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(parrots.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));

        List<OWLIndividualExpression> animals = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:Animal")));
        Assert.HasCount(4, animals);
        Assert.IsTrue(animals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PFelix"))));
        Assert.IsTrue(animals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(animals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(animals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));

        List<OWLIndividualExpression> livingEntities = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:LivingEntity")));
        Assert.HasCount(4, livingEntities);
        Assert.IsTrue(livingEntities.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PFelix"))));
        Assert.IsTrue(livingEntities.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(livingEntities.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(livingEntities.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));

        List<OWLIndividualExpression> myAnimals = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:MyAnimals")));
        Assert.HasCount(3, myAnimals);
        Assert.IsTrue(myAnimals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(myAnimals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(myAnimals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));

        List<OWLIndividualExpression> parrotsAndMyAnimals = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:ParrotAndMyAnymal")));
        Assert.HasCount(2, parrotsAndMyAnimals);
        Assert.IsTrue(parrotsAndMyAnimals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(parrotsAndMyAnimals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfCompositeComplementClass()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:NotMyAnymal")), new OWLNamedIndividual(new RDFResource("ex:Fuffy"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Cat")), new OWLNamedIndividual(new RDFResource("ex:Felix"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Parrot")), new OWLNamedIndividual(new RDFResource("ex:Paco"))),
                new OWLSameIndividual([ new OWLNamedIndividual(new RDFResource("ex:Paco")), new OWLNamedIndividual(new RDFResource("ex:PaquitoTheParrot")) ])
            ],
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Parrot")), new OWLClass(new RDFResource("ex:Animal"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cat")), new OWLClass(new RDFResource("ex:Animal"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:PersianCat")), new OWLClass(new RDFResource("ex:Cat"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Animal")), new OWLClass(new RDFResource("ex:LivingEntity"))),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:Cat")), new OWLClass(new RDFResource("ex:DomesticFeline")) ]),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:MyAnimals")), new OWLObjectOneOf([ new OWLNamedIndividual(new RDFResource("ex:Felix")), new OWLNamedIndividual(new RDFResource("ex:Paco")) ]) ]),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:NotMyAnymal")), new OWLObjectComplementOf(new OWLClass(new RDFResource("ex:MyAnimals"))) ])
            ]
        };

        List<OWLIndividualExpression> cats = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:Cat")));
        Assert.HasCount(1, cats);
        Assert.IsTrue(cats.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));

        List<OWLIndividualExpression> domesticFelines = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:DomesticFeline")));
        Assert.HasCount(1, domesticFelines);
        Assert.IsTrue(domesticFelines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));

        List<OWLIndividualExpression> parrots = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:Parrot")));
        Assert.HasCount(2, parrots);
        Assert.IsTrue(parrots.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(parrots.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));

        List<OWLIndividualExpression> animals = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:Animal")));
        Assert.HasCount(3, animals);
        Assert.IsTrue(animals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(animals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(animals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));

        List<OWLIndividualExpression> livingEntities = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:LivingEntity")));
        Assert.HasCount(3, livingEntities);
        Assert.IsTrue(livingEntities.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(livingEntities.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(livingEntities.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));

        List<OWLIndividualExpression> myAnimals = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:MyAnimals")));
        Assert.HasCount(3, myAnimals);
        Assert.IsTrue(myAnimals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
        Assert.IsTrue(myAnimals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Paco"))));
        Assert.IsTrue(myAnimals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:PaquitoTheParrot"))));

        List<OWLIndividualExpression> notMyAnimals = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:NotMyAnymal")));
        Assert.HasCount(1, notMyAnimals);
        Assert.IsTrue(notMyAnimals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Fuffy"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfObjectHasValueRestriction()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasCat")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Felix")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:OwnersOfFelix")),
                    new OWLObjectHasValue(new OWLObjectProperty(new RDFResource("ex:hasCat")),new OWLNamedIndividual(new RDFResource("ex:Felix"))) ])
            ]
        };

        List<OWLIndividualExpression> ownersOfFelix = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:OwnersOfFelix")));
        Assert.HasCount(1, ownersOfFelix);
        Assert.IsTrue(ownersOfFelix.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Mark"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfObjectHasValueRestrictionWithInverseAssertion()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:hasCat"))),
                    new OWLNamedIndividual(new RDFResource("ex:Felix")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:OwnersOfFelix")),
                    new OWLObjectHasValue(new OWLObjectProperty(new RDFResource("ex:hasCat")),new OWLNamedIndividual(new RDFResource("ex:Felix"))) ])
            ]
        };

        List<OWLIndividualExpression> ownersOfFelix = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:OwnersOfFelix")));
        Assert.HasCount(1, ownersOfFelix);
        Assert.IsTrue(ownersOfFelix.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Mark"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfObjectHasValueRestrictionWithInverseRestriction()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasCat")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Felix")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:InverseOwnersOfFelix")),
                    new OWLObjectHasValue(new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:hasCat"))),new OWLNamedIndividual(new RDFResource("ex:Mark"))) ])
            ]
        };
        List<OWLIndividualExpression> inverseOwnersOfFelix = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:InverseOwnersOfFelix")));
        Assert.HasCount(1, inverseOwnersOfFelix);
        Assert.IsTrue(inverseOwnersOfFelix.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfObjectHasValueRestrictionWithInverseAssertionAndInverseRestriction()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:hasCat"))),
                    new OWLNamedIndividual(new RDFResource("ex:Felix")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:DoubleInverseOwnersOfFelix")),
                    new OWLObjectHasValue(new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:hasCat"))),new OWLNamedIndividual(new RDFResource("ex:Mark"))) ])
            ]
        };
        List<OWLIndividualExpression> doubleinverseOwnersOfFelix = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:DoubleInverseOwnersOfFelix")));
        Assert.HasCount(1, doubleinverseOwnersOfFelix);
        Assert.IsTrue(doubleinverseOwnersOfFelix.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Felix"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfObjectHasSelfRestriction()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:SelfFriends")),
                    new OWLObjectHasSelf(new OWLObjectProperty(new RDFResource("ex:hasFriend"))) ])
            ]
        };

        List<OWLIndividualExpression> ownersOfFelix = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:SelfFriends")));
        Assert.HasCount(1, ownersOfFelix);
        Assert.IsTrue(ownersOfFelix.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Mark"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfObjectHasSelfRestrictionWithInverseAssertion()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:hasFriend"))),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:SelfFriends")),
                    new OWLObjectHasSelf(new OWLObjectProperty(new RDFResource("ex:hasFriend"))) ])
            ]
        };

        List<OWLIndividualExpression> ownersOfFelix = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:SelfFriends")));
        Assert.HasCount(1, ownersOfFelix);
        Assert.IsTrue(ownersOfFelix.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Mark"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfObjectHasSelfRestrictionWithInverseRestriction()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:SelfFriends")),
                    new OWLObjectHasSelf(new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:hasFriend")))) ])
            ]
        };

        List<OWLIndividualExpression> ownersOfFelix = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:SelfFriends")));
        Assert.HasCount(1, ownersOfFelix);
        Assert.IsTrue(ownersOfFelix.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Mark"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfObjectHasSelfRestrictionWithInverseAssertionAndInverseRestriction()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:hasFriend"))),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:SelfFriends")),
                    new OWLObjectHasSelf(new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:hasFriend")))) ])
            ]
        };

        List<OWLIndividualExpression> ownersOfFelix = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:SelfFriends")));
        Assert.HasCount(1, ownersOfFelix);
        Assert.IsTrue(ownersOfFelix.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Mark"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfObjectMinCardinalityRestriction()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLDifferentIndividuals([ new OWLNamedIndividual(new RDFResource("ex:Stiv")), new OWLNamedIndividual(new RDFResource("ex:John")) ]),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:John")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:HasAtLeast2Friends")),
                    new OWLObjectMinCardinality(new OWLObjectProperty(new RDFResource("ex:hasFriend")), 2) ])
            ]
        };

        List<OWLIndividualExpression> havingAtLeast2Friends = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:HasAtLeast2Friends")));
        Assert.HasCount(1, havingAtLeast2Friends);
        Assert.IsTrue(havingAtLeast2Friends.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Mark"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfObjectMinCardinalityRestrictionWithInverseAssertion()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLDifferentIndividuals([ new OWLNamedIndividual(new RDFResource("ex:Stiv")), new OWLNamedIndividual(new RDFResource("ex:John")) ]),
                new OWLObjectPropertyAssertion(
                    new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:hasFriend"))),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:John")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:HasAtLeast2Friends")),
                    new OWLObjectMinCardinality(new OWLObjectProperty(new RDFResource("ex:hasFriend")), 2) ])
            ]
        };

        List<OWLIndividualExpression> havingAtLeast2Friends = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:HasAtLeast2Friends")));
        Assert.HasCount(1, havingAtLeast2Friends);
        Assert.IsTrue(havingAtLeast2Friends.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Mark"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfObjectMinCardinalityRestrictionWithInverseRestriction()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLDifferentIndividuals([ new OWLNamedIndividual(new RDFResource("ex:Stiv")), new OWLNamedIndividual(new RDFResource("ex:John")) ]),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:John")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLNamedIndividual(new RDFResource("ex:John")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:HasAtLeast2Friends")),
                    new OWLObjectMinCardinality(new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:hasFriend"))), 2) ])
            ]
        };

        List<OWLIndividualExpression> havingAtLeast2Friends = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:HasAtLeast2Friends")));
        Assert.HasCount(1, havingAtLeast2Friends);
        Assert.IsTrue(havingAtLeast2Friends.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Mark"))));
    }

    [TestMethod]
    [DataRow(2, "", "", false)] //Nothing tells the fillers apart
    [DataRow(2, "a b", "", true)]
    [DataRow(2, "a b", "a b", false)] //One filler with two names, whatever else is said of it
    [DataRow(2, "a b", "b c", true)]
    [DataRow(2, "a z", "z b", true)] //The other name of b is the one declared different
    [DataRow(3, "a b|b c", "", false)] //a and c may be the same
    [DataRow(3, "a b|b c|a c", "", true)]
    [DataRow(3, "a b|b c|c d|b d", "", true)] //a goes with b alone, so the selection has to leave it out
    [DataRow(5, "a b c d e", "", true)]
    public void ShouldCountOnlyDifferentFillersForObjectMinCardinality(int cardinality, string differentNames, string sameNames, bool expectsMember)
    {
        OWLNamedIndividual Individual(string name) => new OWLNamedIndividual(new RDFResource($"ex:{name}"));
        List<OWLIndividualExpression> Individuals(string names) => names.Split(' ').Select(name => (OWLIndividualExpression)Individual(name)).ToList();
        OWLObjectProperty property = new OWLObjectProperty(new RDFResource("ex:p"));

        OWLOntology ontology = new OWLOntology();
        foreach (string filler in new[] { "a", "b", "c", "d", "e" })
            ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(property, Individual("i"), Individual(filler)));
        foreach (string names in differentNames.Split('|', StringSplitOptions.RemoveEmptyEntries))
            ontology.DeclareAssertionAxiom(new OWLDifferentIndividuals(Individuals(names)));
        if (sameNames.Length > 0)
            ontology.DeclareAssertionAxiom(new OWLSameIndividual(Individuals(sameNames)));

        Assert.AreEqual(expectsMember, ontology.CheckIsIndividualOf(new OWLObjectMinCardinality(property, (uint)cardinality), Individual("i")));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfObjectSomeValuesFromRestriction()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:John")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Human")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Human")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Man")),
                    new OWLNamedIndividual(new RDFResource("ex:John")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Man")), new OWLClass(new RDFResource("ex:Human"))),
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:HasSomeHumanFriends")),
                    new OWLObjectSomeValuesFrom(new OWLObjectProperty(new RDFResource("ex:hasFriend")), new OWLClass(new RDFResource("ex:Human"))) ])
            ]
        };

        List<OWLIndividualExpression> havingSomeHumanFriends = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:HasSomeHumanFriends")));
        Assert.HasCount(2, havingSomeHumanFriends);
        Assert.IsTrue(havingSomeHumanFriends.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Mark"))));
        Assert.IsTrue(havingSomeHumanFriends.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:John"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfObjectSomeValuesFromRestrictionWithInverseAssertion()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:hasFriend"))),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLNamedIndividual(new RDFResource("ex:John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:John")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Human")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Human")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Man")),
                    new OWLNamedIndividual(new RDFResource("ex:John")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Man")), new OWLClass(new RDFResource("ex:Human"))),
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:HasSomeHumanFriends")),
                    new OWLObjectSomeValuesFrom(new OWLObjectProperty(new RDFResource("ex:hasFriend")), new OWLClass(new RDFResource("ex:Human"))) ])
            ]
        };

        List<OWLIndividualExpression> havingSomeHumanFriends = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:HasSomeHumanFriends")));
        Assert.HasCount(2, havingSomeHumanFriends);
        Assert.IsTrue(havingSomeHumanFriends.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Mark"))));
        Assert.IsTrue(havingSomeHumanFriends.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:John"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfObjectSomeValuesFromRestrictionWithInverseRestriction()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:John")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasFriend")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")),
                    new OWLNamedIndividual(new RDFResource("ex:John"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Human")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Human")),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Man")),
                    new OWLNamedIndividual(new RDFResource("ex:John")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Man")), new OWLClass(new RDFResource("ex:Human"))),
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:HasSomeHumanFriends")),
                    new OWLObjectSomeValuesFrom(new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:hasFriend"))), new OWLClass(new RDFResource("ex:Human"))) ])
            ]
        };

        List<OWLIndividualExpression> havingSomeHumanFriends = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:HasSomeHumanFriends")));
        Assert.HasCount(2, havingSomeHumanFriends);
        Assert.IsTrue(havingSomeHumanFriends.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Mark"))));
        Assert.IsTrue(havingSomeHumanFriends.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:John"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfDataHasValueRestriction()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:hasAge")),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")),
                    new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:Having25Years")),
                    new OWLDataHasValue(new OWLDataProperty(new RDFResource("ex:hasAge")),new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER))) ])
            ]
        };

        List<OWLIndividualExpression> ownersOfFelix = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:Having25Years")));
        Assert.HasCount(1, ownersOfFelix);
        Assert.IsTrue(ownersOfFelix.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:Mark"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfIntersectionWithDataSomeValuesFromOperand()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:vinsanto"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:rosso"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:alcohol")),
                    new OWLNamedIndividual(new RDFResource("ex:vinsanto")),
                    new OWLLiteral(new RDFTypedLiteral("16.0", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:StrongWine")),
                    new OWLObjectIntersectionOf([
                        new OWLClass(new RDFResource("ex:Wine")),
                        new OWLDataSomeValuesFrom(new OWLDataProperty(new RDFResource("ex:alcohol")), new OWLDatatype(RDFVocabulary.XSD.DECIMAL)) ]) ])
            ]
        };

        List<OWLIndividualExpression> strongWines = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:StrongWine")));
        Assert.HasCount(1, strongWines);
        Assert.IsTrue(strongWines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:vinsanto"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfIntersectionWithDataSomeValuesFromDatatypeRestrictionOperand()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:vinsanto"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:rosso"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:bianco"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:alcohol")),
                    new OWLNamedIndividual(new RDFResource("ex:vinsanto")),
                    new OWLLiteral(new RDFTypedLiteral("16.0", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:alcohol")),
                    new OWLNamedIndividual(new RDFResource("ex:bianco")),
                    new OWLLiteral(new RDFTypedLiteral("13.5", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:StrongWine")),
                    new OWLObjectIntersectionOf([
                        new OWLClass(new RDFResource("ex:Wine")),
                        new OWLDataSomeValuesFrom(
                            new OWLDataProperty(new RDFResource("ex:alcohol")),
                            new OWLDatatypeRestriction(
                                new OWLDatatype(RDFVocabulary.XSD.DECIMAL),
                                [ new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("15", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)), RDFVocabulary.XSD.MIN_EXCLUSIVE) ])) ]) ])
            ]
        };

        List<OWLIndividualExpression> strongWines = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:StrongWine")));
        Assert.HasCount(1, strongWines);
        Assert.IsTrue(strongWines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:vinsanto"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfIntersectionWithHasValueOperands()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:vinsanto"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:amarone"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:rosso"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:alcohol")),
                    new OWLNamedIndividual(new RDFResource("ex:vinsanto")),
                    new OWLLiteral(new RDFTypedLiteral("16.0", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:method")),
                    new OWLNamedIndividual(new RDFResource("ex:amarone")),
                    new OWLNamedIndividual(new RDFResource("ex:appassimento")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:StrongWine")),
                    new OWLObjectIntersectionOf([
                        new OWLClass(new RDFResource("ex:Wine")),
                        new OWLDataHasValue(new OWLDataProperty(new RDFResource("ex:alcohol")), new OWLLiteral(new RDFTypedLiteral("16.0", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))) ]) ]),
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:DriedGrapesWine")),
                    new OWLObjectIntersectionOf([
                        new OWLClass(new RDFResource("ex:Wine")),
                        new OWLObjectHasValue(new OWLObjectProperty(new RDFResource("ex:method")), new OWLNamedIndividual(new RDFResource("ex:appassimento"))) ]) ])
            ]
        };

        List<OWLIndividualExpression> strongWines = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:StrongWine")));
        Assert.HasCount(1, strongWines);
        Assert.IsTrue(strongWines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:vinsanto"))));

        List<OWLIndividualExpression> driedGrapesWines = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:DriedGrapesWine")));
        Assert.HasCount(1, driedGrapesWines);
        Assert.IsTrue(driedGrapesWines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:amarone"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfUnionWithHasValueOperands()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:alcohol")),
                    new OWLNamedIndividual(new RDFResource("ex:vinsanto")),
                    new OWLLiteral(new RDFTypedLiteral("16.0", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:method")),
                    new OWLNamedIndividual(new RDFResource("ex:amarone")),
                    new OWLNamedIndividual(new RDFResource("ex:appassimento"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:alcohol")),
                    new OWLNamedIndividual(new RDFResource("ex:rosso")),
                    new OWLLiteral(new RDFTypedLiteral("12.0", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:SpecialWine")),
                    new OWLObjectUnionOf([
                        new OWLDataHasValue(new OWLDataProperty(new RDFResource("ex:alcohol")), new OWLLiteral(new RDFTypedLiteral("16.0", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))),
                        new OWLObjectHasValue(new OWLObjectProperty(new RDFResource("ex:method")), new OWLNamedIndividual(new RDFResource("ex:appassimento"))) ]) ])
            ]
        };

        List<OWLIndividualExpression> specialWines = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:SpecialWine")));
        Assert.HasCount(2, specialWines);
        Assert.IsTrue(specialWines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:vinsanto"))));
        Assert.IsTrue(specialWines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:amarone"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfAnonymousDataSomeValuesFromRestriction()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:alcohol")),
                    new OWLNamedIndividual(new RDFResource("ex:vinsanto")),
                    new OWLLiteral(new RDFTypedLiteral("16.0", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:rosso")))
            ]
        };

        List<OWLIndividualExpression> alcoholicIndividuals = ontology.GetIndividualsOf(
            new OWLDataSomeValuesFrom(new OWLDataProperty(new RDFResource("ex:alcohol")), new OWLDatatype(RDFVocabulary.XSD.DECIMAL)));
        Assert.HasCount(1, alcoholicIndividuals);
        Assert.IsTrue(alcoholicIndividuals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:vinsanto"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfAnonymousSubClassIntersectionWithHasValueOperand()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:vinsanto"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:rosso"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:method")),
                    new OWLNamedIndividual(new RDFResource("ex:vinsanto")),
                    new OWLNamedIndividual(new RDFResource("ex:appassimento")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLObjectIntersectionOf([
                        new OWLClass(new RDFResource("ex:Wine")),
                        new OWLObjectHasValue(new OWLObjectProperty(new RDFResource("ex:method")), new OWLNamedIndividual(new RDFResource("ex:appassimento"))) ]),
                    new OWLClass(new RDFResource("ex:SweetWine")))
            ]
        };

        List<OWLIndividualExpression> sweetWines = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:SweetWine")));
        Assert.HasCount(1, sweetWines);
        Assert.IsTrue(sweetWines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:vinsanto"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfAnonymousSubClassIntersectionWithDataSomeValuesFromOperand()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:vinsanto"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:amarone"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:rosso"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:alcohol")),
                    new OWLNamedIndividual(new RDFResource("ex:vinsanto")),
                    new OWLLiteral(new RDFTypedLiteral("16.0", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:alcohol")),
                    new OWLNamedIndividual(new RDFResource("ex:amarone")),
                    new OWLLiteral(new RDFTypedLiteral("15.0", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:alcohol")),
                    new OWLNamedIndividual(new RDFResource("ex:rosso")),
                    new OWLLiteral(new RDFTypedLiteral("16.5", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:method")),
                    new OWLNamedIndividual(new RDFResource("ex:vinsanto")),
                    new OWLNamedIndividual(new RDFResource("ex:appassimento"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:method")),
                    new OWLNamedIndividual(new RDFResource("ex:amarone")),
                    new OWLNamedIndividual(new RDFResource("ex:appassimento")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLObjectIntersectionOf([
                        new OWLClass(new RDFResource("ex:Wine")),
                        new OWLDataSomeValuesFrom(
                            new OWLDataProperty(new RDFResource("ex:alcohol")),
                            new OWLDatatypeRestriction(
                                new OWLDatatype(RDFVocabulary.XSD.DECIMAL),
                                [ new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("15", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)), RDFVocabulary.XSD.MIN_EXCLUSIVE) ])),
                        new OWLObjectHasValue(new OWLObjectProperty(new RDFResource("ex:method")), new OWLNamedIndividual(new RDFResource("ex:appassimento"))) ]),
                    new OWLClass(new RDFResource("ex:SweetWine")))
            ]
        };

        List<OWLIndividualExpression> sweetWines = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:SweetWine")));
        Assert.HasCount(1, sweetWines);
        Assert.IsTrue(sweetWines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:vinsanto"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfAnonymousSubClassHasValueRestriction()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:method")),
                    new OWLNamedIndividual(new RDFResource("ex:vinsanto")),
                    new OWLNamedIndividual(new RDFResource("ex:appassimento")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLObjectHasValue(new OWLObjectProperty(new RDFResource("ex:method")), new OWLNamedIndividual(new RDFResource("ex:appassimento"))),
                    new OWLClass(new RDFResource("ex:SweetWine")))
            ]
        };

        List<OWLIndividualExpression> sweetWines = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:SweetWine")));
        Assert.HasCount(1, sweetWines);
        Assert.IsTrue(sweetWines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:vinsanto"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfAnonymousSubClassAndEquivalentIntersectionSharingAnOperand()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:vinsanto"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:passito"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:rosso"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:method")),
                    new OWLNamedIndividual(new RDFResource("ex:vinsanto")),
                    new OWLNamedIndividual(new RDFResource("ex:appassimento"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:sugar")),
                    new OWLNamedIndividual(new RDFResource("ex:passito")),
                    new OWLLiteral(new RDFPlainLiteral("high")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLObjectIntersectionOf([
                        new OWLClass(new RDFResource("ex:Wine")),
                        new OWLObjectHasValue(new OWLObjectProperty(new RDFResource("ex:method")), new OWLNamedIndividual(new RDFResource("ex:appassimento"))) ]),
                    new OWLClass(new RDFResource("ex:SweetWine"))),
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:SweetWine")),
                    new OWLObjectIntersectionOf([
                        new OWLClass(new RDFResource("ex:Wine")),
                        new OWLDataHasValue(new OWLDataProperty(new RDFResource("ex:sugar")), new OWLLiteral(new RDFPlainLiteral("high"))) ]) ])
            ]
        };

        List<OWLIndividualExpression> sweetWines = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:SweetWine")));
        Assert.HasCount(2, sweetWines);
        Assert.IsTrue(sweetWines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:vinsanto"))));
        Assert.IsTrue(sweetWines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:passito"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfAssertedClassWithEquivalentIntersection()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:TuscanWine")), new OWLNamedIndividual(new RDFResource("ex:rosso")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:TuscanWine")),
                    new OWLObjectIntersectionOf([
                        new OWLClass(new RDFResource("ex:Wine")),
                        new OWLObjectHasValue(new OWLObjectProperty(new RDFResource("ex:comesFrom")), new OWLNamedIndividual(new RDFResource("ex:tuscany"))) ]) ])
            ]
        };

        List<OWLIndividualExpression> tuscanWines = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:TuscanWine")));
        Assert.HasCount(1, tuscanWines);
        Assert.IsTrue(tuscanWines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:rosso"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfUnionOfIntersectionsSharingAnOperand()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:rosso"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource("ex:bianco"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:comesFrom")),
                    new OWLNamedIndividual(new RDFResource("ex:rosso")),
                    new OWLNamedIndividual(new RDFResource("ex:tuscany"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("ex:organic")),
                    new OWLNamedIndividual(new RDFResource("ex:bianco")),
                    new OWLLiteral(new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN)))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:SweetWine")),
                    new OWLObjectUnionOf([
                        new OWLObjectIntersectionOf([
                            new OWLClass(new RDFResource("ex:Wine")),
                            new OWLObjectHasValue(new OWLObjectProperty(new RDFResource("ex:comesFrom")), new OWLNamedIndividual(new RDFResource("ex:tuscany"))) ]),
                        new OWLObjectIntersectionOf([
                            new OWLClass(new RDFResource("ex:Wine")),
                            new OWLDataHasValue(new OWLDataProperty(new RDFResource("ex:organic")), new OWLLiteral(new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN))) ]) ]) ])
            ]
        };

        List<OWLIndividualExpression> sweetWines = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:SweetWine")));
        Assert.HasCount(2, sweetWines);
        Assert.IsTrue(sweetWines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:rosso"))));
        Assert.IsTrue(sweetWines.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:bianco"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfMutuallyEquivalentClassesWithIntersectionWithoutLooping()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:A")), new OWLNamedIndividual(new RDFResource("ex:idv"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:C")), new OWLNamedIndividual(new RDFResource("ex:idv")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:A")),
                    new OWLClass(new RDFResource("ex:B")) ]),
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:B")),
                    new OWLObjectIntersectionOf([
                        new OWLClass(new RDFResource("ex:A")),
                        new OWLClass(new RDFResource("ex:C")) ]) ])
            ]
        };

        List<OWLIndividualExpression> classAIndividuals = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:A")));
        Assert.HasCount(1, classAIndividuals);
        Assert.IsTrue(classAIndividuals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:idv"))));
    }

    [TestMethod]
    public void ShouldGetNoIndividualsOfClassEquivalentToSomeValuesFromOnItselfWithoutLooping()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(new OWLObjectProperty(new RDFResource("ex:p")), new OWLNamedIndividual(new RDFResource("ex:a")), new OWLNamedIndividual(new RDFResource("ex:b")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:C")),
                    new OWLObjectSomeValuesFrom(new OWLObjectProperty(new RDFResource("ex:p")), new OWLClass(new RDFResource("ex:C"))) ])
            ]
        };

        Assert.IsEmpty(ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:C"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfClassEquivalentToSomeValuesFromOnItself()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(new OWLObjectProperty(new RDFResource("ex:p")), new OWLNamedIndividual(new RDFResource("ex:a")), new OWLNamedIndividual(new RDFResource("ex:b"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:C")), new OWLNamedIndividual(new RDFResource("ex:b")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:C")),
                    new OWLObjectSomeValuesFrom(new OWLObjectProperty(new RDFResource("ex:p")), new OWLClass(new RDFResource("ex:C"))) ])
            ]
        };

        List<OWLIndividualExpression> classCIndividuals = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:C")));
        Assert.HasCount(2, classCIndividuals);
        Assert.IsTrue(classCIndividuals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:a"))));
        Assert.IsTrue(classCIndividuals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:b"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfClassEquivalentToSomeValuesFromOnItselfAlongAChain()
    {
        //Each individual of the chain is a member through the next one: a single pass over the cycle would stop one step short of ex:a
        OWLObjectProperty p = new OWLObjectProperty(new RDFResource("ex:p"));
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(p, new OWLNamedIndividual(new RDFResource("ex:a")), new OWLNamedIndividual(new RDFResource("ex:b"))),
                new OWLObjectPropertyAssertion(p, new OWLNamedIndividual(new RDFResource("ex:b")), new OWLNamedIndividual(new RDFResource("ex:c"))),
                new OWLObjectPropertyAssertion(p, new OWLNamedIndividual(new RDFResource("ex:c")), new OWLNamedIndividual(new RDFResource("ex:d"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:C")), new OWLNamedIndividual(new RDFResource("ex:d")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:C")),
                    new OWLObjectSomeValuesFrom(p, new OWLClass(new RDFResource("ex:C"))) ])
            ]
        };

        List<OWLIndividualExpression> classCIndividuals = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:C")));
        Assert.HasCount(4, classCIndividuals);
        Assert.IsTrue(classCIndividuals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:a"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfCycleOfClassesThroughIntersectionAndSomeValuesFrom()
    {
        //ex:C and ex:D define each other: the members of either grow with those of the other until neither grows any more
        OWLObjectProperty p = new OWLObjectProperty(new RDFResource("ex:p"));
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(p, new OWLNamedIndividual(new RDFResource("ex:a")), new OWLNamedIndividual(new RDFResource("ex:b"))),
                new OWLObjectPropertyAssertion(p, new OWLNamedIndividual(new RDFResource("ex:b")), new OWLNamedIndividual(new RDFResource("ex:c"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:E")), new OWLNamedIndividual(new RDFResource("ex:a"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:E")), new OWLNamedIndividual(new RDFResource("ex:b"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:D")), new OWLNamedIndividual(new RDFResource("ex:c")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:C")),
                    new OWLObjectIntersectionOf([ new OWLClass(new RDFResource("ex:E")), new OWLObjectSomeValuesFrom(p, new OWLClass(new RDFResource("ex:D"))) ]) ]),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:C")), new OWLClass(new RDFResource("ex:D")))
            ]
        };

        List<OWLIndividualExpression> classCIndividuals = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:C")));
        Assert.HasCount(2, classCIndividuals);
        Assert.IsTrue(classCIndividuals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:a"))));
        Assert.IsTrue(classCIndividuals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:b"))));
        Assert.HasCount(3, ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:D"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfClassEquivalentToMinCardinalityOnItself()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLDifferentIndividuals([ new OWLNamedIndividual(new RDFResource("ex:b")), new OWLNamedIndividual(new RDFResource("ex:c")) ]),
                new OWLObjectPropertyAssertion(new OWLObjectProperty(new RDFResource("ex:p")), new OWLNamedIndividual(new RDFResource("ex:a")), new OWLNamedIndividual(new RDFResource("ex:b"))),
                new OWLObjectPropertyAssertion(new OWLObjectProperty(new RDFResource("ex:p")), new OWLNamedIndividual(new RDFResource("ex:a")), new OWLNamedIndividual(new RDFResource("ex:c"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:C")), new OWLNamedIndividual(new RDFResource("ex:b"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:C")), new OWLNamedIndividual(new RDFResource("ex:c")))
            ],
            ClassAxioms = [
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("ex:C")),
                    new OWLObjectMinCardinality(new OWLObjectProperty(new RDFResource("ex:p")), 2, new OWLClass(new RDFResource("ex:C"))) ])
            ]
        };

        List<OWLIndividualExpression> classCIndividuals = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:C")));
        Assert.HasCount(3, classCIndividuals);
        Assert.IsTrue(classCIndividuals.Any(iex => iex.GetIRI().Equals(new RDFResource("ex:a"))));
    }

    [TestMethod]
    [Timeout(10000)]
    public void ShouldGetIndividualsOfClassEquivalentToManyEnumerationsWithoutWalkingEveryPath()
    {
        //The shape of W3C WebOnt-description-logic-501 once the TBox phase has closed it: a class equivalent to 10 enumerations,
        //subclass of each of them through axioms holding fresh copies (scm-eqc1) and of itself (scm-cls)
        OWLClass classTorF = new OWLClass(new RDFResource("ex:TorF"));
        OWLObjectOneOf Enumeration(int index)
            => new OWLObjectOneOf([ new OWLNamedIndividual(new RDFResource($"ex:plus{index}")), new OWLNamedIndividual(new RDFResource($"ex:minus{index}")) ]);
        List<int> indexes = Enumerable.Range(1, 10).ToList();
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                .. indexes.Select(index => new OWLEquivalentClasses([ classTorF, Enumeration(index) ])),
                .. indexes.Select(index => new OWLSubClassOf(classTorF, Enumeration(index))),
                new OWLEquivalentClasses([ classTorF, classTorF ]),
                new OWLSubClassOf(classTorF, classTorF),
                new OWLSubClassOf(classTorF, new OWLClass(RDFVocabulary.OWL.THING)),
                new OWLSubClassOf(new OWLClass(RDFVocabulary.OWL.NOTHING), classTorF)
            ]
        };

        //Every enumerated individual is a member, each counted once: crossing the enumerations along every path among them would not end in time
        List<OWLIndividualExpression> classTorFIndividuals = ontology.GetIndividualsOf(classTorF);
        Assert.HasCount(20, classTorFIndividuals);
    }

    [TestMethod]
    [Timeout(10000)]
    public void ShouldGetIndividualsOfClassesEquivalentThroughAnEnumerationWithoutDoublingThem()
    {
        //The shape of W3C WebOnt-equivalentClass-009 once the TBox phase has closed it: B, C and the complement of D are equivalent
        //through the enumeration of A, so that a visit meets each of them again on its own path
        OWLObjectOneOf EnumerationOfA() => new OWLObjectOneOf([ new OWLNamedIndividual(new RDFResource("ex:A")) ]);
        List<OWLClassExpression> ClassExpressions() => [ EnumerationOfA(), new OWLClass(new RDFResource("ex:B")), new OWLClass(new RDFResource("ex:C")),
                                                         new OWLObjectComplementOf(new OWLClass(new RDFResource("ex:D"))) ];
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(RDFVocabulary.OWL.THING), new OWLNamedIndividual(new RDFResource("ex:A")))
            ],
            ClassAxioms = [
                .. ClassExpressions().SelectMany((left, leftIndex) => ClassExpressions().Where((_, rightIndex) => rightIndex != leftIndex)
                                                                                       .Select(right => new OWLEquivalentClasses([ left, right ]))),
                .. ClassExpressions().SelectMany((left, leftIndex) => ClassExpressions().Where((_, rightIndex) => rightIndex != leftIndex)
                                                                                       .Select(right => new OWLSubClassOf(left, right)))
            ]
        };

        //A is the only member of each class: the members met again on a path must not be added back to themselves at every return
        List<OWLIndividualExpression> classBIndividuals = ontology.GetIndividualsOf(new OWLClass(new RDFResource("ex:B")));
        Assert.HasCount(1, classBIndividuals);
        Assert.IsTrue(classBIndividuals[0].GetIRI().Equals(new RDFResource("ex:A")));
    }

    [TestMethod]
    public void ShouldCheckIsNegativeIndividualOf()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:NotMyAnymal")), new OWLNamedIndividual(new RDFResource("ex:Fuffy"))),
                new OWLClassAssertion(new OWLObjectComplementOf(new OWLClass(new RDFResource("ex:Cat"))), new OWLNamedIndividual(new RDFResource("ex:Snoopy")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cat")), new OWLClass(new RDFResource("ex:Animal"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:PersianCat")), new OWLClass(new RDFResource("ex:Cat"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Animal")), new OWLClass(new RDFResource("ex:LivingEntity"))),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:Cat")), new OWLClass(new RDFResource("ex:DomesticFeline")) ]),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:MyAnimals")), new OWLObjectOneOf([ new OWLNamedIndividual(new RDFResource("ex:Fuffy")), new OWLNamedIndividual(new RDFResource("ex:Felix")), new OWLNamedIndividual(new RDFResource("ex:Paco")) ]) ]),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:NotMyAnymal")), new OWLObjectComplementOf(new OWLClass(new RDFResource("ex:MyAnimals"))) ])
            ]
        };

        Assert.IsTrue(ontology.CheckIsNegativeIndividualOf(new OWLClass(new RDFResource("ex:MyAnimals")), new OWLNamedIndividual(new RDFResource("ex:Fuffy")))); //There is a subtle contradiction in this, but it will be detected during ontology validation: Fuffy is ex:NotMyAnimal but is also ex:MyAnimals which is its complement...
        Assert.IsTrue(ontology.CheckIsNegativeIndividualOf(new OWLClass(new RDFResource("ex:Cat")), new OWLNamedIndividual(new RDFResource("ex:Snoopy"))));
        Assert.IsFalse(ontology.CheckIsNegativeIndividualOf(new OWLClass(new RDFResource("ex:Animal")), new OWLNamedIndividual(new RDFResource("ex:Snoopy"))));
    }

    [TestMethod]
    public void ShouldCheckIsLiteralOf()
    {
        Assert.IsFalse((null as OWLOntology).CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.RDFS.LITERAL), new OWLLiteral(new RDFPlainLiteral("hello"))));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(null, new OWLLiteral(new RDFPlainLiteral("hello"))));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.RDFS.LITERAL), null));

        //Datatype
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.RDFS.LITERAL), new OWLLiteral(new RDFPlainLiteral("hello"))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.RDFS.LITERAL), new OWLLiteral(new RDFPlainLiteral("hello","en-US"))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.RDFS.LITERAL), new OWLLiteral(new RDFTypedLiteral("hello", RDFModelEnums.RDFDatatypes.XSD_STRING))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.RDF.LANG_STRING), new OWLLiteral(new RDFPlainLiteral("hello", "en-US"))));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.RDF.LANG_STRING), new OWLLiteral(new RDFPlainLiteral("hello"))));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.RDF.LANG_STRING), new OWLLiteral(new RDFTypedLiteral("hello", RDFModelEnums.RDFDatatypes.XSD_STRING))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.RDF.DIR_LANG_STRING), new OWLLiteral(new RDFPlainLiteral("hello", "en-US--LTR"))));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.RDF.DIR_LANG_STRING), new OWLLiteral(new RDFPlainLiteral("hello", "en-US"))));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.RDF.DIR_LANG_STRING), new OWLLiteral(new RDFPlainLiteral("hello"))));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.RDF.DIR_LANG_STRING), new OWLLiteral(new RDFTypedLiteral("hello", RDFModelEnums.RDFDatatypes.XSD_STRING))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.RDF.PLAIN_LITERAL), new OWLLiteral(new RDFPlainLiteral("hello"))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.RDF.PLAIN_LITERAL), new OWLLiteral(new RDFPlainLiteral("hello", "en-US"))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.RDF.PLAIN_LITERAL), new OWLLiteral(new RDFTypedLiteral("hello", RDFModelEnums.RDFDatatypes.XSD_STRING))));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.XSD.DOUBLE), new OWLLiteral(new RDFPlainLiteral("hello"))));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.XSD.DOUBLE), new OWLLiteral(new RDFPlainLiteral("hello", "en-US"))));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.XSD.DOUBLE), new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(new OWLDatatype(RDFVocabulary.XSD.DOUBLE), new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_DOUBLE))));
        //Enumerate
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(new OWLDataOneOf([
            new OWLLiteral(new RDFPlainLiteral("hello")),
            new OWLLiteral(new RDFPlainLiteral("hi", "en-US")),
            new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)) ]), new OWLLiteral(new RDFPlainLiteral("hello"))));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(new OWLDataOneOf([
            new OWLLiteral(new RDFPlainLiteral("hello")),
            new OWLLiteral(new RDFPlainLiteral("hi", "en-US")),
            new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)) ]), new OWLLiteral(new RDFPlainLiteral("hey"))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(new OWLDataOneOf([
            new OWLLiteral(new RDFPlainLiteral("hello")),
            new OWLLiteral(new RDFPlainLiteral("hi", "en-US")),
            new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)) ]), new OWLLiteral(new RDFPlainLiteral("hi", "en-US"))));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(new OWLDataOneOf([
            new OWLLiteral(new RDFPlainLiteral("hello")),
            new OWLLiteral(new RDFPlainLiteral("hi", "en-US")),
            new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)) ]), new OWLLiteral(new RDFPlainLiteral("hi", "en-UK"))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(new OWLDataOneOf([
            new OWLLiteral(new RDFPlainLiteral("hello")),
            new OWLLiteral(new RDFPlainLiteral("hi", "en-US")),
            new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)) ]), new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(new OWLDataOneOf([
            new OWLLiteral(new RDFPlainLiteral("hello")),
            new OWLLiteral(new RDFPlainLiteral("hi", "en-US")),
            new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)) ]), new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INT))));
        //Composite
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(new OWLDataUnionOf([
            new OWLDataOneOf([
                new OWLLiteral(new RDFPlainLiteral("hello")),
                new OWLLiteral(new RDFPlainLiteral("hi", "en-US")),
                new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)) ]),
            new OWLDatatype(RDFVocabulary.XSD.BOOLEAN) ]), new OWLLiteral(RDFTypedLiteral.False)));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(new OWLDataUnionOf([
            new OWLDataOneOf([
                new OWLLiteral(new RDFPlainLiteral("hello")),
                new OWLLiteral(new RDFPlainLiteral("hi", "en-US")),
                new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)) ]),
            new OWLDatatype(RDFVocabulary.XSD.BOOLEAN) ]), new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_FLOAT))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(new OWLDataIntersectionOf([
            new OWLDataOneOf([
                new OWLLiteral(new RDFPlainLiteral("hello")),
                new OWLLiteral(new RDFPlainLiteral("hi", "en-US")),
                new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)) ]),
            new OWLDatatype(RDFVocabulary.XSD.INTEGER) ]), new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER))));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(new OWLDataIntersectionOf([
            new OWLDataOneOf([
                new OWLLiteral(new RDFPlainLiteral("hello")),
                new OWLLiteral(new RDFPlainLiteral("hi", "en-US")),
                new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)) ]),
            new OWLDatatype(RDFVocabulary.XSD.INTEGER) ]), new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_FLOAT))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(new OWLDataIntersectionOf([
            new OWLDataOneOf([
                new OWLLiteral(new RDFPlainLiteral("hello")),
                new OWLLiteral(new RDFPlainLiteral("hi", "en-US")),
                new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)) ]),
            new OWLDatatype(RDFVocabulary.XSD.INTEGER) ]), new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(new OWLDataComplementOf(
            new OWLDataOneOf([
                new OWLLiteral(new RDFPlainLiteral("hello")),
                new OWLLiteral(new RDFPlainLiteral("hi", "en-US")),
                new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)) ])), new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_FLOAT))));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(new OWLDataComplementOf(
            new OWLDataOneOf([
                new OWLLiteral(new RDFPlainLiteral("hello")),
                new OWLLiteral(new RDFPlainLiteral("hi", "en-US")),
                new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)) ])), new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER))));
        //DatatypeRestriction
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(
            new OWLDatatypeRestriction(
                new OWLDatatype(RDFVocabulary.XSD.STRING),
                [
                    new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INTEGER)), RDFVocabulary.XSD.MIN_LENGTH),
                    new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INTEGER)), RDFVocabulary.XSD.MAX_LENGTH)
                ]),
            new OWLLiteral(new RDFTypedLiteral("abcdef", RDFModelEnums.RDFDatatypes.XSD_STRING))));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(
            new OWLDatatypeRestriction(
                new OWLDatatype(RDFVocabulary.XSD.STRING),
                [
                    new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INTEGER)), RDFVocabulary.XSD.LENGTH)
                ]),
            new OWLLiteral(new RDFTypedLiteral("abc", RDFModelEnums.RDFDatatypes.XSD_STRING))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(
            new OWLDatatypeRestriction(
                new OWLDatatype(RDFVocabulary.XSD.STRING),
                [
                    new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("a.*", RDFModelEnums.RDFDatatypes.XSD_STRING)), RDFVocabulary.XSD.PATTERN)
                ]),
            new OWLLiteral(new RDFTypedLiteral("abc", RDFModelEnums.RDFDatatypes.XSD_STRING))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(
            new OWLDatatypeRestriction(
                new OWLDatatype(RDFVocabulary.XSD.STRING), null),
            new OWLLiteral(new RDFTypedLiteral("abc", RDFModelEnums.RDFDatatypes.XSD_STRING))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(
            new OWLDatatypeRestriction(
                new OWLDatatype(RDFVocabulary.XSD.STRING),
                [
                    new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("3", RDFModelEnums.RDFDatatypes.XSD_INTEGER)), RDFVocabulary.XSD.LENGTH)
                ]),
            new OWLLiteral(new RDFPlainLiteral("abc")))); //A plain literal without language is a string
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(
            new OWLDatatypeRestriction(
                new OWLDatatype(RDFVocabulary.XSD.DOUBLE),
                [
                    new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INTEGER)), RDFVocabulary.XSD.MIN_EXCLUSIVE),
                    new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INTEGER)), RDFVocabulary.XSD.MAX_EXCLUSIVE)
                ]),
            new OWLLiteral(new RDFTypedLiteral("8.35", RDFModelEnums.RDFDatatypes.XSD_DOUBLE))));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(
            new OWLDatatypeRestriction(
                new OWLDatatype(RDFVocabulary.XSD.DOUBLE),
                [
                    new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INTEGER)), RDFVocabulary.XSD.MIN_EXCLUSIVE),
                    new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INTEGER)), RDFVocabulary.XSD.MAX_EXCLUSIVE)
                ]),
            new OWLLiteral(new RDFTypedLiteral("6.0", RDFModelEnums.RDFDatatypes.XSD_DOUBLE))));
        Assert.IsTrue(new OWLOntology().CheckIsLiteralOf(
            new OWLDatatypeRestriction(
                new OWLDatatype(RDFVocabulary.XSD.DOUBLE),
                [
                    new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INTEGER)), RDFVocabulary.XSD.MIN_INCLUSIVE),
                    new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INTEGER)), RDFVocabulary.XSD.MAX_INCLUSIVE)
                ]),
            new OWLLiteral(new RDFTypedLiteral("8.35", RDFModelEnums.RDFDatatypes.XSD_DOUBLE))));
        Assert.IsFalse(new OWLOntology().CheckIsLiteralOf(
            new OWLDatatypeRestriction(
                new OWLDatatype(RDFVocabulary.XSD.FLOAT),
                [
                    new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INTEGER)), RDFVocabulary.XSD.MIN_INCLUSIVE),
                    new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INTEGER)), RDFVocabulary.XSD.MAX_INCLUSIVE)
                ]),
            new OWLLiteral(new RDFTypedLiteral("5.99", RDFModelEnums.RDFDatatypes.XSD_FLOAT))));
    }

    [TestMethod]
    public async Task ShouldCheckIsLiteralOfDefinedDatatypeAsync()
    {
        OWLDatatype alcoholByVolume = new OWLDatatype(new RDFResource("ex:abv"));
        OWLDataProperty alcohol = new OWLDataProperty(new RDFResource("ex:alcohol"));
        OWLNamedIndividual rosso = new OWLNamedIndividual(new RDFResource("ex:rosso-2021"));
        OWLLiteral Decimal(string value) => new OWLLiteral(new RDFTypedLiteral(value, RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
        OWLOntology BuildOntology(string alcoholValue) => new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(alcohol),
                new OWLDeclaration(rosso)
            ],
            DatatypeDefinitionAxioms = [
                new OWLDatatypeDefinition(alcoholByVolume, new OWLDatatypeRestriction(new OWLDatatype(RDFVocabulary.XSD.DECIMAL), [
                    new OWLFacetRestriction(Decimal("0"), RDFVocabulary.XSD.MIN_INCLUSIVE),
                    new OWLFacetRestriction(Decimal("20"), RDFVocabulary.XSD.MAX_INCLUSIVE) ]))
            ],
            DataPropertyAxioms = [ new OWLDataPropertyRange(alcohol, alcoholByVolume) ],
            AssertionAxioms = [ new OWLDataPropertyAssertion(alcohol, rosso, Decimal(alcoholValue)) ]
        };

        //A defined datatype has exactly the values of its definition
        OWLOntology ontology = BuildOntology("13.5");
        Assert.IsTrue(ontology.CheckIsLiteralOf(alcoholByVolume, Decimal("13.5")));
        Assert.IsFalse(ontology.CheckIsLiteralOf(alcoholByVolume, Decimal("135")));
        Assert.IsFalse(ontology.CheckIsLiteralOf(alcoholByVolume, new OWLLiteral(new RDFPlainLiteral("13.5"))));
        Assert.IsFalse(ontology.CheckIsLiteralOf(alcoholByVolume, new OWLLiteral(new RDFTypedLiteral("13.5", RDFModelEnums.RDFDatatypes.XSD_STRING))));

        //The range of a data property is a defined datatype: the value in range is no violation
        OWLValidatorReport validReport = await OWLValidator.Default.ApplyToOntologyAsync(ontology);
        Assert.IsFalse(validReport.Issues.Any(issue => string.Equals(issue.RuleName, nameof(OWLEnums.OWLValidatorRules.DataPropertyRangeAnalysis), StringComparison.Ordinal)));

        //The value out of the definition is a violation
        OWLValidatorReport invalidReport = await OWLValidator.Default.ApplyToOntologyAsync(BuildOntology("135"));
        Assert.IsTrue(invalidReport.Issues.Any(issue => string.Equals(issue.RuleName, nameof(OWLEnums.OWLValidatorRules.DataPropertyRangeAnalysis), StringComparison.Ordinal)));
    }

    [TestMethod]
    public void ShouldCheckIsLiteralOfDatatypeDefinedThroughAnotherDefinedDatatype()
    {
        OWLDatatype alcoholByVolume = new OWLDatatype(new RDFResource("ex:abv"));
        OWLDatatype lightAlcoholByVolume = new OWLDatatype(new RDFResource("ex:lightAbv"));
        OWLDatatype aliasAlcoholByVolume = new OWLDatatype(new RDFResource("ex:aliasAbv"));
        OWLLiteral Decimal(string value) => new OWLLiteral(new RDFTypedLiteral(value, RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
        OWLOntology ontology = new OWLOntology
        {
            DatatypeDefinitionAxioms = [
                new OWLDatatypeDefinition(alcoholByVolume, new OWLDatatypeRestriction(new OWLDatatype(RDFVocabulary.XSD.DECIMAL), [
                    new OWLFacetRestriction(Decimal("0"), RDFVocabulary.XSD.MIN_INCLUSIVE),
                    new OWLFacetRestriction(Decimal("20"), RDFVocabulary.XSD.MAX_INCLUSIVE) ])),
                //Defined on the top of another defined datatype
                new OWLDatatypeDefinition(lightAlcoholByVolume, new OWLDataIntersectionOf([
                    alcoholByVolume,
                    new OWLDatatypeRestriction(new OWLDatatype(RDFVocabulary.XSD.DECIMAL), [
                        new OWLFacetRestriction(Decimal("10"), RDFVocabulary.XSD.MAX_INCLUSIVE) ]) ])),
                new OWLDatatypeDefinition(aliasAlcoholByVolume, alcoholByVolume)
            ]
        };

        Assert.IsTrue(ontology.CheckIsLiteralOf(lightAlcoholByVolume, Decimal("8.5")));
        Assert.IsFalse(ontology.CheckIsLiteralOf(lightAlcoholByVolume, Decimal("13.5")));
        Assert.IsFalse(ontology.CheckIsLiteralOf(lightAlcoholByVolume, Decimal("25")));
        Assert.IsTrue(ontology.CheckIsLiteralOf(aliasAlcoholByVolume, Decimal("13.5")));
        Assert.IsFalse(ontology.CheckIsLiteralOf(aliasAlcoholByVolume, Decimal("25")));

        //The same defined datatype may occur twice in a data range: it is no cycle
        Assert.IsTrue(ontology.CheckIsLiteralOf(new OWLDataIntersectionOf([ alcoholByVolume, aliasAlcoholByVolume ]), Decimal("13.5")));
    }

    [TestMethod]
    public void ShouldNotOverflowCheckingIsLiteralOfDatatypeWithCyclicDefinition()
    {
        OWLDatatype firstDatatype = new OWLDatatype(new RDFResource("ex:first"));
        OWLDatatype secondDatatype = new OWLDatatype(new RDFResource("ex:second"));
        OWLDatatype selfDatatype = new OWLDatatype(new RDFResource("ex:self"));
        OWLOntology ontology = new OWLOntology
        {
            DatatypeDefinitionAxioms = [
                new OWLDatatypeDefinition(firstDatatype, secondDatatype),
                new OWLDatatypeDefinition(secondDatatype, firstDatatype),
                new OWLDatatypeDefinition(selfDatatype, selfDatatype)
            ]
        };
        OWLLiteral literal = new OWLLiteral(new RDFTypedLiteral("13.5", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));

        Assert.IsFalse(ontology.CheckIsLiteralOf(firstDatatype, literal));
        Assert.IsFalse(ontology.CheckIsLiteralOf(secondDatatype, literal));
        Assert.IsFalse(ontology.CheckIsLiteralOf(selfDatatype, literal));
    }

    [TestMethod]
    public void ShouldCheckIsLiteralOfDatatypeRestrictionWithDecimalOrNegativeBounds()
    {
        OWLLiteral Decimal(string value) => new OWLLiteral(new RDFTypedLiteral(value, RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
        OWLDatatypeRestriction Restriction(string bound, RDFResource facet)
            => new OWLDatatypeRestriction(new OWLDatatype(RDFVocabulary.XSD.DECIMAL), [ new OWLFacetRestriction(Decimal(bound), facet) ]);
        OWLOntology ontology = new OWLOntology();

        //A bound with decimals is not dropped
        Assert.IsFalse(ontology.CheckIsLiteralOf(Restriction("15.5", RDFVocabulary.XSD.MIN_EXCLUSIVE), Decimal("10.0")));
        Assert.IsTrue(ontology.CheckIsLiteralOf(Restriction("15.5", RDFVocabulary.XSD.MIN_EXCLUSIVE), Decimal("16.0")));

        //A negative bound is not dropped
        Assert.IsFalse(ontology.CheckIsLiteralOf(Restriction("-1", RDFVocabulary.XSD.MIN_INCLUSIVE), Decimal("-5")));
        Assert.IsTrue(ontology.CheckIsLiteralOf(Restriction("-1", RDFVocabulary.XSD.MIN_INCLUSIVE), Decimal("-0.5")));
    }

    [TestMethod]
    public void ShouldGetIndividualsFromEveryAxiomNamingThem()
    {
        OWLNamedIndividual Idv(string name) => new OWLNamedIndividual(new RDFResource($"ex:{name}"));
        OWLClassExpression OneOf(string name) => new OWLObjectOneOf([ Idv(name) ]);
        OWLObjectProperty op = new OWLObjectProperty(new RDFResource("ex:op"));
        OWLDataProperty dp = new OWLDataProperty(new RDFResource("ex:dp"));
        OWLClass cls = new OWLClass(new RDFResource("ex:C"));
        OWLClass otherCls = new OWLClass(new RDFResource("ex:D"));
        OWLLiteral literal = new OWLLiteral(new RDFPlainLiteral("lit"));
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(Idv("Declared"))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(new OWLObjectHasValue(op, Idv("HasValueInClassAssertion")), Idv("ClassAsserted")),
                //The target is the declared individual, which must be enlisted once
                new OWLObjectPropertyAssertion(op, Idv("Source"), Idv("Declared")),
                new OWLNegativeObjectPropertyAssertion(op, Idv("NegSource"), Idv("NegTarget")),
                new OWLDataPropertyAssertion(dp, Idv("DataSubject"), literal),
                new OWLNegativeDataPropertyAssertion(dp, new OWLAnonymousIndividual("NegDataSubject"), literal),
                new OWLSameIndividual([ Idv("Same1"), Idv("Same2") ]),
                new OWLDifferentIndividuals([ Idv("Different1"), Idv("Different2") ])
            ],
            ClassAxioms = [
                new OWLSubClassOf(new OWLObjectSomeValuesFrom(op, OneOf("OneOfInSomeValuesFrom")),
                    new OWLObjectAllValuesFrom(op, new OWLObjectHasValue(op, Idv("HasValueInAllValuesFrom")))),
                //The unqualified cardinality names no individual
                new OWLEquivalentClasses([ cls, new OWLObjectIntersectionOf([ cls, new OWLObjectHasValue(op, Idv("HasValueInIntersection")) ]),
                    new OWLObjectMaxCardinality(op, 2) ]),
                new OWLDisjointClasses([ cls, new OWLObjectComplementOf(OneOf("OneOfInComplement")) ]),
                new OWLDisjointUnion(cls, [ new OWLObjectUnionOf([ otherCls, new OWLObjectHasValue(op, Idv("HasValueInUnion")) ]), otherCls ])
            ],
            ObjectPropertyAxioms = [
                new OWLObjectPropertyDomain(op, new OWLObjectMinCardinality(op, 1, OneOf("OneOfInMinCardinality"))),
                new OWLObjectPropertyRange(op, new OWLObjectMaxCardinality(op, 1, OneOf("OneOfInMaxCardinality")))
            ],
            DataPropertyAxioms = [
                new OWLDataPropertyDomain(dp, new OWLObjectExactCardinality(op, 1, OneOf("OneOfInExactCardinality")))
            ],
            KeyAxioms = [
                new OWLHasKey(new OWLObjectHasValue(op, Idv("HasValueInKey")), [ dp ])
            ]
        };

        List<OWLIndividualExpression> individuals = OWLAssertionAxiomHelper.GetIndividuals(ontology);

        string[] namedIndividuals = [ "Declared", "HasValueInClassAssertion", "ClassAsserted", "Source", "NegSource", "NegTarget", "DataSubject",
            "Same1", "Same2", "Different1", "Different2", "OneOfInSomeValuesFrom", "HasValueInAllValuesFrom", "HasValueInIntersection",
            "OneOfInComplement", "HasValueInUnion", "OneOfInMinCardinality", "OneOfInMaxCardinality", "OneOfInExactCardinality", "HasValueInKey" ];
        Assert.HasCount(namedIndividuals.Length + 1, individuals);
        foreach (string namedIndividual in namedIndividuals)
            Assert.IsTrue(individuals.Any(iex => iex is OWLNamedIndividual && iex.GetIRI().Equals(new RDFResource($"ex:{namedIndividual}"))), namedIndividual);
        Assert.IsTrue(individuals.Any(iex => iex is OWLAnonymousIndividual));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfThingAsEveryIndividual()
    {
        //Neither individual has a class assertion: one is only declared, the other only has a data assertion
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://example.org/a")))
            ],
            AssertionAxioms = [
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("http://example.org/dp")),
                    new OWLNamedIndividual(new RDFResource("http://example.org/b")), new OWLLiteral(new RDFPlainLiteral("1")))
            ]
        };

        List<OWLIndividualExpression> individuals = ontology.GetIndividualsOf(new OWLClass(RDFVocabulary.OWL.THING));

        Assert.HasCount(2, individuals);
        Assert.IsTrue(individuals.Any(iex => iex.GetIRI().Equals(new RDFResource("http://example.org/a"))));
        Assert.IsTrue(individuals.Any(iex => iex.GetIRI().Equals(new RDFResource("http://example.org/b"))));
        Assert.IsTrue(ontology.CheckIsIndividualOf(new OWLClass(RDFVocabulary.OWL.THING), new OWLNamedIndividual(new RDFResource("http://example.org/a"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfClassHavingThingAsSubclassOrEquivalent()
    {
        //owl:Thing below C and equivalent to D makes both of them hold every individual
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://example.org/a"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://example.org/b")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(RDFVocabulary.OWL.THING), new OWLClass(new RDFResource("http://example.org/C"))),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("http://example.org/D")), new OWLClass(RDFVocabulary.OWL.THING) ])
            ]
        };

        Assert.HasCount(2, ontology.GetIndividualsOf(new OWLClass(new RDFResource("http://example.org/C"))));
        Assert.HasCount(2, ontology.GetIndividualsOf(new OWLClass(new RDFResource("http://example.org/D"))));
    }

    [TestMethod]
    public void ShouldGetIndividualsOfSomeValuesFromThingWithUntypedFiller()
    {
        //The target of the assertion has no class assertion, yet as an individual it is a member of owl:Thing
        OWLObjectProperty knows = new OWLObjectProperty(new RDFResource("http://example.org/knows"));
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(knows, new OWLNamedIndividual(new RDFResource("http://example.org/a")),
                    new OWLNamedIndividual(new RDFResource("http://example.org/b")))
            ]
        };

        List<OWLIndividualExpression> individuals = ontology.GetIndividualsOf(new OWLObjectSomeValuesFrom(knows, new OWLClass(RDFVocabulary.OWL.THING)));

        Assert.HasCount(1, individuals);
        Assert.IsTrue(individuals[0].GetIRI().Equals(new RDFResource("http://example.org/a")));
    }

    [TestMethod]
    public void ShouldCalibrateObjectAssertionsWithoutChangingOntology()
    {
        OWLObjectProperty knows = new OWLObjectProperty(new RDFResource("http://example.org/knows"));
        OWLNamedIndividual alice = new OWLNamedIndividual(new RDFResource("http://example.org/alice"));
        OWLNamedIndividual bob = new OWLNamedIndividual(new RDFResource("http://example.org/bob"));
        OWLObjectPropertyAssertion inverseAssertion = new OWLObjectPropertyAssertion(new OWLObjectInverseOf(knows), alice, bob);
        OWLOntology ontology = new OWLOntology { AssertionAxioms = [ inverseAssertion ] };

        List<OWLObjectPropertyAssertion> calibratedAssertions = OWLAssertionAxiomHelper.CalibrateObjectAssertions(ontology);

        Assert.HasCount(1, calibratedAssertions);
        Assert.IsTrue(calibratedAssertions[0].ObjectPropertyExpression.GetIRI().Equals(knows.GetIRI()));
        Assert.IsTrue(calibratedAssertions[0].SourceIndividualExpression.GetIRI().Equals(bob.GetIRI()));
        Assert.IsTrue(calibratedAssertions[0].TargetIndividualExpression.GetIRI().Equals(alice.GetIRI()));
        Assert.IsInstanceOfType<OWLObjectInverseOf>(inverseAssertion.ObjectPropertyExpression);
        Assert.IsTrue(inverseAssertion.SourceIndividualExpression.GetIRI().Equals(alice.GetIRI()));
        Assert.IsTrue(inverseAssertion.TargetIndividualExpression.GetIRI().Equals(bob.GetIRI()));
    }

    [TestMethod]
    public void ShouldCalibrateNegativeObjectAssertionsWithoutChangingOntology()
    {
        OWLObjectProperty knows = new OWLObjectProperty(new RDFResource("http://example.org/knows"));
        OWLNamedIndividual alice = new OWLNamedIndividual(new RDFResource("http://example.org/alice"));
        OWLNamedIndividual bob = new OWLNamedIndividual(new RDFResource("http://example.org/bob"));
        OWLNegativeObjectPropertyAssertion inverseDenial = new OWLNegativeObjectPropertyAssertion(new OWLObjectInverseOf(knows), alice, bob);
        OWLOntology ontology = new OWLOntology { AssertionAxioms = [ inverseDenial ] };

        List<OWLNegativeObjectPropertyAssertion> calibratedDenials = OWLAssertionAxiomHelper.CalibrateNegativeObjectAssertions(ontology);

        Assert.HasCount(1, calibratedDenials);
        Assert.IsTrue(calibratedDenials[0].ObjectPropertyExpression.GetIRI().Equals(knows.GetIRI()));
        Assert.IsTrue(calibratedDenials[0].SourceIndividualExpression.GetIRI().Equals(bob.GetIRI()));
        Assert.IsInstanceOfType<OWLObjectInverseOf>(inverseDenial.ObjectPropertyExpression);
        Assert.IsTrue(inverseDenial.SourceIndividualExpression.GetIRI().Equals(alice.GetIRI()));
    }

    [TestMethod]
    public void ShouldReadPlainLiteralAsString()
    {
        OWLOntology ontology = new OWLOntology();
        OWLDatatype xsdString = new OWLDatatype(RDFVocabulary.XSD.STRING);
        OWLLiteral plainLiteral = new OWLLiteral(new RDFPlainLiteral("hello"));
        OWLLiteral languagedLiteral = new OWLLiteral(new RDFPlainLiteral("hello", "en-US"));
        OWLLiteral typedLiteral = new OWLLiteral(new RDFTypedLiteral("hello", RDFModelEnums.RDFDatatypes.XSD_STRING));

        //Only the language keeps a literal out of xsd:string
        Assert.IsTrue(ontology.CheckIsLiteralOf(xsdString, plainLiteral));
        Assert.IsFalse(ontology.CheckIsLiteralOf(xsdString, languagedLiteral));
        Assert.IsFalse(ontology.CheckIsLiteralOf(new OWLDataComplementOf(xsdString), plainLiteral));
        Assert.IsTrue(ontology.CheckIsLiteralOf(new OWLDataComplementOf(xsdString), languagedLiteral));

        //Both forms are the same value of an enumeration
        Assert.IsTrue(ontology.CheckIsLiteralOf(new OWLDataOneOf([ typedLiteral ]), plainLiteral));
        Assert.IsTrue(ontology.CheckIsLiteralOf(new OWLDataOneOf([ plainLiteral ]), typedLiteral));
        Assert.IsFalse(ontology.CheckIsLiteralOf(new OWLDataOneOf([ plainLiteral ]), languagedLiteral));

        //The facets of xsd:string apply to it
        OWLLiteral five = new OWLLiteral(new RDFTypedLiteral("5", RDFModelEnums.RDFDatatypes.XSD_INTEGER));
        OWLLiteral six = new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INTEGER));
        Assert.IsTrue(ontology.CheckIsLiteralOf(new OWLDatatypeRestriction(xsdString, [ new OWLFacetRestriction(five, RDFVocabulary.XSD.LENGTH) ]), plainLiteral));
        Assert.IsFalse(ontology.CheckIsLiteralOf(new OWLDatatypeRestriction(xsdString, [ new OWLFacetRestriction(six, RDFVocabulary.XSD.MIN_LENGTH) ]), plainLiteral));
        Assert.IsFalse(ontology.CheckIsLiteralOf(new OWLDatatypeRestriction(xsdString, [ new OWLFacetRestriction(five, RDFVocabulary.XSD.LENGTH) ]), languagedLiteral));
    }

    [TestMethod]
    [DataRow("5", "byte", "integer", true)]
    [DataRow("5", "byte", "decimal", true)]
    [DataRow("5", "integer", "byte", true)]
    [DataRow("500", "integer", "byte", false)]
    [DataRow("5.0", "decimal", "integer", true)]
    [DataRow("5.5", "decimal", "integer", false)]
    [DataRow("-5", "int", "nonNegativeInteger", false)]
    [DataRow("5", "integer", "double", false)]
    [DataRow("5", "double", "decimal", false)]
    [DataRow("5", "float", "double", false)]
    [DataRow("abc", "token", "string", true)]
    [DataRow("abc", "string", "token", true)]
    [DataRow("5", "string", "integer", false)]
    [DataRow("5", "integer", "string", false)]
    [DataRow("http://ex.org/", "anyURI", "string", false)]
    public void ShouldCheckIsLiteralOfByValue(string value, string literalDatatype, string rangeDatatype, bool expectsMember)
    {
        OWLDatatype Datatype(string name) => new OWLDatatype(new RDFResource($"{RDFVocabulary.XSD.BASE_URI}{name}"));
        OWLLiteral literal = new OWLLiteral(new RDFTypedLiteral(value, RDFDatatypeRegister.GetDatatype($"{RDFVocabulary.XSD.BASE_URI}{literalDatatype}")));

        Assert.AreEqual(expectsMember, new OWLOntology().CheckIsLiteralOf(Datatype(rangeDatatype), literal));
        //A restriction without facets has the values of its datatype
        Assert.AreEqual(expectsMember, new OWLOntology().CheckIsLiteralOf(new OWLDatatypeRestriction(Datatype(rangeDatatype), []), literal));
    }

    [TestMethod]
    public void ShouldCountValuesOnceForDataMinCardinality()
    {
        OWLDataProperty dataProperty = new OWLDataProperty(new RDFResource("ex:dp"));
        OWLNamedIndividual individual = new OWLNamedIndividual(new RDFResource("ex:i"));
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(dataProperty, individual, new OWLLiteral(new RDFPlainLiteral("red"))));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(dataProperty, individual, new OWLLiteral(new RDFTypedLiteral("red", RDFModelEnums.RDFDatatypes.XSD_STRING))));
        Assert.IsFalse(ontology.CheckIsIndividualOf(new OWLDataMinCardinality(dataProperty, 2), individual));
        Assert.IsTrue(ontology.CheckIsIndividualOf(new OWLDataHasValue(dataProperty, new OWLLiteral(new RDFPlainLiteral("red"))), individual));

        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(dataProperty, individual, new OWLLiteral(new RDFPlainLiteral("red", "en"))));
        Assert.IsTrue(ontology.CheckIsIndividualOf(new OWLDataMinCardinality(dataProperty, 2), individual));
    }

    [TestMethod]
    [DataRow("decimal", "14.50", true)]
    [DataRow("decimal", "14.5", false)]
    [DataRow("string", "14.50", true)]
    public void ShouldMatchPatternsAgainstLiteralsAsWritten(string datatype, string value, bool expectsMember)
    {
        RDFDatatype rdfDatatype = RDFDatatypeRegister.GetDatatype($"{RDFVocabulary.XSD.BASE_URI}{datatype}");
        OWLDatatypeRestriction twoDecimals = new OWLDatatypeRestriction(new OWLDatatype(new RDFResource(rdfDatatype.ToString())),
            [ new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral(@"^\d+\.\d\d$", RDFModelEnums.RDFDatatypes.XSD_STRING)), RDFVocabulary.XSD.PATTERN) ]);

        Assert.AreEqual(expectsMember, new OWLOntology().CheckIsLiteralOf(twoDecimals, new OWLLiteral(new RDFTypedLiteral(value, rdfDatatype))));
    }

    [TestMethod]
    [DataRow("dateTime", "2020-01-01T00:00:00Z", "2019-12-31T23:59:59Z", "2020-01-01T00:00:00Z", "2020-01-01T00:00:01Z")]
    [DataRow("dateTimeStamp", "2020-01-01T00:00:00Z", "2019-12-31T23:59:59Z", "2020-01-01T02:00:00+02:00", "2020-01-01T00:00:01Z")]
    [DataRow("date", "2020-01-01Z", "2019-12-31Z", "2020-01-01Z", "2020-01-02Z")]
    [DataRow("integer", "9007199254740993", "9007199254740992", "9007199254740993", "9007199254740994")]
    [DataRow("decimal", "-1.5", "-1.50001", "-1.50", "-1.49999")]
    [DataRow("double", "1000", "9.99E2", "1E3", "1.001E3")]
    public void ShouldCompareBoundsByValue(string datatype, string bound, string lowerValue, string sameValue, string higherValue)
    {
        OWLLiteral Literal(string value) => new OWLLiteral(new RDFTypedLiteral(value, RDFDatatypeRegister.GetDatatype($"{RDFVocabulary.XSD.BASE_URI}{datatype}")));
        string Accepted(RDFResource facet)
        {
            OWLDatatypeRestriction restriction = new OWLDatatypeRestriction(new OWLDatatype(new RDFResource($"{RDFVocabulary.XSD.BASE_URI}{datatype}")), [ new OWLFacetRestriction(Literal(bound), facet) ]);
            return string.Join(" ", new[] { lowerValue, sameValue, higherValue }.Select(value => new OWLOntology().CheckIsLiteralOf(restriction, Literal(value)) ? "in" : "out"));
        }

        Assert.AreEqual("out in in", Accepted(RDFVocabulary.XSD.MIN_INCLUSIVE));
        Assert.AreEqual("out out in", Accepted(RDFVocabulary.XSD.MIN_EXCLUSIVE));
        Assert.AreEqual("in in out", Accepted(RDFVocabulary.XSD.MAX_INCLUSIVE));
        Assert.AreEqual("in out out", Accepted(RDFVocabulary.XSD.MAX_EXCLUSIVE));
    }

    [TestMethod]
    [DataRow("0", "xsd:double", "NaN", false)]
    [DataRow("0", "xsd:double", "INF", true)]
    [DataRow("zero", "xsd:string", "5", true)]
    public void ShouldCompareBoundsOfNumbersOnlyWithNumbers(string bound, string boundDatatype, string value, bool expectsMember)
    {
        OWLLiteral Literal(string lexicalForm, string datatype) => new OWLLiteral(new RDFTypedLiteral(lexicalForm, RDFDatatypeRegister.GetDatatype($"{RDFVocabulary.XSD.BASE_URI}{datatype.Split(':')[1]}")));
        OWLDatatypeRestriction restriction = new OWLDatatypeRestriction(new OWLDatatype(RDFVocabulary.XSD.DOUBLE), [ new OWLFacetRestriction(Literal(bound, boundDatatype), RDFVocabulary.XSD.MIN_INCLUSIVE) ]);

        Assert.AreEqual(expectsMember, new OWLOntology().CheckIsLiteralOf(restriction, Literal(value, "xsd:double")));
    }

    //The literals of the grid below, each with the datatypes holding its value and its place in their order (null when it has none):
    //both are written by hand from OWL 2 Structural Specification 4 and XSD 1.1 Part 2, never computed by the library
    private static readonly (string Value, string Datatype, string[] Datatypes, IComparable Order)[] GridLiterals =
    [
        ("5", "integer", [ "integer", "byte", "nonNegativeInteger", "decimal" ], 5m),
        ("-5", "integer", [ "integer", "byte", "decimal" ], -5m),
        ("5", "byte", [ "integer", "byte", "nonNegativeInteger", "decimal" ], 5m),
        ("500", "nonNegativeInteger", [ "integer", "nonNegativeInteger", "decimal" ], 500m),
        ("9007199254740993", "integer", [ "integer", "nonNegativeInteger", "decimal" ], 9007199254740993m),
        ("5.0", "decimal", [ "integer", "byte", "nonNegativeInteger", "decimal" ], 5m),
        ("14.50", "decimal", [ "decimal" ], 14.5m),
        ("-0.5", "decimal", [ "decimal" ], -0.5m),
        ("5", "double", [ "double" ], 5d),
        ("1E3", "double", [ "double" ], 1000d),
        ("INF", "double", [ "double" ], double.PositiveInfinity),
        ("-INF", "double", [ "double" ], double.NegativeInfinity),
        ("NaN", "double", [ "double" ], null),
        ("5", "float", [ "float" ], 5d),
        ("red", "string", [ "string", "token" ], null),
        ("14.50", "string", [ "string", "token" ], null),
        ("", "string", [ "string", "token" ], null),
        ("red", "token", [ "string", "token" ], null),
        ("true", "boolean", [ "boolean" ], null),
        ("http://ex.org/", "anyURI", [ "anyURI" ], null),
        ("2020-01-01T00:00:00Z", "dateTime", [ "dateTime", "dateTimeStamp" ], new DateTime(2020, 1, 1)),
        ("2019-06-01T12:00:00Z", "dateTimeStamp", [ "dateTime", "dateTimeStamp" ], new DateTime(2019, 6, 1, 12, 0, 0)),
        ("2020-01-01Z", "date", [ "date" ], new DateTime(2020, 1, 1)),
        ("12:00:00Z", "time", [ "time" ], null)
    ];
    private static readonly string[] GridDatatypes = [ "integer", "byte", "nonNegativeInteger", "decimal", "double", "float", "string", "token", "boolean", "anyURI", "dateTime", "dateTimeStamp", "date", "time" ];

    private static OWLDatatype GridDatatype(string name) => new OWLDatatype(new RDFResource($"{RDFVocabulary.XSD.BASE_URI}{name}"));
    private static OWLLiteral GridLiteral(string value, string datatype) => new OWLLiteral(new RDFTypedLiteral(value, RDFDatatypeRegister.GetDatatype($"{RDFVocabulary.XSD.BASE_URI}{datatype}")));

    //Checks every literal of the grid against the given range on every datatype, naming all the wrong answers at once
    private static void AssertGrid(string facets, Func<OWLDatatype, OWLDataRangeExpression> buildRange, Func<(string Value, string Datatype, string[] Datatypes, IComparable Order), bool> respectsFacets, bool isComplement = false)
    {
        List<string> wrongAnswers = [];
        foreach (string datatype in GridDatatypes)
            foreach ((string Value, string Datatype, string[] Datatypes, IComparable Order) literal in GridLiterals)
            {
                bool expectsMember = (literal.Datatypes.Contains(datatype) && respectsFacets(literal)) != isComplement;
                if (new OWLOntology().CheckIsLiteralOf(buildRange(GridDatatype(datatype)), GridLiteral(literal.Value, literal.Datatype)) != expectsMember)
                    wrongAnswers.Add($"{datatype}[{facets}] should {(expectsMember ? "hold" : "refuse")} '{literal.Value}'^^{literal.Datatype}");
            }
        Assert.IsEmpty(wrongAnswers, string.Join(Environment.NewLine, wrongAnswers));
    }

    [TestMethod]
    public void ShouldCheckEveryLiteralAgainstEveryDatatype()
    {
        AssertGrid("", datatype => datatype, _ => true);
        AssertGrid("", datatype => new OWLDatatypeRestriction(datatype, []), _ => true);
        AssertGrid("not", datatype => new OWLDataComplementOf(datatype), _ => true, isComplement: true);
    }

    [TestMethod]
    [DataRow("0", "integer")]
    [DataRow("5.0", "decimal")]
    [DataRow("14.5", "decimal")]
    [DataRow("9007199254740992", "integer")]
    [DataRow("5", "double")]
    [DataRow("2020-01-01T00:00:00Z", "dateTime")]
    [DataRow("2020-01-01Z", "date")]
    [DataRow("red", "string")]
    public void ShouldCheckEveryLiteralAgainstEveryBound(string bound, string boundDatatype)
    {
        OWLLiteral boundLiteral = GridLiteral(bound, boundDatatype);
        bool isNumber = boundDatatype is "integer" or "decimal" or "double";

        //A bound orders the numbers with the numbers and the instants with those of its own datatype, restricting nothing else: NaN has no order with any number
        bool Respects((string Value, string Datatype, string[] Datatypes, IComparable Order) literal, Func<int, bool> isWithin)
        {
            if (literal.Value == "NaN")
                return !isNumber;
            switch (literal.Order)
            {
                case decimal number when isNumber:
                    return isWithin(number.CompareTo(decimal.Parse(bound, System.Globalization.CultureInfo.InvariantCulture)));
                case double number when isNumber:
                    return isWithin(number.CompareTo(double.Parse(bound, System.Globalization.CultureInfo.InvariantCulture)));
                case DateTime instant when literal.Datatypes.Contains(boundDatatype):
                    return isWithin(instant.CompareTo(new DateTime(2020, 1, 1)));
                default:
                    return true;
            }
        }
        void AssertBound(RDFResource facet, Func<int, bool> isWithin)
            => AssertGrid($"{facet} {bound}", datatype => new OWLDatatypeRestriction(datatype, [ new OWLFacetRestriction(boundLiteral, facet) ]), literal => Respects(literal, isWithin));

        AssertBound(RDFVocabulary.XSD.MIN_INCLUSIVE, comparison => comparison >= 0);
        AssertBound(RDFVocabulary.XSD.MIN_EXCLUSIVE, comparison => comparison > 0);
        AssertBound(RDFVocabulary.XSD.MAX_INCLUSIVE, comparison => comparison <= 0);
        AssertBound(RDFVocabulary.XSD.MAX_EXCLUSIVE, comparison => comparison < 0);
    }

    [TestMethod]
    public void ShouldCheckEveryLiteralAgainstFacetsOnItsText()
    {
        //The text is the one kept by the literal, since RDFSharp rewrites some numbers as it builds them ("1E3" becomes "1000")
        void AssertText(RDFResource facet, string value, string datatype, Func<string, bool> respects)
            => AssertGrid($"{facet} {value}", baseDatatype => new OWLDatatypeRestriction(baseDatatype, [ new OWLFacetRestriction(GridLiteral(value, datatype), facet) ]), literal => respects(GridLiteral(literal.Value, literal.Datatype).Value));

        AssertText(RDFVocabulary.XSD.LENGTH, "3", "integer", text => text.Length == 3);
        AssertText(RDFVocabulary.XSD.MIN_LENGTH, "3", "nonNegativeInteger", text => text.Length >= 3);
        AssertText(RDFVocabulary.XSD.MAX_LENGTH, "3", "integer", text => text.Length <= 3);
        AssertText(RDFVocabulary.XSD.PATTERN, @"^\d+\.\d\d$", "string", text => text == "14.50");
        AssertText(RDFVocabulary.XSD.PATTERN, "^red$", "string", text => text == "red");
    }

    [TestMethod]
    public void ShouldCheckLengthFacetsCountingInTheUnitOfTheDatatype()
    {
        OWLOntology ontology = new OWLOntology();

        //Tells whether the value belongs to its datatype restricted by the given length facet
        bool Respects(string value, RDFModelEnums.RDFDatatypes datatype, RDFResource facet, int length)
            => ontology.CheckIsLiteralOf(
                new OWLDatatypeRestriction(new OWLDatatype(new RDFResource(datatype.GetDatatypeFromEnum())),
                    [ new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral(length.ToString(), RDFModelEnums.RDFDatatypes.XSD_INTEGER)), facet) ]),
                new OWLLiteral(new RDFTypedLiteral(value, datatype)));

        //Binary values are as long as their octets
        Assert.IsTrue(Respects("0FB7", RDFModelEnums.RDFDatatypes.XSD_HEXBINARY, RDFVocabulary.XSD.LENGTH, 2));
        Assert.IsFalse(Respects("0FB7", RDFModelEnums.RDFDatatypes.XSD_HEXBINARY, RDFVocabulary.XSD.MIN_LENGTH, 3));
        Assert.IsTrue(Respects("cmVk", RDFModelEnums.RDFDatatypes.XSD_BASE64BINARY, RDFVocabulary.XSD.LENGTH, 3));
        Assert.IsTrue(Respects("cmU=", RDFModelEnums.RDFDatatypes.XSD_BASE64BINARY, RDFVocabulary.XSD.MAX_LENGTH, 2));

        //Strings are as long as their characters, also those outside the basic plane
        Assert.IsTrue(Respects("\U0001F600", RDFModelEnums.RDFDatatypes.XSD_STRING, RDFVocabulary.XSD.LENGTH, 1));
        Assert.IsFalse(Respects("\U0001F600", RDFModelEnums.RDFDatatypes.XSD_STRING, RDFVocabulary.XSD.MIN_LENGTH, 2));
        Assert.IsTrue(Respects("a\U0001F600", RDFModelEnums.RDFDatatypes.XSD_STRING, RDFVocabulary.XSD.MAX_LENGTH, 2));
    }

    [TestMethod]
    [DataRow("b", "abc", false)]
    [DataRow("a(b|c)", "ab", true)]
    [DataRow("a(b|c)", "abd", false)]
    [DataRow("red|green", "green", true)]
    [DataRow("red|green", "darkred", false)]
    [DataRow("red", "red\n", false)]
    [DataRow("^[a-z]+$", "red", true)]
    [DataRow("^a", "abc", false)]
    public void ShouldMatchPatternsAgainstTheWholeLiteral(string pattern, string value, bool expectsMember)
    {
        OWLDatatypeRestriction restriction = new OWLDatatypeRestriction(new OWLDatatype(RDFVocabulary.XSD.STRING),
            [ new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral(pattern, RDFModelEnums.RDFDatatypes.XSD_STRING)), RDFVocabulary.XSD.PATTERN) ]);

        Assert.AreEqual(expectsMember, new OWLOntology().CheckIsLiteralOf(restriction, new OWLLiteral(new RDFTypedLiteral(value, RDFModelEnums.RDFDatatypes.XSD_STRING))));
    }
    #endregion
}