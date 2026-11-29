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

#if !NET8_0_OR_GREATER
using Dasync.Collections;
#endif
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
        /// Tries to import the ontology at the given IRI into the given working ontology.
        /// In case of success, it also caches the retrieved ontology for the specified amount of milliseconds.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task ImportAsync(this OWLOntology ontology, Uri ontologyIRI, int timeoutMilliseconds=20000, int cacheMilliseconds=3600000)
            => ImportAsync(ontology, ontologyIRI, timeoutMilliseconds, cacheMilliseconds, true, null);

        /// <summary>
        /// Imports the ontology at the given IRI together with the ontologies of its import closure into the working ontology.
        /// </summary>
        private static Task ImportAsync(OWLOntology ontology, Uri ontologyIRI, int timeoutMilliseconds, int cacheMilliseconds, bool shouldCollectImport, HashSet<string> mergedIRIs)
            => Task.Run(async () =>
                {
                    #region Guards
                    if (ontology == null)
                        throw new OWLException($"Cannot import ontology because given '{nameof(ontology)}' parameter is null");
                    if (ontologyIRI == null)
                        throw new OWLException($"Cannot import ontology because given '{nameof(ontologyIRI)}' parameter is null");
                    #endregion

                    #region Utilities
                    //Collects the keys of the documents that the given ontology declares owl:incompatibleWith (a literal or anonymous value forbids none)
                    IEnumerable<(string Key, string ForbidderIRI)> CollectProhibitions(OWLOntology annotatedOntology)
                        => annotatedOntology.Annotations
                            .Where(annotation => string.Equals(annotation.AnnotationProperty?.GetIRI().ToString(), RDFVocabulary.OWL.INCOMPATIBLE_WITH.ToString(), StringComparison.Ordinal))
                            .Select(annotation => annotation.ValueIRI ?? (annotation.ValueAbbreviatedIRI == null ? null : string.Concat(annotation.ValueAbbreviatedIRI.Namespace, annotation.ValueAbbreviatedIRI.Name)))
                            .Where(prohibitedIRI => prohibitedIRI != null)
                            .Select(prohibitedIRI => (Uri.TryCreate(prohibitedIRI, UriKind.Absolute, out Uri prohibitedUri) ? prohibitedUri.ToString() : prohibitedIRI, annotatedOntology.IRI));

                    //Collects the given documents reachable from the given keys through their imports (each once, depth-first in declaration order)
                    List<(string Key, OWLOntology Ontology)> CollectImportClosure(IEnumerable<string> documentKeys, IDictionary<string, OWLOntology> documents)
                    {
                        List<(string Key, OWLOntology Ontology)> importClosure = new List<(string Key, OWLOntology Ontology)>();
                        HashSet<string> visitedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        Stack<string> pendingKeys = new Stack<string>(documentKeys.Reverse());
                        while (pendingKeys.Count > 0)
                        {
                            //A document met before (diamond imports or cycles) or not among the given ones is skipped
                            string pendingKey = pendingKeys.Pop();
                            if (!visitedKeys.Add(pendingKey) || !documents.TryGetValue(pendingKey, out OWLOntology document))
                                continue;
                            importClosure.Add((pendingKey, document));

                            //The imports of the document are visited right after it
                            foreach (OWLImport documentImport in Enumerable.Reverse(document.Imports))
                                pendingKeys.Push(new Uri(documentImport.IRI).ToString());
                        }
                        return importClosure;
                    }

                    //Caches the document and every accepted document it imports (directly or not, at any depth) and returns them in the order they were reached
                    async Task<List<(string Key, OWLOntology Ontology)>> LoadImportClosureAsync(string documentKey)
                    {
                        #region Phase 1: fetch
                        //A document that the working ontology forbids can never be part of its closure: it is not even read
                        HashSet<string> rootProhibitedKeys = new HashSet<string>(CollectProhibitions(ontology).Select(prohibition => prohibition.Key), StringComparer.OrdinalIgnoreCase);

                        //Every document met with the ontology holding its own declarations; each fetched one also keeps its graph (null for an OWL2 document)
                        Dictionary<string, OWLOntology> visitedDocuments = new Dictionary<string, OWLOntology>();
                        Dictionary<string, RDFGraph> fetchedGraphs = new Dictionary<string, RDFGraph>();

                        //The closure is walked breadth-first with no recursion, so that its depth is unbounded and a cycle is met only once
                        HashSet<string> visitedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        Queue<string> pendingKeys = new Queue<string>(new[] { documentKey });
                        while (pendingKeys.Count > 0)
                        {
                            string pendingKey = pendingKeys.Dequeue();
                            if (!visitedKeys.Add(pendingKey))
                                continue;
                            if (rootProhibitedKeys.Contains(pendingKey))
                            {
                                OWLEvents.RaiseWarning($"Import of {pendingKey} is excluded because {ontology.IRI} declares it owl:incompatibleWith");
                                continue;
                            }

                            //A valid cache entry spares the read of the document (an expired one is replaced when the document is cached again)
                            OWLOntology documentOntology = OntologyCache.TryGetValue(pendingKey, out (OWLOntology Ontology, DateTime ExpireTimestamp) cacheEntry)
                                                            && cacheEntry.ExpireTimestamp >= DateTime.UtcNow ? cacheEntry.Ontology : null;
                            if (documentOntology == null)
                            {
                                //An RDF document is parsed once on its own: its declarations come from its own typing triples only
                                (OWLOntology nativeOntology, RDFGraph documentGraph) = await OWLOntology.ReadFromUriAsync(new Uri(pendingKey), timeoutMilliseconds);
                                documentOntology = nativeOntology ?? await OWLOntology.FromRDFGraphAsync(documentGraph);
                                fetchedGraphs[pendingKey] = documentGraph;
                            }
                            visitedDocuments[pendingKey] = documentOntology;

                            //The imports extend the closure: those of a cached document too, since each of them may have expired on its own
                            foreach (OWLImport documentImport in documentOntology.Imports)
                                pendingKeys.Enqueue(new Uri(documentImport.IRI).ToString());
                        }
                        #endregion

                        #region Selection: incompatible ontologies and versions of the same series
                        //The prohibitions of the working ontology and of every document met count together (even those of a document that ends up excluded),
                        //so that the outcome does not depend on the order of the imports
                        Dictionary<string, string> prohibitions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        foreach ((string prohibitedKey, string forbidderIRI) in visitedDocuments.Values.Prepend(ontology).SelectMany(CollectProhibitions))
                            if (!prohibitions.ContainsKey(prohibitedKey))
                                prohibitions[prohibitedKey] = forbidderIRI;

                        //The ontology series already in the closure with the document representing each one: the working ontology is the first member of its own
                        Dictionary<string, string> acceptedSeries = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        if (!string.IsNullOrWhiteSpace(ontology.IRI))
                            acceptedSeries[Uri.TryCreate(ontology.IRI, UriKind.Absolute, out Uri rootUri) ? rootUri.ToString() : ontology.IRI] = ontology.IRI;

                        //The closure is walked again breadth-first from the requested document, so that the nearest version of a series wins
                        Dictionary<string, OWLOntology> acceptedDocuments = new Dictionary<string, OWLOntology>();
                        List<string> acceptedKeys = new List<string>();
                        HashSet<string> walkedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        Queue<string> walkingKeys = new Queue<string>(new[] { documentKey });
                        while (walkingKeys.Count > 0)
                        {
                            //A document met before, like one that the working ontology forbids and that was never read, is skipped
                            string walkingKey = walkingKeys.Dequeue();
                            if (!walkedKeys.Add(walkingKey) || !visitedDocuments.TryGetValue(walkingKey, out OWLOntology walkingDocument))
                                continue;

                            //A document is forbidden by its own key as well as by its ontology IRI or its version IRI: it is neither merged nor followed
                            if (prohibitions.TryGetValue(walkingKey, out string forbidderIRI)
                                 || (!string.IsNullOrWhiteSpace(walkingDocument.IRI) && prohibitions.TryGetValue(new Uri(walkingDocument.IRI).ToString(), out forbidderIRI))
                                 || (walkingDocument.VersionIRI != null && prohibitions.TryGetValue(new Uri(walkingDocument.VersionIRI).ToString(), out forbidderIRI)))
                            {
                                OWLEvents.RaiseWarning($"Import of {walkingKey} is excluded because {forbidderIRI} declares it owl:incompatibleWith");
                                continue;
                            }

                            //A second document of a series already in the closure would duplicate or contradict the first one, whatever its version IRI
                            //(a document without ontology IRI belongs to no series)
                            string seriesKey = string.IsNullOrWhiteSpace(walkingDocument.IRI) ? null : new Uri(walkingDocument.IRI).ToString();
                            if (seriesKey != null && acceptedSeries.TryGetValue(seriesKey, out string winnerKey))
                            {
                                OWLEvents.RaiseWarning($"Import of {walkingKey} is excluded because the import closure already holds the ontology {walkingDocument.IRI} from {winnerKey}");
                                continue;
                            }

                            //The accepted document represents its series and its imports are walked after those of the documents nearer to the working ontology
                            if (seriesKey != null)
                                acceptedSeries[seriesKey] = walkingKey;
                            acceptedDocuments[walkingKey] = walkingDocument;
                            acceptedKeys.Add(walkingKey);
                            foreach (OWLImport walkingImport in walkingDocument.Imports)
                                walkingKeys.Enqueue(new Uri(walkingImport.IRI).ToString());
                        }
                        #endregion

                        #region Phase 2: parse against the declarations of the closure, then cache
                        List<(string Key, OWLOntology Ontology)> finalDocuments = new List<(string Key, OWLOntology Ontology)>();
                        foreach (string acceptedKey in acceptedKeys)
                        {
                            //A cached document is already final, an OWL2 one carries the kind of every entity in the axiom itself
                            OWLOntology finalOntology = acceptedDocuments[acceptedKey];
                            if (fetchedGraphs.TryGetValue(acceptedKey, out RDFGraph documentGraph) && documentGraph != null)
                            {
                                //An RDF document is parsed with the declarations of its own import closure (CP 3.1), given to the loader as typing triples:
                                //they come from the first parses, so the order of the parses does not matter even inside a cycle
                                RDFGraph seedGraph = new RDFGraph();
                                foreach ((string closureKey, OWLOntology closureOntology) in CollectImportClosure(finalOntology.Imports.Select(documentImport => new Uri(documentImport.IRI).ToString()), acceptedDocuments))
                                    if (!string.Equals(closureKey, acceptedKey, StringComparison.OrdinalIgnoreCase))
                                        foreach (OWLDeclaration closureDeclaration in closureOntology.DeclarationAxioms)
                                            foreach (RDFTriple typingTriple in closureDeclaration.Entity.ToRDFGraph())
                                                if (!documentGraph.ContainsTriple(typingTriple))
                                                    seedGraph.AddTriple(typingTriple);

                                //The declarations born from the seed belong to the imported documents: they are removed, so that the cache keeps each document as it is
                                if (seedGraph.TriplesCount > 0)
                                {
                                    finalOntology = await OWLOntology.FromRDFGraphAsync(documentGraph.UnionWith(seedGraph));
                                    finalOntology.DeclarationAxioms.RemoveAll(declaration => declaration.Entity.ToRDFGraph().Any(typingTriple => seedGraph.ContainsTriple(typingTriple)));
                                }
                            }

                            //Only the fetched documents of the accepted closure are cached: one outside it was parsed with an incomplete closure
                            if (fetchedGraphs.ContainsKey(acceptedKey))
                                OntologyCache[acceptedKey] = (finalOntology, DateTime.UtcNow.AddMilliseconds(cacheMilliseconds));
                            finalDocuments.Add((acceptedKey, finalOntology));
                        }
                        #endregion

                        //The accepted documents travel with their ontologies, so that the merge does not depend on cache entries that may expire meanwhile
                        return finalDocuments;
                    }

                    //Merges the given imported ontology into the working ontology, marking everything it brings as imported
                    void MergeImportedOntology(OWLOntology importedOntology)
                    {
                        //Prefixes
                        importedOntology.Prefixes.ForEach(importingPrefix =>
                        {
                            if (!ontology.Prefixes.Any(prefix => string.Equals(prefix.Name, importingPrefix.Name, StringComparison.OrdinalIgnoreCase)))
                                ontology.Prefixes.Add(importingPrefix);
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
                    #endregion

                    //A top-level call starts a new resolution: the working ontology counts as already merged, so that a self-import merges nothing
                    if (mergedIRIs == null)
                        mergedIRIs = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ontology.IRI };

                    try
                    {
                        //The requested document is known by the normalized form of its IRI, so that every spelling of it meets the same cache entry
                        string requestedKey = new Uri(ontologyIRI.ToString()).ToString();

                        //A document already merged in this resolution (self-imports, duplicate entries, import cycles) needs no network access at all:
                        //the working ontology is locked since concurrent imports into it share it and the set of merged documents
                        lock (ontology)
                            if (mergedIRIs.Contains(requestedKey))
                                return;

                        //The document and its whole import closure are loaded before anything is merged: the excluded documents are left out
                        List<(string Key, OWLOntology Ontology)> loadedDocuments = await LoadImportClosureAsync(requestedKey);
                        lock (ontology)
                        {
                            //Only the requested document becomes an import directive of the working ontology, the others are reached through it
                            //(it is missing from the accepted ones when the closure forbids it)
                            if (shouldCollectImport && loadedDocuments.Count > 0)
                                ontology.Imports.Add(new OWLImport(new RDFResource(loadedDocuments[0].Ontology.IRI)));

                            //A document merged earlier in this resolution (diamond imports) brings its axioms only once
                            foreach ((string loadedKey, OWLOntology loadedOntology) in loadedDocuments)
                                if (mergedIRIs.Add(loadedKey))
                                    MergeImportedOntology(loadedOntology);
                        }
                    }
                    catch (Exception ex)
                    {
                        throw new OWLException($"Cannot import ontology from IRI {ontologyIRI} because: {ex.Message}", ex);
                    }
                });

        /// <summary>
        /// Tries to resolve each OWLImport directive found in the given ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task ResolveImportsAsync(this OWLOntology ontology, int timeoutMilliseconds=20000, int cacheMilliseconds=3600000)
            => Task.Run(async () =>
                {
                    if (ontology == null || ontology.Imports.Count == 0)
                        return;

                    //Initialize merged set with this ontology's own IRI to prevent self-imports,
                    //duplicate entries and import cycles from being merged more than once
                    HashSet<string> mergedIRIs = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ontology.IRI };

#if !NET8_0_OR_GREATER
                    await ontology.Imports.ParallelForEachAsync(async (import, _) =>
#else
                    await Parallel.ForEachAsync(ontology.Imports, async (import, _) =>
#endif
                        await ImportAsync(ontology, new Uri(import.IRI), timeoutMilliseconds, cacheMilliseconds, false, mergedIRIs));
                });
        #endregion
    }
}