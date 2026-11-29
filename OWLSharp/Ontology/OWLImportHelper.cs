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
using System.Collections.Generic;
using System.Linq;
using System.Threading;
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
        /// Singleton cache of imported ontologies
        /// </summary>
        internal static readonly Dictionary<string, (OWLOntology Ontology, DateTime ExpireTimestamp)> OntologyCache
            = new Dictionary<string, (OWLOntology, DateTime)>();

        /// <summary>
        /// Semaphore to control exclusive access to the cache of imported ontologies
        /// </summary>
        private static readonly SemaphoreSlim OntologyCacheSemaphore = new SemaphoreSlim(1);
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
                    //Collects the keys of the documents that the given ontology declares owl:incompatibleWith
                    List<string> CollectProhibitions(OWLOntology annotatedOntology)
                    {
                        //The keys of the forbidden documents in the order they are declared
                        List<string> prohibitedKeys = new List<string>();
                        foreach (OWLAnnotation annotation in annotatedOntology.Annotations)
                        {
                            //Only the owl:incompatibleWith annotations state a prohibition
                            if (!string.Equals(annotation.AnnotationProperty?.GetIRI().ToString(), RDFVocabulary.OWL.INCOMPATIBLE_WITH.ToString(), StringComparison.Ordinal))
                                continue;

                            //The value is an IRI (full or abbreviated): a literal or anonymous value forbids no document
                            string prohibitedIRI = annotation.ValueIRI;
                            if (prohibitedIRI == null && annotation.ValueAbbreviatedIRI != null)
                                prohibitedIRI = string.Concat(annotation.ValueAbbreviatedIRI.Namespace, annotation.ValueAbbreviatedIRI.Name);
                            if (prohibitedIRI == null)
                                continue;

                            //The prohibition is compared with the keys of the documents: a value that is no absolute Uri keeps its own spelling
                            prohibitedKeys.Add(Uri.TryCreate(prohibitedIRI, UriKind.Absolute, out Uri prohibitedUri) ? prohibitedUri.ToString() : prohibitedIRI);
                        }
                        return prohibitedKeys;
                    }

                    //Collects the given documents reachable from the given keys through their imports (each once) starting with the first given key
                    List<(string IRI, OWLOntology Ontology)> CollectImportClosure(IEnumerable<string> documentKeys, IDictionary<string, OWLOntology> documents)
                    {
                        //The collected documents in the order they are visited
                        List<(string IRI, OWLOntology Ontology)> importClosure = new List<(string IRI, OWLOntology Ontology)>();

                        //A document met twice (diamond imports or cycles) is collected once
                        HashSet<string> visitedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                        //The documents still to visit: a stack keeps the visit depth-first after the given order
                        Stack<string> pendingKeys = new Stack<string>(documentKeys.Reverse());
                        while (pendingKeys.Count > 0)
                        {
                            //A document met before or not among the given ones is skipped
                            string pendingKey = pendingKeys.Pop();
                            if (!visitedKeys.Add(pendingKey) || !documents.TryGetValue(pendingKey, out OWLOntology document))
                                continue;
                            importClosure.Add((pendingKey, document));

                            //The imports of the document are visited right after it (in declaration order)
                            foreach (OWLImport documentImport in Enumerable.Reverse(document.Imports))
                                pendingKeys.Push(new Uri(documentImport.IRI).ToString());
                        }
                        return importClosure;
                    }

                    //Puts in the cache the document and every accepted document it imports (directly or not, at any depth) and returns them in the order they were reached
                    async Task<List<(string IRI, OWLOntology Ontology)>> LoadImportClosureAsync(string documentKey, IDictionary<string, string> rootProhibitions)
                    {
                        #region Phase 1: fetch
                        //Every document met by the walk (cached or fetched) with the ontology that holds its own declarations
                        Dictionary<string, OWLOntology> visitedDocuments = new Dictionary<string, OWLOntology>();

                        //The documents read from the network: an RDF one keeps its graph for the parse against the declarations of its closure
                        Dictionary<string, RDFGraph> fetchedGraphs = new Dictionary<string, RDFGraph>();
                        HashSet<string> fetchedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                        //The closure is walked breadth-first with no recursion, so that its depth is unbounded and a cycle is met only once
                        HashSet<string> visitedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        Queue<string> pendingKeys = new Queue<string>();
                        pendingKeys.Enqueue(documentKey);
                        while (pendingKeys.Count > 0)
                        {
                            //A document met before is skipped
                            string pendingKey = pendingKeys.Dequeue();
                            if (!visitedKeys.Add(pendingKey))
                                continue;

                            //A document that the working ontology forbids is not read: it can never be part of the closure
                            if (rootProhibitions.TryGetValue(pendingKey, out string rootForbidder))
                            {
                                OWLEvents.RaiseWarning($"Import of {pendingKey} is excluded because {rootForbidder} declares it owl:incompatibleWith");
                                continue;
                            }

                            //A valid cache entry spares the read of the document, an expired one is dropped so that the document is read again
                            OWLOntology documentOntology = null;
                            if (!await OntologyCacheSemaphore.WaitAsync(timeoutMilliseconds))
                                throw new OWLException($"could not get exclusive access to the cache of imported ontologies within the given timeout ({timeoutMilliseconds} milliseconds)");
                            try
                            {
                                if (OntologyCache.TryGetValue(pendingKey, out (OWLOntology Ontology, DateTime ExpireTimestamp) cacheEntry))
                                {
                                    if (cacheEntry.ExpireTimestamp < DateTime.UtcNow)
                                        OntologyCache.Remove(pendingKey);
                                    else
                                        documentOntology = cacheEntry.Ontology;
                                }
                            }
                            finally
                            {
                                OntologyCacheSemaphore.Release();
                            }

                            //The document is read without holding the semaphore, so that the network never blocks the cache
                            if (documentOntology == null)
                            {
                                (OWLOntology nativeOntology, RDFGraph documentGraph) = await OWLOntology.ReadFromUriAsync(new Uri(pendingKey), timeoutMilliseconds);

                                //An RDF document is parsed once on its own: its declarations come from its own typing triples only
                                documentOntology = nativeOntology ?? await OWLOntology.FromRDFGraphAsync(documentGraph);
                                if (documentGraph != null)
                                    fetchedGraphs[pendingKey] = documentGraph;
                                fetchedKeys.Add(pendingKey);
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
                        Dictionary<string, string> prohibitions = new Dictionary<string, string>(rootProhibitions, StringComparer.OrdinalIgnoreCase);
                        foreach (KeyValuePair<string, OWLOntology> visitedDocument in visitedDocuments)
                            foreach (string prohibitedKey in CollectProhibitions(visitedDocument.Value))
                                if (!prohibitions.ContainsKey(prohibitedKey))
                                    prohibitions[prohibitedKey] = visitedDocument.Value.IRI;

                        //The ontology series already in the closure with the key of the document that represents each one:
                        //the working ontology is the first member of its own series
                        Dictionary<string, string> acceptedSeries = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        if (!string.IsNullOrWhiteSpace(ontology.IRI))
                            acceptedSeries[Uri.TryCreate(ontology.IRI, UriKind.Absolute, out Uri rootUri) ? rootUri.ToString() : ontology.IRI] = ontology.IRI;

                        //The closure is walked again breadth-first from the requested document, so that the nearest version of a series wins
                        Dictionary<string, OWLOntology> acceptedDocuments = new Dictionary<string, OWLOntology>();
                        List<string> acceptedKeys = new List<string>();
                        HashSet<string> walkedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        Queue<string> walkingKeys = new Queue<string>();
                        walkingKeys.Enqueue(documentKey);
                        while (walkingKeys.Count > 0)
                        {
                            //A document met before is skipped, as is one that the working ontology forbids and that was therefore never read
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

                            //A second document of a series already in the closure is excluded whatever its version IRI, since it would duplicate or contradict the first one
                            //(a document without ontology IRI belongs to no series)
                            string seriesKey = string.IsNullOrWhiteSpace(walkingDocument.IRI) ? null : new Uri(walkingDocument.IRI).ToString();
                            if (seriesKey != null && acceptedSeries.TryGetValue(seriesKey, out string winnerKey))
                            {
                                OWLEvents.RaiseWarning($"Import of {walkingKey} is excluded because the import closure already holds the ontology {walkingDocument.IRI} from {winnerKey}");
                                continue;
                            }

                            //The document is accepted: it represents its series and its imports are walked after those of the documents nearer to the working ontology
                            if (seriesKey != null)
                                acceptedSeries[seriesKey] = walkingKey;
                            acceptedDocuments[walkingKey] = walkingDocument;
                            acceptedKeys.Add(walkingKey);
                            foreach (OWLImport walkingImport in walkingDocument.Imports)
                                walkingKeys.Enqueue(new Uri(walkingImport.IRI).ToString());
                        }
                        #endregion

                        #region Phase 2: parse against the declarations of the closure
                        //Every fetched RDF document of the accepted closure is parsed again with the declarations of its own import closure (CP 3.1):
                        //those come from the first parses only, so that the order of the parses does not matter even inside a cycle
                        List<(string IRI, OWLOntology Ontology)> finalDocuments = new List<(string IRI, OWLOntology Ontology)>();
                        foreach (string acceptedKey in acceptedKeys)
                        {
                            //A cached document is already final, an OWL2 one carries the kind of every entity in the axiom itself
                            OWLOntology finalOntology = acceptedDocuments[acceptedKey];
                            if (fetchedGraphs.TryGetValue(acceptedKey, out RDFGraph documentGraph))
                            {
                                //The loader recognizes entities by their typing triples: the declarations of the closure are given to it in that form,
                                //leaving out the document itself (a cycle may bring it back) and the triples it already states
                                RDFGraph seedGraph = new RDFGraph();
                                foreach ((string closureKey, OWLOntology closureOntology) in CollectImportClosure(finalOntology.Imports.Select(documentImport => new Uri(documentImport.IRI).ToString()), acceptedDocuments))
                                    if (!string.Equals(closureKey, acceptedKey, StringComparison.OrdinalIgnoreCase))
                                        foreach (OWLDeclaration closureDeclaration in closureOntology.DeclarationAxioms)
                                            foreach (RDFTriple typingTriple in closureDeclaration.Entity.ToRDFGraph())
                                                if (!documentGraph.ContainsTriple(typingTriple))
                                                    seedGraph.AddTriple(typingTriple);

                                //A document that the closure adds nothing to keeps its first parse; otherwise the declarations born from the seed
                                //are removed after the parse, since they belong to the imported documents and the cache keeps each document as it is
                                if (seedGraph.TriplesCount > 0)
                                {
                                    finalOntology = await OWLOntology.FromRDFGraphAsync(documentGraph.UnionWith(seedGraph));
                                    finalOntology.DeclarationAxioms.RemoveAll(declaration => declaration.Entity.ToRDFGraph().Any(typingTriple => seedGraph.ContainsTriple(typingTriple)));
                                }
                            }
                            finalDocuments.Add((acceptedKey, finalOntology));
                        }
                        #endregion

                        #region Phase 3: cache
                        //Only the fetched documents of the accepted closure are cached: one outside it was parsed with an incomplete closure.
                        //The indexer replaces an entry that a concurrent load of the same document may have stored in the meantime
                        if (!await OntologyCacheSemaphore.WaitAsync(timeoutMilliseconds))
                            throw new OWLException($"could not get exclusive access to the cache of imported ontologies within the given timeout ({timeoutMilliseconds} milliseconds)");
                        try
                        {
                            foreach ((string finalKey, OWLOntology finalOntology) in finalDocuments)
                                if (fetchedKeys.Contains(finalKey))
                                    OntologyCache[finalKey] = (finalOntology, DateTime.UtcNow.AddMilliseconds(cacheMilliseconds));
                        }
                        finally
                        {
                            OntologyCacheSemaphore.Release();
                        }
                        #endregion

                        //The accepted documents travel with their ontologies, so that the merge does not depend on entries that a concurrent load may expire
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
                        //the check runs under the semaphore since concurrent resolutions share the same set of merged documents
                        bool isAlreadyMerged;
                        if (!await OntologyCacheSemaphore.WaitAsync(timeoutMilliseconds))
                            throw new OWLException($"could not get exclusive access to the cache of imported ontologies within the given timeout ({timeoutMilliseconds} milliseconds)");
                        try
                        {
                            isAlreadyMerged = mergedIRIs.Contains(requestedKey);
                        }
                        finally
                        {
                            OntologyCacheSemaphore.Release();
                        }
                        if (isAlreadyMerged)
                            return;

                        //The documents that the working ontology declares owl:incompatibleWith can never belong to its closure: a requested one is not even read
                        Dictionary<string, string> rootProhibitions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        foreach (string prohibitedKey in CollectProhibitions(ontology))
                            if (!rootProhibitions.ContainsKey(prohibitedKey))
                                rootProhibitions[prohibitedKey] = ontology.IRI;
                        if (rootProhibitions.ContainsKey(requestedKey))
                        {
                            OWLEvents.RaiseWarning($"Import of {requestedKey} is excluded because {ontology.IRI} declares it owl:incompatibleWith");
                            return;
                        }

                        //The document and its whole import closure are loaded before anything is merged: the excluded documents are left out
                        List<(string IRI, OWLOntology Ontology)> loadedDocuments = await LoadImportClosureAsync(requestedKey, rootProhibitions);

                        //The accepted documents are merged under the semaphore since the working ontology and the set of merged documents are shared
                        if (!await OntologyCacheSemaphore.WaitAsync(timeoutMilliseconds))
                            throw new OWLException($"could not get exclusive access to the cache of imported ontologies within the given timeout ({timeoutMilliseconds} milliseconds)");
                        try
                        {
                            //Only the requested document becomes an import directive of the working ontology, the others are reached through it
                            //(it is missing from the accepted ones when an ontology of its closure forbids it)
                            if (shouldCollectImport && loadedDocuments.Count > 0)
                                ontology.Imports.Add(new OWLImport(new RDFResource(loadedDocuments[0].Ontology.IRI)));

                            //A document merged earlier in this resolution (diamond imports) brings its axioms only once
                            foreach ((string loadedKey, OWLOntology loadedOntology) in loadedDocuments)
                                if (mergedIRIs.Add(loadedKey))
                                    MergeImportedOntology(loadedOntology);
                        }
                        finally
                        {
                            OntologyCacheSemaphore.Release();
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