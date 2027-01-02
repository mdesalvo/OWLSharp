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
using OWLSharp.Entailer;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using OWLSharp.Validator;
using RDFSharp.Model;

namespace OWLSharp.Test.Entailer;

[TestClass]
public class OWLEntailmentCheckerTest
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
    private static readonly OWLLiteral Blue = new OWLLiteral(new RDFPlainLiteral("blue"));
    private static OWLDatatype Datatype(RDFResource iri) => iri.ToEntity<OWLDatatype>();
    #endregion

    #region Utilities
    private static async Task<OWLEntailmentReport> AskAsync(OWLAxiom[] ontologyAxioms, params OWLAxiom[] questionAxioms)
        => await new OWLEntailmentChecker(OWLReasoner.Default, OWLValidator.Default, new OWLEntailmentQuestion(questionAxioms.ToList()))
                    .ApplyToOntologyAsync(BuildOntology(ontologyAxioms));

    private static OWLOntology BuildOntology(params OWLAxiom[] axioms)
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        ontology.ClassAxioms.AddRange(axioms.OfType<OWLClassAxiom>());
        ontology.ObjectPropertyAxioms.AddRange(axioms.OfType<OWLObjectPropertyAxiom>());
        ontology.DataPropertyAxioms.AddRange(axioms.OfType<OWLDataPropertyAxiom>());
        ontology.KeyAxioms.AddRange(axioms.OfType<OWLHasKey>());
        ontology.AssertionAxioms.AddRange(axioms.OfType<OWLAssertionAxiom>());
        ontology.DeclarationAxioms.AddRange(axioms.OfType<OWLDeclaration>());

        //The rules on the hierarchies of properties read the declared ones
        ontology.DeclarationAxioms.AddRange([ new OWLDeclaration(P), new OWLDeclaration(Q), new OWLDeclaration(DP), new OWLDeclaration(DQ) ]);
        return ontology;
    }

    //Each case gives the axioms of the ontology and the axiom asked
    private static async Task AssertVerdictsAsync(bool expectsEntailment, params (OWLAxiom[] Ontology, OWLAxiom Question)[] cases)
    {
        for (int caseIndex = 0; caseIndex < cases.Length; caseIndex++)
        {
            OWLEntailmentReport report = await AskAsync(cases[caseIndex].Ontology, cases[caseIndex].Question);
            Assert.IsTrue(report.IsOntologyConsistent, $"Case {caseIndex}: inconsistent ontology");
            Assert.AreEqual(expectsEntailment, report.IsEntailed, $"Case {caseIndex}: {cases[caseIndex].Question.GetXML()}");
        }
    }
    #endregion

    #region Tests
    [TestMethod]
    public void ShouldThrowExceptionOnNullParameters()
    {
        OWLEntailmentQuestion question = new OWLEntailmentQuestion(new OWLSubClassOf(A, B));
        Assert.ThrowsExactly<OWLException>(() => _ = new OWLEntailmentQuestion(null as OWLAxiom));
        Assert.ThrowsExactly<OWLException>(() => _ = new OWLEntailmentQuestion(null as List<OWLAxiom>));
        Assert.ThrowsExactly<OWLException>(() => _ = new OWLEntailmentChecker(null, OWLValidator.Default, question));
        Assert.ThrowsExactly<OWLException>(() => _ = new OWLEntailmentChecker(OWLReasoner.Default, null, question));
        Assert.ThrowsExactly<OWLException>(() => _ = new OWLEntailmentChecker(OWLReasoner.Default, OWLValidator.Default, null));
    }

    [TestMethod]
    public async Task ShouldThrowExceptionOnNullOntologyAsync()
        => await Assert.ThrowsExactlyAsync<OWLException>(async () =>
            _ = await new OWLEntailmentChecker(OWLReasoner.Default, OWLValidator.Default, new OWLEntailmentQuestion(new OWLSubClassOf(A, B))).ApplyToOntologyAsync(null));

    [TestMethod]
    public async Task ShouldLeaveOntologyUntouchedAsync()
    {
        OWLOntology ontology = BuildOntology(new OWLSubClassOf(A, B), new OWLClassAssertion(A, I));
        string ontologyXML = OWLSerializer.SerializeOntology(ontology);
        OWLEntailmentReport report = await new OWLEntailmentChecker(OWLReasoner.Default, OWLValidator.Default,
            new OWLEntailmentQuestion(new OWLClassAssertion(C, I))).ApplyToOntologyAsync(ontology);

        Assert.IsFalse(report.IsEntailed);
        Assert.AreEqual(ontologyXML, OWLSerializer.SerializeOntology(ontology));
    }

    [TestMethod]
    public async Task ShouldReportUnprovenAxiomsAsync()
    {
        OWLClassAssertion provenAxiom = new OWLClassAssertion(B, I);
        OWLClassAssertion unprovenAxiom = new OWLClassAssertion(C, I);
        OWLEntailmentReport report = await AskAsync([ new OWLSubClassOf(A, B), new OWLClassAssertion(A, I) ], provenAxiom, unprovenAxiom);

        Assert.IsFalse(report.IsEntailed);
        Assert.IsTrue(report.IsOntologyConsistent);
        Assert.HasCount(1, report.UnprovenAxioms);
        Assert.AreSame(unprovenAxiom, report.UnprovenAxioms[0]);
    }

    [TestMethod]
    public async Task ShouldReportInconsistentOntologyAsync()
    {
        OWLEntailmentReport report = await AskAsync([ new OWLDisjointClasses([ A, B ]), new OWLClassAssertion(A, I), new OWLClassAssertion(B, I) ], new OWLClassAssertion(C, J));

        Assert.IsTrue(report.IsEntailed);
        Assert.IsFalse(report.IsOntologyConsistent);
    }

    [TestMethod]
    public async Task ShouldNotTakeStructuralErrorsForContradictionsAsync()
        => await AssertVerdictsAsync(false,
            //A property both symmetric and asymmetric is empty, which is no contradiction
            ([ new OWLSymmetricObjectProperty(P), new OWLAsymmetricObjectProperty(P) ], new OWLClassAssertion(A, I)),
            ([ new OWLTransitiveObjectProperty(P), new OWLSubClassOf(A, new OWLObjectMaxCardinality(P, 1)) ], new OWLSubClassOf(A, B)),
            ([ new OWLTransitiveObjectProperty(P), new OWLFunctionalObjectProperty(P), new OWLIrreflexiveObjectProperty(P) ], new OWLClassAssertion(A, I)));

    [TestMethod]
    public async Task ShouldProveAssertionsAsync()
        => await AssertVerdictsAsync(true,
            ([ new OWLDisjointClasses([ A, B ]), new OWLClassAssertion(A, I) ], new OWLClassAssertion(new OWLObjectComplementOf(B), I)),
            ([ new OWLClassAssertion(A, I) ], new OWLClassAssertion(new OWLObjectUnionOf([ A, B ]), I)),
            ([ new OWLClassAssertion(A, I), new OWLClassAssertion(B, I) ], new OWLClassAssertion(new OWLObjectIntersectionOf([ A, B ]), I)),
            ([ new OWLClassAssertion(A, J), new OWLObjectPropertyAssertion(P, I, J) ], new OWLClassAssertion(new OWLObjectSomeValuesFrom(P, A), I)),
            ([ new OWLObjectPropertyAssertion(P, I, J) ], new OWLClassAssertion(new OWLObjectHasValue(P, J), I)),
            ([ new OWLObjectPropertyAssertion(P, I, I) ], new OWLClassAssertion(new OWLObjectHasSelf(P), I)),
            ([ new OWLDataPropertyAssertion(DP, I, Red) ], new OWLClassAssertion(new OWLDataHasValue(DP, Red), I)),
            ([ new OWLObjectPropertyAssertion(P, I, J), new OWLObjectPropertyAssertion(P, I, K), new OWLDifferentIndividuals([ J, K ]) ], new OWLClassAssertion(new OWLObjectMinCardinality(P, 2), I)),
            ([ new OWLDataPropertyAssertion(DP, I, Red), new OWLDataPropertyAssertion(DP, I, Blue) ], new OWLClassAssertion(new OWLDataMinCardinality(DP, 2), I)),
            ([ new OWLObjectPropertyRange(P, A) ], new OWLClassAssertion(new OWLObjectAllValuesFrom(P, A), I)),
            ([ new OWLSymmetricObjectProperty(P), new OWLObjectPropertyAssertion(P, I, J) ], new OWLObjectPropertyAssertion(P, J, I)),
            ([ new OWLAsymmetricObjectProperty(P), new OWLObjectPropertyAssertion(P, I, J) ], new OWLNegativeObjectPropertyAssertion(P, J, I)),
            ([ new OWLDisjointDataProperties([ DP, DQ ]), new OWLDataPropertyAssertion(DP, I, Red) ], new OWLNegativeDataPropertyAssertion(DQ, I, Red)),
            ([ new OWLFunctionalObjectProperty(P), new OWLObjectPropertyAssertion(P, I, J), new OWLObjectPropertyAssertion(P, I, K) ], new OWLSameIndividual([ J, K ])),
            ([ new OWLDisjointClasses([ A, B ]), new OWLClassAssertion(A, I), new OWLClassAssertion(B, J) ], new OWLDifferentIndividuals([ I, J ])));

    [TestMethod]
    public async Task ShouldNotProveUnrelatedAssertionsAsync()
        => await AssertVerdictsAsync(false,
            ([ new OWLClassAssertion(A, I) ], new OWLClassAssertion(new OWLObjectComplementOf(B), I)),
            ([ new OWLClassAssertion(A, I) ], new OWLClassAssertion(new OWLObjectIntersectionOf([ A, B ]), I)),
            ([ new OWLObjectPropertyAssertion(P, I, J) ], new OWLClassAssertion(new OWLObjectSomeValuesFrom(P, A), I)),
            ([ new OWLObjectPropertyAssertion(P, I, J) ], new OWLClassAssertion(new OWLObjectAllValuesFrom(P, new OWLObjectOneOf([ J ])), I)),
            //Without a unique name assumption J and K may be one individual
            ([ new OWLObjectPropertyAssertion(P, I, J), new OWLObjectPropertyAssertion(P, I, K) ], new OWLClassAssertion(new OWLObjectMinCardinality(P, 2), I)),
            ([ new OWLEquivalentClasses([ A, new OWLObjectMinCardinality(P, 2) ]), new OWLObjectPropertyAssertion(P, I, J), new OWLObjectPropertyAssertion(P, I, K) ], new OWLClassAssertion(A, I)),
            ([ new OWLObjectPropertyAssertion(P, I, J), new OWLObjectPropertyAssertion(P, I, K) ], new OWLDifferentIndividuals([ J, K ])),
            ([ new OWLObjectPropertyAssertion(P, I, J) ], new OWLObjectPropertyAssertion(P, J, I)),
            ([ new OWLDataPropertyAssertion(DP, I, Red) ], new OWLNegativeDataPropertyAssertion(DP, I, Blue)));

    [TestMethod]
    public async Task ShouldProveClassAxiomsAsync()
        => await AssertVerdictsAsync(true,
            ([], new OWLSubClassOf(A, Thing)),
            ([], new OWLSubClassOf(new OWLObjectIntersectionOf([ A, B ]), A)),
            ([ new OWLSubClassOf(A, C), new OWLSubClassOf(B, C) ], new OWLSubClassOf(new OWLObjectUnionOf([ A, B ]), C)),
            ([ new OWLSubClassOf(A, B) ], new OWLSubClassOf(new OWLObjectComplementOf(B), new OWLObjectComplementOf(A))),
            ([ new OWLSubClassOf(A, B) ], new OWLSubClassOf(new OWLObjectSomeValuesFrom(P, A), new OWLObjectSomeValuesFrom(P, B))),
            ([ new OWLSubClassOf(A, B) ], new OWLSubClassOf(new OWLObjectAllValuesFrom(P, A), new OWLObjectAllValuesFrom(P, B))),
            ([ new OWLSubClassOf(A, new OWLObjectExactCardinality(P, 1)) ], new OWLSubClassOf(A, new OWLObjectMinCardinality(P, 1))),
            ([ new OWLSubClassOf(A, new OWLObjectExactCardinality(P, 2)) ], new OWLSubClassOf(A, new OWLObjectMaxCardinality(P, 3))),
            ([ new OWLSubClassOf(A, new OWLObjectIntersectionOf([ new OWLObjectMinCardinality(P, 2), new OWLObjectMaxCardinality(P, 2) ])) ], new OWLSubClassOf(A, new OWLObjectExactCardinality(P, 2))),
            ([ new OWLSubClassOf(A, B), new OWLSubClassOf(B, A) ], new OWLEquivalentClasses([ A, B ])),
            ([ new OWLSubClassOf(A, new OWLObjectComplementOf(B)) ], new OWLDisjointClasses([ A, B ])),
            ([ new OWLSubClassOf(A, new OWLDataHasValue(DP, Red)), new OWLSubClassOf(B, new OWLDataHasValue(DP, Blue)), new OWLSubClassOf(A, new OWLDataExactCardinality(DP, 1)) ], new OWLDisjointClasses([ A, B ])),
            ([ new OWLEquivalentClasses([ C, new OWLObjectUnionOf([ A, B ]) ]), new OWLDisjointClasses([ A, B ]) ], new OWLDisjointUnion(C, [ A, B ])));

    [TestMethod]
    public async Task ShouldNotProveUnrelatedClassAxiomsAsync()
        => await AssertVerdictsAsync(false,
            ([ new OWLSubClassOf(A, B) ], new OWLSubClassOf(B, A)),
            ([ new OWLSubClassOf(A, B) ], new OWLEquivalentClasses([ A, B ])),
            ([ new OWLSubClassOf(A, C) ], new OWLSubClassOf(new OWLObjectUnionOf([ A, B ]), C)),
            ([ new OWLSubClassOf(A, new OWLObjectMaxCardinality(P, 1)) ], new OWLSubClassOf(A, new OWLObjectExactCardinality(P, 1))),
            ([ new OWLSubClassOf(A, new OWLObjectExactCardinality(P, 2)) ], new OWLSubClassOf(A, new OWLObjectMaxCardinality(P, 1))),
            ([ new OWLSubClassOf(A, new OWLObjectMinCardinality(P, 1)) ], new OWLSubClassOf(A, new OWLObjectMinCardinality(P, 2))),
            ([ new OWLEquivalentClasses([ C, new OWLObjectUnionOf([ A, B ]) ]) ], new OWLDisjointUnion(C, [ A, B ])),
            ([], new OWLDisjointClasses([ A, B ])));

    [TestMethod]
    public async Task ShouldProveObjectPropertyAxiomsAsync()
        => await AssertVerdictsAsync(true,
            ([ new OWLSubObjectPropertyOf(new OWLObjectPropertyChain([ P, P ]), P) ], new OWLTransitiveObjectProperty(P)),
            ([ new OWLTransitiveObjectProperty(P) ], new OWLSubObjectPropertyOf(new OWLObjectPropertyChain([ P, P, P ]), P)),
            ([ new OWLSubObjectPropertyOf(P, Q), new OWLSubObjectPropertyOf(Q, P) ], new OWLEquivalentObjectProperties([ P, Q ])),
            ([ new OWLInverseObjectProperties(P, Q) ], new OWLInverseObjectProperties(Q, P)),
            ([ new OWLInverseObjectProperties(P, P) ], new OWLSymmetricObjectProperty(P)),
            ([ new OWLDisjointObjectProperties([ P, Q ]) ], new OWLDisjointObjectProperties([ Q, P ])),
            ([ new OWLSubObjectPropertyOf(P, Q), new OWLIrreflexiveObjectProperty(Q) ], new OWLIrreflexiveObjectProperty(P)),
            ([ new OWLSubObjectPropertyOf(P, Q), new OWLAsymmetricObjectProperty(Q) ], new OWLAsymmetricObjectProperty(P)),
            ([ new OWLSubObjectPropertyOf(P, Q), new OWLReflexiveObjectProperty(P) ], new OWLReflexiveObjectProperty(Q)),
            ([ new OWLSubObjectPropertyOf(P, Q), new OWLFunctionalObjectProperty(Q) ], new OWLFunctionalObjectProperty(P)),
            ([ new OWLSubObjectPropertyOf(P, Q), new OWLInverseFunctionalObjectProperty(Q) ], new OWLInverseFunctionalObjectProperty(P)),
            ([ new OWLSymmetricObjectProperty(P), new OWLAsymmetricObjectProperty(P) ], new OWLSubObjectPropertyOf(P, Q)),
            ([ new OWLSubClassOf(new OWLObjectSomeValuesFrom(P, Thing), A) ], new OWLObjectPropertyDomain(P, A)),
            ([ new OWLSubClassOf(Thing, new OWLObjectAllValuesFrom(P, A)) ], new OWLObjectPropertyRange(P, A)));

    [TestMethod]
    public async Task ShouldNotProveUnrelatedObjectPropertyAxiomsAsync()
        => await AssertVerdictsAsync(false,
            ([ new OWLSubObjectPropertyOf(P, Q) ], new OWLSubObjectPropertyOf(Q, P)),
            ([ new OWLSubObjectPropertyOf(P, Q), new OWLTransitiveObjectProperty(Q) ], new OWLTransitiveObjectProperty(P)),
            ([ new OWLSubObjectPropertyOf(P, Q) ], new OWLInverseObjectProperties(P, Q)),
            ([ new OWLSymmetricObjectProperty(P) ], new OWLAsymmetricObjectProperty(P)),
            ([ new OWLTransitiveObjectProperty(P) ], new OWLReflexiveObjectProperty(P)),
            ([ new OWLTransitiveObjectProperty(P) ], new OWLIrreflexiveObjectProperty(P)),
            ([ new OWLSubObjectPropertyOf(P, Q), new OWLFunctionalObjectProperty(P) ], new OWLFunctionalObjectProperty(Q)),
            ([ new OWLInverseFunctionalObjectProperty(P) ], new OWLFunctionalObjectProperty(P)),
            ([ new OWLObjectPropertyDomain(P, A) ], new OWLObjectPropertyRange(P, A)),
            ([], new OWLDisjointObjectProperties([ P, Q ])));

    [TestMethod]
    public async Task ShouldProveDataPropertyAxiomsAsync()
        => await AssertVerdictsAsync(true,
            ([ new OWLEquivalentDataProperties([ DP, DQ ]) ], new OWLSubDataPropertyOf(DP, DQ)),
            ([ new OWLSubDataPropertyOf(DP, DQ), new OWLSubDataPropertyOf(DQ, DP) ], new OWLEquivalentDataProperties([ DP, DQ ])),
            ([ new OWLDisjointDataProperties([ DP, DQ ]) ], new OWLDisjointDataProperties([ DQ, DP ])),
            ([ new OWLSubDataPropertyOf(DP, DQ), new OWLFunctionalDataProperty(DQ) ], new OWLFunctionalDataProperty(DP)),
            ([ new OWLSubDataPropertyOf(DP, DQ), new OWLDataPropertyDomain(DQ, A), new OWLSubClassOf(A, B) ], new OWLDataPropertyDomain(DP, B)),
            ([], new OWLDataPropertyRange(DP, Datatype(RDFVocabulary.RDFS.LITERAL))),
            ([ new OWLDataPropertyRange(DP, Datatype(RDFVocabulary.XSD.BYTE)) ], new OWLDataPropertyRange(DP, Datatype(RDFVocabulary.XSD.SHORT))),
            ([ new OWLDataPropertyRange(DP, Datatype(RDFVocabulary.XSD.SHORT)), new OWLDataPropertyRange(DP, Datatype(RDFVocabulary.XSD.UNSIGNED_INT)) ], new OWLDataPropertyRange(DP, Datatype(RDFVocabulary.XSD.UNSIGNED_SHORT))));

    [TestMethod]
    public async Task ShouldNotProveUnrelatedDataPropertyAxiomsAsync()
        => await AssertVerdictsAsync(false,
            ([ new OWLSubDataPropertyOf(DP, DQ) ], new OWLSubDataPropertyOf(DQ, DP)),
            ([ new OWLSubDataPropertyOf(DP, DQ) ], new OWLDisjointDataProperties([ DP, DQ ])),
            ([ new OWLSubDataPropertyOf(DP, DQ), new OWLFunctionalDataProperty(DP) ], new OWLFunctionalDataProperty(DQ)),
            ([ new OWLDataPropertyDomain(DP, A) ], new OWLDataPropertyDomain(DP, B)),
            ([ new OWLDataPropertyRange(DP, Datatype(RDFVocabulary.XSD.SHORT)) ], new OWLDataPropertyRange(DP, Datatype(RDFVocabulary.XSD.BYTE))),
            ([ new OWLDataPropertyRange(DP, Datatype(RDFVocabulary.XSD.DECIMAL)) ], new OWLDataPropertyRange(DP, Datatype(RDFVocabulary.XSD.INTEGER))));

    [TestMethod]
    public async Task ShouldCompareLiteralsByValueAsync()
    {
        OWLLiteral typedRed = new OWLLiteral(new RDFTypedLiteral("red", RDFModelEnums.RDFDatatypes.XSD_STRING));
        OWLLiteral byteFive = new OWLLiteral(new RDFTypedLiteral("5", RDFModelEnums.RDFDatatypes.XSD_BYTE));
        OWLLiteral decimalFive = new OWLLiteral(new RDFTypedLiteral("5.0", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
        OWLDataPropertyAssertion red = new OWLDataPropertyAssertion(DP, I, Red);

        //Different literals of one value make none of these ontologies inconsistent
        await AssertVerdictsAsync(false,
            ([ new OWLFunctionalDataProperty(DP), red, new OWLDataPropertyAssertion(DP, I, typedRed) ], new OWLClassAssertion(A, I)),
            ([ new OWLSubClassOf(Thing, new OWLDataMaxCardinality(DP, 1)), new OWLDataPropertyAssertion(DP, I, byteFive), new OWLDataPropertyAssertion(DP, I, decimalFive) ], new OWLClassAssertion(A, I)),
            ([ new OWLDisjointDataProperties([ DP, DQ ]), red, new OWLDataPropertyAssertion(DP, I, typedRed) ], new OWLClassAssertion(A, I)),
            ([ new OWLDataPropertyRange(DP, Datatype(RDFVocabulary.XSD.INTEGER)), new OWLDataPropertyAssertion(DP, I, byteFive) ], new OWLClassAssertion(A, I)));
        //The value is what the ontology knows, under any of its literals
        await AssertVerdictsAsync(true,
            ([ red ], new OWLDataPropertyAssertion(DP, I, typedRed)),
            ([ new OWLDataPropertyAssertion(DP, I, byteFive) ], new OWLDataPropertyAssertion(DP, I, decimalFive)),
            ([ new OWLDisjointDataProperties([ DP, DQ ]), red ], new OWLNegativeDataPropertyAssertion(DQ, I, typedRed)),
            ([ new OWLHasKey(Thing, [ DP ]), red, new OWLDataPropertyAssertion(DP, J, typedRed) ], new OWLSameIndividual([ I, J ])));
    }

    [TestMethod]
    public async Task ShouldCheckHasKeyAsync()
    {
        await AssertVerdictsAsync(true,
            ([ new OWLHasKey(B, [ P ]), new OWLSubClassOf(A, B) ], new OWLHasKey(A, [ P ])),
            ([ new OWLInverseFunctionalObjectProperty(P) ], new OWLHasKey(A, [ P ])));
        await AssertVerdictsAsync(false,
            ([ new OWLHasKey(A, [ P ]), new OWLSubClassOf(A, B) ], new OWLHasKey(B, [ P ])),
            //A key binds only named individuals, so it does not make the property inverse functional
            ([ new OWLHasKey(Thing, [ P ]) ], new OWLInverseFunctionalObjectProperty(P)));
    }

    [TestMethod]
    public async Task ShouldAnswerAxiomsBeyondRefutationFromTheOntologyAsync()
    {
        await AssertVerdictsAsync(true, ([ new OWLDeclaration(A) ], new OWLDeclaration(A)));
        await AssertVerdictsAsync(false, ([ new OWLDeclaration(A) ], new OWLDeclaration(B)));
    }

    [TestMethod]
    public async Task ShouldIgnoreAnnotationsOfAxiomsAsync()
    {
        //A declaration is proven only by finding it, so a wrong key would show
        OWLDeclaration annotatedDeclaration = new OWLDeclaration(A);
        annotatedDeclaration.Annotate(new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), Red));

        await AssertVerdictsAsync(true, ([ annotatedDeclaration ], new OWLDeclaration(A)));
    }

    [TestMethod]
    public async Task ShouldProveAxiomsOnAnonymousIndividualsAsync()
    {
        OWLAnonymousIndividual x = new OWLAnonymousIndividual("x");
        OWLAnonymousIndividual y = new OWLAnonymousIndividual("y");

        //Some individual exists
        Assert.IsTrue((await AskAsync([], new OWLClassAssertion(Thing, x))).IsEntailed);
        //I has some filler, in either direction of the property
        Assert.IsTrue((await AskAsync([ new OWLClassAssertion(new OWLObjectSomeValuesFrom(P, Thing), I) ], new OWLObjectPropertyAssertion(P, I, x))).IsEntailed);
        Assert.IsTrue((await AskAsync([ new OWLObjectPropertyAssertion(P, J, I) ], new OWLObjectPropertyAssertion(P, x, I))).IsEntailed);
        //I has a filler in A, the two axioms sharing the individual
        Assert.IsTrue((await AskAsync([ new OWLClassAssertion(new OWLObjectSomeValuesFrom(P, A), I) ], new OWLObjectPropertyAssertion(P, I, x), new OWLClassAssertion(A, x))).IsEntailed);
        //I has a filler of a filler, through a class defined on itself
        Assert.IsTrue((await AskAsync([ new OWLEquivalentClasses([ A, new OWLObjectSomeValuesFrom(P, A) ]), new OWLClassAssertion(A, I) ],
            new OWLObjectPropertyAssertion(P, I, x), new OWLObjectPropertyAssertion(P, x, y))).IsEntailed);
        //Some individual belongs to A, whoever it is
        Assert.IsTrue((await AskAsync([ new OWLClassAssertion(A, I) ], new OWLClassAssertion(A, x))).IsEntailed);
        Assert.IsTrue((await AskAsync([ new OWLClassAssertion(A, I), new OWLDataPropertyAssertion(DP, I, Red) ], new OWLClassAssertion(A, x), new OWLDataPropertyAssertion(DP, x, Red))).IsEntailed);
    }

    [TestMethod]
    public async Task ShouldNotProveUnrelatedAxiomsOnAnonymousIndividualsAsync()
    {
        OWLAnonymousIndividual x = new OWLAnonymousIndividual("x");
        OWLAnonymousIndividual y = new OWLAnonymousIndividual("y");

        //Each axiom holds of some individual, but nothing makes it the same one
        OWLEntailmentReport report = await AskAsync([ new OWLObjectPropertyAssertion(P, I, J), new OWLClassAssertion(A, K) ], new OWLObjectPropertyAssertion(P, I, x), new OWLClassAssertion(A, x));
        Assert.IsFalse(report.IsEntailed);
        Assert.HasCount(2, report.UnprovenAxioms);
        //Nobody is known to belong to A
        Assert.IsFalse((await AskAsync([ new OWLClassAssertion(B, I) ], new OWLClassAssertion(A, x))).IsEntailed);
        //A ring of anonymous individuals has no equivalent class expression
        Assert.IsFalse((await AskAsync([ new OWLObjectPropertyAssertion(P, I, J), new OWLObjectPropertyAssertion(P, J, I) ], new OWLObjectPropertyAssertion(P, x, y), new OWLObjectPropertyAssertion(P, y, x))).IsEntailed);
        //OWL 2 DL has no anonymous individuals in SameIndividual
        Assert.IsFalse((await AskAsync([], new OWLSameIndividual([ x, I ]))).IsEntailed);
    }

    [TestMethod]
    public async Task ShouldNotApplySWRLRulesToArbitraryIndividualsAsync()
    {
        //A DL-safe rule A(?X) -> B(?X) binds the named individuals only, so I belongs to B while A stays apart from B
        SWRLVariableArgument ruleVariable = new SWRLVariableArgument(new RDFSharp.Query.RDFVariable("?X"));
        OWLOntology ontology = BuildOntology(new OWLClassAssertion(A, I));
        ontology.Rules.Add(new SWRLRule(new RDFPlainLiteral("rule"), new RDFPlainLiteral("A members are B members"),
            new SWRLAntecedent { Atoms = [ new SWRLClassAtom(A, ruleVariable) ] }, new SWRLConsequent { Atoms = [ new SWRLClassAtom(B, ruleVariable) ] }));

        OWLEntailmentReport memberReport = await new OWLEntailmentChecker(OWLReasoner.Default, OWLValidator.Default, new OWLEntailmentQuestion(new OWLClassAssertion(B, I))).ApplyToOntologyAsync(ontology);
        Assert.IsTrue(memberReport.IsEntailed);
        OWLEntailmentReport classReport = await new OWLEntailmentChecker(OWLReasoner.Default, OWLValidator.Default, new OWLEntailmentQuestion(new OWLSubClassOf(A, B))).ApplyToOntologyAsync(ontology);
        Assert.IsFalse(classReport.IsEntailed);
    }
    #endregion
}