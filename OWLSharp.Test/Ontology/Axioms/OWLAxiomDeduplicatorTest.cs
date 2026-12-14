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
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using RDFSharp.Model;

namespace OWLSharp.Test.Ontology.Axioms;

[TestClass]
public class OWLAxiomDeduplicatorTest
{
    #region Tests
    [TestMethod]
    public async Task ShouldDeduplicateNullOntologyAsync()
        => await (null as OWLOntology).DeduplicateAsync();

    [TestMethod]
    public async Task ShouldRemoveCopiesWrittenIdenticallyAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        ontology.DeclareEntity(new OWLClass(RDFVocabulary.FOAF.PERSON));
        ontology.DeclareEntity(new OWLClass(RDFVocabulary.FOAF.PERSON));
        ontology.DeclareClassAxiom(new OWLSubClassOf(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.AGENT)));
        ontology.DeclareClassAxiom(new OWLSubClassOf(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.AGENT)));
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLNamedIndividual(new RDFResource("ex:Mark"))));
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLNamedIndividual(new RDFResource("ex:Mark"))));
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLNamedIndividual(new RDFResource("ex:Mark"))));
        ontology.DeclareRule(new SWRLRule(new RDFPlainLiteral("SWRL1"), new RDFPlainLiteral("rule"), new SWRLAntecedent(), new SWRLConsequent()));
        ontology.DeclareRule(new SWRLRule(new RDFPlainLiteral("SWRL1"), new RDFPlainLiteral("rule"), new SWRLAntecedent(), new SWRLConsequent()));

        await ontology.DeduplicateAsync();

        Assert.HasCount(1, ontology.DeclarationAxioms);
        Assert.HasCount(1, ontology.ClassAxioms);
        Assert.HasCount(1, ontology.AssertionAxioms);
        Assert.HasCount(1, ontology.Rules);
    }

    [TestMethod]
    public async Task ShouldKeepAssertedCopyOverImportedAndInferredOnesAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        OWLSubClassOf inferredAxiom = new OWLSubClassOf(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.AGENT)) { IsInference = true };
        OWLSubClassOf importedAxiom = new OWLSubClassOf(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.AGENT)) { IsImport = true };
        OWLSubClassOf assertedAxiom = new OWLSubClassOf(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.AGENT));
        ontology.ClassAxioms.AddRange([inferredAxiom, importedAxiom, assertedAxiom]);

        await ontology.DeduplicateAsync();

        Assert.HasCount(1, ontology.ClassAxioms);
        Assert.AreSame(assertedAxiom, ontology.ClassAxioms[0]);
    }

    [TestMethod]
    public async Task ShouldKeepImportedCopyOverInferredOneAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        SWRLRule importedRule = new SWRLRule(new RDFPlainLiteral("SWRL1"), new RDFPlainLiteral("rule"), new SWRLAntecedent(), new SWRLConsequent()) { IsImport = true };
        SWRLRule assertedRule = new SWRLRule(new RDFPlainLiteral("SWRL1"), new RDFPlainLiteral("rule"), new SWRLAntecedent(), new SWRLConsequent());
        OWLClassAssertion inferredAssertion = new OWLClassAssertion(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLNamedIndividual(new RDFResource("ex:Mark"))) { IsInference = true };
        OWLClassAssertion importedAssertion = new OWLClassAssertion(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLNamedIndividual(new RDFResource("ex:Mark"))) { IsImport = true };
        ontology.AssertionAxioms.AddRange([inferredAssertion, importedAssertion]);
        ontology.Rules.AddRange([importedRule, assertedRule]);

        await ontology.DeduplicateAsync();

        Assert.HasCount(1, ontology.AssertionAxioms);
        Assert.AreSame(importedAssertion, ontology.AssertionAxioms[0]);
        Assert.HasCount(1, ontology.Rules);
        Assert.AreSame(assertedRule, ontology.Rules[0]);
    }

    [TestMethod]
    public async Task ShouldKeepFirstCopyAtEqualProvenanceAndOrderOfKeptAxiomsAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        OWLClassAssertion markAssertion = new OWLClassAssertion(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLNamedIndividual(new RDFResource("ex:Mark")));
        OWLClassAssertion steveAssertion = new OWLClassAssertion(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLNamedIndividual(new RDFResource("ex:Steve")));
        OWLClassAssertion markCopy = new OWLClassAssertion(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLNamedIndividual(new RDFResource("ex:Mark")));
        OWLClassAssertion johnAssertion = new OWLClassAssertion(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLNamedIndividual(new RDFResource("ex:John")));
        ontology.AssertionAxioms.AddRange([markAssertion, steveAssertion, markCopy, johnAssertion]);

        await ontology.DeduplicateAsync();

        Assert.HasCount(3, ontology.AssertionAxioms);
        Assert.AreSame(markAssertion, ontology.AssertionAxioms[0]);
        Assert.AreSame(steveAssertion, ontology.AssertionAxioms[1]);
        Assert.AreSame(johnAssertion, ontology.AssertionAxioms[2]);
    }

    [TestMethod]
    public async Task ShouldCleanAspectsOfKnowledgeInPlaceAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLNamedIndividual(new RDFResource("ex:Mark"))));
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLNamedIndividual(new RDFResource("ex:Mark"))));
        List<OWLAssertionAxiom> assertionAxioms = ontology.AssertionAxioms;

        await ontology.DeduplicateAsync();

        Assert.AreSame(assertionAxioms, ontology.AssertionAxioms);
        Assert.HasCount(1, assertionAxioms);
    }

    [TestMethod]
    public async Task ShouldKeepCopiesWrittenDifferentlyWhenRemovingIdenticalOnesAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        ontology.DeclareClassAxiom(new OWLEquivalentClasses([new OWLClass(new RDFResource("ex:Student")), new OWLClass(new RDFResource("ex:Pupil"))]));
        ontology.DeclareClassAxiom(new OWLEquivalentClasses([new OWLClass(new RDFResource("ex:Pupil")), new OWLClass(new RDFResource("ex:Student"))]));

        await ontology.DeduplicateAsync();

        Assert.HasCount(2, ontology.ClassAxioms);
    }

    [TestMethod]
    public async Task ShouldKeepPlaceOfFirstCopyForStrongerCopyAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        OWLClassAssertion inferredDog = new OWLClassAssertion(new OWLClass(new RDFResource("ex:Animal")), new OWLNamedIndividual(new RDFResource("ex:Dog"))) { IsInference = true };
        OWLClassAssertion cat = new OWLClassAssertion(new OWLClass(new RDFResource("ex:Animal")), new OWLNamedIndividual(new RDFResource("ex:Cat")));
        OWLClassAssertion mouse = new OWLClassAssertion(new OWLClass(new RDFResource("ex:Animal")), new OWLNamedIndividual(new RDFResource("ex:Mouse")));
        OWLClassAssertion assertedDog = new OWLClassAssertion(new OWLClass(new RDFResource("ex:Animal")), new OWLNamedIndividual(new RDFResource("ex:Dog")));
        OWLClassAssertion catCopy = new OWLClassAssertion(new OWLClass(new RDFResource("ex:Animal")), new OWLNamedIndividual(new RDFResource("ex:Cat")));
        OWLClassAssertion bird = new OWLClassAssertion(new OWLClass(new RDFResource("ex:Animal")), new OWLNamedIndividual(new RDFResource("ex:Bird")));
        ontology.AssertionAxioms.AddRange([inferredDog, cat, mouse, assertedDog, catCopy, bird]);

        await ontology.DeduplicateAsync();

        //Dog, cat, mouse, dog, cat, bird becomes dog, cat, mouse, bird: the asserted dog takes the place of the inferred one
        Assert.HasCount(4, ontology.AssertionAxioms);
        Assert.AreSame(assertedDog, ontology.AssertionAxioms[0]);
        Assert.AreSame(cat, ontology.AssertionAxioms[1]);
        Assert.AreSame(mouse, ontology.AssertionAxioms[2]);
        Assert.AreSame(bird, ontology.AssertionAxioms[3]);
    }
    #endregion
}