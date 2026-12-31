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
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using RDFSharp.Model;

namespace OWLSharp.Test.Ontology;

[TestClass]
public class OWLAxiomHelperTest
{
    #region Tests
    [TestMethod]
    public void ShouldAnnotate()
    {
        OWLSubClassOf axiom = new OWLSubClassOf(
            new OWLClass(RDFVocabulary.FOAF.PERSON),
            new OWLClass(RDFVocabulary.FOAF.AGENT));
        axiom.Annotate(new OWLAnnotation(
            new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT),
            new OWLLiteral(new RDFPlainLiteral("foaf:Person isA foaf:Agent"))));

        Assert.HasCount(1, axiom.Annotations);
        Assert.ThrowsExactly<OWLException>(() => axiom.Annotate(null));
    }

    [TestMethod]
    public void ShouldDeclareAxiomToItsAspectOfKnowledge()
    {
        OWLOntology ontology = new OWLOntology();
        OWLClass person = new OWLClass(RDFVocabulary.FOAF.PERSON);
        OWLDataProperty age = new OWLDataProperty(RDFVocabulary.FOAF.AGE);
        ontology.DeclareAxiom(new OWLDeclaration(person));
        ontology.DeclareAxiom(new OWLSubClassOf(person, new OWLClass(RDFVocabulary.FOAF.AGENT)));
        ontology.DeclareAxiom(new OWLFunctionalObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)));
        ontology.DeclareAxiom(new OWLFunctionalDataProperty(age));
        ontology.DeclareAxiom(new OWLDatatypeDefinition(new OWLDatatype(new RDFResource("ex:years")), new OWLDatatypeRestriction(new OWLDatatype(RDFVocabulary.XSD.INTEGER), null)));
        ontology.DeclareAxiom(new OWLHasKey(person, new List<OWLDataProperty> { age }));
        ontology.DeclareAxiom(new OWLClassAssertion(person, new OWLNamedIndividual(new RDFResource("ex:Mark"))));
        ontology.DeclareAxiom(new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:Subj"), new RDFResource("ex:Obj")));

        Assert.HasCount(1, ontology.DeclarationAxioms);
        Assert.HasCount(1, ontology.ClassAxioms);
        Assert.HasCount(1, ontology.ObjectPropertyAxioms);
        Assert.HasCount(1, ontology.DataPropertyAxioms);
        Assert.HasCount(1, ontology.DatatypeDefinitionAxioms);
        Assert.HasCount(1, ontology.KeyAxioms);
        Assert.HasCount(1, ontology.AssertionAxioms);
        Assert.HasCount(1, ontology.AnnotationAxioms);
        Assert.ThrowsExactly<OWLException>(() => ontology.DeclareAxiom(null));
        Assert.ThrowsExactly<OWLException>(() => ontology.DeclareAxiom(new OWLAxiom()));
    }

    [TestMethod]
    public void ShouldRemoveDuplicates()
    {
        List<OWLAxiom> axioms = [
            new OWLAnnotationAssertion(
                new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT),
                new RDFResource("ex:Subj"),
                new RDFResource("ex:Obj")),
            new OWLSubClassOf(
                new OWLClass(RDFVocabulary.FOAF.PERSON),
                new OWLClass(RDFVocabulary.FOAF.AGENT)),
            new OWLSubClassOf(
                new OWLClass(RDFVocabulary.FOAF.PERSON),
                new OWLClass(RDFVocabulary.FOAF.AGENT)),
            new OWLEquivalentClasses(
            [ new OWLClass(RDFVocabulary.FOAF.AGENT),
                new OWLClass(RDFVocabulary.FOAF.ORGANIZATION),
                new OWLClass(RDFVocabulary.FOAF.PERSON)
            ]),
            new OWLEquivalentClasses(
            [ new OWLClass(RDFVocabulary.FOAF.AGENT),
                new OWLClass(RDFVocabulary.FOAF.ORGANIZATION),
                new OWLClass(RDFVocabulary.FOAF.PERSON)
            ]),
            new OWLDatatypeDefinition(
                new OWLDatatype(new RDFResource("ex:length6to10")),
                new OWLDatatypeRestriction(
                    new OWLDatatype(RDFVocabulary.XSD.STRING),
                    [new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MIN_LENGTH),
                        new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MAX_LENGTH)])),
            new OWLFunctionalObjectProperty(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
            new OWLFunctionalObjectProperty(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
            new OWLAnnotationAssertion(
                new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT),
                new RDFResource("ex:Subj"),
                new RDFResource("ex:Obj"))
        ];

        Assert.HasCount(5, OWLAxiomHelper.RemoveDuplicates(axioms));
        Assert.IsEmpty(OWLAxiomHelper.RemoveDuplicates(new List<OWLAxiom>()));
        Assert.IsEmpty(OWLAxiomHelper.RemoveDuplicates<OWLAxiom>(null));
    }
    #endregion
}