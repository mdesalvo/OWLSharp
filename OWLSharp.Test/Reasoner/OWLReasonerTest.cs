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
using OWLSharp.Profiler;
using OWLSharp.Reasoner;
using OWLSharp.Validator;
using RDFSharp.Model;
using RDFSharp.Query;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace OWLSharp.Test.Reasoner;

[TestClass]
public class OWLReasonerTest
{
    #region Tests
    [TestMethod]
    public void ShouldCreateReasoner()
    {
        OWLReasoner reasoner = new OWLReasoner();

        Assert.IsNotNull(reasoner);
        Assert.IsEmpty(reasoner.Rules);

        reasoner.AddRule(OWLEnums.OWLReasonerRules.ABoxClassAssertionEntailment);
        Assert.HasCount(1, reasoner.Rules);
    }

    [TestMethod]
    public async Task ShouldEntailClassAssertionAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Animal"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Feline"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Cat"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Felix")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Cat")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Feline"))),
                new OWLSubClassOf(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Feline")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Animal")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Cat")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Felix")))
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [ OWLEnums.OWLReasonerRules.ABoxClassAssertionEntailment, OWLEnums.OWLReasonerRules.ABoxClassAssertionEntailment ] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.IsNotNull(inferences);
        Assert.HasCount(2, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLABoxClassAssertionEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLClassAssertion inf
                                          && string.Equals(inf.ClassExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Animal")
                                          && string.Equals(inf.IndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Felix")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLClassAssertion inf1
                                          && string.Equals(inf1.ClassExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Feline")
                                          && string.Equals(inf1.IndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Felix")));
    }

    [TestMethod]
    public async Task ShouldEntailAnnotationAssertionBySWRLRuleAsync()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLNamedIndividual(new RDFResource("ex:Mark"))));
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLNamedIndividual(new RDFResource("ex:Steve"))));
        ontology.DeclareAnnotationAxiom(new OWLAnnotationAssertion(
            new OWLAnnotationProperty(RDFVocabulary.RDFS.LABEL), new RDFResource("ex:Steve"), new OWLLiteral(new RDFPlainLiteral("person"))));
        ontology.DeclareRule(new SWRLRule(
            new RDFPlainLiteral("SWRL1"),
            new RDFPlainLiteral("Every person is labeled as such"),
            new SWRLAntecedent { Atoms = [ new SWRLClassAtom(new OWLClass(RDFVocabulary.FOAF.PERSON), new SWRLVariableArgument(new RDFVariable("?P"))) ] },
            new SWRLConsequent { Atoms = [ new SWRLAnnotationPropertyAtom(
                new OWLAnnotationProperty(RDFVocabulary.RDFS.LABEL), new SWRLVariableArgument(new RDFVariable("?P")), new SWRLLiteralArgument(new RDFPlainLiteral("person"))) ] }));
        OWLReasoner reasoner = new OWLReasoner();

        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        //Mark gets the label from the rule as inferred knowledge, while Steve already has it
        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences[0].Axiom is OWLAnnotationAssertion annotationAssertion
                       && string.Equals(annotationAssertion.SubjectIRI, "ex:Mark", StringComparison.Ordinal)
                       && annotationAssertion.IsInference);
        Assert.HasCount(2, ontology.AnnotationAxioms);

        //The materialized label follows the inferences in and out of the export, like any inferred axiom
        RDFGraph assertedGraph = await ontology.ToRDFGraphAsync(includeInferences: false);
        RDFGraph reasonedGraph = await ontology.ToRDFGraphAsync(includeInferences: true);
        Assert.IsEmpty(assertedGraph.SelectTriples(s: new RDFResource("ex:Mark"), p: RDFVocabulary.RDFS.LABEL));
        Assert.HasCount(1, assertedGraph.SelectTriples(s: new RDFResource("ex:Steve"), p: RDFVocabulary.RDFS.LABEL));
        Assert.HasCount(1, reasonedGraph.SelectTriples(s: new RDFResource("ex:Mark"), p: RDFVocabulary.RDFS.LABEL));
    }

    [TestMethod]
    public async Task ShouldEntailTheSameOnEntitiesNotDeclaredAsync()
    {
        OWLClass a = new OWLClass(new RDFResource("ex:A")), b = new OWLClass(new RDFResource("ex:B")), c = new OWLClass(new RDFResource("ex:C"));
        OWLObjectProperty p = new OWLObjectProperty(new RDFResource("ex:p")), q = new OWLObjectProperty(new RDFResource("ex:q")), r = new OWLObjectProperty(new RDFResource("ex:r"));
        OWLDataProperty dp = new OWLDataProperty(new RDFResource("ex:dp")), dq = new OWLDataProperty(new RDFResource("ex:dq")), dr = new OWLDataProperty(new RDFResource("ex:dr"));
        OWLNamedIndividual i = new OWLNamedIndividual(new RDFResource("ex:i")), j = new OWLNamedIndividual(new RDFResource("ex:j"));
        OWLLiteral v = new OWLLiteral(new RDFPlainLiteral("v"));

        //Each case gives the axioms and one that follows from them
        (string Title, OWLAxiom[] Axioms, OWLAxiom ExpectedAxiom)[] cases =
        [
            ("transitive inclusion of classes", [ new OWLSubClassOf(a, b), new OWLSubClassOf(b, c) ], new OWLSubClassOf(a, c)),
            ("inclusion in an intersection", [ new OWLSubClassOf(a, new OWLObjectIntersectionOf([ b, c ])) ], new OWLSubClassOf(a, b)),
            ("classes including each other", [ new OWLSubClassOf(a, b), new OWLSubClassOf(b, a) ], new OWLEquivalentClasses([ a, b ])),
            ("transitive equivalence of classes", [ new OWLEquivalentClasses([ a, b ]), new OWLEquivalentClasses([ b, c ]) ], new OWLEquivalentClasses([ a, c ])),
            ("inherited disjointness", [ new OWLSubClassOf(a, b), new OWLDisjointClasses([ b, c ]) ], new OWLDisjointClasses([ a, c ])),
            ("transitive inclusion of object properties", [ new OWLSubObjectPropertyOf(p, q), new OWLSubObjectPropertyOf(q, r) ], new OWLSubObjectPropertyOf(p, r)),
            ("transitive equivalence of object properties", [ new OWLEquivalentObjectProperties([ p, q ]), new OWLEquivalentObjectProperties([ q, r ]) ], new OWLEquivalentObjectProperties([ p, r ])),
            ("pairs of disjoint object properties", [ new OWLDisjointObjectProperties([ p, q, r ]) ], new OWLDisjointObjectProperties([ p, r ])),
            ("transitive inclusion of data properties", [ new OWLSubDataPropertyOf(dp, dq), new OWLSubDataPropertyOf(dq, dr) ], new OWLSubDataPropertyOf(dp, dr)),
            ("transitive equivalence of data properties", [ new OWLEquivalentDataProperties([ dp, dq ]), new OWLEquivalentDataProperties([ dq, dr ]) ], new OWLEquivalentDataProperties([ dp, dr ])),
            ("pairs of disjoint data properties", [ new OWLDisjointDataProperties([ dp, dq, dr ]) ], new OWLDisjointDataProperties([ dp, dr ])),
            ("assertion of a sub object property", [ new OWLSubObjectPropertyOf(p, q), new OWLObjectPropertyAssertion(p, i, j) ], new OWLObjectPropertyAssertion(q, i, j)),
            ("assertion of an equivalent object property", [ new OWLEquivalentObjectProperties([ p, q ]), new OWLObjectPropertyAssertion(p, i, j) ], new OWLObjectPropertyAssertion(q, i, j)),
            ("assertion of an inverse object property", [ new OWLInverseObjectProperties(p, q), new OWLObjectPropertyAssertion(p, i, j) ], new OWLObjectPropertyAssertion(q, j, i)),
            ("assertion of a sub data property", [ new OWLSubDataPropertyOf(dp, dq), new OWLDataPropertyAssertion(dp, i, v) ], new OWLDataPropertyAssertion(dq, i, v)),
            ("assertion of an equivalent data property", [ new OWLEquivalentDataProperties([ dp, dq ]), new OWLDataPropertyAssertion(dp, i, v) ], new OWLDataPropertyAssertion(dq, i, v))
        ];

        //The rules asking for a declaration are left out: only they may tell the two ontologies apart
        OWLReasoner reasoner = new OWLReasoner();
        foreach (OWLEnums.OWLReasonerRules rule in Enum.GetValues<OWLEnums.OWLReasonerRules>())
            if (rule is not (OWLEnums.OWLReasonerRules.TBoxClassEntailment or OWLEnums.OWLReasonerRules.TBoxObjectPropertyEntailment or OWLEnums.OWLReasonerRules.TBoxDataPropertyEntailment))
                reasoner.AddRule(rule);

        foreach ((string title, OWLAxiom[] axioms, OWLAxiom expectedAxiom) in cases)
        {
            List<string> inferencesWithoutDeclarations = await GetInferencesAsync(axioms);
            List<string> inferencesWithDeclarations = await GetInferencesAsync(
                [ new OWLDeclaration(a), new OWLDeclaration(b), new OWLDeclaration(c), new OWLDeclaration(p), new OWLDeclaration(q), new OWLDeclaration(r),
                  new OWLDeclaration(dp), new OWLDeclaration(dq), new OWLDeclaration(dr), .. axioms ]);

            Assert.Contains(expectedAxiom.GetXML(), inferencesWithoutDeclarations, title);
            CollectionAssert.AreEquivalent(inferencesWithDeclarations, inferencesWithoutDeclarations, title);
        }

        async Task<List<string>> GetInferencesAsync(OWLAxiom[] axioms)
        {
            OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
            foreach (OWLAxiom axiom in axioms)
                ontology.DeclareAxiom(axiom);
            return (await reasoner.ApplyToOntologyAsync(ontology)).Inferences.ConvertAll(inference => inference.Axiom.GetXML());
        }
    }

    [TestMethod]
    public async Task ShouldKeepApartPunnedEntitiesNotDeclaredAsync()
    {
        //A class, an object property and a data property share each IRI, but each hierarchy ends in a term of its own
        RDFResource x = new RDFResource("ex:X"), y = new RDFResource("ex:Y");
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [ new OWLSubClassOf(new OWLClass(x), new OWLClass(y)), new OWLSubClassOf(new OWLClass(y), new OWLClass(new RDFResource("ex:C"))) ],
            ObjectPropertyAxioms = [ new OWLSubObjectPropertyOf(new OWLObjectProperty(x), new OWLObjectProperty(y)), new OWLSubObjectPropertyOf(new OWLObjectProperty(y), new OWLObjectProperty(new RDFResource("ex:op"))) ],
            DataPropertyAxioms = [ new OWLSubDataPropertyOf(new OWLDataProperty(x), new OWLDataProperty(y)), new OWLSubDataPropertyOf(new OWLDataProperty(y), new OWLDataProperty(new RDFResource("ex:dp"))) ]
        };
        OWLReasonerReport report = await OWLReasoner.Default.ApplyToOntologyAsync(ontology);

        CollectionAssert.AreEquivalent(
            new List<string>
            {
                new OWLSubClassOf(new OWLClass(x), new OWLClass(new RDFResource("ex:C"))).GetXML(),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(x), new OWLObjectProperty(new RDFResource("ex:op"))).GetXML(),
                new OWLSubDataPropertyOf(new OWLDataProperty(x), new OWLDataProperty(new RDFResource("ex:dp"))).GetXML()
            },
            report.Inferences.ConvertAll(inference => inference.Axiom.GetXML()));
    }

    [TestMethod]
    public async Task ShouldRemoveCopiesBeforeReasoningAsync()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareClassAxiom(new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cat")), new OWLClass(new RDFResource("ex:Feline"))));
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(new OWLClass(new RDFResource("ex:Cat")), new OWLNamedIndividual(new RDFResource("ex:Felix"))));
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(new OWLClass(new RDFResource("ex:Cat")), new OWLNamedIndividual(new RDFResource("ex:Felix"))));
        OWLReasoner reasoner = new OWLReasoner { Rules = [ OWLEnums.OWLReasonerRules.ABoxClassAssertionEntailment ] };

        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        //The copy of the asserted fact goes away and the inferred one joins it
        Assert.HasCount(1, inferences);
        Assert.HasCount(2, ontology.AssertionAxioms);
        Assert.HasCount(1, ontology.AssertionAxioms.FindAll(asn => asn.IsInference));
    }

    [TestMethod]
    [DataRow("ObjectHasValue")]
    [DataRow("ObjectSomeValuesFrom")]
    [DataRow("ObjectHasSelf")]
    public async Task ShouldMeetComplementOfNestedRestrictionAsync(string restrictionKind)
    {
        //#163: p(a,a) puts a into the restriction, which the ontology writes only under a complement asserted to a
        OWLObjectProperty p = new OWLObjectProperty(new RDFResource("ex:p"));
        OWLNamedIndividual a = new OWLNamedIndividual(new RDFResource("ex:a"));
        OWLClassExpression restriction = restrictionKind switch
        {
            "ObjectHasValue" => new OWLObjectHasValue(p, a),
            "ObjectSomeValuesFrom" => new OWLObjectSomeValuesFrom(p, new OWLClass(RDFVocabulary.OWL.THING)),
            _ => new OWLObjectHasSelf(p)
        };
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [ new OWLDeclaration(p), new OWLDeclaration(a) ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(p, a, a),
                new OWLClassAssertion(new OWLObjectComplementOf(restriction), a)
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [
            OWLEnums.OWLReasonerRules.ABoxHasValueEntailment,
            OWLEnums.OWLReasonerRules.ABoxObjectSomeValuesFromEntailment,
            OWLEnums.OWLReasonerRules.ABoxHasSelfEntailment ] };
        await reasoner.ApplyToOntologyAsync(ontology);
        OWLValidatorReport validatorReport = await new OWLValidator { Rules = [ OWLEnums.OWLValidatorRules.ClassAssertionAnalysis ] }.ApplyToOntologyAsync(ontology);

        Assert.IsFalse(validatorReport.IsConsistent);
    }

    [TestMethod]
    public async Task ShouldEntailDataPropertyDomainAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasAge"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Human"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Kelly")))
            ],
            DataPropertyAxioms = [
                new OWLDataPropertyDomain(
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasAge")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Human")))
            ],
            AssertionAxioms = [
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasAge")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Kelly")),
                    new OWLLiteral(new RDFTypedLiteral("22", RDFModelEnums.RDFDatatypes.XSD_POSITIVEINTEGER))
                )
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxDataPropertyDomainEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLABoxDataPropertyDomainEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLClassAssertion inf
                                          && string.Equals(inf.ClassExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Human")
                                          && string.Equals(inf.IndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Kelly")));
    }

    [TestMethod]
    public async Task ShouldEntailDifferentIndividualsAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")))
            ],
            AssertionAxioms = [
                new OWLDifferentIndividuals([
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))
                ])
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxDifferentIndividualsEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(6, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLABoxDifferentIndividualsEntailment.rulename)));
    }

    [TestMethod]
    public async Task ShouldEntailDisjointClassesWithoutIterationAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Animal"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Vegetal"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Mushroom"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Fungine")))
            ],
            ClassAxioms = [
                new OWLDisjointClasses([
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Animal")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Vegetal"))]),
                new OWLDisjointClasses([
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Animal")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Mushroom"))]),
                new OWLDisjointClasses([
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Vegetal")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Mushroom"))]),
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Mushroom")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Fungine"))
                ])
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.TBoxDisjointClassesEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology, new OWLReasonerOptions { EnableIterativeReasoning=false })).Inferences;

        Assert.HasCount(5, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLTBoxDisjointClassesEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDisjointClasses inf
                                          && string.Equals(inf.ClassExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Vegetal")
                                          && string.Equals(inf.ClassExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Animal")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDisjointClasses inf1
                                          && string.Equals(inf1.ClassExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Mushroom")
                                          && string.Equals(inf1.ClassExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Animal")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDisjointClasses inf2
                                          && string.Equals(inf2.ClassExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Mushroom")
                                          && string.Equals(inf2.ClassExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Vegetal")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDisjointClasses inf3
                                          && string.Equals(inf3.ClassExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Fungine")
                                          && string.Equals(inf3.ClassExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Animal")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDisjointClasses inf4
                                          && string.Equals(inf4.ClassExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Fungine")
                                          && string.Equals(inf4.ClassExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Vegetal")));
    }
    
    [TestMethod]
    public async Task ShouldEntailDisjointClassesWithIterationAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Animal"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Vegetal"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Mushroom"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Fungine")))
            ],
            ClassAxioms = [
                new OWLDisjointClasses([
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Animal")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Vegetal"))]),
                new OWLDisjointClasses([
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Animal")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Mushroom"))]),
                new OWLDisjointClasses([
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Vegetal")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Mushroom"))]),
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Mushroom")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Fungine"))
                ])
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.TBoxDisjointClassesEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(7, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLTBoxDisjointClassesEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDisjointClasses inf
                                          && string.Equals(inf.ClassExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Vegetal")
                                          && string.Equals(inf.ClassExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Animal")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDisjointClasses inf1
                                          && string.Equals(inf1.ClassExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Mushroom")
                                          && string.Equals(inf1.ClassExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Animal")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDisjointClasses inf2
                                          && string.Equals(inf2.ClassExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Mushroom")
                                          && string.Equals(inf2.ClassExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Vegetal")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDisjointClasses inf3
                                          && string.Equals(inf3.ClassExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Fungine")
                                          && string.Equals(inf3.ClassExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Animal")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDisjointClasses inf4
                                          && string.Equals(inf4.ClassExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Fungine")
                                          && string.Equals(inf4.ClassExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Vegetal")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDisjointClasses inf3
                                          && string.Equals(inf3.ClassExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Vegetal")
                                          && string.Equals(inf3.ClassExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Fungine")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDisjointClasses inf4
                                          && string.Equals(inf4.ClassExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Animal")
                                          && string.Equals(inf4.ClassExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Fungine")));
    }

    [TestMethod]
    public async Task ShouldEntailDisjointDataPropertiesAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasName"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasAge")))
            ],
            DataPropertyAxioms = [
                new OWLDisjointDataProperties([
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasAge")),
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasName"))])
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.TBoxDisjointDataPropertiesEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLTBoxDisjointDataPropertiesEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDisjointDataProperties inf
                                          && string.Equals(inf.DataProperties[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasName")
                                          && string.Equals(inf.DataProperties[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasAge")));
    }

    [TestMethod]
    public async Task ShouldEntailDisjointObjectPropertiesAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/avoids"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFriend")))
            ],
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFriend")),
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                new OWLDisjointObjectProperties([
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/avoids"))])
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.TBoxDisjointObjectPropertiesEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLTBoxDisjointObjectPropertiesEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDisjointObjectProperties inf
                                          && string.Equals(inf.ObjectPropertyExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/avoids")
                                          && string.Equals(inf.ObjectPropertyExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/knows")));
    }

    [TestMethod]
    public async Task ShouldEntailEquivalentClassesAsync()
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
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.TBoxEquivalentClassesEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(4, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLTBoxEquivalentClassesEntailment.rulename)));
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
    public async Task ShouldEntailEquivalentDataPropertiesAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/isOld"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/wasBornNYearsAgo"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasAge"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jessie")))
            ],
            DataPropertyAxioms = [
                new OWLEquivalentDataProperties([
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasAge")),
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/wasBornNYearsAgo"))]),
                new OWLEquivalentDataProperties([
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/wasBornNYearsAgo")),
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/isOld"))])
            ],
            AssertionAxioms = [
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasAge")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jessie")),
                    new OWLLiteral(new RDFTypedLiteral("26", RDFModelEnums.RDFDatatypes.XSD_INTEGER)))
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.TBoxEquivalentDataPropertiesEntailment, OWLEnums.OWLReasonerRules.ABoxEquivalentDataPropertiesEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(6, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLTBoxEquivalentDataPropertiesEntailment.rulename) || string.Equals(inf.RuleName, OWLABoxEquivalentDataPropertiesEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLEquivalentDataProperties inf
                                          && string.Equals(inf.DataProperties[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/isOld")
                                          && string.Equals(inf.DataProperties[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/wasBornNYearsAgo")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLEquivalentDataProperties inf1
                                          && string.Equals(inf1.DataProperties[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/isOld")
                                          && string.Equals(inf1.DataProperties[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasAge")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLEquivalentDataProperties inf2
                                          && string.Equals(inf2.DataProperties[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/wasBornNYearsAgo")
                                          && string.Equals(inf2.DataProperties[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasAge")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLEquivalentDataProperties inf3
                                          && string.Equals(inf3.DataProperties[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasAge")
                                          && string.Equals(inf3.DataProperties[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/isOld")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDataPropertyAssertion inf4
                                          && string.Equals(inf4.DataProperty.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/wasBornNYearsAgo")
                                          && string.Equals(inf4.IndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Jessie")
                                          && string.Equals(inf4.Literal.GetLiteral().ToString(), "26^^http://www.w3.org/2001/XMLSchema#integer")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDataPropertyAssertion inf5
                                          && string.Equals(inf5.DataProperty.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/isOld")
                                          && string.Equals(inf5.IndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Jessie")
                                          && string.Equals(inf5.Literal.GetLiteral().ToString(), "26^^http://www.w3.org/2001/XMLSchema#integer")));
    }

    [TestMethod]
    public async Task ShouldEntailEquivalentObjectPropertiesAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/helps"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/takesCareOf"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/supports"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jessie"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Olly")))
            ],
            ObjectPropertyAxioms = [
                new OWLEquivalentObjectProperties([
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/helps")),
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/takesCareOf"))]),
                new OWLEquivalentObjectProperties([
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/takesCareOf")),
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/supports"))])
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/helps")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jessie")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Olly")))
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.TBoxEquivalentObjectPropertiesEntailment, OWLEnums.OWLReasonerRules.ABoxEquivalentObjectPropertiesEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(6, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLTBoxEquivalentObjectPropertiesEntailment.rulename) || string.Equals(inf.RuleName, OWLABoxEquivalentObjectPropertiesEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLEquivalentObjectProperties inf
                                          && string.Equals(inf.ObjectPropertyExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/helps")
                                          && string.Equals(inf.ObjectPropertyExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/supports")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf1
                                          && string.Equals(inf1.ObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/takesCareOf")
                                          && string.Equals(inf1.SourceIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Jessie")
                                          && string.Equals(inf1.TargetIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Olly")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf2
                                          && string.Equals(inf2.ObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/supports")
                                          && string.Equals(inf2.SourceIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Jessie")
                                          && string.Equals(inf2.TargetIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Olly")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLEquivalentObjectProperties inf3
                                          && string.Equals(inf3.ObjectPropertyExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/takesCareOf")
                                          && string.Equals(inf3.ObjectPropertyExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/helps")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLEquivalentObjectProperties inf4
                                          && string.Equals(inf4.ObjectPropertyExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/supports")
                                          && string.Equals(inf4.ObjectPropertyExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/takesCareOf")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLEquivalentObjectProperties inf5
                                          && string.Equals(inf5.ObjectPropertyExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/supports")
                                          && string.Equals(inf5.ObjectPropertyExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/helps")));
    }

    [TestMethod]
    public async Task ShouldEntailFunctionalObjectPropertyAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")))
            ],
            ObjectPropertyAxioms = [
                new OWLFunctionalObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")))
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxFunctionalObjectPropertyEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLABoxFunctionalObjectPropertyEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLSameIndividual inf
                                          && string.Equals(inf.IndividualExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/John")
                                          && string.Equals(inf.IndividualExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Stiv")));
    }

    [TestMethod]
    public async Task ShouldEntailHasKeyAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Person"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFiscalCode"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glener"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glen"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Henry")))
            ],
            KeyAxioms = [
                new OWLHasKey(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Person")),
                    [ new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFiscalCode")) ]
                )
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Person")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glen"))
                ),
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Person")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glener"))
                ),
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Person")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Henry"))
                ),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFiscalCode")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glen")),
                    new OWLLiteral(new RDFPlainLiteral("GLN1"))
                ),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFiscalCode")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Henry")),
                    new OWLLiteral(new RDFPlainLiteral("HNR1"))
                ),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFiscalCode")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Glener")),
                    new OWLLiteral(new RDFPlainLiteral("GLN1"))
                )
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxHasKeyEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLABoxHasKeyEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLSameIndividual inf
                                          && string.Equals(inf.IndividualExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Glen")
                                          && string.Equals(inf.IndividualExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Glener")));
    }

    [TestMethod]
    public async Task ShouldEntailHasSelfAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://frede.gat/stuff#ClassSelf"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://frede.gat/stuff#propHas"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemAny")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLClass(new RDFResource("http://frede.gat/stuff#ClassSelf")),
                    new OWLObjectHasSelf(new OWLObjectProperty(new RDFResource("http://frede.gat/stuff#propHas"))))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("http://frede.gat/stuff#ClassSelf")),
                    new OWLNamedIndividual(new RDFResource("http://frede.gat/stuff#ItemAny")))
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxHasSelfEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        //ABoxHasSelfEntailment now merges both the forward (SubClassOf-driven) and reverse (reflexive-assertion-driven)
        //ObjectHasSelf branches into a single rule: the forward branch produces the ObjectPropertyAssertion in the first
        //iteration, which iterative reasoning then feeds back into the ontology, letting the reverse branch classify it
        //as ObjectHasSelf in the second iteration
        Assert.HasCount(2, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLABoxHasSelfEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf
                                          && string.Equals(inf.ObjectPropertyExpression.GetIRI().ToString(), "http://frede.gat/stuff#propHas")
                                          && string.Equals(inf.SourceIndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemAny")
                                          && string.Equals(inf.TargetIndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemAny")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLClassAssertion clsAsn
                                          && clsAsn.ClassExpression is OWLObjectHasSelf ohs
                                          && string.Equals(ohs.ObjectPropertyExpression.GetIRI().ToString(), "http://frede.gat/stuff#propHas")
                                          && string.Equals(clsAsn.IndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemAny")));
    }

    [TestMethod]
    public async Task ShouldEntailHasValueAsync()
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
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxHasValueEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLABoxHasValueEntailment.rulename)));
        //Forward (cls-hv1): ClassAssertion(C, I) ^ SubClassOf(C, DataHasValue(DP,44)) -> DataPropertyAssertion(DP, I, 44)
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDataPropertyAssertion inf
                                          && string.Equals(inf.DataProperty.GetIRI().ToString(), "http://frede.gat/stuff#propData")
                                          && string.Equals(inf.IndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemDefinedByClassRestrictions")
                                          && string.Equals(inf.Literal.GetLiteral().ToString(), "44^^http://www.w3.org/2001/XMLSchema#integer")));
        //Reverse (cls-hv2): in the next iteration DataPropertyAssertion(DP,I,44) triggers ClassAssertion(DataHasValue(DP,44), I)
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLClassAssertion inf
                                          && inf.ClassExpression is OWLDataHasValue dhv
                                          && string.Equals(dhv.DataProperty.GetIRI().ToString(), "http://frede.gat/stuff#propData")
                                          && string.Equals(dhv.Literal.GetLiteral().ToString(), "44^^http://www.w3.org/2001/XMLSchema#integer")
                                          && string.Equals(inf.IndividualExpression.GetIRI().ToString(), "http://frede.gat/stuff#ItemDefinedByClassRestrictions")));
    }

    [TestMethod]
    public async Task ShouldEntailInverseFunctionalObjectPropertyAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")))
            ],
            ObjectPropertyAxioms = [
                new OWLInverseFunctionalObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")))
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxInverseFunctionalObjectPropertyEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLABoxInverseFunctionalObjectPropertyEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLSameIndividual inf
                                          && string.Equals(inf.IndividualExpressions[0].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Mark")
                                          && string.Equals(inf.IndividualExpressions[1].GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Stiv")));
    }

    [TestMethod]
    public async Task ShouldEntailInverseObjectPropertiesAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/isKnownBy"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")))
            ],
            ObjectPropertyAxioms = [
                new OWLInverseObjectProperties(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/isKnownBy")))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")))
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxInverseObjectPropertiesEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(2, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLABoxInverseObjectPropertiesEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf
                                          && string.Equals(inf.ObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/isKnownBy")
                                          && string.Equals(inf.SourceIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/John")
                                          && string.Equals(inf.TargetIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Mark")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf1
                                          && string.Equals(inf1.ObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/isKnownBy")
                                          && string.Equals(inf1.SourceIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Stiv")
                                          && string.Equals(inf1.TargetIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/John")));
    }

    [TestMethod]
    public async Task ShouldEntailObjectPropertyChainAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Aebe"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jish"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Henry"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Fritz")))
            ],
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(
                    new OWLObjectPropertyChain([
                        new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFather")),
                        new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasBrother")) ]),
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasUncle")))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFather")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Aebe")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jish"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasBrother")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jish")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFather")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jish")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Henry"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasBrother")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Henry")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Fritz")))
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxObjectPropertyChainEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(2, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLABoxObjectPropertyChainEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf
                                          && string.Equals(inf.ObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasUncle")
                                          && string.Equals(inf.SourceIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Aebe")
                                          && string.Equals(inf.TargetIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/John")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf1
                                          && string.Equals(inf1.ObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasUncle")
                                          && string.Equals(inf1.SourceIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Jish")
                                          && string.Equals(inf1.TargetIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Fritz")));
    }

    [TestMethod]
    public async Task ShouldReachFixpointBeyondDefaultCapWhenForcingRLConvergenceAsync()
    {
        //Four cascading property chains: each one needs the assertion entailed by the previous one, so the last link needs five ABox iterations.
        //The declared class makes the TBox phase entail SubClassOf(ex:Person,owl:Thing), which the RL grammar would reject as an axiom
        OWLObjectProperty step = new OWLObjectProperty(new RDFResource("ex:step"));
        OWLObjectProperty reach1 = new OWLObjectProperty(new RDFResource("ex:reach1"));
        OWLObjectProperty reach2 = new OWLObjectProperty(new RDFResource("ex:reach2"));
        OWLObjectProperty reach3 = new OWLObjectProperty(new RDFResource("ex:reach3"));
        OWLObjectProperty reach4 = new OWLObjectProperty(new RDFResource("ex:reach4"));
        OWLObjectProperty reach5 = new OWLObjectProperty(new RDFResource("ex:reach5"));
        OWLNamedIndividual[] stops = Enumerable.Range(0, 6).Select(i => new OWLNamedIndividual(new RDFResource($"ex:stop{i}"))).ToArray();
        OWLOntology BuildOntology() => new OWLOntology
        {
            DeclarationAxioms = [ new OWLDeclaration(new OWLClass(new RDFResource("ex:Person"))) ],
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(new OWLObjectPropertyChain([reach1, step]), reach2),
                new OWLSubObjectPropertyOf(new OWLObjectPropertyChain([reach2, step]), reach3),
                new OWLSubObjectPropertyOf(new OWLObjectPropertyChain([reach3, step]), reach4),
                new OWLSubObjectPropertyOf(new OWLObjectPropertyChain([reach4, step]), reach5)
            ],
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Person")), stops[0]),
                new OWLObjectPropertyAssertion(reach1, stops[0], stops[1]),
                new OWLObjectPropertyAssertion(step, stops[1], stops[2]),
                new OWLObjectPropertyAssertion(step, stops[2], stops[3]),
                new OWLObjectPropertyAssertion(step, stops[3], stops[4]),
                new OWLObjectPropertyAssertion(step, stops[4], stops[5])
            ]
        };
        bool HasLastLink(OWLReasonerReport report) => report.Inferences.Any(inf => inf.Axiom is OWLObjectPropertyAssertion asn
                                                                                  && asn.ObjectPropertyExpression.GetIRI().Equals(reach5.GetIRI())
                                                                                  && asn.SourceIndividualExpression.GetIRI().Equals(stops[0].GetIRI())
                                                                                  && asn.TargetIndividualExpression.GetIRI().Equals(stops[5].GetIRI()));

        //The ontology is written in OWL2 RL, so forcing RL convergence lifts the cap: the reasoner reaches the last link and the fixpoint
        OWLOntology forcedOntology = BuildOntology();
        Assert.IsTrue((await forcedOntology.CheckProfileAsync(OWLEnums.OWLProfiles.RL)).IsCompliant);
        OWLReasonerReport forcedReport = await OWLReasoner.Default.ApplyToOntologyAsync(forcedOntology, new OWLReasonerOptions { ForceRLFixpointConvergence = true });
        Assert.IsTrue(forcedReport.ReachedFixpoint);
        Assert.IsTrue(HasLastLink(forcedReport));

        //Without forcing, the default cap of 3 iterations stops before the last link
        OWLReasonerReport cappedReport = await OWLReasoner.Default.ApplyToOntologyAsync(BuildOntology());
        Assert.IsFalse(cappedReport.ReachedFixpoint);
        Assert.IsFalse(HasLastLink(cappedReport));
    }

    [TestMethod]
    public async Task ShouldMergeEveryInferenceIntoOntologyWhenABoxPhaseStopsAtIterationCapAsync()
    {
        //Cascading property chains: each one needs the assertion entailed by the previous one, so a cap of 1 iteration stops the ABox phase with inferences still to come
        OWLObjectProperty step = new OWLObjectProperty(new RDFResource("ex:step"));
        OWLObjectProperty reach1 = new OWLObjectProperty(new RDFResource("ex:reach1"));
        OWLObjectProperty reach2 = new OWLObjectProperty(new RDFResource("ex:reach2"));
        OWLObjectProperty reach3 = new OWLObjectProperty(new RDFResource("ex:reach3"));
        OWLNamedIndividual[] stops = Enumerable.Range(0, 4).Select(i => new OWLNamedIndividual(new RDFResource($"ex:stop{i}"))).ToArray();
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(new OWLObjectPropertyChain([reach1, step]), reach2),
                new OWLSubObjectPropertyOf(new OWLObjectPropertyChain([reach2, step]), reach3)
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(reach1, stops[0], stops[1]),
                new OWLObjectPropertyAssertion(step, stops[1], stops[2]),
                new OWLObjectPropertyAssertion(step, stops[2], stops[3])
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [ OWLEnums.OWLReasonerRules.ABoxObjectPropertyChainEntailment ] };

        OWLReasonerReport report = await reasoner.ApplyToOntologyAsync(ontology, new OWLReasonerOptions { MaxAllowedIterations = 1 });

        Assert.AreEqual(1u, report.IterationsPerformed);
        Assert.IsFalse(report.ReachedFixpoint);
        Assert.IsNotEmpty(report.Inferences);
        Assert.IsTrue(report.Inferences.TrueForAll(inf => IsMergedIntoOntology(ontology, inf)));
    }

    [TestMethod]
    public async Task ShouldMergeEveryInferenceIntoOntologyWithoutIterativeReasoningAsync()
    {
        OWLOntology ontology = BuildTBoxThenABoxDomainPropagationOntology();
        OWLReasoner reasoner = new OWLReasoner { Rules = [
            OWLEnums.OWLReasonerRules.TBoxPropertyDomainEntailment,
            OWLEnums.OWLReasonerRules.ABoxObjectPropertyDomainEntailment ] };

        OWLReasonerReport report = await reasoner.ApplyToOntologyAsync(ontology, new OWLReasonerOptions { EnableIterativeReasoning = false });

        //One TBox-tier inference and one ABox-tier inference: neither is followed by a further round
        Assert.AreEqual(1u, report.TBoxClosureRounds);
        Assert.AreEqual(1u, report.IterationsPerformed);
        Assert.IsNotEmpty(report.Inferences.OfType<OWLInference>().Where(inf => inf.Axiom is OWLObjectPropertyDomain).ToList());
        Assert.IsNotEmpty(report.Inferences.Where(inf => inf.Axiom is OWLClassAssertion).ToList());
        Assert.IsTrue(report.Inferences.TrueForAll(inf => IsMergedIntoOntology(ontology, inf)));
    }

    [TestMethod]
    public async Task ShouldEntailObjectPropertyChainWithDefaultReasonerAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFather"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasBrother"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasUncle"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Aebe"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jish"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")))
            ],
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(
                    new OWLObjectPropertyChain([
                        new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFather")),
                        new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasBrother")) ]),
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasUncle")))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFather")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Aebe")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jish"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasBrother")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jish")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")))
            ]
        };
        //Every rule runs next to the chain: the sub property rules must not stumble on an axiom with no single sub property
        List<OWLInference> inferences = (await OWLReasoner.Default.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.IsTrue(inferences.Any(i => string.Equals(i.RuleName, OWLABoxObjectPropertyChainEntailment.rulename)
                                          && i.Axiom is OWLObjectPropertyAssertion inf
                                          && string.Equals(inf.ObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasUncle")
                                          && string.Equals(inf.SourceIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Aebe")
                                          && string.Equals(inf.TargetIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/John")));
    }

    [TestMethod]
    public async Task ShouldEntailObjectPropertyDomainAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Human"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Kelly"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Janine")))
            ],
            ObjectPropertyAxioms = [
                new OWLObjectPropertyDomain(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Human")))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Kelly")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Janine"))
                )
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxObjectPropertyDomainEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLABoxObjectPropertyDomainEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLClassAssertion inf
                                          && string.Equals(inf.ClassExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Human")
                                          && string.Equals(inf.IndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Kelly")));
    }

    [TestMethod]
    public async Task ShouldEntailObjectPropertyRangeAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Human"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Kelly"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Janine")))
            ],
            ObjectPropertyAxioms = [
                new OWLObjectPropertyRange(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Human")))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Kelly")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Janine"))
                )
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxObjectPropertyRangeEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLABoxObjectPropertyRangeEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLClassAssertion inf
                                          && string.Equals(inf.ClassExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Human")
                                          && string.Equals(inf.IndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Janine")));
    }

    [TestMethod]
    public async Task ShouldEntailObjectRestrictionAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Human"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Parent"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasChild"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Parent")),
                    new OWLObjectSomeValuesFrom(
                        new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasChild")),
                        new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Human"))))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Human")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasChild")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")))
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxObjectSomeValuesFromEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLABoxObjectSomeValuesFromEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLClassAssertion inf
                                           && inf.ClassExpression is OWLObjectSomeValuesFrom svf
                                           && string.Equals(svf.ObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasChild")
                                           && string.Equals(svf.ClassExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Human")
                                           && string.Equals(inf.IndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Mark")));
    }

    [TestMethod]
    public async Task ShouldEntailReflexiveObjectPropertyAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")))
            ],
            ObjectPropertyAxioms = [
                new OWLReflexiveObjectProperty(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")))
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxReflexiveObjectPropertyEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(3, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLABoxReflexiveObjectPropertyEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf
                                          && string.Equals(inf.ObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/knows")
                                          && string.Equals(inf.SourceIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Mark")
                                          && string.Equals(inf.TargetIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Mark")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf1
                                          && string.Equals(inf1.ObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/knows")
                                          && string.Equals(inf1.SourceIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/John")
                                          && string.Equals(inf1.TargetIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/John")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf2
                                          && string.Equals(inf2.ObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/knows")
                                          && string.Equals(inf2.SourceIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Stiv")
                                          && string.Equals(inf2.TargetIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Stiv")));
    }

    [TestMethod]
    public async Task ShouldEntailSameIndividualAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Marco"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")))
            ],
            AssertionAxioms = [
                new OWLSameIndividual([
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Marco"))
                ]),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")))
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxSameIndividualEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(2, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLABoxSameIndividualEntailment.rulename)));
        Assert.IsTrue(inferences.Any(inf => inf.Axiom is OWLSameIndividual));
        Assert.IsTrue(inferences.Any(inf => inf.Axiom is OWLObjectPropertyAssertion opAsn
                                            && string.Equals(opAsn.ObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/knows")
                                            && string.Equals(opAsn.SourceIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Marco")
                                            && string.Equals(opAsn.TargetIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/John")));
    }

    [TestMethod]
    public async Task ShouldEntailSubClassOfAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Animal"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Mammal"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Mammifero"))),
                new OWLDeclaration(new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Human")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Human")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Mammal"))),
                new OWLSubClassOf(
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Mammal")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Animal"))),
                new OWLEquivalentClasses([
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Mammal")),
                    new OWLClass(new RDFResource("http://xmlns.com/foaf/0.1/Mammifero"))
                ])
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.TBoxSubClassOfEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(3, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLTBoxSubClassOfEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLSubClassOf inf
                                          && string.Equals(inf.SubClassExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Mammifero")
                                          && string.Equals(inf.SuperClassExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Animal")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLSubClassOf inf1
                                          && string.Equals(inf1.SubClassExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Human")
                                          && string.Equals(inf1.SuperClassExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Animal")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLSubClassOf inf2
                                          && string.Equals(inf2.SubClassExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Human")
                                          && string.Equals(inf2.SuperClassExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Mammifero")));
    }

    [TestMethod]
    public async Task ShouldEntailSubDataPropertyOfAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasCharacteristic"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasTimeCharacteristic"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasTemporalCharacteristic"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasAge"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jessie")))
            ],
            DataPropertyAxioms = [
                new OWLSubDataPropertyOf(
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasTimeCharacteristic")),
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasCharacteristic"))),
                new OWLSubDataPropertyOf(
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasAge")),
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasTimeCharacteristic"))),
                new OWLEquivalentDataProperties([
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasTemporalCharacteristic")),
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasTimeCharacteristic"))])
            ],
            AssertionAxioms = [
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasAge")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jessie")),
                    new OWLLiteral(new RDFTypedLiteral("26", RDFModelEnums.RDFDatatypes.XSD_INTEGER)))
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.TBoxSubDataPropertyOfEntailment, OWLEnums.OWLReasonerRules.ABoxSubDataPropertyOfEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(6, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLTBoxSubDataPropertyOfEntailment.rulename) || string.Equals(inf.RuleName, OWLABoxSubDataPropertyOfEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLSubDataPropertyOf inf
                                          && string.Equals(inf.SubDataProperty.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasTemporalCharacteristic")
                                          && string.Equals(inf.SuperDataProperty.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasCharacteristic")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLSubDataPropertyOf inf1
                                          && string.Equals(inf1.SubDataProperty.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasAge")
                                          && string.Equals(inf1.SuperDataProperty.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasCharacteristic")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLSubDataPropertyOf inf2
                                          && string.Equals(inf2.SubDataProperty.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasAge")
                                          && string.Equals(inf2.SuperDataProperty.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasTemporalCharacteristic")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDataPropertyAssertion inf3
                                          && string.Equals(inf3.DataProperty.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasTimeCharacteristic")
                                          && string.Equals(inf3.IndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Jessie")
                                          && string.Equals(inf3.Literal.GetLiteral().ToString(), "26^^http://www.w3.org/2001/XMLSchema#integer")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDataPropertyAssertion inf4
                                          && string.Equals(inf4.DataProperty.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasCharacteristic")
                                          && string.Equals(inf4.IndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Jessie")
                                          && string.Equals(inf4.Literal.GetLiteral().ToString(), "26^^http://www.w3.org/2001/XMLSchema#integer")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLDataPropertyAssertion inf5
                                          && string.Equals(inf5.DataProperty.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasTemporalCharacteristic")
                                          && string.Equals(inf5.IndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Jessie")
                                          && string.Equals(inf5.Literal.GetLiteral().ToString(), "26^^http://www.w3.org/2001/XMLSchema#integer")));
    }

    [TestMethod]
    public async Task ShouldEntailSubObjectPropertyOfAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFriend"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasBestFriend"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasTopFriend"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jessie"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Olly")))
            ],
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFriend")),
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                new OWLSubObjectPropertyOf(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasBestFriend")),
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasFriend"))),
                new OWLEquivalentObjectProperties([
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasBestFriend")),
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasTopFriend"))])
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/hasBestFriend")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Jessie")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Olly")))
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.TBoxSubObjectPropertyOfEntailment, OWLEnums.OWLReasonerRules.ABoxSubObjectPropertyOfEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(5, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLTBoxSubObjectPropertyOfEntailment.rulename) || string.Equals(inf.RuleName, OWLABoxSubObjectPropertyOfEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLSubObjectPropertyOf inf
                                          && string.Equals(inf.SubObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasBestFriend")
                                          && string.Equals(inf.SuperObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/knows")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf1
                                          && string.Equals(inf1.ObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasFriend")
                                          && string.Equals(inf1.SourceIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Jessie")
                                          && string.Equals(inf1.TargetIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Olly")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf2
                                          && string.Equals(inf2.ObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/knows")
                                          && string.Equals(inf2.SourceIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Jessie")
                                          && string.Equals(inf2.TargetIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Olly")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLSubObjectPropertyOf inf3
                                          && string.Equals(inf3.SubObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasTopFriend")
                                          && string.Equals(inf3.SuperObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasFriend")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLSubObjectPropertyOf inf4
                                          && string.Equals(inf4.SubObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/hasTopFriend")
                                          && string.Equals(inf4.SuperObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/knows")));
    }

    [TestMethod]
    public async Task ShouldEntailSymmetricObjectPropertiesAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")))
            ],
            ObjectPropertyAxioms = [
                new OWLSymmetricObjectProperty(new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Mark")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("http://xmlns.com/foaf/0.1/knows")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/John")),
                    new OWLNamedIndividual(new RDFResource("http://xmlns.com/foaf/0.1/Stiv")))
            ]
        };
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxSymmetricObjectPropertyEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(2, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLABoxSymmetricObjectPropertyEntailment.rulename)));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf
                                          && string.Equals(inf.ObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/knows")
                                          && string.Equals(inf.SourceIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/John")
                                          && string.Equals(inf.TargetIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Mark")));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion inf1
                                          && string.Equals(inf1.ObjectPropertyExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/knows")
                                          && string.Equals(inf1.SourceIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/Stiv")
                                          && string.Equals(inf1.TargetIndividualExpression.GetIRI().ToString(), "http://xmlns.com/foaf/0.1/John")));
    }

    [TestMethod]
    public async Task ShouldEntailTransitiveObjectPropertiesAsync()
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
        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxTransitiveObjectPropertyEntailment] };
        List<OWLInference> inferences = (await reasoner.ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(6, inferences);
        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference));
        Assert.IsTrue(inferences.TrueForAll(inf => string.Equals(inf.RuleName, OWLABoxTransitiveObjectPropertyEntailment.rulename)));
    }

    [TestMethod]
    public async Task ShouldEntailOntologyRulesAsync()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
                new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.AGENT)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLClass(RDFVocabulary.FOAF.PERSON),
                    new OWLNamedIndividual(new RDFResource("ex:Mark")))
            ],
            Rules = [
                new SWRLRule(
                    new RDFPlainLiteral("SWRL1"),
                    new RDFPlainLiteral("This is a test SWRL rule"),
                    new SWRLAntecedent
                    {
                        Atoms = [
                            new SWRLClassAtom(
                                new OWLClass(RDFVocabulary.FOAF.PERSON),
                                new SWRLVariableArgument(new RDFVariable("?P")))
                        ]
                    },
                    new SWRLConsequent
                    {
                        Atoms = [
                            new SWRLClassAtom(
                                new OWLClass(RDFVocabulary.FOAF.AGENT),
                                new SWRLVariableArgument(new RDFVariable("?P")))
                        ]
                    })
            ]
        };
        List<OWLInference> inferences = (await new OWLReasoner().ApplyToOntologyAsync(ontology)).Inferences;

        Assert.IsNotNull(inferences);
        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences[0].Axiom is OWLClassAssertion clsAsnInf
                      && clsAsnInf.ClassExpression.GetIRI().Equals(RDFVocabulary.FOAF.AGENT)
                      && clsAsnInf.IndividualExpression.GetIRI().Equals(new RDFResource("ex:Mark")));
    }

    [TestMethod]
    public async Task ShouldEntailOntologyRulesHavingCustomRegisteredBuiltInsAsync()
    {
        SWRLBuiltIn builtIn = new SWRLBuiltIn(
            Evaluator,
            new RDFResource("http://www.w3.org/2003/11/swrl#exampleRegistered"),
            new SWRLVariableArgument(new RDFVariable("?VAR")),
            new SWRLIndividualArgument(new RDFResource("http://test.org/")),
            new SWRLLiteralArgument(new RDFPlainLiteral("lit")));
        SWRLBuiltIn builtInExec = new SWRLBuiltIn(
            Evaluator,
            new RDFResource("http://www.w3.org/2003/11/swrl#exampleRegistered"),
            new SWRLVariableArgument(new RDFVariable("?P")));
        SWRLBuiltInRegister.AddBuiltIn(builtIn);

        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
                new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.AGENT)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Stiv")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    new OWLClass(RDFVocabulary.FOAF.PERSON),
                    new OWLNamedIndividual(new RDFResource("ex:Mark"))),
                new OWLClassAssertion(
                    new OWLClass(RDFVocabulary.FOAF.PERSON),
                    new OWLNamedIndividual(new RDFResource("ex:Stiv")))
            ],
            Rules = [
                new SWRLRule(
                    new RDFPlainLiteral("SWRL1"),
                    new RDFPlainLiteral("This is a test SWRL rule"),
                    new SWRLAntecedent
                    {
                        Atoms = [
                            new SWRLClassAtom(
                                new OWLClass(RDFVocabulary.FOAF.PERSON),
                                new SWRLVariableArgument(new RDFVariable("?P")))
                        ],
                        BuiltIns = [ builtInExec ]
                    },
                    new SWRLConsequent
                    {
                        Atoms = [
                            new SWRLClassAtom(
                                new OWLClass(RDFVocabulary.FOAF.AGENT),
                                new SWRLVariableArgument(new RDFVariable("?P")))
                        ]
                    })
            ]
        };
        List<OWLInference> inferences = (await new OWLReasoner().ApplyToOntologyAsync(ontology)).Inferences;

        Assert.IsNotNull(inferences);
        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences[0].Axiom is OWLClassAssertion clsAsnInf
                      && clsAsnInf.ClassExpression.GetIRI().Equals(RDFVocabulary.FOAF.AGENT)
                      && clsAsnInf.IndividualExpression.GetIRI().Equals(new RDFResource("ex:Mark")));
        return;

        bool Evaluator(DataRow datarow) => string.Equals(datarow["?P"].ToString(), "ex:Mark");
    }

    // ── Complex SWRL end-to-end tests ────────────────────────────────────────

    [TestMethod]
    public async Task ShouldEntailAdultClassificationViaSWRLRuleAsync()
    {
        // Rule: Person(?p) ∧ hasAge(?p,?age) ∧ greaterThanOrEqual(?age,18) → Adult(?p)
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Person"))),
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Adult"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:hasAge"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Alice"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Bob")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Person")), new OWLNamedIndividual(new RDFResource("ex:Alice"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Person")), new OWLNamedIndividual(new RDFResource("ex:Bob"))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasAge")), new OWLNamedIndividual(new RDFResource("ex:Alice")), new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasAge")), new OWLNamedIndividual(new RDFResource("ex:Bob")),   new OWLLiteral(new RDFTypedLiteral("15", RDFModelEnums.RDFDatatypes.XSD_INTEGER)))
            ],
            Rules = [
                new SWRLRule(new RDFPlainLiteral("AgeRule"), new RDFPlainLiteral("Adults are at least 18"),
                    new SWRLAntecedent
                    {
                        Atoms = [
                            new SWRLClassAtom(new OWLClass(new RDFResource("ex:Person")), new SWRLVariableArgument(new RDFVariable("?p"))),
                            new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:hasAge")), new SWRLVariableArgument(new RDFVariable("?p")), new SWRLVariableArgument(new RDFVariable("?age")))
                        ],
                        BuiltIns = [
                            SWRLBuiltIn.GreaterThanOrEqual(new SWRLVariableArgument(new RDFVariable("?age")), new SWRLLiteralArgument(new RDFTypedLiteral("18", RDFModelEnums.RDFDatatypes.XSD_INTEGER)))
                        ]
                    },
                    new SWRLConsequent
                    {
                        Atoms = [ new SWRLClassAtom(new OWLClass(new RDFResource("ex:Adult")), new SWRLVariableArgument(new RDFVariable("?p"))) ]
                    })
            ]
        };
        List<OWLInference> inferences = (await new OWLReasoner().ApplyToOntologyAsync(ontology)).Inferences;

        Assert.IsNotNull(inferences);
        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences[0].Axiom is OWLClassAssertion ca
                      && ca.ClassExpression.GetIRI().Equals(new RDFResource("ex:Adult"))
                      && ca.IndividualExpression.GetIRI().Equals(new RDFResource("ex:Alice")));
    }

    [TestMethod]
    public async Task ShouldEntailPremiumProductClassificationViaSWRLRuleAsync()
    {
        // Rule: Product(?p) ∧ hasCode(?p,?code) ∧ startsWith(?code,"PRE-") → PremiumProduct(?p)
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Product"))),
                new OWLDeclaration(new OWLClass(new RDFResource("ex:PremiumProduct"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:hasCode"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:LuxuryWatch"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:BasicPen")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Product")), new OWLNamedIndividual(new RDFResource("ex:LuxuryWatch"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Product")), new OWLNamedIndividual(new RDFResource("ex:BasicPen"))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasCode")), new OWLNamedIndividual(new RDFResource("ex:LuxuryWatch")), new OWLLiteral(new RDFPlainLiteral("PRE-001"))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasCode")), new OWLNamedIndividual(new RDFResource("ex:BasicPen")),    new OWLLiteral(new RDFPlainLiteral("STD-042")))
            ],
            Rules = [
                new SWRLRule(new RDFPlainLiteral("PremiumRule"), new RDFPlainLiteral("Products with PRE- code are premium"),
                    new SWRLAntecedent
                    {
                        Atoms = [
                            new SWRLClassAtom(new OWLClass(new RDFResource("ex:Product")), new SWRLVariableArgument(new RDFVariable("?p"))),
                            new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:hasCode")), new SWRLVariableArgument(new RDFVariable("?p")), new SWRLVariableArgument(new RDFVariable("?code")))
                        ],
                        BuiltIns = [
                            SWRLBuiltIn.StartsWith(new SWRLVariableArgument(new RDFVariable("?code")), new SWRLLiteralArgument(new RDFPlainLiteral("PRE-")))
                        ]
                    },
                    new SWRLConsequent
                    {
                        Atoms = [ new SWRLClassAtom(new OWLClass(new RDFResource("ex:PremiumProduct")), new SWRLVariableArgument(new RDFVariable("?p"))) ]
                    })
            ]
        };
        List<OWLInference> inferences = (await new OWLReasoner().ApplyToOntologyAsync(ontology)).Inferences;

        Assert.IsNotNull(inferences);
        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences[0].Axiom is OWLClassAssertion ca
                      && ca.ClassExpression.GetIRI().Equals(new RDFResource("ex:PremiumProduct"))
                      && ca.IndividualExpression.GetIRI().Equals(new RDFResource("ex:LuxuryWatch")));
    }

    [TestMethod]
    public async Task ShouldEntailIsOlderThanRelationViaSWRLRuleAsync()
    {
        // Rule: Person(?p) ∧ Person(?q) ∧ hasAge(?p,?ap) ∧ hasAge(?q,?aq) ∧ greaterThan(?ap,?aq) → isOlderThan(?p,?q)
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Person"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:isOlderThan"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:hasAge"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Alice"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Bob"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Carol")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Person")), new OWLNamedIndividual(new RDFResource("ex:Alice"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Person")), new OWLNamedIndividual(new RDFResource("ex:Bob"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Person")), new OWLNamedIndividual(new RDFResource("ex:Carol"))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasAge")), new OWLNamedIndividual(new RDFResource("ex:Alice")), new OWLLiteral(new RDFTypedLiteral("40", RDFModelEnums.RDFDatatypes.XSD_INTEGER))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasAge")), new OWLNamedIndividual(new RDFResource("ex:Bob")),   new OWLLiteral(new RDFTypedLiteral("30", RDFModelEnums.RDFDatatypes.XSD_INTEGER))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasAge")), new OWLNamedIndividual(new RDFResource("ex:Carol")), new OWLLiteral(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)))
            ],
            Rules = [
                new SWRLRule(new RDFPlainLiteral("OlderThanRule"), new RDFPlainLiteral("Derive age order between persons"),
                    new SWRLAntecedent
                    {
                        Atoms = [
                            new SWRLClassAtom(new OWLClass(new RDFResource("ex:Person")), new SWRLVariableArgument(new RDFVariable("?p"))),
                            new SWRLClassAtom(new OWLClass(new RDFResource("ex:Person")), new SWRLVariableArgument(new RDFVariable("?q"))),
                            new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:hasAge")), new SWRLVariableArgument(new RDFVariable("?p")), new SWRLVariableArgument(new RDFVariable("?ap"))),
                            new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:hasAge")), new SWRLVariableArgument(new RDFVariable("?q")), new SWRLVariableArgument(new RDFVariable("?aq")))
                        ],
                        BuiltIns = [
                            SWRLBuiltIn.GreaterThan(new SWRLVariableArgument(new RDFVariable("?ap")), new SWRLVariableArgument(new RDFVariable("?aq")))
                        ]
                    },
                    new SWRLConsequent
                    {
                        Atoms = [ new SWRLObjectPropertyAtom(new OWLObjectProperty(new RDFResource("ex:isOlderThan")), new SWRLVariableArgument(new RDFVariable("?p")), new SWRLVariableArgument(new RDFVariable("?q"))) ]
                    })
            ]
        };
        List<OWLInference> inferences = (await new OWLReasoner().ApplyToOntologyAsync(ontology)).Inferences;

        Assert.IsNotNull(inferences);
        Assert.HasCount(3, inferences); // Alice>Bob, Alice>Carol, Bob>Carol
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion opa
                                          && opa.ObjectPropertyExpression.GetIRI().Equals(new RDFResource("ex:isOlderThan"))
                                          && opa.SourceIndividualExpression.GetIRI().Equals(new RDFResource("ex:Alice"))
                                          && opa.TargetIndividualExpression.GetIRI().Equals(new RDFResource("ex:Bob"))));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion opa
                                          && opa.ObjectPropertyExpression.GetIRI().Equals(new RDFResource("ex:isOlderThan"))
                                          && opa.SourceIndividualExpression.GetIRI().Equals(new RDFResource("ex:Alice"))
                                          && opa.TargetIndividualExpression.GetIRI().Equals(new RDFResource("ex:Carol"))));
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLObjectPropertyAssertion opa
                                          && opa.ObjectPropertyExpression.GetIRI().Equals(new RDFResource("ex:isOlderThan"))
                                          && opa.SourceIndividualExpression.GetIRI().Equals(new RDFResource("ex:Bob"))
                                          && opa.TargetIndividualExpression.GetIRI().Equals(new RDFResource("ex:Carol"))));
    }

    [TestMethod]
    public async Task ShouldEntailWorkplaceClassificationViaObjectPropertyChainViaSWRLRuleAsync()
    {
        // Rule: Employee(?e) ∧ worksFor(?e,?c) ∧ hasRevenue(?c,?rev) ∧ greaterThan(?rev,1000000) → WorksForLargeCompany(?e)
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Employee"))),
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Company"))),
                new OWLDeclaration(new OWLClass(new RDFResource("ex:WorksForLargeCompany"))),
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:worksFor"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:hasRevenue"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Alice"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Bob"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:BigCorp"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:SmallCo")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Employee")), new OWLNamedIndividual(new RDFResource("ex:Alice"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Employee")), new OWLNamedIndividual(new RDFResource("ex:Bob"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Company")),  new OWLNamedIndividual(new RDFResource("ex:BigCorp"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Company")),  new OWLNamedIndividual(new RDFResource("ex:SmallCo"))),
                new OWLObjectPropertyAssertion(new OWLObjectProperty(new RDFResource("ex:worksFor")), new OWLNamedIndividual(new RDFResource("ex:Alice")), new OWLNamedIndividual(new RDFResource("ex:BigCorp"))),
                new OWLObjectPropertyAssertion(new OWLObjectProperty(new RDFResource("ex:worksFor")), new OWLNamedIndividual(new RDFResource("ex:Bob")),   new OWLNamedIndividual(new RDFResource("ex:SmallCo"))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasRevenue")), new OWLNamedIndividual(new RDFResource("ex:BigCorp")), new OWLLiteral(new RDFTypedLiteral("5000000", RDFModelEnums.RDFDatatypes.XSD_INTEGER))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasRevenue")), new OWLNamedIndividual(new RDFResource("ex:SmallCo")), new OWLLiteral(new RDFTypedLiteral("100000",  RDFModelEnums.RDFDatatypes.XSD_INTEGER)))
            ],
            Rules = [
                new SWRLRule(new RDFPlainLiteral("LargeCompanyRule"), new RDFPlainLiteral("Employees of companies with revenue > 1M"),
                    new SWRLAntecedent
                    {
                        Atoms = [
                            new SWRLClassAtom(new OWLClass(new RDFResource("ex:Employee")), new SWRLVariableArgument(new RDFVariable("?e"))),
                            new SWRLObjectPropertyAtom(new OWLObjectProperty(new RDFResource("ex:worksFor")), new SWRLVariableArgument(new RDFVariable("?e")), new SWRLVariableArgument(new RDFVariable("?c"))),
                            new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:hasRevenue")), new SWRLVariableArgument(new RDFVariable("?c")), new SWRLVariableArgument(new RDFVariable("?rev")))
                        ],
                        BuiltIns = [
                            SWRLBuiltIn.GreaterThan(new SWRLVariableArgument(new RDFVariable("?rev")), new SWRLLiteralArgument(new RDFTypedLiteral("1000000", RDFModelEnums.RDFDatatypes.XSD_INTEGER)))
                        ]
                    },
                    new SWRLConsequent
                    {
                        Atoms = [ new SWRLClassAtom(new OWLClass(new RDFResource("ex:WorksForLargeCompany")), new SWRLVariableArgument(new RDFVariable("?e"))) ]
                    })
            ]
        };
        List<OWLInference> inferences = (await new OWLReasoner().ApplyToOntologyAsync(ontology)).Inferences;

        Assert.IsNotNull(inferences);
        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences[0].Axiom is OWLClassAssertion ca
                      && ca.ClassExpression.GetIRI().Equals(new RDFResource("ex:WorksForLargeCompany"))
                      && ca.IndividualExpression.GetIRI().Equals(new RDFResource("ex:Alice")));
    }

    [TestMethod]
    public async Task ShouldEntailSameIndividualViaCaseInsensitiveNicknameViaSWRLRuleAsync()
    {
        // Rule: Person(?p) ∧ Person(?q) ∧ hasNickname(?p,?n1) ∧ hasNickname(?q,?n2) ∧ stringEqualIgnoreCase(?n1,?n2) → SameIndividual(?p,?q)
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Person"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:hasNickname"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:AliceA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:AliceB"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Bob")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Person")), new OWLNamedIndividual(new RDFResource("ex:AliceA"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Person")), new OWLNamedIndividual(new RDFResource("ex:AliceB"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Person")), new OWLNamedIndividual(new RDFResource("ex:Bob"))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasNickname")), new OWLNamedIndividual(new RDFResource("ex:AliceA")), new OWLLiteral(new RDFPlainLiteral("ali"))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasNickname")), new OWLNamedIndividual(new RDFResource("ex:AliceB")), new OWLLiteral(new RDFPlainLiteral("ALI"))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasNickname")), new OWLNamedIndividual(new RDFResource("ex:Bob")),    new OWLLiteral(new RDFPlainLiteral("bobby")))
            ],
            Rules = [
                new SWRLRule(new RDFPlainLiteral("NicknameRule"), new RDFPlainLiteral("Persons sharing the same nickname (case-insensitive) are the same individual"),
                    new SWRLAntecedent
                    {
                        Atoms = [
                            new SWRLClassAtom(new OWLClass(new RDFResource("ex:Person")), new SWRLVariableArgument(new RDFVariable("?p"))),
                            new SWRLClassAtom(new OWLClass(new RDFResource("ex:Person")), new SWRLVariableArgument(new RDFVariable("?q"))),
                            new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:hasNickname")), new SWRLVariableArgument(new RDFVariable("?p")), new SWRLVariableArgument(new RDFVariable("?n1"))),
                            new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:hasNickname")), new SWRLVariableArgument(new RDFVariable("?q")), new SWRLVariableArgument(new RDFVariable("?n2")))
                        ],
                        BuiltIns = [
                            SWRLBuiltIn.StringEqualIgnoreCase(new SWRLVariableArgument(new RDFVariable("?n1")), new SWRLVariableArgument(new RDFVariable("?n2"))),
                            SWRLBuiltIn.NotEqual(new SWRLVariableArgument(new RDFVariable("?p")), new SWRLVariableArgument(new RDFVariable("?q")))
                        ]
                    },
                    new SWRLConsequent
                    {
                        Atoms = [ new SWRLSameIndividualAtom(new SWRLVariableArgument(new RDFVariable("?p")), new SWRLVariableArgument(new RDFVariable("?q"))) ]
                    })
            ]
        };
        List<OWLInference> inferences = (await new OWLReasoner().ApplyToOntologyAsync(ontology)).Inferences;

        Assert.IsNotNull(inferences);
        Assert.IsTrue(inferences.Count >= 1);
        Assert.IsTrue(inferences.Any(i => i.Axiom is OWLSameIndividual si
                                          && si.IndividualExpressions.Any(ie => ie.GetIRI().Equals(new RDFResource("ex:AliceA")))
                                          && si.IndividualExpressions.Any(ie => ie.GetIRI().Equals(new RDFResource("ex:AliceB")))));
    }

    [TestMethod]
    public async Task ShouldEntailMultiBuiltInClassificationViaSWRLRuleAsync()
    {
        // Rule: Product(?p) ∧ hasCode(?p,?code) ∧ hasPrice(?p,?price)
        //       ∧ startsWith(?code,"PREM") ∧ greaterThan(?price,100) → HighValuePremiumProduct(?p)
        // Uses two independent built-ins acting as AND-filters on the same individual.
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Product"))),
                new OWLDeclaration(new OWLClass(new RDFResource("ex:HighValuePremiumProduct"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:hasCode"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:hasPrice"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:WatchA"))),  // PREM code, price 500 → qualifies
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:WatchB"))),  // PREM code, price  50 → fails price
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:WatchC")))   // STD  code, price 500 → fails code
            ],
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Product")), new OWLNamedIndividual(new RDFResource("ex:WatchA"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Product")), new OWLNamedIndividual(new RDFResource("ex:WatchB"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Product")), new OWLNamedIndividual(new RDFResource("ex:WatchC"))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasCode")),  new OWLNamedIndividual(new RDFResource("ex:WatchA")), new OWLLiteral(new RDFPlainLiteral("PREM-001"))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasCode")),  new OWLNamedIndividual(new RDFResource("ex:WatchB")), new OWLLiteral(new RDFPlainLiteral("PREM-002"))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasCode")),  new OWLNamedIndividual(new RDFResource("ex:WatchC")), new OWLLiteral(new RDFPlainLiteral("STD-099"))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasPrice")), new OWLNamedIndividual(new RDFResource("ex:WatchA")), new OWLLiteral(new RDFTypedLiteral("500", RDFModelEnums.RDFDatatypes.XSD_INTEGER))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasPrice")), new OWLNamedIndividual(new RDFResource("ex:WatchB")), new OWLLiteral(new RDFTypedLiteral("50",  RDFModelEnums.RDFDatatypes.XSD_INTEGER))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasPrice")), new OWLNamedIndividual(new RDFResource("ex:WatchC")), new OWLLiteral(new RDFTypedLiteral("500", RDFModelEnums.RDFDatatypes.XSD_INTEGER)))
            ],
            Rules = [
                new SWRLRule(new RDFPlainLiteral("HighValueRule"), new RDFPlainLiteral("PREM code AND price > 100"),
                    new SWRLAntecedent
                    {
                        Atoms = [
                            new SWRLClassAtom(new OWLClass(new RDFResource("ex:Product")), new SWRLVariableArgument(new RDFVariable("?p"))),
                            new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:hasCode")),  new SWRLVariableArgument(new RDFVariable("?p")), new SWRLVariableArgument(new RDFVariable("?code"))),
                            new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:hasPrice")), new SWRLVariableArgument(new RDFVariable("?p")), new SWRLVariableArgument(new RDFVariable("?price")))
                        ],
                        BuiltIns = [
                            SWRLBuiltIn.StartsWith(new SWRLVariableArgument(new RDFVariable("?code")),  new SWRLLiteralArgument(new RDFPlainLiteral("PREM"))),
                            SWRLBuiltIn.GreaterThan(new SWRLVariableArgument(new RDFVariable("?price")), new SWRLLiteralArgument(new RDFTypedLiteral("100", RDFModelEnums.RDFDatatypes.XSD_INTEGER)))
                        ]
                    },
                    new SWRLConsequent
                    {
                        Atoms = [ new SWRLClassAtom(new OWLClass(new RDFResource("ex:HighValuePremiumProduct")), new SWRLVariableArgument(new RDFVariable("?p"))) ]
                    })
            ]
        };
        List<OWLInference> inferences = (await new OWLReasoner().ApplyToOntologyAsync(ontology)).Inferences;

        Assert.IsNotNull(inferences);
        Assert.HasCount(1, inferences);
        Assert.IsTrue(inferences[0].Axiom is OWLClassAssertion ca
                      && ca.ClassExpression.GetIRI().Equals(new RDFResource("ex:HighValuePremiumProduct"))
                      && ca.IndividualExpression.GetIRI().Equals(new RDFResource("ex:WatchA")));
    }

    #region Tests (Two-phase TBox/ABox engine)

    //Checks the inferred axiom against the axioms of the ontology by signature, whatever the axiom list holding it
    private static bool IsMergedIntoOntology(OWLOntology ontology, OWLInference inference)
        => ontology.AssertionAxioms.Cast<OWLAxiom>()
                   .Concat(ontology.ClassAxioms)
                   .Concat(ontology.ObjectPropertyAxioms)
                   .Concat(ontology.DataPropertyAxioms)
                   .Concat(ontology.AnnotationAxioms)
                   .Any(axiom => string.Equals(axiom.GetXML(), inference.Axiom.GetXML(), System.StringComparison.Ordinal));

    //Builds an ontology where a TBox-tier rule (TBoxPropertyDomainEntailment: ObjectPropertyDomain(OP,C1) ^
    //SubClassOf(C1,C2) -> ObjectPropertyDomain(OP,C2)) must first materialize a NEW ObjectPropertyDomain(OP,C2)
    //T-Box axiom before an ABox-tier rule (ABoxObjectPropertyDomainEntailment: ObjectPropertyDomain(OP,C) ^
    //ObjectPropertyAssertion(OP,I1,I2) -> ClassAssertion(C,I1)) can use it to derive ClassAssertion(C2,I1) -- the
    //ABox rule looks up ObjectPropertyDomain axioms directly off the ontology's own axiom list (no transitive-closure
    //helper involved), so it genuinely cannot see C2 as a domain until the TBox rule's inference has been merged in.
    //
    //The TBox phase closes ObjectPropertyDomain(OP,C2) by itself first (not counted
    //against the ABox iteration budget at all), so the ABox phase starts already seeing BOTH domains: its round 1
    //produces both ClassAssertion(C1,I1) and ClassAssertion(C2,I1) together and round 2 only needs to confirm the
    //fixpoint -- 2 ABox iterations, empirically verified below.
    private static OWLOntology BuildTBoxThenABoxDomainPropagationOntology()
        => new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:hasPart"))),
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Engine"))),
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Machine"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Car1"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Engine1")))
            ],
            ClassAxioms = [
                new OWLSubClassOf(
                    new OWLClass(new RDFResource("ex:Engine")),
                    new OWLClass(new RDFResource("ex:Machine")))
            ],
            ObjectPropertyAxioms = [
                new OWLObjectPropertyDomain(
                    new OWLObjectProperty(new RDFResource("ex:hasPart")),
                    new OWLClass(new RDFResource("ex:Engine")))
            ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(new RDFResource("ex:hasPart")),
                    new OWLNamedIndividual(new RDFResource("ex:Car1")),
                    new OWLNamedIndividual(new RDFResource("ex:Engine1")))
            ]
        };

    [TestMethod]
    public async Task ShouldCloseTBoxPhaseOnceThenNeedFewerABoxIterationsAsync()
    {
        OWLOntology ontology = BuildTBoxThenABoxDomainPropagationOntology();
        OWLReasoner reasoner = new OWLReasoner { Rules = [
            OWLEnums.OWLReasonerRules.TBoxPropertyDomainEntailment,
            OWLEnums.OWLReasonerRules.ABoxObjectPropertyDomainEntailment ] };

        OWLReasonerReport report = await reasoner.ApplyToOntologyAsync(ontology);

        //TBox phase: round 1 materializes ObjectPropertyDomain(hasPart,Machine); round 2 finds nothing new
        //(the candidate re-derivation of the same axiom gets deduplicated) and confirms the real fixpoint
        Assert.AreEqual(2u, report.TBoxClosureRounds);

        //ABox phase: round 1 already sees BOTH ObjectPropertyDomain(hasPart,Engine) and (hasPart,Machine) (the
        //latter merged in by the TBox phase before the ABox phase even started), so it produces both
        //ClassAssertion(Engine,Car1) and ClassAssertion(Machine,Car1) together; round 2 only confirms the fixpoint.
        //This is fewer than the 3 combined iterations the pre-refactor flat single-tier loop needed for the same closure.
        Assert.AreEqual(2u, report.IterationsPerformed);
        Assert.IsTrue(report.ReachedFixpoint);

        //Full closure: 1 TBox-tier T-Box inference + 2 ABox-tier A-Box inferences
        Assert.HasCount(3, report.Inferences);
        Assert.IsTrue(report.Inferences.Any(i => i.Axiom is OWLObjectPropertyDomain opd
                                                 && string.Equals(opd.ObjectPropertyExpression.GetIRI().ToString(), "ex:hasPart")
                                                 && string.Equals(opd.ClassExpression.GetIRI().ToString(), "ex:Machine")));
        Assert.IsTrue(report.Inferences.Any(i => i.Axiom is OWLClassAssertion ca
                                                 && string.Equals(ca.ClassExpression.GetIRI().ToString(), "ex:Engine")
                                                 && string.Equals(ca.IndividualExpression.GetIRI().ToString(), "ex:Car1")));
        Assert.IsTrue(report.Inferences.Any(i => i.Axiom is OWLClassAssertion ca1
                                                 && string.Equals(ca1.ClassExpression.GetIRI().ToString(), "ex:Machine")
                                                 && string.Equals(ca1.IndividualExpression.GetIRI().ToString(), "ex:Car1")));
    }

    [TestMethod]
    public async Task ShouldSkipABoxPhaseWhenOnlyTBoxRulesAreSelectedAsync()
    {
        //If the caller explicitly restricts Rules to TBox-tier rules only, the ABox phase must be a true no-op
        //(not just "produce zero inferences", but never even attempt an iteration)
        OWLOntology ontology = BuildTBoxThenABoxDomainPropagationOntology();
        OWLReasoner reasoner = new OWLReasoner { Rules = [ OWLEnums.OWLReasonerRules.TBoxPropertyDomainEntailment ] };

        OWLReasonerReport report = await reasoner.ApplyToOntologyAsync(ontology);

        Assert.AreEqual(2u, report.TBoxClosureRounds);
        Assert.AreEqual(0u, report.IterationsPerformed);
        Assert.IsTrue(report.ReachedFixpoint);
        Assert.HasCount(1, report.Inferences);
        Assert.IsTrue(report.Inferences[0].Axiom is OWLObjectPropertyDomain);
    }

    [TestMethod]
    public async Task ShouldSkipTBoxPhaseWhenOnlyABoxRulesAreSelectedAsync()
    {
        //If the caller explicitly restricts Rules to ABox-tier rules only, the TBox phase must be a true no-op:
        //TBoxClosureRounds stays 0 and the ABox rule only sees the originally asserted ObjectPropertyDomain(hasPart,Engine)
        //(the TBox-derived ObjectPropertyDomain(hasPart,Machine) is never materialized), so only 1 ClassAssertion is entailed
        OWLOntology ontology = BuildTBoxThenABoxDomainPropagationOntology();
        OWLReasoner reasoner = new OWLReasoner { Rules = [ OWLEnums.OWLReasonerRules.ABoxObjectPropertyDomainEntailment ] };

        OWLReasonerReport report = await reasoner.ApplyToOntologyAsync(ontology);

        Assert.AreEqual(0u, report.TBoxClosureRounds);
        Assert.HasCount(1, report.Inferences);
        Assert.IsTrue(report.Inferences[0].Axiom is OWLClassAssertion ca
                      && string.Equals(ca.ClassExpression.GetIRI().ToString(), "ex:Engine")
                      && string.Equals(ca.IndividualExpression.GetIRI().ToString(), "ex:Car1"));
    }
    #endregion

    #region Tests (ForceRLFixpointConvergence)
    //Builds an OWL2-RL-compliant ontology encoding a "composition" property chain (SubObjectPropertyOf(ObjectPropertyChain(P,P),P),
    //i.e. transitivity of P expressed via prp-spo2 rather than a native TransitiveObjectProperty axiom), plus a linear chain of
    //individuals I0-P->I1-P->I2-...-P->I(n-1). ObjectPropertyChainEntailment does NOT recurse internally the way most other rules
    //do (it evaluates a fixed-length SPARQL property path over the object assertions known at call time), so each reasoner-level
    //iteration only "doubles" the reachable span of the chain (round 1 reaches 2 hops, round 2 reaches ~4 hops, etc.): with n=16
    //individuals, closing the chain into its full O(n^2) transitive closure genuinely requires 5 reasoner iterations, which is
    //verified empirically below and exceeds OWLReasonerOptions' default MaxAllowedIterations of 3.
    private static OWLOntology BuildRLCompliantChainOntologyRequiringManyIterations(int individualsCount)
    {
        List<OWLDeclaration> declarationAxioms = [ new OWLDeclaration(new OWLObjectProperty(new RDFResource("ex:P"))) ];
        List<OWLObjectPropertyAxiom> objectPropertyAxioms = [
            new OWLSubObjectPropertyOf(
                new OWLObjectPropertyChain([new OWLObjectProperty(new RDFResource("ex:P")), new OWLObjectProperty(new RDFResource("ex:P"))]),
                new OWLObjectProperty(new RDFResource("ex:P")))
        ];
        List<OWLAssertionAxiom> assertionAxioms = [];
        for (int i = 0; i < individualsCount; i++)
            declarationAxioms.Add(new OWLDeclaration(new OWLNamedIndividual(new RDFResource($"ex:I{i}"))));
        for (int i = 0; i < individualsCount - 1; i++)
            assertionAxioms.Add(new OWLObjectPropertyAssertion(new OWLObjectProperty(new RDFResource("ex:P")),
                new OWLNamedIndividual(new RDFResource($"ex:I{i}")), new OWLNamedIndividual(new RDFResource($"ex:I{i + 1}"))));

        return new OWLOntology { DeclarationAxioms = declarationAxioms, ObjectPropertyAxioms = objectPropertyAxioms, AssertionAxioms = assertionAxioms };
    }

    [TestMethod]
    public async Task ShouldReachRealFixpointBeyondDefaultCapOnRLCompliantOntologyAsync()
    {
        const int individualsCount = 16;
        OWLOntology ontology = BuildRLCompliantChainOntologyRequiringManyIterations(individualsCount);

        //Sanity check: this ontology must actually be RL-compliant for the scenario to be meaningful
        Assert.IsTrue((await ontology.CheckProfileAsync(OWLEnums.OWLProfiles.RL)).IsCompliant);

        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxObjectPropertyChainEntailment] };
        //ForceRLFixpointConvergence is opt-in (default: false), so it must be requested explicitly here;
        //MaxAllowedIterations is left untouched at its default (3)
        OWLReasonerOptions reasonerOptions = new OWLReasonerOptions { ForceRLFixpointConvergence = true };
        OWLReasonerReport report = await reasoner.ApplyToOntologyAsync(ontology, reasonerOptions);

        //The cap must have been transparently relaxed past 3 in order to let the chain close for real
        Assert.IsGreaterThan(3u, report.IterationsPerformed);
        Assert.IsTrue(report.ReachedFixpoint);
        //Full transitive closure of a chain of 16 individuals has 16*15/2=120 ordered forward pairs; 15 of them are the
        //originally asserted base assertions (not counted as inferences), leaving 105 genuinely new inferred assertions
        Assert.HasCount(105, report.Inferences);
    }

    [TestMethod]
    public async Task ShouldStopAtDefaultCapWhenRLFixpointGuaranteeIsDisabledAsync()
    {
        const int individualsCount = 16;
        OWLOntology ontology = BuildRLCompliantChainOntologyRequiringManyIterations(individualsCount);

        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxObjectPropertyChainEntailment] };
        OWLReasonerOptions reasonerOptions = new OWLReasonerOptions { ForceRLFixpointConvergence = false };
        OWLReasonerReport report = await reasoner.ApplyToOntologyAsync(ontology, reasonerOptions);

        //With the guarantee disabled the cap is never touched, even though the ontology is RL-compliant
        Assert.AreEqual(3u, reasonerOptions.MaxAllowedIterations);
        Assert.AreEqual(3u, report.IterationsPerformed);
        Assert.IsFalse(report.ReachedFixpoint);
        //The closure is truncated: strictly fewer than the 105 inferences of the real fixpoint were produced
        Assert.IsLessThan(105, report.Inferences.Count);
    }

    [TestMethod]
    public async Task ShouldRespectExplicitlyCustomizedMaxAllowedIterationsEvenIfRLCompliantAsync()
    {
        const int individualsCount = 16;
        OWLOntology ontology = BuildRLCompliantChainOntologyRequiringManyIterations(individualsCount);

        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxObjectPropertyChainEntailment] };
        //The caller explicitly customized MaxAllowedIterations away from the default (3): this is an intentional
        //signal that must be honored as-is, even with ForceRLFixpointConvergence opted into and the ontology being
        //RL-compliant (which would otherwise qualify for an automatically relaxed cap)
        OWLReasonerOptions reasonerOptions = new OWLReasonerOptions { ForceRLFixpointConvergence = true, MaxAllowedIterations = 2 };
        OWLReasonerReport report = await reasoner.ApplyToOntologyAsync(ontology, reasonerOptions);

        Assert.AreEqual(2u, reasonerOptions.MaxAllowedIterations);
        Assert.AreEqual(2u, report.IterationsPerformed);
        Assert.IsFalse(report.ReachedFixpoint);
        Assert.IsLessThan(105, report.Inferences.Count);
    }

    [TestMethod]
    public async Task ShouldStopAtDefaultCapOnNonRLCompliantOntologyAsync()
    {
        const int individualsCount = 16;
        OWLOntology ontology = BuildRLCompliantChainOntologyRequiringManyIterations(individualsCount);
        //Introduce a ReflexiveObjectProperty axiom on P: this is the only object property axiom type excluded by
        //the RL profile (§4.2.5), so it makes the ontology non-RL-compliant without otherwise altering the chain
        //that ObjectPropertyChainEntailment reasons on
        ontology.ObjectPropertyAxioms.Add(new OWLReflexiveObjectProperty(new OWLObjectProperty(new RDFResource("ex:P"))));

        Assert.IsFalse((await ontology.CheckProfileAsync(OWLEnums.OWLProfiles.RL)).IsCompliant);

        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxObjectPropertyChainEntailment] };
        //ForceRLFixpointConvergence opted into, but since the ontology is not RL-compliant the cap must stay untouched
        OWLReasonerOptions reasonerOptions = new OWLReasonerOptions { ForceRLFixpointConvergence = true };
        OWLReasonerReport report = await reasoner.ApplyToOntologyAsync(ontology, reasonerOptions);

        Assert.AreEqual(3u, reasonerOptions.MaxAllowedIterations);
        Assert.AreEqual(3u, report.IterationsPerformed);
        Assert.IsFalse(report.ReachedFixpoint);
        Assert.IsLessThan(105, report.Inferences.Count);
    }

    [TestMethod]
    public async Task ShouldNotCorruptReusedOptionsInstanceAcrossCallsAsync()
    {
        //Regression test: an OWLReasonerOptions instance reused across two ApplyToOntologyAsync calls must never
        //have its MaxAllowedIterations mutated by a prior call's RL-cap relaxation, otherwise a caller's own
        //explicit setting would be silently corrupted for every subsequent call sharing the same instance
        const int individualsCount = 16;
        OWLOntology rlCompliantOntology = BuildRLCompliantChainOntologyRequiringManyIterations(individualsCount);
        OWLOntology otherOntology = BuildRLCompliantChainOntologyRequiringManyIterations(individualsCount);

        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxObjectPropertyChainEntailment] };
        //MaxAllowedIterations left at its default (3): the first call, being RL-compliant and forced, is exactly
        //the scenario that relaxes the cap internally (to uint.MaxValue) -- the bug this test pins down is that
        //relaxed value never being written back onto sharedOptions itself
        OWLReasonerOptions sharedOptions = new OWLReasonerOptions { ForceRLFixpointConvergence = true };

        await reasoner.ApplyToOntologyAsync(rlCompliantOntology, sharedOptions);
        Assert.AreEqual(3u, sharedOptions.MaxAllowedIterations);

        //Second call, same shared instance, ForceRLFixpointConvergence now turned off: MaxAllowedIterations must
        //still read the untouched default 3 -- not a leaked uint.MaxValue from the first call's cap relaxation
        sharedOptions.ForceRLFixpointConvergence = false;
        OWLReasonerReport secondReport = await reasoner.ApplyToOntologyAsync(otherOntology, sharedOptions);
        Assert.AreEqual(3u, sharedOptions.MaxAllowedIterations);
        Assert.AreEqual(3u, secondReport.IterationsPerformed);
    }

    [TestMethod]
    public async Task ShouldReCheckRLComplianceIndependentlyOnEachCallWithSameForcedOptionsAsync()
    {
        //Regression-adjacent test: ForceRLFixpointConvergence=true must trigger a fresh RL-compliance check (and,
        //if compliant, a fresh cap relaxation) on EVERY call, not just the first one that happens to touch a given
        //OWLReasonerOptions instance -- two independent RL-compliant ontologies must BOTH reach their real fixpoint
        const int individualsCount = 16;
        OWLOntology firstOntology = BuildRLCompliantChainOntologyRequiringManyIterations(individualsCount);
        OWLOntology secondOntology = BuildRLCompliantChainOntologyRequiringManyIterations(individualsCount);

        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxObjectPropertyChainEntailment] };
        OWLReasonerOptions sharedOptions = new OWLReasonerOptions { ForceRLFixpointConvergence = true };

        OWLReasonerReport firstReport = await reasoner.ApplyToOntologyAsync(firstOntology, sharedOptions);
        Assert.IsGreaterThan(3u, firstReport.IterationsPerformed);
        Assert.IsTrue(firstReport.ReachedFixpoint);
        Assert.HasCount(105, firstReport.Inferences);

        //Same shared options, still forced, against a second (independent) RL-compliant ontology: the relaxation
        //must be re-derived from scratch, not skipped because "we already relaxed once"
        OWLReasonerReport secondReport = await reasoner.ApplyToOntologyAsync(secondOntology, sharedOptions);
        Assert.IsGreaterThan(3u, secondReport.IterationsPerformed);
        Assert.IsTrue(secondReport.ReachedFixpoint);
        Assert.HasCount(105, secondReport.Inferences);
    }

    [TestMethod]
    public async Task ShouldStopAfterSingleRoundWhenIterativeReasoningIsDisabledEvenIfForcedAsync()
    {
        //Corner case: ForceRLFixpointConvergence=true still triggers the RL-compliance check and (uselessly) relaxes
        //the cap to uint.MaxValue, but EnableIterativeReasoning=false is a stronger, independent switch that caps the
        //ABox phase at a single round regardless of what MaxAllowedIterations resolves to
        const int individualsCount = 16;
        OWLOntology ontology = BuildRLCompliantChainOntologyRequiringManyIterations(individualsCount);
        Assert.IsTrue((await ontology.CheckProfileAsync(OWLEnums.OWLProfiles.RL)).IsCompliant);

        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxObjectPropertyChainEntailment] };
        OWLReasonerOptions reasonerOptions = new OWLReasonerOptions { ForceRLFixpointConvergence = true, EnableIterativeReasoning = false };
        OWLReasonerReport report = await reasoner.ApplyToOntologyAsync(ontology, reasonerOptions);

        //Only one round ever ran, so the real (uncapped) fixpoint was never reached
        Assert.AreEqual(1u, report.IterationsPerformed);
        Assert.IsFalse(report.ReachedFixpoint);
        Assert.IsLessThan(105, report.Inferences.Count);
    }

    [TestMethod]
    public async Task ShouldReachRealFixpointWithExplicitCapLargeEnoughOnRLCompliantOntologyAsync()
    {
        //Corner case requested explicitly: an explicit MaxAllowedIterations that happens to be exactly sufficient
        //(5, for this 16-individual chain) must reach the same practical outcome as the auto-relaxed uint.MaxValue
        //case -- but for a different reason: the caller's own budget was enough, not because it was silently unset
        const int individualsCount = 16;
        OWLOntology ontology = BuildRLCompliantChainOntologyRequiringManyIterations(individualsCount);

        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxObjectPropertyChainEntailment] };
        OWLReasonerOptions reasonerOptions = new OWLReasonerOptions { ForceRLFixpointConvergence = true, MaxAllowedIterations = 5 };
        OWLReasonerReport report = await reasoner.ApplyToOntologyAsync(ontology, reasonerOptions);

        //The explicit cap of 5 must be left untouched (not overridden to uint.MaxValue), yet still be enough to
        //let this specific chain close for real
        Assert.AreEqual(5u, reasonerOptions.MaxAllowedIterations);
        Assert.AreEqual(5u, report.IterationsPerformed);
        Assert.IsTrue(report.ReachedFixpoint);
        Assert.HasCount(105, report.Inferences);
    }
    #endregion

    #region Built-in bindings
    private static OWLOntology BuildWinePricingOntology(params (string Wine, string Price)[] wines)
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Wine"))),
                new OWLDeclaration(new OWLClass(new RDFResource("ex:PremiumWine"))),
                new OWLDeclaration(new OWLClass(new RDFResource("ex:TaxedItem"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:price"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:priceWithVAT")))
            ]
        };
        foreach ((string wine, string price) in wines)
        {
            ontology.DeclarationAxioms.Add(new OWLDeclaration(new OWLNamedIndividual(new RDFResource(wine))));
            ontology.AssertionAxioms.Add(new OWLClassAssertion(new OWLClass(new RDFResource("ex:Wine")), new OWLNamedIndividual(new RDFResource(wine))));
            ontology.AssertionAxioms.Add(new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:price")), new OWLNamedIndividual(new RDFResource(wine)), new OWLLiteral(new RDFTypedLiteral(price, RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
        }
        return ontology;
    }

    private static SWRLRule BuildValueAddedTaxRule()
        => new SWRLRule(new RDFPlainLiteral("ValueAddedTaxRule"), new RDFPlainLiteral("Wine price plus 22 percent VAT"),
            new SWRLAntecedent
            {
                Atoms = [
                    new SWRLClassAtom(new OWLClass(new RDFResource("ex:Wine")), new SWRLVariableArgument(new RDFVariable("?w"))),
                    new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:price")), new SWRLVariableArgument(new RDFVariable("?w")), new SWRLVariableArgument(new RDFVariable("?p")))
                ],
                BuiltIns = [
                    SWRLBuiltIn.Multiply(new SWRLVariableArgument(new RDFVariable("?t")), new SWRLVariableArgument(new RDFVariable("?p")), new SWRLLiteralArgument(new RDFTypedLiteral("1.22", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)))
                ]
            },
            new SWRLConsequent
            {
                Atoms = [ new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:priceWithVAT")), new SWRLVariableArgument(new RDFVariable("?w")), new SWRLVariableArgument(new RDFVariable("?t"))) ]
            });

    private static bool IsPriceWithVATAssertion(OWLInference inference, string wine, string vatPrice)
        => inference.Axiom is OWLDataPropertyAssertion dpa
            && dpa.IsInference
            && dpa.DataProperty.GetIRI().Equals(new RDFResource("ex:priceWithVAT"))
            && dpa.IndividualExpression.GetIRI().Equals(new RDFResource(wine))
            && dpa.Literal.GetLiteral().Equals(new RDFTypedLiteral(vatPrice, RDFModelEnums.RDFDatatypes.XSD_DECIMAL));

    [TestMethod]
    public async Task ShouldEntailPriceWithVATBindingTheFirstArgumentOfMultiplyViaSWRLRuleAsync()
    {
        // Rule: Wine(?w) ^ price(?w,?p) ^ multiply(?t,?p,1.22) -> priceWithVAT(?w,?t) with ?t bound by the built-in
        OWLOntology ontology = BuildWinePricingOntology(("ex:Barolo", "14.50"));
        ontology.Rules = [ BuildValueAddedTaxRule() ];

        List<OWLInference> inferences = (await new OWLReasoner().ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(1, inferences);
        Assert.IsTrue(IsPriceWithVATAssertion(inferences[0], "ex:Barolo", "17.69"));
        //The inference is named after the rule that produced it
        Assert.AreEqual("ValueAddedTaxRule", inferences[0].RuleName);
        // The inferred assertion is merged into the ontology flagged as inference
        Assert.IsTrue(ontology.AssertionAxioms.Any(ax => ax is OWLDataPropertyAssertion dpa
                                                          && dpa.IsInference
                                                          && dpa.DataProperty.GetIRI().Equals(new RDFResource("ex:priceWithVAT"))
                                                          && dpa.IndividualExpression.GetIRI().Equals(new RDFResource("ex:Barolo"))
                                                          && dpa.Literal.GetLiteral().Equals(new RDFTypedLiteral("17.69", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
    }

    [TestMethod]
    public async Task ShouldEntailPremiumWineFeedingTheBoundValueToALaterBuiltInInTheSameRuleAsync()
    {
        // Rule: Wine(?w) ^ price(?w,?p) ^ multiply(?t,?p,1.22) ^ greaterThan(?t,35) -> PremiumWine(?w) with ?t bound then consumed
        OWLOntology ontology = BuildWinePricingOntology(("ex:Dolcetto", "14.50"), ("ex:Barolo", "32.00"), ("ex:Barbaresco", "38.00"));
        ontology.Rules = [
            new SWRLRule(new RDFPlainLiteral("PremiumWineRule"), new RDFPlainLiteral("Wines whose price with VAT exceeds 35"),
                new SWRLAntecedent
                {
                    Atoms = [
                        new SWRLClassAtom(new OWLClass(new RDFResource("ex:Wine")), new SWRLVariableArgument(new RDFVariable("?w"))),
                        new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:price")), new SWRLVariableArgument(new RDFVariable("?w")), new SWRLVariableArgument(new RDFVariable("?p")))
                    ],
                    BuiltIns = [
                        SWRLBuiltIn.Multiply(new SWRLVariableArgument(new RDFVariable("?t")), new SWRLVariableArgument(new RDFVariable("?p")), new SWRLLiteralArgument(new RDFTypedLiteral("1.22", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))),
                        SWRLBuiltIn.GreaterThan(new SWRLVariableArgument(new RDFVariable("?t")), new SWRLLiteralArgument(new RDFTypedLiteral("35", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)))
                    ]
                },
                new SWRLConsequent
                {
                    Atoms = [ new SWRLClassAtom(new OWLClass(new RDFResource("ex:PremiumWine")), new SWRLVariableArgument(new RDFVariable("?w"))) ]
                })
        ];

        List<OWLInference> inferences = (await new OWLReasoner().ApplyToOntologyAsync(ontology)).Inferences;

        // 14.50 -> 17.69 (not premium), 32.00 -> 39.04 and 38.00 -> 46.36 (premium)
        Assert.HasCount(2, inferences);
        Assert.IsTrue(inferences.All(inf => inf.Axiom is OWLClassAssertion ca
                                             && ca.IsInference
                                             && ca.ClassExpression.GetIRI().Equals(new RDFResource("ex:PremiumWine"))
                                             && string.Equals(inf.RuleName, "PremiumWineRule")));
        Assert.IsTrue(inferences.Any(inf => inf.Axiom is OWLClassAssertion ca && ca.IndividualExpression.GetIRI().Equals(new RDFResource("ex:Barolo"))));
        Assert.IsTrue(inferences.Any(inf => inf.Axiom is OWLClassAssertion ca && ca.IndividualExpression.GetIRI().Equals(new RDFResource("ex:Barbaresco"))));
        Assert.IsFalse(inferences.Any(inf => inf.Axiom is OWLClassAssertion ca && ca.IndividualExpression.GetIRI().Equals(new RDFResource("ex:Dolcetto"))));
    }

    [TestMethod]
    public async Task ShouldEntailPremiumWineFromAnInferenceOfAnotherRuleInALaterIterationAsync()
    {
        // Rule A (VAT) infers priceWithVAT in the first iteration: rule B can only fire on it in the following one
        OWLOntology ontology = BuildWinePricingOntology(("ex:Dolcetto", "14.50"), ("ex:Barolo", "32.00"), ("ex:Barbaresco", "38.00"));
        ontology.Rules = [
            BuildValueAddedTaxRule(),
            new SWRLRule(new RDFPlainLiteral("PremiumWineRule"), new RDFPlainLiteral("Wines whose inferred price with VAT exceeds 40"),
                new SWRLAntecedent
                {
                    Atoms = [
                        new SWRLClassAtom(new OWLClass(new RDFResource("ex:Wine")), new SWRLVariableArgument(new RDFVariable("?w"))),
                        new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:priceWithVAT")), new SWRLVariableArgument(new RDFVariable("?w")), new SWRLVariableArgument(new RDFVariable("?v")))
                    ],
                    BuiltIns = [
                        SWRLBuiltIn.GreaterThan(new SWRLVariableArgument(new RDFVariable("?v")), new SWRLLiteralArgument(new RDFTypedLiteral("40", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)))
                    ]
                },
                new SWRLConsequent
                {
                    Atoms = [ new SWRLClassAtom(new OWLClass(new RDFResource("ex:PremiumWine")), new SWRLVariableArgument(new RDFVariable("?w"))) ]
                })
        ];

        OWLReasonerReport report = await new OWLReasoner().ApplyToOntologyAsync(ontology);

        // Default options are enough: rule A in iteration 1, rule B in iteration 2
        Assert.IsTrue(report.ReachedFixpoint);
        Assert.IsLessThanOrEqualTo(3u, report.IterationsPerformed);
        List<OWLInference> priceInferences = report.Inferences.Where(inf => inf.Axiom is OWLDataPropertyAssertion).ToList();
        Assert.HasCount(3, priceInferences);
        Assert.IsTrue(priceInferences.Any(inf => IsPriceWithVATAssertion(inf, "ex:Dolcetto", "17.69")));
        Assert.IsTrue(priceInferences.Any(inf => IsPriceWithVATAssertion(inf, "ex:Barolo", "39.04")));
        Assert.IsTrue(priceInferences.Any(inf => IsPriceWithVATAssertion(inf, "ex:Barbaresco", "46.36")));
        // 39.04 does not exceed 40: only the 46.36 wine becomes premium
        List<OWLInference> premiumInferences = report.Inferences.Where(inf => inf.Axiom is OWLClassAssertion).ToList();
        Assert.HasCount(1, premiumInferences);
        Assert.IsTrue(premiumInferences[0].Axiom is OWLClassAssertion ca
                      && ca.ClassExpression.GetIRI().Equals(new RDFResource("ex:PremiumWine"))
                      && ca.IndividualExpression.GetIRI().Equals(new RDFResource("ex:Barbaresco")));
    }

    [TestMethod]
    public async Task ShouldEntailTaxedItemFromTheDataPropertyDomainOverAnAssertionBoundByABuiltInAsync()
    {
        // The priceWithVAT assertions only exist as bound values of the VAT rule: the domain entailment must still use them
        OWLOntology ontology = BuildWinePricingOntology(("ex:Dolcetto", "14.50"), ("ex:Barolo", "32.00"));
        ontology.DataPropertyAxioms.Add(new OWLDataPropertyDomain(new OWLDataProperty(new RDFResource("ex:priceWithVAT")), new OWLClass(new RDFResource("ex:TaxedItem"))));
        ontology.Rules = [ BuildValueAddedTaxRule() ];

        OWLReasoner reasoner = new OWLReasoner { Rules = [OWLEnums.OWLReasonerRules.ABoxDataPropertyDomainEntailment] };
        OWLReasonerReport report = await reasoner.ApplyToOntologyAsync(ontology);

        List<OWLInference> taxedInferences = report.Inferences.Where(inf => inf.Axiom is OWLClassAssertion ca && ca.ClassExpression.GetIRI().Equals(new RDFResource("ex:TaxedItem"))).ToList();
        Assert.HasCount(2, taxedInferences);
        Assert.IsTrue(taxedInferences.All(inf => string.Equals(inf.RuleName, OWLABoxDataPropertyDomainEntailment.rulename)));
        Assert.IsTrue(taxedInferences.Any(inf => inf.Axiom is OWLClassAssertion ca && ca.IndividualExpression.GetIRI().Equals(new RDFResource("ex:Dolcetto"))));
        Assert.IsTrue(taxedInferences.Any(inf => inf.Axiom is OWLClassAssertion ca && ca.IndividualExpression.GetIRI().Equals(new RDFResource("ex:Barolo"))));
        Assert.IsTrue(report.Inferences.Any(inf => IsPriceWithVATAssertion(inf, "ex:Dolcetto", "17.69")));
        Assert.IsTrue(report.Inferences.Any(inf => IsPriceWithVATAssertion(inf, "ex:Barolo", "39.04")));
    }

    [TestMethod]
    public async Task ShouldEntailDiscountedPriceChainingTwoBindingBuiltInsInTheSameRuleAsync()
    {
        // Rule: Product(?x) ^ hasPrice(?x,?price) ^ hasDiscount(?x,?discount) ^ multiply(?discAmount,?price,?discount) ^ subtract(?finalPrice,?price,?discAmount) -> hasDiscountedPrice(?x,?finalPrice)
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Product"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:hasPrice"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:hasDiscount"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:hasDiscountedPrice"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Chair"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Lamp")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Product")), new OWLNamedIndividual(new RDFResource("ex:Chair"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Product")), new OWLNamedIndividual(new RDFResource("ex:Lamp"))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasPrice")), new OWLNamedIndividual(new RDFResource("ex:Chair")), new OWLLiteral(new RDFTypedLiteral("200.00", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasDiscount")), new OWLNamedIndividual(new RDFResource("ex:Chair")), new OWLLiteral(new RDFTypedLiteral("0.15", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasPrice")), new OWLNamedIndividual(new RDFResource("ex:Lamp")), new OWLLiteral(new RDFTypedLiteral("80.50", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:hasDiscount")), new OWLNamedIndividual(new RDFResource("ex:Lamp")), new OWLLiteral(new RDFTypedLiteral("0.10", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)))
            ],
            Rules = [
                new SWRLRule(new RDFPlainLiteral("DiscountedPriceRule"), new RDFPlainLiteral("Price minus the discount amount"),
                    new SWRLAntecedent
                    {
                        Atoms = [
                            new SWRLClassAtom(new OWLClass(new RDFResource("ex:Product")), new SWRLVariableArgument(new RDFVariable("?x"))),
                            new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:hasPrice")), new SWRLVariableArgument(new RDFVariable("?x")), new SWRLVariableArgument(new RDFVariable("?price"))),
                            new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:hasDiscount")), new SWRLVariableArgument(new RDFVariable("?x")), new SWRLVariableArgument(new RDFVariable("?discount")))
                        ],
                        BuiltIns = [
                            SWRLBuiltIn.Multiply(new SWRLVariableArgument(new RDFVariable("?discAmount")), new SWRLVariableArgument(new RDFVariable("?price")), new SWRLVariableArgument(new RDFVariable("?discount"))),
                            SWRLBuiltIn.Subtract(new SWRLVariableArgument(new RDFVariable("?finalPrice")), new SWRLVariableArgument(new RDFVariable("?price")), new SWRLVariableArgument(new RDFVariable("?discAmount")))
                        ]
                    },
                    new SWRLConsequent
                    {
                        Atoms = [ new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:hasDiscountedPrice")), new SWRLVariableArgument(new RDFVariable("?x")), new SWRLVariableArgument(new RDFVariable("?finalPrice"))) ]
                    })
            ]
        };

        List<OWLInference> inferences = (await new OWLReasoner().ApplyToOntologyAsync(ontology)).Inferences;

        // Chair: 200.00 - 200.00 * 0.15 = 170.0 | Lamp: 80.50 - 80.50 * 0.10 = 72.45
        Assert.HasCount(2, inferences);
        Assert.IsTrue(inferences.Any(inf => inf.Axiom is OWLDataPropertyAssertion dpa
                                             && dpa.DataProperty.GetIRI().Equals(new RDFResource("ex:hasDiscountedPrice"))
                                             && dpa.IndividualExpression.GetIRI().Equals(new RDFResource("ex:Chair"))
                                             && dpa.Literal.GetLiteral().Equals(new RDFTypedLiteral("170.0", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
        Assert.IsTrue(inferences.Any(inf => inf.Axiom is OWLDataPropertyAssertion dpa
                                             && dpa.DataProperty.GetIRI().Equals(new RDFResource("ex:hasDiscountedPrice"))
                                             && dpa.IndividualExpression.GetIRI().Equals(new RDFResource("ex:Lamp"))
                                             && dpa.Literal.GetLiteral().Equals(new RDFTypedLiteral("72.45", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
    }

    [TestMethod]
    public async Task ShouldNotEntailPremiumWineWhenTheBuiltInVariableIsMisspelledAsync()
    {
        // Rule: Wine(?w) ^ price(?w,?price) ^ greaterThan(?prce,30) -> PremiumWine(?w) with a typo in the built-in variable
        OWLOntology ontology = BuildWinePricingOntology(("ex:Barolo", "32.00"), ("ex:Barbaresco", "38.00"));
        ontology.Rules = [
            new SWRLRule(new RDFPlainLiteral("PremiumWineRule"), new RDFPlainLiteral("Wines priced above 30"),
                new SWRLAntecedent
                {
                    Atoms = [
                        new SWRLClassAtom(new OWLClass(new RDFResource("ex:Wine")), new SWRLVariableArgument(new RDFVariable("?w"))),
                        new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:price")), new SWRLVariableArgument(new RDFVariable("?w")), new SWRLVariableArgument(new RDFVariable("?price")))
                    ],
                    BuiltIns = [
                        SWRLBuiltIn.GreaterThan(new SWRLVariableArgument(new RDFVariable("?prce")), new SWRLLiteralArgument(new RDFTypedLiteral("30", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)))
                    ]
                },
                new SWRLConsequent
                {
                    Atoms = [ new SWRLClassAtom(new OWLClass(new RDFResource("ex:PremiumWine")), new SWRLVariableArgument(new RDFVariable("?w"))) ]
                })
        ];

        List<OWLInference> inferences = (await new OWLReasoner().ApplyToOntologyAsync(ontology)).Inferences;

        Assert.IsEmpty(inferences);
    }

    [TestMethod]
    public async Task ShouldBindRoundedValuesWithHalvesRoundedUpwardsViaSWRLRuleAsync()
    {
        // round(2.5) is 3 and round(-2.5) is -2 as in XPath fn:round while roundHalfToEven(2.5) is 2
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(new RDFResource("ex:Measure"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:value"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:rounded"))),
                new OWLDeclaration(new OWLDataProperty(new RDFResource("ex:roundedToEven"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Positive"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Negative")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Measure")), new OWLNamedIndividual(new RDFResource("ex:Positive"))),
                new OWLClassAssertion(new OWLClass(new RDFResource("ex:Measure")), new OWLNamedIndividual(new RDFResource("ex:Negative"))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:value")), new OWLNamedIndividual(new RDFResource("ex:Positive")), new OWLLiteral(new RDFTypedLiteral("2.5", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))),
                new OWLDataPropertyAssertion(new OWLDataProperty(new RDFResource("ex:value")), new OWLNamedIndividual(new RDFResource("ex:Negative")), new OWLLiteral(new RDFTypedLiteral("-2.5", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)))
            ],
            Rules = [
                new SWRLRule(new RDFPlainLiteral("RoundRule"), new RDFPlainLiteral("Rounds the measure with halves upwards"),
                    new SWRLAntecedent
                    {
                        Atoms = [
                            new SWRLClassAtom(new OWLClass(new RDFResource("ex:Measure")), new SWRLVariableArgument(new RDFVariable("?m"))),
                            new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:value")), new SWRLVariableArgument(new RDFVariable("?m")), new SWRLVariableArgument(new RDFVariable("?v")))
                        ],
                        BuiltIns = [ SWRLBuiltIn.Round(new SWRLVariableArgument(new RDFVariable("?r")), new SWRLVariableArgument(new RDFVariable("?v"))) ]
                    },
                    new SWRLConsequent
                    {
                        Atoms = [ new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:rounded")), new SWRLVariableArgument(new RDFVariable("?m")), new SWRLVariableArgument(new RDFVariable("?r"))) ]
                    }),
                new SWRLRule(new RDFPlainLiteral("RoundToEvenRule"), new RDFPlainLiteral("Rounds the measure with halves to the even neighbour"),
                    new SWRLAntecedent
                    {
                        Atoms = [
                            new SWRLClassAtom(new OWLClass(new RDFResource("ex:Measure")), new SWRLVariableArgument(new RDFVariable("?m"))),
                            new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:value")), new SWRLVariableArgument(new RDFVariable("?m")), new SWRLVariableArgument(new RDFVariable("?v")))
                        ],
                        BuiltIns = [ SWRLBuiltIn.RoundHalfToEven(new SWRLVariableArgument(new RDFVariable("?r")), new SWRLVariableArgument(new RDFVariable("?v"))) ]
                    },
                    new SWRLConsequent
                    {
                        Atoms = [ new SWRLDataPropertyAtom(new OWLDataProperty(new RDFResource("ex:roundedToEven")), new SWRLVariableArgument(new RDFVariable("?m")), new SWRLVariableArgument(new RDFVariable("?r"))) ]
                    })
            ]
        };

        List<OWLInference> inferences = (await new OWLReasoner().ApplyToOntologyAsync(ontology)).Inferences;

        Assert.HasCount(4, inferences);
        Assert.IsTrue(inferences.Any(inf => inf.Axiom is OWLDataPropertyAssertion dpa
                                             && dpa.DataProperty.GetIRI().Equals(new RDFResource("ex:rounded"))
                                             && dpa.IndividualExpression.GetIRI().Equals(new RDFResource("ex:Positive"))
                                             && dpa.Literal.GetLiteral().Equals(new RDFTypedLiteral("3.0", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
        Assert.IsTrue(inferences.Any(inf => inf.Axiom is OWLDataPropertyAssertion dpa
                                             && dpa.DataProperty.GetIRI().Equals(new RDFResource("ex:rounded"))
                                             && dpa.IndividualExpression.GetIRI().Equals(new RDFResource("ex:Negative"))
                                             && dpa.Literal.GetLiteral().Equals(new RDFTypedLiteral("-2.0", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
        Assert.IsTrue(inferences.Any(inf => inf.Axiom is OWLDataPropertyAssertion dpa
                                             && dpa.DataProperty.GetIRI().Equals(new RDFResource("ex:roundedToEven"))
                                             && dpa.IndividualExpression.GetIRI().Equals(new RDFResource("ex:Positive"))
                                             && dpa.Literal.GetLiteral().Equals(new RDFTypedLiteral("2.0", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
        Assert.IsTrue(inferences.Any(inf => inf.Axiom is OWLDataPropertyAssertion dpa
                                             && dpa.DataProperty.GetIRI().Equals(new RDFResource("ex:roundedToEven"))
                                             && dpa.IndividualExpression.GetIRI().Equals(new RDFResource("ex:Negative"))
                                             && dpa.Literal.GetLiteral().Equals(new RDFTypedLiteral("-2.0", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
    }

    [TestMethod]
    public async Task ShouldNotRepeatPriceWithVATWhenReasoningTwiceOnTheSameOntologyAsync()
    {
        // The computed lexical form is canonical: the second run recognizes the already asserted inference
        OWLOntology ontology = BuildWinePricingOntology(("ex:Dolcetto", "14.50"), ("ex:Barolo", "32.00"));
        ontology.Rules = [ BuildValueAddedTaxRule() ];

        OWLReasonerReport firstReport = await new OWLReasoner().ApplyToOntologyAsync(ontology);
        int priceWithVATAssertionsAfterFirstRun = ontology.AssertionAxioms.Count(ax => ax is OWLDataPropertyAssertion dpa && dpa.DataProperty.GetIRI().Equals(new RDFResource("ex:priceWithVAT")));
        OWLReasonerReport secondReport = await new OWLReasoner().ApplyToOntologyAsync(ontology);
        int priceWithVATAssertionsAfterSecondRun = ontology.AssertionAxioms.Count(ax => ax is OWLDataPropertyAssertion dpa && dpa.DataProperty.GetIRI().Equals(new RDFResource("ex:priceWithVAT")));

        Assert.HasCount(2, firstReport.Inferences);
        Assert.AreEqual(2, priceWithVATAssertionsAfterFirstRun);
        Assert.IsEmpty(secondReport.Inferences);
        Assert.AreEqual(2, priceWithVATAssertionsAfterSecondRun);
    }
    #endregion
    #endregion
}