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
using OWLSharp.Proposer;
using OWLSharp.Reasoner;
using OWLSharp.Validator;
using RDFSharp.Model;
using RDFSharp.Query;

namespace OWLSharp.Test.Proposer;

[TestClass]
public class OWLProposalHelperTest
{
    #region Vocabulary
    private static readonly OWLClass Animal = new OWLClass(new RDFResource("ex:Animal"));
    private static readonly OWLClass Bird = new OWLClass(new RDFResource("ex:Bird"));
    private static readonly OWLClass Fish = new OWLClass(new RDFResource("ex:Fish"));
    private static readonly OWLClass Penguin = new OWLClass(new RDFResource("ex:Penguin"));
    private static readonly OWLClass Robin = new OWLClass(new RDFResource("ex:Robin"));
    private static readonly OWLClass Person = new OWLClass(new RDFResource("ex:Person"));
    private static readonly OWLObjectProperty Owns = new OWLObjectProperty(new RDFResource("ex:owns"));
    private static readonly OWLNamedIndividual Tweety = new OWLNamedIndividual(new RDFResource("ex:tweety"));
    private static readonly OWLNamedIndividual Nemo = new OWLNamedIndividual(new RDFResource("ex:nemo"));
    private static readonly OWLNamedIndividual Bob = new OWLNamedIndividual(new RDFResource("ex:bob"));
    #endregion

