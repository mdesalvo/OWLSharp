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
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using RDFSharp.Model;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace OWLSharp.Test.Ontology;

[TestClass]
public class OWLImportHelperTest
{
    #region Tests
    [TestMethod]
    public async Task ShouldImportOntologyAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        await ontology.ImportAsync(new Uri(RDFVocabulary.SKOS.DEREFERENCE_URI));

        Assert.HasCount(1, ontology.Imports);
        Assert.IsTrue(string.Equals(ontology.Imports.Single().IRI, "http://www.w3.org/2004/02/skos/core"));
        Assert.HasCount(128, ontology.AnnotationAxioms);
        Assert.IsTrue(ontology.AnnotationAxioms.TrueForAll(ax => ax.IsImport));
        Assert.HasCount(4, ontology.ClassAxioms);
        Assert.IsTrue(ontology.ClassAxioms.TrueForAll(ax => ax.IsImport));
        Assert.HasCount(32, ontology.DeclarationAxioms);
        Assert.IsTrue(ontology.DeclarationAxioms.TrueForAll(ax => ax.IsImport));
        Assert.HasCount(41, ontology.ObjectPropertyAxioms);
        Assert.IsTrue(ontology.ObjectPropertyAxioms.TrueForAll(ax => ax.IsImport));
        Assert.IsEmpty(ontology.AssertionAxioms);
        Assert.IsEmpty(ontology.DataPropertyAxioms);
        Assert.IsEmpty(ontology.DatatypeDefinitionAxioms);
        Assert.IsEmpty(ontology.KeyAxioms);
        Assert.HasCount(5, ontology.Prefixes);
        Assert.IsEmpty(ontology.Rules);

