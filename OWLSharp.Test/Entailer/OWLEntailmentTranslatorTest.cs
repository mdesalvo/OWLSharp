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
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Entailer;
using OWLSharp.Ontology;
using RDFSharp.Model;

namespace OWLSharp.Test.Entailer;

[TestClass]
public class OWLEntailmentTranslatorTest
{
    #region Vocabulary
    private static readonly OWLClass A = new OWLClass(new RDFResource("ex:A"));
    private static readonly OWLClass B = new OWLClass(new RDFResource("ex:B"));
    private static readonly OWLClass C = new OWLClass(new RDFResource("ex:C"));
    private static readonly OWLClass Thing = RDFVocabulary.OWL.THING.ToEntity<OWLClass>();
    private static readonly OWLObjectProperty P = new OWLObjectProperty(new RDFResource("ex:p"));
    private static readonly OWLObjectProperty Q = new OWLObjectProperty(new RDFResource("ex:q"));
    private static readonly OWLDataProperty DP = new OWLDataProperty(new RDFResource("ex:dp"));
    private static readonly OWLDataProperty DQ = new OWLDataProperty(new RDFResource("ex:dq"));
    private static readonly OWLNamedIndividual I = new OWLNamedIndividual(new RDFResource("ex:i"));
    private static readonly OWLNamedIndividual J = new OWLNamedIndividual(new RDFResource("ex:j"));
    private static readonly OWLNamedIndividual K = new OWLNamedIndividual(new RDFResource("ex:k"));
    private static readonly OWLLiteral Red = new OWLLiteral(new RDFPlainLiteral("red"));
    #endregion

    #region Utilities
    private static List<OWLEntailmentGoal> Translate(OWLAxiom[] closureAxioms, params OWLAxiom[] questionAxioms)
    {
        OWLOntology closure = new OWLOntology(new Uri("ex:closure"));
        closure.DeclarationAxioms.AddRange(closureAxioms.OfType<OWLDeclaration>());
        closure.ClassAxioms.AddRange(closureAxioms.OfType<OWLClassAxiom>());
        closure.ObjectPropertyAxioms.AddRange(closureAxioms.OfType<OWLObjectPropertyAxiom>());
        closure.DataPropertyAxioms.AddRange(closureAxioms.OfType<OWLDataPropertyAxiom>());
        closure.KeyAxioms.AddRange(closureAxioms.OfType<OWLHasKey>());
        closure.AssertionAxioms.AddRange(closureAxioms.OfType<OWLAssertionAxiom>());
        return new OWLEntailmentTranslator(new OWLKnowledgeContext(closure)).GetGoals(new OWLEntailmentQuestion(questionAxioms.ToList()));
    }

    private static void AssertRefutations(int expectedRefutations, OWLAxiom question, params OWLAxiom[] closureAxioms)
    {
        OWLEntailmentGoal goal = Translate(closureAxioms, question).Single();
        Assert.IsFalse(goal.IsBeyondRefutation, question.GetXML());
        Assert.HasCount(expectedRefutations, goal.Refutations, question.GetXML());
    }

    private static List<T> AssertionsOf<T>(OWLAxiom question) where T : OWLAssertionAxiom
        => Translate([], question).Single().Refutations.Single().Assertions.OfType<T>().ToList();
    #endregion

    #region Tests
    [TestMethod]
    public void ShouldGiveOneGoalPerAxiom()
    {
        OWLSubClassOf firstAxiom = new OWLSubClassOf(A, B);
        OWLClassAssertion secondAxiom = new OWLClassAssertion(A, I);
        List<OWLEntailmentGoal> goals = Translate([], firstAxiom, secondAxiom);

        Assert.HasCount(2, goals);
        Assert.AreSame(firstAxiom, goals[0].Axioms.Single());
        Assert.AreSame(secondAxiom, goals[1].Axioms.Single());
    }