    #region Utilities
    private static OWLOntology BuildOntology(params OWLAxiom[] furtherAxioms)
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        List<OWLAxiom> axioms =
        [
            new OWLDeclaration(Animal), new OWLDeclaration(Bird), new OWLDeclaration(Fish), new OWLDeclaration(Penguin),
            new OWLDeclaration(Robin), new OWLDeclaration(Person), new OWLDeclaration(Owns),
            new OWLDeclaration(Tweety), new OWLDeclaration(Nemo), new OWLDeclaration(Bob),
            new OWLSubClassOf(Bird, Animal),
            new OWLSubClassOf(Fish, Animal),
            new OWLSubClassOf(Penguin, Bird),
            new OWLDisjointClasses([ Bird, Fish ]),
            new OWLDisjointClasses([ Person, Animal ]),
            new OWLObjectPropertyDomain(Owns, Person),
            new OWLClassAssertion(Robin, Tweety),
            new OWLClassAssertion(Fish, Nemo),
            .. furtherAxioms
        ];
        axioms.ForEach(ontology.DeclareAxiom);
        return ontology;
    }

    private static async Task<OWLProposalReport> CheckAsync(OWLOntology ontology, params OWLAxiom[] axioms)
        => await ontology.CheckProposalAsync(axioms.ToList(), OWLReasoner.Default, OWLValidator.Default);

    //Every axiom goes in one place of the report and in no other
    private static void AssertCounts(OWLProposalReport report, int accepted, int redundant, int questionable, int rejected)
    {
        Assert.HasCount(accepted, report.AcceptedAxioms);
        Assert.HasCount(redundant, report.RedundantAxioms);
        Assert.HasCount(questionable, report.QuestionableAxioms);
        Assert.HasCount(rejected, report.RejectedAxioms);
    }
    #endregion

    #region Tests
    [TestMethod]
    public async Task ShouldThrowExceptionOnNullParametersAsync()
    {
        OWLOntology ontology = BuildOntology();
        List<OWLAxiom> axioms = [ new OWLSubClassOf(Robin, Bird) ];
        await Assert.ThrowsExactlyAsync<OWLException>(async () => _ = await (null as OWLOntology).CheckProposalAsync(axioms, OWLReasoner.Default, OWLValidator.Default));
        await Assert.ThrowsExactlyAsync<OWLException>(async () => _ = await ontology.CheckProposalAsync(null, OWLReasoner.Default, OWLValidator.Default));
        await Assert.ThrowsExactlyAsync<OWLException>(async () => _ = await ontology.CheckProposalAsync([ null ], OWLReasoner.Default, OWLValidator.Default));
        await Assert.ThrowsExactlyAsync<OWLException>(async () => _ = await ontology.CheckProposalAsync(axioms, null, OWLValidator.Default));
        await Assert.ThrowsExactlyAsync<OWLException>(async () => _ = await ontology.CheckProposalAsync(axioms, OWLReasoner.Default, null));
    }

    [TestMethod]
    public async Task ShouldQuestionAxiomEmptyingClassNotDeclaredAsync()
    {
        //Nobody can be both a bird and a fish: the ontology knows nothing of the class that the proposal brings
        OWLProposalReport report = await CheckAsync(BuildOntology(), new OWLSubClassOf(new OWLClass(new RDFResource("ex:FlyingFish")), new OWLObjectIntersectionOf([ Bird, Fish ])));

        AssertCounts(report, 0, 0, 1, 0);
    }

    [TestMethod]
    public async Task ShouldSortAxiomsByWhatTheyBringAsync()
    {
        OWLSubClassOf acceptedAxiom = new OWLSubClassOf(Robin, Bird);
        OWLSubClassOf redundantAxiom = new OWLSubClassOf(Penguin, Animal);
        OWLSubClassOf questionableAxiom = new OWLSubClassOf(Penguin, Fish);
        OWLClassAssertion rejectedAxiom = new OWLClassAssertion(Penguin, Nemo);
        OWLProposalReport report = await CheckAsync(BuildOntology(), rejectedAxiom, acceptedAxiom, questionableAxiom, redundantAxiom);

        Assert.IsTrue(report.IsOntologyConsistent);
        AssertCounts(report, 1, 1, 1, 1);
        Assert.AreSame(acceptedAxiom, report.AcceptedAxioms[0]);
        Assert.AreSame(redundantAxiom, report.RedundantAxioms[0]);
        Assert.AreSame(questionableAxiom, report.QuestionableAxioms[0].Axiom);
        Assert.AreSame(rejectedAxiom, report.RejectedAxioms[0].Axiom);
        Assert.IsTrue(report.QuestionableAxioms[0].Issues.Count > 0 && report.QuestionableAxioms[0].Issues.All(issue => issue.Severity == OWLEnums.OWLIssueSeverity.Warning));
        Assert.IsTrue(report.RejectedAxioms[0].Issues.Any(issue => issue.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsEmpty(report.JointIssues);
    }

    [TestMethod]
    public async Task ShouldLeaveOntologyUntouchedAsync()
    {
        OWLOntology ontology = BuildOntology();
        string ontologyXML = OWLSerializer.SerializeOntology(ontology);
        await CheckAsync(ontology, new OWLSubClassOf(Robin, Bird), new OWLClassAssertion(Penguin, Nemo));

        Assert.AreEqual(ontologyXML, OWLSerializer.SerializeOntology(ontology));
    }

    [TestMethod]
    public async Task ShouldDeclareAcceptedAxiomsOnRequestAsync()
    {
        OWLOntology ontology = BuildOntology();
        OWLOntology initialOntology = new OWLOntology(ontology);
        OWLSubClassOf acceptedClassAxiom = new OWLSubClassOf(Robin, Bird);
        OWLClassAssertion acceptedAssertion = new OWLClassAssertion(Person, Bob);
        OWLProposalReport report = await ontology.CheckProposalAsync(
            [ acceptedAssertion, new OWLClassAssertion(Penguin, Nemo), new OWLSubClassOf(Penguin, Fish), new OWLSubClassOf(Penguin, Animal), acceptedClassAxiom ],
            OWLReasoner.Default, OWLValidator.Default, acceptValidAxioms: true);

        //Only the accepted axioms come in, each in its aspect of knowledge: no other axiom of the proposal and no inference
        AssertCounts(report, 2, 1, 1, 1);
        Assert.HasCount(initialOntology.ClassAxioms.Count + 1, ontology.ClassAxioms);
        Assert.AreSame(acceptedClassAxiom, ontology.ClassAxioms.Last());
        Assert.HasCount(initialOntology.AssertionAxioms.Count + 1, ontology.AssertionAxioms);
        Assert.AreSame(acceptedAssertion, ontology.AssertionAxioms.Last());
        Assert.HasCount(initialOntology.DeclarationAxioms.Count, ontology.DeclarationAxioms);
    }

    [TestMethod]
    public async Task ShouldNotDeclareAcceptedAxiomsInConflictAsync()
    {
        OWLOntology ontology = BuildOntology();
        string ontologyXML = OWLSerializer.SerializeOntology(ontology);
        OWLProposalReport report = await ontology.CheckProposalAsync([ new OWLSubClassOf(Robin, Fish), new OWLSubClassOf(Robin, Bird) ],
            OWLReasoner.Default, OWLValidator.Default, acceptValidAxioms: true);

        AssertCounts(report, 2, 0, 0, 0);
        Assert.IsNotEmpty(report.JointIssues);
        Assert.AreEqual(ontologyXML, OWLSerializer.SerializeOntology(ontology));
    }

    [TestMethod]
    public async Task ShouldRejectContradictionFoundByReasoningAsync()
    {
        //Owning something makes Nemo a person, which no fish is: nothing written contradicts the assertion before the reasoner draws it
        OWLObjectPropertyAssertion axiom = new OWLObjectPropertyAssertion(Owns, Nemo, Bob);
        AssertCounts(await CheckAsync(BuildOntology(), axiom), 0, 0, 0, 1);

        //A reasoner without rules leaves the contradiction hidden: the caller chose a shallower check
        AssertCounts(await BuildOntology().CheckProposalAsync([ axiom ], new OWLReasoner(), OWLValidator.Default), 1, 0, 0, 0);
    }

    [TestMethod]
    public async Task ShouldRejectContradictionFoundBySWRLRuleAsync()
    {
        //The rule waits in the ontology for an individual to satisfy its antecedent: who owns Nemo is a fish
        OWLOntology ontology = BuildOntology(new OWLClassAssertion(Person, Bob));
        ontology.DeclareRule(new SWRLRule(
            new RDFPlainLiteral("SWRL1"),
            new RDFPlainLiteral("Who owns Nemo is a fish"),
            new SWRLAntecedent { Atoms = [ new SWRLObjectPropertyAtom(Owns, new SWRLVariableArgument(new RDFVariable("?P")), new SWRLIndividualArgument(new RDFResource("ex:nemo"))) ] },
            new SWRLConsequent { Atoms = [ new SWRLClassAtom(Fish, new SWRLVariableArgument(new RDFVariable("?P"))) ] }));

        AssertCounts(await CheckAsync(ontology, new OWLObjectPropertyAssertion(Owns, Bob, Nemo), new OWLObjectPropertyAssertion(Owns, Bob, Tweety)), 1, 0, 0, 1);
    }

    [TestMethod]
    public async Task ShouldJudgeEachAxiomOnItsOwnAsync()
    {
        //A wrong axiom that contradicts nothing must not keep out the right one, whichever comes first
        OWLSubClassOf wrongAxiom = new OWLSubClassOf(Robin, Fish);
        OWLSubClassOf rightAxiom = new OWLSubClassOf(Robin, Bird);
        foreach (OWLAxiom[] axioms in new OWLAxiom[][] { [ wrongAxiom, rightAxiom ], [ rightAxiom, wrongAxiom ] })
        {
            OWLProposalReport report = await CheckAsync(BuildOntology(), axioms);
            AssertCounts(report, 2, 0, 0, 0);
            Assert.IsTrue(report.JointIssues.Any(issue => issue.Severity == OWLEnums.OWLIssueSeverity.Error));
        }
    }

    [TestMethod]
    public async Task ShouldReportJointIssuesOfAcceptedAxiomsOnlyAsync()
    {
        //The rejected axiom does not take part in the joint attempt, which the 2 accepted ones fail by themselves
        OWLProposalReport conflictReport = await CheckAsync(BuildOntology(), new OWLSubClassOf(Robin, Fish), new OWLClassAssertion(Penguin, Nemo), new OWLSubClassOf(Robin, Bird));
        AssertCounts(conflictReport, 2, 0, 0, 1);
        Assert.IsNotEmpty(conflictReport.JointIssues);

        //Without a conflict among the accepted ones the rejected axiom leaves no joint issue behind
        OWLProposalReport report = await CheckAsync(BuildOntology(), new OWLSubClassOf(Robin, Bird), new OWLClassAssertion(Penguin, Nemo), new OWLClassAssertion(Person, Bob));
        AssertCounts(report, 2, 0, 0, 1);
        Assert.IsEmpty(report.JointIssues);
    }

    [TestMethod]
    public async Task ShouldNotBlameAxiomsForIssuesOfOntologyAsync()
    {
        //The ontology already has a class without possible members, a warning of its own
        OWLProposalReport report = await CheckAsync(BuildOntology(new OWLSubClassOf(Penguin, Fish)), new OWLSubClassOf(Robin, Bird), new OWLClassAssertion(Person, Bob));

        Assert.IsTrue(report.IsOntologyConsistent);
        AssertCounts(report, 2, 0, 0, 0);
    }

    [TestMethod]
    public async Task ShouldNotJudgeAxiomsOnInconsistentOntologyAsync()
    {
        OWLProposalReport report = await CheckAsync(BuildOntology(new OWLClassAssertion(Bird, Nemo)), new OWLSubClassOf(Robin, Bird));

        Assert.IsFalse(report.IsOntologyConsistent);
        AssertCounts(report, 0, 0, 0, 0);
    }

    [TestMethod]
    public async Task ShouldCheckAxiomsOfEveryKindAsync()
    {
        OWLClass newClass = new OWLClass(new RDFResource("ex:Wagtail"));
        OWLDataProperty weight = new OWLDataProperty(new RDFResource("ex:weight"));
        OWLDatatype grams = new OWLDatatype(new RDFResource("ex:grams"));
        OWLProposalReport report = await CheckAsync(BuildOntology(),
            new OWLDeclaration(newClass),
            new OWLSubClassOf(newClass, Bird),
            new OWLFunctionalObjectProperty(Owns),
            new OWLFunctionalDataProperty(weight),
            new OWLDatatypeDefinition(grams, new OWLDatatypeRestriction(RDFVocabulary.XSD.INTEGER.ToEntity<OWLDatatype>(), null)),
            new OWLHasKey(Bird, new List<OWLDataProperty> { weight }),
            new OWLClassAssertion(newClass, Bob),
            new OWLAnnotationAssertion(RDFVocabulary.RDFS.LABEL.ToEntity<OWLAnnotationProperty>(), new RDFResource("ex:Wagtail"), new OWLLiteral(new RDFPlainLiteral("wagtail"))));

        AssertCounts(report, 8, 0, 0, 0);
        Assert.IsEmpty(report.JointIssues);
    }

    [TestMethod]
    public async Task ShouldCheckEmptyProposalAsync()
    {
        OWLProposalReport report = await CheckAsync(BuildOntology());

        Assert.IsTrue(report.IsOntologyConsistent);
        AssertCounts(report, 0, 0, 0, 0);
    }

    [TestMethod]
    public async Task ShouldHonourReasonerOptionsAsync()
    {
        //A single pass of the reasoner leaves the T-Box open, so assertions too are checked with all the rules
        OWLReasonerOptions singlePass = new OWLReasonerOptions { EnableIterativeReasoning = false };
        OWLProposalReport report = await BuildOntology().CheckProposalAsync([ new OWLClassAssertion(Penguin, Nemo), new OWLClassAssertion(Person, Bob) ], OWLReasoner.Default, OWLValidator.Default, singlePass);

        AssertCounts(report, 1, 0, 0, 1);
    }
    #endregion
}