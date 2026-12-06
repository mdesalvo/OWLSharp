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
using System.Xml;
using System.Xml.Linq;

namespace OWLSharp.Test.W3C;

/// <summary>
/// Reads the test cases of an export of the OWL 2 Test Case Repository.
/// </summary>
internal static class W3CManifest
{
    private static readonly XNamespace RdfNamespace = "http://www.w3.org/1999/02/22-rdf-syntax-ns#";
    private static readonly XNamespace TestNamespace = "http://www.w3.org/2007/OWL/testOntology#";
    private static readonly XNamespace OwlNamespace = "http://www.w3.org/2002/07/owl#";

    // The manifest properties that carry an ontology as text: the prefix names the syntax and the suffix its role in the test case
    private static readonly (string Prefix, string Syntax)[] SyntaxPrefixes = { ("rdfXml", "RDFXML"), ("fs", "FUNCTIONAL") };

    /// <summary>
    /// Loads every test case of the given export, in the order of the file.
    /// </summary>
    internal static List<W3CTestCase> Load(string exportPath)
    {
        // The exports declare the rdf, owl and test namespaces as DTD entities: without expanding them no IRI of the file is complete
        XmlReaderSettings readerSettings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Parse, XmlResolver = null };
        using XmlReader reader = XmlReader.Create(exportPath, readerSettings);
        XElement root = XDocument.Load(reader).Root;

        // An imported ontology is a node of its own, which the test case names with test:importedOntology: it is looked up by its IRI
        Dictionary<string, XElement> nodesByIri = root.Elements()
                                                      .Where(node => node.Attribute(RdfNamespace + "about") != null)
                                                      .GroupBy(node => node.Attribute(RdfNamespace + "about").Value)
                                                      .ToDictionary(group => group.Key, group => group.First());

        // A test case denies a profile with a negative property assertion on test:profile, a node apart from the test case (Conformance 3.2.6):
        // a profile that the test case neither asserts nor denies is left unspecified
        ILookup<string, string> deniedProfilesByTestIri = root.Elements(OwlNamespace + "NegativePropertyAssertion")
                                                              .Where(assertionNode => assertionNode.Element(OwlNamespace + "assertionProperty")?.Attribute(RdfNamespace + "resource")?.Value == TestNamespace.NamespaceName + "profile")
                                                              .ToLookup(assertionNode => assertionNode.Element(OwlNamespace + "sourceIndividual").Attribute(RdfNamespace + "resource").Value,
                                                                        assertionNode => LocalName(assertionNode.Element(OwlNamespace + "targetIndividual").Attribute(RdfNamespace + "resource").Value));

        // Only the test:TestCase nodes are tests: the other nodes of the file are the ontologies they import and the vocabulary header
        return root.Elements(TestNamespace + "TestCase").Select(testNode => new W3CTestCase(
            testNode.Attribute(RdfNamespace + "about").Value,
            testNode.Element(TestNamespace + "identifier").Value,
            LocalName(testNode.Element(TestNamespace + "status")?.Attribute(RdfNamespace + "resource")?.Value),
            ResourceNames(testNode, RdfNamespace + "type"),
            ResourceNames(testNode, TestNamespace + "species"),
            ResourceNames(testNode, TestNamespace + "profile"),
            deniedProfilesByTestIri[testNode.Attribute(RdfNamespace + "about").Value].ToHashSet(),
            ResourceNames(testNode, TestNamespace + "semantics"),
            ResourceNames(testNode, TestNamespace + "normativeSyntax"),
            Documents(testNode, "PremiseOntology"),
            Documents(testNode, "ConclusionOntology"),
            Documents(testNode, "NonConclusionOntology"),
            testNode.Elements(TestNamespace + "importedOntology")
                    .SelectMany(importNode => Documents(nodesByIri[importNode.Attribute(RdfNamespace + "resource").Value], "InputOntology"))
                    .ToList())).ToList();

        #region Utilities
        // Gives the local names of the resources that the node links with the given property: the test ontology keeps every name after its '#'
        static HashSet<string> ResourceNames(XElement node, XName property)
            => node.Elements(property).Select(element => LocalName(element.Attribute(RdfNamespace + "resource")?.Value)).ToHashSet();

        // Gives the ontologies that the node carries as text in the given role, in any syntax
        static List<W3COntologyDocument> Documents(XElement node, string role)
            => SyntaxPrefixes.SelectMany(syntaxPrefix => node.Elements(TestNamespace + (syntaxPrefix.Prefix + role))
                                                              .Select(element => new W3COntologyDocument(syntaxPrefix.Syntax, element.Value)))
                             .ToList();

        // Cuts an IRI of the test ontology down to the name after its '#': a missing value stays null
        static string LocalName(string iri)
            => iri?.Substring(iri.LastIndexOf('#') + 1);
        #endregion
    }
}
