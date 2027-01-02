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
public class OWLEntailmentRefutationTest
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
    private static List<string> ClassesOf(OWLEntailmentRefutation refutation, OWLIndividualExpression individual)
        => refutation.Assertions.OfType<OWLClassAssertion>().Where(assertion => assertion.IndividualExpression.GetIRI().Equals(individual.GetIRI()))
                     .Select(assertion => assertion.ClassExpression.GetXML()).ToList();

    private static OWLEntailmentRefutation Deny(OWLClassExpression classExpression)
    {
        OWLEntailmentRefutation refutation = new OWLEntailmentRefutation();
        refutation.Deny(classExpression, I);
        return refutation;
    }
    #endregion

    #region Tests
    [TestMethod]
    public void ShouldAddFreshIndividualsAsDifferentThings()
    {
        OWLEntailmentRefutation refutation = new OWLEntailmentRefutation();
        Assert.IsFalse(refutation.HasFreshIndividuals);
        OWLNamedIndividual x = refutation.AddFreshIndividual();
        OWLNamedIndividual y = refutation.AddFreshIndividual();

        Assert.IsTrue(refutation.HasFreshIndividuals);
        Assert.IsFalse(x.GetIRI().Equals(y.GetIRI()));
        Assert.AreEqual(Thing.GetXML(), ClassesOf(refutation, x).Single());
    }

    [TestMethod]
    public void ShouldAssumeEachOperandOfAnIntersection()
    {
        OWLEntailmentRefutation refutation = new OWLEntailmentRefutation();
        refutation.Assume(new OWLObjectIntersectionOf([ A, new OWLObjectIntersectionOf([ B, C ]) ]), I);

        List<string> classes = ClassesOf(refutation, I);
        Assert.HasCount(5, classes);
        Assert.Contains(A.GetXML(), classes);
        Assert.Contains(B.GetXML(), classes);
        Assert.Contains(C.GetXML(), classes);
    }

    [TestMethod]
    public void ShouldDenyRestrictionsThroughTheirOpposite()
    {
        OWLObjectComplementOf notA = new OWLObjectComplementOf(A);
        OWLDatatype xsdString = RDFVocabulary.XSD.STRING.ToEntity<OWLDatatype>();
        (OWLClassExpression Denied, OWLClassExpression Opposite)[] cases =
        [
            (new OWLObjectSomeValuesFrom(P, A), new OWLObjectAllValuesFrom(P, notA)),
            (new OWLObjectSomeValuesFrom(P, notA), new OWLObjectAllValuesFrom(P, A)),
            (new OWLObjectMinCardinality(P, 1), new OWLObjectAllValuesFrom(P, RDFVocabulary.OWL.NOTHING.ToEntity<OWLClass>())),
            (new OWLObjectMinCardinality(P, 1, A), new OWLObjectAllValuesFrom(P, notA)),
            (new OWLObjectMinCardinality(P, 3), new OWLObjectMaxCardinality(P, 2)),
            (new OWLObjectMinCardinality(P, 3, A), new OWLObjectMaxCardinality(P, 2, A)),
            (new OWLObjectMaxCardinality(P, 0), new OWLObjectMinCardinality(P, 1)),
            (new OWLObjectMaxCardinality(P, 2, A), new OWLObjectMinCardinality(P, 3, A)),
            (new OWLDataSomeValuesFrom(DP, xsdString), new OWLDataMaxCardinality(DP, 0, xsdString)),
            (new OWLDataMinCardinality(DP, 1), new OWLDataMaxCardinality(DP, 0)),
            (new OWLDataMinCardinality(DP, 2, xsdString), new OWLDataMaxCardinality(DP, 1, xsdString))
        ];
        foreach ((OWLClassExpression denied, OWLClassExpression opposite) in cases)
        {
            List<string> classes = ClassesOf(Deny(denied), I);
            Assert.HasCount(2, classes, denied.GetXML());
            Assert.AreEqual(new OWLObjectComplementOf(denied).GetXML(), classes[0]);
            Assert.AreEqual(opposite.GetXML(), classes[1]);
        }
    }

    [TestMethod]
    public void ShouldDenyExpressionsWithoutOppositeThroughTheirComplementAlone()
    {
        foreach (OWLClassExpression denied in new OWLClassExpression[] { A, new OWLObjectIntersectionOf([ A, B ]), new OWLObjectMinCardinality(P, 0), new OWLDataMaxCardinality(DP, 1) })
        {
            OWLEntailmentRefutation refutation = Deny(denied);
            Assert.HasCount(1, refutation.Assertions, denied.GetXML());
            Assert.AreEqual(new OWLObjectComplementOf(denied).GetXML(), ClassesOf(refutation, I).Single());
        }
    }

    [TestMethod]
    public void ShouldDenyReservedClassesAndComplements()
    {
        OWLClass nothing = RDFVocabulary.OWL.NOTHING.ToEntity<OWLClass>();
        Assert.AreEqual(nothing.GetXML(), ClassesOf(Deny(Thing), I).Single());
        Assert.AreEqual(Thing.GetXML(), ClassesOf(Deny(nothing), I).Single());
        Assert.IsTrue(ClassesOf(Deny(new OWLObjectComplementOf(A)), I).TrueForAll(deniedClass => string.Equals(deniedClass, A.GetXML())));
    }

    [TestMethod]
    public void ShouldDenyExpressionsThroughTheRelationsOfTheIndividual()
    {
        //Out of a union means out of each operand
        List<string> unionDenials = ClassesOf(Deny(new OWLObjectUnionOf([ A, B ])), I);
        Assert.Contains(new OWLObjectComplementOf(A).GetXML(), unionDenials);
        Assert.Contains(new OWLObjectComplementOf(B).GetXML(), unionDenials);

        //Out of an enumeration means different from each of its individuals
        Assert.HasCount(2, Deny(new OWLObjectOneOf([ J, K ])).Assertions.OfType<OWLDifferentIndividuals>().ToList());

        //Out of a value or self restriction means not being related
        OWLNegativeObjectPropertyAssertion valueDenial = Deny(new OWLObjectHasValue(P, J)).Assertions.OfType<OWLNegativeObjectPropertyAssertion>().Single();
        Assert.IsTrue(valueDenial.TargetIndividualExpression.GetIRI().Equals(J.GetIRI()));
        OWLNegativeObjectPropertyAssertion selfDenial = Deny(new OWLObjectHasSelf(P)).Assertions.OfType<OWLNegativeObjectPropertyAssertion>().Single();
        Assert.IsTrue(selfDenial.TargetIndividualExpression.GetIRI().Equals(I.GetIRI()));
        Assert.HasCount(1, Deny(new OWLDataHasValue(DP, Red)).Assertions.OfType<OWLNegativeDataPropertyAssertion>().ToList());

        //Out of a universal restriction means having a filler out of its class
        OWLEntailmentRefutation universalDenial = Deny(new OWLObjectAllValuesFrom(P, A));
        OWLIndividualExpression filler = universalDenial.Assertions.OfType<OWLObjectPropertyAssertion>().Single().TargetIndividualExpression;
        Assert.Contains(new OWLObjectComplementOf(A).GetXML(), ClassesOf(universalDenial, filler));
    }

    [TestMethod]
    public void ShouldShareDenialsAmongIndividuals()
    {
        OWLEntailmentRefutation refutation = new OWLEntailmentRefutation();
        OWLObjectSomeValuesFrom denied = new OWLObjectSomeValuesFrom(P, A);
        refutation.Deny(denied, I);
        refutation.Deny(denied, J);

        List<OWLClassAssertion> assertions = refutation.Assertions.OfType<OWLClassAssertion>().ToList();
        Assert.HasCount(4, assertions);
        Assert.AreSame(assertions[0].ClassExpression, assertions[2].ClassExpression);
        Assert.AreSame(assertions[1].ClassExpression, assertions[3].ClassExpression);
    }

    [TestMethod]
    public void ShouldCountFillerRoundsByNestedRestrictions()
    {
        Assert.AreEqual(1, Deny(A).FillerRounds);
        Assert.AreEqual(1, Deny(new OWLObjectMinCardinality(P, 2)).FillerRounds);
        Assert.AreEqual(2, Deny(new OWLObjectSomeValuesFrom(P, new OWLObjectIntersectionOf([ A, new OWLObjectAllValuesFrom(Q, B) ]))).FillerRounds);
    }

    [TestMethod]
    public void ShouldAddFillersOnceToObservedIndividualsOnly()
    {
        OWLEntailmentRefutation refutation = new OWLEntailmentRefutation();
        refutation.Assume(A, I);
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(new OWLObjectIntersectionOf([ B, new OWLObjectMinCardinality(P, 2, C) ]), I));
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(new OWLObjectSomeValuesFrom(Q, C), J));

        Assert.IsTrue(refutation.AddFillers(ontology));
        List<OWLObjectPropertyAssertion> relations = ontology.GetAssertionAxiomsOfType<OWLObjectPropertyAssertion>();
        Assert.HasCount(2, relations);
        Assert.IsTrue(relations.TrueForAll(relation => relation.SourceIndividualExpression.GetIRI().Equals(I.GetIRI()) && relation.ObjectPropertyExpression.GetIRI().Equals(P.GetIRI())));
        Assert.IsTrue(relations.TrueForAll(relation => refutation.Individuals.Contains(relation.TargetIndividualExpression.GetIRI().ToString())));
        Assert.IsTrue(relations.TrueForAll(relation => ontology.GetAssertionAxiomsOfType<OWLClassAssertion>()
            .Any(assertion => assertion.ClassExpression.GetIRI().Equals(C.GetIRI()) && assertion.IndividualExpression.GetIRI().Equals(relation.TargetIndividualExpression.GetIRI()))));
        Assert.IsTrue(ontology.CheckAreDifferentIndividuals(relations[0].TargetIndividualExpression, relations[1].TargetIndividualExpression));
        Assert.IsTrue(ontology.CheckIsIndividualOf(B, I));

        //The restrictions met already have their fillers
        Assert.IsFalse(refutation.AddFillers(ontology));
    }

    [TestMethod]
    [DataRow(1u, 1)]
    [DataRow(3u, 3)]
    [DataRow(50u, 4)]
    public void ShouldLimitFillersOfCardinalities(uint cardinality, int expectedFillers)
    {
        OWLEntailmentRefutation refutation = new OWLEntailmentRefutation();
        refutation.Assume(new OWLObjectExactCardinality(P, cardinality), I);
        OWLOntology ontology = new OWLOntology();
        ontology.AssertionAxioms.AddRange(refutation.Assertions);
        refutation.AddFillers(ontology);

        Assert.HasCount(expectedFillers, ontology.GetAssertionAxiomsOfType<OWLObjectPropertyAssertion>());
    }
    #endregion
}