    [TestMethod]
    public void ShouldLeaveNothingToRefuteForKnownAxioms()
    {
        OWLSubClassOf annotatedAxiom = new OWLSubClassOf(A, B);
        annotatedAxiom.Annotate(new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), Red));

        AssertRefutations(0, new OWLSubClassOf(A, B), new OWLSubClassOf(A, B));
        AssertRefutations(0, new OWLSubClassOf(A, B), annotatedAxiom);
        AssertRefutations(0, annotatedAxiom, new OWLSubClassOf(A, B));
        AssertRefutations(0, new OWLDeclaration(A), new OWLDeclaration(A));
    }

    [TestMethod]
    public void ShouldRefuteOnlyTheUnknownPartsOfAnAxiom()
    {
        OWLDisjointClasses question = new OWLDisjointClasses([ A, B, C ]);
        AssertRefutations(3, question);
        AssertRefutations(2, question, new OWLDisjointClasses([ A, B ]));
        AssertRefutations(1, question, new OWLDisjointClasses([ A, B ]), new OWLDisjointClasses([ C, B ]));
        AssertRefutations(1, new OWLEquivalentClasses([ A, B ]), new OWLSubClassOf(A, B));
        AssertRefutations(1, new OWLSameIndividual([ I, J, K ]), new OWLSameIndividual([ J, I ]), new OWLSameIndividual([ J, K ]));
    }

    [TestMethod]
    public void ShouldSplitConjunctionsAndDisjunctions()
    {
        OWLObjectIntersectionOf intersection = new OWLObjectIntersectionOf([ A, new OWLObjectIntersectionOf([ B, C ]) ]);
        OWLObjectUnionOf union = new OWLObjectUnionOf([ A, B ]);

        AssertRefutations(3, new OWLClassAssertion(intersection, I));
        AssertRefutations(1, new OWLClassAssertion(union, I));
        AssertRefutations(6, new OWLSubClassOf(union, intersection));
        AssertRefutations(2, new OWLSubClassOf(A, new OWLObjectExactCardinality(P, 2)));
        AssertRefutations(2, new OWLSubClassOf(A, new OWLObjectExactCardinality(P, 2, B)));
        AssertRefutations(1, new OWLSubClassOf(A, new OWLDataExactCardinality(DP, 2)));
        AssertRefutations(3, new OWLObjectPropertyDomain(P, intersection));
        AssertRefutations(3, new OWLObjectPropertyRange(P, intersection));
    }

    [TestMethod]
    public void ShouldNegateAssertions()
    {
        Assert.AreEqual(new OWLObjectComplementOf(A).GetXML(), AssertionsOf<OWLClassAssertion>(new OWLClassAssertion(A, I)).Single().ClassExpression.GetXML());
        Assert.HasCount(1, AssertionsOf<OWLNegativeObjectPropertyAssertion>(new OWLObjectPropertyAssertion(P, I, J)));
        Assert.HasCount(1, AssertionsOf<OWLObjectPropertyAssertion>(new OWLNegativeObjectPropertyAssertion(P, I, J)));
        Assert.HasCount(1, AssertionsOf<OWLNegativeDataPropertyAssertion>(new OWLDataPropertyAssertion(DP, I, Red)));
        Assert.HasCount(1, AssertionsOf<OWLDataPropertyAssertion>(new OWLNegativeDataPropertyAssertion(DP, I, Red)));
        Assert.HasCount(1, AssertionsOf<OWLDifferentIndividuals>(new OWLSameIndividual([ I, J ])));
        Assert.HasCount(1, AssertionsOf<OWLSameIndividual>(new OWLDifferentIndividuals([ I, J ])));
        AssertRefutations(3, new OWLDifferentIndividuals([ I, J, K ]));
    }

    [TestMethod]
    public void ShouldNegateClassAxioms()
    {
        AssertRefutations(1, new OWLSubClassOf(A, B));
        AssertRefutations(3, new OWLEquivalentClasses([ A, B, C ]));
        //C within the union, each operand within C, the operands disjoint
        AssertRefutations(4, new OWLDisjointUnion(C, [ A, B ]));

        //The same arbitrary individual is in the subclass and out of the superclass
        List<OWLClassAssertion> assertions = AssertionsOf<OWLClassAssertion>(new OWLSubClassOf(A, B));
        Assert.HasCount(1, assertions.Select(assertion => assertion.IndividualExpression.GetIRI().ToString()).Distinct().ToList());
        Assert.IsTrue(assertions.Any(assertion => string.Equals(assertion.ClassExpression.GetXML(), A.GetXML())));
        Assert.IsTrue(assertions.Any(assertion => string.Equals(assertion.ClassExpression.GetXML(), new OWLObjectComplementOf(B).GetXML())));
    }

    [TestMethod]
    public void ShouldNegateObjectPropertyAxioms()
    {
        AssertRefutations(1, new OWLSubObjectPropertyOf(P, Q));
        AssertRefutations(2, new OWLEquivalentObjectProperties([ P, Q ]));
        AssertRefutations(1, new OWLDisjointObjectProperties([ P, Q ]));
        AssertRefutations(2, new OWLInverseObjectProperties(P, Q));
        AssertRefutations(1, new OWLSymmetricObjectProperty(P));
        Assert.HasCount(2, AssertionsOf<OWLObjectPropertyAssertion>(new OWLAsymmetricObjectProperty(P)));
        Assert.HasCount(1, AssertionsOf<OWLNegativeObjectPropertyAssertion>(new OWLReflexiveObjectProperty(P)));
        Assert.HasCount(1, AssertionsOf<OWLObjectPropertyAssertion>(new OWLIrreflexiveObjectProperty(P)));
        Assert.HasCount(1, AssertionsOf<OWLDifferentIndividuals>(new OWLFunctionalObjectProperty(P)));
        Assert.HasCount(1, AssertionsOf<OWLDifferentIndividuals>(new OWLInverseFunctionalObjectProperty(P)));
    }

    [TestMethod]
    public void ShouldNegatePropertyChainsAlongTheirPath()
    {
        OWLSubObjectPropertyOf question = new OWLSubObjectPropertyOf(new OWLObjectPropertyChain([ P, Q, P ]), Q);
        List<OWLAssertionAxiom> assertions = Translate([], question).Single().Refutations.Single().Assertions;
        List<OWLObjectPropertyAssertion> path = assertions.OfType<OWLObjectPropertyAssertion>().ToList();
        OWLNegativeObjectPropertyAssertion denial = assertions.OfType<OWLNegativeObjectPropertyAssertion>().Single();

        Assert.HasCount(3, path);
        Assert.IsTrue(path[0].TargetIndividualExpression.GetIRI().Equals(path[1].SourceIndividualExpression.GetIRI()));
        Assert.IsTrue(path[1].TargetIndividualExpression.GetIRI().Equals(path[2].SourceIndividualExpression.GetIRI()));
        Assert.IsTrue(denial.SourceIndividualExpression.GetIRI().Equals(path[0].SourceIndividualExpression.GetIRI()));
        Assert.IsTrue(denial.TargetIndividualExpression.GetIRI().Equals(path[2].TargetIndividualExpression.GetIRI()));
        Assert.HasCount(2, AssertionsOf<OWLObjectPropertyAssertion>(new OWLTransitiveObjectProperty(P)));
    }

    [TestMethod]
    public void ShouldNegateKeysOnNamedIndividuals()
    {
        OWLEntailmentRefutation refutation = Translate([], new OWLHasKey(A, [ P, Q ])).Single().Refutations.Single();

        Assert.IsTrue(refutation.HasNamedFreshIndividuals);
        Assert.HasCount(4, refutation.Assertions.OfType<OWLObjectPropertyAssertion>().ToList());
        Assert.IsTrue(Translate([], new OWLHasKey(A, [ DP ])).Single().IsBeyondRefutation);
    }

    [TestMethod]
    public void ShouldAnswerDataPropertyAxiomsFromTheClosure()
    {
        OWLSubDataPropertyOf inclusion = new OWLSubDataPropertyOf(DP, DQ);
        (OWLAxiom Question, OWLAxiom[] Closure, bool ExpectsProof)[] cases =
        [
            (new OWLSubDataPropertyOf(DP, DP), [], true),
            (inclusion, [ new OWLEquivalentDataProperties([ DQ, DP ]) ], true),
            (inclusion, [ new OWLSubDataPropertyOf(DQ, DP) ], false),
            (new OWLEquivalentDataProperties([ DP, DQ ]), [ inclusion, new OWLSubDataPropertyOf(DQ, DP) ], true),
            (new OWLEquivalentDataProperties([ DP, DQ ]), [ inclusion ], false),
            (new OWLDisjointDataProperties([ DP, DQ ]), [ new OWLDisjointDataProperties([ DQ, DP ]) ], true),
            (new OWLDisjointDataProperties([ DP, DQ ]), [], false),
            (new OWLFunctionalDataProperty(DP), [ inclusion, new OWLFunctionalDataProperty(DQ) ], true),
            (new OWLFunctionalDataProperty(DQ), [ inclusion, new OWLFunctionalDataProperty(DP) ], false)
        ];
        foreach ((OWLAxiom question, OWLAxiom[] closure, bool expectsProof) in cases)
        {
            OWLEntailmentGoal goal = Translate(closure, question).Single();
            Assert.AreEqual(!expectsProof, goal.IsBeyondRefutation, question.GetXML());
            Assert.IsEmpty(goal.Refutations);
        }
    }

    [TestMethod]
    public void ShouldNegateDataPropertyDomainFromKnownDomains()
    {
        OWLEntailmentGoal goal = Translate([ new OWLSubDataPropertyOf(DP, DQ), new OWLDataPropertyDomain(DQ, A), new OWLDataPropertyDomain(DP, B) ], new OWLDataPropertyDomain(DP, C)).Single();
        List<string> classes = goal.Refutations.Single().Assertions.OfType<OWLClassAssertion>().Select(assertion => assertion.ClassExpression.GetXML()).ToList();

        Assert.Contains(A.GetXML(), classes);
        Assert.Contains(B.GetXML(), classes);
        Assert.Contains(new OWLObjectComplementOf(C).GetXML(), classes);
    }

    [TestMethod]
    [DataRow("byte", "short", true)]
    [DataRow("short", "byte", false)]
    [DataRow("int", "long", true)]
    [DataRow("long", "integer", true)]
    [DataRow("integer", "long", false)]
    [DataRow("unsignedByte", "unsignedShort", true)]
    [DataRow("unsignedInt", "unsignedLong", true)]
    [DataRow("unsignedLong", "nonNegativeInteger", true)]
    [DataRow("positiveInteger", "nonNegativeInteger", true)]
    [DataRow("nonNegativeInteger", "positiveInteger", false)]
    [DataRow("negativeInteger", "nonPositiveInteger", true)]
    [DataRow("short unsignedInt", "unsignedShort", true)]
    [DataRow("nonNegativeInteger nonPositiveInteger", "byte", true)]
    [DataRow("positiveInteger negativeInteger", "byte", true)]
    [DataRow("string byte", "short", true)]
    [DataRow("string", "short", false)]
    [DataRow("byte", "string", false)]
    [DataRow("", "short", false)]
    public void ShouldCompareIntegerRanges(string knownDatatypes, string askedDatatype, bool expectsProof)
    {
        OWLDataPropertyRange Range(string datatype) => new OWLDataPropertyRange(DP, new OWLDatatype(new RDFResource($"{RDFVocabulary.XSD.BASE_URI}{datatype}")));
        OWLAxiom[] knownRanges = knownDatatypes.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(datatype => (OWLAxiom)Range(datatype)).ToArray();

        Assert.AreEqual(!expectsProof, Translate(knownRanges, Range(askedDatatype)).Single().IsBeyondRefutation);
    }

    [TestMethod]
    public void ShouldLeaveUnknownDefinitionsBeyondRefutation()
    {
        OWLDatatype datatype = new OWLDatatype(new RDFResource("ex:dt"));
        Assert.IsTrue(Translate([], new OWLDeclaration(A)).Single().IsBeyondRefutation);
        Assert.IsTrue(Translate([], new OWLDatatypeDefinition(datatype, new OWLDatatype(RDFVocabulary.XSD.STRING))).Single().IsBeyondRefutation);
        Assert.IsTrue(Translate([], new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.RDFS.LABEL), I.GetIRI(), Red)).Single().IsBeyondRefutation);
    }

    [TestMethod]
    public void ShouldRollUpAnonymousIndividualsIntoTheirNamedNeighbour()
    {
        OWLAnonymousIndividual x = new OWLAnonymousIndividual("x");
        OWLAnonymousIndividual y = new OWLAnonymousIndividual("y");
        OWLEntailmentGoal goal = Translate([], new OWLObjectPropertyAssertion(P, I, x), new OWLObjectPropertyAssertion(Q, y, x), new OWLClassAssertion(A, y)).Single();

        //I has a filler that some member of A is related to
        OWLObjectSomeValuesFrom rolledUp = new OWLObjectSomeValuesFrom(P, new OWLObjectSomeValuesFrom(new OWLObjectInverseOf(Q), A));
        Assert.HasCount(3, goal.Axioms);
        Assert.IsTrue(goal.Refutations.Single().Assertions.OfType<OWLClassAssertion>().Any(assertion =>
            assertion.IndividualExpression.GetIRI().Equals(I.GetIRI()) && string.Equals(assertion.ClassExpression.GetXML(), new OWLObjectComplementOf(rolledUp).GetXML())));
    }

    [TestMethod]
    public void ShouldRollUpAnonymousIndividualsWithMoreNamedNeighbours()
    {
        OWLAnonymousIndividual x = new OWLAnonymousIndividual("x");
        OWLEntailmentGoal goal = Translate([], new OWLObjectPropertyAssertion(P, I, x), new OWLObjectPropertyAssertion(Q, x, J), new OWLObjectPropertyAssertion(P, x, x), new OWLDataPropertyAssertion(DP, x, Red)).Single();

        OWLObjectSomeValuesFrom rolledUp = new OWLObjectSomeValuesFrom(P, new OWLObjectIntersectionOf([ new OWLObjectHasSelf(P), new OWLDataHasValue(DP, Red), new OWLObjectHasValue(Q, J) ]));
        Assert.IsTrue(goal.Refutations.Single().Assertions.OfType<OWLClassAssertion>().Any(assertion => string.Equals(assertion.ClassExpression.GetXML(), new OWLObjectComplementOf(rolledUp).GetXML())));
    }

    [TestMethod]
    public void ShouldDenyFreeAnonymousIndividualsToEveryIndividual()
    {
        OWLAnonymousIndividual x = new OWLAnonymousIndividual("x");

        //The domain is never empty, while a known member settles the question
        Assert.IsEmpty(Translate([], new OWLClassAssertion(Thing, x)).Single().Refutations);
        Assert.IsEmpty(Translate([ new OWLClassAssertion(A, I) ], new OWLClassAssertion(A, x)).Single().Refutations);

        //I, J and an arbitrary individual are all out of A
        OWLEntailmentRefutation refutation = Translate([ new OWLObjectPropertyAssertion(P, I, J) ], new OWLClassAssertion(A, x)).Single().Refutations.Single();
        Assert.HasCount(3, refutation.Assertions.OfType<OWLClassAssertion>().Where(assertion => assertion.ClassExpression is OWLObjectComplementOf).ToList());
    }

    [TestMethod]
    public void ShouldKeepSeparateTreesOfAnonymousIndividualsApart()
    {
        OWLAnonymousIndividual x = new OWLAnonymousIndividual("x");
        OWLAnonymousIndividual y = new OWLAnonymousIndividual("y");

        Assert.HasCount(2, Translate([], new OWLObjectPropertyAssertion(P, I, x), new OWLObjectPropertyAssertion(P, I, y)));
    }

    [TestMethod]
    public void ShouldLeaveRingsAndForbiddenAssertionsBeyondRefutation()
    {
        OWLAnonymousIndividual x = new OWLAnonymousIndividual("x");
        OWLAnonymousIndividual y = new OWLAnonymousIndividual("y");
        OWLAnonymousIndividual z = new OWLAnonymousIndividual("z");

        List<OWLEntailmentGoal> ringGoals = Translate([], new OWLObjectPropertyAssertion(P, x, y), new OWLObjectPropertyAssertion(P, y, z), new OWLObjectPropertyAssertion(P, z, x));
        Assert.IsTrue(ringGoals.TrueForAll(goal => goal.IsBeyondRefutation));
        Assert.HasCount(3, ringGoals.SelectMany(goal => goal.Axioms).Distinct().ToList());
        Assert.IsTrue(Translate([], new OWLDifferentIndividuals([ x, I ])).Single().IsBeyondRefutation);
        Assert.IsTrue(Translate([], new OWLNegativeObjectPropertyAssertion(P, x, I)).Single().IsBeyondRefutation);
    }
    #endregion
}