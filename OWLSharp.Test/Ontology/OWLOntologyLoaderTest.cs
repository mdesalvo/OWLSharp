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
using System.Threading.Tasks;
using System.Xml;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using RDFSharp.Model;
using RDFSharp.Query;

namespace OWLSharp.Test.Ontology;

[TestClass]
public class OWLOntologyLoaderTest
{
    #region Tests
    [TestMethod]
    public async Task ShouldThrowExceptionOnReadingOntologyFromGraphBecauseNullGraphAsync()
        => await Assert.ThrowsExactlyAsync<OWLException>(async () => await OWLOntologyLoader.LoadAsync(null));

    [TestMethod]
    public async Task ShouldReadOntologyHeaderFromGraphAsync()
    {
        RDFGraph graph = new RDFGraph();
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.OWL.VERSION_IRI, new RDFResource("ex:ont/v1")));
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology);
        Assert.IsTrue(string.Equals(ontology.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldReadOntologyHeaderWithInvalidVersionIRIFromGraphAsync()
    {
        RDFGraph graph = new RDFGraph();
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.OWL.VERSION_IRI, new RDFPlainLiteral("ex:ont/v1")));
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology);
        Assert.IsTrue(string.Equals(ontology.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsNull(ontology.VersionIRI);
    }

    [TestMethod]
    public async Task ShouldCrashOnReadingOntologyHeaderFromGraphBecauseNoOntologyDeclarationAsync()
    {
        RDFGraph graph = new RDFGraph();
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.OWL.VERSION_IRI, new RDFResource("ex:ont/v1")));
        await Assert.ThrowsExactlyAsync<OWLException>(async() => await OWLOntologyLoader.LoadAsync(graph));
    }

    [TestMethod]
    public async Task ShouldReadImportsFromGraphAsync()
    {
        RDFGraph graph = new RDFGraph();
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.OWL.IMPORTS, new RDFResource("ex:ont2")));
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology);
        Assert.IsTrue(string.Equals(ontology.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsNull(ontology.VersionIRI);
        Assert.HasCount(1, ontology.Imports);
        Assert.AreEqual(1, ontology.Imports.Count(imp => string.Equals(imp.IRI, "ex:ont2", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task ShouldReadPrefixesFromGraphAsync()
    {
        RDFGraph graph = new RDFGraph();
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.FOAF.MAKER, new RDFResource("ex:Mark")));
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology);
        Assert.IsTrue(string.Equals(ontology.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsNull(ontology.VersionIRI);
        Assert.HasCount(5, ontology.Prefixes);
        Assert.AreEqual(1, ontology.Prefixes.Count(pfx => string.Equals(pfx.Name, RDFVocabulary.OWL.PREFIX, StringComparison.Ordinal)));
        Assert.AreEqual(1, ontology.Prefixes.Count(pfx => string.Equals(pfx.Name, RDFVocabulary.RDFS.PREFIX, StringComparison.Ordinal)));
        Assert.AreEqual(1, ontology.Prefixes.Count(pfx => string.Equals(pfx.Name, RDFVocabulary.RDF.PREFIX, StringComparison.Ordinal)));
        Assert.AreEqual(1, ontology.Prefixes.Count(pfx => string.Equals(pfx.Name, RDFVocabulary.XSD.PREFIX, StringComparison.Ordinal)));
        Assert.AreEqual(1, ontology.Prefixes.Count(pfx => string.Equals(pfx.Name, RDFVocabulary.XML.PREFIX, StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task ShouldReadDeclarationsFromGraphAsync()
    {
        RDFGraph graph = new RDFGraph();
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY));
        await graph.AddTripleAsync(new RDFTriple(RDFVocabulary.FOAF.PERSON, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS));
        await graph.AddTripleAsync(new RDFTriple(RDFVocabulary.FOAF.ORGANIZATION, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        await graph.AddTripleAsync(new RDFTriple(RDFVocabulary.XSD.INTEGER, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.DATATYPE));
        await graph.AddTripleAsync(new RDFTriple(RDFVocabulary.FOAF.KNOWS, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.OBJECT_PROPERTY));
        await graph.AddTripleAsync(new RDFTriple(RDFVocabulary.FOAF.NAME, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.DATATYPE_PROPERTY));
        await graph.AddTripleAsync(new RDFTriple(RDFVocabulary.FOAF.MAKER, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ANNOTATION_PROPERTY));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.NAMED_INDIVIDUAL));
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology);
        Assert.IsTrue(string.Equals(ontology.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsNull(ontology.VersionIRI);
        Assert.HasCount(7, ontology.DeclarationAxioms);
        Assert.AreEqual(1, ontology.DeclarationAxioms.Count(dax => dax.Entity is OWLClass daxCls
                                                                   && daxCls.GetIRI().Equals(RDFVocabulary.FOAF.PERSON)));
        Assert.AreEqual(1, ontology.DeclarationAxioms.Count(dax => dax.Entity is OWLClass daxCls
                                                                   && daxCls.GetIRI().Equals(RDFVocabulary.FOAF.ORGANIZATION)));
        Assert.AreEqual(1, ontology.DeclarationAxioms.Count(dax => dax.Entity is OWLDatatype daxDtt
                                                                   && daxDtt.GetIRI().Equals(RDFVocabulary.XSD.INTEGER)));
        Assert.AreEqual(1, ontology.DeclarationAxioms.Count(dax => dax.Entity is OWLObjectProperty daxObp
                                                                   && daxObp.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)));
        Assert.AreEqual(1, ontology.DeclarationAxioms.Count(dax => dax.Entity is OWLDataProperty daxDtp
                                                                   && daxDtp.GetIRI().Equals(RDFVocabulary.FOAF.NAME)));
        Assert.AreEqual(1, ontology.DeclarationAxioms.Count(dax => dax.Entity is OWLAnnotationProperty daxAnp
                                                                   && daxAnp.GetIRI().Equals(RDFVocabulary.FOAF.MAKER)));
        Assert.AreEqual(1, ontology.DeclarationAxioms.Count(dax => dax.Entity is OWLNamedIndividual daxIdv
                                                                   && daxIdv.GetIRI().Equals(new RDFResource("ex:Alice"))));
    }

    [TestMethod]
    public async Task ShouldReadBuiltInAnnotationAssertionsWithoutDeclarationFromGraphAsync()
    {
        //A vocabulary using rdfs:label, rdfs:comment and rdfs:seeAlso without ever declaring them as annotation properties
        RDFGraph graph = new RDFGraph();
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:Wine"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:Wine"), RDFVocabulary.RDFS.LABEL, new RDFPlainLiteral("Wine", "en")));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:Wine"), RDFVocabulary.RDFS.COMMENT, new RDFPlainLiteral("A wine", "en")));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:producedBy"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.OBJECT_PROPERTY));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:producedBy"), RDFVocabulary.RDFS.LABEL, new RDFPlainLiteral("produced by", "en")));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:rosso"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.NAMED_INDIVIDUAL));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:rosso"), RDFVocabulary.RDFS.SEE_ALSO, new RDFResource("ex:page")));

        //The built-in annotation properties are implicitly declared, so their assertions must be read anyway
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology);
        Assert.HasCount(4, ontology.AnnotationAxioms);
        Assert.IsTrue(ontology.AnnotationAxioms.TrueForAll(ax => ax is OWLAnnotationAssertion));
        Assert.AreEqual(1, ontology.AnnotationAxioms.OfType<OWLAnnotationAssertion>().Count(asn => asn.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.LABEL)
                                                                                                   && string.Equals(asn.SubjectIRI, "ex:Wine", StringComparison.Ordinal)
                                                                                                   && asn.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("Wine", "en"))));
        Assert.AreEqual(1, ontology.AnnotationAxioms.OfType<OWLAnnotationAssertion>().Count(asn => asn.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                                                                                                   && string.Equals(asn.SubjectIRI, "ex:Wine", StringComparison.Ordinal)
                                                                                                   && asn.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("A wine", "en"))));
        Assert.AreEqual(1, ontology.AnnotationAxioms.OfType<OWLAnnotationAssertion>().Count(asn => asn.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.LABEL)
                                                                                                   && string.Equals(asn.SubjectIRI, "ex:producedBy", StringComparison.Ordinal)
                                                                                                   && asn.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("produced by", "en"))));
        Assert.AreEqual(1, ontology.AnnotationAxioms.OfType<OWLAnnotationAssertion>().Count(asn => asn.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.SEE_ALSO)
                                                                                                   && string.Equals(asn.SubjectIRI, "ex:rosso", StringComparison.Ordinal)
                                                                                                   && string.Equals(asn.ValueIRI, "ex:page", StringComparison.Ordinal)));
        //The implicit declarations stay implicit: only the class, the object property and the individual are declared
        Assert.HasCount(3, ontology.DeclarationAxioms);
    }

    [TestMethod]
    public async Task ShouldReadDataPropertyRangeOfBuiltInDatatypeWithoutDeclarationFromGraphAsync()
    {
        //A data property ranging over xsd:decimal, which no vocabulary written in Turtle ever declares as a datatype
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix xsd: <http://www.w3.org/2001/XMLSchema#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:price a owl:DatatypeProperty ; rdfs:range xsd:decimal .
            """)));

        //The datatypes of the OWL2 datatype map are implicitly declared: the range is read and no declaration is added
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        OWLDataPropertyRange dataPropertyRange = ontology.DataPropertyAxioms.OfType<OWLDataPropertyRange>().Single();
        Assert.IsTrue(dataPropertyRange.DataProperty.GetIRI().Equals(new RDFResource("https://vallerosa.example/vocab#price")));
        Assert.IsTrue(dataPropertyRange.DataRangeExpression is OWLDatatype datatype
                      && datatype.GetIRI().Equals(RDFVocabulary.XSD.DECIMAL));
        Assert.IsEmpty(ontology.GetDeclarationAxiomsOfType<OWLDatatype>());
    }

    [TestMethod]
    public async Task ShouldNotReadDataPropertyRangeOfDatatypeOutsideDatatypeMapWithoutDeclarationFromGraphAsync()
    {
        //A data property ranging over xsd:gYear, which is not in the OWL2 datatype map
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix xsd: <http://www.w3.org/2001/XMLSchema#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:vintage a owl:DatatypeProperty ; rdfs:range xsd:gYear .
            """)));

        //Only the datatypes of the map are implicit: any other one keeps needing its declaration
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsEmpty(ontology.DataPropertyAxioms.OfType<OWLDataPropertyRange>().ToList());
    }

    [TestMethod]
    public async Task ShouldReadDataSomeValuesFromBuiltInDatatypeWithoutDeclarationFromGraphAsync()
    {
        //A restriction over a data property and xsd:string, used as the super class of a class
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix xsd: <http://www.w3.org/2001/XMLSchema#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:Wine a owl:Class ; rdfs:subClassOf [ a owl:Restriction ; owl:onProperty vr:name ; owl:someValuesFrom xsd:string ] .
            vr:name a owl:DatatypeProperty .
            """)));

        //The undeclared xsd:string is read as the data range of the restriction
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        OWLSubClassOf subClassOf = ontology.ClassAxioms.OfType<OWLSubClassOf>().Single();
        Assert.IsTrue(subClassOf.SuperClassExpression is OWLDataSomeValuesFrom someValuesFrom
                      && someValuesFrom.DataProperty.GetIRI().Equals(new RDFResource("https://vallerosa.example/vocab#name"))
                      && someValuesFrom.DataRangeExpression is OWLDatatype datatype
                      && datatype.GetIRI().Equals(RDFVocabulary.XSD.STRING));
    }

    [TestMethod]
    public async Task ShouldReadBuiltInClassesWithoutDeclarationFromGraphAsync()
    {
        //owl:Thing as filler of a restriction and as type of individuals, owl:Nothing as type of another one: the graph types neither as a class
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:madeFrom a owl:ObjectProperty .
            vr:barolo a owl:Thing , [ a owl:Restriction ; owl:onProperty vr:madeFrom ; owl:someValuesFrom owl:Thing ] .
            vr:barbaresco a owl:Thing .
            vr:phantom a owl:Nothing .
            """)));

        //owl:Thing and owl:Nothing are implicitly declared: restriction and class assertions are read, the individuals are declared, the two classes are not
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        List<OWLClassAssertion> classAssertions = ontology.GetAssertionAxiomsOfType<OWLClassAssertion>();
        Assert.HasCount(4, classAssertions);
        Assert.IsTrue(classAssertions.Any(asn => asn.IndividualExpression.GetIRI().Equals(new RDFResource("https://vallerosa.example/vocab#barolo"))
                                                 && asn.ClassExpression is OWLObjectSomeValuesFrom someValuesFrom
                                                 && someValuesFrom.ClassExpression is OWLClass filler
                                                 && filler.GetIRI().Equals(RDFVocabulary.OWL.THING)));
        Assert.IsTrue(classAssertions.Any(asn => asn.IndividualExpression.GetIRI().Equals(new RDFResource("https://vallerosa.example/vocab#barolo"))
                                                 && asn.ClassExpression is OWLClass cls && cls.GetIRI().Equals(RDFVocabulary.OWL.THING)));
        Assert.IsTrue(classAssertions.Any(asn => asn.IndividualExpression.GetIRI().Equals(new RDFResource("https://vallerosa.example/vocab#barbaresco"))
                                                 && asn.ClassExpression is OWLClass cls && cls.GetIRI().Equals(RDFVocabulary.OWL.THING)));
        Assert.IsTrue(classAssertions.Any(asn => asn.IndividualExpression.GetIRI().Equals(new RDFResource("https://vallerosa.example/vocab#phantom"))
                                                 && asn.ClassExpression is OWLClass cls && cls.GetIRI().Equals(RDFVocabulary.OWL.NOTHING)));
        Assert.HasCount(3, ontology.GetDeclarationAxiomsOfType<OWLNamedIndividual>());
        Assert.IsEmpty(ontology.GetDeclarationAxiomsOfType<OWLClass>());
    }

    [TestMethod]
    public async Task ShouldKeepDeclaredBuiltInClassFromGraphAsync()
    {
        //A graph declaring owl:Thing explicitly, as many vocabularies do, with an individual typed by it
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            owl:Thing a owl:Class .
            vr:barolo a owl:Thing .
            """)));

        //The declaration is kept as written and the class assertion is read once
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsTrue(ontology.GetDeclarationAxiomsOfType<OWLClass>().Single().Entity.GetIRI().Equals(RDFVocabulary.OWL.THING));
        Assert.IsTrue(ontology.GetAssertionAxiomsOfType<OWLClassAssertion>().Single() is { } classAssertion
                      && classAssertion.ClassExpression is OWLClass cls && cls.GetIRI().Equals(RDFVocabulary.OWL.THING)
                      && classAssertion.IndividualExpression.GetIRI().Equals(new RDFResource("https://vallerosa.example/vocab#barolo")));
    }

    [TestMethod]
    public async Task ShouldNotReadObjectPropertyRangeOfUnionWithUnrecognisedMemberFromGraphAsync()
    {
        //Two properties ranging over a union: the second union lists vr:Cellar, which the graph never types as a class
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:Wine a owl:Class .
            vr:Grape a owl:Class .
            vr:madeFrom a owl:ObjectProperty ; rdfs:range [ a owl:Class ; owl:unionOf ( vr:Wine vr:Grape ) ] .
            vr:storedIn a owl:ObjectProperty ; rdfs:range [ a owl:Class ; owl:unionOf ( vr:Wine vr:Cellar ) ] .
            """)));

        //The document loads: only the range over the union with the unrecognised member is left out
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        OWLObjectPropertyRange range = ontology.ObjectPropertyAxioms.OfType<OWLObjectPropertyRange>().Single();
        Assert.IsTrue(range.ObjectPropertyExpression.GetIRI().Equals(new RDFResource("https://vallerosa.example/vocab#madeFrom"))
                      && range.ClassExpression is OWLObjectUnionOf unionOf
                      && unionOf.ClassExpressions.Count == 2);
        Assert.HasCount(2, ontology.DeclarationAxioms.Where(declaration => declaration.Entity is OWLObjectProperty).ToList());
    }

    [TestMethod]
    public async Task ShouldNotReadUnionWithFewerMembersThanTheDocumentListsFromGraphAsync()
    {
        //A union of 3 classes, one of which the graph never types as a class
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:Product a owl:Class ; rdfs:subClassOf [ a owl:Class ; owl:unionOf ( vr:Wine vr:Oil vr:Vinegar ) ] .
            vr:Wine a owl:Class .
            vr:Oil a owl:Class .
            """)));

        //A union of 2 classes would say something the document does not say: the axiom is left out
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsEmpty(ontology.ClassAxioms.OfType<OWLSubClassOf>().ToList());
    }

    [TestMethod]
    public async Task ShouldNotReadIntersectionWithUnrecognisedMemberFromGraphAsync()
    {
        //An intersection of 2 classes, one of which the graph never types as a class
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:TuscanWine a owl:Class ; owl:equivalentClass [ a owl:Class ; owl:intersectionOf ( vr:Wine vr:TuscanProduct ) ] .
            vr:Wine a owl:Class .
            """)));

        //The document loads without the equivalence
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsEmpty(ontology.ClassAxioms.OfType<OWLEquivalentClasses>().ToList());
        Assert.HasCount(2, ontology.DeclarationAxioms.Where(declaration => declaration.Entity is OWLClass).ToList());
    }

    [TestMethod]
    public async Task ShouldNotReadObjectOneOfWithLiteralMemberFromGraphAsync()
    {
        //An enumeration of individuals that lists a literal among them
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:Colour a owl:Class ; owl:equivalentClass [ a owl:Class ; owl:oneOf ( vr:red "white" ) ] .
            """)));

        //The document loads without the equivalence
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsEmpty(ontology.ClassAxioms.OfType<OWLEquivalentClasses>().ToList());
    }

    [TestMethod]
    public async Task ShouldNotReadDataRangesWithUnrecognisedMemberFromGraphAsync()
    {
        //A union listing xsd:gYear (outside the OWL2 datatype map) and an enumeration listing an IRI among its literals
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix xsd: <http://www.w3.org/2001/XMLSchema#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:vintage a owl:DatatypeProperty ; rdfs:range [ a owl:DataRange ; owl:unionOf ( xsd:integer xsd:gYear ) ] .
            vr:colour a owl:DatatypeProperty ; rdfs:range [ a owl:DataRange ; owl:oneOf ( "red" vr:white ) ] .
            vr:grade a owl:DatatypeProperty ; rdfs:range [ a owl:DataRange ; owl:intersectionOf ( xsd:integer vr:Grade ) ] .
            """)));

        //The document loads without the 3 ranges
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsEmpty(ontology.DataPropertyAxioms.OfType<OWLDataPropertyRange>().ToList());
        Assert.HasCount(3, ontology.DeclarationAxioms.Where(declaration => declaration.Entity is OWLDataProperty).ToList());
    }

    [TestMethod]
    public async Task ShouldReadSameIndividualTowardsUntypedIRIFromGraphAsync()
    {
        //A grape linked to the DBpedia resource that describes it, which the local graph never types
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            @prefix vrd: <https://vallerosa.example/data#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:Grape a owl:Class .
            vrd:sangiovese a vr:Grape ; owl:sameAs <http://dbpedia.org/resource/Sangiovese> .
            """)));

        //Any IRI can be an individual without being declared or typed
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        OWLSameIndividual sameIndividual = ontology.AssertionAxioms.OfType<OWLSameIndividual>().Single();
        Assert.HasCount(2, sameIndividual.IndividualExpressions);
        Assert.IsTrue(sameIndividual.IndividualExpressions.OfType<OWLNamedIndividual>().Any(idv => idv.GetIRI().Equals(new RDFResource("https://vallerosa.example/data#sangiovese"))));
        Assert.IsTrue(sameIndividual.IndividualExpressions.OfType<OWLNamedIndividual>().Any(idv => idv.GetIRI().Equals(new RDFResource("http://dbpedia.org/resource/Sangiovese"))));
    }

    [TestMethod]
    public async Task ShouldReadDifferentIndividualsTowardsUntypedIRIFromGraphAsync()
    {
        //A grape declared different from a resource that the local graph never types
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            @prefix vrd: <https://vallerosa.example/data#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:Grape a owl:Class .
            vrd:sangiovese a vr:Grape ; owl:differentFrom <http://dbpedia.org/resource/Merlot> .
            """)));

        //Any IRI can be an individual without being declared or typed
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        OWLDifferentIndividuals differentIndividuals = ontology.AssertionAxioms.OfType<OWLDifferentIndividuals>().Single();
        Assert.HasCount(2, differentIndividuals.IndividualExpressions);
        Assert.IsTrue(differentIndividuals.IndividualExpressions.OfType<OWLNamedIndividual>().Any(idv => idv.GetIRI().Equals(new RDFResource("http://dbpedia.org/resource/Merlot"))));
    }

    [TestMethod]
    public async Task ShouldReadObjectPropertyAssertionTowardsUntypedIRIFromGraphAsync()
    {
        //A grape grown in an area that the local graph never types
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            @prefix vrd: <https://vallerosa.example/data#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:Grape a owl:Class .
            vr:grownIn a owl:ObjectProperty .
            vrd:sangiovese a vr:Grape ; vr:grownIn <http://dbpedia.org/resource/Tuscany> .
            """)));

        //Any IRI can be the target of a property assertion without being declared or typed
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        OWLObjectPropertyAssertion objectPropertyAssertion = ontology.AssertionAxioms.OfType<OWLObjectPropertyAssertion>().Single();
        Assert.IsTrue(objectPropertyAssertion.SourceIndividualExpression is OWLNamedIndividual source
                      && source.GetIRI().Equals(new RDFResource("https://vallerosa.example/data#sangiovese")));
        Assert.IsTrue(objectPropertyAssertion.TargetIndividualExpression is OWLNamedIndividual target
                      && target.GetIRI().Equals(new RDFResource("http://dbpedia.org/resource/Tuscany")));
    }

    [TestMethod]
    public async Task ShouldDeclareAndAnnotateMembersOfRDFSClassFromGraphAsync()
    {
        //An RDFS vocabulary: the class is an rdfs:Class and its member carries a label
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            @prefix vrd: <https://vallerosa.example/data#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:Grape a rdfs:Class .
            vrd:sangiovese a vr:Grape ; rdfs:label "Sangiovese" .
            """)));

        //The member of an rdfs:Class is declared as a named individual like the member of an owl:Class
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        RDFResource sangiovese = new RDFResource("https://vallerosa.example/data#sangiovese");
        Assert.HasCount(1, ontology.GetDeclarationAxiomsOfType<OWLNamedIndividual>());
        Assert.IsTrue(ontology.GetDeclarationAxiomsOfType<OWLNamedIndividual>().Single().Entity.GetIRI().Equals(sangiovese));
        Assert.IsTrue(ontology.AssertionAxioms.OfType<OWLClassAssertion>().Single() is { } classAssertion
                      && classAssertion.ClassExpression.GetIRI().Equals(new RDFResource("https://vallerosa.example/vocab#Grape"))
                      && classAssertion.IndividualExpression.GetIRI().Equals(sangiovese));
        Assert.IsTrue(ontology.AnnotationAxioms.OfType<OWLAnnotationAssertion>().Single() is { } annotationAssertion
                      && annotationAssertion.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.LABEL)
                      && string.Equals(annotationAssertion.SubjectIRI, sangiovese.ToString(), StringComparison.Ordinal)
                      && annotationAssertion.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("Sangiovese")));
    }

    [TestMethod]
    public async Task ShouldReadAnnotationAssertionOnUntypedIRIFromGraphAsync()
    {
        //A label on an IRI that the graph never types
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix vrd: <https://vallerosa.example/data#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vrd:mystery rdfs:label "Mystery" .
            """)));

        //Any IRI can be annotated without being declared (OWL2 Mapping to RDF Graphs, section 3.2.5)
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsTrue(ontology.AnnotationAxioms.OfType<OWLAnnotationAssertion>().Single() is { } annotationAssertion
                      && annotationAssertion.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.LABEL)
                      && string.Equals(annotationAssertion.SubjectIRI, "https://vallerosa.example/data#mystery", StringComparison.Ordinal)
                      && annotationAssertion.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("Mystery")));
    }

    [TestMethod]
    public async Task ShouldKeepOntologyAnnotationsOutOfAnnotationAssertionsFromGraphAsync()
    {
        //A comment on the ontology IRI itself
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            <https://vallerosa.example/ontology> a owl:Ontology ; rdfs:comment "The Vallerosa catalog" .
            """)));

        //The header annotations are ontology annotations: no assertion is produced for them
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.HasCount(1, ontology.Annotations);
        Assert.IsEmpty(ontology.AnnotationAxioms.OfType<OWLAnnotationAssertion>().ToList());
    }

    [TestMethod]
    public async Task ShouldNotReadAxiomAnnotationsAsAnnotationAssertionsFromGraphAsync()
    {
        //A subclass axiom annotated through an owl:Axiom reification, whose blank node carries a comment
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            rdfs:comment a owl:AnnotationProperty .
            vr:Grape a owl:Class ; rdfs:subClassOf vr:Fruit .
            vr:Fruit a owl:Class .
            [] a owl:Axiom ; owl:annotatedSource vr:Grape ; owl:annotatedProperty rdfs:subClassOf ; owl:annotatedTarget vr:Fruit ;
               rdfs:comment "A grape is a fruit" .
            """)));

        //The comment annotates the axiom: the reification node is never the subject of an annotation assertion
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsEmpty(ontology.AnnotationAxioms.OfType<OWLAnnotationAssertion>().ToList());
        Assert.HasCount(1, ontology.ClassAxioms.OfType<OWLSubClassOf>().Single().Annotations);
    }

    [TestMethod]
    public async Task ShouldReadAnnotationAssertionOnAnonymousIndividualFromGraphAsync()
    {
        //A grape without an IRI that carries a label
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:Grape a owl:Class .
            _:g a vr:Grape ; rdfs:label "Unknown grape" .
            """)));

        //The anonymous individual is annotated like any IRI (OWL2 Mapping to RDF Graphs, section 3.2.5)
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        OWLClassAssertion classAssertion = ontology.AssertionAxioms.OfType<OWLClassAssertion>().Single();
        Assert.IsInstanceOfType<OWLAnonymousIndividual>(classAssertion.IndividualExpression);
        OWLAnnotationAssertion annotationAssertion = ontology.AnnotationAxioms.OfType<OWLAnnotationAssertion>().Single();
        Assert.IsTrue(annotationAssertion.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.LABEL));
        Assert.AreEqual(classAssertion.IndividualExpression.GetIRI().ToString(), annotationAssertion.SubjectIRI);
        Assert.IsTrue(annotationAssertion.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("Unknown grape")));
    }

    [TestMethod]
    public async Task ShouldReadAnonymousIndividualWithBlankNodeLabelStartingWithDigitFromGraphAsync()
    {
        //A grape without an IRI whose blank node label starts with a digit, like the GUIDs given by RDFSharp to unlabelled blank nodes
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:Grape a owl:Class .
            _:5g a vr:Grape ; rdfs:label "Unknown grape" .
            """)));

        //The label is not an xsd:NCName: the anonymous individual gets a prefixed node ID, which its annotation assertion follows
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        OWLAnonymousIndividual anonymousIndividual = (OWLAnonymousIndividual)ontology.AssertionAxioms.OfType<OWLClassAssertion>().Single().IndividualExpression;
        Assert.AreEqual("ANON5g", anonymousIndividual.NodeID);
        OWLAnnotationAssertion annotationAssertion = ontology.AnnotationAxioms.OfType<OWLAnnotationAssertion>().Single();
        Assert.AreEqual(anonymousIndividual.GetIRI().ToString(), annotationAssertion.SubjectIRI);
    }

    [TestMethod]
    public async Task ShouldReadAnonymousIndividualFromUnlabelledBlankNodeOfGraphAsync()
    {
        //The blank node of an untyped individual in RDF/XML has no label: RDFSharp names it with a GUID, which starts with a digit about 10 times out of 16
        const string rdfXml = "<rdf:RDF xml:base=\"http://example.org/ont\" xmlns:owl=\"http://www.w3.org/2002/07/owl#\" xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\">"
                              + "<owl:Ontology rdf:about=\"\"/><owl:Class rdf:about=\"http://example.org/C\"/>"
                              + "<owl:Thing><rdf:type rdf:resource=\"http://example.org/C\"/></owl:Thing></rdf:RDF>";

        //Every run must load the anonymous individual, whatever label the blank node got
        for (int i = 0; i < 32; i++)
        {
            RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.RdfXml, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(rdfXml)));
            OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

            Assert.IsTrue(ontology.AssertionAxioms.OfType<OWLClassAssertion>().Any(asn => asn.IndividualExpression is OWLAnonymousIndividual));
        }
    }

    [TestMethod]
    public async Task ShouldReadAnnotationAssertionOnAnonymousIndividualOfSameIndividualFromGraphAsync()
    {
        //A grape without an IRI that appears only as a member of an owl:sameAs
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:Grape a owl:Class .
            vr:sangiovese a owl:NamedIndividual .
            vr:sangiovese owl:sameAs _:g .
            _:g rdfs:label "Unknown grape" .
            """)));

        //The anonymous individual is found through the SameIndividual axiom: it has no class or property assertion
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsEmpty(ontology.AssertionAxioms.OfType<OWLClassAssertion>().ToList());
        OWLSameIndividual sameIndividual = ontology.AssertionAxioms.OfType<OWLSameIndividual>().Single();
        OWLAnonymousIndividual anonymousIndividual = sameIndividual.IndividualExpressions.OfType<OWLAnonymousIndividual>().Single();
        OWLAnnotationAssertion annotationAssertion = ontology.AnnotationAxioms.OfType<OWLAnnotationAssertion>().Single();
        Assert.IsTrue(annotationAssertion.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.LABEL));
        Assert.AreEqual(anonymousIndividual.GetIRI().ToString(), annotationAssertion.SubjectIRI);
        Assert.IsTrue(annotationAssertion.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("Unknown grape")));
    }

    [TestMethod]
    public async Task ShouldWarnOnReadingRDFPropertyOnlyFromGraphAsync()
    {
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdf: <http://www.w3.org/1999/02/22-rdf-syntax-ns#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:untypedWarnedProperty a rdf:Property .
            vr:objectTypedProperty a rdf:Property , owl:ObjectProperty .
            vr:datatypeTypedProperty a rdf:Property , owl:DatatypeProperty .
            vr:annotationTypedProperty a rdf:Property , owl:AnnotationProperty .
            """)));

        //OnWarning is a static event: it is subscribed and released around the call to keep the captured messages from leaking across tests
        List<string> warnings = [];
        void Handler(string message) => warnings.Add(message);
        OWLEvents.OnWarning += Handler;
        try { _ = await OWLOntologyLoader.LoadAsync(graph); }
        finally { OWLEvents.OnWarning -= Handler; }

        //Only the property typed rdf:Property alone is reported
        List<string> propertyWarnings = warnings.Where(warning => warning.Contains("vallerosa.example/vocab#")).ToList();
        Assert.HasCount(1, propertyWarnings);
        Assert.EndsWith(";WARNING;Property 'https://vallerosa.example/vocab#untypedWarnedProperty' is typed rdf:Property only, so it is left out of the ontology together with its domain, range and assertions: type it as owl:ObjectProperty, owl:DatatypeProperty or owl:AnnotationProperty to keep it", propertyWarnings[0]);
    }

    [TestMethod]
    public async Task ShouldLeaveOutPropertyAssertionsOnValueOfWrongKindFromGraphAsync()
    {
        //Each property has one value of its kind and one of the other
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix skos: <http://www.w3.org/2004/02/skos/core#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:madeFrom a owl:ObjectProperty .
            vr:bottles a owl:DatatypeProperty .
            vr:chianti vr:madeFrom vr:sangiovese , "Sangiovese" .
            vr:chianti vr:bottles 1200 , vr:manyBottles .
            """)));

        (OWLOntology ontology, List<string> warnings) = await LoadWithWarningsAsync(graph);

        //The values of the right kind are read, the others are lost with a warning that names them
        Assert.HasCount(2, ontology.AssertionAxioms);
        Assert.AreEqual("https://vallerosa.example/vocab#sangiovese", ontology.AssertionAxioms.OfType<OWLObjectPropertyAssertion>().Single().TargetIndividualExpression.GetIRI().ToString());
        Assert.IsTrue(ontology.AssertionAxioms.OfType<OWLDataPropertyAssertion>().Single().Literal.GetLiteral().Equals(new RDFTypedLiteral("1200", RDFDatatypeRegister.GetDatatype(RDFModelEnums.RDFDatatypes.XSD_INTEGER))));
        Assert.HasCount(2, warnings);
        Assert.IsTrue(warnings.Any(warning => warning.EndsWith(";WARNING;Assertion 'https://vallerosa.example/vocab#chianti https://vallerosa.example/vocab#madeFrom Sangiovese' is left out of the ontology: an object property needs an individual as value, not a literal")));
        Assert.IsTrue(warnings.Any(warning => warning.EndsWith(";WARNING;Assertion 'https://vallerosa.example/vocab#chianti https://vallerosa.example/vocab#bottles https://vallerosa.example/vocab#manyBottles' is left out of the ontology: a data property needs a literal as value, not a resource")));
    }

    [TestMethod]
    public async Task ShouldReadValuesOfPropertyOfMoreKindsWithoutWarningFromGraphAsync()
    {
        //Each property has a second kind, which takes the value that the first one cannot
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix skos: <http://www.w3.org/2004/02/skos/core#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:madeFrom a owl:ObjectProperty .
            vr:bottles a owl:DatatypeProperty .
            vr:madeFrom a owl:DatatypeProperty .
            vr:source a owl:ObjectProperty , owl:AnnotationProperty .
            vr:note a owl:DatatypeProperty , owl:AnnotationProperty .
            vr:chianti vr:madeFrom vr:sangiovese , "Sangiovese" .
            vr:chianti vr:source "Cellar book" .
            vr:chianti vr:note vr:cellarBook .
            """)));

        (OWLOntology ontology, List<string> warnings) = await LoadWithWarningsAsync(graph);

        //Nothing is lost, so nothing is reported
        Assert.IsEmpty(warnings);
        Assert.HasCount(1, ontology.AssertionAxioms.OfType<OWLObjectPropertyAssertion>().ToList());
        Assert.HasCount(1, ontology.AssertionAxioms.OfType<OWLDataPropertyAssertion>().ToList());
        Assert.HasCount(2, ontology.AnnotationAxioms.OfType<OWLAnnotationAssertion>().ToList());
    }

    [TestMethod]
    [DataRow("owl:sourceIndividual vr:chianti ; owl:assertionProperty vr:madeFrom ; owl:targetIndividual \"Merlot\"", "owl:targetIndividual needs an object property between 2 individuals")]
    [DataRow("owl:sourceIndividual \"Chianti\" ; owl:assertionProperty vr:madeFrom ; owl:targetIndividual vr:merlot", "owl:targetIndividual needs an object property between 2 individuals")]
    [DataRow("owl:sourceIndividual vr:chianti ; owl:assertionProperty vr:bottles ; owl:targetIndividual vr:merlot", "owl:targetIndividual needs an object property between 2 individuals")]
    [DataRow("owl:sourceIndividual vr:chianti ; owl:assertionProperty vr:bottles ; owl:targetValue vr:merlot", "owl:targetValue needs a data property between an individual and a literal")]
    [DataRow("owl:sourceIndividual \"Chianti\" ; owl:assertionProperty vr:bottles ; owl:targetValue 0", "owl:targetValue needs a data property between an individual and a literal")]
    [DataRow("owl:sourceIndividual vr:chianti ; owl:assertionProperty vr:madeFrom ; owl:targetValue \"Merlot\"", "owl:targetValue needs a data property between an individual and a literal")]
    public async Task ShouldLeaveOutNegativeAssertionOfWrongKindFromGraphAsync(string negativeAssertion, string expectedReason)
    {
        //A well formed negative assertion of each kind stands beside the wrong one
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            $"""
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix skos: <http://www.w3.org/2004/02/skos/core#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:madeFrom a owl:ObjectProperty .
            vr:bottles a owl:DatatypeProperty .
            [] a owl:NegativePropertyAssertion ; owl:sourceIndividual vr:chianti ; owl:assertionProperty vr:madeFrom ; owl:targetIndividual vr:nebbiolo .
            [] a owl:NegativePropertyAssertion ; owl:sourceIndividual vr:chianti ; owl:assertionProperty vr:bottles ; owl:targetValue 7 .
            [] a owl:NegativePropertyAssertion ; {negativeAssertion} .
            """)));

        (OWLOntology ontology, List<string> warnings) = await LoadWithWarningsAsync(graph);

        //Only the wrong one is lost
        Assert.HasCount(1, ontology.AssertionAxioms.OfType<OWLNegativeObjectPropertyAssertion>().ToList());
        Assert.HasCount(1, ontology.AssertionAxioms.OfType<OWLNegativeDataPropertyAssertion>().ToList());
        Assert.HasCount(1, warnings);
        Assert.Contains(";WARNING;Negative assertion '", warnings[0]);
        Assert.EndsWith($"' is left out of the ontology: {expectedReason}", warnings[0]);
    }

    [TestMethod]
    public async Task ShouldLeaveOutLiteralsOfSKOSMemberListFromGraphAsync()
    {
        //One ordered collection has a literal among its members, the other has a literal in place of the list
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix skos: <http://www.w3.org/2004/02/skos/core#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:madeFrom a owl:ObjectProperty .
            vr:bottles a owl:DatatypeProperty .
            skos:memberList a owl:ObjectProperty .
            vr:tasting skos:memberList ( vr:chianti "Barolo" ) .
            vr:dinner skos:memberList "Chianti" .
            """)));

        (OWLOntology ontology, List<string> warnings) = await LoadWithWarningsAsync(graph);

        //The first collection keeps its good member, the second has none to read
        OWLObjectPropertyAssertion memberAssertion = ontology.AssertionAxioms.OfType<OWLObjectPropertyAssertion>().Single();
        Assert.AreEqual("https://vallerosa.example/vocab#tasting", memberAssertion.SourceIndividualExpression.GetIRI().ToString());
        Assert.AreEqual("https://vallerosa.example/vocab#chianti", memberAssertion.TargetIndividualExpression.GetIRI().ToString());
        Assert.HasCount(2, warnings);
        Assert.IsTrue(warnings.Any(warning => warning.EndsWith(";WARNING;Member 'Barolo' of the ordered collection 'https://vallerosa.example/vocab#tasting' is left out of the ontology: skos:member needs an individual as value, not a literal")));
        Assert.IsTrue(warnings.Any(warning => warning.EndsWith(";WARNING;Assertion 'https://vallerosa.example/vocab#dinner http://www.w3.org/2004/02/skos/core#memberList Chianti' is left out of the ontology: an object property needs an individual as value, not a literal")));
    }

    //Loads the graph and collects the warnings it raises about the vr: vocabulary
    private static async Task<(OWLOntology, List<string>)> LoadWithWarningsAsync(RDFGraph graph)
    {
        //OnWarning is a static event heard by every test in progress: the handler is released after the call and the vocabulary tells its own warnings
        List<string> warnings = [];
        void Handler(string message) => warnings.Add(message);
        OWLEvents.OnWarning += Handler;
        try { return (await OWLOntologyLoader.LoadAsync(graph), warnings.Where(warning => warning.Contains("https://vallerosa.example/vocab#")).ToList()); }
        finally { OWLEvents.OnWarning -= Handler; }
    }

    [TestMethod]
    public async Task ShouldNotReadAnnotationAssertionOnRestrictionFromGraphAsync()
    {
        //A restriction node that carries a comment
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:Grape a owl:Class .
            vr:Fruit a owl:Class .
            vr:Wine a owl:Class .
            vr:comesFrom a owl:ObjectProperty .
            vr:Grape rdfs:subClassOf [ a owl:Restriction ; owl:onProperty vr:comesFrom ; owl:someValuesFrom vr:Fruit ; rdfs:comment "Where it comes from" ] .
            """)));

        //Only anonymous individuals are annotated: the blank node of a class expression is not
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsEmpty(ontology.AnnotationAxioms.OfType<OWLAnnotationAssertion>().ToList());
    }

    [TestMethod]
    public async Task ShouldRoundTripAnnotationAssertionOnAnonymousIndividualThroughOWL2XMLAsync()
    {
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix vr: <https://vallerosa.example/vocab#> .
            <https://vallerosa.example/ontology> a owl:Ontology .
            vr:Grape a owl:Class .
            _:g a vr:Grape ; rdfs:label "Unknown grape" .
            """)));
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        //The assertion on the anonymous individual survives the write and the read of OWL2/XML
        MemoryStream stream = new MemoryStream();
        await ontology.ToStreamAsync(OWLEnums.OWLFormats.OWL2XML, stream);
        OWLOntology reloadedOntology = await OWLOntology.FromStreamAsync(OWLEnums.OWLFormats.OWL2XML, new MemoryStream(stream.ToArray()));

        OWLClassAssertion classAssertion = reloadedOntology.AssertionAxioms.OfType<OWLClassAssertion>().Single();
        OWLAnnotationAssertion annotationAssertion = reloadedOntology.AnnotationAxioms.OfType<OWLAnnotationAssertion>().Single();
        Assert.IsTrue(annotationAssertion.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.LABEL));
        Assert.AreEqual(classAssertion.IndividualExpression.GetIRI().ToString(), annotationAssertion.SubjectIRI);
        Assert.IsTrue(annotationAssertion.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("Unknown grape")));
    }

    [TestMethod]
    public async Task ShouldNotDuplicateDeclaredBuiltInAnnotationAssertionsFromGraphAsync()
    {
        //A vocabulary that explicitly declares rdfs:label, which is also one of the implicitly declared built-in annotation properties
        RDFGraph graph = new RDFGraph();
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:Wine"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:Wine"), RDFVocabulary.RDFS.LABEL, new RDFPlainLiteral("Wine", "en")));
        await graph.AddTripleAsync(new RDFTriple(RDFVocabulary.RDFS.LABEL, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ANNOTATION_PROPERTY));

        //The assertion of the declared built-in must be read once only
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology);
        Assert.HasCount(1, ontology.AnnotationAxioms.OfType<OWLAnnotationAssertion>().ToList());
    }

    [TestMethod]
    public async Task ShouldReadEveryBuiltInAnnotationOfAllDisjointClassesFromGraphAsync()
    {
        //A disjointness among three classes annotated with a comment and with a version, both built-in annotation properties
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix ex: <http://example.org/> .
            ex:ont a owl:Ontology .
            ex:RedWine a owl:Class . ex:WhiteWine a owl:Class . ex:RoseWine a owl:Class .
            [] a owl:AllDisjointClasses ; owl:members ( ex:RedWine ex:WhiteWine ex:RoseWine ) ;
               rdfs:comment "Colours of the catalog" ; owl:versionInfo "2025 edition" .
            """)));

        //Every built-in annotation property can annotate the axiom, owl:versionInfo as well as rdfs:comment
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        OWLDisjointClasses disjointClasses = ontology.ClassAxioms.OfType<OWLDisjointClasses>().Single();
        Assert.HasCount(3, disjointClasses.ClassExpressions);
        Assert.HasCount(2, disjointClasses.Annotations);
        Assert.IsTrue(disjointClasses.Annotations.Any(ann => ann.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                                                             && ann.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("Colours of the catalog"))));
        Assert.IsTrue(disjointClasses.Annotations.Any(ann => ann.AnnotationProperty.GetIRI().Equals(RDFVocabulary.OWL.VERSION_INFO)
                                                             && ann.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("2025 edition"))));
    }

    [TestMethod]
    public async Task ShouldNotDuplicateDeprecatedClassAnnotationAssertionFromGraphAsync()
    {
        //A deprecated class stated both through owl:DeprecatedClass and through the owl:deprecated annotation
        RDFGraph graph = new RDFGraph();
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:OldWine"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:OldWine"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.DEPRECATED_CLASS));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:OldWine"), RDFVocabulary.OWL.DEPRECATED, new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN)));

        //The deprecation derived from owl:DeprecatedClass and the one read from the graph are the same assertion
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology);
        Assert.AreEqual(1, ontology.AnnotationAxioms.OfType<OWLAnnotationAssertion>().Count(asn => asn.AnnotationProperty.GetIRI().Equals(RDFVocabulary.OWL.DEPRECATED)
                                                                                                   && string.Equals(asn.SubjectIRI, "ex:OldWine", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task ShouldReadOntologyAnnotationsFromGraphAsync()
    {
        RDFGraph graph = new RDFGraph();
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont2"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont2"), RDFVocabulary.OWL.VERSION_IRI, new RDFResource("ex:ont/v2")));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont2"), RDFVocabulary.OWL.BACKWARD_COMPATIBLE_WITH, new RDFResource("ex:ont1")));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont2"), RDFVocabulary.OWL.INCOMPATIBLE_WITH, new RDFResource("ex:ont0")));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont2"), RDFVocabulary.OWL.PRIOR_VERSION, new RDFResource("ex:ont1")));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont2"), RDFVocabulary.OWL.VERSION_INFO, new RDFPlainLiteral("v2")));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont2"), RDFVocabulary.OWL.DEPRECATED, RDFTypedLiteral.True));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont2"), RDFVocabulary.RDFS.COMMENT, new RDFPlainLiteral("comment")));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont2"), RDFVocabulary.RDFS.LABEL, new RDFPlainLiteral("label", "en-US")));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont2"), RDFVocabulary.RDFS.SEE_ALSO, new RDFResource("ex:ont2/seeAlso")));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont2"), RDFVocabulary.RDFS.IS_DEFINED_BY, new RDFResource("ex:ont2")));
        await graph.AddTripleAsync(new RDFTriple(RDFVocabulary.DC.CREATOR, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ANNOTATION_PROPERTY));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont2"), RDFVocabulary.DC.CREATOR, new RDFResource("ex:Test")));
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology);
        Assert.IsTrue(string.Equals(ontology.IRI, "ex:ont2", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology.VersionIRI, "ex:ont/v2", StringComparison.Ordinal));
        Assert.HasCount(10, ontology.Annotations);
        Assert.AreEqual(1, ontology.Annotations.Count(ann => ann.AnnotationProperty.GetIRI().Equals(RDFVocabulary.OWL.BACKWARD_COMPATIBLE_WITH)));
        Assert.AreEqual(1, ontology.Annotations.Count(ann => ann.AnnotationProperty.GetIRI().Equals(RDFVocabulary.OWL.INCOMPATIBLE_WITH)));
        Assert.AreEqual(1, ontology.Annotations.Count(ann => ann.AnnotationProperty.GetIRI().Equals(RDFVocabulary.OWL.PRIOR_VERSION)));
        Assert.AreEqual(1, ontology.Annotations.Count(ann => ann.AnnotationProperty.GetIRI().Equals(RDFVocabulary.OWL.VERSION_INFO)));
        Assert.AreEqual(1, ontology.Annotations.Count(ann => ann.AnnotationProperty.GetIRI().Equals(RDFVocabulary.OWL.DEPRECATED)));
        Assert.AreEqual(1, ontology.Annotations.Count(ann => ann.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)));
        Assert.AreEqual(1, ontology.Annotations.Count(ann => ann.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.LABEL)));
        Assert.AreEqual(1, ontology.Annotations.Count(ann => ann.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.SEE_ALSO)));
        Assert.AreEqual(1, ontology.Annotations.Count(ann => ann.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.IS_DEFINED_BY)));
        Assert.AreEqual(1, ontology.Annotations.Count(ann => ann.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.CREATOR)));
    }

    [TestMethod]
    public async Task ShouldReadOntologyNestedAnnotationsFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.Annotations.Add(
            new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("annotation")))
            {
                Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new OWLLiteral(new RDFPlainLiteral("nested annotation")))
                {
                    Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DESCRIPTION), new RDFResource("ex:ann"))
                }
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.HasCount(1, ontology2.Annotations);
        Assert.IsTrue(ontology2.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DESCRIPTION)
                      && ontology2.Annotations.Single().ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("annotation")));
        Assert.IsTrue(ontology2.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DESCRIPTION)
                      && ontology2.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("nested annotation")));
        Assert.IsTrue(ontology2.Annotations.Single().Annotation.Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DESCRIPTION)
                      && ontology2.Annotations.Single().Annotation.Annotation.ValueIRI.Equals("ex:ann", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldReadAsymmetricObjectPropertyFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.ObjectPropertyAxioms.Add(
            new OWLAsymmetricObjectProperty(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLAsymmetricObjectProperty(
                new OWLObjectInverseOf(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.ObjectPropertyAxioms);
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[0] is OWLAsymmetricObjectProperty
                      {
                          ObjectPropertyExpression: OWLObjectProperty objProp
                      } asymObjProp
                      && objProp.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && asymObjProp.Annotations.Count == 1
                      && asymObjProp.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(asymObjProp.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && asymObjProp.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && asymObjProp.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[1] is OWLAsymmetricObjectProperty
                      {
                          ObjectPropertyExpression: OWLObjectInverseOf objInvOf
                      } asymObjProp1
                      && objInvOf.ObjectProperty.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && asymObjProp1.Annotations.Count == 2
                      && asymObjProp1.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(asymObjProp1.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && asymObjProp1.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && asymObjProp1.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && asymObjProp1.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(asymObjProp1.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && asymObjProp1.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && asymObjProp1.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadSymmetricObjectPropertyFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.ObjectPropertyAxioms.Add(
            new OWLSymmetricObjectProperty(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLSymmetricObjectProperty(
                new OWLObjectInverseOf(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.ObjectPropertyAxioms);
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[0] is OWLSymmetricObjectProperty
                      {
                          ObjectPropertyExpression: OWLObjectProperty objProp
                      } symObjProp
                      && objProp.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && symObjProp.Annotations.Count == 1
                      && symObjProp.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(symObjProp.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && symObjProp.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && symObjProp.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[1] is OWLSymmetricObjectProperty
                      {
                          ObjectPropertyExpression: OWLObjectInverseOf objInvOf
                      } symObjProp1
                      && objInvOf.ObjectProperty.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && symObjProp1.Annotations.Count == 2
                      && symObjProp1.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(symObjProp1.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && symObjProp1.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && symObjProp1.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && symObjProp1.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(symObjProp1.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && symObjProp1.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && symObjProp1.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadIrreflexiveObjectPropertyFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.ObjectPropertyAxioms.Add(
            new OWLIrreflexiveObjectProperty(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLIrreflexiveObjectProperty(
                new OWLObjectInverseOf(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.ObjectPropertyAxioms);
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[0] is OWLIrreflexiveObjectProperty
                      {
                          ObjectPropertyExpression: OWLObjectProperty objProp
                      } irrefObjProp
                      && objProp.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && irrefObjProp.Annotations.Count == 1
                      && irrefObjProp.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(irrefObjProp.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && irrefObjProp.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && irrefObjProp.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[1] is OWLIrreflexiveObjectProperty
                      {
                          ObjectPropertyExpression: OWLObjectInverseOf objInvOf
                      } irrefObjProp1
                      && objInvOf.ObjectProperty.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && irrefObjProp1.Annotations.Count == 2
                      && irrefObjProp1.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(irrefObjProp1.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && irrefObjProp1.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && irrefObjProp1.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && irrefObjProp1.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(irrefObjProp1.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && irrefObjProp1.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && irrefObjProp1.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadReflexiveObjectPropertyFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.ObjectPropertyAxioms.Add(
            new OWLReflexiveObjectProperty(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLReflexiveObjectProperty(
                new OWLObjectInverseOf(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.ObjectPropertyAxioms);
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[0] is OWLReflexiveObjectProperty
                      {
                          ObjectPropertyExpression: OWLObjectProperty objProp
                      } refObjProp
                      && objProp.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && refObjProp.Annotations.Count == 1
                      && refObjProp.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(refObjProp.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && refObjProp.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && refObjProp.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[1] is OWLReflexiveObjectProperty
                      {
                          ObjectPropertyExpression: OWLObjectInverseOf objInvOf
                      } refObjProp1
                      && objInvOf.ObjectProperty.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && refObjProp1.Annotations.Count == 2
                      && refObjProp1.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(refObjProp1.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && refObjProp1.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && refObjProp1.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && refObjProp1.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(refObjProp1.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && refObjProp1.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && refObjProp1.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadAxiomsOfNamedPropertiesWithInverseOfOnThePropertiesThemselvesFromGraphAsync()
    {
        //owl:inverseOf between named properties is an InverseObjectProperties axiom: it must not turn their other axioms into axioms on the inverses
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:broader"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.OBJECT_PROPERTY));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:broader"), RDFVocabulary.RDFS.SUB_PROPERTY_OF, new RDFResource("ex:broaderTransitive")));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:broader"), RDFVocabulary.OWL.INVERSE_OF, new RDFResource("ex:narrower")));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:narrower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.OBJECT_PROPERTY));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:narrower"), RDFVocabulary.OWL.INVERSE_OF, new RDFResource("ex:broader")));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:broaderTransitive"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.OBJECT_PROPERTY));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:broaderTransitive"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.TRANSITIVE_PROPERTY));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:broaderTransitive"), RDFVocabulary.OWL.INVERSE_OF, new RDFResource("ex:narrowerTransitive")));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:narrowerTransitive"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.OBJECT_PROPERTY));
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        //The sub property and the transitivity are read on the named properties, as the graph states them
        OWLSubObjectPropertyOf subObjectPropertyOf = ontology.GetObjectPropertyAxiomsOfType<OWLSubObjectPropertyOf>().Single();
        Assert.IsTrue(subObjectPropertyOf.SubObjectPropertyExpression is OWLObjectProperty { IRI: "ex:broader" });
        Assert.IsTrue(subObjectPropertyOf.SuperObjectPropertyExpression is OWLObjectProperty { IRI: "ex:broaderTransitive" });
        OWLTransitiveObjectProperty transitiveObjectProperty = ontology.GetObjectPropertyAxiomsOfType<OWLTransitiveObjectProperty>().Single();
        Assert.IsTrue(transitiveObjectProperty.ObjectPropertyExpression is OWLObjectProperty { IRI: "ex:broaderTransitive" });
        Assert.IsNotEmpty(ontology.GetObjectPropertyAxiomsOfType<OWLInverseObjectProperties>());
    }

    [TestMethod]
    public async Task ShouldReadPropertyTypedOnlyWithObjectPropertyCharacteristicAsObjectPropertyFromGraphAsync()
    {
        //As FOAF types foaf:isPrimaryTopicOf: rdf:Property and owl:InverseFunctionalProperty, without owl:ObjectProperty
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:isPrimaryTopicOf"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.PROPERTY));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:isPrimaryTopicOf"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.INVERSE_FUNCTIONAL_PROPERTY));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:isPrimaryTopicOf"), RDFVocabulary.RDFS.SUB_PROPERTY_OF, new RDFResource("ex:page")));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:page"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.OBJECT_PROPERTY));
        long triplesCount = graph.TriplesCount;
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        //Only object properties are inverse functional, so the property is declared as one and keeps its axioms
        Assert.IsTrue(ontology.DeclarationAxioms.Any(ax => ax.Entity is OWLObjectProperty { IRI: "ex:isPrimaryTopicOf" }));
        Assert.IsTrue(ontology.GetObjectPropertyAxiomsOfType<OWLInverseFunctionalObjectProperty>().Single().ObjectPropertyExpression is OWLObjectProperty { IRI: "ex:isPrimaryTopicOf" });
        Assert.IsTrue(ontology.GetObjectPropertyAxiomsOfType<OWLSubObjectPropertyOf>().Single().SubObjectPropertyExpression is OWLObjectProperty { IRI: "ex:isPrimaryTopicOf" });

        //The caller's graph is left as it was given
        Assert.AreEqual(triplesCount, graph.TriplesCount);
    }

    [TestMethod]
    public async Task ShouldReadTransitiveObjectPropertyFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.ObjectPropertyAxioms.Add(
            new OWLTransitiveObjectProperty(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLTransitiveObjectProperty(
                new OWLObjectInverseOf(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.ObjectPropertyAxioms);
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[0] is OWLTransitiveObjectProperty
                      {
                          ObjectPropertyExpression: OWLObjectProperty objProp
                      } transObjProp
                      && objProp.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && transObjProp.Annotations.Count == 1
                      && transObjProp.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(transObjProp.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && transObjProp.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && transObjProp.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[1] is OWLTransitiveObjectProperty
                      {
                          ObjectPropertyExpression: OWLObjectInverseOf objInvOf
                      } transObjProp1
                      && objInvOf.ObjectProperty.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && transObjProp1.Annotations.Count == 2
                      && transObjProp1.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(transObjProp1.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && transObjProp1.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && transObjProp1.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && transObjProp1.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(transObjProp1.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && transObjProp1.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && transObjProp1.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadInverseFunctionalObjectPropertyFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.ObjectPropertyAxioms.Add(
            new OWLInverseFunctionalObjectProperty(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLInverseFunctionalObjectProperty(
                new OWLObjectInverseOf(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.ObjectPropertyAxioms);
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[0] is OWLInverseFunctionalObjectProperty
                      {
                          ObjectPropertyExpression: OWLObjectProperty objProp
                      } invfuncObjProp
                      && objProp.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && invfuncObjProp.Annotations.Count == 1
                      && invfuncObjProp.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(invfuncObjProp.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && invfuncObjProp.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && invfuncObjProp.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[1] is OWLInverseFunctionalObjectProperty
                      {
                          ObjectPropertyExpression: OWLObjectInverseOf objInvOf
                      } invfuncObjProp1
                      && objInvOf.ObjectProperty.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && invfuncObjProp1.Annotations.Count == 2
                      && invfuncObjProp1.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(invfuncObjProp1.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && invfuncObjProp1.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && invfuncObjProp1.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && invfuncObjProp1.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(invfuncObjProp1.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && invfuncObjProp1.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && invfuncObjProp1.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadFunctionalObjectPropertyFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.ObjectPropertyAxioms.Add(
            new OWLFunctionalObjectProperty(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLFunctionalObjectProperty(
                new OWLObjectInverseOf(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.ObjectPropertyAxioms);
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[0] is OWLFunctionalObjectProperty
                      {
                          ObjectPropertyExpression: OWLObjectProperty objProp
                      } funcObjProp
                      && objProp.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && funcObjProp.Annotations.Count == 1
                      && funcObjProp.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(funcObjProp.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && funcObjProp.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && funcObjProp.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[1] is OWLFunctionalObjectProperty
                      {
                          ObjectPropertyExpression: OWLObjectInverseOf objInvOf
                      } funcObjProp1
                      && objInvOf.ObjectProperty.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && funcObjProp1.Annotations.Count == 2
                      && funcObjProp1.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(funcObjProp1.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && funcObjProp1.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && funcObjProp1.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && funcObjProp1.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(funcObjProp1.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && funcObjProp1.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && funcObjProp1.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadInverseObjectPropertyFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.ObjectPropertyAxioms.Add(
            new OWLInverseObjectProperties(
                new OWLObjectProperty(new RDFResource("ex:objPropA1")),
                new OWLObjectProperty(new RDFResource("ex:objPropB1")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLInverseObjectProperties(
                new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropA2"))),
                new OWLObjectProperty(new RDFResource("ex:objPropB2")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLInverseObjectProperties(
                new OWLObjectProperty(new RDFResource("ex:objPropA3")),
                new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropB3"))))
            {
                Annotations = []
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLInverseObjectProperties(
                new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropA4"))),
                new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropB4"))))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.HasCount(4, ontology2.ObjectPropertyAxioms);
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[0] is OWLInverseObjectProperties
                      {
                          LeftObjectPropertyExpression: OWLObjectProperty objPropA1
                      } invObjProps0
                      && objPropA1.GetIRI().Equals(new RDFResource("ex:objPropA1"))
                      && invObjProps0.RightObjectPropertyExpression is OWLObjectProperty objPropB1
                      && objPropB1.GetIRI().Equals(new RDFResource("ex:objPropB1"))
                      && invObjProps0.Annotations.Count == 1
                      && invObjProps0.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(invObjProps0.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && invObjProps0.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && invObjProps0.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[1] is OWLInverseObjectProperties
                      {
                          LeftObjectPropertyExpression: OWLObjectProperty objPropA3
                      } invObjProps1
                      && objPropA3.GetIRI().Equals(new RDFResource("ex:objPropA3"))
                      && invObjProps1.RightObjectPropertyExpression is OWLObjectInverseOf objInvOfObjPropB3
                      && objInvOfObjPropB3.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropB3"))
                      && invObjProps1.Annotations.Count == 0);
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[2] is OWLInverseObjectProperties
                      {
                          LeftObjectPropertyExpression: OWLObjectInverseOf objInvOfObjPropA2
                      } invObjProps2
                      && objInvOfObjPropA2.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropA2"))
                      && invObjProps2.RightObjectPropertyExpression is OWLObjectProperty objPropB2
                      && objPropB2.GetIRI().Equals(new RDFResource("ex:objPropB2"))
                      && invObjProps2.Annotations.Count == 2
                      && invObjProps2.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(invObjProps2.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && invObjProps2.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && invObjProps2.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && invObjProps2.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(invObjProps2.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && invObjProps2.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && invObjProps2.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[3] is OWLInverseObjectProperties
                      {
                          LeftObjectPropertyExpression: OWLObjectInverseOf objInvOfObjPropA4
                      } invObjProps3
                      && objInvOfObjPropA4.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropA4"))
                      && invObjProps3.RightObjectPropertyExpression is OWLObjectInverseOf objInvOfObjPropB4
                      && objInvOfObjPropB4.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropB4"))
                      && invObjProps3.Annotations.Count == 2
                      && invObjProps3.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(invObjProps3.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && invObjProps3.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && invObjProps3.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && invObjProps3.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(invObjProps3.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && invObjProps3.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && invObjProps3.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadEquivalentObjectPropertyFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.ObjectPropertyAxioms.Add(
            new OWLEquivalentObjectProperties(
                [ new OWLObjectProperty(new RDFResource("ex:objPropA1")), new OWLObjectProperty(new RDFResource("ex:objPropB1")) ])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLEquivalentObjectProperties(
                [ new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropA2"))), new OWLObjectProperty(new RDFResource("ex:objPropB2")) ])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLEquivalentObjectProperties(
                [ new OWLObjectProperty(new RDFResource("ex:objPropA3")), new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropB3"))) ])
            {
                Annotations = []
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLEquivalentObjectProperties(
                [ new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropA4"))), new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropB4"))) ])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.HasCount(4, ontology2.ObjectPropertyAxioms);
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[0] is OWLEquivalentObjectProperties equivObjProps
                      && equivObjProps.ObjectPropertyExpressions[0] is OWLObjectProperty objPropA1
                      && objPropA1.GetIRI().Equals(new RDFResource("ex:objPropA1"))
                      && equivObjProps.ObjectPropertyExpressions[1] is OWLObjectProperty objPropB1
                      && objPropB1.GetIRI().Equals(new RDFResource("ex:objPropB1"))
                      && equivObjProps.Annotations.Count == 1
                      && equivObjProps.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(equivObjProps.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && equivObjProps.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && equivObjProps.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[1] is OWLEquivalentObjectProperties equivObjProps1
                      && equivObjProps1.ObjectPropertyExpressions[0] is OWLObjectInverseOf objInvOfA2
                      && objInvOfA2.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropA2"))
                      && equivObjProps1.ObjectPropertyExpressions[1] is OWLObjectProperty objPropB2
                      && objPropB2.GetIRI().Equals(new RDFResource("ex:objPropB2"))
                      && equivObjProps1.Annotations.Count == 2
                      && equivObjProps1.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(equivObjProps1.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && equivObjProps1.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && equivObjProps1.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && equivObjProps1.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(equivObjProps1.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && equivObjProps1.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && equivObjProps1.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[2] is OWLEquivalentObjectProperties equivObjProps2
                      && equivObjProps2.ObjectPropertyExpressions[0] is OWLObjectProperty objPropA3
                      && objPropA3.GetIRI().Equals(new RDFResource("ex:objPropA3"))
                      && equivObjProps2.ObjectPropertyExpressions[1] is OWLObjectInverseOf objInvOfB3
                      && objInvOfB3.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropB3"))
                      && equivObjProps2.Annotations.Count == 0);
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[3] is OWLEquivalentObjectProperties equivObjProps3
                      && equivObjProps3.ObjectPropertyExpressions[0] is OWLObjectInverseOf objInvOfA4
                      && objInvOfA4.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropA4"))
                      && equivObjProps3.ObjectPropertyExpressions[1] is OWLObjectInverseOf objInvOfB4
                      && objInvOfB4.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropB4"))
                      && equivObjProps3.Annotations.Count == 2
                      && equivObjProps3.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(equivObjProps3.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && equivObjProps3.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && equivObjProps3.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && equivObjProps3.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(equivObjProps3.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && equivObjProps3.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && equivObjProps3.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadDisjointObjectPropertyFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.ObjectPropertyAxioms.Add(
            new OWLDisjointObjectProperties([
                new OWLObjectProperty(new RDFResource("ex:objPropA1")),
                new OWLObjectProperty(new RDFResource("ex:objPropB1"))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLDisjointObjectProperties([
                new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropA2"))),
                new OWLObjectProperty(new RDFResource("ex:objPropB2"))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLDisjointObjectProperties([
                new OWLObjectProperty(new RDFResource("ex:objPropA3")),
                new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropB3")))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLDisjointObjectProperties([
                new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropA4"))),
                new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropB4")))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLDisjointObjectProperties([
                new OWLObjectProperty(new RDFResource("ex:objPropA5")),
                new OWLObjectProperty(new RDFResource("ex:objPropB5")),
                new OWLObjectProperty(new RDFResource("ex:objPropC5")),
                new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropD5")))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.HasCount(5, ontology2.ObjectPropertyAxioms);
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[0] is OWLDisjointObjectProperties disjObjProps
                      && disjObjProps.ObjectPropertyExpressions[0] is OWLObjectProperty objPropA1
                      && objPropA1.GetIRI().Equals(new RDFResource("ex:objPropA1"))
                      && disjObjProps.ObjectPropertyExpressions[1] is OWLObjectProperty objPropB1
                      && objPropB1.GetIRI().Equals(new RDFResource("ex:objPropB1"))
                      && disjObjProps.Annotations.Count == 1
                      && disjObjProps.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(disjObjProps.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && disjObjProps.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && disjObjProps.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[1] is OWLDisjointObjectProperties disjObjProps1
                      && disjObjProps1.ObjectPropertyExpressions[0] is OWLObjectInverseOf objInvOfA2
                      && objInvOfA2.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropA2"))
                      && disjObjProps1.ObjectPropertyExpressions[1] is OWLObjectProperty objPropB2
                      && objPropB2.GetIRI().Equals(new RDFResource("ex:objPropB2"))
                      && disjObjProps1.Annotations.Count == 2
                      && disjObjProps1.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(disjObjProps1.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && disjObjProps1.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && disjObjProps1.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && disjObjProps1.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(disjObjProps1.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && disjObjProps1.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && disjObjProps1.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[2] is OWLDisjointObjectProperties disjObjProps2
                      && disjObjProps2.ObjectPropertyExpressions[0] is OWLObjectProperty objPropA3
                      && objPropA3.GetIRI().Equals(new RDFResource("ex:objPropA3"))
                      && disjObjProps2.ObjectPropertyExpressions[1] is OWLObjectInverseOf objInvOfB3
                      && objInvOfB3.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropB3"))
                      && disjObjProps2.Annotations.Count == 2
                      && disjObjProps2.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(disjObjProps2.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && disjObjProps2.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && disjObjProps2.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && disjObjProps2.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(disjObjProps2.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && disjObjProps2.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && disjObjProps2.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[3] is OWLDisjointObjectProperties disjObjProps3
                      && disjObjProps3.ObjectPropertyExpressions[0] is OWLObjectInverseOf objInvOfA4
                      && objInvOfA4.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropA4"))
                      && disjObjProps3.ObjectPropertyExpressions[1] is OWLObjectInverseOf objInvOfB4
                      && objInvOfB4.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropB4"))
                      && disjObjProps3.Annotations.Count == 2
                      && disjObjProps3.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(disjObjProps3.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && disjObjProps3.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && disjObjProps3.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && disjObjProps3.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(disjObjProps3.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && disjObjProps3.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && disjObjProps3.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[4] is OWLDisjointObjectProperties disjObjProps4
                      && disjObjProps4.ObjectPropertyExpressions[0] is OWLObjectProperty objPropA5
                      && objPropA5.GetIRI().Equals(new RDFResource("ex:objPropA5"))
                      && disjObjProps4.ObjectPropertyExpressions[1] is OWLObjectProperty objPropB5
                      && objPropB5.GetIRI().Equals(new RDFResource("ex:objPropB5"))
                      && disjObjProps4.ObjectPropertyExpressions[2] is OWLObjectProperty objPropC5
                      && objPropC5.GetIRI().Equals(new RDFResource("ex:objPropC5"))
                      && disjObjProps4.ObjectPropertyExpressions[3] is OWLObjectInverseOf objInvOfD5
                      && objInvOfD5.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropD5"))
                      && disjObjProps4.Annotations.Count == 1
                      && disjObjProps4.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(disjObjProps4.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && disjObjProps4.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && disjObjProps4.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
    }

    [TestMethod]
    public async Task ShouldReadSubObjectPropertyOfFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.ObjectPropertyAxioms.Add(
            new OWLSubObjectPropertyOf(
                new OWLObjectProperty(new RDFResource("ex:objPropA1")),
                new OWLObjectProperty(new RDFResource("ex:objPropB1")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLSubObjectPropertyOf(
                new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropA2"))),
                new OWLObjectProperty(new RDFResource("ex:objPropB2")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLSubObjectPropertyOf(
                new OWLObjectProperty(new RDFResource("ex:objPropA3")),
                new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropB3"))))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLSubObjectPropertyOf(
                new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropA4"))),
                new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropB4"))))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLSubObjectPropertyOf(
                new OWLObjectPropertyChain([
                    new OWLObjectProperty(new RDFResource("ex:objPropA5")),
                    new OWLObjectProperty(new RDFResource("ex:objPropB5")),
                    new OWLObjectProperty(new RDFResource("ex:objPropC5"))]),
                new OWLObjectProperty(new RDFResource("ex:objPropD5")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLSubObjectPropertyOf(
                new OWLObjectPropertyChain([
                    new OWLObjectProperty(new RDFResource("ex:objPropA6")),
                    new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropB6"))),
                    new OWLObjectProperty(new RDFResource("ex:objPropC6"))]),
                new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:objPropD6"))))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT--ltr")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.HasCount(6, ontology2.ObjectPropertyAxioms);
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[0] is OWLSubObjectPropertyOf subObjProps
                      && subObjProps.SubObjectPropertyChain.ObjectPropertyExpressions[0] is OWLObjectProperty objPropA5
                      && objPropA5.GetIRI().Equals(new RDFResource("ex:objPropA5"))
                      && subObjProps.SubObjectPropertyChain.ObjectPropertyExpressions[1] is OWLObjectProperty objPropB5
                      && objPropB5.GetIRI().Equals(new RDFResource("ex:objPropB5"))
                      && subObjProps.SubObjectPropertyChain.ObjectPropertyExpressions[2] is OWLObjectProperty objPropC5
                      && objPropC5.GetIRI().Equals(new RDFResource("ex:objPropC5"))
                      && subObjProps.SuperObjectPropertyExpression is OWLObjectProperty objPropD5
                      && objPropD5.GetIRI().Equals(new RDFResource("ex:objPropD5"))
                      && subObjProps.Annotations.Count == 1
                      && subObjProps.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(subObjProps.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && subObjProps.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && subObjProps.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[1] is OWLSubObjectPropertyOf subObjProps1
                      && subObjProps1.SubObjectPropertyChain.ObjectPropertyExpressions[0] is OWLObjectProperty objPropA6
                      && objPropA6.GetIRI().Equals(new RDFResource("ex:objPropA6"))
                      && subObjProps1.SubObjectPropertyChain.ObjectPropertyExpressions[1] is OWLObjectInverseOf objInvOfB6
                      && objInvOfB6.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropB6"))
                      && subObjProps1.SubObjectPropertyChain.ObjectPropertyExpressions[2] is OWLObjectProperty objPropC6
                      && objPropC6.GetIRI().Equals(new RDFResource("ex:objPropC6"))
                      && subObjProps1.SuperObjectPropertyExpression is OWLObjectInverseOf objInvOfD6
                      && objInvOfD6.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropD6"))
                      && subObjProps1.Annotations.Count == 1
                      && subObjProps1.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(subObjProps1.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && subObjProps1.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && subObjProps1.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT--ltr")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[2] is OWLSubObjectPropertyOf
                      {
                          SubObjectPropertyExpression: OWLObjectProperty objPropA1
                      } subObjProps2
                      && objPropA1.GetIRI().Equals(new RDFResource("ex:objPropA1"))
                      && subObjProps2.SuperObjectPropertyExpression is OWLObjectProperty objPropB1
                      && objPropB1.GetIRI().Equals(new RDFResource("ex:objPropB1"))
                      && subObjProps2.Annotations.Count == 1
                      && subObjProps2.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(subObjProps2.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && subObjProps2.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && subObjProps2.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[3] is OWLSubObjectPropertyOf
                      {
                          SubObjectPropertyExpression: OWLObjectInverseOf objInvOfA2
                      } subObjProps3
                      && objInvOfA2.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropA2"))
                      && subObjProps3.SuperObjectPropertyExpression is OWLObjectProperty objPropB2
                      && objPropB2.GetIRI().Equals(new RDFResource("ex:objPropB2"))
                      && subObjProps3.Annotations.Count == 2
                      && subObjProps3.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(subObjProps3.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && subObjProps3.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && subObjProps3.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && subObjProps3.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(subObjProps3.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && subObjProps3.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && subObjProps3.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[4] is OWLSubObjectPropertyOf
                      {
                          SubObjectPropertyExpression: OWLObjectProperty objPropA3
                      } subObjProps4
                      && objPropA3.GetIRI().Equals(new RDFResource("ex:objPropA3"))
                      && subObjProps4.SuperObjectPropertyExpression is OWLObjectInverseOf objInvOfB3
                      && objInvOfB3.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropB3"))
                      && subObjProps4.Annotations.Count == 2
                      && subObjProps4.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(subObjProps4.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && subObjProps4.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && subObjProps4.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && subObjProps4.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(subObjProps4.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && subObjProps4.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && subObjProps4.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[5] is OWLSubObjectPropertyOf
                      {
                          SubObjectPropertyExpression: OWLObjectInverseOf objInvOfA4
                      } subObjProps5
                      && objInvOfA4.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropA4"))
                      && subObjProps5.SuperObjectPropertyExpression is OWLObjectInverseOf objInvOfB4
                      && objInvOfB4.ObjectProperty.GetIRI().Equals(new RDFResource("ex:objPropB4"))
                      && subObjProps5.Annotations.Count == 2
                      && subObjProps5.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(subObjProps5.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && subObjProps5.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && subObjProps5.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && subObjProps5.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(subObjProps5.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && subObjProps5.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && subObjProps5.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadObjectPropertyDomainGraph()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.ObjectPropertyAxioms.Add(
            new OWLObjectPropertyDomain(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                new OWLClass(RDFVocabulary.FOAF.PERSON))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLObjectPropertyDomain(
                new OWLObjectInverseOf(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLObjectMaxCardinality(new OWLObjectProperty(RDFVocabulary.FOAF.TITLE),
                    2, new OWLObjectSomeValuesFrom(new OWLObjectProperty(RDFVocabulary.FOAF.PROJECT), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION))))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLObjectPropertyDomain(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                new OWLObjectOneOf([
                    new OWLNamedIndividual(new RDFResource("ex:IdvA")),
                    new OWLAnonymousIndividual("AnonIdv1")]))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLObjectPropertyDomain(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                new OWLObjectIntersectionOf([
                    new OWLClass(RDFVocabulary.FOAF.MEMBERSHIP_CLASS),
                    new OWLObjectComplementOf(new OWLClass(RDFVocabulary.FOAF.MBOX))]))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLObjectPropertyDomain(
                new OWLObjectInverseOf(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLObjectExactCardinality(new OWLObjectProperty(RDFVocabulary.FOAF.TITLE),
                    2, new OWLObjectSomeValuesFrom(new OWLObjectProperty(RDFVocabulary.FOAF.PROJECT), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION))))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.HasCount(5, ontology2.ObjectPropertyAxioms);
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[0] is OWLObjectPropertyDomain { ObjectPropertyExpression: OWLObjectProperty foafKnows } objPropDom
                      && foafKnows.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && objPropDom.ClassExpression is OWLClass foafPerson
                      && foafPerson.GetIRI().Equals(RDFVocabulary.FOAF.PERSON)
                      && objPropDom.Annotations.Count == 1
                      && objPropDom.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(objPropDom.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && objPropDom.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && objPropDom.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[1] is OWLObjectPropertyDomain { ObjectPropertyExpression: OWLObjectInverseOf invOfFoafKnows } objPropDom1
                      && invOfFoafKnows.ObjectProperty.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && objPropDom1.ClassExpression is OWLObjectMaxCardinality { ObjectPropertyExpression: OWLObjectProperty max2TitleObjProp } max2Title
                      && max2TitleObjProp.GetIRI().Equals(RDFVocabulary.FOAF.TITLE)
                      && max2Title.Cardinality == "2"
                      && max2Title.ClassExpression is OWLObjectSomeValuesFrom { ObjectPropertyExpression: OWLObjectProperty foafProject } max2TitleClsExp
                      && foafProject.GetIRI().Equals(RDFVocabulary.FOAF.PROJECT)
                      && max2TitleClsExp.ClassExpression is OWLClass foafOrganization
                      && foafOrganization.GetIRI().Equals(RDFVocabulary.FOAF.ORGANIZATION)
                      && objPropDom1.Annotations.Count == 2
                      && objPropDom1.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropDom1.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && objPropDom1.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropDom1.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && objPropDom1.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropDom1.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && objPropDom1.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropDom1.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[2] is OWLObjectPropertyDomain { ObjectPropertyExpression: OWLObjectProperty foafKnows2 } objPropDom2
                      && foafKnows2.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && objPropDom2.ClassExpression is OWLObjectOneOf objOneOf
                      && objOneOf.IndividualExpressions.Count == 2
                      && objOneOf.IndividualExpressions[0] is OWLNamedIndividual idvA
                      && idvA.GetIRI().Equals(new RDFResource("ex:IdvA"))
                      && objOneOf.IndividualExpressions[1] is OWLAnonymousIndividual anonIdv1
                      && anonIdv1.GetIRI().Equals(new RDFResource("bnode:AnonIdv1"))
                      && objPropDom2.Annotations.Count == 2
                      && objPropDom2.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropDom2.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && objPropDom2.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropDom2.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && objPropDom2.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropDom2.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && objPropDom2.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropDom2.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[3] is OWLObjectPropertyDomain { ObjectPropertyExpression: OWLObjectProperty foafKnows3 } objPropDom3
                      && foafKnows3.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && objPropDom3.ClassExpression is OWLObjectIntersectionOf objIntOf
                      && objIntOf.ClassExpressions.Count == 2
                      && objIntOf.ClassExpressions[0] is OWLClass foafMembershipClass
                      && foafMembershipClass.GetIRI().Equals(RDFVocabulary.FOAF.MEMBERSHIP_CLASS)
                      && objIntOf.ClassExpressions[1] is OWLObjectComplementOf { ClassExpression: OWLClass foafMBox } && foafMBox.GetIRI().Equals(RDFVocabulary.FOAF.MBOX)
                      && objPropDom3.Annotations.Count == 2
                      && objPropDom3.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropDom3.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && objPropDom3.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropDom3.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && objPropDom3.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropDom3.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && objPropDom3.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropDom3.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[4] is OWLObjectPropertyDomain { ObjectPropertyExpression: OWLObjectInverseOf invOfFoafKnows2 } objPropDom4
                      && invOfFoafKnows2.ObjectProperty.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && objPropDom4.ClassExpression is OWLObjectExactCardinality { ObjectPropertyExpression: OWLObjectProperty exact2TitleObjProp } exact2Title
                      && exact2TitleObjProp.GetIRI().Equals(RDFVocabulary.FOAF.TITLE)
                      && exact2Title.Cardinality == "2"
                      && exact2Title.ClassExpression is OWLObjectSomeValuesFrom { ObjectPropertyExpression: OWLObjectProperty foafProject2 } exact2TitleClsExp
                      && foafProject2.GetIRI().Equals(RDFVocabulary.FOAF.PROJECT)
                      && exact2TitleClsExp.ClassExpression is OWLClass foafOrganization2
                      && foafOrganization2.GetIRI().Equals(RDFVocabulary.FOAF.ORGANIZATION)
                      && objPropDom4.Annotations.Count == 2
                      && objPropDom4.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropDom4.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && objPropDom4.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropDom4.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && objPropDom4.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropDom4.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && objPropDom4.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropDom4.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadObjectPropertyRangeGraph()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.ObjectPropertyAxioms.Add(
            new OWLObjectPropertyRange(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                new OWLClass(RDFVocabulary.FOAF.PERSON))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLObjectPropertyRange(
                new OWLObjectInverseOf(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLObjectMinCardinality(new OWLObjectProperty(RDFVocabulary.FOAF.TITLE),
                    2, new OWLObjectAllValuesFrom(new OWLObjectProperty(RDFVocabulary.FOAF.PROJECT), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION))))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLObjectPropertyRange(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                new OWLObjectOneOf([
                    new OWLNamedIndividual(new RDFResource("ex:IdvA")),
                    new OWLAnonymousIndividual("AnonIdv1")]))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLObjectPropertyRange(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                new OWLObjectUnionOf([
                    new OWLClass(RDFVocabulary.FOAF.MEMBERSHIP_CLASS),
                    new OWLObjectComplementOf(new OWLObjectHasValue(new OWLObjectProperty(RDFVocabulary.FOAF.MBOX), new OWLNamedIndividual(new RDFResource("ex:IdvA"))))]))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.ObjectPropertyAxioms.Add(
            new OWLObjectPropertyRange(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                new OWLObjectHasSelf(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.HasCount(5, ontology2.ObjectPropertyAxioms);
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[0] is OWLObjectPropertyRange { ObjectPropertyExpression: OWLObjectProperty foafKnows } objPropRng
                      && foafKnows.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && objPropRng.ClassExpression is OWLClass foafPerson
                      && foafPerson.GetIRI().Equals(RDFVocabulary.FOAF.PERSON)
                      && objPropRng.Annotations.Count == 1
                      && objPropRng.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(objPropRng.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && objPropRng.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && objPropRng.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[1] is OWLObjectPropertyRange { ObjectPropertyExpression: OWLObjectInverseOf invOfFoafKnows } objPropRng1
                      && invOfFoafKnows.ObjectProperty.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && objPropRng1.ClassExpression is OWLObjectMinCardinality { ObjectPropertyExpression: OWLObjectProperty min2TitleObjProp } min2Title
                      && min2TitleObjProp.GetIRI().Equals(RDFVocabulary.FOAF.TITLE)
                      && min2Title.Cardinality == "2"
                      && min2Title.ClassExpression is OWLObjectAllValuesFrom { ObjectPropertyExpression: OWLObjectProperty foafProject } min2TitleClsExp
                      && foafProject.GetIRI().Equals(RDFVocabulary.FOAF.PROJECT)
                      && min2TitleClsExp.ClassExpression is OWLClass foafOrganization
                      && foafOrganization.GetIRI().Equals(RDFVocabulary.FOAF.ORGANIZATION)
                      && objPropRng1.Annotations.Count == 2
                      && objPropRng1.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropRng1.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && objPropRng1.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropRng1.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && objPropRng1.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropRng1.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && objPropRng1.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropRng1.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[2] is OWLObjectPropertyRange { ObjectPropertyExpression: OWLObjectProperty foafKnows2 } objPropRng2
                      && foafKnows2.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && objPropRng2.ClassExpression is OWLObjectOneOf objOneOf
                      && objOneOf.IndividualExpressions.Count == 2
                      && objOneOf.IndividualExpressions[0] is OWLNamedIndividual idvA
                      && idvA.GetIRI().Equals(new RDFResource("ex:IdvA"))
                      && objOneOf.IndividualExpressions[1] is OWLAnonymousIndividual anonIdv1
                      && anonIdv1.GetIRI().Equals(new RDFResource("bnode:AnonIdv1"))
                      && objPropRng2.Annotations.Count == 2
                      && objPropRng2.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropRng2.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && objPropRng2.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropRng2.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && objPropRng2.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropRng2.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && objPropRng2.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropRng2.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[3] is OWLObjectPropertyRange { ObjectPropertyExpression: OWLObjectProperty foafKnows3 } objPropRng3
                      && foafKnows3.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && objPropRng3.ClassExpression is OWLObjectUnionOf objUnOf
                      && objUnOf.ClassExpressions.Count == 2
                      && objUnOf.ClassExpressions[0] is OWLClass foafMembershipClass
                      && foafMembershipClass.GetIRI().Equals(RDFVocabulary.FOAF.MEMBERSHIP_CLASS)
                      && objUnOf.ClassExpressions[1] is OWLObjectComplementOf { ClassExpression: OWLObjectHasValue
                      {
                          ObjectPropertyExpression: OWLObjectProperty objHVObjProp
                      } objHV }
                      && objHVObjProp.GetIRI().Equals(RDFVocabulary.FOAF.MBOX)
                      && objHV.IndividualExpression is OWLNamedIndividual objHVIdv
                      && objHVIdv.GetIRI().Equals(new RDFResource("ex:IdvA"))
                      && objPropRng3.Annotations.Count == 2
                      && objPropRng3.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropRng3.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && objPropRng3.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropRng3.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && objPropRng3.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropRng3.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && objPropRng3.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropRng3.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.ObjectPropertyAxioms[4] is OWLObjectPropertyRange { ObjectPropertyExpression: OWLObjectProperty foafKnows4 } objPropRng4
                      && foafKnows4.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && objPropRng4.ClassExpression is OWLObjectHasSelf { ObjectPropertyExpression: OWLObjectProperty objHSProp } && objHSProp.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && objPropRng4.Annotations.Count == 2
                      && objPropRng4.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropRng4.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && objPropRng4.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropRng4.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && objPropRng4.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropRng4.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && objPropRng4.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropRng4.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadFunctionalDataPropertyFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.DataPropertyAxioms.Add(
            new OWLFunctionalDataProperty(
                new OWLDataProperty(RDFVocabulary.FOAF.AGE))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.DataPropertyAxioms.Add(
            new OWLFunctionalDataProperty(
                new OWLDataProperty(RDFVocabulary.FOAF.NAME))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.DataPropertyAxioms);
        Assert.IsTrue(ontology2.DataPropertyAxioms[0] is OWLFunctionalDataProperty funcDtProp
                      && funcDtProp.DataProperty.GetIRI().Equals(RDFVocabulary.FOAF.AGE)
                      && funcDtProp.Annotations.Count == 1
                      && funcDtProp.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(funcDtProp.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && funcDtProp.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && funcDtProp.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.DataPropertyAxioms[1] is OWLFunctionalDataProperty funcDtProp1
                      && funcDtProp1.DataProperty.GetIRI().Equals(RDFVocabulary.FOAF.NAME)
                      && funcDtProp1.Annotations.Count == 2
                      && funcDtProp1.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(funcDtProp1.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && funcDtProp1.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && funcDtProp1.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && funcDtProp1.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(funcDtProp1.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && funcDtProp1.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && funcDtProp1.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadEquivalentDataPropertyFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.DataPropertyAxioms.Add(
            new OWLEquivalentDataProperties(
                [new OWLDataProperty(new RDFResource("ex:dtPropA1")), new OWLDataProperty(new RDFResource("ex:dtPropB1"))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.DataPropertyAxioms.Add(
            new OWLEquivalentDataProperties(
                [new OWLDataProperty(new RDFResource("ex:dtPropA2")), new OWLDataProperty(new RDFResource("ex:dtPropB2"))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.VersionIRI, "ex:ont/v1", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.DataPropertyAxioms);
        Assert.IsTrue(ontology2.DataPropertyAxioms[0] is OWLEquivalentDataProperties equivDtProps
                      && equivDtProps.DataProperties[0] is { } dtPropA1
                      && dtPropA1.GetIRI().Equals(new RDFResource("ex:dtPropA1"))
                      && equivDtProps.DataProperties[1] is { } dtPropB1
                      && dtPropB1.GetIRI().Equals(new RDFResource("ex:dtPropB1"))
                      && equivDtProps.Annotations.Count == 1
                      && equivDtProps.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(equivDtProps.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && equivDtProps.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && equivDtProps.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.DataPropertyAxioms[1] is OWLEquivalentDataProperties equivDtProps1
                      && equivDtProps1.DataProperties[0] is { } dtPropA2
                      && dtPropA2.GetIRI().Equals(new RDFResource("ex:dtPropA2"))
                      && equivDtProps1.DataProperties[1] is { } dtPropB2
                      && dtPropB2.GetIRI().Equals(new RDFResource("ex:dtPropB2"))
                      && equivDtProps1.Annotations.Count == 2
                      && equivDtProps1.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(equivDtProps1.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && equivDtProps1.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && equivDtProps1.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && equivDtProps1.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(equivDtProps1.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && equivDtProps1.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && equivDtProps1.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadDisjointDataPropertyFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.DataPropertyAxioms.Add(
            new OWLDisjointDataProperties([
                new OWLDataProperty(new RDFResource("ex:dtPropA1")),
                new OWLDataProperty(new RDFResource("ex:dtPropB1"))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.DataPropertyAxioms.Add(
            new OWLDisjointDataProperties([
                new OWLDataProperty(new RDFResource("ex:dtPropA2")),
                new OWLDataProperty(new RDFResource("ex:dtPropB2")),
                new OWLDataProperty(new RDFResource("ex:dtPropC2"))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.DataPropertyAxioms);
        Assert.IsTrue(ontology2.DataPropertyAxioms[0] is OWLDisjointDataProperties disjDtProps
                      && disjDtProps.DataProperties[0].GetIRI().Equals(new RDFResource("ex:dtPropA1"))
                      && disjDtProps.DataProperties[1].GetIRI().Equals(new RDFResource("ex:dtPropB1"))
                      && disjDtProps.Annotations.Count == 1
                      && disjDtProps.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(disjDtProps.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && disjDtProps.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && disjDtProps.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.DataPropertyAxioms[1] is OWLDisjointDataProperties disjDtProps1
                      && disjDtProps1.DataProperties[0].GetIRI().Equals(new RDFResource("ex:dtPropA2"))
                      && disjDtProps1.DataProperties[1].GetIRI().Equals(new RDFResource("ex:dtPropB2"))
                      && disjDtProps1.DataProperties[2].GetIRI().Equals(new RDFResource("ex:dtPropC2"))
                      && disjDtProps1.Annotations.Count == 2
                      && disjDtProps1.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(disjDtProps1.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && disjDtProps1.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && disjDtProps1.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && disjDtProps1.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(disjDtProps1.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && disjDtProps1.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && disjDtProps1.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadSubDataPropertyOfFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.DataPropertyAxioms.Add(
            new OWLSubDataPropertyOf(
                new OWLDataProperty(new RDFResource("ex:dtPropA1")),
                new OWLDataProperty(new RDFResource("ex:dtPropB1")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.DataPropertyAxioms.Add(
            new OWLSubDataPropertyOf(
                new OWLDataProperty(new RDFResource("ex:dtPropA2")),
                new OWLDataProperty(new RDFResource("ex:dtPropB2")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.DataPropertyAxioms);
        Assert.IsTrue(ontology2.DataPropertyAxioms[0] is OWLSubDataPropertyOf subdtProps
                      && subdtProps.SubDataProperty.GetIRI().Equals(new RDFResource("ex:dtPropA1"))
                      && subdtProps.SuperDataProperty.GetIRI().Equals(new RDFResource("ex:dtPropB1"))
                      && subdtProps.Annotations.Count == 1
                      && subdtProps.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(subdtProps.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && subdtProps.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && subdtProps.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.DataPropertyAxioms[1] is OWLSubDataPropertyOf subdtProps1
                      && subdtProps1.SubDataProperty.GetIRI().Equals(new RDFResource("ex:dtPropA2"))
                      && subdtProps1.SuperDataProperty.GetIRI().Equals(new RDFResource("ex:dtPropB2"))
                      && subdtProps1.Annotations.Count == 2
                      && subdtProps1.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(subdtProps1.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && subdtProps1.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && subdtProps1.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && subdtProps1.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(subdtProps1.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && subdtProps1.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && subdtProps1.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadSubClassOfFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.ClassAxioms.Add(
            new OWLSubClassOf(
                new OWLClass(RDFVocabulary.FOAF.PERSON),
                new OWLClass(RDFVocabulary.FOAF.AGENT))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(1, ontology2.ClassAxioms);
        Assert.IsTrue(ontology2.ClassAxioms[0] is OWLSubClassOf subClsOf
                      && subClsOf.SubClassExpression.GetIRI().Equals(RDFVocabulary.FOAF.PERSON)
                      && subClsOf.SuperClassExpression.GetIRI().Equals(RDFVocabulary.FOAF.AGENT)
                      && subClsOf.Annotations.Count == 1
                      && subClsOf.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(subClsOf.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && subClsOf.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && subClsOf.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
    }

    [TestMethod]
    public async Task ShouldReadEquivalentClassesGraph()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.ClassAxioms.Add(
            new OWLEquivalentClasses([
                new OWLClass(RDFVocabulary.FOAF.PERSON),
                new OWLClass(RDFVocabulary.FOAF.AGENT)])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(1, ontology2.ClassAxioms);
        Assert.IsTrue(ontology2.ClassAxioms[0] is OWLEquivalentClasses equivCls
                      && equivCls.ClassExpressions[0].GetIRI().Equals(RDFVocabulary.FOAF.PERSON)
                      && equivCls.ClassExpressions[1].GetIRI().Equals(RDFVocabulary.FOAF.AGENT)
                      && equivCls.Annotations.Count == 1
                      && equivCls.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(equivCls.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && equivCls.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && equivCls.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
    }

    [TestMethod]
    public async Task ShouldReadNamedClassDescriptionsOfOWL1DLFromGraphAsync()
    {
        //An OWL 1 DL graph describes named classes directly with owl:oneOf, owl:unionOf, owl:intersectionOf and owl:complementOf
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix ex: <http://example.org/> .
            <http://example.org/ontology> a owl:Ontology .
            ex:A a owl:Class . ex:B a owl:Class . ex:Wine a owl:Class .
            ex:Primary a owl:Class ; owl:oneOf ( ex:red ex:white ) .
            ex:AorB a owl:Class ; owl:unionOf ( ex:A ex:B ) ; rdfs:subClassOf ex:Wine .
            ex:AandB a owl:Class ; owl:intersectionOf ( ex:A ex:B ) .
            ex:NotA a owl:Class ; owl:complementOf ex:A .
            ex:wine1 a ex:AorB .
            """)));

        //Each description gives an equivalence, while the named class keeps standing for itself in the other axioms
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        List<OWLEquivalentClasses> equivalences = ontology.GetClassAxiomsOfType<OWLEquivalentClasses>();
        Assert.HasCount(4, equivalences);
        Assert.IsTrue(equivalences.Any(eq => eq.ClassExpressions[0].GetIRI().Equals(new RDFResource("http://example.org/Primary"))
                                             && eq.ClassExpressions[1] is OWLObjectOneOf oneOf && oneOf.IndividualExpressions.Count == 2));
        Assert.IsTrue(equivalences.Any(eq => eq.ClassExpressions[0].GetIRI().Equals(new RDFResource("http://example.org/AorB"))
                                             && eq.ClassExpressions[1] is OWLObjectUnionOf unionOf && unionOf.ClassExpressions.Count == 2));
        Assert.IsTrue(equivalences.Any(eq => eq.ClassExpressions[0].GetIRI().Equals(new RDFResource("http://example.org/AandB"))
                                             && eq.ClassExpressions[1] is OWLObjectIntersectionOf intersectionOf && intersectionOf.ClassExpressions.Count == 2));
        Assert.IsTrue(equivalences.Any(eq => eq.ClassExpressions[0].GetIRI().Equals(new RDFResource("http://example.org/NotA"))
                                             && eq.ClassExpressions[1] is OWLObjectComplementOf complementOf
                                             && complementOf.ClassExpression.GetIRI().Equals(new RDFResource("http://example.org/A"))));
        Assert.IsTrue(ontology.GetClassAxiomsOfType<OWLSubClassOf>().Single().SubClassExpression is OWLClass subClass
                      && subClass.GetIRI().Equals(new RDFResource("http://example.org/AorB")));
        Assert.IsTrue(ontology.GetAssertionAxiomsOfType<OWLClassAssertion>().Single().ClassExpression is OWLClass assertedClass
                      && assertedClass.GetIRI().Equals(new RDFResource("http://example.org/AorB")));
    }

    [TestMethod]
    public async Task ShouldReadNamedClassDescriptionsOfOWL1DLWithEmptyAndSingletonListsFromGraphAsync()
    {
        //Empty and one-member lists, which an OWL 2 class expression cannot hold
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix ex: <http://example.org/> .
            <http://example.org/ontology> a owl:Ontology .
            ex:A a owl:Class .
            ex:NoUnion a owl:Class ; owl:unionOf () .
            ex:NoIntersection a owl:Class ; owl:intersectionOf () .
            ex:NoOneOf a owl:Class ; owl:oneOf () .
            ex:OnlyA a owl:Class ; owl:unionOf ( ex:A ) .
            ex:AlsoA a owl:Class ; owl:intersectionOf ( ex:A ex:A ) .
            """)));

        //The empty union and enumeration are owl:Nothing, the empty intersection owl:Thing and a single member the class itself
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        List<OWLEquivalentClasses> equivalences = ontology.GetClassAxiomsOfType<OWLEquivalentClasses>();
        Assert.HasCount(5, equivalences);
        Assert.IsTrue(equivalences.Any(eq => eq.ClassExpressions[0].GetIRI().Equals(new RDFResource("http://example.org/NoUnion"))
                                             && eq.ClassExpressions[1].GetIRI().Equals(RDFVocabulary.OWL.NOTHING)));
        Assert.IsTrue(equivalences.Any(eq => eq.ClassExpressions[0].GetIRI().Equals(new RDFResource("http://example.org/NoIntersection"))
                                             && eq.ClassExpressions[1].GetIRI().Equals(RDFVocabulary.OWL.THING)));
        Assert.IsTrue(equivalences.Any(eq => eq.ClassExpressions[0].GetIRI().Equals(new RDFResource("http://example.org/NoOneOf"))
                                             && eq.ClassExpressions[1].GetIRI().Equals(RDFVocabulary.OWL.NOTHING)));
        Assert.IsTrue(equivalences.Any(eq => eq.ClassExpressions[0].GetIRI().Equals(new RDFResource("http://example.org/OnlyA"))
                                             && eq.ClassExpressions[1].GetIRI().Equals(new RDFResource("http://example.org/A"))));
        Assert.IsTrue(equivalences.Any(eq => eq.ClassExpressions[0].GetIRI().Equals(new RDFResource("http://example.org/AlsoA"))
                                             && eq.ClassExpressions[1].GetIRI().Equals(new RDFResource("http://example.org/A"))));
    }

    [TestMethod]
    public async Task ShouldReadAnonymousClassDescriptionsOfOWL1DLWithEmptyAndSingletonListsFromGraphAsync()
    {
        //Anonymous classes made of empty and one-member lists, which an OWL 2 class expression cannot hold
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .
            @prefix ex: <http://example.org/> .
            <http://example.org/ontology> a owl:Ontology .
            ex:A a owl:Class . ex:B a owl:Class . ex:C a owl:Class . ex:D a owl:Class . ex:E a owl:Class .
            ex:A rdfs:subClassOf [ a owl:Class ; owl:intersectionOf ( ex:E ) ] .
            ex:B rdfs:subClassOf [ a owl:Class ; owl:unionOf ( ex:E ) ] .
            ex:C rdfs:subClassOf [ a owl:Class ; owl:unionOf () ] .
            ex:D rdfs:subClassOf [ a owl:Class ; owl:intersectionOf () ] .
            ex:E rdfs:subClassOf [ a owl:Class ; owl:oneOf () ] .
            """)));

        //A single member stands for itself, the empty union and enumeration for owl:Nothing and the empty intersection for owl:Thing
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        List<OWLSubClassOf> subClassOfs = ontology.GetClassAxiomsOfType<OWLSubClassOf>();
        Assert.HasCount(5, subClassOfs);
        Assert.IsTrue(subClassOfs.Any(sc => sc.SubClassExpression.GetIRI().Equals(new RDFResource("http://example.org/A"))
                                            && sc.SuperClassExpression.GetIRI().Equals(new RDFResource("http://example.org/E"))));
        Assert.IsTrue(subClassOfs.Any(sc => sc.SubClassExpression.GetIRI().Equals(new RDFResource("http://example.org/B"))
                                            && sc.SuperClassExpression.GetIRI().Equals(new RDFResource("http://example.org/E"))));
        Assert.IsTrue(subClassOfs.Any(sc => sc.SubClassExpression.GetIRI().Equals(new RDFResource("http://example.org/C"))
                                            && sc.SuperClassExpression.GetIRI().Equals(RDFVocabulary.OWL.NOTHING)));
        Assert.IsTrue(subClassOfs.Any(sc => sc.SubClassExpression.GetIRI().Equals(new RDFResource("http://example.org/D"))
                                            && sc.SuperClassExpression.GetIRI().Equals(RDFVocabulary.OWL.THING)));
        Assert.IsTrue(subClassOfs.Any(sc => sc.SubClassExpression.GetIRI().Equals(new RDFResource("http://example.org/E"))
                                            && sc.SuperClassExpression.GetIRI().Equals(RDFVocabulary.OWL.NOTHING)));
    }

    [TestMethod]
    public async Task ShouldNotReadUnreadableNamedClassDescriptionsOfOWL1DLFromGraphAsync()
    {
        //A literal among the members, an undeclared operand and an undeclared described IRI
        RDFGraph graph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """
            @prefix owl: <http://www.w3.org/2002/07/owl#> .
            @prefix ex: <http://example.org/> .
            <http://example.org/ontology> a owl:Ontology .
            ex:A a owl:Class . ex:B a owl:Class .
            ex:Mixed a owl:Class ; owl:unionOf ( ex:A "red" ) .
            ex:Listed a owl:Class ; owl:oneOf ( ex:red "white" ) .
            ex:NotUnknown a owl:Class ; owl:complementOf ex:Unknown .
            ex:Undeclared owl:intersectionOf ( ex:A ex:B ) .
            """)));

        //None of them is a description the mapping can read, so none gives an axiom
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsEmpty(ontology.GetClassAxiomsOfType<OWLEquivalentClasses>());
    }

    [TestMethod]
    public async Task ShouldReadDisjointClassesFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.ClassAxioms.Add(
            new OWLDisjointClasses([
                new OWLClass(new RDFResource("ex:clsA1")),
                new OWLClass(new RDFResource("ex:clsB1"))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.ClassAxioms.Add(
            new OWLDisjointClasses([
                new OWLClass(new RDFResource("ex:clsA5")),
                new OWLClass(new RDFResource("ex:clsB5")),
                new OWLClass(new RDFResource("ex:clsC5"))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.ClassAxioms);
        Assert.IsTrue(ontology2.ClassAxioms[0] is OWLDisjointClasses disjCls
                      && disjCls.ClassExpressions[0] is OWLClass clsA1
                      && clsA1.GetIRI().Equals(new RDFResource("ex:clsA1"))
                      && disjCls.ClassExpressions[1] is OWLClass clsB1
                      && clsB1.GetIRI().Equals(new RDFResource("ex:clsB1"))
                      && disjCls.Annotations.Count == 1
                      && disjCls.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(disjCls.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && disjCls.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && disjCls.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.ClassAxioms[1] is OWLDisjointClasses disjCls1
                      && disjCls1.ClassExpressions[0] is OWLClass clsA5
                      && clsA5.GetIRI().Equals(new RDFResource("ex:clsA5"))
                      && disjCls1.ClassExpressions[1] is OWLClass clsB5
                      && clsB5.GetIRI().Equals(new RDFResource("ex:clsB5"))
                      && disjCls1.ClassExpressions[2] is OWLClass clsC5
                      && clsC5.GetIRI().Equals(new RDFResource("ex:clsC5"))
                      && disjCls1.Annotations.Count == 1
                      && disjCls1.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(disjCls1.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && disjCls1.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && disjCls1.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
    }

    [TestMethod]
    public async Task ShouldReadDisjointUnionFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.ClassAxioms.Add(
            new OWLDisjointUnion(
                new OWLClass(new RDFResource("ex:clsA")),
                [ new OWLClass(new RDFResource("ex:clsB")), new OWLClass(new RDFResource("ex:clsC"))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(1, ontology2.ClassAxioms);
        Assert.IsTrue(ontology2.ClassAxioms[0] is OWLDisjointUnion disjUnion
                      && disjUnion.ClassIRI.GetIRI().Equals(new RDFResource("ex:clsA"))
                      && disjUnion.ClassExpressions[0] is OWLClass exClsB
                      && exClsB.GetIRI().Equals(new RDFResource("ex:clsB"))
                      && disjUnion.ClassExpressions[1] is OWLClass exClsC
                      && exClsC.GetIRI().Equals(new RDFResource("ex:clsC"))
                      && disjUnion.Annotations.Count == 1
                      && disjUnion.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(disjUnion.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && disjUnion.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && disjUnion.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
    }

    [TestMethod]
    public async Task ShouldReadHasKeyFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.KeyAxioms.Add(
            new OWLHasKey(
                new OWLClass(new RDFResource("ex:clsA")),
                [new OWLDataProperty(new RDFResource("ex:dp1")), new OWLDataProperty(new RDFResource("ex:dp2"))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.KeyAxioms.Add(
            new OWLHasKey(
                new OWLClass(new RDFResource("ex:clsA")),
                [new OWLObjectProperty(new RDFResource("ex:op1"))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.KeyAxioms);
        Assert.IsTrue(ontology2.KeyAxioms[0].ClassExpression is OWLClass clsA1 && clsA1.GetIRI().Equals(new RDFResource("ex:clsA"))
                                                                              && ontology2.KeyAxioms[0].ObjectPropertyExpressions.Count == 0
                                                                              && ontology2.KeyAxioms[0].DataProperties.Count == 2
                                                                              && ontology2.KeyAxioms[0].DataProperties[0] is { } dp1 && dp1.GetIRI().Equals(new RDFResource("ex:dp1"))
                                                                              && ontology2.KeyAxioms[0].DataProperties[1] is { } dp2 && dp2.GetIRI().Equals(new RDFResource("ex:dp2"))
                                                                              && ontology2.KeyAxioms[0].Annotations.Count == 1
                                                                              && ontology2.KeyAxioms[0].Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                                                                              && string.Equals(ontology2.KeyAxioms[0].Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                                                                              && ontology2.KeyAxioms[0].Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                                                                              && ontology2.KeyAxioms[0].Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.KeyAxioms[1].ClassExpression is OWLClass clsA2 && clsA2.GetIRI().Equals(new RDFResource("ex:clsA"))
                                                                              && ontology2.KeyAxioms[1].ObjectPropertyExpressions.Count == 1
                                                                              && ontology2.KeyAxioms[1].ObjectPropertyExpressions[0] is OWLObjectProperty op1 && op1.GetIRI().Equals(new RDFResource("ex:op1"))
                                                                              && ontology2.KeyAxioms[1].DataProperties.Count == 0
                                                                              && ontology2.KeyAxioms[1].Annotations.Count == 1
                                                                              && ontology2.KeyAxioms[1].Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                                                                              && string.Equals(ontology2.KeyAxioms[1].Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                                                                              && ontology2.KeyAxioms[1].Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                                                                              && ontology2.KeyAxioms[1].Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
    }

    [TestMethod]
    public async Task ShouldReadDatatypeDefinitionFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.DatatypeDefinitionAxioms.Add(
            new OWLDatatypeDefinition(
                new OWLDatatype(new RDFResource("ex:length6to10")),
                new OWLDatatypeRestriction(
                    new OWLDatatype(RDFVocabulary.XSD.STRING),
                    [new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MIN_LENGTH),
                        new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MAX_LENGTH)]))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.DatatypeDefinitionAxioms.Add(
            new OWLDatatypeDefinition(
                new OWLDatatype(new RDFResource("ex:string")),
                new OWLDatatype(RDFVocabulary.XSD.STRING))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.DatatypeDefinitionAxioms);
        Assert.IsTrue(ontology2.DatatypeDefinitionAxioms[0].Datatype.GetIRI().Equals(new RDFResource("ex:length6to10"))
                      && ontology2.DatatypeDefinitionAxioms[0].DataRangeExpression is OWLDatatypeRestriction dtRest
                      && dtRest.Datatype.GetIRI().Equals(RDFVocabulary.XSD.STRING)
                      && dtRest.FacetRestrictions.Count == 2
                      && string.Equals(dtRest.FacetRestrictions[0].FacetIRI, RDFVocabulary.XSD.MIN_LENGTH.ToString(), StringComparison.Ordinal)
                      && dtRest.FacetRestrictions[0].Literal.GetLiteral().Equals(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT))
                      && string.Equals(dtRest.FacetRestrictions[1].FacetIRI, RDFVocabulary.XSD.MAX_LENGTH.ToString(), StringComparison.Ordinal)
                      && dtRest.FacetRestrictions[1].Literal.GetLiteral().Equals(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT))
                      && ontology2.DatatypeDefinitionAxioms[0].Annotations.Count == 1
                      && ontology2.DatatypeDefinitionAxioms[0].Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(ontology2.DatatypeDefinitionAxioms[0].Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && ontology2.DatatypeDefinitionAxioms[0].Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && ontology2.DatatypeDefinitionAxioms[0].Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.DatatypeDefinitionAxioms[1].Datatype.GetIRI().Equals(new RDFResource("ex:string"))
                      && ontology2.DatatypeDefinitionAxioms[1].DataRangeExpression is OWLDatatype xsdString && xsdString.GetIRI().Equals(RDFVocabulary.XSD.STRING)
                      && ontology2.DatatypeDefinitionAxioms[1].Annotations.Count == 1
                      && ontology2.DatatypeDefinitionAxioms[1].Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(ontology2.DatatypeDefinitionAxioms[1].Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && ontology2.DatatypeDefinitionAxioms[1].Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && ontology2.DatatypeDefinitionAxioms[1].Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
    }

    [TestMethod]
    public async Task ShouldReadSameIndividualFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.AssertionAxioms.Add(
            new OWLSameIndividual([
                new OWLNamedIndividual(new RDFResource("ex:IDVA")),
                new OWLNamedIndividual(new RDFResource("ex:IDVB"))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.AssertionAxioms.Add(
            new OWLSameIndividual([
                new OWLNamedIndividual(new RDFResource("ex:IDVC")),
                new OWLAnonymousIndividual("AnonIDV1")])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.AssertionAxioms.Add(
            new OWLSameIndividual([
                new OWLAnonymousIndividual("AnonIDV2"),
                new OWLNamedIndividual(new RDFResource("ex:IDVD"))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.AssertionAxioms.Add(
            new OWLSameIndividual([
                new OWLAnonymousIndividual(),
                new OWLAnonymousIndividual("AnonIDV3")])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(4, ontology2.AssertionAxioms);
        Assert.IsTrue(ontology2.AssertionAxioms[0] is OWLSameIndividual sameIdvs
                      && sameIdvs.IndividualExpressions[0].GetIRI().Equals(new RDFResource("ex:IDVA"))
                      && sameIdvs.IndividualExpressions[1].GetIRI().Equals(new RDFResource("ex:IDVB"))
                      && sameIdvs.Annotations.Count == 1
                      && sameIdvs.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(sameIdvs.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && sameIdvs.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && sameIdvs.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.AssertionAxioms[1] is OWLSameIndividual sameIdvs1
                      && sameIdvs1.IndividualExpressions[0].GetIRI().Equals(new RDFResource("ex:IDVC"))
                      && sameIdvs1.IndividualExpressions[1].GetIRI().Equals(new RDFResource("bnode:AnonIDV1"))
                      && sameIdvs1.Annotations.Count == 2
                      && sameIdvs1.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(sameIdvs1.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && sameIdvs1.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && sameIdvs1.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && sameIdvs1.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(sameIdvs1.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && sameIdvs1.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && sameIdvs1.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.AssertionAxioms[2] is OWLSameIndividual sameIdvs2
                      && sameIdvs2.IndividualExpressions[0].GetIRI().Equals(new RDFResource("bnode:AnonIDV2"))
                      && sameIdvs2.IndividualExpressions[1].GetIRI().Equals(new RDFResource("ex:IDVD"))
                      && sameIdvs2.Annotations.Count == 2
                      && sameIdvs2.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(sameIdvs2.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && sameIdvs2.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && sameIdvs2.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && sameIdvs2.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(sameIdvs2.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && sameIdvs2.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && sameIdvs2.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.AssertionAxioms[3] is OWLSameIndividual sameIdvs3
                      && sameIdvs3.IndividualExpressions[0].GetIRI().IsBlank //Fully anonymous
                      && sameIdvs3.IndividualExpressions[1].GetIRI().Equals(new RDFResource("bnode:AnonIDV3"))
                      && sameIdvs3.Annotations.Count == 2
                      && sameIdvs3.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(sameIdvs3.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && sameIdvs3.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && sameIdvs3.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && sameIdvs3.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(sameIdvs3.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && sameIdvs3.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && sameIdvs3.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadDifferentIndividualsFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.AssertionAxioms.Add(
            new OWLDifferentIndividuals([
                new OWLNamedIndividual(new RDFResource("ex:IDVA")),
                new OWLNamedIndividual(new RDFResource("ex:IDVB"))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        ontology.AssertionAxioms.Add(
            new OWLDifferentIndividuals([
                new OWLAnonymousIndividual("ANONIDV1"),
                new OWLNamedIndividual(new RDFResource("ex:IDVC"))])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.AssertionAxioms.Add(
            new OWLDifferentIndividuals([
                new OWLNamedIndividual(new RDFResource("ex:IDVD")),
                new OWLAnonymousIndividual("ANONIDV2")])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.AssertionAxioms.Add(
            new OWLDifferentIndividuals([
                new OWLAnonymousIndividual(),
                new OWLAnonymousIndividual("ANONIDV3")])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.AssertionAxioms.Add(
            new OWLDifferentIndividuals([
                new OWLNamedIndividual(new RDFResource("ex:IDVF")),
                new OWLNamedIndividual(new RDFResource("ex:IDVG")),
                new OWLNamedIndividual(new RDFResource("ex:IDVH")),
                new OWLAnonymousIndividual("ANONIDV4")])
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFPlainLiteral("titolo", "it-IT")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(5, ontology2.AssertionAxioms);
        Assert.IsTrue(ontology2.AssertionAxioms[0] is OWLDifferentIndividuals diffIdvs
                      && diffIdvs.IndividualExpressions[0] is OWLNamedIndividual idvA
                      && idvA.GetIRI().Equals(new RDFResource("ex:IDVA"))
                      && diffIdvs.IndividualExpressions[1] is OWLNamedIndividual idvB
                      && idvB.GetIRI().Equals(new RDFResource("ex:IDVB"))
                      && diffIdvs.Annotations.Count == 1
                      && diffIdvs.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(diffIdvs.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && diffIdvs.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && diffIdvs.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
        Assert.IsTrue(ontology2.AssertionAxioms[1] is OWLDifferentIndividuals diffIdvs1
                      && diffIdvs1.IndividualExpressions[0] is OWLAnonymousIndividual anonIdv1
                      && anonIdv1.GetIRI().Equals(new RDFResource("bnode:ANONIDV1"))
                      && diffIdvs1.IndividualExpressions[1] is OWLNamedIndividual idvC
                      && idvC.GetIRI().Equals(new RDFResource("ex:IDVC"))
                      && diffIdvs1.Annotations.Count == 2
                      && diffIdvs1.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(diffIdvs1.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && diffIdvs1.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && diffIdvs1.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && diffIdvs1.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(diffIdvs1.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && diffIdvs1.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && diffIdvs1.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.AssertionAxioms[2] is OWLDifferentIndividuals diffIdvs2
                      && diffIdvs2.IndividualExpressions[0] is OWLNamedIndividual idvD
                      && idvD.GetIRI().Equals(new RDFResource("ex:IDVD"))
                      && diffIdvs2.IndividualExpressions[1] is OWLAnonymousIndividual anonIdv2
                      && anonIdv2.GetIRI().Equals(new RDFResource("bnode:ANONIDV2"))
                      && diffIdvs2.Annotations.Count == 2
                      && diffIdvs2.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(diffIdvs2.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && diffIdvs2.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && diffIdvs2.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && diffIdvs2.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(diffIdvs2.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && diffIdvs2.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && diffIdvs2.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.AssertionAxioms[3] is OWLDifferentIndividuals diffIdvs3
                      && diffIdvs3.IndividualExpressions[0] is OWLAnonymousIndividual fullAnonIdv
                      && fullAnonIdv.GetIRI().IsBlank //Full anonymous
                      && diffIdvs3.IndividualExpressions[1] is OWLAnonymousIndividual anonIdv3
                      && anonIdv3.GetIRI().Equals(new RDFResource("bnode:ANONIDV3"))
                      && diffIdvs3.Annotations.Count == 2
                      && diffIdvs3.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(diffIdvs3.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && diffIdvs3.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && diffIdvs3.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && diffIdvs3.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(diffIdvs3.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && diffIdvs3.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && diffIdvs3.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.AssertionAxioms[4] is OWLDifferentIndividuals diffIdvs4
                      && diffIdvs4.IndividualExpressions[0] is OWLNamedIndividual idvF
                      && idvF.GetIRI().Equals(new RDFResource("ex:IDVF"))
                      && diffIdvs4.IndividualExpressions[1] is OWLNamedIndividual idvG
                      && idvG.GetIRI().Equals(new RDFResource("ex:IDVG"))
                      && diffIdvs4.IndividualExpressions[2] is OWLNamedIndividual idvH
                      && idvH.GetIRI().Equals(new RDFResource("ex:IDVH"))
                      && diffIdvs4.IndividualExpressions[3] is OWLAnonymousIndividual anonIdv4
                      && anonIdv4.GetIRI().Equals(new RDFResource("bnode:ANONIDV4"))
                      && diffIdvs4.Annotations.Count == 1
                      && diffIdvs4.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(diffIdvs4.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && diffIdvs4.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && diffIdvs4.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("titolo", "it-IT")));
    }

    [TestMethod]
    public async Task ShouldReadObjectPropertyAssertionFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.AssertionAxioms.Add(
            new OWLObjectPropertyAssertion(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                new OWLNamedIndividual(new RDFResource("ex:IDV1")),
                new OWLNamedIndividual(new RDFResource("ex:IDV2")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.AssertionAxioms.Add(
            new OWLObjectPropertyAssertion(
                new OWLObjectProperty(RDFVocabulary.FOAF.DEPICTS),
                new OWLAnonymousIndividual("ANONIDV1"),
                new OWLNamedIndividual(new RDFResource("ex:IDV3")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.AssertionAxioms.Add(
            new OWLObjectPropertyAssertion(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                new OWLNamedIndividual(new RDFResource("ex:IDV4")),
                new OWLAnonymousIndividual("ANONIDV2"))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.AssertionAxioms.Add(
            new OWLObjectPropertyAssertion(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                new OWLAnonymousIndividual(),
                new OWLAnonymousIndividual("ANONIDV3"))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(4, ontology2.AssertionAxioms);
        Assert.IsTrue(ontology2.AssertionAxioms[0] is OWLObjectPropertyAssertion { ObjectPropertyExpression: OWLObjectProperty foafKnows } objPropAsn
                      && foafKnows.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && objPropAsn.SourceIndividualExpression is OWLNamedIndividual exIdv1
                      && exIdv1.GetIRI().Equals(new RDFResource("ex:IDV1"))
                      && objPropAsn.TargetIndividualExpression is OWLNamedIndividual exIdv2
                      && exIdv2.GetIRI().Equals(new RDFResource("ex:IDV2"))
                      && objPropAsn.Annotations.Count == 1
                      && objPropAsn.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(objPropAsn.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && objPropAsn.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && objPropAsn.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.AssertionAxioms[1] is OWLObjectPropertyAssertion { ObjectPropertyExpression: OWLObjectProperty foafKnows2 } objPropAsn2
                      && foafKnows2.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && objPropAsn2.SourceIndividualExpression is OWLNamedIndividual exIdv4
                      && exIdv4.GetIRI().Equals(new RDFResource("ex:IDV4"))
                      && objPropAsn2.TargetIndividualExpression is OWLAnonymousIndividual anonIdv2
                      && anonIdv2.GetIRI().Equals(new RDFResource("bnode:ANONIDV2"))
                      && objPropAsn2.Annotations.Count == 2
                      && objPropAsn2.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropAsn2.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && objPropAsn2.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropAsn2.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && objPropAsn2.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropAsn2.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && objPropAsn2.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropAsn2.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.AssertionAxioms[2] is OWLObjectPropertyAssertion { ObjectPropertyExpression: OWLObjectProperty foafKnows3 } objPropAsn3
                      && foafKnows3.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && objPropAsn3.SourceIndividualExpression is OWLAnonymousIndividual fullAnonIdv
                      && fullAnonIdv.GetIRI().IsBlank //Full anonymous
                      && objPropAsn3.TargetIndividualExpression is OWLAnonymousIndividual anonIdv3
                      && anonIdv3.GetIRI().Equals(new RDFResource("bnode:ANONIDV3"))
                      && objPropAsn3.Annotations.Count == 2
                      && objPropAsn3.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropAsn3.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && objPropAsn3.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropAsn3.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && objPropAsn3.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropAsn3.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && objPropAsn3.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropAsn3.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.AssertionAxioms[3] is OWLObjectPropertyAssertion { ObjectPropertyExpression: OWLObjectProperty foafDepicts } objPropAsn4
                      && foafDepicts.GetIRI().Equals(RDFVocabulary.FOAF.DEPICTS)
                      && objPropAsn4.SourceIndividualExpression is OWLAnonymousIndividual anonIdv1
                      && anonIdv1.GetIRI().Equals(new RDFResource("bnode:ANONIDV1"))
                      && objPropAsn4.TargetIndividualExpression is OWLNamedIndividual exIdv3
                      && exIdv3.GetIRI().Equals(new RDFResource("ex:IDV3"))
                      && objPropAsn4.Annotations.Count == 2
                      && objPropAsn4.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropAsn4.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && objPropAsn4.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropAsn4.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && objPropAsn4.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(objPropAsn4.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && objPropAsn4.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && objPropAsn4.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadObjectPropertyAssertionUsingSKOSMemberListFromGraphAsync()
    {
        RDFGraph graph = new RDFGraph([
            new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY),
            new RDFTriple(RDFVocabulary.SKOS.CONCEPT, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS),
            new RDFTriple(RDFVocabulary.SKOS.ORDERED_COLLECTION, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS),
            new RDFTriple(RDFVocabulary.SKOS.MEMBER_LIST, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.OBJECT_PROPERTY),
            new RDFTriple(RDFVocabulary.SKOS.MEMBER, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.OBJECT_PROPERTY),
            new RDFTriple(new RDFResource("ex:OCA"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SKOS.ORDERED_COLLECTION),
            new RDFTriple(new RDFResource("ex:OCB"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SKOS.ORDERED_COLLECTION),
            new RDFTriple(new RDFResource("ex:C1"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SKOS.CONCEPT),
            new RDFTriple(new RDFResource("ex:C2"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SKOS.CONCEPT),
            new RDFTriple(new RDFResource("ex:C3"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SKOS.CONCEPT),
            new RDFTriple(new RDFResource("ex:OCA"), RDFVocabulary.SKOS.MEMBER_LIST, new RDFResource("bnode:OCA1")),
            new RDFTriple(new RDFResource("bnode:OCA1"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode:OCA1"), RDFVocabulary.RDF.FIRST, new RDFResource("ex:C1")),
            new RDFTriple(new RDFResource("bnode:OCA1"), RDFVocabulary.RDF.REST, new RDFResource("bnode:OCA2")),
            new RDFTriple(new RDFResource("bnode:OCA2"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode:OCA2"), RDFVocabulary.RDF.FIRST, new RDFResource("ex:C2")),
            new RDFTriple(new RDFResource("bnode:OCA2"), RDFVocabulary.RDF.REST, RDFVocabulary.RDF.NIL),
            new RDFTriple(new RDFResource("ex:OCB"), RDFVocabulary.SKOS.MEMBER_LIST, new RDFResource("bnode:OCB1")),
            new RDFTriple(new RDFResource("bnode:OCB1"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode:OCB1"), RDFVocabulary.RDF.FIRST, new RDFResource("ex:C3")),
            new RDFTriple(new RDFResource("bnode:OCB1"), RDFVocabulary.RDF.REST, RDFVocabulary.RDF.NIL)
        ]);
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        Assert.HasCount(10, ontology.AssertionAxioms);
        Assert.IsTrue(ontology.AssertionAxioms.Any(asn => asn is OWLObjectPropertyAssertion
                                                          {
                                                              ObjectPropertyExpression: OWLObjectProperty skosMember
                                                          } objPropAsn
                                                          && skosMember.GetIRI().Equals(RDFVocabulary.SKOS.MEMBER)
                                                          && objPropAsn.SourceIndividualExpression is OWLNamedIndividual ocaIdv
                                                          && ocaIdv.GetIRI().Equals(new RDFResource("ex:OCA"))
                                                          && objPropAsn.TargetIndividualExpression is OWLNamedIndividual c1Idv
                                                          && c1Idv.GetIRI().Equals(new RDFResource("ex:C1"))));
        Assert.IsTrue(ontology.AssertionAxioms.Any(asn => asn is OWLObjectPropertyAssertion
                                                          {
                                                              ObjectPropertyExpression: OWLObjectProperty skosMember
                                                          } objPropAsn
                                                          && skosMember.GetIRI().Equals(RDFVocabulary.SKOS.MEMBER)
                                                          && objPropAsn.SourceIndividualExpression is OWLNamedIndividual ocaIdv
                                                          && ocaIdv.GetIRI().Equals(new RDFResource("ex:OCA"))
                                                          && objPropAsn.TargetIndividualExpression is OWLNamedIndividual c2Idv
                                                          && c2Idv.GetIRI().Equals(new RDFResource("ex:C2"))));
        Assert.IsTrue(ontology.AssertionAxioms.Any(asn => asn is OWLObjectPropertyAssertion
                                                          {
                                                              ObjectPropertyExpression: OWLObjectProperty skosMember
                                                          } objPropAsn
                                                          && skosMember.GetIRI().Equals(RDFVocabulary.SKOS.MEMBER)
                                                          && objPropAsn.SourceIndividualExpression is OWLNamedIndividual ocbIdv
                                                          && ocbIdv.GetIRI().Equals(new RDFResource("ex:OCB"))
                                                          && objPropAsn.TargetIndividualExpression is OWLNamedIndividual c3Idv
                                                          && c3Idv.GetIRI().Equals(new RDFResource("ex:C3"))));
        Assert.IsTrue(ontology.AssertionAxioms.Any(asn => asn is OWLClassAssertion { ClassExpression: OWLClass skosCollection } clsAsn
                                                          && skosCollection.GetIRI().Equals(RDFVocabulary.SKOS.COLLECTION)
                                                          && clsAsn.IndividualExpression is OWLNamedIndividual ocaIdv
                                                          && ocaIdv.GetIRI().Equals(new RDFResource("ex:OCA"))));
        Assert.IsTrue(ontology.AssertionAxioms.Any(asn => asn is OWLClassAssertion { ClassExpression: OWLClass skosCollection } clsAsn
                                                          && skosCollection.GetIRI().Equals(RDFVocabulary.SKOS.COLLECTION)
                                                          && clsAsn.IndividualExpression is OWLNamedIndividual ocbIdv
                                                          && ocbIdv.GetIRI().Equals(new RDFResource("ex:OCB"))));
    }

    [TestMethod]
    public async Task ShouldReadNegativeObjectPropertyAssertionFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.AssertionAxioms.Add(
            new OWLNegativeObjectPropertyAssertion(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                new OWLNamedIndividual(new RDFResource("ex:IDV1")),
                new OWLNamedIndividual(new RDFResource("ex:IDV2")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.AssertionAxioms.Add(
            new OWLNegativeObjectPropertyAssertion(
                new OWLObjectProperty(RDFVocabulary.FOAF.DEPICTS),
                new OWLAnonymousIndividual("ANONIDV1"),
                new OWLNamedIndividual(new RDFResource("ex:IDV3")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.AssertionAxioms.Add(
            new OWLNegativeObjectPropertyAssertion(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                new OWLNamedIndividual(new RDFResource("ex:IDV4")),
                new OWLAnonymousIndividual("ANONIDV2"))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        ontology.AssertionAxioms.Add(
            new OWLNegativeObjectPropertyAssertion(
                new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS),
                new OWLAnonymousIndividual(),
                new OWLAnonymousIndividual("ANONIDV3"))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(4, ontology2.AssertionAxioms);
        Assert.IsTrue(ontology2.AssertionAxioms[0] is OWLNegativeObjectPropertyAssertion
                      {
                          ObjectPropertyExpression: OWLObjectProperty foafKnows
                      } negObjPropAsn
                      && foafKnows.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && negObjPropAsn.SourceIndividualExpression is OWLNamedIndividual exIdv1
                      && exIdv1.GetIRI().Equals(new RDFResource("ex:IDV1"))
                      && negObjPropAsn.TargetIndividualExpression is OWLNamedIndividual exIdv2
                      && exIdv2.GetIRI().Equals(new RDFResource("ex:IDV2"))
                      && negObjPropAsn.Annotations.Count == 1
                      && negObjPropAsn.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(negObjPropAsn.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && negObjPropAsn.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && negObjPropAsn.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.AssertionAxioms[2] is OWLNegativeObjectPropertyAssertion
                      {
                          ObjectPropertyExpression: OWLObjectProperty foafKnows2
                      } negObjPropAsn2
                      && foafKnows2.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && negObjPropAsn2.SourceIndividualExpression is OWLNamedIndividual exIdv4
                      && exIdv4.GetIRI().Equals(new RDFResource("ex:IDV4"))
                      && negObjPropAsn2.TargetIndividualExpression is OWLAnonymousIndividual anonIdv2
                      && anonIdv2.GetIRI().Equals(new RDFResource("bnode:ANONIDV2"))
                      && negObjPropAsn2.Annotations.Count == 2
                      && negObjPropAsn2.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(negObjPropAsn2.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && negObjPropAsn2.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && negObjPropAsn2.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && negObjPropAsn2.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(negObjPropAsn2.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && negObjPropAsn2.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && negObjPropAsn2.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.AssertionAxioms[3] is OWLNegativeObjectPropertyAssertion
                      {
                          ObjectPropertyExpression: OWLObjectProperty foafKnows3
                      } negObjPropAsn3
                      && foafKnows3.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && negObjPropAsn3.SourceIndividualExpression is OWLAnonymousIndividual fullAnonIdv
                      && fullAnonIdv.GetIRI().IsBlank //Full anonymous
                      && negObjPropAsn3.TargetIndividualExpression is OWLAnonymousIndividual anonIdv3
                      && anonIdv3.GetIRI().Equals(new RDFResource("bnode:ANONIDV3"))
                      && negObjPropAsn3.Annotations.Count == 2
                      && negObjPropAsn3.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(negObjPropAsn3.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && negObjPropAsn3.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && negObjPropAsn3.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && negObjPropAsn3.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(negObjPropAsn3.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && negObjPropAsn3.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && negObjPropAsn3.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
        Assert.IsTrue(ontology2.AssertionAxioms[1] is OWLNegativeObjectPropertyAssertion
                      {
                          ObjectPropertyExpression: OWLObjectProperty foafDepicts
                      } negObjPropAsn4
                      && foafDepicts.GetIRI().Equals(RDFVocabulary.FOAF.DEPICTS)
                      && negObjPropAsn4.SourceIndividualExpression is OWLAnonymousIndividual anonIdv1
                      && anonIdv1.GetIRI().Equals(new RDFResource("bnode:ANONIDV1"))
                      && negObjPropAsn4.TargetIndividualExpression is OWLNamedIndividual exIdv3
                      && exIdv3.GetIRI().Equals(new RDFResource("ex:IDV3"))
                      && negObjPropAsn4.Annotations.Count == 2
                      && negObjPropAsn4.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(negObjPropAsn4.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && negObjPropAsn4.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && negObjPropAsn4.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && negObjPropAsn4.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(negObjPropAsn4.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && negObjPropAsn4.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && negObjPropAsn4.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));

    }

    [TestMethod]
    public async Task ShouldReadDataPropertyAssertionFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.AssertionAxioms.Add(
            new OWLDataPropertyAssertion(
                new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                new OWLNamedIndividual(new RDFResource("ex:IDV1")),
                new OWLLiteral(new RDFTypedLiteral("41", RDFModelEnums.RDFDatatypes.XSD_INTEGER)))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.AssertionAxioms.Add(
            new OWLDataPropertyAssertion(
                new OWLDataProperty(RDFVocabulary.FOAF.NAME),
                new OWLAnonymousIndividual("ANONIDV1"),
                new OWLLiteral(new RDFPlainLiteral("anonidv1")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.AssertionAxioms);
        Assert.IsTrue(ontology2.AssertionAxioms[0] is OWLDataPropertyAssertion dtPropAsn
                      && dtPropAsn.DataProperty.GetIRI().Equals(RDFVocabulary.FOAF.AGE)
                      && dtPropAsn.IndividualExpression is OWLNamedIndividual exIdv1
                      && exIdv1.GetIRI().Equals(new RDFResource("ex:IDV1"))
                      && dtPropAsn.Literal.GetLiteral().Equals(new RDFTypedLiteral("41", RDFModelEnums.RDFDatatypes.XSD_INTEGER))
                      && dtPropAsn.Annotations.Count == 1
                      && dtPropAsn.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(dtPropAsn.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && dtPropAsn.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && dtPropAsn.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.AssertionAxioms[1] is OWLDataPropertyAssertion dtPropAsn2
                      && dtPropAsn2.DataProperty.GetIRI().Equals(RDFVocabulary.FOAF.NAME)
                      && dtPropAsn2.IndividualExpression is OWLAnonymousIndividual anonIdv1
                      && anonIdv1.GetIRI().Equals(new RDFResource("bnode:ANONIDV1"))
                      && dtPropAsn2.Literal.GetLiteral().Equals(new RDFPlainLiteral("anonidv1"))
                      && dtPropAsn2.Annotations.Count == 2
                      && dtPropAsn2.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(dtPropAsn2.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && dtPropAsn2.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && dtPropAsn2.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && dtPropAsn2.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(dtPropAsn2.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && dtPropAsn2.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && dtPropAsn2.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadNegativeDataPropertyAssertionFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.AssertionAxioms.Add(
            new OWLNegativeDataPropertyAssertion(
                new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                new OWLNamedIndividual(new RDFResource("ex:IDV1")),
                new OWLLiteral(new RDFTypedLiteral("41", RDFModelEnums.RDFDatatypes.XSD_INTEGER)))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.AssertionAxioms.Add(
            new OWLNegativeDataPropertyAssertion(
                new OWLDataProperty(RDFVocabulary.FOAF.NAME),
                new OWLAnonymousIndividual("ANONIDV1"),
                new OWLLiteral(new RDFPlainLiteral("anonidv1")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment1"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("commento", "it-IT")))
                    },
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new RDFResource("ex:comment2"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("comment", "en-US")))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.AssertionAxioms);
        Assert.IsTrue(ontology2.AssertionAxioms[0] is OWLNegativeDataPropertyAssertion dtPropAsn
                      && dtPropAsn.DataProperty.GetIRI().Equals(RDFVocabulary.FOAF.AGE)
                      && dtPropAsn.IndividualExpression is OWLNamedIndividual exIdv1
                      && exIdv1.GetIRI().Equals(new RDFResource("ex:IDV1"))
                      && dtPropAsn.Literal.GetLiteral().Equals(new RDFTypedLiteral("41", RDFModelEnums.RDFDatatypes.XSD_INTEGER))
                      && dtPropAsn.Annotations.Count == 1
                      && dtPropAsn.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(dtPropAsn.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && dtPropAsn.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && dtPropAsn.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.AssertionAxioms[1] is OWLNegativeDataPropertyAssertion dtPropAsn2
                      && dtPropAsn2.DataProperty.GetIRI().Equals(RDFVocabulary.FOAF.NAME)
                      && dtPropAsn2.IndividualExpression is OWLAnonymousIndividual anonIdv1
                      && anonIdv1.GetIRI().Equals(new RDFResource("bnode:ANONIDV1"))
                      && dtPropAsn2.Literal.GetLiteral().Equals(new RDFPlainLiteral("anonidv1"))
                      && dtPropAsn2.Annotations.Count == 2
                      && dtPropAsn2.Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(dtPropAsn2.Annotations[0].ValueIRI, "ex:comment1", StringComparison.Ordinal)
                      && dtPropAsn2.Annotations[0].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && dtPropAsn2.Annotations[0].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("commento", "it-IT"))
                      && dtPropAsn2.Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(dtPropAsn2.Annotations[1].ValueIRI, "ex:comment2", StringComparison.Ordinal)
                      && dtPropAsn2.Annotations[1].Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && dtPropAsn2.Annotations[1].Annotation.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("comment", "en-US")));
    }

    [TestMethod]
    public async Task ShouldReadDataPropertyDomainGraph()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.DataPropertyAxioms.Add(
            new OWLDataPropertyDomain(
                new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                new OWLClass(RDFVocabulary.FOAF.PERSON))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(1, ontology2.DataPropertyAxioms);
        Assert.IsTrue(ontology2.DataPropertyAxioms[0] is OWLDataPropertyDomain dtPropDom
                      && dtPropDom.DataProperty.GetIRI().Equals(RDFVocabulary.FOAF.AGE)
                      && dtPropDom.ClassExpression is OWLClass foafPerson
                      && foafPerson.GetIRI().Equals(RDFVocabulary.FOAF.PERSON)
                      && dtPropDom.Annotations.Count == 1
                      && dtPropDom.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(dtPropDom.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && dtPropDom.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && dtPropDom.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
    }

    [TestMethod]
    public async Task ShouldReadDataPropertyRangeGraph()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.DataPropertyAxioms.Add(
            new OWLDataPropertyRange(
                new OWLDataProperty(RDFVocabulary.FOAF.AGE),
                new OWLDatatype(RDFVocabulary.XSD.INTEGER))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(1, ontology2.DataPropertyAxioms);
        Assert.IsTrue(ontology2.DataPropertyAxioms[0] is OWLDataPropertyRange dtPropRng
                      && dtPropRng.DataProperty.GetIRI().Equals(RDFVocabulary.FOAF.AGE)
                      && dtPropRng.DataRangeExpression is OWLDatatype xsdInteger
                      && xsdInteger.GetIRI().Equals(RDFVocabulary.XSD.INTEGER)
                      && dtPropRng.Annotations.Count == 1
                      && dtPropRng.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(dtPropRng.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && dtPropRng.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && dtPropRng.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
    }

    [TestMethod]
    public async Task ShouldReadClassAssertionFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.AssertionAxioms.Add(
            new OWLClassAssertion(
                new OWLClass(RDFVocabulary.FOAF.PERSON),
                new OWLNamedIndividual(new RDFResource("ex:IDV1")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.AssertionAxioms.Add(
            new OWLClassAssertion(
                new OWLObjectUnionOf([
                    new OWLObjectHasValue(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLAnonymousIndividual("AnonIDV1")),
                    new OWLObjectOneOf([new OWLNamedIndividual(new RDFResource("ex:IDV2")), new OWLNamedIndividual(new RDFResource("ex:IDV3"))])
                ]),
                new OWLNamedIndividual(new RDFResource("ex:IDV4")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.AssertionAxioms.Add(
            new OWLClassAssertion(
                new OWLDataExactCardinality(
                    new OWLDataProperty(RDFVocabulary.FOAF.AGE), 1,  new OWLDatatypeRestriction(
                        new OWLDatatype(RDFVocabulary.XSD.STRING),
                        [new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MIN_LENGTH),
                            new OWLFacetRestriction(new OWLLiteral(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT)), RDFVocabulary.XSD.MAX_LENGTH)])),
                new OWLNamedIndividual(new RDFResource("ex:IDV5")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(3, ontology2.AssertionAxioms);
        Assert.IsTrue(ontology2.AssertionAxioms[0] is OWLClassAssertion clsAsn
                      && clsAsn.ClassExpression.GetIRI().Equals(RDFVocabulary.FOAF.PERSON)
                      && clsAsn.IndividualExpression is OWLNamedIndividual exIdv1
                      && exIdv1.GetIRI().Equals(new RDFResource("ex:IDV1"))
                      && clsAsn.Annotations.Count == 1
                      && clsAsn.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(clsAsn.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && clsAsn.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && clsAsn.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.AssertionAxioms[1] is OWLClassAssertion { ClassExpression: OWLObjectUnionOf objUnOf } clsAsn1
                      && objUnOf.ClassExpressions.Count == 2
                      && objUnOf.ClassExpressions[0] is OWLObjectHasValue { ObjectPropertyExpression: OWLObjectProperty objHVObjProp } objHV
                      && objHVObjProp.GetIRI().Equals(RDFVocabulary.FOAF.KNOWS)
                      && objHV.IndividualExpression is OWLAnonymousIndividual anonIDV1
                      && anonIDV1.GetIRI().Equals(new RDFResource("bnode:AnonIDV1"))
                      && objUnOf.ClassExpressions[1] is OWLObjectOneOf objOneOf
                      && objOneOf.IndividualExpressions.Count == 2
                      && objOneOf.IndividualExpressions[0] is OWLNamedIndividual exIdv2
                      && exIdv2.GetIRI().Equals(new RDFResource("ex:IDV2"))
                      && objOneOf.IndividualExpressions[1] is OWLNamedIndividual exIdv3
                      && exIdv3.GetIRI().Equals(new RDFResource("ex:IDV3"))
                      && clsAsn1.IndividualExpression is OWLNamedIndividual exIdv4
                      && exIdv4.GetIRI().Equals(new RDFResource("ex:IDV4"))
                      && clsAsn1.Annotations.Count == 1
                      && clsAsn1.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(clsAsn1.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && clsAsn1.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && clsAsn1.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.AssertionAxioms[2] is OWLClassAssertion { ClassExpression: OWLDataExactCardinality dtExCard } clsAsn2
                      && dtExCard.DataProperty.GetIRI().Equals(RDFVocabulary.FOAF.AGE)
                      && dtExCard.Cardinality == "1"
                      && dtExCard.DataRangeExpression is OWLDatatypeRestriction dtRestr
                      && dtRestr.Datatype.GetIRI().Equals(RDFVocabulary.XSD.STRING)
                      && dtRestr.FacetRestrictions.Count == 2
                      && string.Equals(dtRestr.FacetRestrictions[0].FacetIRI, RDFVocabulary.XSD.MIN_LENGTH.ToString(), StringComparison.Ordinal)
                      && dtRestr.FacetRestrictions[0].Literal.GetLiteral().Equals(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INT))
                      && string.Equals(dtRestr.FacetRestrictions[1].FacetIRI, RDFVocabulary.XSD.MAX_LENGTH.ToString(), StringComparison.Ordinal)
                      && dtRestr.FacetRestrictions[1].Literal.GetLiteral().Equals(new RDFTypedLiteral("10", RDFModelEnums.RDFDatatypes.XSD_INT))
                      && clsAsn2.IndividualExpression is OWLNamedIndividual exIdv5
                      && exIdv5.GetIRI().Equals(new RDFResource("ex:IDV5"))
                      && clsAsn2.Annotations.Count == 1
                      && clsAsn2.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(clsAsn2.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && clsAsn2.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && clsAsn2.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
    }

    [TestMethod]
    public async Task ShouldReadSubAnnotationPropertyOfFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.AnnotationAxioms.Add(
            new OWLSubAnnotationPropertyOf(
                new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE),
                new OWLAnnotationProperty(RDFVocabulary.DC.TITLE))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(1, ontology2.AnnotationAxioms);
        Assert.IsTrue(ontology2.AnnotationAxioms[0] is OWLSubAnnotationPropertyOf subanProps
                      && subanProps.SubAnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && subanProps.SuperAnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && subanProps.Annotations.Count == 1
                      && subanProps.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(subanProps.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && subanProps.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && subanProps.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
    }

    [TestMethod]
    public async Task ShouldReadAnnotationPropertyDomainFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationPropertyDomain(
                new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE),
                RDFVocabulary.FOAF.PERSON)
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationPropertyDomain(
                new OWLAnnotationProperty(RDFVocabulary.DC.TITLE),
                new XmlQualifiedName("Person", RDFVocabulary.FOAF.BASE_URI))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.AnnotationAxioms);
        Assert.IsTrue(ontology2.AnnotationAxioms[0] is OWLAnnotationPropertyDomain anPropDom
                      && anPropDom.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && string.Equals(anPropDom.IRI, RDFVocabulary.FOAF.PERSON.ToString(), StringComparison.Ordinal)
                      && anPropDom.Annotations.Count == 1
                      && anPropDom.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(anPropDom.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && anPropDom.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && anPropDom.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.AnnotationAxioms[1] is OWLAnnotationPropertyDomain anPropDom1
                      && anPropDom1.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(anPropDom1.IRI,RDFVocabulary.FOAF.PERSON.ToString(), StringComparison.Ordinal)
                      && anPropDom1.Annotations.Count == 1
                      && anPropDom1.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(anPropDom1.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && anPropDom1.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && anPropDom1.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
    }

    [TestMethod]
    public async Task ShouldReadAnnotationPropertyRangeFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationPropertyRange(
                new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE),
                RDFVocabulary.FOAF.PERSON)
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationPropertyRange(
                new OWLAnnotationProperty(RDFVocabulary.DC.TITLE),
                new XmlQualifiedName("Person", RDFVocabulary.FOAF.BASE_URI))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.AnnotationAxioms);
        Assert.IsTrue(ontology2.AnnotationAxioms[0] is OWLAnnotationPropertyRange anPropRng
                      && anPropRng.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && string.Equals(anPropRng.IRI, RDFVocabulary.FOAF.PERSON.ToString(), StringComparison.Ordinal)
                      && anPropRng.Annotations.Count == 1
                      && anPropRng.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(anPropRng.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && anPropRng.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && anPropRng.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.AnnotationAxioms[1] is OWLAnnotationPropertyRange anPropRng1
                      && anPropRng1.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(anPropRng1.IRI,RDFVocabulary.FOAF.PERSON.ToString(), StringComparison.Ordinal)
                      && anPropRng1.Annotations.Count == 1
                      && anPropRng1.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(anPropRng1.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && anPropRng1.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && anPropRng1.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
    }

    [TestMethod]
    public async Task ShouldReadClassAnnotationAssertionFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.DeclarationAxioms.Add(new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(
                new OWLAnnotationProperty(RDFVocabulary.RDFS.SEE_ALSO),
                RDFVocabulary.FOAF.PERSON,
                new RDFResource("ex:Person"))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(
                new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT),
                RDFVocabulary.FOAF.PERSON,
                new OWLLiteral(new RDFPlainLiteral("person")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.AnnotationAxioms);
        Assert.IsTrue(ontology2.AnnotationAxioms[0] is OWLAnnotationAssertion annAsn
                      && annAsn.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.SEE_ALSO)
                      && string.Equals(annAsn.SubjectIRI, RDFVocabulary.FOAF.PERSON.ToString(), StringComparison.Ordinal)
                      && string.Equals(annAsn.ValueIRI, "ex:Person", StringComparison.Ordinal)
                      && annAsn.Annotations.Count == 1
                      && annAsn.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(annAsn.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && annAsn.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && annAsn.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.AnnotationAxioms[1] is OWLAnnotationAssertion annAsn1
                      && annAsn1.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(annAsn1.SubjectIRI, RDFVocabulary.FOAF.PERSON.ToString(), StringComparison.Ordinal)
                      && string.Equals(annAsn1.ValueLiteral.GetLiteral().ToString(), "person", StringComparison.Ordinal)
                      && annAsn1.Annotations.Count == 1
                      && annAsn1.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(annAsn1.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && annAsn1.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && annAsn1.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
    }

    [TestMethod]
    public async Task ShouldReadDatatypeAnnotationAssertionFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.DeclarationAxioms.Add(new OWLDeclaration(new OWLDatatype(RDFVocabulary.XSD.INTEGER)));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(
                new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT),
                RDFVocabulary.XSD.INTEGER,
                new OWLLiteral(new RDFPlainLiteral("integer numbers")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(
                new OWLAnnotationProperty(RDFVocabulary.RDFS.SEE_ALSO),
                RDFVocabulary.XSD.INTEGER,
                new RDFResource("ex:integer"))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.AnnotationAxioms);
        Assert.IsTrue(ontology2.AnnotationAxioms[0] is OWLAnnotationAssertion annAsn
                      && annAsn.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(annAsn.SubjectIRI, RDFVocabulary.XSD.INTEGER.ToString(), StringComparison.Ordinal)
                      && string.Equals(annAsn.ValueLiteral.GetLiteral().ToString(), "integer numbers", StringComparison.Ordinal)
                      && annAsn.Annotations.Count == 1
                      && annAsn.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(annAsn.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && annAsn.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && annAsn.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.AnnotationAxioms[1] is OWLAnnotationAssertion annAsn1
                      && annAsn1.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.SEE_ALSO)
                      && string.Equals(annAsn1.SubjectIRI, RDFVocabulary.XSD.INTEGER.ToString(), StringComparison.Ordinal)
                      && string.Equals(annAsn1.ValueIRI, "ex:integer", StringComparison.Ordinal)
                      && annAsn1.Annotations.Count == 1
                      && annAsn1.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(annAsn1.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && annAsn1.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && annAsn1.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
    }

    [TestMethod]
    public async Task ShouldReadObjectPropertyAnnotationAssertionFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.DeclarationAxioms.Add(new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(
                new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT),
                RDFVocabulary.FOAF.KNOWS,
                new OWLLiteral(new RDFPlainLiteral("knows anyone")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(
                new OWLAnnotationProperty(RDFVocabulary.RDFS.SEE_ALSO),
                RDFVocabulary.FOAF.KNOWS,
                new RDFResource("ex:seeAlso"))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.AnnotationAxioms);
        Assert.IsTrue(ontology2.AnnotationAxioms[0] is OWLAnnotationAssertion annAsn
                      && annAsn.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(annAsn.SubjectIRI, RDFVocabulary.FOAF.KNOWS.ToString(), StringComparison.Ordinal)
                      && string.Equals(annAsn.ValueLiteral.GetLiteral().ToString(), "knows anyone", StringComparison.Ordinal)
                      && annAsn.Annotations.Count == 1
                      && annAsn.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(annAsn.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && annAsn.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && annAsn.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.AnnotationAxioms[1] is OWLAnnotationAssertion annAsn1
                      && annAsn1.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.SEE_ALSO)
                      && string.Equals(annAsn1.SubjectIRI, RDFVocabulary.FOAF.KNOWS.ToString(), StringComparison.Ordinal)
                      && string.Equals(annAsn1.ValueIRI, "ex:seeAlso", StringComparison.Ordinal)
                      && annAsn1.Annotations.Count == 1
                      && annAsn1.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(annAsn1.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && annAsn1.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && annAsn1.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
    }

    [TestMethod]
    public async Task ShouldReadDataPropertyAnnotationAssertionFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.DeclarationAxioms.Add(new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(
                new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT),
                RDFVocabulary.FOAF.AGE,
                new OWLLiteral(new RDFPlainLiteral("age")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(
                new OWLAnnotationProperty(RDFVocabulary.RDFS.SEE_ALSO),
                RDFVocabulary.FOAF.AGE,
                new RDFResource("ex:seeAlso"))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.AnnotationAxioms);
        Assert.IsTrue(ontology2.AnnotationAxioms[0] is OWLAnnotationAssertion annAsn
                      && annAsn.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(annAsn.SubjectIRI, RDFVocabulary.FOAF.AGE.ToString(), StringComparison.Ordinal)
                      && string.Equals(annAsn.ValueLiteral.GetLiteral().ToString(), "age", StringComparison.Ordinal)
                      && annAsn.Annotations.Count == 1
                      && annAsn.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(annAsn.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && annAsn.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && annAsn.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.AnnotationAxioms[1] is OWLAnnotationAssertion annAsn1
                      && annAsn1.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.SEE_ALSO)
                      && string.Equals(annAsn1.SubjectIRI, RDFVocabulary.FOAF.AGE.ToString(), StringComparison.Ordinal)
                      && string.Equals(annAsn1.ValueIRI, "ex:seeAlso", StringComparison.Ordinal)
                      && annAsn1.Annotations.Count == 1
                      && annAsn1.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(annAsn1.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && annAsn1.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && annAsn1.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
    }

    [TestMethod]
    public async Task ShouldReadAnnotationPropertyAnnotationAssertionFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.DeclarationAxioms.Add(new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT)));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(
                new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT),
                RDFVocabulary.RDFS.COMMENT,
                new OWLLiteral(new RDFPlainLiteral("comment")))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(
                new OWLAnnotationProperty(RDFVocabulary.RDFS.SEE_ALSO),
                RDFVocabulary.RDFS.COMMENT,
                new RDFResource("ex:seeAlso"))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.AnnotationAxioms);
        Assert.IsTrue(ontology2.AnnotationAxioms[0] is OWLAnnotationAssertion annAsn
                      && annAsn.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(annAsn.SubjectIRI, RDFVocabulary.RDFS.COMMENT.ToString(), StringComparison.Ordinal)
                      && string.Equals(annAsn.ValueLiteral.GetLiteral().ToString(), "comment", StringComparison.Ordinal)
                      && annAsn.Annotations.Count == 1
                      && annAsn.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(annAsn.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && annAsn.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && annAsn.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.AnnotationAxioms[1] is OWLAnnotationAssertion annAsn1
                      && annAsn1.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.SEE_ALSO)
                      && string.Equals(annAsn1.SubjectIRI, RDFVocabulary.RDFS.COMMENT.ToString(), StringComparison.Ordinal)
                      && string.Equals(annAsn1.ValueIRI, "ex:seeAlso", StringComparison.Ordinal)
                      && annAsn1.Annotations.Count == 1
                      && annAsn1.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(annAsn1.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && annAsn1.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && annAsn1.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
    }

    [TestMethod]
    public async Task ShouldReadIndividualAnnotationAssertionFromGraphAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"), new Uri("ex:ont/v1"));
        ontology.DeclarationAxioms.Add(new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Idv1"))));
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(
                new OWLAnnotationProperty(RDFVocabulary.RDFS.SEE_ALSO),
                new RDFResource("ex:Idv1"),
                new RDFResource("ex:Person"))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        ontology.AnnotationAxioms.Add(
            new OWLAnnotationAssertion(
                new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT),
                new RDFResource("ex:Idv1"),
                new OWLLiteral(new RDFTypedLiteral("This is Idv1", RDFModelEnums.RDFDatatypes.XSD_STRING)))
            {
                Annotations = [
                    new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.TITLE), new RDFResource("ex:title"))
                    {
                        Annotation = new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.DC.DCTERMS.TITLE), new OWLLiteral(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)))
                    }
                ]
            });
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(ontology2.IRI, "ex:ont", StringComparison.Ordinal));
        Assert.HasCount(2, ontology2.AnnotationAxioms);
        Assert.IsTrue(ontology2.AnnotationAxioms[0] is OWLAnnotationAssertion annAsn
                      && annAsn.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.SEE_ALSO)
                      && string.Equals(annAsn.SubjectIRI, "ex:Idv1", StringComparison.Ordinal)
                      && string.Equals(annAsn.ValueIRI, "ex:Person", StringComparison.Ordinal)
                      && annAsn.Annotations.Count == 1
                      && annAsn.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(annAsn.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && annAsn.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && annAsn.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(ontology2.AnnotationAxioms[1] is OWLAnnotationAssertion annAsn1
                      && annAsn1.AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(annAsn1.SubjectIRI, "ex:Idv1", StringComparison.Ordinal)
                      && annAsn1.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("This is Idv1", RDFModelEnums.RDFDatatypes.XSD_STRING))
                      && annAsn1.Annotations.Count == 1
                      && annAsn1.Annotations.Single().AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.TITLE)
                      && string.Equals(annAsn1.Annotations.Single().ValueIRI, "ex:title", StringComparison.Ordinal)
                      && annAsn1.Annotations.Single().Annotation.AnnotationProperty.GetIRI().Equals(RDFVocabulary.DC.DCTERMS.TITLE)
                      && annAsn1.Annotations.Single().Annotation.ValueLiteral.GetLiteral().Equals(new RDFTypedLiteral("titolo", RDFModelEnums.RDFDatatypes.XSD_STRING)));
    }

    [TestMethod]
    public async Task ShouldReadRuleWithAnnotationsFromGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:ont">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Declaration>
                <AnnotationProperty IRI="http://xmlns.com/foaf/0.1/depicts" />
              </Declaration>
              <Declaration>
                <NamedIndividual IRI="http://example.org/Idv" />
              </Declaration>
              <DLSafeRule>
                <Annotation>
                  <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#label" />
                  <Literal xml:lang="EN-US">SWRL1</Literal>
                </Annotation>
                <Annotation>
                  <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#label" />
                  <IRI>http://example.org/Idv</IRI>
                </Annotation>
                 <Annotation>
                  <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#comment" />
                  <Literal datatypeIRI="http://www.w3.org/2000/01/rdf-schema#Literal">This is a test SWRL rule</Literal>
                </Annotation>
                <Annotation>
                  <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#comment" />
                  <IRI>http://example.org/Idv</IRI>
                </Annotation>
                <Annotation>
                  <AnnotationProperty IRI="http://xmlns.com/foaf/0.1/depicts" />
                  <Literal>Depicts a SWRL rule</Literal>
                </Annotation>
                <Annotation>
                  <AnnotationProperty IRI="http://xmlns.com/foaf/0.1/depicts" />
                  <IRI>http://example.org/Idv</IRI>
                </Annotation>
              </DLSafeRule>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.HasCount(1, ontology2.Rules);
        Assert.HasCount(6, ontology2.Rules[0].Annotations);
        Assert.IsTrue(ontology2.Rules[0].Annotations[0].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.LABEL)
                      && string.Equals(ontology2.Rules[0].Annotations[0].ValueLiteral.Value, "SWRL1", StringComparison.Ordinal)
                      && string.Equals(ontology2.Rules[0].Annotations[0].ValueLiteral.Language, "EN-US", StringComparison.Ordinal));
        Assert.IsTrue(ontology2.Rules[0].Annotations[1].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.LABEL)
                      && string.Equals(ontology2.Rules[0].Annotations[1].ValueIRI, "http://example.org/Idv", StringComparison.Ordinal));
        Assert.IsTrue(ontology2.Rules[0].Annotations[2].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(ontology2.Rules[0].Annotations[2].ValueLiteral.Value, "This is a test SWRL rule", StringComparison.Ordinal)
                      && string.Equals(ontology2.Rules[0].Annotations[2].ValueLiteral.DatatypeIRI, "http://www.w3.org/2000/01/rdf-schema#Literal", StringComparison.Ordinal));
        Assert.IsTrue(ontology2.Rules[0].Annotations[3].AnnotationProperty.GetIRI().Equals(RDFVocabulary.RDFS.COMMENT)
                      && string.Equals(ontology2.Rules[0].Annotations[3].ValueIRI, "http://example.org/Idv", StringComparison.Ordinal));
        Assert.IsTrue(ontology2.Rules[0].Annotations[4].AnnotationProperty.GetIRI().Equals(new RDFResource("http://xmlns.com/foaf/0.1/depicts"))
                      && string.Equals(ontology2.Rules[0].Annotations[4].ValueLiteral.Value, "Depicts a SWRL rule", StringComparison.Ordinal));
        Assert.IsTrue(ontology2.Rules[0].Annotations[5].AnnotationProperty.GetIRI().Equals(new RDFResource("http://xmlns.com/foaf/0.1/depicts"))
                      && string.Equals(ontology2.Rules[0].Annotations[5].ValueIRI, "http://example.org/Idv", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldReadRuleWithClassAtomFromGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:ont">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Declaration>
                <Class IRI="http://example.org/CLS1" />
              </Declaration>
              <Declaration>
                <Class IRI="http://example.org/CLS2" />
              </Declaration>
              <DLSafeRule>
                <Body>
                  <ClassAtom>
                    <Class IRI="http://example.org/CLS1" />
                    <Variable IRI="urn:swrl:var#P" />
                  </ClassAtom>
                </Body>
                <Head>
                  <ClassAtom>
                    <Class IRI="http://example.org/CLS2" />
                    <NamedIndividual IRI="http://example.org/IDV" />
                  </ClassAtom>
                </Head>
              </DLSafeRule>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.HasCount(1, ontology2.Rules);
        Assert.IsNotNull(ontology2.Rules[0].Antecedent);
        Assert.HasCount(1, ontology2.Rules[0].Antecedent.Atoms);
        Assert.IsTrue(ontology2.Rules[0].Antecedent.Atoms[0] is SWRLClassAtom classAtomAnt
                      && classAtomAnt.Predicate.GetIRI().Equals(new RDFResource("http://example.org/CLS1"))
                      && classAtomAnt.LeftArgument is SWRLVariableArgument leftArgVarAnt
                      && leftArgVarAnt.GetVariable().Equals(new RDFVariable("?P"))
                      && classAtomAnt.RightArgument == null);
        Assert.IsNotNull(ontology2.Rules[0].Consequent);
        Assert.HasCount(1, ontology2.Rules[0].Consequent.Atoms);
        Assert.IsTrue(ontology2.Rules[0].Consequent.Atoms[0] is SWRLClassAtom classAtomCons
                      && classAtomCons.Predicate.GetIRI().Equals(new RDFResource("http://example.org/CLS2"))
                      && classAtomCons.LeftArgument is SWRLIndividualArgument leftArgIdvCons
                      && leftArgIdvCons.GetResource().Equals(new RDFResource("http://example.org/IDV"))
                      && classAtomCons.RightArgument == null);
        Assert.IsTrue(string.Equals(ontology2.Rules[0].ToString(), "CLS1(?P) -> CLS2(IDV)", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldReadRuleWithDataRangeAtomFromGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:ont">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Declaration>
                <Datatype IRI="http://www.w3.org/2001/XMLSchema#string" />
              </Declaration>
              <Declaration>
                <Datatype IRI="http://www.w3.org/2000/01/rdf-schema#Literal" />
              </Declaration>
              <DLSafeRule>
                <Body>
                  <DataRangeAtom>
                    <Datatype IRI="http://www.w3.org/2001/XMLSchema#string" />
                    <Variable IRI="urn:swrl:var#P" />
                  </DataRangeAtom>
                </Body>
                <Head>
                  <DataRangeAtom>
                    <Datatype IRI="http://www.w3.org/2000/01/rdf-schema#Literal" />
                    <Literal xml:lang="en">hello</Literal>
                  </DataRangeAtom>
                </Head>
              </DLSafeRule>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.HasCount(1, ontology2.Rules);
        Assert.IsNotNull(ontology2.Rules[0].Antecedent);
        Assert.HasCount(1, ontology2.Rules[0].Antecedent.Atoms);
        Assert.IsTrue(ontology2.Rules[0].Antecedent.Atoms[0] is SWRLDataRangeAtom datarangeAtomAnt
                      && datarangeAtomAnt.Predicate.GetIRI().Equals(new RDFResource("http://www.w3.org/2001/XMLSchema#string"))
                      && datarangeAtomAnt.LeftArgument is SWRLVariableArgument leftArgVarAnt
                      && leftArgVarAnt.GetVariable().Equals(new RDFVariable("?P"))
                      && datarangeAtomAnt.RightArgument == null);
        Assert.IsNotNull(ontology2.Rules[0].Consequent);
        Assert.HasCount(1, ontology2.Rules[0].Consequent.Atoms);
        Assert.IsTrue(ontology2.Rules[0].Consequent.Atoms[0] is SWRLDataRangeAtom datarangeAtomCons
                      && datarangeAtomCons.Predicate.GetIRI().Equals(new RDFResource("http://www.w3.org/2000/01/rdf-schema#Literal"))
                      && datarangeAtomCons.LeftArgument is SWRLLiteralArgument leftArgLitCons
                      && leftArgLitCons.GetLiteral().Equals(new RDFPlainLiteral("hello","en"))
                      && datarangeAtomCons.RightArgument == null);
        Assert.IsTrue(string.Equals(ontology2.Rules[0].ToString(), "string(?P) -> Literal(\"hello\"@EN)", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldReadRuleWithDataPropertyAtomFromGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:ont">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Declaration>
                <DataProperty IRI="http://example.org/dp" />
              </Declaration>
              <Declaration>
                <NamedIndividual IRI="http://example.org/IDV" />
              </Declaration>
              <DLSafeRule>
                <Body>
                  <DataPropertyAtom>
                    <DataProperty IRI="http://example.org/dp" />
                    <Variable IRI="urn:swrl:var#P" />
                    <Variable IRI="urn:swrl:var#Q" />
                  </DataPropertyAtom>
                </Body>
                <Head>
                  <DataPropertyAtom>
                    <DataProperty IRI="http://example.org/dp" />
                    <NamedIndividual IRI="http://example.org/IDV" />
                    <Literal xml:lang="en">hello</Literal>
                  </DataPropertyAtom>
                </Head>
              </DLSafeRule>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.HasCount(1, ontology2.Rules);
        Assert.IsNotNull(ontology2.Rules[0].Antecedent);
        Assert.HasCount(1, ontology2.Rules[0].Antecedent.Atoms);
        Assert.IsTrue(ontology2.Rules[0].Antecedent.Atoms[0] is SWRLDataPropertyAtom datapropertyAtomAnt
                      && datapropertyAtomAnt.Predicate.GetIRI().Equals(new RDFResource("http://example.org/dp"))
                      && datapropertyAtomAnt.LeftArgument is SWRLVariableArgument leftArgVarAnt
                      && leftArgVarAnt.GetVariable().Equals(new RDFVariable("?P"))
                      && datapropertyAtomAnt.RightArgument is SWRLVariableArgument rightArgVarAnt
                      && rightArgVarAnt.GetVariable().Equals(new RDFVariable("?Q")));
        Assert.IsNotNull(ontology2.Rules[0].Consequent);
        Assert.HasCount(1, ontology2.Rules[0].Consequent.Atoms);
        Assert.IsTrue(ontology2.Rules[0].Consequent.Atoms[0] is SWRLDataPropertyAtom datapropertyAtomCons
                      && datapropertyAtomCons.Predicate.GetIRI().Equals(new RDFResource("http://example.org/dp"))
                      && datapropertyAtomCons.LeftArgument is SWRLIndividualArgument leftArgIdvCons
                      && leftArgIdvCons.GetResource().Equals(new RDFResource("http://example.org/IDV"))
                      && datapropertyAtomCons.RightArgument is SWRLLiteralArgument rightArgLitCons
                      && rightArgLitCons.GetLiteral().Equals(new RDFPlainLiteral("hello", "en")));
        Assert.IsTrue(string.Equals(ontology2.Rules[0].ToString(), "dp(?P,?Q) -> dp(IDV,\"hello\"@EN)", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldReadRuleWithObjectPropertyAtomFromGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:ont">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Declaration>
                <ObjectProperty IRI="http://example.org/op" />
              </Declaration>
              <Declaration>
                <NamedIndividual IRI="http://example.org/IDV1" />
              </Declaration>
              <Declaration>
                <NamedIndividual IRI="http://example.org/IDV2" />
              </Declaration>
              <DLSafeRule>
                <Body>
                  <ObjectPropertyAtom>
                    <ObjectProperty IRI="http://example.org/op" />
                    <Variable IRI="urn:swrl:var#P" />
                    <Variable IRI="urn:swrl:var#Q" />
                  </ObjectPropertyAtom>
                </Body>
                <Head>
                  <ObjectPropertyAtom>
                    <ObjectProperty IRI="http://example.org/op" />
                    <NamedIndividual IRI="http://example.org/IDV2" />
                    <NamedIndividual IRI="http://example.org/IDV1" />
                  </ObjectPropertyAtom>
                </Head>
              </DLSafeRule>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.HasCount(1, ontology2.Rules);
        Assert.IsNotNull(ontology2.Rules[0].Antecedent);
        Assert.HasCount(1, ontology2.Rules[0].Antecedent.Atoms);
        Assert.IsTrue(ontology2.Rules[0].Antecedent.Atoms[0] is SWRLObjectPropertyAtom objectpropertyAtomAnt
                      && objectpropertyAtomAnt.Predicate.GetIRI().Equals(new RDFResource("http://example.org/op"))
                      && objectpropertyAtomAnt.LeftArgument is SWRLVariableArgument leftArgVarAnt
                      && leftArgVarAnt.GetVariable().Equals(new RDFVariable("?P"))
                      && objectpropertyAtomAnt.RightArgument is SWRLVariableArgument rightArgVarAnt
                      && rightArgVarAnt.GetVariable().Equals(new RDFVariable("?Q")));
        Assert.IsNotNull(ontology2.Rules[0].Consequent);
        Assert.HasCount(1, ontology2.Rules[0].Consequent.Atoms);
        Assert.IsTrue(ontology2.Rules[0].Consequent.Atoms[0] is SWRLObjectPropertyAtom objectpropertyAtomCons
                      && objectpropertyAtomCons.Predicate.GetIRI().Equals(new RDFResource("http://example.org/op"))
                      && objectpropertyAtomCons.LeftArgument is SWRLIndividualArgument leftArgIdvCons
                      && leftArgIdvCons.GetResource().Equals(new RDFResource("http://example.org/IDV2"))
                      && objectpropertyAtomCons.RightArgument is SWRLIndividualArgument rightArgIdvCons
                      && rightArgIdvCons.GetResource().Equals(new RDFResource("http://example.org/IDV1")));
        Assert.IsTrue(string.Equals(ontology2.Rules[0].ToString(), "op(?P,?Q) -> op(IDV2,IDV1)", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldReadRuleWithSameIndividualAtomFromGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:ont">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Declaration>
                <NamedIndividual IRI="http://example.org/IDV1" />
              </Declaration>
              <Declaration>
                <NamedIndividual IRI="http://example.org/IDV2" />
              </Declaration>
              <DLSafeRule>
                <Body>
                  <SameIndividualAtom>
                    <Variable IRI="urn:swrl:var#P" />
                    <Variable IRI="urn:swrl:var#Q" />
                  </SameIndividualAtom>
                </Body>
                <Head>
                  <SameIndividualAtom>
                    <NamedIndividual IRI="http://example.org/IDV2" />
                    <NamedIndividual IRI="http://example.org/IDV1" />
                  </SameIndividualAtom>
                </Head>
              </DLSafeRule>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.HasCount(1, ontology2.Rules);
        Assert.IsNotNull(ontology2.Rules[0].Antecedent);
        Assert.HasCount(1, ontology2.Rules[0].Antecedent.Atoms);
        Assert.IsTrue(ontology2.Rules[0].Antecedent.Atoms[0] is SWRLSameIndividualAtom sameindividualAtomAnt
                      && sameindividualAtomAnt.Predicate.GetIRI().Equals(RDFVocabulary.OWL.SAME_AS)
                      && sameindividualAtomAnt.LeftArgument is SWRLVariableArgument leftArgVarAnt
                      && leftArgVarAnt.GetVariable().Equals(new RDFVariable("?P"))
                      && sameindividualAtomAnt.RightArgument is SWRLVariableArgument rightArgVarAnt
                      && rightArgVarAnt.GetVariable().Equals(new RDFVariable("?Q")));
        Assert.IsNotNull(ontology2.Rules[0].Consequent);
        Assert.HasCount(1, ontology2.Rules[0].Consequent.Atoms);
        Assert.IsTrue(ontology2.Rules[0].Consequent.Atoms[0] is SWRLSameIndividualAtom sameindividualAtomCons
                      && sameindividualAtomCons.Predicate.GetIRI().Equals(RDFVocabulary.OWL.SAME_AS)
                      && sameindividualAtomCons.LeftArgument is SWRLIndividualArgument leftArgIdvCons
                      && leftArgIdvCons.GetResource().Equals(new RDFResource("http://example.org/IDV2"))
                      && sameindividualAtomCons.RightArgument is SWRLIndividualArgument rightArgIdvCons
                      && rightArgIdvCons.GetResource().Equals(new RDFResource("http://example.org/IDV1")));
        Assert.IsTrue(string.Equals(ontology2.Rules[0].ToString(), "sameAs(?P,?Q) -> sameAs(IDV2,IDV1)", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldReadRuleWithDifferentIndividualsAtomFromGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:ont">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <Declaration>
                <NamedIndividual IRI="http://example.org/IDV1" />
              </Declaration>
              <Declaration>
                <NamedIndividual IRI="http://example.org/IDV2" />
              </Declaration>
              <DLSafeRule>
                <Body>
                  <DifferentIndividualsAtom>
                    <Variable IRI="urn:swrl:var#P" />
                    <Variable IRI="urn:swrl:var#Q" />
                  </DifferentIndividualsAtom>
                </Body>
                <Head>
                  <DifferentIndividualsAtom>
                    <NamedIndividual IRI="http://example.org/IDV2" />
                    <NamedIndividual IRI="http://example.org/IDV1" />
                  </DifferentIndividualsAtom>
                </Head>
              </DLSafeRule>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.HasCount(1, ontology2.Rules);
        Assert.IsNotNull(ontology2.Rules[0].Antecedent);
        Assert.HasCount(1, ontology2.Rules[0].Antecedent.Atoms);
        Assert.IsTrue(ontology2.Rules[0].Antecedent.Atoms[0] is SWRLDifferentIndividualsAtom differentindividualsAtomAnt
                      && differentindividualsAtomAnt.Predicate.GetIRI().Equals(RDFVocabulary.OWL.DIFFERENT_FROM)
                      && differentindividualsAtomAnt.LeftArgument is SWRLVariableArgument leftArgVarAnt
                      && leftArgVarAnt.GetVariable().Equals(new RDFVariable("?P"))
                      && differentindividualsAtomAnt.RightArgument is SWRLVariableArgument rightArgVarAnt
                      && rightArgVarAnt.GetVariable().Equals(new RDFVariable("?Q")));
        Assert.IsNotNull(ontology2.Rules[0].Consequent);
        Assert.HasCount(1, ontology2.Rules[0].Consequent.Atoms);
        Assert.IsTrue(ontology2.Rules[0].Consequent.Atoms[0] is SWRLDifferentIndividualsAtom differentindividualsAtomCons
                      && differentindividualsAtomCons.Predicate.GetIRI().Equals(RDFVocabulary.OWL.DIFFERENT_FROM)
                      && differentindividualsAtomCons.LeftArgument is SWRLIndividualArgument leftArgIdvCons
                      && leftArgIdvCons.GetResource().Equals(new RDFResource("http://example.org/IDV2"))
                      && differentindividualsAtomCons.RightArgument is SWRLIndividualArgument rightArgIdvCons
                      && rightArgIdvCons.GetResource().Equals(new RDFResource("http://example.org/IDV1")));
        Assert.IsTrue(string.Equals(ontology2.Rules[0].ToString(), "differentFrom(?P,?Q) -> differentFrom(IDV2,IDV1)", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldReadRuleWithBuiltinAtomFromGraphAsync()
    {
        OWLOntology ontology = OWLSerializer.DeserializeOntology(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:ont">
              <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
              <DLSafeRule>
                <Body>
                  <BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#stringConcat">
                    <Literal xml:lang="en-US">hello</Literal>
                    <Variable IRI="urn:swrl:var#P" />
                    <NamedIndividual IRI="http://example.org/IDV" />
                  </BuiltInAtom>
                  <BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#custombuiltin">
                    <Variable IRI="urn:swrl:var#P" />
                  </BuiltInAtom>
                </Body>
              </DLSafeRule>
            </Ontology>
            """);
        RDFGraph graph = await ontology.ToRDFGraphAsync();
        OWLOntology ontology2 = await OWLOntologyLoader.LoadAsync(graph);

        Assert.IsNotNull(ontology2);
        Assert.HasCount(1, ontology2.Rules);
        Assert.IsNotNull(ontology2.Rules[0].Antecedent);
        Assert.IsEmpty(ontology2.Rules[0].Antecedent.Atoms);
        Assert.HasCount(2, ontology2.Rules[0].Antecedent.BuiltIns);
        Assert.IsTrue(ontology2.Rules[0].Antecedent.BuiltIns[0] is { } builtinAtom
                      && string.Equals(builtinAtom.IRI, "http://www.w3.org/2003/11/swrlb#stringConcat", StringComparison.Ordinal)
                      && builtinAtom.Arguments.Count == 3
                      && builtinAtom.Arguments[0] is SWRLLiteralArgument arg0
                      && arg0.GetLiteral().Equals(new RDFPlainLiteral("hello", "en-US"))
                      && builtinAtom.Arguments[1] is SWRLVariableArgument arg1
                      && arg1.GetVariable().Equals(new RDFVariable("?P"))
                      && builtinAtom.Arguments[2] is SWRLIndividualArgument arg2
                      && arg2.GetResource().Equals(new RDFResource("http://example.org/IDV")));
        Assert.IsTrue(ontology2.Rules[0].Antecedent.BuiltIns[1] is { } builtinAtom2
                      && string.Equals(builtinAtom2.IRI, "http://www.w3.org/2003/11/swrlb#custombuiltin", StringComparison.Ordinal)
                      && builtinAtom2.Arguments.Count == 1
                      && builtinAtom2.Arguments[0] is SWRLVariableArgument arg3
                      && arg3.GetVariable().Equals(new RDFVariable("?P")));
        Assert.IsNull(ontology2.Rules[0].Consequent);
        Assert.IsTrue(string.Equals(ontology2.Rules[0].ToString(), "swrlb:stringConcat(\"hello\"@EN-US,?P,IDV) ^ swrlb:custombuiltin(?P) -> ", StringComparison.Ordinal));
    }
    [TestMethod]
    public async Task ShouldKeepLiteralWrittenLikeIRIInNegativeDataPropertyAssertionFromGraphAsync()
    {
        RDFGraph graph = new RDFGraph();
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY));
        await graph.AddTripleAsync(new RDFTriple(RDFVocabulary.FOAF.NAME, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.DATATYPE_PROPERTY));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.NAMED_INDIVIDUAL));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("bnode:nasn"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.NEGATIVE_PROPERTY_ASSERTION));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("bnode:nasn"), RDFVocabulary.OWL.SOURCE_INDIVIDUAL, new RDFResource("ex:Alice")));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("bnode:nasn"), RDFVocabulary.OWL.ASSERTION_PROPERTY, RDFVocabulary.FOAF.NAME));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("bnode:nasn"), RDFVocabulary.OWL.TARGET_VALUE, new RDFPlainLiteral("https://example.com/page")));
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        List<OWLNegativeDataPropertyAssertion> assertions = ontology.GetAssertionAxiomsOfType<OWLNegativeDataPropertyAssertion>();
        Assert.HasCount(1, assertions);
        Assert.IsTrue(assertions[0].Literal.GetLiteral().Equals(new RDFPlainLiteral("https://example.com/page")));
    }

    [TestMethod]
    public async Task ShouldKeepLiteralWrittenLikeIRIInAxiomAnnotationFromGraphAsync()
    {
        RDFGraph graph = new RDFGraph();
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:ont"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY));
        await graph.AddTripleAsync(new RDFTriple(RDFVocabulary.FOAF.PERSON, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS));
        await graph.AddTripleAsync(new RDFTriple(RDFVocabulary.FOAF.AGENT, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("ex:note"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ANNOTATION_PROPERTY));
        await graph.AddTripleAsync(new RDFTriple(RDFVocabulary.FOAF.PERSON, RDFVocabulary.RDFS.SUB_CLASS_OF, RDFVocabulary.FOAF.AGENT));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("bnode:axiom"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.AXIOM));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("bnode:axiom"), RDFVocabulary.OWL.ANNOTATED_SOURCE, RDFVocabulary.FOAF.PERSON));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("bnode:axiom"), RDFVocabulary.OWL.ANNOTATED_PROPERTY, RDFVocabulary.RDFS.SUB_CLASS_OF));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("bnode:axiom"), RDFVocabulary.OWL.ANNOTATED_TARGET, RDFVocabulary.FOAF.AGENT));
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("bnode:axiom"), new RDFResource("ex:note"), new RDFPlainLiteral("https://example.com/page")));
        OWLOntology ontology = await OWLOntologyLoader.LoadAsync(graph);

        List<OWLSubClassOf> axioms = ontology.GetClassAxiomsOfType<OWLSubClassOf>();
        Assert.HasCount(1, axioms);
        Assert.HasCount(1, axioms[0].Annotations);
        Assert.IsNull(axioms[0].Annotations[0].ValueIRI);
        Assert.IsTrue(axioms[0].Annotations[0].ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("https://example.com/page")));
    }
    #endregion
}
