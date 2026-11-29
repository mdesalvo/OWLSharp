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

        Assert.IsTrue(OWLImportHelper.OntologyCache.TryGetValue(RDFVocabulary.SKOS.DEREFERENCE_URI, out var cachedSKOSOntology)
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
        Assert.HasCount(763, ontology.AnnotationAxioms);
        Assert.IsTrue(ontology.AnnotationAxioms.TrueForAll(ax => ax.IsImport));
        Assert.HasCount(86, ontology.ClassAxioms);
        Assert.IsTrue(ontology.ClassAxioms.TrueForAll(ax => ax.IsImport));
        Assert.HasCount(237, ontology.DeclarationAxioms);
        Assert.IsTrue(ontology.DeclarationAxioms.TrueForAll(ax => ax.IsImport));
        Assert.HasCount(200, ontology.ObjectPropertyAxioms);
        Assert.IsTrue(ontology.ObjectPropertyAxioms.TrueForAll(ax => ax.IsImport));
        Assert.HasCount(63, ontology.AssertionAxioms);
        Assert.IsTrue(ontology.AssertionAxioms.TrueForAll(ax => ax.IsImport));
        Assert.HasCount(94, ontology.DataPropertyAxioms);
        Assert.IsEmpty(ontology.DatatypeDefinitionAxioms);
        Assert.IsEmpty(ontology.KeyAxioms);
        Assert.HasCount(5, ontology.Prefixes);
        Assert.IsEmpty(ontology.Rules);

        Assert.IsTrue(OWLImportHelper.OntologyCache.TryGetValue(RDFVocabulary.SKOS.DEREFERENCE_URI, out var cachedSKOSOntology)
                       && cachedSKOSOntology.ExpireTimestamp > DateTime.UtcNow);
        Assert.IsTrue(OWLImportHelper.OntologyCache.TryGetValue(RDFVocabulary.TIME.DEREFERENCE_URI, out var cachedTIMEOntology)
                       && cachedTIMEOntology.ExpireTimestamp > DateTime.UtcNow);
        Assert.IsTrue(OWLImportHelper.OntologyCache.TryGetValue(RDFVocabulary.FOAF.DEREFERENCE_URI, out var cachedFOAFOntology)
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
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        await Assert.ThrowsExactlyAsync<OWLException>(() => ontology.ImportAsync(new Uri("ex:ont"), 5, 5));
    }
    #endregion
}