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


using RDFSharp.Model;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLImportHelper simplifies OWLImport directive modeling with a set of facilities
    /// </summary>
    public static class OWLImportHelper
    {
        #region Properties
        /// <summary>
        /// Singleton cache of imported ontologies, shared by concurrent imports
        /// </summary>
        internal static readonly ConcurrentDictionary<string, (OWLOntology Ontology, DateTime ExpireTimestamp)> OntologyCache
            = new ConcurrentDictionary<string, (OWLOntology, DateTime)>();
        #endregion

        #region Methods
        /// <summary>
        /// Tries to import the ontology at the given IRI, with its whole import closure, into the given working ontology.
        /// In case of success, it also caches the retrieved ontologies for the specified amount of milliseconds.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task ImportAsync(this OWLOntology ontology, Uri ontologyIRI, int timeoutMilliseconds=20000, int cacheMilliseconds=3600000)
            => ImportClosureAsync(ontology, new[] { ontologyIRI }, timeoutMilliseconds, cacheMilliseconds, true);

        /// <summary>
        /// Tries to resolve each OWLImport directive found in the given ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task ResolveImportsAsync(this OWLOntology ontology, int timeoutMilliseconds=20000, int cacheMilliseconds=3600000)
        {
            if (ontology == null || ontology.Imports.Count == 0)
                return Task.CompletedTask;

            //The import directives are already there: all of them start one closure, so that its exclusions hold across the direct imports
            return ImportClosureAsync(ontology, ontology.Imports.Select(import => new Uri(import.IRI)).ToList(), timeoutMilliseconds, cacheMilliseconds, false);
        }

        /// <summary>
        /// Imports the ontologies at the given IRIs together with their whole import closure into the working ontology.
        /// </summary>
        private static Task ImportClosureAsync(OWLOntology ontology, IEnumerable<Uri> requestedUris, int timeoutMilliseconds, int cacheMilliseconds, bool shouldCollectImport)
            => Task.Run(async () =>
                {
                    #region Guards
                    if (ontology == null)
                        throw new OWLException($"Cannot import ontology because given '{nameof(ontology)}' parameter is null");
                    if (requestedUris.Any(requestedUri => requestedUri == null))
                        throw new OWLException("Cannot import ontology because a requested IRI is null");
                    #endregion

                    #region Utilities
                    //Collects the IRIs that the given ontology declares owl:incompatibleWith, each with the ontology forbidding it (a literal or anonymous value forbids nothing)
                    IEnumerable<(string ForbiddenIRI, string ForbidderIRI)> CollectForbiddenIRIs(OWLOntology forbidderOntology)
                        => forbidderOntology.Annotations
                            .Where(annotation => string.Equals(annotation.AnnotationProperty?.GetIRI().ToString(), RDFVocabulary.OWL.INCOMPATIBLE_WITH.ToString(), StringComparison.Ordinal))
                            .Select(annotation => annotation.ValueIRI ?? (annotation.ValueAbbreviatedIRI == null ? null : string.Concat(annotation.ValueAbbreviatedIRI.Namespace, annotation.ValueAbbreviatedIRI.Name)))
                            .Where(forbiddenIRI => forbiddenIRI != null)
                            .Select(forbiddenIRI => (Uri.TryCreate(forbiddenIRI, UriKind.Absolute, out Uri forbiddenUri) ? forbiddenUri.ToString() : forbiddenIRI, forbidderOntology.IRI));

                    //Collects the given ontologies reachable from the given import IRIs through their own imports (each once, depth-first in declaration order)
                    List<(string IRI, OWLOntology Ontology)> CollectImportClosure(IEnumerable<string> importIRIs, IDictionary<string, OWLOntology> availableOntologies)
                    {
                        List<(string IRI, OWLOntology Ontology)> reachedOntologies = new List<(string IRI, OWLOntology Ontology)>();
                        HashSet<string> reachedIRIs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        Stack<string> importsToReach = new Stack<string>(importIRIs.Reverse());
                        while (importsToReach.Count > 0)
                        {
                            //A document reached before (diamond imports or cycles) or not available is skipped
                            string importIRI = importsToReach.Pop();
                            if (!reachedIRIs.Add(importIRI) || !availableOntologies.TryGetValue(importIRI, out OWLOntology importedOntology))
                                continue;
                            reachedOntologies.Add((importIRI, importedOntology));

                            //The imports of the document are reached right after it
                            foreach (OWLImport nestedImport in Enumerable.Reverse(importedOntology.Imports))
                                importsToReach.Push(new Uri(nestedImport.IRI).ToString());
                        }
                        return reachedOntologies;
                    }

                    //Caches the requested documents and every accepted document they import (directly or not, at any depth) and returns them in the order they were reached
                    async Task<List<(string IRI, OWLOntology Ontology)>> LoadImportClosureAsync(List<string> requestedIRIs)
                    {
                        #region Phase 1: fetch
                        //A document that the working ontology forbids can never be part of its closure: it is not even read
                        HashSet<string> forbiddenByWorkingOntology = new HashSet<string>(CollectForbiddenIRIs(ontology).Select(prohibition => prohibition.ForbiddenIRI), StringComparer.OrdinalIgnoreCase);

                        //Every document of the closure with the ontology holding its own declarations; a downloaded one also keeps its graph (null for an OWL2 document)
                        Dictionary<string, OWLOntology> closureOntologies = new Dictionary<string, OWLOntology>();
                        Dictionary<string, RDFGraph> downloadedGraphs = new Dictionary<string, RDFGraph>();

                        //The closure is walked breadth-first with no recursion, so that its depth is unbounded and a cycle is met only once:
                        //the working ontology counts as met, so that a self-import or a cycle back to it reads nothing
                        HashSet<string> metIRIs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        if (Uri.TryCreate(ontology.IRI, UriKind.Absolute, out Uri workingUri))
                            metIRIs.Add(workingUri.ToString());
                        Queue<string> documentsToFetch = new Queue<string>(requestedIRIs);
                        while (documentsToFetch.Count > 0)
                        {
                            string documentIRI = documentsToFetch.Dequeue();
                            if (!metIRIs.Add(documentIRI))
                                continue;
                            if (forbiddenByWorkingOntology.Contains(documentIRI))
                            {
                                OWLEvents.RaiseWarning($"Import of {documentIRI} is excluded because {ontology.IRI} declares it owl:incompatibleWith");
                                continue;
                            }

                            //A valid cache entry spares the download of the document (an expired one is replaced when the document is cached again)
                            OWLOntology documentOntology = OntologyCache.TryGetValue(documentIRI, out (OWLOntology Ontology, DateTime ExpireTimestamp) cacheEntry)
                                                            && cacheEntry.ExpireTimestamp >= DateTime.UtcNow ? cacheEntry.Ontology : null;
                            if (documentOntology == null)
                            {
                                //An RDF document is parsed once on its own: its declarations come from its own typing triples only
                                (OWLOntology owl2Ontology, RDFGraph rdfGraph) = await OWLOntology.ReadFromUriAsync(new Uri(documentIRI), timeoutMilliseconds);
                                documentOntology = owl2Ontology ?? await OWLOntology.FromRDFGraphAsync(rdfGraph);
                                downloadedGraphs[documentIRI] = rdfGraph;
                            }
                            closureOntologies[documentIRI] = documentOntology;

                            //The imports extend the closure: those of a cached document too, since each of them may have expired on its own
                            foreach (OWLImport documentImport in documentOntology.Imports)
                                documentsToFetch.Enqueue(new Uri(documentImport.IRI).ToString());
                        }
                        #endregion

                        #region Selection: incompatible ontologies and versions of the same series
                        //The prohibitions of the working ontology and of every document of the closure count together (even those of a document that ends up excluded),
                        //so that the outcome does not depend on the order of the imports
                        Dictionary<string, string> forbidderOfIRI = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        foreach ((string forbiddenIRI, string forbidderIRI) in closureOntologies.Values.Prepend(ontology).SelectMany(CollectForbiddenIRIs))
                            if (!forbidderOfIRI.ContainsKey(forbiddenIRI))
                                forbidderOfIRI[forbiddenIRI] = forbidderIRI;

                        //Each ontology series of the closure with the document representing it: the working ontology represents its own
                        Dictionary<string, string> representativeOfSeries = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        if (workingUri != null)
                            representativeOfSeries[workingUri.ToString()] = ontology.IRI;

                        //The closure is walked again breadth-first from the requested documents, so that the nearest version of a series wins
                        Dictionary<string, OWLOntology> acceptedOntologies = new Dictionary<string, OWLOntology>();
                        List<string> acceptedIRIs = new List<string>();
                        HashSet<string> examinedIRIs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        Queue<string> candidatesToExamine = new Queue<string>(requestedIRIs);
                        while (candidatesToExamine.Count > 0)
                        {
                            //A document examined before, like one that was never read (the working ontology or one it forbids), is skipped
                            string candidateIRI = candidatesToExamine.Dequeue();
                            if (!examinedIRIs.Add(candidateIRI) || !closureOntologies.TryGetValue(candidateIRI, out OWLOntology candidateOntology))
                                continue;

                            //A document is forbidden by its own IRI as well as by its ontology IRI or its version IRI: it is neither merged nor followed
                            if (forbidderOfIRI.TryGetValue(candidateIRI, out string candidateForbidderIRI)
                                 || (!string.IsNullOrWhiteSpace(candidateOntology.IRI) && forbidderOfIRI.TryGetValue(new Uri(candidateOntology.IRI).ToString(), out candidateForbidderIRI))
                                 || (candidateOntology.VersionIRI != null && forbidderOfIRI.TryGetValue(new Uri(candidateOntology.VersionIRI).ToString(), out candidateForbidderIRI)))
                            {
                                OWLEvents.RaiseWarning($"Import of {candidateIRI} is excluded because {candidateForbidderIRI} declares it owl:incompatibleWith");
                                continue;
                            }

                            //A second document of a series already in the closure would duplicate or contradict the first one, whatever its version IRI
                            //(a document without ontology IRI belongs to no series)
                            string seriesIRI = string.IsNullOrWhiteSpace(candidateOntology.IRI) ? null : new Uri(candidateOntology.IRI).ToString();
                            if (seriesIRI != null && representativeOfSeries.TryGetValue(seriesIRI, out string representativeIRI))
                            {
                                OWLEvents.RaiseWarning($"Import of {candidateIRI} is excluded because the import closure already holds the ontology {candidateOntology.IRI} from {representativeIRI}");
                                continue;
                            }

                            //The accepted document represents its series and its imports are examined after those of the documents nearer to the working ontology
                            if (seriesIRI != null)
                                representativeOfSeries[seriesIRI] = candidateIRI;
                            acceptedOntologies[candidateIRI] = candidateOntology;
                            acceptedIRIs.Add(candidateIRI);
                            foreach (OWLImport candidateImport in candidateOntology.Imports)
                                candidatesToExamine.Enqueue(new Uri(candidateImport.IRI).ToString());
                        }
                        #endregion

                        #region Phase 2: parse against the declarations of the closure, then cache
                        List<(string IRI, OWLOntology Ontology)> loadedOntologies = new List<(string IRI, OWLOntology Ontology)>();
                        foreach (string acceptedIRI in acceptedIRIs)
                        {
                            //A cached document is already final, an OWL2 one carries the kind of every entity in the axiom itself
                            OWLOntology loadedOntology = acceptedOntologies[acceptedIRI];
                            if (downloadedGraphs.TryGetValue(acceptedIRI, out RDFGraph rdfGraph) && rdfGraph != null)
                            {
                                //An RDF document is parsed with the declarations of its own import closure (CP 3.1), given to the loader as typing triples:
                                //they come from the first parses, so the order of the parses does not matter even inside a cycle
                                //(the document itself is left out since a cycle may bring it back, as are the triples it already states)
                                RDFGraph importedDeclarationsGraph = new RDFGraph(CollectImportClosure(loadedOntology.Imports.Select(documentImport => new Uri(documentImport.IRI).ToString()), acceptedOntologies)
                                                                                    .Where(importedDocument => !string.Equals(importedDocument.IRI, acceptedIRI, StringComparison.OrdinalIgnoreCase))
                                                                                    .SelectMany(importedDocument => importedDocument.Ontology.DeclarationAxioms)
                                                                                    .SelectMany(importedDeclaration => importedDeclaration.Entity.ToRDFGraph())
                                                                                    .Where(declarationTriple => !rdfGraph.ContainsTriple(declarationTriple))
                                                                                    .ToList());

                                //The declarations born from the imported ones belong to the imported documents: they are removed, so that the cache keeps each document as it is
                                if (importedDeclarationsGraph.TriplesCount > 0)
                                {
                                    loadedOntology = await OWLOntology.FromRDFGraphAsync(rdfGraph.UnionWith(importedDeclarationsGraph));
                                    loadedOntology.DeclarationAxioms.RemoveAll(declaration => declaration.Entity.ToRDFGraph().Any(declarationTriple => importedDeclarationsGraph.ContainsTriple(declarationTriple)));
                                }
                            }

                            //Only the downloaded documents of the accepted closure are cached: one outside it was parsed with an incomplete closure
                            if (downloadedGraphs.ContainsKey(acceptedIRI))
                                OntologyCache[acceptedIRI] = (loadedOntology, DateTime.UtcNow.AddMilliseconds(cacheMilliseconds));
                            loadedOntologies.Add((acceptedIRI, loadedOntology));
                        }
                        #endregion

                        //The accepted documents travel with their ontologies, so that the merge does not depend on cache entries that may expire meanwhile
                        return loadedOntologies;
                    }
                    #endregion

                    try
                    {
                        //The requested documents are known by the normalized form of their IRI, so that every spelling of one meets the same cache entry
                        List<string> requestedIRIs = requestedUris.Select(requestedUri => new Uri(requestedUri.ToString()).ToString())
                                                                  .Distinct(StringComparer.OrdinalIgnoreCase)
                                                                  .ToList();

                        //The whole closure is loaded before anything is merged: a failure leaves the working ontology untouched
                        List<(string IRI, OWLOntology Ontology)> loadedOntologies = await LoadImportClosureAsync(requestedIRIs);

                        //The requested document becomes an import directive of the working ontology, the others are reached through it
                        //(it is not the first loaded one when the closure excludes it)
                        if (shouldCollectImport && loadedOntologies.Count > 0 && string.Equals(loadedOntologies[0].IRI, requestedIRIs[0], StringComparison.OrdinalIgnoreCase))
                            ontology.Imports.Add(new OWLImport(new RDFResource(loadedOntologies[0].Ontology.IRI)));

                        //Every loaded document brings its prefixes, its axioms and its rules into the working ontology, marked as imported
                        foreach ((string _, OWLOntology importedOntology) in loadedOntologies)
                        {
                            //A prefix of the working ontology wins over an imported one with the same name
                            importedOntology.Prefixes.ForEach(importedPrefix =>
                            {
                                if (!ontology.Prefixes.Any(prefix => string.Equals(prefix.Name, importedPrefix.Name, StringComparison.OrdinalIgnoreCase)))
                                    ontology.Prefixes.Add(importedPrefix);
                            });

                            //Axioms
                            importedOntology.DeclarationAxioms.ForEach(ax => { ax.IsImport=true; ontology.DeclarationAxioms.Add(ax); });
                            importedOntology.ClassAxioms.ForEach(ax => { ax.IsImport=true; ontology.ClassAxioms.Add(ax); });
                            importedOntology.ObjectPropertyAxioms.ForEach(ax => { ax.IsImport=true; ontology.ObjectPropertyAxioms.Add(ax); });
                            importedOntology.DataPropertyAxioms.ForEach(ax => { ax.IsImport=true; ontology.DataPropertyAxioms.Add(ax); });
                            importedOntology.DatatypeDefinitionAxioms.ForEach(ax => { ax.IsImport=true; ontology.DatatypeDefinitionAxioms.Add(ax); });
                            importedOntology.KeyAxioms.ForEach(ax => { ax.IsImport=true; ontology.KeyAxioms.Add(ax); });
                            importedOntology.AssertionAxioms.ForEach(ax => { ax.IsImport=true; ontology.AssertionAxioms.Add(ax); });
                            importedOntology.AnnotationAxioms.ForEach(ax => { ax.IsImport=true; ontology.AnnotationAxioms.Add(ax); });

                            //Rules
                            importedOntology.Rules.ForEach(rl => { rl.IsImport=true; ontology.Rules.Add(rl); });
                        }
                    }
                    catch (Exception ex)
                    {
                        throw new OWLException($"Cannot import ontology because: {ex.Message}", ex);
                    }
                });
        #endregion
    }
}
