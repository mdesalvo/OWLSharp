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

using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using RDFSharp.Model;

namespace OWLSharp.Test.Ontology;

[TestClass]
public class OWLKnowledgeContextTest
{
    #region Tests
    [TestMethod]
    public void ShouldThrowExceptionOnCreatingKnowledgeContextBecauseNullOntology()
        => Assert.ThrowsExactly<OWLException>(() => _ = new OWLKnowledgeContext(null));

    [TestMethod]
    public void ShouldGiveClassMembers()
    {
        OWLClass person = new OWLClass(new RDFResource("http://example.org/Person"));
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(person, new OWLNamedIndividual(new RDFResource("http://example.org/alice"))),
                new OWLClassAssertion(person, new OWLNamedIndividual(new RDFResource("http://example.org/bob"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("http://example.org/Dog")), new OWLNamedIndividual(new RDFResource("http://example.org/rex")))
            ]
        };
        OWLKnowledgeContext knowledgeContext = new OWLKnowledgeContext(ontology);

        Assert.HasCount(2, knowledgeContext.GetClassMembers(person.GetIRI()));
        Assert.IsEmpty(knowledgeContext.GetClassMembers(new RDFResource("http://example.org/Cat")));
    }

    [TestMethod]
    public void ShouldGiveObjectAssertionsOrientedOnTheirProperty()
    {
        OWLObjectProperty knows = new OWLObjectProperty(new RDFResource("http://example.org/knows"));
        OWLNamedIndividual alice = new OWLNamedIndividual(new RDFResource("http://example.org/alice"));
        OWLNamedIndividual bob = new OWLNamedIndividual(new RDFResource("http://example.org/bob"));
        OWLObjectPropertyAssertion inverseAssertion = new OWLObjectPropertyAssertion(new OWLObjectInverseOf(knows), alice, bob);
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                inverseAssertion,
                new OWLObjectPropertyAssertion(new OWLObjectProperty(new RDFResource("http://example.org/likes")), alice, bob)
            ]
        };
        OWLKnowledgeContext knowledgeContext = new OWLKnowledgeContext(ontology);

        List<OWLObjectPropertyAssertion> knowsAssertions = knowledgeContext.GetObjectAssertions(knows);
        Assert.HasCount(1, knowsAssertions);
        Assert.IsTrue(knowsAssertions[0].SourceIndividualExpression.GetIRI().Equals(bob.GetIRI()));
        Assert.HasCount(1, knowledgeContext.GetObjectAssertions(new OWLObjectInverseOf(knows)));
        Assert.HasCount(2, knowledgeContext.ObjectPropertyAssertions);
        Assert.IsEmpty(knowledgeContext.GetObjectAssertions(new OWLObjectProperty(new RDFResource("http://example.org/hates"))));
        Assert.IsInstanceOfType<OWLObjectInverseOf>(inverseAssertion.ObjectPropertyExpression);
    }

    [TestMethod]
    public void ShouldGiveDataAssertionsOfTheirProperty()
    {
        OWLDataProperty age = new OWLDataProperty(new RDFResource("http://example.org/age"));
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLDataPropertyAssertion(age, new OWLNamedIndividual(new RDFResource("http://example.org/alice")), new OWLLiteral(new RDFTypedLiteral("30", RDFModelEnums.RDFDatatypes.XSD_INTEGER))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("http://example.org/name")), new OWLNamedIndividual(new RDFResource("http://example.org/alice")), new OWLLiteral(new RDFPlainLiteral("Alice")))
            ]
        };
        OWLKnowledgeContext knowledgeContext = new OWLKnowledgeContext(ontology);

        Assert.HasCount(1, knowledgeContext.GetDataAssertions(age));
        Assert.HasCount(2, knowledgeContext.DataPropertyAssertions);
        Assert.IsEmpty(knowledgeContext.GetDataAssertions(new OWLDataProperty(new RDFResource("http://example.org/height"))));
    }

    [TestMethod]
    public void ShouldGiveEqualityClasses()
    {
        OWLNamedIndividual alice = new OWLNamedIndividual(new RDFResource("http://example.org/alice"));
        OWLNamedIndividual alicia = new OWLNamedIndividual(new RDFResource("http://example.org/alicia"));
        OWLNamedIndividual ali = new OWLNamedIndividual(new RDFResource("http://example.org/ali"));
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLSameIndividual([ alice, alicia ]),
                new OWLSameIndividual([ alicia, ali ])
            ]
        };
        OWLKnowledgeContext knowledgeContext = new OWLKnowledgeContext(ontology);

        Assert.HasCount(3, knowledgeContext.GetEqualityClass(ali));
        Assert.HasCount(1, knowledgeContext.GetEqualityClass(new OWLNamedIndividual(new RDFResource("http://example.org/bob"))));
    }

    [TestMethod]
    public void ShouldShareKnowledgeButNotVisitsWithRuleContexts()
    {
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(new OWLObjectProperty(new RDFResource("http://example.org/knows")),
                    new OWLNamedIndividual(new RDFResource("http://example.org/alice")), new OWLNamedIndividual(new RDFResource("http://example.org/bob")))
            ]
        };
        OWLKnowledgeContext knowledgeContext = new OWLKnowledgeContext(ontology);
        OWLKnowledgeContext ruleContext = knowledgeContext.ForRule();

        Assert.AreSame(knowledgeContext.ObjectPropertyAssertions, ruleContext.ObjectPropertyAssertions);
        Assert.AreNotSame(knowledgeContext.IndividualsOfNodes, ruleContext.IndividualsOfNodes);
        Assert.AreSame(ontology, ruleContext.Ontology);
    }

    [TestMethod]
    public void ShouldReadABoxAgainOnRefresh()
    {
        OWLClass person = new OWLClass(new RDFResource("http://example.org/Person"));
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [ new OWLClassAssertion(person, new OWLNamedIndividual(new RDFResource("http://example.org/alice"))) ]
        };
        OWLKnowledgeContext knowledgeContext = new OWLKnowledgeContext(ontology);
        Assert.HasCount(1, knowledgeContext.GetClassMembers(person.GetIRI()));

        ontology.AssertionAxioms.Add(new OWLClassAssertion(person, new OWLNamedIndividual(new RDFResource("http://example.org/bob"))));
        Assert.HasCount(1, knowledgeContext.GetClassMembers(person.GetIRI()));

        knowledgeContext.Refresh(false);
        Assert.HasCount(2, knowledgeContext.GetClassMembers(person.GetIRI()));
    }

    [TestMethod]
    public void ShouldKeepTBoxViewsUnlessTBoxChanged()
    {
        OWLClass person = new OWLClass(new RDFResource("http://example.org/Person"));
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [ new OWLSubClassOf(new OWLClass(new RDFResource("http://example.org/Student")), person) ]
        };
        OWLKnowledgeContext knowledgeContext = new OWLKnowledgeContext(ontology);
        Assert.HasCount(1, knowledgeContext.GetTBoxView(person).SubClsExprs);

        ontology.ClassAxioms.Add(new OWLSubClassOf(new OWLClass(new RDFResource("http://example.org/Teacher")), person));
        knowledgeContext.Refresh(false);
        Assert.HasCount(1, knowledgeContext.GetTBoxView(person).SubClsExprs);

        knowledgeContext.Refresh(true);
        Assert.HasCount(2, knowledgeContext.GetTBoxView(person).SubClsExprs);
    }

    [TestMethod]
    public void ShouldKeepSuperAndDisjointClassesViewsUnlessTBoxChanged()
    {
        OWLClass student = new OWLClass(new RDFResource("http://example.org/Student"));
        OWLClass person = new OWLClass(new RDFResource("http://example.org/Person"));
        OWLClass animal = new OWLClass(new RDFResource("http://example.org/Animal"));
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLSubClassOf(student, person),
                new OWLDisjointClasses([ person, animal ])
            ]
        };
        OWLKnowledgeContext knowledgeContext = new OWLKnowledgeContext(ontology);
        Assert.HasCount(1, knowledgeContext.GetSuperClassesView(student));
        Assert.HasCount(1, knowledgeContext.GetDisjointClassesView(person));

        ontology.ClassAxioms.Add(new OWLSubClassOf(person, new OWLClass(new RDFResource("http://example.org/Agent"))));
        ontology.ClassAxioms.Add(new OWLDisjointClasses([ person, new OWLClass(new RDFResource("http://example.org/Plant")) ]));
        knowledgeContext.Refresh(false);
        Assert.HasCount(1, knowledgeContext.GetSuperClassesView(student));
        Assert.HasCount(1, knowledgeContext.GetDisjointClassesView(person));

        knowledgeContext.Refresh(true);
        Assert.HasCount(2, knowledgeContext.GetSuperClassesView(student));
        Assert.HasCount(2, knowledgeContext.GetDisjointClassesView(person));
    }

    [TestMethod]
    public void ShouldGetTBoxEntities()
    {
        OWLClass person = new OWLClass(new RDFResource("http://example.org/Person"));
        OWLClass animal = new OWLClass(new RDFResource("http://example.org/Animal"));
        OWLClass nothing = new OWLClass(RDFVocabulary.OWL.NOTHING);
        OWLObjectProperty owns = new OWLObjectProperty(new RDFResource("http://example.org/owns"));
        OWLObjectProperty ownedBy = new OWLObjectProperty(new RDFResource("http://example.org/ownedBy"));
        OWLDataProperty animalCode = new OWLDataProperty(new RDFResource("http://example.org/Animal"));
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [ new OWLDeclaration(animal) ],
            ClassAxioms = [ new OWLSubClassOf(person, new OWLObjectMinCardinality(owns, 1)), new OWLSubClassOf(animal, new OWLObjectComplementOf(person)), new OWLSubClassOf(nothing, person) ],
            ObjectPropertyAxioms = [ new OWLSubObjectPropertyOf(owns, new OWLObjectInverseOf(ownedBy)) ],
            DataPropertyAxioms = [ new OWLFunctionalDataProperty(animalCode) ]
        };

        //Declared or just used, at any depth, each once: a class and a property may share one IRI, while owl:Nothing counts only when declared
        OWLKnowledgeContext knowledgeContext = new OWLKnowledgeContext(ontology);
        Assert.AreEqual("http://example.org/Animal http://example.org/Person", string.Join(" ", knowledgeContext.GetTBoxEntitiesOfType<OWLClass>().Select(cls => cls.GetIRI())));
        Assert.AreEqual("http://example.org/ownedBy http://example.org/owns", string.Join(" ", knowledgeContext.GetTBoxEntitiesOfType<OWLObjectProperty>().Select(op => op.GetIRI().ToString()).Order()));
        Assert.AreEqual("http://example.org/Animal", string.Join(" ", knowledgeContext.GetTBoxEntitiesOfType<OWLDataProperty>().Select(dp => dp.GetIRI())));

        ontology.DeclarationAxioms.Add(new OWLDeclaration(nothing));
        knowledgeContext.Refresh(true);
        Assert.HasCount(3, knowledgeContext.GetTBoxEntitiesOfType<OWLClass>());
    }

    [TestMethod]
    public void ShouldGetDeniedLiterals()
    {
        OWLDataProperty opened = new OWLDataProperty(new RDFResource("http://example.org/opened"));
        OWLDataProperty closed = new OWLDataProperty(new RDFResource("http://example.org/closed"));
        OWLDataProperty archived = new OWLDataProperty(new RDFResource("http://example.org/archived"));
        OWLNamedIndividual ticket = new OWLNamedIndividual(new RDFResource("http://example.org/Ticket"));
        OWLNamedIndividual invoice = new OWLNamedIndividual(new RDFResource("http://example.org/Invoice"));
        OWLOntology ontology = new OWLOntology
        {
            DataPropertyAxioms = [ new OWLDisjointDataProperties([ opened, closed ]) ],
            AssertionAxioms = [
                new OWLNegativeDataPropertyAssertion(opened, ticket, new OWLLiteral(new RDFPlainLiteral("monday"))),
                new OWLDataPropertyAssertion(closed, ticket, new OWLLiteral(new RDFPlainLiteral("tuesday"))),
                new OWLDataPropertyAssertion(archived, ticket, new OWLLiteral(new RDFPlainLiteral("friday")))
            ]
        };
        OWLKnowledgeContext knowledgeContext = new OWLKnowledgeContext(ontology);
        Assert.AreEqual("monday tuesday", string.Join(" ", knowledgeContext.GetDeniedLiterals(opened, ticket).Select(lit => lit.Value)));
        Assert.IsEmpty(knowledgeContext.GetDeniedLiterals(opened, invoice));
        Assert.IsEmpty(knowledgeContext.GetDeniedLiterals(archived, ticket));

        //The disjoint properties are read again only when the T-Box changed, the assertions always
        ontology.DataPropertyAxioms.Add(new OWLDisjointDataProperties([ opened, archived ]));
        ontology.AssertionAxioms.Add(new OWLDataPropertyAssertion(closed, invoice, new OWLLiteral(new RDFPlainLiteral("sunday"))));
        knowledgeContext.Refresh(false);
        Assert.HasCount(2, knowledgeContext.GetDeniedLiterals(opened, ticket));
        Assert.HasCount(1, knowledgeContext.GetDeniedLiterals(opened, invoice));

        knowledgeContext.Refresh(true);
        Assert.HasCount(3, knowledgeContext.GetDeniedLiterals(opened, ticket));
    }

    [TestMethod]
    public void ShouldCheckNegativeIndividuals()
    {
        OWLClass person = new OWLClass(new RDFResource("http://example.org/Person"));
        OWLClass robot = new OWLClass(new RDFResource("http://example.org/Robot"));
        OWLClass android = new OWLClass(new RDFResource("http://example.org/Android"));
        OWLClass machine = new OWLClass(new RDFResource("http://example.org/Machine"));
        OWLNamedIndividual alice = new OWLNamedIndividual(new RDFResource("http://example.org/alice"));
        OWLNamedIndividual r2 = new OWLNamedIndividual(new RDFResource("http://example.org/r2"));
        OWLNamedIndividual c3 = new OWLNamedIndividual(new RDFResource("http://example.org/c3"));
        OWLNamedIndividual hal = new OWLNamedIndividual(new RDFResource("http://example.org/hal"));
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLSubClassOf(robot, new OWLObjectComplementOf(person)),
                new OWLEquivalentClasses([ android, new OWLObjectComplementOf(person) ])
            ],
            AssertionAxioms = [
                new OWLClassAssertion(new OWLObjectComplementOf(person), alice),
                new OWLClassAssertion(robot, r2),
                new OWLClassAssertion(android, c3),
                new OWLClassAssertion(machine, hal)
            ]
        };
        OWLKnowledgeContext knowledgeContext = new OWLKnowledgeContext(ontology);

        Assert.IsTrue(knowledgeContext.CheckIsNegativeIndividualOf(person, alice));
        Assert.IsTrue(knowledgeContext.CheckIsNegativeIndividualOf(person, r2));
        Assert.IsTrue(knowledgeContext.CheckIsNegativeIndividualOf(person, c3));
        Assert.IsFalse(knowledgeContext.CheckIsNegativeIndividualOf(person, hal));
        Assert.IsFalse(knowledgeContext.CheckIsNegativeIndividualOf(machine, r2));
        Assert.IsFalse(knowledgeContext.CheckIsNegativeIndividualOf(person, new OWLNamedIndividual(new RDFResource("http://example.org/nobody"))));
    }

    [TestMethod]
    public void ShouldOpenIntersectionsOfClassAssertionsOnce()
    {
        OWLClass a = new OWLClass(new RDFResource("ex:A")), b = new OWLClass(new RDFResource("ex:B"));
        OWLNamedIndividual individual = new OWLNamedIndividual(new RDFResource("ex:i"));
        OWLOntology ontology = new OWLOntology
        {
            AssertionAxioms = [
                new OWLClassAssertion(new OWLObjectIntersectionOf([a, new OWLObjectIntersectionOf([b, new OWLObjectComplementOf(a)])]), individual),
                new OWLClassAssertion(b, individual)
            ]
        };
        OWLKnowledgeContext knowledgeContext = new OWLKnowledgeContext(ontology);

        //2 asserted memberships, then A, the inner intersection and the complement: B is asserted already
        Assert.HasCount(5, knowledgeContext.ClassAssertions);
        Assert.HasCount(1, knowledgeContext.GetClassMembers(a.GetIRI()));
        Assert.HasCount(1, knowledgeContext.GetClassMembers(b.GetIRI()));
        Assert.IsTrue(knowledgeContext.CheckIsNegativeIndividualOf(a, individual));
        Assert.IsTrue(ontology.CheckIsNegativeIndividualOf(a, individual));

        //The ontology keeps the assertions it was given
        Assert.HasCount(2, ontology.AssertionAxioms);
    }
    #endregion
}
