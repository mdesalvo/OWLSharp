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
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using RDFSharp.Model;
using RDFSharp.Query;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace OWLSharp.Test.Ontology;

[TestClass]
public class OWLOntologyTest
{
    #region Tests
    [TestMethod]
    public void ShouldCreateOntology()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));

        Assert.IsNotNull(ontology);
        Assert.IsTrue(string.Equals(ontology.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.IsNotNull(ontology.Prefixes);
        Assert.HasCount(5, ontology.Prefixes);
        Assert.IsNotNull(ontology.Imports);
        Assert.IsEmpty(ontology.Imports);
        Assert.IsNotNull(ontology.Annotations);
        Assert.IsEmpty(ontology.Annotations);
        Assert.IsNotNull(ontology.DeclarationAxioms);
        Assert.IsEmpty(ontology.DeclarationAxioms);
        Assert.IsNotNull(ontology.ClassAxioms);
        Assert.IsEmpty(ontology.ClassAxioms);
        Assert.IsNotNull(ontology.ObjectPropertyAxioms);
        Assert.IsEmpty(ontology.ObjectPropertyAxioms);
        Assert.IsNotNull(ontology.DataPropertyAxioms);
        Assert.IsEmpty(ontology.DataPropertyAxioms);
        Assert.IsNotNull(ontology.DatatypeDefinitionAxioms);
        Assert.IsEmpty(ontology.DatatypeDefinitionAxioms);
        Assert.IsNotNull(ontology.KeyAxioms);
        Assert.IsEmpty(ontology.KeyAxioms);
        Assert.IsNotNull(ontology.AssertionAxioms);
        Assert.IsEmpty(ontology.AssertionAxioms);
        Assert.IsNotNull(ontology.AnnotationAxioms);
        Assert.IsEmpty(ontology.AnnotationAxioms);
        Assert.IsNotNull(ontology.Rules);
        Assert.IsEmpty(ontology.Rules);
    }

    [TestMethod]
    public void ShouldCreateOntologyFromExisting()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.Prefixes.Add(
            new OWLPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.FOAF.PREFIX)));
        ontology.Imports.Add(
            new OWLImport(new RDFResource("ex:ont2")));
        ontology.Annotations.Add(
            new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("annotation")))
            {
                Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("nested annotation")))
            });
        ontology.DeclarationAxioms.AddRange(
        [ new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
            new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)),
            new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
            new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT)),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Steve"))) ]);
        ontology.ClassAxioms.Add(
            new OWLDisjointClasses([ new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION) ]));
        ontology.ObjectPropertyAxioms.Add(
            new OWLAsymmetricObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)));
        ontology.DataPropertyAxioms.Add(
            new OWLDataPropertyDomain(new OWLDataProperty(RDFVocabulary.FOAF.AGE), new OWLClass(RDFVocabulary.FOAF.PERSON)));
        ontology.DatatypeDefinitionAxioms.Add(
            new OWLDatatypeDefinition(
                new OWLDatatype(new RDFResource("ex:length6to10")),
                new OWLDatatypeRestriction(
                    new OWLDatatype(RDFVocabulary.XSD.STRING),
                    [ new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MIN_LENGTH),
                        new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MAX_LENGTH) ])));
        ontology.KeyAxioms.Add(
            new OWLHasKey(
                new OWLClass(RDFVocabulary.FOAF.AGENT),
                [ new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS) ]));
        ontology.AssertionAxioms.Add(
            new OWLObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLNamedIndividual(new RDFResource("ex:Mark")), new OWLNamedIndividual(new RDFResource("ex:Steve"))));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT),new RDFResource("ex:Mark"),new OWLLiteral(new RDFPlainLiteral("This is Mark"))));
        ontology.Rules.Add(new SWRLRule());

        //Test cloning an ontology
        OWLOntology clonedOntology = new OWLOntology(ontology);
        Assert.IsNotNull(clonedOntology);
        Assert.IsTrue(string.Equals(clonedOntology.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(clonedOntology.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.IsNotNull(clonedOntology.Prefixes);
        Assert.HasCount(6, clonedOntology.Prefixes);
        Assert.IsNotNull(clonedOntology.Imports);
        Assert.HasCount(1, clonedOntology.Imports);
        Assert.IsNotNull(clonedOntology.Annotations);
        Assert.HasCount(1, clonedOntology.Annotations);
        Assert.IsNotNull(clonedOntology.DeclarationAxioms);
        Assert.HasCount(8, clonedOntology.DeclarationAxioms);
        Assert.IsNotNull(clonedOntology.ClassAxioms);
        Assert.HasCount(1, clonedOntology.ClassAxioms);
        Assert.IsNotNull(clonedOntology.ObjectPropertyAxioms);
        Assert.HasCount(1, clonedOntology.ObjectPropertyAxioms);
        Assert.IsNotNull(clonedOntology.DataPropertyAxioms);
        Assert.HasCount(1, clonedOntology.DataPropertyAxioms);
        Assert.IsNotNull(clonedOntology.DatatypeDefinitionAxioms);
        Assert.HasCount(1, clonedOntology.DatatypeDefinitionAxioms);
        Assert.IsNotNull(clonedOntology.KeyAxioms);
        Assert.HasCount(1, clonedOntology.KeyAxioms);
        Assert.IsNotNull(clonedOntology.AssertionAxioms);
        Assert.HasCount(1, clonedOntology.AssertionAxioms);
        Assert.IsNotNull(clonedOntology.AnnotationAxioms);
        Assert.HasCount(1, clonedOntology.AnnotationAxioms);
        Assert.IsNotNull(clonedOntology.Rules);
        Assert.HasCount(1, clonedOntology.Rules);

        //Test cloning a null ontology
        OWLOntology clonedEmptyOntology = new OWLOntology(null);
        Assert.IsNotNull(clonedEmptyOntology);
        Assert.IsNull(clonedEmptyOntology.IRI);
        Assert.IsNull(clonedEmptyOntology.VersionIRI);
        Assert.IsNotNull(clonedEmptyOntology.Prefixes);
        Assert.HasCount(5, clonedEmptyOntology.Prefixes);
        Assert.IsNotNull(clonedEmptyOntology.Imports);
        Assert.IsEmpty(clonedEmptyOntology.Imports);
        Assert.IsNotNull(clonedEmptyOntology.Annotations);
        Assert.IsEmpty(clonedEmptyOntology.Annotations);
        Assert.IsNotNull(clonedEmptyOntology.DeclarationAxioms);
        Assert.IsEmpty(clonedEmptyOntology.DeclarationAxioms);
        Assert.IsNotNull(clonedEmptyOntology.ClassAxioms);
        Assert.IsEmpty(clonedEmptyOntology.ClassAxioms);
        Assert.IsNotNull(clonedEmptyOntology.ObjectPropertyAxioms);
        Assert.IsEmpty(clonedEmptyOntology.ObjectPropertyAxioms);
        Assert.IsNotNull(clonedEmptyOntology.DataPropertyAxioms);
        Assert.IsEmpty(clonedEmptyOntology.DataPropertyAxioms);
        Assert.IsNotNull(clonedEmptyOntology.DatatypeDefinitionAxioms);
        Assert.IsEmpty(clonedEmptyOntology.DatatypeDefinitionAxioms);
        Assert.IsNotNull(clonedEmptyOntology.KeyAxioms);
        Assert.IsEmpty(clonedEmptyOntology.KeyAxioms);
        Assert.IsNotNull(clonedEmptyOntology.AssertionAxioms);
        Assert.IsEmpty(clonedEmptyOntology.AssertionAxioms);
        Assert.IsNotNull(clonedEmptyOntology.AnnotationAxioms);
        Assert.IsEmpty(clonedEmptyOntology.AnnotationAxioms);
        Assert.IsNotNull(clonedEmptyOntology.Rules);
        Assert.IsEmpty(clonedEmptyOntology.Rules);
    }

    [TestMethod]
    public void ShouldDisposeOntologyWithUsing()
    {
        OWLOntology ontology;
        using (ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1")))
        {
            ontology.Prefixes.Add(
                new OWLPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.FOAF.PREFIX)));
            ontology.Imports.Add(
                new OWLImport(new RDFResource("ex:ont2")));
            ontology.Annotations.Add(
                new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("annotation")))
                {
                    Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("nested annotation")))
                });
            ontology.DeclarationAxioms.AddRange(
            [ new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
            new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)),
            new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
            new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT)),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Steve"))) ]);
            ontology.ClassAxioms.Add(
                new OWLDisjointClasses([new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)]));
            ontology.ObjectPropertyAxioms.Add(
                new OWLAsymmetricObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)));
            ontology.DataPropertyAxioms.Add(
                new OWLDataPropertyDomain(new OWLDataProperty(RDFVocabulary.FOAF.AGE), new OWLClass(RDFVocabulary.FOAF.PERSON)));
            ontology.DatatypeDefinitionAxioms.Add(
                new OWLDatatypeDefinition(
                    new OWLDatatype(new RDFResource("ex:length6to10")),
                    new OWLDatatypeRestriction(
                        new OWLDatatype(RDFVocabulary.XSD.STRING),
                        [ new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MIN_LENGTH),
                        new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MAX_LENGTH) ])));
            ontology.KeyAxioms.Add(
                new OWLHasKey(
                    new OWLClass(RDFVocabulary.FOAF.AGENT),
                    [new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)]));
            ontology.AssertionAxioms.Add(
                new OWLObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLNamedIndividual(new RDFResource("ex:Mark")), new OWLNamedIndividual(new RDFResource("ex:Steve"))));
            ontology.AnnotationAxioms.Add(
                new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:Mark"), new OWLLiteral(new RDFPlainLiteral("This is Mark"))));
            ontology.Rules.Add(new SWRLRule());
        }

        //Test disposal of ontology
        Assert.IsTrue(ontology.Disposed);
        Assert.IsNull(ontology.Prefixes);
        Assert.IsNull(ontology.Imports);
        Assert.IsNull(ontology.Annotations);
        Assert.IsNull(ontology.DeclarationAxioms);
        Assert.IsNull(ontology.ClassAxioms);
        Assert.IsNull(ontology.ObjectPropertyAxioms);
        Assert.IsNull(ontology.DataPropertyAxioms);
        Assert.IsNull(ontology.DatatypeDefinitionAxioms);
        Assert.IsNull(ontology.KeyAxioms);
        Assert.IsNull(ontology.AssertionAxioms);
        Assert.IsNull(ontology.AnnotationAxioms);
        Assert.IsNull(ontology.Rules);
    }

    [TestMethod]
    public async Task ShouldDisposeOntologyWithUsingAsync()
    {
        OWLOntology ontology;
        await using (ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1")))
        {
            ontology.Prefixes.Add(
                new OWLPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.FOAF.PREFIX)));
            ontology.Imports.Add(
                new OWLImport(new RDFResource("ex:ont2")));
            ontology.Annotations.Add(
                new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("annotation")))
                {
                    Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("nested annotation")))
                });
            ontology.DeclarationAxioms.AddRange(
            [ new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
            new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)),
            new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
            new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT)),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Steve"))) ]);
            ontology.ClassAxioms.Add(
                new OWLDisjointClasses([new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)]));
            ontology.ObjectPropertyAxioms.Add(
                new OWLAsymmetricObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)));
            ontology.DataPropertyAxioms.Add(
                new OWLDataPropertyDomain(new OWLDataProperty(RDFVocabulary.FOAF.AGE), new OWLClass(RDFVocabulary.FOAF.PERSON)));
            ontology.DatatypeDefinitionAxioms.Add(
                new OWLDatatypeDefinition(
                    new OWLDatatype(new RDFResource("ex:length6to10")),
                    new OWLDatatypeRestriction(
                        new OWLDatatype(RDFVocabulary.XSD.STRING),
                        [ new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MIN_LENGTH),
                        new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MAX_LENGTH) ])));
            ontology.KeyAxioms.Add(
                new OWLHasKey(
                    new OWLClass(RDFVocabulary.FOAF.AGENT),
                    [new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)]));
            ontology.AssertionAxioms.Add(
                new OWLObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLNamedIndividual(new RDFResource("ex:Mark")), new OWLNamedIndividual(new RDFResource("ex:Steve"))));
            ontology.AnnotationAxioms.Add(
                new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:Mark"), new OWLLiteral(new RDFPlainLiteral("This is Mark"))));
            ontology.Rules.Add(new SWRLRule());
        }

        //Test disposal of ontology
        Assert.IsTrue(ontology.Disposed);
        Assert.IsNull(ontology.Prefixes);
        Assert.IsNull(ontology.Imports);
        Assert.IsNull(ontology.Annotations);
        Assert.IsNull(ontology.DeclarationAxioms);
        Assert.IsNull(ontology.ClassAxioms);
        Assert.IsNull(ontology.ObjectPropertyAxioms);
        Assert.IsNull(ontology.DataPropertyAxioms);
        Assert.IsNull(ontology.DatatypeDefinitionAxioms);
        Assert.IsNull(ontology.KeyAxioms);
        Assert.IsNull(ontology.AssertionAxioms);
        Assert.IsNull(ontology.AnnotationAxioms);
        Assert.IsNull(ontology.Rules);
    }

    [TestMethod]
    public void ShouldAnnotateOntology()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.Annotate(new OWLAnnotation(
            new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT),
            new OWLLiteral(new RDFPlainLiteral("This is a test ontology"))));

        Assert.HasCount(1, ontology.Annotations);
        Assert.ThrowsExactly<OWLException>(() => ontology.Annotate(null));
    }

    [TestMethod]
    public void ShouldPrefixOntology()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.Prefix(new OWLPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.FOAF.PREFIX)));

        Assert.HasCount(6, ontology.Prefixes);
        Assert.ThrowsExactly<OWLException>(() => ontology.Prefix(null));
    }

    [TestMethod]
    public void ShouldSerializeOntology()
    {
        //The version IRI is written with the standard versionIRI attribute of OWL2/XML (it used to be the OWLSharp-specific ontologyVersion)
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.Prefixes.Add(
            new OWLPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.FOAF.PREFIX)));
        ontology.Imports.Add(
            new OWLImport(new RDFResource("ex:ont2")));
        ontology.Annotations.Add(
            new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("annotation")))
            {
                Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("nested annotation")))
            });
        ontology.DeclarationAxioms.AddRange(
        [ new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
            new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)),
            new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
            new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT)),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Steve"))) ]);
        ontology.ClassAxioms.Add(
            new OWLDisjointClasses([ new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION) ]));
        ontology.ObjectPropertyAxioms.Add(
            new OWLAsymmetricObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)));
        ontology.DataPropertyAxioms.Add(
            new OWLDataPropertyDomain(new OWLDataProperty(RDFVocabulary.FOAF.AGE), new OWLClass(RDFVocabulary.FOAF.PERSON)));
        ontology.DatatypeDefinitionAxioms.Add(
            new OWLDatatypeDefinition(
                new OWLDatatype(new RDFResource("ex:length6to10")),
                new OWLDatatypeRestriction(
                    new OWLDatatype(RDFVocabulary.XSD.STRING),
                    [ new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MIN_LENGTH),
                        new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MAX_LENGTH) ])));
        ontology.KeyAxioms.Add(
            new OWLHasKey(
                new OWLClass(RDFVocabulary.FOAF.AGENT),
                [ new OWLDataProperty(RDFVocabulary.FOAF.AGE) ]));
        ontology.AssertionAxioms.Add(
            new OWLObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLNamedIndividual(new RDFResource("ex:Mark")), new OWLNamedIndividual(new RDFResource("ex:Steve"))));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT),new RDFResource("ex:Mark"),new OWLLiteral(new RDFPlainLiteral("This is Mark"))));
        ontology.Rules.Add(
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
                }));

        string serializedXML = OWLSerializer.SerializeOntology(ontology);

        Assert.IsTrue(string.Equals(serializedXML.ReplaceLineEndings(),
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" xmlns:rdfs="http://www.w3.org/2000/01/rdf-schema#" xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#" xmlns:xsd="http://www.w3.org/2001/XMLSchema#" xmlns:foaf="http://xmlns.com/foaf/0.1/" ontologyIRI="ex:ont" versionIRI="ex:ont/v1">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Prefix name="rdfs" IRI="http://www.w3.org/2000/01/rdf-schema#" />
              <Prefix name="rdf" IRI="http://www.w3.org/1999/02/22-rdf-syntax-ns#" />
              <Prefix name="xsd" IRI="http://www.w3.org/2001/XMLSchema#" />
              <Prefix name="xml" IRI="http://www.w3.org/XML/1998/namespace" />
              <Prefix name="foaf" IRI="http://xmlns.com/foaf/0.1/" />
              <Import>ex:ont2</Import>
              <Annotation>
                <Annotation>
                  <AnnotationProperty IRI="http://purl.org/dc/elements/1.1/description" />
                  <Literal>nested annotation</Literal>
                </Annotation>
                <AnnotationProperty IRI="http://purl.org/dc/elements/1.1/description" />
                <Literal>annotation</Literal>
              </Annotation>
              <Declaration>
                <Class IRI="http://xmlns.com/foaf/0.1/Person" />
              </Declaration>
              <Declaration>
                <Class IRI="http://xmlns.com/foaf/0.1/Organization" />
              </Declaration>
              <Declaration>
                <ObjectProperty IRI="http://xmlns.com/foaf/0.1/knows" />
              </Declaration>
              <Declaration>
                <DataProperty IRI="http://xmlns.com/foaf/0.1/age" />
              </Declaration>
              <Declaration>
                <AnnotationProperty IRI="http://purl.org/dc/elements/1.1/description" />
              </Declaration>
              <Declaration>
                <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#comment" />
              </Declaration>
              <Declaration>
                <NamedIndividual IRI="ex:Mark" />
              </Declaration>
              <Declaration>
                <NamedIndividual IRI="ex:Steve" />
              </Declaration>
              <DisjointClasses>
                <Class IRI="http://xmlns.com/foaf/0.1/Person" />
                <Class IRI="http://xmlns.com/foaf/0.1/Organization" />
              </DisjointClasses>
              <AsymmetricObjectProperty>
                <ObjectProperty IRI="http://xmlns.com/foaf/0.1/knows" />
              </AsymmetricObjectProperty>
              <DataPropertyDomain>
                <DataProperty IRI="http://xmlns.com/foaf/0.1/age" />
                <Class IRI="http://xmlns.com/foaf/0.1/Person" />
              </DataPropertyDomain>
              <DatatypeDefinition>
                <Datatype IRI="ex:length6to10" />
                <DatatypeRestriction>
                  <Datatype IRI="http://www.w3.org/2001/XMLSchema#string" />
                  <FacetRestriction facet="http://www.w3.org/2001/XMLSchema#minLength">
                    <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#int">6</Literal>
                  </FacetRestriction>
                  <FacetRestriction facet="http://www.w3.org/2001/XMLSchema#maxLength">
                    <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#int">10</Literal>
                  </FacetRestriction>
                </DatatypeRestriction>
              </DatatypeDefinition>
              <HasKey>
                <Class IRI="http://xmlns.com/foaf/0.1/Agent" />
                <DataProperty IRI="http://xmlns.com/foaf/0.1/age" />
              </HasKey>
              <ObjectPropertyAssertion>
                <ObjectProperty IRI="http://xmlns.com/foaf/0.1/knows" />
                <NamedIndividual IRI="ex:Mark" />
                <NamedIndividual IRI="ex:Steve" />
              </ObjectPropertyAssertion>
              <AnnotationAssertion>
                <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#comment" />
                <IRI>ex:Mark</IRI>
                <Literal>This is Mark</Literal>
              </AnnotationAssertion>
              <DLSafeRule>
                <Annotation>
                  <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#label" />
                  <Literal>SWRL1</Literal>
                </Annotation>
                <Annotation>
                  <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#comment" />
                  <Literal>This is a test SWRL rule</Literal>
                </Annotation>
                <Body>
                  <ClassAtom>
                    <Class IRI="http://xmlns.com/foaf/0.1/Person" />
                    <Variable IRI="urn:swrl:var#P" />
                  </ClassAtom>
                </Body>
                <Head>
                  <ClassAtom>
                    <Class IRI="http://xmlns.com/foaf/0.1/Agent" />
                    <Variable IRI="urn:swrl:var#P" />
                  </ClassAtom>
                </Head>
              </DLSafeRule>
            </Ontology>
            """.ReplaceLineEndings(), StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldDeserializeOntology()
    {
        //The version IRI is read from the standard versionIRI attribute of OWL2/XML (the legacy ontologyVersion attribute has its own test)
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" xmlns:rdfs="http://www.w3.org/2000/01/rdf-schema#" xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#" xmlns:xsd="http://www.w3.org/2001/XMLSchema#" xmlns:foaf="http://xmlns.com/foaf/0.1/" ontologyIRI="ex:ont" versionIRI="ex:ont/v1">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Prefix name="rdfs" IRI="http://www.w3.org/2000/01/rdf-schema#" />
              <Prefix name="rdf" IRI="http://www.w3.org/1999/02/22-rdf-syntax-ns#" />
              <Prefix name="xsd" IRI="http://www.w3.org/2001/XMLSchema#" />
              <Prefix name="xml" IRI="http://www.w3.org/XML/1998/namespace" />
              <Prefix name="foaf" IRI="http://xmlns.com/foaf/0.1/" />
              <Import>ex:ont2</Import>
              <Annotation>
                <Annotation>
                  <AnnotationProperty IRI="http://purl.org/dc/elements/1.1/description" />
                  <Literal>nested annotation</Literal>
                </Annotation>
                <AnnotationProperty IRI="http://purl.org/dc/elements/1.1/description" />
                <Literal>annotation</Literal>
              </Annotation>
              <Declaration>
                <Class IRI="http://xmlns.com/foaf/0.1/Person" />
              </Declaration>
              <Declaration>
                <Class IRI="http://xmlns.com/foaf/0.1/Organization" />
              </Declaration>
              <Declaration>
                <ObjectProperty IRI="http://xmlns.com/foaf/0.1/knows" />
              </Declaration>
              <Declaration>
                <DataProperty IRI="http://xmlns.com/foaf/0.1/age" />
              </Declaration>
              <Declaration>
                <AnnotationProperty IRI="http://purl.org/dc/elements/1.1/description" />
              </Declaration>
              <Declaration>
                <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#comment" />
              </Declaration>
              <Declaration>
                <NamedIndividual IRI="ex:Mark" />
              </Declaration>
              <Declaration>
                <NamedIndividual IRI="ex:Steve" />
              </Declaration>
              <DisjointClasses>
                <Class IRI="http://xmlns.com/foaf/0.1/Person" />
                <Class IRI="http://xmlns.com/foaf/0.1/Organization" />
              </DisjointClasses>
              <AsymmetricObjectProperty>
                <ObjectProperty IRI="http://xmlns.com/foaf/0.1/knows" />
              </AsymmetricObjectProperty>
              <DataPropertyDomain>
                <DataProperty IRI="http://xmlns.com/foaf/0.1/age" />
                <Class IRI="http://xmlns.com/foaf/0.1/Person" />
              </DataPropertyDomain>
              <DatatypeDefinition>
                <Datatype IRI="ex:length6to10" />
                <DatatypeRestriction>
                  <Datatype IRI="http://www.w3.org/2001/XMLSchema#string" />
                  <FacetRestriction facet="http://www.w3.org/2001/XMLSchema#minLength">
                    <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#int">6</Literal>
                  </FacetRestriction>
                  <FacetRestriction facet="http://www.w3.org/2001/XMLSchema#maxLength">
                    <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#int">10</Literal>
                  </FacetRestriction>
                </DatatypeRestriction>
              </DatatypeDefinition>
              <HasKey>
                <Class IRI="http://xmlns.com/foaf/0.1/Agent" />
                <ObjectProperty IRI="http://xmlns.com/foaf/0.1/knows" />
                <DataProperty IRI="http://xmlns.com/foaf/0.1/age" />
              </HasKey>
              <ObjectPropertyAssertion>
                <ObjectProperty IRI="http://xmlns.com/foaf/0.1/knows" />
                <NamedIndividual IRI="ex:Mark" />
                <NamedIndividual IRI="ex:Steve" />
              </ObjectPropertyAssertion>
              <AnnotationAssertion>
                <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#comment" />
                <IRI>ex:Mark</IRI>
                <Literal>This is Mark</Literal>
              </AnnotationAssertion>
              <DLSafeRule>
                <Annotation>
                  <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#label" />
                  <Literal>SWRL1</Literal>
                </Annotation>
                <Annotation>
                  <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#comment" />
                  <Literal>This is a test SWRL rule</Literal>
                </Annotation>
                <Body>
                  <ClassAtom>
                    <Class IRI="http://xmlns.com/foaf/0.1/Person" />
                    <Variable IRI="urn:swrl:var#P" />
                  </ClassAtom>
                </Body>
                <Head>
                  <ClassAtom>
                    <Class IRI="http://xmlns.com/foaf/0.1/Agent" />
                    <Variable IRI="urn:swrl:var#P" />
                  </ClassAtom>
                </Head>
              </DLSafeRule>
            </Ontology>
            """);

        Assert.IsNotNull(ontology);
        Assert.IsTrue(string.Equals(ontology.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.IsNotNull(ontology.Prefixes);
        Assert.HasCount(6, ontology.Prefixes);
        Assert.IsNotNull(ontology.Imports);
        Assert.HasCount(1, ontology.Imports);
        Assert.IsNotNull(ontology.Annotations);
        Assert.HasCount(1, ontology.Annotations);
        Assert.IsNotNull(ontology.DeclarationAxioms);
        Assert.HasCount(8, ontology.DeclarationAxioms);
        Assert.IsNotNull(ontology.ClassAxioms);
        Assert.HasCount(1, ontology.ClassAxioms);
        Assert.IsNotNull(ontology.ObjectPropertyAxioms);
        Assert.HasCount(1, ontology.ObjectPropertyAxioms);
        Assert.IsNotNull(ontology.DataPropertyAxioms);
        Assert.HasCount(1, ontology.DataPropertyAxioms);
        Assert.IsNotNull(ontology.DatatypeDefinitionAxioms);
        Assert.HasCount(1, ontology.DatatypeDefinitionAxioms);
        Assert.IsNotNull(ontology.KeyAxioms);
        Assert.HasCount(1, ontology.KeyAxioms);
        Assert.IsNotNull(ontology.AssertionAxioms);
        Assert.HasCount(1, ontology.AssertionAxioms);
        Assert.IsNotNull(ontology.AnnotationAxioms);
        Assert.HasCount(1, ontology.AnnotationAxioms);
        Assert.IsNotNull(ontology.Rules);
        Assert.HasCount(1, ontology.Rules);
    }

    [TestMethod]
    public async Task ShouldConvertOntologyWithPrefixAndImportAndAnnotationToGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:ont" versionIRI="ex:ont/v1">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Import>ex:ont2</Import>
              <Annotation>
                <Annotation>
                  <AnnotationProperty IRI="http://purl.org/dc/elements/1.1/description" />
                  <Literal>nested annotation</Literal>
                </Annotation>
                <AnnotationProperty IRI="http://www.w3.org/2002/07/owl#versionInfo" />
                <Literal>v1.0</Literal>
              </Annotation>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(new Uri("ex:ont")));
        Assert.AreEqual(11, graph.TriplesCount);
        Assert.AreEqual(1, graph[new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY, null].TriplesCount);
        Assert.AreEqual(1, graph[new RDFResource("ex:ont"), RDFVocabulary.OWL.VERSION_IRI, new RDFResource("ex:ont/v1"), null].TriplesCount);
        Assert.AreEqual(1, graph[new RDFResource("ex:ont"), RDFVocabulary.OWL.IMPORTS, new RDFResource("ex:ont2"), null].TriplesCount);
        Assert.AreEqual(1, graph[new RDFResource("ex:ont"), RDFVocabulary.OWL.VERSION_INFO, null, new RDFPlainLiteral("v1.0")].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.OWL.VERSION_INFO, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ANNOTATION_PROPERTY, null].TriplesCount);
        //Annotations
        Assert.AreEqual(1, graph[RDFVocabulary.DC.DESCRIPTION, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ANNOTATION_PROPERTY, null].TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.AXIOM, null].TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.OWL.ANNOTATED_SOURCE, new RDFResource("ex:ont"), null].TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.OWL.ANNOTATED_PROPERTY, RDFVocabulary.OWL.VERSION_INFO, null].TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.OWL.ANNOTATED_TARGET, null, new RDFPlainLiteral("v1.0")].TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.DC.DESCRIPTION, null, new RDFPlainLiteral("nested annotation")].TriplesCount);
    }

    [TestMethod]
    public async Task ShouldConvertOntologyWithDeclarationToGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:ont">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Declaration>
                <AnnotationProperty IRI="http://purl.org/dc/elements/1.1/description" />
              </Declaration>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();

        Assert.IsNotNull(graph);
        Assert.AreEqual(2, graph.TriplesCount);
        Assert.AreEqual(1, graph[new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY, null].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.DC.DESCRIPTION, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ANNOTATION_PROPERTY, null].TriplesCount);
    }

    [TestMethod]
    public async Task ShouldConvertOntologyWithClassAxiomToGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:ont">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <SubClassOf>
                <Class IRI="http://xmlns.com/foaf/0.1/Person" />
                <Class IRI="http://xmlns.com/foaf/0.1/Agent" />
              </SubClassOf>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();

        Assert.IsNotNull(graph);
        Assert.AreEqual(4, graph.TriplesCount);
        Assert.AreEqual(1, graph[new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY, null].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.FOAF.PERSON, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS, null].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.FOAF.AGENT, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS, null].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.FOAF.PERSON, RDFVocabulary.RDFS.SUB_CLASS_OF, RDFVocabulary.FOAF.AGENT, null].TriplesCount);
    }

    [TestMethod]
    public async Task ShouldConvertOntologyWithObjectPropertyAxiomToGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:ont">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <SubObjectPropertyOf>
                <ObjectProperty IRI="http://xmlns.com/foaf/0.1/knows" />
                <ObjectProperty IRI="http://xmlns.com/foaf/0.1/member" />
              </SubObjectPropertyOf>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();

        Assert.IsNotNull(graph);
        Assert.AreEqual(4, graph.TriplesCount);
        Assert.AreEqual(1, graph[new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY, null].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.FOAF.KNOWS, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.OBJECT_PROPERTY, null].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.FOAF.MEMBER, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.OBJECT_PROPERTY, null].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.FOAF.KNOWS, RDFVocabulary.RDFS.SUB_PROPERTY_OF, RDFVocabulary.FOAF.MEMBER, null].TriplesCount);
    }

    [TestMethod]
    public async Task ShouldConvertOntologyWithDataPropertyAxiomToGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:ont">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <SubDataPropertyOf>
                <DataProperty IRI="http://xmlns.com/foaf/0.1/age" />
                <DataProperty IRI="http://xmlns.com/foaf/0.1/name" />
              </SubDataPropertyOf>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();

        Assert.IsNotNull(graph);
        Assert.AreEqual(4, graph.TriplesCount);
        Assert.AreEqual(1, graph[new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY, null].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.FOAF.AGE, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.DATATYPE_PROPERTY, null].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.FOAF.NAME, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.DATATYPE_PROPERTY, null].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.FOAF.AGE, RDFVocabulary.RDFS.SUB_PROPERTY_OF, RDFVocabulary.FOAF.NAME, null].TriplesCount);
    }

    [TestMethod]
    public async Task ShouldConvertOntologyWithDatatypeDefinitionAxiomToGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <Ontology>
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Prefix name="rdfs" IRI="http://www.w3.org/2000/01/rdf-schema#" />
              <Prefix name="rdf" IRI="http://www.w3.org/1999/02/22-rdf-syntax-ns#" />
              <Prefix name="xsd" IRI="http://www.w3.org/2001/XMLSchema#" />
              <Prefix name="xml" IRI="http://www.w3.org/XML/1998/namespace" />
              <DatatypeDefinition>
                <Datatype IRI="ex:length6to10" />
                <DatatypeRestriction>
                  <Datatype IRI="http://www.w3.org/2001/XMLSchema#string" />
                  <FacetRestriction facet="http://www.w3.org/2001/XMLSchema#minLength">
                    <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#int">6</Literal>
                  </FacetRestriction>
                  <FacetRestriction facet="http://www.w3.org/2001/XMLSchema#maxLength">
                    <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#int">10</Literal>
                  </FacetRestriction>
                </DatatypeRestriction>
              </DatatypeDefinition>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.AreEqual(15, graph.TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY, null].TriplesCount);
        Assert.AreEqual(1, graph[new RDFResource("ex:length6to10"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.DATATYPE, null].TriplesCount);
        Assert.AreEqual(1, graph[new RDFResource("ex:length6to10"), RDFVocabulary.OWL.EQUIVALENT_CLASS, null, null].TriplesCount);
        Assert.AreEqual(3, graph[null, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.DATATYPE, null].TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.OWL.ON_DATATYPE, RDFVocabulary.XSD.STRING, null].TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.OWL.WITH_RESTRICTIONS, null, null].TriplesCount);
        Assert.AreEqual(2, graph[null, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.LIST, null].TriplesCount);
        Assert.AreEqual(2, graph[null, RDFVocabulary.RDF.FIRST, null, null].TriplesCount);
        Assert.AreEqual(2, graph[null, RDFVocabulary.RDF.REST, null, null].TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.XSD.MIN_LENGTH, null, new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT)].TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.XSD.MAX_LENGTH, null, new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT)].TriplesCount);
    }

    [TestMethod]
    public async Task ShouldConvertOntologyWithHasKeyAxiomToGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" xmlns:foaf="http://xmlns.com/foaf/0.1/" ontologyIRI="ex:ont">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Prefix name="foaf" IRI="http://xmlns.com/foaf/0.1/" />
              <HasKey>
                <Class abbreviatedIRI="foaf:Person" />
                <ObjectProperty IRI="http://xmlns.com/foaf/0.1/knows" />
                <DataProperty abbreviatedIRI="foaf:name" />
              </HasKey>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();

        Assert.IsNotNull(graph);
        Assert.AreEqual(11, graph.TriplesCount);
        Assert.AreEqual(1, graph[new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY, null].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.FOAF.PERSON, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS, null].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.FOAF.KNOWS, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.OBJECT_PROPERTY, null].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.FOAF.NAME, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.DATATYPE_PROPERTY, null].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.FOAF.PERSON, RDFVocabulary.OWL.HAS_KEY, null, null].TriplesCount);
        Assert.AreEqual(2, graph[null, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.LIST, null].TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.RDF.FIRST, RDFVocabulary.FOAF.KNOWS, null].TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.RDF.FIRST, RDFVocabulary.FOAF.NAME, null].TriplesCount);
        Assert.AreEqual(2, graph[null, RDFVocabulary.RDF.REST, null, null].TriplesCount);
    }

    [TestMethod]
    public async Task ShouldConvertOntologyWithAssertionAxiomToGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" xmlns:foaf="http://xmlns.com/foaf/0.1/" ontologyIRI="ex:ont">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Prefix name="foaf" IRI="http://xmlns.com/foaf/0.1/" />
              <ObjectPropertyAssertion>
                <ObjectInverseOf>
                  <ObjectProperty abbreviatedIRI="foaf:knows" />
                </ObjectInverseOf>
                <AnonymousIndividual nodeID="Alice" />
                <NamedIndividual IRI="ex:Bob" />
              </ObjectPropertyAssertion>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();

        Assert.IsNotNull(graph);
        Assert.AreEqual(4, graph.TriplesCount);
        Assert.AreEqual(1, graph[new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY, null].TriplesCount);
        Assert.AreEqual(1, graph[new RDFResource("ex:Bob"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.NAMED_INDIVIDUAL, null].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.FOAF.KNOWS, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.OBJECT_PROPERTY, null].TriplesCount);
        Assert.AreEqual(1, graph[new RDFResource("ex:Bob"), RDFVocabulary.FOAF.KNOWS, new RDFResource("bnode:Alice"), null].TriplesCount);
    }

    [TestMethod]
    public async Task ShouldConvertOntologyWithAnnotationAxiomToGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" xmlns:foaf="http://xmlns.com/foaf/0.1/" ontologyIRI="ex:ont">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Prefix name="foaf" IRI="http://xmlns.com/foaf/0.1/" />
              <AnnotationAssertion>
                <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#comment" />
                <IRI>http://xmlns.com/foaf/0.1/age</IRI>
                <Literal xml:lang="en-US">States the age of a person</Literal>    
              </AnnotationAssertion>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();

        Assert.IsNotNull(graph);
        Assert.AreEqual(3, graph.TriplesCount);
        Assert.AreEqual(1, graph[new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY, null].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.RDFS.COMMENT, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ANNOTATION_PROPERTY, null].TriplesCount);
        Assert.AreEqual(1, graph[RDFVocabulary.FOAF.AGE, RDFVocabulary.RDFS.COMMENT, null, new RDFPlainLiteral("States the age of a person", "en-US")].TriplesCount);
    }

    [TestMethod]
    public async Task ShouldConvertOntologyWithRuleToGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:ont">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Declaration>
                <Class IRI="http://xmlns.com/foaf/0.1/Person" />
              </Declaration>
              <Declaration>
                <Class IRI="http://xmlns.com/foaf/0.1/Agent" />
              </Declaration>
              <Declaration>
                <DataProperty IRI="http://xmlns.com/foaf/0.1/name" />
              </Declaration>
              <DLSafeRule>
                <Annotation>
                  <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#label" />
                  <Literal>SWRL1</Literal>
                </Annotation>
                <Annotation>
                  <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#comment" />
                  <Literal>This is a test SWRL rule</Literal>
                </Annotation>
                <Body>
                  <ClassAtom>
                    <Class IRI="http://xmlns.com/foaf/0.1/Person" />
                    <Variable IRI="urn:swrl:var#P" />
                  </ClassAtom>
                  <DataPropertyAtom>
                    <DataProperty IRI="http://xmlns.com/foaf/0.1/name" />
                    <Variable IRI="urn:swrl:var#P" />
                    <Variable IRI="urn:swrl:var#N" />
                  </DataPropertyAtom>
                  <AnnotationPropertyAtom>
                    <DataProperty IRI="http://xmlns.com/foaf/0.1/name" />
                    <Variable IRI="urn:swrl:var#P" />
                    <Variable IRI="urn:swrl:var#N" />
                  </AnnotationPropertyAtom>
                  <BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#containsIgnoreCase">
                    <Variable IRI="urn:swrl:var#N" />
                    <Literal>mark</Literal>
                  </BuiltInAtom>
                </Body>
                <Head>
                  <ClassAtom>
                    <Class IRI="http://xmlns.com/foaf/0.1/Agent" />
                    <Variable IRI="urn:swrl:var#P" />
                  </ClassAtom>
                </Head>
              </DLSafeRule>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();

        Assert.IsNotNull(graph);
        Assert.AreEqual(56, graph.TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.RDF.TYPE, RDFVocabulary.SWRL.IMP, null].TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.SWRL.BODY, null, null].TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.SWRL.HEAD, null, null].TriplesCount);
        Assert.AreEqual(2, graph[null, RDFVocabulary.RDF.TYPE, RDFVocabulary.SWRL.CLASS_ATOM, null].TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.RDF.TYPE, RDFVocabulary.SWRL.DATAVALUED_PROPERTY_ATOM, null].TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.RDF.TYPE, SWRLAnnotationPropertyAtom.AnnotationPropertyAtomIRI, null].TriplesCount);
        Assert.AreEqual(1, graph[null, RDFVocabulary.RDF.TYPE, RDFVocabulary.SWRL.BUILTIN_ATOM, null].TriplesCount);
        Assert.AreEqual(2, graph[null, RDFVocabulary.RDF.TYPE, RDFVocabulary.SWRL.VARIABLE, null].TriplesCount);
        Assert.AreEqual(5, graph[null, RDFVocabulary.RDF.TYPE, RDFVocabulary.SWRL.ATOMLIST, null].TriplesCount);
    }

    [TestMethod]
    public void ShouldSerializeOntologyWithIgnoredImportKnowledge()
    {
        //The version IRI is written with the standard versionIRI attribute of OWL2/XML (it used to be the OWLSharp-specific ontologyVersion)
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.Prefixes.Add(
            new OWLPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.FOAF.PREFIX)));
        ontology.Imports.Add(
            new OWLImport(new RDFResource("ex:ont2")));
        ontology.Annotations.Add(
            new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("annotation")))
            {
                Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("nested annotation")))
            });
        ontology.DeclarationAxioms.AddRange(
        [ new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
            new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)),
            new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
            new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT)) { IsImport=true },
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Steve"))) ]);
        ontology.ClassAxioms.Add(
            new OWLDisjointClasses([new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)]));
        ontology.ClassAxioms.Add(
            new OWLDisjointClasses([new OWLClass(RDFVocabulary.FOAF.ORGANIZATION), new OWLClass(RDFVocabulary.FOAF.PERSON)]) { IsImport=true });
        ontology.ObjectPropertyAxioms.Add(
            new OWLAsymmetricObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)));
        ontology.DataPropertyAxioms.Add(
            new OWLDataPropertyDomain(new OWLDataProperty(RDFVocabulary.FOAF.AGE), new OWLClass(RDFVocabulary.FOAF.PERSON)));
        ontology.DatatypeDefinitionAxioms.Add(
            new OWLDatatypeDefinition(
                new OWLDatatype(new RDFResource("ex:length6to10")),
                new OWLDatatypeRestriction(
                    new OWLDatatype(RDFVocabulary.XSD.STRING),
                    [ new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MIN_LENGTH),
                        new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MAX_LENGTH) ])));
        ontology.KeyAxioms.Add(
            new OWLHasKey(
                new OWLClass(RDFVocabulary.FOAF.AGENT),
                [new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)]));
        ontology.AssertionAxioms.Add(
            new OWLObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLNamedIndividual(new RDFResource("ex:Mark")), new OWLNamedIndividual(new RDFResource("ex:Steve"))));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:Mark"), new OWLLiteral(new RDFPlainLiteral("This is Mark"))));
        ontology.Rules.Add(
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
                }));
        ontology.Rules.Add(new SWRLRule { IsImport=true });

        string serializedXML = OWLSerializer.SerializeOntology(ontology);

        Assert.IsTrue(string.Equals(serializedXML.ReplaceLineEndings(),
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" xmlns:rdfs="http://www.w3.org/2000/01/rdf-schema#" xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#" xmlns:xsd="http://www.w3.org/2001/XMLSchema#" xmlns:foaf="http://xmlns.com/foaf/0.1/" ontologyIRI="ex:ont" versionIRI="ex:ont/v1">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Prefix name="rdfs" IRI="http://www.w3.org/2000/01/rdf-schema#" />
              <Prefix name="rdf" IRI="http://www.w3.org/1999/02/22-rdf-syntax-ns#" />
              <Prefix name="xsd" IRI="http://www.w3.org/2001/XMLSchema#" />
              <Prefix name="xml" IRI="http://www.w3.org/XML/1998/namespace" />
              <Prefix name="foaf" IRI="http://xmlns.com/foaf/0.1/" />
              <Import>ex:ont2</Import>
              <Annotation>
                <Annotation>
                  <AnnotationProperty IRI="http://purl.org/dc/elements/1.1/description" />
                  <Literal>nested annotation</Literal>
                </Annotation>
                <AnnotationProperty IRI="http://purl.org/dc/elements/1.1/description" />
                <Literal>annotation</Literal>
              </Annotation>
              <Declaration>
                <Class IRI="http://xmlns.com/foaf/0.1/Person" />
              </Declaration>
              <Declaration>
                <Class IRI="http://xmlns.com/foaf/0.1/Organization" />
              </Declaration>
              <Declaration>
                <ObjectProperty IRI="http://xmlns.com/foaf/0.1/knows" />
              </Declaration>
              <Declaration>
                <DataProperty IRI="http://xmlns.com/foaf/0.1/age" />
              </Declaration>
              <Declaration>
                <AnnotationProperty IRI="http://purl.org/dc/elements/1.1/description" />
              </Declaration>
              <Declaration>
                <NamedIndividual IRI="ex:Mark" />
              </Declaration>
              <Declaration>
                <NamedIndividual IRI="ex:Steve" />
              </Declaration>
              <DisjointClasses>
                <Class IRI="http://xmlns.com/foaf/0.1/Person" />
                <Class IRI="http://xmlns.com/foaf/0.1/Organization" />
              </DisjointClasses>
              <AsymmetricObjectProperty>
                <ObjectProperty IRI="http://xmlns.com/foaf/0.1/knows" />
              </AsymmetricObjectProperty>
              <DataPropertyDomain>
                <DataProperty IRI="http://xmlns.com/foaf/0.1/age" />
                <Class IRI="http://xmlns.com/foaf/0.1/Person" />
              </DataPropertyDomain>
              <DatatypeDefinition>
                <Datatype IRI="ex:length6to10" />
                <DatatypeRestriction>
                  <Datatype IRI="http://www.w3.org/2001/XMLSchema#string" />
                  <FacetRestriction facet="http://www.w3.org/2001/XMLSchema#minLength">
                    <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#int">6</Literal>
                  </FacetRestriction>
                  <FacetRestriction facet="http://www.w3.org/2001/XMLSchema#maxLength">
                    <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#int">10</Literal>
                  </FacetRestriction>
                </DatatypeRestriction>
              </DatatypeDefinition>
              <HasKey>
                <Class IRI="http://xmlns.com/foaf/0.1/Agent" />
                <ObjectProperty IRI="http://xmlns.com/foaf/0.1/knows" />
              </HasKey>
              <ObjectPropertyAssertion>
                <ObjectProperty IRI="http://xmlns.com/foaf/0.1/knows" />
                <NamedIndividual IRI="ex:Mark" />
                <NamedIndividual IRI="ex:Steve" />
              </ObjectPropertyAssertion>
              <AnnotationAssertion>
                <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#comment" />
                <IRI>ex:Mark</IRI>
                <Literal>This is Mark</Literal>
              </AnnotationAssertion>
              <DLSafeRule>
                <Annotation>
                  <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#label" />
                  <Literal>SWRL1</Literal>
                </Annotation>
                <Annotation>
                  <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#comment" />
                  <Literal>This is a test SWRL rule</Literal>
                </Annotation>
                <Body>
                  <ClassAtom>
                    <Class IRI="http://xmlns.com/foaf/0.1/Person" />
                    <Variable IRI="urn:swrl:var#P" />
                  </ClassAtom>
                </Body>
                <Head>
                  <ClassAtom>
                    <Class IRI="http://xmlns.com/foaf/0.1/Agent" />
                    <Variable IRI="urn:swrl:var#P" />
                  </ClassAtom>
                </Head>
              </DLSafeRule>
            </Ontology>
            """.ReplaceLineEndings(), StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldSerializeOntologyWithIgnoredInferredKnowledgeAsync()
    {
        //The version IRI is written with the standard versionIRI attribute of OWL2/XML (it used to be the OWLSharp-specific ontologyVersion)
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.Prefixes.Add(
            new OWLPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.FOAF.PREFIX)));
        ontology.Imports.Add(
            new OWLImport(new RDFResource("ex:ont2")));
        ontology.Annotations.Add(
            new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("annotation")))
            {
                Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("nested annotation")))
            });
        ontology.DeclarationAxioms.AddRange(
        [ new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
            new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)),
            new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
            new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT)) { IsInference=true },
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Steve"))) ]);
        ontology.ClassAxioms.Add(
            new OWLDisjointClasses([new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)]));
        ontology.ClassAxioms.Add(
            new OWLDisjointClasses([new OWLClass(RDFVocabulary.FOAF.ORGANIZATION), new OWLClass(RDFVocabulary.FOAF.PERSON)]) { IsInference=true });
        ontology.ObjectPropertyAxioms.Add(
            new OWLAsymmetricObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)));
        ontology.DataPropertyAxioms.Add(
            new OWLDataPropertyDomain(new OWLDataProperty(RDFVocabulary.FOAF.AGE), new OWLClass(RDFVocabulary.FOAF.PERSON)));
        ontology.DatatypeDefinitionAxioms.Add(
            new OWLDatatypeDefinition(
                new OWLDatatype(new RDFResource("ex:length6to10")),
                new OWLDatatypeRestriction(
                    new OWLDatatype(RDFVocabulary.XSD.STRING),
                    [ new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MIN_LENGTH),
                        new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MAX_LENGTH) ])));
        ontology.KeyAxioms.Add(
            new OWLHasKey(
                new OWLClass(RDFVocabulary.FOAF.AGENT),
                [new OWLDataProperty(RDFVocabulary.FOAF.AGE)]));
        ontology.AssertionAxioms.Add(
            new OWLObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLNamedIndividual(new RDFResource("ex:Mark")), new OWLNamedIndividual(new RDFResource("ex:Steve"))));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:Mark"), new OWLLiteral(new RDFPlainLiteral("This is Mark"))));
        ontology.Rules.Add(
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
                }));

        MemoryStream stream = new MemoryStream();
        await ontology.ToStreamAsync(OWLEnums.OWLFormats.OWL2XML, stream, false);
        using StreamReader reader = new StreamReader(new MemoryStream(stream.ToArray()));
        Assert.IsTrue(string.Equals((await reader.ReadToEndAsync(TestContext.CancellationToken)).ReplaceLineEndings(),
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" xmlns:rdfs="http://www.w3.org/2000/01/rdf-schema#" xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#" xmlns:xsd="http://www.w3.org/2001/XMLSchema#" xmlns:foaf="http://xmlns.com/foaf/0.1/" ontologyIRI="ex:ont" versionIRI="ex:ont/v1">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Prefix name="rdfs" IRI="http://www.w3.org/2000/01/rdf-schema#" />
              <Prefix name="rdf" IRI="http://www.w3.org/1999/02/22-rdf-syntax-ns#" />
              <Prefix name="xsd" IRI="http://www.w3.org/2001/XMLSchema#" />
              <Prefix name="xml" IRI="http://www.w3.org/XML/1998/namespace" />
              <Prefix name="foaf" IRI="http://xmlns.com/foaf/0.1/" />
              <Import>ex:ont2</Import>
              <Annotation>
                <Annotation>
                  <AnnotationProperty IRI="http://purl.org/dc/elements/1.1/description" />
                  <Literal>nested annotation</Literal>
                </Annotation>
                <AnnotationProperty IRI="http://purl.org/dc/elements/1.1/description" />
                <Literal>annotation</Literal>
              </Annotation>
              <Declaration>
                <Class IRI="http://xmlns.com/foaf/0.1/Person" />
              </Declaration>
              <Declaration>
                <Class IRI="http://xmlns.com/foaf/0.1/Organization" />
              </Declaration>
              <Declaration>
                <ObjectProperty IRI="http://xmlns.com/foaf/0.1/knows" />
              </Declaration>
              <Declaration>
                <DataProperty IRI="http://xmlns.com/foaf/0.1/age" />
              </Declaration>
              <Declaration>
                <AnnotationProperty IRI="http://purl.org/dc/elements/1.1/description" />
              </Declaration>
              <Declaration>
                <NamedIndividual IRI="ex:Mark" />
              </Declaration>
              <Declaration>
                <NamedIndividual IRI="ex:Steve" />
              </Declaration>
              <DisjointClasses>
                <Class IRI="http://xmlns.com/foaf/0.1/Person" />
                <Class IRI="http://xmlns.com/foaf/0.1/Organization" />
              </DisjointClasses>
              <AsymmetricObjectProperty>
                <ObjectProperty IRI="http://xmlns.com/foaf/0.1/knows" />
              </AsymmetricObjectProperty>
              <DataPropertyDomain>
                <DataProperty IRI="http://xmlns.com/foaf/0.1/age" />
                <Class IRI="http://xmlns.com/foaf/0.1/Person" />
              </DataPropertyDomain>
              <DatatypeDefinition>
                <Datatype IRI="ex:length6to10" />
                <DatatypeRestriction>
                  <Datatype IRI="http://www.w3.org/2001/XMLSchema#string" />
                  <FacetRestriction facet="http://www.w3.org/2001/XMLSchema#minLength">
                    <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#int">6</Literal>
                  </FacetRestriction>
                  <FacetRestriction facet="http://www.w3.org/2001/XMLSchema#maxLength">
                    <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#int">10</Literal>
                  </FacetRestriction>
                </DatatypeRestriction>
              </DatatypeDefinition>
              <HasKey>
                <Class IRI="http://xmlns.com/foaf/0.1/Agent" />
                <DataProperty IRI="http://xmlns.com/foaf/0.1/age" />
              </HasKey>
              <ObjectPropertyAssertion>
                <ObjectProperty IRI="http://xmlns.com/foaf/0.1/knows" />
                <NamedIndividual IRI="ex:Mark" />
                <NamedIndividual IRI="ex:Steve" />
              </ObjectPropertyAssertion>
              <AnnotationAssertion>
                <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#comment" />
                <IRI>ex:Mark</IRI>
                <Literal>This is Mark</Literal>
              </AnnotationAssertion>
              <DLSafeRule>
                <Annotation>
                  <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#label" />
                  <Literal>SWRL1</Literal>
                </Annotation>
                <Annotation>
                  <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#comment" />
                  <Literal>This is a test SWRL rule</Literal>
                </Annotation>
                <Body>
                  <ClassAtom>
                    <Class IRI="http://xmlns.com/foaf/0.1/Person" />
                    <Variable IRI="urn:swrl:var#P" />
                  </ClassAtom>
                </Body>
                <Head>
                  <ClassAtom>
                    <Class IRI="http://xmlns.com/foaf/0.1/Agent" />
                    <Variable IRI="urn:swrl:var#P" />
                  </ClassAtom>
                </Head>
              </DLSafeRule>
            </Ontology>
            """.ReplaceLineEndings(), StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldWriteOntologyToFileAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.Prefixes.Add(
            new OWLPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.FOAF.PREFIX)));
        ontology.Imports.Add(
            new OWLImport(new RDFResource("ex:ont2")));
        ontology.Annotations.Add(
            new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("annotation")))
            {
                Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("nested annotation")))
            });
        ontology.DeclarationAxioms.AddRange(
        [ new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
            new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)),
            new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
            new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT)),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Steve"))) ]);
        ontology.ClassAxioms.Add(
            new OWLDisjointClasses([ new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION) ]));
        ontology.ObjectPropertyAxioms.Add(
            new OWLAsymmetricObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)));
        ontology.DataPropertyAxioms.Add(
            new OWLDataPropertyDomain(new OWLDataProperty(RDFVocabulary.FOAF.AGE), new OWLClass(RDFVocabulary.FOAF.PERSON)));
        ontology.DatatypeDefinitionAxioms.Add(
            new OWLDatatypeDefinition(
                new OWLDatatype(new RDFResource("ex:length6to10")),
                new OWLDatatypeRestriction(
                    new OWLDatatype(RDFVocabulary.XSD.STRING),
                    [ new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MIN_LENGTH),
                        new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MAX_LENGTH) ])));
        ontology.KeyAxioms.Add(
            new OWLHasKey(
                new OWLClass(RDFVocabulary.FOAF.AGENT),
                [ new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS) ]));
        ontology.AssertionAxioms.Add(
            new OWLObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLNamedIndividual(new RDFResource("ex:Mark")), new OWLNamedIndividual(new RDFResource("ex:Steve"))));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT),new RDFResource("ex:Mark"),new OWLLiteral(new RDFPlainLiteral("This is Mark"))));

        //Write to file
        await ontology.ToFileAsync(OWLEnums.OWLFormats.OWL2XML, Path.Combine(Environment.CurrentDirectory, "OWLOntologyTest_ShouldWriteOntologyToFileAsync.owx"));
        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "OWLOntologyTest_ShouldWriteOntologyToFileAsync.owx")));

        //Read from file and deserialize to test content
        OWLOntology ontology2 = OWLSerializer.DeserializeOntology(
            await File.ReadAllTextAsync(Path.Combine(Environment.CurrentDirectory, "OWLOntologyTest_ShouldWriteOntologyToFileAsync.owx"), TestContext.CancellationToken));

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.IsNotNull(ontology2.Prefixes);
        Assert.HasCount(6, ontology2.Prefixes);
        Assert.IsNotNull(ontology2.Imports);
        Assert.HasCount(1, ontology2.Imports);
        Assert.IsNotNull(ontology2.Annotations);
        Assert.HasCount(1, ontology2.Annotations);
        Assert.IsNotNull(ontology2.DeclarationAxioms);
        Assert.HasCount(8, ontology2.DeclarationAxioms);
        Assert.IsNotNull(ontology2.ClassAxioms);
        Assert.HasCount(1, ontology2.ClassAxioms);
        Assert.IsNotNull(ontology2.ObjectPropertyAxioms);
        Assert.HasCount(1, ontology2.ObjectPropertyAxioms);
        Assert.IsNotNull(ontology2.DataPropertyAxioms);
        Assert.HasCount(1, ontology2.DataPropertyAxioms);
        Assert.IsNotNull(ontology2.DatatypeDefinitionAxioms);
        Assert.HasCount(1, ontology2.DatatypeDefinitionAxioms);
        Assert.IsNotNull(ontology2.KeyAxioms);
        Assert.HasCount(1, ontology2.KeyAxioms);
        Assert.IsNotNull(ontology2.AssertionAxioms);
        Assert.HasCount(1, ontology2.AssertionAxioms);
        Assert.IsNotNull(ontology2.AnnotationAxioms);
        Assert.HasCount(1, ontology2.AnnotationAxioms);
    }

    [TestMethod]
    public async Task ShouldWriteOntologyToFileWithIgnoredImportKnowledgeAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.Prefixes.Add(
            new OWLPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.FOAF.PREFIX)));
        ontology.Imports.Add(
            new OWLImport(new RDFResource("ex:ont2")));
        ontology.Annotations.Add(
            new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("annotation")))
            {
                Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("nested annotation")))
            });
        ontology.DeclarationAxioms.AddRange(
        [ new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
            new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)),
            new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
            new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT)) { IsImport=true },
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Steve"))) ]);
        ontology.ClassAxioms.Add(
            new OWLDisjointClasses([new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)]));
        ontology.ObjectPropertyAxioms.Add(
            new OWLAsymmetricObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)));
        ontology.DataPropertyAxioms.Add(
            new OWLDataPropertyDomain(new OWLDataProperty(RDFVocabulary.FOAF.AGE), new OWLClass(RDFVocabulary.FOAF.PERSON)));
        ontology.DatatypeDefinitionAxioms.Add(
            new OWLDatatypeDefinition(
                new OWLDatatype(new RDFResource("ex:length6to10")),
                new OWLDatatypeRestriction(
                    new OWLDatatype(RDFVocabulary.XSD.STRING),
                    [ new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MIN_LENGTH),
                        new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MAX_LENGTH) ])));
        ontology.KeyAxioms.Add(
            new OWLHasKey(
                new OWLClass(RDFVocabulary.FOAF.AGENT),
                [new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)]));
        ontology.KeyAxioms.Add(
            new OWLHasKey(
                new OWLClass(RDFVocabulary.FOAF.AGENT),
                [new OWLDataProperty(RDFVocabulary.FOAF.AGE)]));
        ontology.AssertionAxioms.Add(
            new OWLObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLNamedIndividual(new RDFResource("ex:Mark")), new OWLNamedIndividual(new RDFResource("ex:Steve"))));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:Mark"), new OWLLiteral(new RDFPlainLiteral("This is Mark"))));

        //Write to file
        await ontology.ToFileAsync(OWLEnums.OWLFormats.OWL2XML, Path.Combine(Environment.CurrentDirectory, "OWLOntologyTest_ShouldWriteOntologyToFileWithIgnoredImportKnwoledgeAsync.owx"));
        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "OWLOntologyTest_ShouldWriteOntologyToFileWithIgnoredImportKnwoledgeAsync.owx")));

        //Read from file and deserialize to test content
        OWLOntology ontology2 = OWLSerializer.DeserializeOntology(
            await File.ReadAllTextAsync(Path.Combine(Environment.CurrentDirectory, "OWLOntologyTest_ShouldWriteOntologyToFileWithIgnoredImportKnwoledgeAsync.owx"), TestContext.CancellationToken));

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.IsNotNull(ontology2.Prefixes);
        Assert.HasCount(6, ontology2.Prefixes);
        Assert.IsNotNull(ontology2.Imports);
        Assert.HasCount(1, ontology2.Imports);
        Assert.IsNotNull(ontology2.Annotations);
        Assert.HasCount(1, ontology2.Annotations);
        Assert.IsNotNull(ontology2.DeclarationAxioms);
        Assert.HasCount(7, ontology2.DeclarationAxioms);
        Assert.IsNotNull(ontology2.ClassAxioms);
        Assert.HasCount(1, ontology2.ClassAxioms);
        Assert.IsNotNull(ontology2.ObjectPropertyAxioms);
        Assert.HasCount(1, ontology2.ObjectPropertyAxioms);
        Assert.IsNotNull(ontology2.DataPropertyAxioms);
        Assert.HasCount(1, ontology2.DataPropertyAxioms);
        Assert.IsNotNull(ontology2.DatatypeDefinitionAxioms);
        Assert.HasCount(1, ontology2.DatatypeDefinitionAxioms);
        Assert.IsNotNull(ontology2.KeyAxioms);
        Assert.HasCount(2, ontology2.KeyAxioms);
        Assert.IsNotNull(ontology2.AssertionAxioms);
        Assert.HasCount(1, ontology2.AssertionAxioms);
        Assert.IsNotNull(ontology2.AnnotationAxioms);
        Assert.HasCount(1, ontology2.AnnotationAxioms);
    }

    [TestMethod]
    public async Task ShouldWriteOntologyToFileWithIgnoredInferredKnowledgeAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.Prefixes.Add(
            new OWLPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.FOAF.PREFIX)));
        ontology.Imports.Add(
            new OWLImport(new RDFResource("ex:ont2")));
        ontology.Annotations.Add(
            new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("annotation")))
            {
                Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("nested annotation")))
            });
        ontology.DeclarationAxioms.AddRange(
        [ new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
            new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)),
            new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
            new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT)) { IsInference=true },
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Steve"))) ]);
        ontology.ClassAxioms.Add(
            new OWLDisjointClasses([new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)]));
        ontology.ObjectPropertyAxioms.Add(
            new OWLAsymmetricObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)));
        ontology.DataPropertyAxioms.Add(
            new OWLDataPropertyDomain(new OWLDataProperty(RDFVocabulary.FOAF.AGE), new OWLClass(RDFVocabulary.FOAF.PERSON)));
        ontology.DatatypeDefinitionAxioms.Add(
            new OWLDatatypeDefinition(
                new OWLDatatype(new RDFResource("ex:length6to10")),
                new OWLDatatypeRestriction(
                    new OWLDatatype(RDFVocabulary.XSD.STRING),
                    [ new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MIN_LENGTH),
                        new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MAX_LENGTH) ])));
        ontology.KeyAxioms.Add(
            new OWLHasKey(
                new OWLClass(RDFVocabulary.FOAF.AGENT),
                [new OWLDataProperty(RDFVocabulary.FOAF.AGE)]));
        ontology.AssertionAxioms.Add(
            new OWLObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLNamedIndividual(new RDFResource("ex:Mark")), new OWLNamedIndividual(new RDFResource("ex:Steve"))));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:Mark"), new OWLLiteral(new RDFPlainLiteral("This is Mark"))));

        //Write to file
        await ontology.ToFileAsync(OWLEnums.OWLFormats.OWL2XML, Path.Combine(Environment.CurrentDirectory, "OWLOntologyTest_ShouldWriteOntologyToFileWithIgnoredInferredKnwoledgeAsync.owx"), false);
        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "OWLOntologyTest_ShouldWriteOntologyToFileWithIgnoredInferredKnwoledgeAsync.owx")));

        //Read from file and deserialize to test content
        OWLOntology ontology2 = OWLSerializer.DeserializeOntology(
            await File.ReadAllTextAsync(Path.Combine(Environment.CurrentDirectory, "OWLOntologyTest_ShouldWriteOntologyToFileWithIgnoredInferredKnwoledgeAsync.owx"), TestContext.CancellationToken));

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.IsNotNull(ontology2.Prefixes);
        Assert.HasCount(6, ontology2.Prefixes);
        Assert.IsNotNull(ontology2.Imports);
        Assert.HasCount(1, ontology2.Imports);
        Assert.IsNotNull(ontology2.Annotations);
        Assert.HasCount(1, ontology2.Annotations);
        Assert.IsNotNull(ontology2.DeclarationAxioms);
        Assert.HasCount(7, ontology2.DeclarationAxioms);
        Assert.IsNotNull(ontology2.ClassAxioms);
        Assert.HasCount(1, ontology2.ClassAxioms);
        Assert.IsNotNull(ontology2.ObjectPropertyAxioms);
        Assert.HasCount(1, ontology2.ObjectPropertyAxioms);
        Assert.IsNotNull(ontology2.DataPropertyAxioms);
        Assert.HasCount(1, ontology2.DataPropertyAxioms);
        Assert.IsNotNull(ontology2.DatatypeDefinitionAxioms);
        Assert.HasCount(1, ontology2.DatatypeDefinitionAxioms);
        Assert.IsNotNull(ontology2.KeyAxioms);
        Assert.HasCount(1, ontology2.KeyAxioms);
        Assert.IsNotNull(ontology2.AssertionAxioms);
        Assert.HasCount(1, ontology2.AssertionAxioms);
        Assert.IsNotNull(ontology2.AnnotationAxioms);
        Assert.HasCount(1, ontology2.AnnotationAxioms);
    }

    [TestMethod]
    public async Task ShouldThrowExceptionOnWritingOntologyToFileBecauseNullPathAsync()
        => await Assert.ThrowsExactlyAsync<OWLException>(() => new OWLOntology().ToFileAsync(OWLEnums.OWLFormats.OWL2XML, null));

    [TestMethod]
    public async Task ShouldThrowExceptionOnWritingOntologyToFileBecauseUncreatablePathAsync()
    {
        OWLException exception = await Assert.ThrowsExactlyAsync<OWLException>(() => new OWLOntology().ToFileAsync(OWLEnums.OWLFormats.OWL2XML,
            Path.Combine(Environment.CurrentDirectory, "OWLOntologyTest_NonExistentFolder", "ontology.owx")));

        Assert.StartsWith("Cannot write ontology to file because: ", exception.Message);
        Assert.IsInstanceOfType<IOException>(exception.InnerException);
    }

    [TestMethod]
    public async Task ShouldWriteOntologyToStreamAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.Prefixes.Add(
            new OWLPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.FOAF.PREFIX)));
        ontology.Imports.Add(
            new OWLImport(new RDFResource("ex:ont2")));
        ontology.Annotations.Add(
            new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("annotation")))
            {
                Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("nested annotation")))
            });
        ontology.DeclarationAxioms.AddRange(
        [ new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
            new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)),
            new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
            new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT)),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Steve"))) ]);
        ontology.ClassAxioms.Add(
            new OWLDisjointClasses([ new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION) ]));
        ontology.ObjectPropertyAxioms.Add(
            new OWLAsymmetricObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)));
        ontology.DataPropertyAxioms.Add(
            new OWLDataPropertyDomain(new OWLDataProperty(RDFVocabulary.FOAF.AGE), new OWLClass(RDFVocabulary.FOAF.PERSON)));
        ontology.DatatypeDefinitionAxioms.Add(
            new OWLDatatypeDefinition(
                new OWLDatatype(new RDFResource("ex:length6to10")),
                new OWLDatatypeRestriction(
                    new OWLDatatype(RDFVocabulary.XSD.STRING),
                    [ new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MIN_LENGTH),
                        new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MAX_LENGTH) ])));
        ontology.KeyAxioms.Add(
            new OWLHasKey(
                new OWLClass(RDFVocabulary.FOAF.AGENT),
                [ new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS) ]));
        ontology.AssertionAxioms.Add(
            new OWLObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLNamedIndividual(new RDFResource("ex:Mark")), new OWLNamedIndividual(new RDFResource("ex:Steve"))));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT),new RDFResource("ex:Mark"),new OWLLiteral(new RDFPlainLiteral("This is Mark"))));

        //Write to stream
        MemoryStream stream = new MemoryStream();
        await ontology.ToStreamAsync(OWLEnums.OWLFormats.OWL2XML, stream);

        //Read from stream and deserialize to test content
        string fileContent;
        using (StreamReader reader = new StreamReader(new MemoryStream(stream.ToArray())))
            fileContent = await reader.ReadToEndAsync(TestContext.CancellationToken);
        OWLOntology ontology2 = OWLSerializer.DeserializeOntology(fileContent);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.IsNotNull(ontology2.Prefixes);
        Assert.HasCount(6, ontology2.Prefixes);
        Assert.IsNotNull(ontology2.Imports);
        Assert.HasCount(1, ontology2.Imports);
        Assert.IsNotNull(ontology2.Annotations);
        Assert.HasCount(1, ontology2.Annotations);
        Assert.IsNotNull(ontology2.DeclarationAxioms);
        Assert.HasCount(8, ontology2.DeclarationAxioms);
        Assert.IsNotNull(ontology2.ClassAxioms);
        Assert.HasCount(1, ontology2.ClassAxioms);
        Assert.IsNotNull(ontology2.ObjectPropertyAxioms);
        Assert.HasCount(1, ontology2.ObjectPropertyAxioms);
        Assert.IsNotNull(ontology2.DataPropertyAxioms);
        Assert.HasCount(1, ontology2.DataPropertyAxioms);
        Assert.IsNotNull(ontology2.DatatypeDefinitionAxioms);
        Assert.HasCount(1, ontology2.DatatypeDefinitionAxioms);
        Assert.IsNotNull(ontology2.KeyAxioms);
        Assert.HasCount(1, ontology2.KeyAxioms);
        Assert.IsNotNull(ontology2.AssertionAxioms);
        Assert.HasCount(1, ontology2.AssertionAxioms);
        Assert.IsNotNull(ontology2.AnnotationAxioms);
        Assert.HasCount(1, ontology2.AnnotationAxioms);
    }

    [TestMethod]
    public async Task ShouldThrowExceptionOnWritingOntologyToStreamBecauseNullStreamAsync()
        => await Assert.ThrowsExactlyAsync<OWLException>(() => new OWLOntology().ToStreamAsync(OWLEnums.OWLFormats.OWL2XML, null));

    [TestMethod]
    public async Task ShouldReadOntologyFromFileAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.Prefixes.Add(
            new OWLPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.FOAF.PREFIX)));
        ontology.Imports.Add(
            new OWLImport(new RDFResource("ex:ont2")));
        ontology.Annotations.Add(
            new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("annotation")))
            {
                Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("nested annotation")))
            });
        ontology.DeclarationAxioms.AddRange(
        [ new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
            new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)),
            new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
            new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT)),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Steve"))) ]);
        ontology.ClassAxioms.Add(
            new OWLDisjointClasses([ new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION) ]));
        ontology.ObjectPropertyAxioms.Add(
            new OWLAsymmetricObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)));
        ontology.DataPropertyAxioms.Add(
            new OWLDataPropertyDomain(new OWLDataProperty(RDFVocabulary.FOAF.AGE), new OWLClass(RDFVocabulary.FOAF.PERSON)));
        ontology.DatatypeDefinitionAxioms.Add(
            new OWLDatatypeDefinition(
                new OWLDatatype(new RDFResource("ex:length6to10")),
                new OWLDatatypeRestriction(
                    new OWLDatatype(RDFVocabulary.XSD.STRING),
                    [ new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MIN_LENGTH),
                        new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MAX_LENGTH) ])));
        ontology.KeyAxioms.Add(
            new OWLHasKey(
                new OWLClass(RDFVocabulary.FOAF.AGENT),
                [ new OWLDataProperty(RDFVocabulary.FOAF.AGE) ]));
        ontology.AssertionAxioms.Add(
            new OWLObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLNamedIndividual(new RDFResource("ex:Mark")), new OWLNamedIndividual(new RDFResource("ex:Steve"))));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT),new RDFResource("ex:Mark"),new OWLLiteral(new RDFPlainLiteral("This is Mark"))));

        //Write to file
        await ontology.ToFileAsync(OWLEnums.OWLFormats.OWL2XML, Path.Combine(Environment.CurrentDirectory, "OWLOntologyTest_ShouldReadOntologyFromFileAsync.owx"));

        //Read from file
        OWLOntology ontology2 = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, Path.Combine(Environment.CurrentDirectory, "OWLOntologyTest_ShouldReadOntologyFromFileAsync.owx"));

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.IsNotNull(ontology2.Prefixes);
        Assert.HasCount(6, ontology2.Prefixes);
        Assert.IsNotNull(ontology2.Imports);
        Assert.HasCount(1, ontology2.Imports);
        Assert.IsNotNull(ontology2.Annotations);
        Assert.HasCount(1, ontology2.Annotations);
        Assert.IsNotNull(ontology2.DeclarationAxioms);
        Assert.HasCount(8, ontology2.DeclarationAxioms);
        Assert.IsNotNull(ontology2.ClassAxioms);
        Assert.HasCount(1, ontology2.ClassAxioms);
        Assert.IsNotNull(ontology2.ObjectPropertyAxioms);
        Assert.HasCount(1, ontology2.ObjectPropertyAxioms);
        Assert.IsNotNull(ontology2.DataPropertyAxioms);
        Assert.HasCount(1, ontology2.DataPropertyAxioms);
        Assert.IsNotNull(ontology2.DatatypeDefinitionAxioms);
        Assert.HasCount(1, ontology2.DatatypeDefinitionAxioms);
        Assert.IsNotNull(ontology2.KeyAxioms);
        Assert.HasCount(1, ontology2.KeyAxioms);
        Assert.IsNotNull(ontology2.AssertionAxioms);
        Assert.HasCount(1, ontology2.AssertionAxioms);
        Assert.IsNotNull(ontology2.AnnotationAxioms);
        Assert.HasCount(1, ontology2.AnnotationAxioms);
    }

    [TestMethod]
    public async Task ShouldThrowExceptionOnReadingOntologyFromFileBecauseNullPathAsync()
        => await Assert.ThrowsExactlyAsync<OWLException>(async () => await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, null));

    [TestMethod]
    public async Task ShouldThrowExceptionOnReadingOntologyFromFileBecauseUnexistingPathAsync()
        => await Assert.ThrowsExactlyAsync<OWLException>(async () => await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "test/test"));

    [TestMethod]
    public async Task ShouldReadOntologyFromStreamAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.Prefixes.Add(
            new OWLPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.FOAF.PREFIX)));
        ontology.Imports.Add(
            new OWLImport(new RDFResource("ex:ont2")));
        ontology.Annotations.Add(
            new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("annotation")))
            {
                Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("nested annotation")))
            });
        ontology.DeclarationAxioms.AddRange(
        [ new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
            new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)),
            new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
            new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION)),
            new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT)),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark"))),
            new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Steve"))) ]);
        ontology.ClassAxioms.Add(
            new OWLDisjointClasses([ new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION) ]));
        ontology.ObjectPropertyAxioms.Add(
            new OWLAsymmetricObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)));
        ontology.DataPropertyAxioms.Add(
            new OWLDataPropertyDomain(new OWLDataProperty(RDFVocabulary.FOAF.AGE), new OWLClass(RDFVocabulary.FOAF.PERSON)));
        ontology.DatatypeDefinitionAxioms.Add(
            new OWLDatatypeDefinition(
                new OWLDatatype(new RDFResource("ex:length6to10")),
                new OWLDatatypeRestriction(
                    new OWLDatatype(RDFVocabulary.XSD.STRING),
                    [ new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MIN_LENGTH),
                        new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MAX_LENGTH) ])));
        ontology.KeyAxioms.Add(
            new OWLHasKey(
                new OWLClass(RDFVocabulary.FOAF.AGENT),
                [ new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS) ]));
        ontology.AssertionAxioms.Add(
            new OWLObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLNamedIndividual(new RDFResource("ex:Mark")), new OWLNamedIndividual(new RDFResource("ex:Steve"))));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT),new RDFResource("ex:Mark"),new OWLLiteral(new RDFPlainLiteral("This is Mark"))));

        //Write to stream
        MemoryStream stream = new MemoryStream();
        await ontology.ToStreamAsync(OWLEnums.OWLFormats.OWL2XML, stream);

        //Read from stream
        OWLOntology ontology2 = await OWLOntology.FromStreamAsync(OWLEnums.OWLFormats.OWL2XML, new MemoryStream(stream.ToArray()));

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.IsNotNull(ontology2.Prefixes);
        Assert.HasCount(6, ontology2.Prefixes);
        Assert.IsNotNull(ontology2.Imports);
        Assert.HasCount(1, ontology2.Imports);
        Assert.IsNotNull(ontology2.Annotations);
        Assert.HasCount(1, ontology2.Annotations);
        Assert.IsNotNull(ontology2.DeclarationAxioms);
        Assert.HasCount(8, ontology2.DeclarationAxioms);
        Assert.IsNotNull(ontology2.ClassAxioms);
        Assert.HasCount(1, ontology2.ClassAxioms);
        Assert.IsNotNull(ontology2.ObjectPropertyAxioms);
        Assert.HasCount(1, ontology2.ObjectPropertyAxioms);
        Assert.IsNotNull(ontology2.DataPropertyAxioms);
        Assert.HasCount(1, ontology2.DataPropertyAxioms);
        Assert.IsNotNull(ontology2.DatatypeDefinitionAxioms);
        Assert.HasCount(1, ontology2.DatatypeDefinitionAxioms);
        Assert.IsNotNull(ontology2.KeyAxioms);
        Assert.HasCount(1, ontology2.KeyAxioms);
        Assert.IsNotNull(ontology2.AssertionAxioms);
        Assert.HasCount(1, ontology2.AssertionAxioms);
        Assert.IsNotNull(ontology2.AnnotationAxioms);
        Assert.HasCount(1, ontology2.AnnotationAxioms);
    }

    [TestMethod]
    public async Task ShouldThrowExceptionOnReadingOntologyFromStreamBecauseNullStreamAsync()
        => await Assert.ThrowsExactlyAsync<OWLException>(async() => await OWLOntology.FromStreamAsync(OWLEnums.OWLFormats.OWL2XML, null));

    [TestMethod]
    public async Task ShouldWriteOntologyToStreamAsManchesterAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("http://example.org/pz"), new Uri("http://example.org/pz/1.0"));
        ontology.Prefixes.Add(new OWLPrefix(new RDFNamespace("pz", "http://example.org/pz#")));
        OWLClass pizza = new OWLClass(new RDFResource("http://example.org/pz#Pizza"));
        OWLClass topping = new OWLClass(new RDFResource("http://example.org/pz#Topping"));
        OWLObjectProperty hasTopping = new OWLObjectProperty(new RDFResource("http://example.org/pz#hasTopping"));
        OWLNamedIndividual margherita = new OWLNamedIndividual(new RDFResource("http://example.org/pz#Margherita"));
        ontology.DeclarationAxioms.AddRange(
        [ new OWLDeclaration(pizza), new OWLDeclaration(topping), new OWLDeclaration(hasTopping), new OWLDeclaration(margherita) ]);
        ontology.ClassAxioms.Add(new OWLSubClassOf(pizza, new OWLObjectSomeValuesFrom(hasTopping, topping)));
        ontology.ObjectPropertyAxioms.Add(new OWLObjectPropertyDomain(hasTopping, pizza));
        ontology.AssertionAxioms.Add(new OWLClassAssertion(pizza, margherita));

        MemoryStream stream = new MemoryStream();
        await ontology.ToStreamAsync(OWLEnums.OWLFormats.OWL2Manchester, stream);

        string manchesterContent;
        using (StreamReader reader = new StreamReader(new MemoryStream(stream.ToArray())))
            manchesterContent = await reader.ReadToEndAsync(TestContext.CancellationToken);

        Assert.IsTrue(manchesterContent.Contains("Ontology: <http://example.org/pz> <http://example.org/pz/1.0>", StringComparison.Ordinal));
        Assert.IsTrue(manchesterContent.Contains("Class: pz:Pizza", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldReadOntologyFromStreamAsManchesterAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("http://example.org/pz"), new Uri("http://example.org/pz/1.0"));
        ontology.Prefixes.Add(new OWLPrefix(new RDFNamespace("pz", "http://example.org/pz#")));
        OWLClass pizza = new OWLClass(new RDFResource("http://example.org/pz#Pizza"));
        OWLClass topping = new OWLClass(new RDFResource("http://example.org/pz#Topping"));
        OWLObjectProperty hasTopping = new OWLObjectProperty(new RDFResource("http://example.org/pz#hasTopping"));
        OWLNamedIndividual margherita = new OWLNamedIndividual(new RDFResource("http://example.org/pz#Margherita"));
        ontology.DeclarationAxioms.AddRange(
        [ new OWLDeclaration(pizza), new OWLDeclaration(topping), new OWLDeclaration(hasTopping), new OWLDeclaration(margherita) ]);
        ontology.ClassAxioms.Add(new OWLSubClassOf(pizza, new OWLObjectSomeValuesFrom(hasTopping, topping)));
        ontology.ObjectPropertyAxioms.Add(new OWLObjectPropertyDomain(hasTopping, pizza));
        ontology.AssertionAxioms.Add(new OWLClassAssertion(pizza, margherita));

        MemoryStream stream = new MemoryStream();
        await ontology.ToStreamAsync(OWLEnums.OWLFormats.OWL2Manchester, stream);

        OWLOntology ontology2 = await OWLOntology.FromStreamAsync(OWLEnums.OWLFormats.OWL2Manchester, new MemoryStream(stream.ToArray()));

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "http://example.org/pz", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "http://example.org/pz/1.0", StringComparison.Ordinal));
        Assert.HasCount(4, ontology2.DeclarationAxioms);
        Assert.HasCount(1, ontology2.ClassAxioms);
        Assert.HasCount(1, ontology2.ObjectPropertyAxioms);
        Assert.HasCount(1, ontology2.AssertionAxioms);
    }

    [TestMethod]
    public async Task ShouldThrowExceptionOnReadingOntologyFromStreamAsManchesterBecauseNullStreamAsync()
        => await Assert.ThrowsExactlyAsync<OWLException>(async () => await OWLOntology.FromStreamAsync(OWLEnums.OWLFormats.OWL2Manchester, null));

    [TestMethod]
    public async Task ShouldThrowExceptionOnReadingMalformedOntologyFromStreamAsManchesterAsync()
    {
        MemoryStream stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("Class: pz:Pizza SubClassOf:"));

        await Assert.ThrowsExactlyAsync<OWLException>(async () => await OWLOntology.FromStreamAsync(OWLEnums.OWLFormats.OWL2Manchester, stream));
    }

    [TestMethod]
    public async Task ShouldWriteAndReadOntologyToAndFromFileAsManchesterAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("http://example.org/pz"));
        ontology.Prefixes.Add(new OWLPrefix(new RDFNamespace("pz", "http://example.org/pz#")));
        OWLClass pizza = new OWLClass(new RDFResource("http://example.org/pz#Pizza"));
        ontology.DeclarationAxioms.Add(new OWLDeclaration(pizza));
        string filePath = Path.Combine(Environment.CurrentDirectory, "OWLOntologyTest_ShouldWriteAndReadOntologyToAndFromFileAsManchesterAsync.omn");

        await ontology.ToFileAsync(OWLEnums.OWLFormats.OWL2Manchester, filePath);
        Assert.IsTrue(File.Exists(filePath));

        OWLOntology ontology2 = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2Manchester, filePath);

        Assert.IsTrue(string.Equals(ontology2.IRI, "http://example.org/pz", StringComparison.Ordinal));
        Assert.HasCount(1, ontology2.DeclarationAxioms);
    }

    [TestMethod]
    public async Task ShouldThrowExceptionOnReadingOntologyFromFileAsManchesterBecauseNullPathAsync()
        => await Assert.ThrowsExactlyAsync<OWLException>(async () => await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2Manchester, null));

    [TestMethod]
    public async Task ShouldThrowExceptionOnReadingOntologyFromFileAsManchesterBecauseUnexistingPathAsync()
        => await Assert.ThrowsExactlyAsync<OWLException>(async () => await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2Manchester, "test/test.omn"));

    [TestMethod]
    public async Task ShouldExcludeInferredAxiomsWhenWritingOntologyAsManchesterWithIncludeInferencesFalseAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("http://example.org/pz"));
        ontology.Prefixes.Add(new OWLPrefix(new RDFNamespace("pz", "http://example.org/pz#")));
        ontology.DeclarationAxioms.Add(new OWLDeclaration(new OWLClass(new RDFResource("http://example.org/pz#Pizza"))));
        ontology.DeclarationAxioms.Add(new OWLDeclaration(new OWLClass(new RDFResource("http://example.org/pz#InferredClass"))) { IsInference = true });

        MemoryStream streamWithInferences = new MemoryStream();
        await ontology.ToStreamAsync(OWLEnums.OWLFormats.OWL2Manchester, streamWithInferences);
        OWLOntology reparsedWithInferences = await OWLOntology.FromStreamAsync(OWLEnums.OWLFormats.OWL2Manchester, new MemoryStream(streamWithInferences.ToArray()));
        Assert.HasCount(2, reparsedWithInferences.DeclarationAxioms);

        MemoryStream streamWithoutInferences = new MemoryStream();
        await ontology.ToStreamAsync(OWLEnums.OWLFormats.OWL2Manchester, streamWithoutInferences, false);
        OWLOntology reparsedWithoutInferences = await OWLOntology.FromStreamAsync(OWLEnums.OWLFormats.OWL2Manchester, new MemoryStream(streamWithoutInferences.ToArray()));
        Assert.HasCount(1, reparsedWithoutInferences.DeclarationAxioms);
    }

    [TestMethod]
    public async Task ShouldThrowExceptionOnReadingOntologyFromGraphBecauseNullGraphAsync()
        => await Assert.ThrowsExactlyAsync<OWLException>(async () => await OWLOntology.FromRDFGraphAsync(null));

    [TestMethod]
    public async Task ShouldReadOntologyHeaderFromGraphAsync()
    {
        RDFGraph graph = new RDFGraph();
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.OWL.VERSION_IRI, new RDFResource("ex:ont/v1")));
        OWLOntology ontology = await OWLOntology.FromRDFGraphAsync(graph);

        Assert.IsNotNull(ontology);
        Assert.IsTrue(string.Equals(ontology.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldReadOntologyFromUriAsync()
    {
        OWLOntology ontology = await OWLOntology.FromUriAsync(new Uri(RDFVocabulary.SHACL.BASE_URI));

        Assert.IsNotNull(ontology);
        Assert.AreEqual(RDFVocabulary.SHACL.BASE_URI, ontology.IRI);
        Assert.HasCount(2, ontology.Annotations);
        Assert.HasCount(719, ontology.AnnotationAxioms);
        Assert.HasCount(109, ontology.AssertionAxioms);
        Assert.HasCount(37, ontology.ClassAxioms);
        Assert.IsEmpty(ontology.DataPropertyAxioms);
        Assert.HasCount(152, ontology.DeclarationAxioms);
        Assert.IsEmpty(ontology.ObjectPropertyAxioms);
    }

    [TestMethod]
    public async Task ShouldThrowExceptionOnReadingOntologyFromUriBecauseNullUriAsync()
        => await Assert.ThrowsExactlyAsync<OWLException>(async () => await OWLOntology.FromUriAsync(null));

    [TestMethod]
    public async Task ShouldThrowExceptionOnReadingOntologyFromUriBecauseNotAbsoluteUriAsync()
        => await Assert.ThrowsExactlyAsync<OWLException>(async () => await OWLOntology.FromUriAsync(new Uri("example/file.owx", UriKind.Relative)));

    [TestMethod]
    public async Task ShouldThrowExceptionOnReadingOntologyFromUriBecauseNotOntologyUriAsync()
        => await Assert.ThrowsExactlyAsync<OWLException>(async () => await OWLOntology.FromUriAsync(new Uri("http://localhost"), 2000));
    #endregion

    #region Tests (format interoperability)
    //Builds a small but varied ontology, touching one axiom of every major kind shared by OWL2/XML and
    //OWL2/Manchester, so the round-trip tests below have something non-trivial to lose in translation
    private static OWLOntology BuildInteropSampleOntology()
    {
        OWLOntology ontology = new OWLOntology(new Uri("http://example.org/pz"));
        ontology.Prefixes.Add(new OWLPrefix(new RDFNamespace("pz", "http://example.org/pz#")));

        OWLClass pizza = new OWLClass(new RDFResource("http://example.org/pz#Pizza"));
        OWLClass topping = new OWLClass(new RDFResource("http://example.org/pz#Topping"));
        OWLObjectProperty hasTopping = new OWLObjectProperty(new RDFResource("http://example.org/pz#hasTopping"));
        OWLDataProperty hasCalories = new OWLDataProperty(new RDFResource("http://example.org/pz#hasCalories"));
        OWLAnnotationProperty note = new OWLAnnotationProperty(new RDFResource("http://example.org/pz#note"));
        OWLAnnotationProperty source = new OWLAnnotationProperty(new RDFResource("http://example.org/pz#source"));
        OWLDatatype positiveInteger = new OWLDatatype(new RDFResource("http://example.org/pz#PositiveInteger"));
        OWLNamedIndividual margherita = new OWLNamedIndividual(new RDFResource("http://example.org/pz#Margherita"));
        OWLNamedIndividual mozzarella = new OWLNamedIndividual(new RDFResource("http://example.org/pz#Mozzarella"));

        //One declaration per entity, spanning every declarable kind
        ontology.DeclarationAxioms.Add(new OWLDeclaration(pizza));
        ontology.DeclarationAxioms.Add(new OWLDeclaration(topping));
        ontology.DeclarationAxioms.Add(new OWLDeclaration(hasTopping));
        ontology.DeclarationAxioms.Add(new OWLDeclaration(hasCalories));
        ontology.DeclarationAxioms.Add(new OWLDeclaration(note));
        ontology.DeclarationAxioms.Add(new OWLDeclaration(source));
        ontology.DeclarationAxioms.Add(new OWLDeclaration(positiveInteger));
        ontology.DeclarationAxioms.Add(new OWLDeclaration(margherita));
        ontology.DeclarationAxioms.Add(new OWLDeclaration(mozzarella));

        //One axiom per remaining category, so the fingerprint below has a non-zero count to compare on each of them
        ontology.ClassAxioms.Add(new OWLSubClassOf(pizza, new OWLObjectSomeValuesFrom(hasTopping, topping)));
        ontology.ObjectPropertyAxioms.Add(new OWLObjectPropertyDomain(hasTopping, pizza));
        ontology.DataPropertyAxioms.Add(new OWLDataPropertyRange(hasCalories, new OWLDatatype(new RDFResource(RDFVocabulary.XSD.INTEGER.ToString()))));
        ontology.DatatypeDefinitionAxioms.Add(new OWLDatatypeDefinition(positiveInteger, new OWLDatatype(new RDFResource(RDFVocabulary.XSD.INTEGER.ToString()))));
        ontology.KeyAxioms.Add(new OWLHasKey(pizza, [hasTopping]));
        ontology.AssertionAxioms.Add(new OWLClassAssertion(pizza, margherita));
        ontology.AssertionAxioms.Add(new OWLClassAssertion(topping, mozzarella));
        ontology.AssertionAxioms.Add(new OWLObjectPropertyAssertion(hasTopping, margherita, mozzarella));
        ontology.AssertionAxioms.Add(new OWLDataPropertyAssertion(hasCalories, margherita, new OWLLiteral { Value = "800", DatatypeIRI = RDFVocabulary.XSD.INTEGER.ToString() }));
        ontology.AnnotationAxioms.Add(new OWLAnnotationAssertion(note, pizza.GetIRI(), new OWLLiteral { Value = "A tasty dish" }));

        //A nested (meta-)annotation on an ontology-level annotation: annotating an annotation with provenance
        //information is common practice in real-world ontologies, and its own grammar production
        //("Annotations: Annotations: ..." in Manchester, nested <Annotation> in OWL2/XML) deserves coverage here
        OWLAnnotation versionInfo = new OWLAnnotation(note, new OWLLiteral { Value = "1.0.0" })
        {
            Annotation = new OWLAnnotation(source, new OWLLiteral { Value = "curated by the pz team" })
        };
        ontology.Annotations.Add(versionInfo);

        return ontology;
    }

    //A lightweight fingerprint of axiom counts per category: identical fingerprints prove that round-tripping
    //an ontology through a different serialization format neither gained nor lost any axiom, of any kind
    //(OntologyAnnotation covers the nested-annotation pair added above, since a lossy round-trip could drop
    //the whole ontology-level annotation, not just its nested part)
    private static string AxiomCountFingerprint(OWLOntology ontology)
        => $"Declaration={ontology.DeclarationAxioms.Count}"
         + $";Class={ontology.ClassAxioms.Count}"
         + $";ObjectProperty={ontology.ObjectPropertyAxioms.Count}"
         + $";DataProperty={ontology.DataPropertyAxioms.Count}"
         + $";DatatypeDefinition={ontology.DatatypeDefinitionAxioms.Count}"
         + $";Key={ontology.KeyAxioms.Count}"
         + $";Assertion={ontology.AssertionAxioms.Count}"
         + $";Annotation={ontology.AnnotationAxioms.Count}"
         + $";OntologyAnnotation={ontology.Annotations.Count}";

    //Counts alone wouldn't catch a round-trip that keeps the top-level annotation but silently drops (or
    //flattens) its nested one, so the nested annotation's own value is asserted here on top of the fingerprint
    private static void AssertNestedOntologyAnnotationSurvived(OWLOntology ontology)
    {
        OWLAnnotation versionInfo = ontology.Annotations.Single(ann => string.Equals(ann.AnnotationProperty.GetIRI().ToString(), "http://example.org/pz#note", StringComparison.Ordinal));
        Assert.AreEqual("1.0.0", versionInfo.ValueLiteral.Value);
        Assert.IsNotNull(versionInfo.Annotation);
        Assert.AreEqual("http://example.org/pz#source", versionInfo.Annotation.AnnotationProperty.GetIRI().ToString());
        Assert.AreEqual("curated by the pz team", versionInfo.Annotation.ValueLiteral.Value);
    }

    [TestMethod]
    public void ShouldPreserveAxiomCountsRoundTrippingFromOWL2XMLToManchester()
    {
        //Start point: an actual OWL2/XML document (obtained by serializing the sample ontology, exactly as
        //a real .owx file would look), parsed into the first in-memory ontology
        string owlXmlDocument = OWLSerializer.SerializeOntology(BuildInteropSampleOntology());
        OWLOntology fromXml = OWLSerializer.DeserializeOntology(owlXmlDocument);
        string fingerprintFromXml = AxiomCountFingerprint(fromXml);
        AssertNestedOntologyAnnotationSurvived(fromXml);

        //Inverse step: export that very ontology to OWL2/Manchester, then parse it back into a second ontology
        string manchesterDocument = OWLManchesterSerializer.SerializeOntology(fromXml);
        OWLOntology fromManchester = OWLManchesterParser.DeserializeOntology(manchesterDocument);
        string fingerprintFromManchester = AxiomCountFingerprint(fromManchester);
        AssertNestedOntologyAnnotationSurvived(fromManchester);

        //Crossing from OWL2/XML to OWL2/Manchester and back to an in-memory model must not gain or lose axioms
        Assert.AreEqual(fingerprintFromXml, fingerprintFromManchester);
    }

    [TestMethod]
    public void ShouldPreserveAxiomCountsRoundTrippingFromManchesterToOWL2XML()
    {
        //Same interoperability check as above, but with the start/end formats swapped: OWL2/Manchester first,
        //OWL2/XML as the inverse step
        string manchesterDocument = OWLManchesterSerializer.SerializeOntology(BuildInteropSampleOntology());
        OWLOntology fromManchester = OWLManchesterParser.DeserializeOntology(manchesterDocument);
        string fingerprintFromManchester = AxiomCountFingerprint(fromManchester);
        AssertNestedOntologyAnnotationSurvived(fromManchester);

        string owlXmlDocument = OWLSerializer.SerializeOntology(fromManchester);
        OWLOntology fromXml = OWLSerializer.DeserializeOntology(owlXmlDocument);
        string fingerprintFromXml = AxiomCountFingerprint(fromXml);
        AssertNestedOntologyAnnotationSurvived(fromXml);

        Assert.AreEqual(fingerprintFromManchester, fingerprintFromXml);
    }

    [TestMethod]
    public async Task ShouldReadOntologyFromUriAsOWL2XMLAsync()
    {
        using WireMockServer server = WireMockServer.Start();
        server
            .Given(Request.Create().WithPath("/ontology").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/owl+xml")
                .WithBody("""
                          <?xml version="1.0" encoding="utf-8"?>
                          <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:wiremock">
                            <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
                            <Declaration><Class IRI="ex:Person" /></Declaration>
                          </Ontology>
                          """));

        OWLOntology ontology = await OWLOntology.FromUriAsync(new Uri($"{server.Urls[0]}/ontology"));

        Assert.IsNotNull(ontology);
        Assert.IsTrue(string.Equals(ontology.IRI, "ex:wiremock", StringComparison.Ordinal));
        Assert.HasCount(1, ontology.DeclarationAxioms);
    }

    [TestMethod]
    public async Task ShouldReadOntologyFromUriAsOWL2ManchesterAsync()
    {
        using WireMockServer server = WireMockServer.Start();
        server
            .Given(Request.Create().WithPath("/ontology").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "text/owl-manchester")
                .WithBody("Prefix: : <ex:>\nOntology: <ex:wiremock>\nClass: :Person"));

        OWLOntology ontology = await OWLOntology.FromUriAsync(new Uri($"{server.Urls[0]}/ontology"));

        Assert.IsNotNull(ontology);
        Assert.IsTrue(string.Equals(ontology.IRI, "ex:wiremock", StringComparison.Ordinal));
        Assert.HasCount(1, ontology.DeclarationAxioms);
    }

    [TestMethod]
    public async Task ShouldReadOntologyFromUriAsRDFXMLAsync()
    {
        using WireMockServer server = WireMockServer.Start();
        server
            .Given(Request.Create().WithPath("/ontology").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/rdf+xml")
                .WithBody("""
                          <?xml version="1.0" encoding="utf-8"?>
                          <rdf:RDF xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#" xmlns:owl="http://www.w3.org/2002/07/owl#">
                            <owl:Ontology rdf:about="ex:wiremock" />
                            <owl:Class rdf:about="ex:Person" />
                          </rdf:RDF>
                          """));

        OWLOntology ontology = await OWLOntology.FromUriAsync(new Uri($"{server.Urls[0]}/ontology"));

        Assert.IsNotNull(ontology);
        Assert.IsTrue(string.Equals(ontology.IRI, "ex:wiremock", StringComparison.Ordinal));
        Assert.HasCount(1, ontology.DeclarationAxioms);
    }

    [TestMethod]
    public async Task ShouldReadOntologyFromUriAsTurtleAsync()
    {
        using WireMockServer server = WireMockServer.Start();
        server
            .Given(Request.Create().WithPath("/ontology").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "text/turtle")
                .WithBody("""
                          @prefix owl: <http://www.w3.org/2002/07/owl#> .
                          <ex:wiremock> a owl:Ontology .
                          <ex:Person> a owl:Class .
                          """));

        OWLOntology ontology = await OWLOntology.FromUriAsync(new Uri($"{server.Urls[0]}/ontology"));

        Assert.IsNotNull(ontology);
        Assert.IsTrue(string.Equals(ontology.IRI, "ex:wiremock", StringComparison.Ordinal));
        Assert.HasCount(1, ontology.DeclarationAxioms);
    }

    [TestMethod]
    public async Task ShouldReadOntologyFromUriAsOWL2FunctionalAsync()
    {
        //The server declares the OWL2/Functional content type so that no extension is needed
        using WireMockServer server = WireMockServer.Start();
        server
            .Given(Request.Create().WithPath("/ontology").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "text/owl-functional")
                .WithBody("Prefix(:=<ex:>)\nOntology(<ex:wiremock>\nDeclaration(Class(:Person))\n)"));

        //The document is read by the OWL2/Functional parser
        OWLOntology ontology = await OWLOntology.FromUriAsync(new Uri($"{server.Urls[0]}/ontology"));

        //The ontology IRI and the single declaration must come out of the served document
        Assert.IsNotNull(ontology);
        Assert.IsTrue(string.Equals(ontology.IRI, "ex:wiremock", StringComparison.Ordinal));
        Assert.HasCount(1, ontology.DeclarationAxioms);
    }

    [TestMethod]
    public async Task ShouldReadOntologyFromUriAsNTriplesAsync()
    {
        //The server declares the N-Triples content type so that no extension is needed
        using WireMockServer server = WireMockServer.Start();
        server
            .Given(Request.Create().WithPath("/ontology").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/n-triples")
                .WithBody("<ex:wiremock> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://www.w3.org/2002/07/owl#Ontology> .\n<ex:Person> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://www.w3.org/2002/07/owl#Class> .\n"));

        //The document is read as an RDF graph and translated to OWL2
        OWLOntology ontology = await OWLOntology.FromUriAsync(new Uri($"{server.Urls[0]}/ontology"));

        //The ontology IRI and the single declaration must come out of the served document
        Assert.IsNotNull(ontology);
        Assert.IsTrue(string.Equals(ontology.IRI, "ex:wiremock", StringComparison.Ordinal));
        Assert.HasCount(1, ontology.DeclarationAxioms);
    }

    [TestMethod]
    public async Task ShouldReadOntologyFromUriAsTriXAsync()
    {
        //The server declares the TriX content type so that no extension is needed
        using WireMockServer server = WireMockServer.Start();
        server
            .Given(Request.Create().WithPath("/ontology").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/trix")
                .WithBody("""
                          <?xml version="1.0" encoding="utf-8"?>
                          <TriX xmlns="http://www.w3.org/2004/03/trix/trix-1/">
                            <graph>
                              <uri>ex:context</uri>
                              <triple>
                                <uri>ex:wiremock</uri>
                                <uri>http://www.w3.org/1999/02/22-rdf-syntax-ns#type</uri>
                                <uri>http://www.w3.org/2002/07/owl#Ontology</uri>
                              </triple>
                              <triple>
                                <uri>ex:Person</uri>
                                <uri>http://www.w3.org/1999/02/22-rdf-syntax-ns#type</uri>
                                <uri>http://www.w3.org/2002/07/owl#Class</uri>
                              </triple>
                            </graph>
                          </TriX>
                          """));

        //The document is read as an RDF graph and translated to OWL2
        OWLOntology ontology = await OWLOntology.FromUriAsync(new Uri($"{server.Urls[0]}/ontology"));

        //The ontology IRI and the single declaration must come out of the served document
        Assert.IsNotNull(ontology);
        Assert.IsTrue(string.Equals(ontology.IRI, "ex:wiremock", StringComparison.Ordinal));
        Assert.HasCount(1, ontology.DeclarationAxioms);
    }

    [TestMethod]
    public async Task ShouldReadOntologyFromUriByExtensionAsync()
    {
        //Four documents are served as plain text on paths that differ by extension only
        using WireMockServer server = WireMockServer.Start();
        server
            .Given(Request.Create().WithPath("/ontology.owx").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "text/plain")
                .WithBody("""
                          <?xml version="1.0" encoding="utf-8"?>
                          <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:wiremock">
                            <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
                            <Declaration><Class IRI="ex:Person" /></Declaration>
                          </Ontology>
                          """));
        server
            .Given(Request.Create().WithPath("/ontology.ofn").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "text/plain")
                .WithBody("Prefix(:=<ex:>)\nOntology(<ex:wiremock>\nDeclaration(Class(:Person))\n)"));
        server
            .Given(Request.Create().WithPath("/ontology.omn").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "text/plain")
                .WithBody("Prefix: : <ex:>\nOntology: <ex:wiremock>\nClass: :Person"));
        server
            .Given(Request.Create().WithPath("/ontology.ttl").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "text/plain")
                .WithBody("""
                          @prefix owl: <http://www.w3.org/2002/07/owl#> .
                          <ex:wiremock> a owl:Ontology .
                          <ex:Person> a owl:Class .
                          """));

        //Each document must be read in the format that its extension tells
        foreach (string extension in new[] { "owx", "ofn", "omn", "ttl" })
        {
            OWLOntology ontology = await OWLOntology.FromUriAsync(new Uri($"{server.Urls[0]}/ontology.{extension}"));

            Assert.IsNotNull(ontology);
            Assert.IsTrue(string.Equals(ontology.IRI, "ex:wiremock", StringComparison.Ordinal));
            Assert.HasCount(1, ontology.DeclarationAxioms);
        }
    }

    [TestMethod]
    public async Task ShouldReadOntologyFromUriAsRDFXMLWhenContentTypeMissingAsync()
    {
        //The server tells no content type and the path has no extension
        using WireMockServer server = WireMockServer.Start();
        server
            .Given(Request.Create().WithPath("/ontology").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBody("""
                          <?xml version="1.0" encoding="utf-8"?>
                          <rdf:RDF xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#" xmlns:owl="http://www.w3.org/2002/07/owl#">
                            <owl:Ontology rdf:about="ex:wiremock" />
                            <owl:Class rdf:about="ex:Person" />
                          </rdf:RDF>
                          """));

        //The document is assumed to be RDF/XML
        OWLOntology ontology = await OWLOntology.FromUriAsync(new Uri($"{server.Urls[0]}/ontology"));

        //The ontology IRI and the single declaration must come out of the served document
        Assert.IsNotNull(ontology);
        Assert.IsTrue(string.Equals(ontology.IRI, "ex:wiremock", StringComparison.Ordinal));
        Assert.HasCount(1, ontology.DeclarationAxioms);
    }

    [TestMethod]
    public async Task ShouldThrowExceptionOnReadingOntologyFromUriBecauseUnreadableContentTypeAsync()
    {
        //The server answers with an HTML page that is not an ontology document
        using WireMockServer server = WireMockServer.Start();
        server
            .Given(Request.Create().WithPath("/ontology").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "text/html")
                .WithBody("<html><body>Not an ontology</body></html>"));

        //The content type is neither an OWL2 nor an RDF one: the read must be refused
        await Assert.ThrowsExactlyAsync<OWLException>(() => OWLOntology.FromUriAsync(new Uri($"{server.Urls[0]}/ontology")));
    }

    [TestMethod]
    public async Task ShouldThrowExceptionOnReadingOntologyFromUriBecauseGenericContentTypeWithoutExtensionAsync()
    {
        //The server answers with plain text on a path that has no extension
        using WireMockServer server = WireMockServer.Start();
        server
            .Given(Request.Create().WithPath("/ontology").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "text/plain")
                .WithBody("Prefix(:=<ex:>)\nOntology(<ex:wiremock>)"));

        //Neither the content type nor the extension tell the format: the read must be refused
        await Assert.ThrowsExactlyAsync<OWLException>(() => OWLOntology.FromUriAsync(new Uri($"{server.Urls[0]}/ontology")));
    }

    [TestMethod]
    public void ShouldDeserializeStandardOwlXmlWithDefaultNamespace()
    {
        //Verifies that a standard OWL2/XML file (default OWL namespace and versionIRI) is read with IRI, version IRI, axioms and literals intact
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns="http://www.w3.org/2002/07/owl#" xmlns:rdfs="http://www.w3.org/2000/01/rdf-schema#" ontologyIRI="http://example.org/ont" versionIRI="http://example.org/ont/v1">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Prefix name="rdfs" IRI="http://www.w3.org/2000/01/rdf-schema#" />
              <Declaration>
                <Class IRI="http://example.org/ont#Pizza" />
              </Declaration>
              <SubClassOf>
                <Class IRI="http://example.org/ont#Pizza" />
                <Class IRI="http://example.org/ont#Food" />
              </SubClassOf>
              <AnnotationAssertion>
                <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#label" />
                <IRI>http://example.org/ont#Pizza</IRI>
                <Literal xml:lang="en">Pizza</Literal>
              </AnnotationAssertion>
              <AnnotationAssertion>
                <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#comment" />
                <IRI>http://example.org/ont#Pizza</IRI>
                <Literal>first line
            second line</Literal>
              </AnnotationAssertion>
            </Ontology>
            """);

        Assert.AreEqual("http://example.org/ont", ontology.IRI);
        Assert.AreEqual("http://example.org/ont/v1", ontology.VersionIRI);
        Assert.HasCount(1, ontology.DeclarationAxioms);
        Assert.AreEqual("http://example.org/ont#Pizza", ((OWLClass)ontology.DeclarationAxioms[0].Entity).IRI);
        Assert.HasCount(1, ontology.ClassAxioms);
        OWLSubClassOf subClassOf = (OWLSubClassOf)ontology.ClassAxioms[0];
        Assert.AreEqual("http://example.org/ont#Pizza", ((OWLClass)subClassOf.SubClassExpression).IRI);
        Assert.AreEqual("http://example.org/ont#Food", ((OWLClass)subClassOf.SuperClassExpression).IRI);
        Assert.HasCount(2, ontology.AnnotationAxioms);
        OWLAnnotationAssertion labelAssertion = (OWLAnnotationAssertion)ontology.AnnotationAxioms[0];
        Assert.AreEqual("Pizza", labelAssertion.ValueLiteral.Value);
        Assert.AreEqual("en", labelAssertion.ValueLiteral.Language);
        OWLAnnotationAssertion commentAssertion = (OWLAnnotationAssertion)ontology.AnnotationAxioms[1];
        Assert.AreEqual("first line\nsecond line", commentAssertion.ValueLiteral.Value);
    }

    [TestMethod]
    public void ShouldDeserializeStandardOwlXmlWithPrefixedElements()
    {
        //Verifies that a standard OWL2/XML file whose elements are qualified with a declared owl prefix is read like the default-namespace one
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <owl:Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" xmlns:rdfs="http://www.w3.org/2000/01/rdf-schema#" ontologyIRI="http://example.org/ont" versionIRI="http://example.org/ont/v1">
              <owl:Prefix name="rdfs" IRI="http://www.w3.org/2000/01/rdf-schema#" />
              <owl:Declaration>
                <owl:Class IRI="http://example.org/ont#Pizza" />
              </owl:Declaration>
              <owl:SubClassOf>
                <owl:Class IRI="http://example.org/ont#Pizza" />
                <owl:Class IRI="http://example.org/ont#Food" />
              </owl:SubClassOf>
              <owl:AnnotationAssertion>
                <owl:AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#label" />
                <owl:IRI>http://example.org/ont#Pizza</owl:IRI>
                <owl:Literal xml:lang="it">Pizza</owl:Literal>
              </owl:AnnotationAssertion>
            </owl:Ontology>
            """);

        Assert.AreEqual("http://example.org/ont", ontology.IRI);
        Assert.AreEqual("http://example.org/ont/v1", ontology.VersionIRI);
        Assert.HasCount(1, ontology.DeclarationAxioms);
        Assert.HasCount(1, ontology.ClassAxioms);
        Assert.HasCount(1, ontology.AnnotationAxioms);
        Assert.AreEqual("it", ((OWLAnnotationAssertion)ontology.AnnotationAxioms[0]).ValueLiteral.Language);
    }

    [TestMethod]
    public void ShouldDeserializeLegacyOntologyVersionAttribute()
    {
        //Verifies that files written by previous versions (ontologyVersion attribute) still provide the version IRI
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:ont" ontologyVersion="ex:ont/v1">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
            </Ontology>
            """);

        Assert.AreEqual("ex:ont", ontology.IRI);
        Assert.AreEqual("ex:ont/v1", ontology.VersionIRI);
    }

    [TestMethod]
    public void ShouldSerializeVersionIRIAsStandardAttributeAndReadItBack()
    {
        //Verifies that the written document carries versionIRI (never ontologyVersion) and that it is read back identically
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));

        string serializedXML = OWLSerializer.SerializeOntology(ontology);
        OWLOntology deserializedOntology = OWLSerializer.DeserializeOntology(serializedXML);

        Assert.IsTrue(serializedXML.Contains("versionIRI=\"ex:ont/v1\"", StringComparison.Ordinal));
        Assert.IsFalse(serializedXML.Contains("ontologyVersion", StringComparison.Ordinal));
        Assert.AreEqual("ex:ont", deserializedOntology.IRI);
        Assert.AreEqual("ex:ont/v1", deserializedOntology.VersionIRI);
    }

    [TestMethod]
    public void ShouldDeserializeProtegeStyleOwlXmlWithRelativeAndAbbreviatedIRIs()
    {
        //Verifies that relative IRIs (resolved against xml:base) and AbbreviatedIRI elements (expanded with the declared prefixes) are read as absolute IRIs
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0"?>
            <Ontology xmlns="http://www.w3.org/2002/07/owl#" xml:base="http://example.org/pizza" ontologyIRI="http://example.org/pizza">
              <Prefix name="" IRI="http://example.org/pizza#" />
              <Prefix name="rdfs" IRI="http://www.w3.org/2000/01/rdf-schema#" />
              <Import>other</Import>
              <Declaration>
                <Class IRI="#Pizza" />
              </Declaration>
              <Declaration>
                <NamedIndividual IRI="#Margherita" />
              </Declaration>
              <SubClassOf>
                <Class IRI="#Pizza" />
                <Class IRI="http://example.org/food#Food" />
              </SubClassOf>
              <ClassAssertion>
                <Class IRI="#Pizza" />
                <NamedIndividual IRI="#Margherita" />
              </ClassAssertion>
              <AnnotationAssertion>
                <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#seeAlso" />
                <AbbreviatedIRI>:Pizza</AbbreviatedIRI>
                <IRI>#Margherita</IRI>
              </AnnotationAssertion>
            </Ontology>
            """);

        Assert.AreEqual("http://example.org/pizza", ontology.IRI);
        Assert.HasCount(1, ontology.Imports);
        Assert.AreEqual("http://example.org/other", ontology.Imports[0].IRI);
        Assert.AreEqual("http://example.org/pizza#Pizza", ((OWLClass)ontology.DeclarationAxioms[0].Entity).IRI);
        Assert.AreEqual("http://example.org/pizza#Margherita", ((OWLNamedIndividual)ontology.DeclarationAxioms[1].Entity).IRI);
        OWLSubClassOf subClassOf = (OWLSubClassOf)ontology.ClassAxioms[0];
        Assert.AreEqual("http://example.org/pizza#Pizza", ((OWLClass)subClassOf.SubClassExpression).IRI);
        Assert.AreEqual("http://example.org/food#Food", ((OWLClass)subClassOf.SuperClassExpression).IRI);
        OWLClassAssertion classAssertion = (OWLClassAssertion)ontology.AssertionAxioms[0];
        Assert.AreEqual("http://example.org/pizza#Pizza", ((OWLClass)classAssertion.ClassExpression).IRI);
        Assert.AreEqual("http://example.org/pizza#Margherita", ((OWLNamedIndividual)classAssertion.IndividualExpression).IRI);
        OWLAnnotationAssertion annotationAssertion = (OWLAnnotationAssertion)ontology.AnnotationAxioms[0];
        Assert.AreEqual("http://example.org/pizza#Pizza", annotationAssertion.SubjectIRI);
        Assert.AreEqual("http://example.org/pizza#Margherita", annotationAssertion.ValueIRI);
    }

    [TestMethod]
    public void ShouldResolveRelativeIRIsAgainstOntologyIRIWhenXmlBaseIsMissing()
    {
        //Verifies that the ontology IRI is the base of relative IRIs when the document has no xml:base
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0"?>
            <Ontology xmlns="http://www.w3.org/2002/07/owl#" ontologyIRI="http://example.org/pizza" versionIRI="v2">
              <Declaration>
                <Class IRI="#Pizza" />
              </Declaration>
            </Ontology>
            """);

        Assert.AreEqual("http://example.org/v2", ontology.VersionIRI);
        Assert.AreEqual("http://example.org/pizza#Pizza", ((OWLClass)ontology.DeclarationAxioms[0].Entity).IRI);
    }

    [TestMethod]
    public void ShouldResolveRootRelativeIRIsOnEveryPlatform()
    {
        //Verifies that an IRI starting with "/" is resolved against the base (Unix Uri parsing would otherwise take it for an absolute file path)
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0"?>
            <Ontology xmlns="http://www.w3.org/2002/07/owl#" xml:base="http://example.org/pizza" ontologyIRI="http://example.org/pizza">
              <Declaration>
                <Class IRI="/food#Pizza" />
              </Declaration>
            </Ontology>
            """);

        Assert.AreEqual("http://example.org/food#Pizza", ((OWLClass)ontology.DeclarationAxioms[0].Entity).IRI);
    }

    [TestMethod]
    public void ShouldKeepAbbreviatedIRIWhenPrefixIsNotDeclared()
    {
        //Verifies that an AbbreviatedIRI element whose prefix is only an XML namespace declaration is still read by the model as a qualified name
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0"?>
            <Ontology ontologyIRI="ex:ont">
              <Annotation>
                <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#comment" />
                <AbbreviatedIRI xmlns:q1="http://example.org/">q1:seeThis</AbbreviatedIRI>
              </Annotation>
            </Ontology>
            """);

        Assert.HasCount(1, ontology.Annotations);
        Assert.IsNull(ontology.Annotations[0].ValueIRI);
        Assert.AreEqual("http://example.org/:seeThis", ontology.Annotations[0].ValueAbbreviatedIRI.ToString());
    }
    #endregion

    #region Tests (deduplication)
    [TestMethod]
    public async Task ShouldRemoveCopiesBeforeConvertingToGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        ontology.DeclareClassAxiom(new OWLDisjointClasses([new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION), new OWLClass(RDFVocabulary.FOAF.DOCUMENT)]));
        ontology.DeclareClassAxiom(new OWLDisjointClasses([new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION), new OWLClass(RDFVocabulary.FOAF.DOCUMENT)]));

        RDFGraph graph = await ontology.ToRDFGraphAsync();

        Assert.HasCount(1, ontology.ClassAxioms);
        Assert.HasCount(1, graph.SelectTriples(p: RDFVocabulary.RDF.TYPE, o: RDFVocabulary.OWL.ALL_DISJOINT_CLASSES));
    }

    [TestMethod]
    public async Task ShouldRemoveCopiesBeforeWritingToStreamAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLNamedIndividual(new RDFResource("ex:Mark"))) { IsImport = true });
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLNamedIndividual(new RDFResource("ex:Mark"))));
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLNamedIndividual(new RDFResource("ex:Mark"))));

        using MemoryStream stream = new MemoryStream();
        await ontology.ToStreamAsync(OWLEnums.OWLFormats.OWL2XML, stream);
        string writtenOntology = Encoding.UTF8.GetString(stream.ToArray());

        //The asserted copy survives, so the axiom is written even though the export leaves imported axioms out
        Assert.HasCount(1, ontology.AssertionAxioms);
        Assert.IsFalse(ontology.AssertionAxioms[0].IsImport);
        Assert.AreEqual(1, writtenOntology.Split("<ClassAssertion>").Length - 1);
    }

    [TestMethod]
    public async Task ShouldRemoveCopiesReadingFromStreamAsync()
    {
        using MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology ontologyIRI="ex:ont">
              <Declaration><Class IRI="http://xmlns.com/foaf/0.1/Person" /></Declaration>
              <Declaration><Class IRI="http://xmlns.com/foaf/0.1/Person" /></Declaration>
              <DLSafeRule>
                <Body><SameIndividualAtom><Variable IRI="urn:swrl:var#P" /><Variable IRI="urn:swrl:var#Q" /></SameIndividualAtom></Body>
                <Head><DifferentIndividualsAtom><Variable IRI="urn:swrl:var#P" /><Variable IRI="urn:swrl:var#Q" /></DifferentIndividualsAtom></Head>
              </DLSafeRule>
              <DLSafeRule>
                <Body><SameIndividualAtom><Variable IRI="urn:swrl:var#P" /><Variable IRI="urn:swrl:var#Q" /></SameIndividualAtom></Body>
                <Head><DifferentIndividualsAtom><Variable IRI="urn:swrl:var#P" /><Variable IRI="urn:swrl:var#Q" /></DifferentIndividualsAtom></Head>
              </DLSafeRule>
            </Ontology>
            """));

        OWLOntology ontology = await OWLOntology.FromStreamAsync(OWLEnums.OWLFormats.OWL2XML, stream);

        Assert.HasCount(1, ontology.DeclarationAxioms);
        Assert.HasCount(1, ontology.Rules);
    }

    [TestMethod]
    public async Task ShouldRemoveCopiesReadingFromGraphAsync()
    {
        RDFGraph graph = new RDFGraph()
            .AddTriple(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY))
            .AddTriple(new RDFTriple(RDFVocabulary.FOAF.PERSON, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS))
            .AddTriple(new RDFTriple(RDFVocabulary.FOAF.PERSON, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));

        OWLOntology ontology = await OWLOntology.FromRDFGraphAsync(graph);

        Assert.HasCount(1, ontology.DeclarationAxioms);
    }
    #endregion

    [TestCleanup]
    public void Cleanup()
    {
        foreach (string file in Directory.EnumerateFiles(Environment.CurrentDirectory, "OWLOntologyTest_Should*"))
            File.Delete(file);
    }

    public TestContext TestContext { get; set; }
}