        Assert.IsTrue(OWLImportHelper.OntologyCache.TryGetValue(RDFVocabulary.SKOS.DEREFERENCE_URI, out (OWLOntology Ontology, DateTime ExpireTimestamp) cachedSKOSOntology)
                      && cachedSKOSOntology.ExpireTimestamp > DateTime.UtcNow);
    }

    [TestMethod]
    public async Task ShouldResolveImportsAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        await ontology.ResolveImportsAsync();

        Assert.IsEmpty(ontology.Imports);

        ontology.Imports.Add(new OWLImport(new RDFResource(RDFVocabulary.SKOS.BASE_URI)));
        ontology.Imports.Add(new OWLImport(new RDFResource(RDFVocabulary.TIME.BASE_URI)));
        ontology.Imports.Add(new OWLImport(new RDFResource(RDFVocabulary.FOAF.BASE_URI)));
        await ontology.ResolveImportsAsync();

        Assert.HasCount(3, ontology.Imports);
        //FOAF writes the labels of owl:Thing and skos:Concept as attributes of the properties pointing to them
        Assert.HasCount(765, ontology.AnnotationAxioms);
        Assert.IsTrue(ontology.AnnotationAxioms.TrueForAll(ax => ax.IsImport));
        //OWL-Time describes time:TemporalEntity directly with owl:unionOf, which is read as an equivalence of the class (OWL2 Mapping to RDF Graphs, Table 18);
        //time:DayOfWeek, time:TemporalEntity and foaf:OnlineAccount are subclasses of owl:Thing, which neither vocabulary declares
        Assert.HasCount(90, ontology.ClassAxioms);
        Assert.IsTrue(ontology.ClassAxioms.TrueForAll(ax => ax.IsImport));
        //FOAF types 13 of its classes both owl:Class and rdfs:Class: each of its terms stated twice is declared once
        Assert.HasCount(223, ontology.DeclarationAxioms);
        Assert.IsTrue(ontology.DeclarationAxioms.TrueForAll(ax => ax.IsImport));
        //FOAF gives owl:Thing, which it does not declare, as domain or range of 20 object properties
        Assert.HasCount(222, ontology.ObjectPropertyAxioms);
        Assert.IsTrue(ontology.ObjectPropertyAxioms.TrueForAll(ax => ax.IsImport));
        Assert.HasCount(63, ontology.AssertionAxioms);
        Assert.IsTrue(ontology.AssertionAxioms.TrueForAll(ax => ax.IsImport));
        //FOAF gives owl:Thing as domain of foaf:name too
        Assert.HasCount(95, ontology.DataPropertyAxioms);
        Assert.IsEmpty(ontology.DatatypeDefinitionAxioms);
        Assert.IsEmpty(ontology.KeyAxioms);
        Assert.HasCount(5, ontology.Prefixes);
        Assert.IsEmpty(ontology.Rules);

        Assert.IsTrue(OWLImportHelper.OntologyCache.TryGetValue(RDFVocabulary.SKOS.DEREFERENCE_URI, out (OWLOntology Ontology, DateTime ExpireTimestamp) cachedSKOSOntology)
                       && cachedSKOSOntology.ExpireTimestamp > DateTime.UtcNow);
        Assert.IsTrue(OWLImportHelper.OntologyCache.TryGetValue(RDFVocabulary.TIME.DEREFERENCE_URI, out (OWLOntology Ontology, DateTime ExpireTimestamp) cachedTIMEOntology)
                       && cachedTIMEOntology.ExpireTimestamp > DateTime.UtcNow);
        Assert.IsTrue(OWLImportHelper.OntologyCache.TryGetValue(RDFVocabulary.FOAF.DEREFERENCE_URI, out (OWLOntology Ontology, DateTime ExpireTimestamp) cachedFOAFOntology)
                       && cachedFOAFOntology.ExpireTimestamp > DateTime.UtcNow);
    }

    [TestMethod]
    public async Task ShouldSkipSelfImportOnResolveImportsAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:selfImport"));
        ontology.Imports.Add(new OWLImport(new RDFResource("ex:selfImport")));
        await ontology.ResolveImportsAsync();

        Assert.HasCount(1, ontology.Imports);
        Assert.IsEmpty(ontology.DeclarationAxioms);
    }

    [TestMethod]
    public async Task ShouldSkipDuplicateImportOnResolveImportsAsync()
    {
        //Pre-populate the cache with a minimal ontology so no network call is needed
        OWLOntology cachedOntology = new OWLOntology(new Uri("ex:duplicateImport"));
        cachedOntology.DeclarationAxioms.Add(new OWLDeclaration(new OWLClass(new RDFResource("ex:SomeClass"))));
        OWLImportHelper.OntologyCache["ex:duplicateImport"] = (cachedOntology, DateTime.UtcNow.AddHours(1));

        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        ontology.Imports.Add(new OWLImport(new RDFResource("ex:duplicateImport")));
        ontology.Imports.Add(new OWLImport(new RDFResource("ex:duplicateImport"))); //duplicate
        await ontology.ResolveImportsAsync();

        //Axioms must have been merged exactly once, not twice
        Assert.HasCount(1, ontology.DeclarationAxioms);
    }

    [TestMethod]
    public async Task ShouldImportOntologyFromOWL2XMLAsync()
    {
        //The imported document is served as OWL2/XML: a declaration of each class and a subclass axiom between them
        using WireMockServer server = WireMockServer.Start();
        server
            .Given(Request.Create().WithPath("/import-owl2xml").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/owl+xml")
                .WithBody("""
                          <?xml version="1.0" encoding="utf-8"?>
                          <Ontology xmlns:owl="http://www.w3.org/2002/07/owl#" ontologyIRI="ex:imported-owl2xml">
                            <Prefix name="owl" IRI="http://www.w3.org/2002/07/owl#" />
                            <Declaration><Class IRI="ex:Dog" /></Declaration>
                            <Declaration><Class IRI="ex:Animal" /></Declaration>
                            <SubClassOf><Class IRI="ex:Dog" /><Class IRI="ex:Animal" /></SubClassOf>
                          </Ontology>
                          """));

        //The path is distinct per test so that the static cache never serves the document of another test
        Uri importUri = new Uri($"{server.Urls[0]}/import-owl2xml");
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        await ontology.ImportAsync(importUri);

        //The import directive and the merged axioms must all come from the served document
        Assert.HasCount(1, ontology.Imports);
        Assert.IsTrue(string.Equals(ontology.Imports.Single().IRI, "ex:imported-owl2xml", StringComparison.Ordinal));
        Assert.HasCount(2, ontology.DeclarationAxioms);
        Assert.IsTrue(ontology.DeclarationAxioms.TrueForAll(ax => ax.IsImport));
        Assert.HasCount(1, ontology.ClassAxioms);
        Assert.IsTrue(ontology.ClassAxioms.TrueForAll(ax => ax.IsImport));

        //The cache is keyed by the requested Uri
        Assert.IsTrue(OWLImportHelper.OntologyCache.ContainsKey(importUri.ToString()));
    }

    [TestMethod]
    public async Task ShouldKeepAssertedAxiomOverImportedCopyAsync()
    {
        using WireMockServer server = WireMockServer.Start();
        server
            .Given(Request.Create().WithPath("/import-asserted-copy").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/owl+xml")
                .WithBody("""
                          <?xml version="1.0" encoding="utf-8"?>
                          <Ontology ontologyIRI="ex:imported-asserted-copy">
                            <SubClassOf><Class IRI="ex:Dog" /><Class IRI="ex:Animal" /></SubClassOf>
                            <SubClassOf><Class IRI="ex:Cat" /><Class IRI="ex:Animal" /></SubClassOf>
                          </Ontology>
                          """));

        //The path is distinct per test so that the static cache never serves the document of another test
        Uri importUri = new Uri($"{server.Urls[0]}/import-asserted-copy");
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        ontology.DeclareClassAxiom(new OWLSubClassOf(new OWLClass(new RDFResource("ex:Dog")), new OWLClass(new RDFResource("ex:Animal"))));
        await ontology.ImportAsync(importUri);

        //The axiom the working ontology states stays as its own, while the other one comes in as imported
        Assert.HasCount(2, ontology.ClassAxioms);
        Assert.HasCount(1, ontology.ClassAxioms.FindAll(ax => ax.IsImport));
        Assert.IsTrue(ontology.ClassAxioms.Exists(ax => !ax.IsImport && ax is OWLSubClassOf subClassOf
                                                         && subClassOf.SubClassExpression.GetIRI().Equals(new RDFResource("ex:Dog"))));
    }

    [TestMethod]
    public async Task ShouldImportOntologyFromOWL2FunctionalAsync()
    {
        //The imported document is served as OWL2/Functional: a declaration of each class and a subclass axiom between them
        using WireMockServer server = WireMockServer.Start();
        server
            .Given(Request.Create().WithPath("/import-owl2functional").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "text/owl-functional")
                .WithBody("Prefix(:=<ex:>)\nOntology(<ex:imported-owl2functional>\nDeclaration(Class(:Dog))\nDeclaration(Class(:Animal))\nSubClassOf(:Dog :Animal)\n)"));

        //The path is distinct per test so that the static cache never serves the document of another test
        Uri importUri = new Uri($"{server.Urls[0]}/import-owl2functional");
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        await ontology.ImportAsync(importUri);

        //The import directive and the merged axioms must all come from the served document
        Assert.HasCount(1, ontology.Imports);
        Assert.IsTrue(string.Equals(ontology.Imports.Single().IRI, "ex:imported-owl2functional", StringComparison.Ordinal));
        Assert.HasCount(2, ontology.DeclarationAxioms);
        Assert.IsTrue(ontology.DeclarationAxioms.TrueForAll(ax => ax.IsImport));
        Assert.HasCount(1, ontology.ClassAxioms);
        Assert.IsTrue(ontology.ClassAxioms.TrueForAll(ax => ax.IsImport));

        //The cache is keyed by the requested Uri
        Assert.IsTrue(OWLImportHelper.OntologyCache.ContainsKey(importUri.ToString()));
    }

    [TestMethod]
    public async Task ShouldImportOntologyFromOWL2ManchesterAsync()
    {
        //The imported document is served as OWL2/Manchester: a declaration of each class and a subclass axiom between them
        using WireMockServer server = WireMockServer.Start();
        server
            .Given(Request.Create().WithPath("/import-owl2manchester").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "text/owl-manchester")
                .WithBody("Prefix: : <ex:>\nOntology: <ex:imported-owl2manchester>\nClass: :Animal\nClass: :Dog\n    SubClassOf: :Animal"));

        //The path is distinct per test so that the static cache never serves the document of another test
        Uri importUri = new Uri($"{server.Urls[0]}/import-owl2manchester");
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        await ontology.ImportAsync(importUri);

        //The import directive and the merged axioms must all come from the served document
        Assert.HasCount(1, ontology.Imports);
        Assert.IsTrue(string.Equals(ontology.Imports.Single().IRI, "ex:imported-owl2manchester", StringComparison.Ordinal));
        Assert.HasCount(2, ontology.DeclarationAxioms);
        Assert.IsTrue(ontology.DeclarationAxioms.TrueForAll(ax => ax.IsImport));
        Assert.HasCount(1, ontology.ClassAxioms);
        Assert.IsTrue(ontology.ClassAxioms.TrueForAll(ax => ax.IsImport));

        //The cache is keyed by the requested Uri
        Assert.IsTrue(OWLImportHelper.OntologyCache.ContainsKey(importUri.ToString()));
    }

    [TestMethod]
    public async Task ShouldThrowExceptionOnImportingNullOntologyAsync()
    {
        await Assert.ThrowsExactlyAsync<OWLException>(() => (null as OWLOntology).ImportAsync(new Uri("ex:ont"), 5, 5));
    }

    [TestMethod]
    public async Task ShouldThrowExceptionOnImportingNullIRIOntologyAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        await Assert.ThrowsExactlyAsync<OWLException>(() => ontology.ImportAsync(null, 5, 5));
    }

    [TestMethod]
    public async Task ShouldThrowExceptionOnImportingTimeoutOntologyAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:working"));
        await Assert.ThrowsExactlyAsync<OWLException>(() => ontology.ImportAsync(new Uri("ex:ont"), 5, 5));
    }

    [TestMethod]
    public async Task ShouldImportTransitiveClosureAsync()
    {
        //The winery imports the cooperative: the class declared by the cooperative is the superclass of a class of the winery
        using WireMockServer server = WireMockServer.Start();
        string cooperativeIRI = $"{server.Urls[0]}/coop.ttl";
        string wineryIRI = $"{server.Urls[0]}/winery.ttl";
        ServeDocument(server, "/coop.ttl", "text/turtle", $"{TurtlePrefixes}<{cooperativeIRI}> a owl:Ontology .\nvr:Wine a owl:Class .");
        ServeDocument(server, "/winery.ttl", "text/turtle", $"{TurtlePrefixes}<{wineryIRI}> a owl:Ontology ; owl:imports <{cooperativeIRI}> .\nvr:RedWine a owl:Class ; rdfs:subClassOf vr:Wine .");

        //The working ontology imports the winery only: the cooperative is reached through it
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        await ontology.ImportAsync(new Uri(wineryIRI));

        //Only the requested document becomes an import directive of the working ontology
        Assert.HasCount(1, ontology.Imports);
        Assert.IsTrue(string.Equals(ontology.Imports.Single().IRI, wineryIRI, StringComparison.Ordinal));

        //The declarations of both documents are merged and the subclass axiom survives since its superclass is declared by the cooperative
        Assert.HasCount(2, ontology.DeclarationAxioms);
        Assert.IsTrue(ontology.DeclarationAxioms.TrueForAll(ax => ax.IsImport));
        Assert.HasCount(1, ontology.ClassAxioms);
        Assert.IsTrue(ontology.ClassAxioms.TrueForAll(ax => ax.IsImport));
        Assert.IsTrue(HasSubClassOf(ontology, "http://example.org/vr#RedWine", "http://example.org/vr#Wine"));

        //The cooperative was really requested from the server
        Assert.IsTrue(server.LogEntries.Any(entry => string.Equals(entry.RequestMessage.Path, "/coop.ttl", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task ShouldParseWithDeclarationsOfIndirectImportsAsync()
    {
        //The winery imports the cooperative that imports the base: the wine class is declared by the base only
        using WireMockServer server = WireMockServer.Start();
        string baseIRI = $"{server.Urls[0]}/base.ttl";
        string cooperativeIRI = $"{server.Urls[0]}/coop.ttl";
        string wineryIRI = $"{server.Urls[0]}/winery.ttl";
        ServeDocument(server, "/base.ttl", "text/turtle", $"{TurtlePrefixes}<{baseIRI}> a owl:Ontology .\nvr:Wine a owl:Class .");
        ServeDocument(server, "/coop.ttl", "text/turtle", $"{TurtlePrefixes}<{cooperativeIRI}> a owl:Ontology ; owl:imports <{baseIRI}> .\nvr:Cooperative a owl:Class .");
        ServeDocument(server, "/winery.ttl", "text/turtle", $"{TurtlePrefixes}<{wineryIRI}> a owl:Ontology ; owl:imports <{cooperativeIRI}> .\nvr:RedWine a owl:Class ; rdfs:subClassOf vr:Wine .");

        //The working ontology imports the winery only
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        await ontology.ImportAsync(new Uri(wineryIRI));

        //The winery is parsed with the declarations of the base: two documents away
        Assert.IsTrue(HasSubClassOf(ontology, "http://example.org/vr#RedWine", "http://example.org/vr#Wine"));
        Assert.HasCount(3, ontology.DeclarationAxioms);
    }

    [TestMethod]
    public async Task ShouldParseRDFWithDeclarationsOfNativeImportsAsync()
    {
        //The winery is an RDF document that imports a cooperative served as OWL2/XML: the wine class is declared there
        using WireMockServer server = WireMockServer.Start();
        string cooperativeIRI = $"{server.Urls[0]}/coop.owx";
        string wineryIRI = $"{server.Urls[0]}/winery.ttl";
        ServeDocument(server, "/coop.owx", "application/owl+xml", $"""
                      <?xml version="1.0" encoding="utf-8"?>
                      <Ontology xmlns="http://www.w3.org/2002/07/owl#" ontologyIRI="{cooperativeIRI}">
                        <Declaration><Class IRI="http://example.org/vr#Wine" /></Declaration>
                      </Ontology>
                      """);
        ServeDocument(server, "/winery.ttl", "text/turtle", $"{TurtlePrefixes}<{wineryIRI}> a owl:Ontology ; owl:imports <{cooperativeIRI}> .\nvr:RedWine a owl:Class ; rdfs:subClassOf vr:Wine .");

        //The working ontology imports the winery only
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        await ontology.ImportAsync(new Uri(wineryIRI));

        //The subclass axiom survives since the winery is parsed with the declarations of the OWL2/XML cooperative
        Assert.IsTrue(HasSubClassOf(ontology, "http://example.org/vr#RedWine", "http://example.org/vr#Wine"));
    }

    [TestMethod]
    public async Task ShouldMergeDiamondImportOnceAsync()
    {
        //The top imports two documents that both import the bottom: the bottom declares the wine class
        using WireMockServer server = WireMockServer.Start();
        string bottomIRI = $"{server.Urls[0]}/bottom.ttl";
        string leftIRI = $"{server.Urls[0]}/left.ttl";
        string rightIRI = $"{server.Urls[0]}/right.ttl";
        string topIRI = $"{server.Urls[0]}/top.ttl";
        ServeDocument(server, "/bottom.ttl", "text/turtle", $"{TurtlePrefixes}<{bottomIRI}> a owl:Ontology .\nvr:Wine a owl:Class .");
        ServeDocument(server, "/left.ttl", "text/turtle", $"{TurtlePrefixes}<{leftIRI}> a owl:Ontology ; owl:imports <{bottomIRI}> .\nvr:RedWine a owl:Class ; rdfs:subClassOf vr:Wine .");
        ServeDocument(server, "/right.ttl", "text/turtle", $"{TurtlePrefixes}<{rightIRI}> a owl:Ontology ; owl:imports <{bottomIRI}> .\nvr:WhiteWine a owl:Class ; rdfs:subClassOf vr:Wine .");
        ServeDocument(server, "/top.ttl", "text/turtle", $"{TurtlePrefixes}<{topIRI}> a owl:Ontology ; owl:imports <{leftIRI}> , <{rightIRI}> .");

        //The working ontology imports the top only
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        await ontology.ImportAsync(new Uri(topIRI));

        //Both subclass axioms survive since each side is parsed with the declarations of the bottom
        Assert.IsTrue(HasSubClassOf(ontology, "http://example.org/vr#RedWine", "http://example.org/vr#Wine"));
        Assert.IsTrue(HasSubClassOf(ontology, "http://example.org/vr#WhiteWine", "http://example.org/vr#Wine"));

        //The bottom is reached by two paths but merged once: its declaration is not duplicated
        Assert.HasCount(3, ontology.DeclarationAxioms);
        Assert.HasCount(1, ontology.DeclarationAxioms.Where(ax => ax.Entity is OWLClass declaredClass
                                                                  && string.Equals(declaredClass.IRI, "http://example.org/vr#Wine", StringComparison.Ordinal)).ToList());
    }

    [TestMethod]
    public async Task ShouldStopOnImportCycleAsync()
    {
        //Two documents import each other: the first declares the wine class that the second one specializes
        using WireMockServer server = WireMockServer.Start();
        string firstIRI = $"{server.Urls[0]}/cycle-a.ttl";
        string secondIRI = $"{server.Urls[0]}/cycle-b.ttl";
        ServeDocument(server, "/cycle-a.ttl", "text/turtle", $"{TurtlePrefixes}<{firstIRI}> a owl:Ontology ; owl:imports <{secondIRI}> .\nvr:Wine a owl:Class .");
        ServeDocument(server, "/cycle-b.ttl", "text/turtle", $"{TurtlePrefixes}<{secondIRI}> a owl:Ontology ; owl:imports <{firstIRI}> .\nvr:RedWine a owl:Class ; rdfs:subClassOf vr:Wine .");

        //The resolution terminates although the documents import each other
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        await ontology.ImportAsync(new Uri(firstIRI));

        //Each document is merged once: one declaration per class and one import directive
        Assert.HasCount(1, ontology.Imports);
        Assert.HasCount(2, ontology.DeclarationAxioms);
        Assert.IsTrue(ontology.DeclarationAxioms.TrueForAll(ax => ax.IsImport));

        //The second document is parsed with the declarations of the first one even though the first one imports it back
        Assert.IsTrue(HasSubClassOf(ontology, "http://example.org/vr#RedWine", "http://example.org/vr#Wine"));
    }

    [TestMethod]
    public async Task ShouldImportDeepChainAsync()
    {
        //Ten documents import each other in a chain: the wine class is declared by the last one only
        using WireMockServer server = WireMockServer.Start();
        const int chainLength = 10;
        for (int documentIndex = 0; documentIndex < chainLength; documentIndex++)
        {
            //Every document but the last one imports the next one
            string documentIRI = $"{server.Urls[0]}/chain-{documentIndex}.ttl";
            string importDirective = documentIndex < chainLength - 1 ? $" ; owl:imports <{server.Urls[0]}/chain-{documentIndex + 1}.ttl>" : string.Empty;

            //The first document specializes the wine class and the last one declares it: the ones between declare a level class each
            string documentContent;
            if (documentIndex == 0)
                documentContent = "vr:RedWine a owl:Class ; rdfs:subClassOf vr:Wine .";
            else if (documentIndex == chainLength - 1)
                documentContent = "vr:Wine a owl:Class .";
            else
                documentContent = $"vr:Level{documentIndex} a owl:Class .";
            ServeDocument(server, $"/chain-{documentIndex}.ttl", "text/turtle", $"{TurtlePrefixes}<{documentIRI}> a owl:Ontology{importDirective} .\n{documentContent}");
        }

        //The working ontology imports the first document only
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        await ontology.ImportAsync(new Uri($"{server.Urls[0]}/chain-0.ttl"));

        //The first document is parsed with the declaration of the last one: nine documents away
        Assert.IsTrue(HasSubClassOf(ontology, "http://example.org/vr#RedWine", "http://example.org/vr#Wine"));
        Assert.HasCount(chainLength, ontology.DeclarationAxioms);

        //Each document is requested twice and no more: once by OWLSharp and once by the RDF reader
        for (int documentIndex = 0; documentIndex < chainLength; documentIndex++)
        {
            string documentPath = $"/chain-{documentIndex}.ttl";
            Assert.AreEqual(2, server.LogEntries.Count(entry => string.Equals(entry.RequestMessage.Path, documentPath, StringComparison.Ordinal)));
        }
    }

    [TestMethod]
    public async Task ShouldCacheOnlyOwnDeclarationsAsync()
    {
        //The winery imports the cooperative that declares the wine class
        using WireMockServer server = WireMockServer.Start();
        string cooperativeIRI = $"{server.Urls[0]}/coop.ttl";
        string wineryIRI = $"{server.Urls[0]}/winery.ttl";
        ServeDocument(server, "/coop.ttl", "text/turtle", $"{TurtlePrefixes}<{cooperativeIRI}> a owl:Ontology .\nvr:Wine a owl:Class .");
        ServeDocument(server, "/winery.ttl", "text/turtle", $"{TurtlePrefixes}<{wineryIRI}> a owl:Ontology ; owl:imports <{cooperativeIRI}> .\nvr:RedWine a owl:Class ; rdfs:subClassOf vr:Wine .");

        //The working ontology imports the winery only
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        await ontology.ImportAsync(new Uri(wineryIRI));

        //The cached winery keeps its own declaration only: the one of the wine class was seeded for the parsing and is gone
        OWLOntology cachedWinery = OWLImportHelper.OntologyCache[new Uri(wineryIRI).ToString()].Ontology;
        Assert.HasCount(1, cachedWinery.DeclarationAxioms);
        Assert.IsTrue(cachedWinery.DeclarationAxioms.Single().Entity is OWLClass declaredClass
                      && string.Equals(declaredClass.IRI, "http://example.org/vr#RedWine", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldResolveTransitiveImportsAsync()
    {
        //The winery imports the cooperative that declares the wine class
        using WireMockServer server = WireMockServer.Start();
        string cooperativeIRI = $"{server.Urls[0]}/coop.ttl";
        string wineryIRI = $"{server.Urls[0]}/winery.ttl";
        ServeDocument(server, "/coop.ttl", "text/turtle", $"{TurtlePrefixes}<{cooperativeIRI}> a owl:Ontology .\nvr:Wine a owl:Class .");
        ServeDocument(server, "/winery.ttl", "text/turtle", $"{TurtlePrefixes}<{wineryIRI}> a owl:Ontology ; owl:imports <{cooperativeIRI}> .\nvr:RedWine a owl:Class ; rdfs:subClassOf vr:Wine .");

        //The working ontology declares the winery as its only import directive
        OWLOntology ontology = new OWLOntology(new Uri("ex:resolveTransitive"));
        ontology.Imports.Add(new OWLImport(new RDFResource(wineryIRI)));
        await ontology.ResolveImportsAsync();

        //The directives are untouched: the cooperative is brought in without becoming a directive
        Assert.HasCount(1, ontology.Imports);

        //The declarations of the cooperative are merged together with those of the winery
        Assert.HasCount(2, ontology.DeclarationAxioms);
        Assert.IsTrue(HasSubClassOf(ontology, "http://example.org/vr#RedWine", "http://example.org/vr#Wine"));
    }

    [TestMethod]
    public async Task ShouldExcludeImportForbiddenByWorkingOntologyAsync()
    {
        //The served document is one that the working ontology declares incompatible
        using WireMockServer server = WireMockServer.Start();
        string forbiddenIRI = $"{server.Urls[0]}/forbidden.ttl";
        ServeDocument(server, "/forbidden.ttl", "text/turtle", $"{TurtlePrefixes}<{forbiddenIRI}> a owl:Ontology .\nvr:Obsolete a owl:Class .");

        //The working ontology states the prohibition about the document it then tries to import
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        ontology.Annotate(new OWLAnnotation(RDFVocabulary.OWL.INCOMPATIBLE_WITH.ToEntity<OWLAnnotationProperty>(), new RDFResource(forbiddenIRI)));
        await ontology.ImportAsync(new Uri(forbiddenIRI));

        //Nothing is merged and no import directive is added
        Assert.IsEmpty(ontology.Imports);
        Assert.IsEmpty(ontology.DeclarationAxioms);

        //The forbidden document is not even requested
        Assert.IsEmpty(server.LogEntries);
    }

    [TestMethod]
    public async Task ShouldExcludeVersionForbiddenTransitivelyAsync()
    {
        //The top imports a document and an old one: the first forbids the version of the second one that in turn imports a further document
        using WireMockServer server = WireMockServer.Start();
        string topIRI = $"{server.Urls[0]}/top-forbid.ttl";
        string currentIRI = $"{server.Urls[0]}/current.ttl";
        string oldIRI = $"{server.Urls[0]}/old.ttl";
        string furtherIRI = $"{server.Urls[0]}/further.ttl";
        ServeDocument(server, "/top-forbid.ttl", "text/turtle", $"{TurtlePrefixes}<{topIRI}> a owl:Ontology ; owl:imports <{currentIRI}> , <{oldIRI}> .");
        ServeDocument(server, "/current.ttl", "text/turtle", $"{TurtlePrefixes}<{currentIRI}> a owl:Ontology ; owl:incompatibleWith <http://example.org/vr/old/1.0> .\nvr:Wine a owl:Class .");
        ServeDocument(server, "/old.ttl", "text/turtle", $"{TurtlePrefixes}<{oldIRI}> a owl:Ontology ; owl:versionIRI <http://example.org/vr/old/1.0> ; owl:imports <{furtherIRI}> .\nvr:Obsolete a owl:Class .");
        ServeDocument(server, "/further.ttl", "text/turtle", $"{TurtlePrefixes}<{furtherIRI}> a owl:Ontology .\nvr:Further a owl:Class .");

        //The working ontology imports the top only
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        await ontology.ImportAsync(new Uri(topIRI));

        //Only the declaration of the allowed document is merged: neither the forbidden one nor the one that only it imports
        Assert.HasCount(1, ontology.DeclarationAxioms);
        Assert.IsTrue(ontology.DeclarationAxioms.Single().Entity is OWLClass declaredClass
                      && string.Equals(declaredClass.IRI, "http://example.org/vr#Wine", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldRaiseWarningOnExcludedImportAsync()
    {
        //The same documents of the transitive exclusion: the second one is forbidden by the first one through its version
        using WireMockServer server = WireMockServer.Start();
        string topIRI = $"{server.Urls[0]}/top-warning.ttl";
        string currentIRI = $"{server.Urls[0]}/current-warning.ttl";
        string oldIRI = $"{server.Urls[0]}/old-warning.ttl";
        ServeDocument(server, "/top-warning.ttl", "text/turtle", $"{TurtlePrefixes}<{topIRI}> a owl:Ontology ; owl:imports <{currentIRI}> , <{oldIRI}> .");
        ServeDocument(server, "/current-warning.ttl", "text/turtle", $"{TurtlePrefixes}<{currentIRI}> a owl:Ontology ; owl:incompatibleWith <http://example.org/vr/old-warning/1.0> .\nvr:Wine a owl:Class .");
        ServeDocument(server, "/old-warning.ttl", "text/turtle", $"{TurtlePrefixes}<{oldIRI}> a owl:Ontology ; owl:versionIRI <http://example.org/vr/old-warning/1.0> .\nvr:Obsolete a owl:Class .");

        //The warnings are collected while the import runs: the handler is always detached at the end
        ConcurrentBag<string> warningMessages = new ConcurrentBag<string>();
        OWLEvents.OWLWarningEventHandler warningHandler = warningMessages.Add;
        OWLEvents.OnWarning += warningHandler;
        try
        {
            OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
            await ontology.ImportAsync(new Uri(topIRI));
        }
        finally
        {
            OWLEvents.OnWarning -= warningHandler;
        }

        //The message names the excluded document and the ontology that forbids it
        Assert.IsTrue(warningMessages.Any(message => message.Contains($"Import of {oldIRI} is excluded because {currentIRI} declares it owl:incompatibleWith", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task ShouldKeepNearestVersionOfSameSeriesAsync()
    {
        //The top imports a version of a series directly and an intermediate document that imports another version of the same series
        using WireMockServer server = WireMockServer.Start();
        string topIRI = $"{server.Urls[0]}/top-series.ttl";
        string newVersionIRI = $"{server.Urls[0]}/series-v2.ttl";
        string middleIRI = $"{server.Urls[0]}/series-mid.ttl";
        string oldVersionIRI = $"{server.Urls[0]}/series-v1.ttl";
        ServeDocument(server, "/top-series.ttl", "text/turtle", $"{TurtlePrefixes}<{topIRI}> a owl:Ontology ; owl:imports <{newVersionIRI}> , <{middleIRI}> .");
        ServeDocument(server, "/series-v2.ttl", "text/turtle", $"{TurtlePrefixes}<ex:wine-series> a owl:Ontology ; owl:versionIRI <ex:wine-series/2> .\nvr:New a owl:Class .");
        ServeDocument(server, "/series-mid.ttl", "text/turtle", $"{TurtlePrefixes}<{middleIRI}> a owl:Ontology ; owl:imports <{oldVersionIRI}> .");
        ServeDocument(server, "/series-v1.ttl", "text/turtle", $"{TurtlePrefixes}<ex:wine-series> a owl:Ontology ; owl:versionIRI <ex:wine-series/1> .\nvr:Old a owl:Class .");

        //The warnings are collected while the import runs: the handler is always detached at the end
        ConcurrentBag<string> warningMessages = new ConcurrentBag<string>();
        OWLEvents.OWLWarningEventHandler warningHandler = warningMessages.Add;
        OWLEvents.OnWarning += warningHandler;
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        try
        {
            await ontology.ImportAsync(new Uri(topIRI));
        }
        finally
        {
            OWLEvents.OnWarning -= warningHandler;
        }

        //The nearest version is merged and the farther one is left out
        Assert.HasCount(1, ontology.DeclarationAxioms);
        Assert.IsTrue(ontology.DeclarationAxioms.Single().Entity is OWLClass declaredClass
                      && string.Equals(declaredClass.IRI, "http://example.org/vr#New", StringComparison.Ordinal));

        //The message names the excluded document and the document that already represents the series
        Assert.IsTrue(warningMessages.Any(message => message.Contains($"Import of {oldVersionIRI} is excluded because the import closure already holds the ontology ex:wine-series from {newVersionIRI}", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task ShouldKeepOneVersionAcrossDirectImportsAsync()
    {
        //The working ontology imports two documents directly and each of them brings a different version of the same series
        using WireMockServer server = WireMockServer.Start();
        string leftIRI = $"{server.Urls[0]}/across-left.ttl";
        string rightIRI = $"{server.Urls[0]}/across-right.ttl";
        string oldVersionIRI = $"{server.Urls[0]}/across-v1.ttl";
        string newVersionIRI = $"{server.Urls[0]}/across-v2.ttl";
        ServeDocument(server, "/across-left.ttl", "text/turtle", $"{TurtlePrefixes}<{leftIRI}> a owl:Ontology ; owl:imports <{oldVersionIRI}> .");
        ServeDocument(server, "/across-right.ttl", "text/turtle", $"{TurtlePrefixes}<{rightIRI}> a owl:Ontology ; owl:imports <{newVersionIRI}> .");
        ServeDocument(server, "/across-v1.ttl", "text/turtle", $"{TurtlePrefixes}<ex:across-series> a owl:Ontology ; owl:versionIRI <ex:across-series/1> .\nvr:Old a owl:Class .");
        ServeDocument(server, "/across-v2.ttl", "text/turtle", $"{TurtlePrefixes}<ex:across-series> a owl:Ontology ; owl:versionIRI <ex:across-series/2> .\nvr:New a owl:Class .");

        //The direct imports are resolved as one closure, so that the series check holds across them
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        ontology.Imports.Add(new OWLImport(new RDFResource(leftIRI)));
        ontology.Imports.Add(new OWLImport(new RDFResource(rightIRI)));
        await ontology.ResolveImportsAsync();

        //The version reached through the first declared import is merged and the other one is left out
        Assert.HasCount(1, ontology.DeclarationAxioms);
        Assert.IsTrue(ontology.DeclarationAxioms.Single().Entity is OWLClass declaredClass
                      && string.Equals(declaredClass.IRI, "http://example.org/vr#Old", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldKeepFirstDeclaredVersionAtSameDepthAsync()
    {
        //The top imports two versions of the same series directly: the first declared one is the older
        using WireMockServer server = WireMockServer.Start();
        string topIRI = $"{server.Urls[0]}/top-depth.ttl";
        string firstVersionIRI = $"{server.Urls[0]}/depth-v1.ttl";
        string secondVersionIRI = $"{server.Urls[0]}/depth-v2.ttl";
        ServeDocument(server, "/top-depth.ttl", "text/turtle", $"{TurtlePrefixes}<{topIRI}> a owl:Ontology ; owl:imports <{firstVersionIRI}> , <{secondVersionIRI}> .");
        ServeDocument(server, "/depth-v1.ttl", "text/turtle", $"{TurtlePrefixes}<ex:wine-series-depth> a owl:Ontology ; owl:versionIRI <ex:wine-series-depth/1> .\nvr:Old a owl:Class .");
        ServeDocument(server, "/depth-v2.ttl", "text/turtle", $"{TurtlePrefixes}<ex:wine-series-depth> a owl:Ontology ; owl:versionIRI <ex:wine-series-depth/2> .\nvr:New a owl:Class .");

        //The working ontology imports the top only
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        await ontology.ImportAsync(new Uri(topIRI));

        //At the same depth the version declared first wins
        Assert.HasCount(1, ontology.DeclarationAxioms);
        Assert.IsTrue(ontology.DeclarationAxioms.Single().Entity is OWLClass declaredClass
                      && string.Equals(declaredClass.IRI, "http://example.org/vr#Old", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldExcludeImportedVersionOfWorkingOntologyAsync()
    {
        //The served document is another version of the series that the working ontology belongs to
        using WireMockServer server = WireMockServer.Start();
        string versionIRI = $"{server.Urls[0]}/working-series.ttl";
        ServeDocument(server, "/working-series.ttl", "text/turtle", $"{TurtlePrefixes}<ex:wine-series-working> a owl:Ontology ; owl:versionIRI <ex:wine-series-working/1> .\nvr:Other a owl:Class .");

        //The working ontology is the first member of its own series
        OWLOntology ontology = new OWLOntology(new Uri("ex:wine-series-working"));
        await ontology.ImportAsync(new Uri(versionIRI));

        //Nothing is merged and no import directive is added
        Assert.IsEmpty(ontology.Imports);
        Assert.IsEmpty(ontology.DeclarationAxioms);
    }
    #endregion

    #region Utilities
    /// <summary>
    /// Prefixes shared by the Turtle documents served by the transitive import tests
    /// </summary>
    private const string TurtlePrefixes = "@prefix owl: <http://www.w3.org/2002/07/owl#> .\n@prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .\n@prefix vr: <http://example.org/vr#> .\n";

    /// <summary>
    /// Makes the given server answer GET requests on the given path with the given body and content type
    /// </summary>
    private static void ServeDocument(WireMockServer server, string path, string contentType, string body)
        => server
            .Given(Request.Create().WithPath(path).UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", contentType)
                .WithBody(body));

    /// <summary>
    /// Tells whether the given ontology holds a subclass axiom between the two given class IRIs
    /// </summary>
    private static bool HasSubClassOf(OWLOntology ontology, string subClassIRI, string superClassIRI)
        => ontology.ClassAxioms.OfType<OWLSubClassOf>().Any(ax => ax.SubClassExpression is OWLClass subClass
                                                                  && ax.SuperClassExpression is OWLClass superClass
                                                                  && string.Equals(subClass.IRI, subClassIRI, StringComparison.Ordinal)
                                                                  && string.Equals(superClass.IRI, superClassIRI, StringComparison.Ordinal));
    #endregion
}