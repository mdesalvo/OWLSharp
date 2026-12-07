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
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using OWLSharp.Reasoner;
using RDFSharp.Model;
using RDFSharp.Query;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLOntologyHelper simplifies ontology modeling and querying with a set of facilities
    /// </summary>
    public static class OWLOntologyHelper
    {
        #region Fields
        /// <summary>
        /// The annotation properties built into OWL2, which every ontology declares implicitly
        /// </summary>
        /// <remarks>OWL2 Structural Specification, section 5.5 lists them and section 5.8 (Table 5) declares them in every ontology.</remarks>
        internal static readonly RDFResource[] BuiltInAnnotationProperties = {
            RDFVocabulary.OWL.BACKWARD_COMPATIBLE_WITH,
            RDFVocabulary.OWL.INCOMPATIBLE_WITH,
            RDFVocabulary.OWL.PRIOR_VERSION,
            RDFVocabulary.OWL.VERSION_INFO,
            RDFVocabulary.OWL.DEPRECATED,
            RDFVocabulary.RDFS.COMMENT,
            RDFVocabulary.RDFS.LABEL,
            RDFVocabulary.RDFS.SEE_ALSO,
            RDFVocabulary.RDFS.IS_DEFINED_BY
        };

        /// <summary>
        /// The datatypes of the OWL2 datatype map (with rdfs:Literal), which every ontology declares implicitly
        /// </summary>
        /// <remarks>OWL2 Structural Specification, section 4 lists them and section 5.8 (Table 5) declares them in every ontology.</remarks>
        internal static readonly RDFResource[] BuiltInDatatypes = {
            RDFVocabulary.RDFS.LITERAL,
            RDFVocabulary.OWL.REAL,
            new RDFResource($"{RDFVocabulary.OWL.BASE_URI}rational"),
            RDFVocabulary.RDF.PLAIN_LITERAL,
            RDFVocabulary.RDF.XML_LITERAL,
            RDFVocabulary.XSD.DECIMAL,
            RDFVocabulary.XSD.INTEGER,
            RDFVocabulary.XSD.NON_NEGATIVE_INTEGER,
            RDFVocabulary.XSD.NON_POSITIVE_INTEGER,
            RDFVocabulary.XSD.POSITIVE_INTEGER,
            RDFVocabulary.XSD.NEGATIVE_INTEGER,
            RDFVocabulary.XSD.LONG,
            RDFVocabulary.XSD.INT,
            RDFVocabulary.XSD.SHORT,
            RDFVocabulary.XSD.BYTE,
            RDFVocabulary.XSD.UNSIGNED_LONG,
            RDFVocabulary.XSD.UNSIGNED_INT,
            RDFVocabulary.XSD.UNSIGNED_SHORT,
            RDFVocabulary.XSD.UNSIGNED_BYTE,
            RDFVocabulary.XSD.DOUBLE,
            RDFVocabulary.XSD.FLOAT,
            RDFVocabulary.XSD.STRING,
            RDFVocabulary.XSD.NORMALIZED_STRING,
            RDFVocabulary.XSD.TOKEN,
            RDFVocabulary.XSD.LANGUAGE,
            RDFVocabulary.XSD.NAME,
            RDFVocabulary.XSD.NCNAME,
            RDFVocabulary.XSD.NMTOKEN,
            RDFVocabulary.XSD.BOOLEAN,
            RDFVocabulary.XSD.HEX_BINARY,
            RDFVocabulary.XSD.BASE64_BINARY,
            RDFVocabulary.XSD.ANY_URI,
            RDFVocabulary.XSD.DATETIME,
            RDFVocabulary.XSD.DATETIMESTAMP
        };

        /// <summary>
        /// The classes built into OWL2, which every ontology declares implicitly
        /// </summary>
        /// <remarks>OWL2 Structural Specification, section 5.8 (Table 5) declares owl:Thing and owl:Nothing in every ontology.</remarks>
        internal static readonly RDFResource[] BuiltInClasses = {
            RDFVocabulary.OWL.THING,
            RDFVocabulary.OWL.NOTHING
        };
        #endregion

        #region Methods
        /// <summary>
        /// Applies the given SPARQL ASK query to the given ontology, contextually executing the given OWL reasoner for inference materialization
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<RDFAskQueryResult> ApplyToOntologyAsync(this RDFAskQuery askQuery, OWLOntology ontology, OWLReasoner reasoner=null)
        {
            #region Guards
            if (askQuery == null)
                throw new OWLException($"Cannot apply SPARQL ASK query to ontology because given '{nameof(askQuery)}' parameter is null");
            if (ontology == null)
                throw new OWLException($"Cannot apply SPARQL ASK query to ontology because given '{nameof(ontology)}' parameter is null");
            #endregion

            //Apply reasoner and integrate inferred axioms
            if (reasoner != null)
                await reasoner.ApplyToOntologyAsync(ontology);

            //Export ontology to graph (with support for inferences and imports)
            RDFGraph graph = await ontology.ToRDFGraphAsync(true,true);

            //Apply query to graph and return results
            return await askQuery.ApplyToGraphAsync(graph);
        }

        /// <summary>
        /// Applies the given SPARQL CONSTRUCT query to the given ontology, contextually executing the given OWL reasoner for inference materialization
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<RDFConstructQueryResult> ApplyToOntologyAsync(this RDFConstructQuery constructQuery, OWLOntology ontology, OWLReasoner reasoner=null)
        {
            #region Guards
            if (constructQuery == null)
                throw new OWLException($"Cannot apply SPARQL CONSTRUCT query to ontology because given '{nameof(constructQuery)}' parameter is null");
            if (ontology == null)
                throw new OWLException($"Cannot apply SPARQL CONSTRUCT query to ontology because given '{nameof(ontology)}' parameter is null");
            #endregion

            //Apply reasoner and integrate inferred axioms
            if (reasoner != null)
                await reasoner.ApplyToOntologyAsync(ontology);

            //Export ontology to graph (with support for inferences and imports)
            RDFGraph graph = await ontology.ToRDFGraphAsync(true,true);

            //Apply query to graph and return results
            return await constructQuery.ApplyToGraphAsync(graph);
        }

        /// <summary>
        /// Applies the given SPARQL DESCRIBE query to the given ontology, contextually executing the given OWL reasoner for inference materialization
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<RDFDescribeQueryResult> ApplyToOntologyAsync(this RDFDescribeQuery describeQuery, OWLOntology ontology, OWLReasoner reasoner=null)
        {
            #region Guards
            if (describeQuery == null)
                throw new OWLException($"Cannot apply SPARQL DESCRIBE query to ontology because given '{nameof(describeQuery)}' parameter is null");
            if (ontology == null)
                throw new OWLException($"Cannot apply SPARQL DESCRIBE query to ontology because given '{nameof(ontology)}' parameter is null");
            #endregion

            //Apply reasoner and integrate inferred axioms
            if (reasoner != null)
                await reasoner.ApplyToOntologyAsync(ontology);

            //Export ontology to graph (with support for inferences and imports)
            RDFGraph graph = await ontology.ToRDFGraphAsync(true,true);

            //Apply query to graph and return results
            return await describeQuery.ApplyToGraphAsync(graph);
        }

        /// <summary>
        /// Applies the given SPARQL SELECT query to the given ontology, contextually executing the given OWL reasoner for inference materialization
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<RDFSelectQueryResult> ApplyToOntologyAsync(this RDFSelectQuery selectQuery, OWLOntology ontology, OWLReasoner reasoner=null)
        {
            #region Guards
            if (selectQuery == null)
                throw new OWLException($"Cannot apply SPARQL SELECT query to ontology because given '{nameof(selectQuery)}' parameter is null");
            if (ontology == null)
                throw new OWLException($"Cannot apply SPARQL SELECT query to ontology because given '{nameof(ontology)}' parameter is null");
            #endregion

            //Apply reasoner and integrate inferred axioms
            if (reasoner != null)
                await reasoner.ApplyToOntologyAsync(ontology);

            //Export ontology to graph (with support for inferences and imports)
            RDFGraph graph = await ontology.ToRDFGraphAsync(true,true);

            //Apply query to graph and return results
            return await selectQuery.ApplyToGraphAsync(graph);
        }

        /// <summary>
        /// Imports the given RDFGraph object into an equivalent OWLOntology object
        /// </summary>
        /// <exception cref="OWLException"></exception>
        internal static Task<OWLOntology> FromRDFGraphAsync(RDFGraph graph)
            => Task.Run(() =>
                {
                    if (graph == null)
                        throw new OWLException($"Cannot read ontology from graph because: given '{nameof(graph)}' parameter is null");

                    #region Utilities
                    RDFGraph typeGraph = graph[p: RDFVocabulary.RDF.TYPE];

                    //OWLSharp extension: a property typed only with a characteristic that OWL 2 gives to object properties alone (as FOAF types
                    //foaf:isPrimaryTopicOf owl:InverseFunctionalProperty) is read as an object property instead of being lost with its axioms.
                    //A graph of an OWL 2 DL ontology declares every property, so it is read exactly as the mapping says.
                    RDFResource[] objectPropertyCharacteristics = {
                        RDFVocabulary.OWL.INVERSE_FUNCTIONAL_PROPERTY, RDFVocabulary.OWL.TRANSITIVE_PROPERTY, RDFVocabulary.OWL.SYMMETRIC_PROPERTY,
                        RDFVocabulary.OWL.ASYMMETRIC_PROPERTY, RDFVocabulary.OWL.REFLEXIVE_PROPERTY, RDFVocabulary.OWL.IRREFLEXIVE_PROPERTY };
                    foreach (RDFResource objectPropertyCharacteristic in objectPropertyCharacteristics)
                        foreach (RDFTriple characteristicTriple in typeGraph.SelectTriples(o: objectPropertyCharacteristic))
                        {
                            //The declaration goes into the loader's own view of the types, so the caller's graph is left as it was given;
                            //a property already declared as data property keeps its own kind
                            RDFResource characterizedProperty = (RDFResource)characteristicTriple.Subject;
                            if (!characterizedProperty.IsBlank && typeGraph.SelectTriples(s: characterizedProperty, o: RDFVocabulary.OWL.DATATYPE_PROPERTY).Count == 0)
                                typeGraph.AddTriple(new RDFTriple(characterizedProperty, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.OBJECT_PROPERTY));
                        }

                    //The built-in classes are classes in every graph (OWL2 Structural Specification, section 5.8), even when the graph does not type them:
                    //those left untyped are remembered, so that they get typed below but no declaration axiom of their own
                    List<RDFResource> implicitBuiltInClasses = BuiltInClasses.Where(builtInClass => typeGraph.SelectTriples(s: builtInClass, o: RDFVocabulary.OWL.CLASS).Count == 0
                                                                                                     && typeGraph.SelectTriples(s: builtInClass, o: RDFVocabulary.RDFS.CLASS).Count == 0)
                                                                             .ToList();
                    //Typed in the loader's own view of the types, the caller's graph untouched: members and class assertions of owl:Thing and owl:Nothing are read like those of any class
                    foreach (RDFResource implicitBuiltInClass in implicitBuiltInClasses)
                        typeGraph.AddTriple(new RDFTriple(implicitBuiltInClass, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS));

                    //Ontology
                    void LoadOntology(out OWLOntology ont)
                    {
                        string ontIRI = typeGraph.SelectTriples(o: RDFVocabulary.OWL.ONTOLOGY)
                                                 .FirstOrDefault()?.Subject.ToString() ?? throw new OWLException("Cannot find an owl:Ontology definition in the given graph. Please ensure that it correctly encodes an OWL ontology.");
                        ont = new OWLOntology
                        {
                            IRI = ontIRI,
                            VersionIRI = (graph.SelectTriples(s:new RDFResource(ontIRI), p: RDFVocabulary.OWL.VERSION_IRI)
                                               .FirstOrDefault()?.Object as RDFResource)?.ToString()
                        };
                    }
                    void LoadImports(OWLOntology ont)
                    {
                        foreach (RDFTriple imports in graph.SelectTriples(s: new RDFResource(ont.IRI), p: RDFVocabulary.OWL.IMPORTS)
                                                           .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
                            ont.Imports.Add(new OWLImport((RDFResource)imports.Object));
                    }
                    void LoadDeclarations(OWLOntology ont)
                    {
                        HashSet<string> namedIndividuals = new HashSet<string>();
                        HashSet<string> owlTypedPropertyIRIs = new HashSet<string>();
                        HashSet<string> rdfTypedPropertyIRIs = new HashSet<string>();

                        //Class, Datatype, ObjectProperty, DataProperty, AnnotationProperty, NamedIndividual
                        foreach (RDFTriple typeTriple in typeGraph.Where(t => !((RDFResource)t.Subject).IsBlank))
                        {
                            if (typeTriple.Object.Equals(RDFVocabulary.OWL.CLASS)
                                 || typeTriple.Object.Equals(RDFVocabulary.OWL.DEPRECATED_CLASS)
                                 || typeTriple.Object.Equals(RDFVocabulary.RDFS.CLASS))
                            {
                                //A built-in class typed only by the loader keeps its implicit declaration, while one the graph types is declared as written
                                if (implicitBuiltInClasses.Any(implicitBuiltInClass => implicitBuiltInClass.Equals(typeTriple.Subject)))
                                    continue;

                                ont.DeclarationAxioms.Add(new OWLDeclaration(((RDFResource)typeTriple.Subject).ToEntity<OWLClass>()));
                                if (typeTriple.Object.Equals(RDFVocabulary.OWL.DEPRECATED_CLASS))
                                    ont.AnnotationAxioms.Add(new OWLAnnotationAssertion(RDFVocabulary.OWL.DEPRECATED.ToEntity<OWLAnnotationProperty>(), (RDFResource)typeTriple.Subject, new OWLLiteral(RDFTypedLiteral.True)));
                                continue;
                            }

                            if (typeTriple.Object.Equals(RDFVocabulary.RDFS.DATATYPE))
                            {
                                ont.DeclarationAxioms.Add(new OWLDeclaration(((RDFResource)typeTriple.Subject).ToEntity<OWLDatatype>()));
                                continue;
                            }

                            if (typeTriple.Object.Equals(RDFVocabulary.OWL.OBJECT_PROPERTY))
                            {
                                ont.DeclarationAxioms.Add(new OWLDeclaration(((RDFResource)typeTriple.Subject).ToEntity<OWLObjectProperty>()));
                                owlTypedPropertyIRIs.Add(typeTriple.Subject.ToString());
                                continue;
                            }

                            if (typeTriple.Object.Equals(RDFVocabulary.OWL.DATATYPE_PROPERTY))
                            {
                                ont.DeclarationAxioms.Add(new OWLDeclaration(((RDFResource)typeTriple.Subject).ToEntity<OWLDataProperty>()));
                                owlTypedPropertyIRIs.Add(typeTriple.Subject.ToString());
                                continue;
                            }

                            if (typeTriple.Object.Equals(RDFVocabulary.OWL.ANNOTATION_PROPERTY))
                            {
                                ont.DeclarationAxioms.Add(new OWLDeclaration(((RDFResource)typeTriple.Subject).ToEntity<OWLAnnotationProperty>()));
                                owlTypedPropertyIRIs.Add(typeTriple.Subject.ToString());
                                continue;
                            }

                            if (typeTriple.Object.Equals(RDFVocabulary.RDF.PROPERTY))
                            {
                                rdfTypedPropertyIRIs.Add(typeTriple.Subject.ToString());
                                continue;
                            }

                            if (typeTriple.Object.Equals(RDFVocabulary.OWL.NAMED_INDIVIDUAL))
                            {
                                namedIndividuals.Add(typeTriple.Subject.ToString());
                            }
                        }

                        //A property typed rdf:Property alone has no OWL2 declaration: the mapping leaves it out, so the loss is reported
                        //(the built-in annotation properties are implicitly declared and lose nothing)
                        foreach (string rdfTypedPropertyIRI in rdfTypedPropertyIRIs.Where(iri => !owlTypedPropertyIRIs.Contains(iri)
                                                                                                  && !BuiltInAnnotationProperties.Any(builtIn => string.Equals(builtIn.ToString(), iri, StringComparison.Ordinal))))
                            OWLEvents.RaiseWarning($"Property '{rdfTypedPropertyIRI}' is typed rdf:Property only, so it is left out of the ontology together with its domain, range and assertions: type it as owl:ObjectProperty, owl:DatatypeProperty or owl:AnnotationProperty to keep it");

                        //NamedIndividual (undeclared, type-inferred via SPARQL): the members of an owl:Class, of an rdfs:Class (declared as a class too) or of an owl:Restriction
                        RDFSelectQuery namedIdvQuery = new RDFSelectQuery()
                            .AddPatternGroup(new RDFPatternGroup()
                                .AddBinaryPatternGroupMember(
                                    new RDFPattern(new RDFVariable("?CLS"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS)
                                        .Union(new RDFPattern(new RDFVariable("?CLS"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS))
                                        .Union(new RDFPattern(new RDFVariable("?CLS"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.RESTRICTION)))
                                .AddPattern(new RDFPattern(new RDFVariable("?NIDV"), RDFVocabulary.RDF.TYPE, new RDFVariable("?CLS")))
                                .AddFilter(new RDFFilter(new RDFNotExpression(new RDFSameTermExpression(new RDFVariable("?NIDV"), new RDFVariable("?CLS")))))
                                .AddFilter(new RDFFilter(new RDFIsUriExpression(new RDFVariable("?NIDV")))))
                            .AddProjectionVariable(new RDFVariable("?NIDV"));
                        RDFSelectQueryResult namedIdvQueryResult = namedIdvQuery.ApplyToGraph(typeGraph);
                        foreach (DataRow nidvRow in namedIdvQueryResult.SelectResults.Rows)
                            namedIndividuals.Add(nidvRow["?NIDV"].ToString());
                        foreach (string namedIndividual in namedIndividuals.Distinct())
                            ont.DeclarationAxioms.Add(new OWLDeclaration((new RDFResource(namedIndividual)).ToEntity<OWLNamedIndividual>()));
                    }
                    void PrefetchAnnotationAxioms(OWLOntology ont, out RDFGraph annAxiomsGraph)
                    {
                        RDFConstructQuery query = new RDFConstructQuery()
                            .AddPatternGroup(new RDFPatternGroup()
                                .AddPattern(new RDFPattern(new RDFVariable("?AXIOM"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.AXIOM))
                                .AddPattern(new RDFPattern(new RDFVariable("?AXIOM"), RDFVocabulary.OWL.ANNOTATED_SOURCE, new RDFVariable("?ANNOTATED_SOURCE")))
                                .AddPattern(new RDFPattern(new RDFVariable("?AXIOM"), RDFVocabulary.OWL.ANNOTATED_PROPERTY, new RDFVariable("?ANNOTATED_PROPERTY")))
                                .AddPattern(new RDFPattern(new RDFVariable("?AXIOM"), RDFVocabulary.OWL.ANNOTATED_TARGET, new RDFVariable("?ANNOTATED_TARGET")))
                                .AddPattern(new RDFPattern(new RDFVariable("?AXIOM"), new RDFVariable("?ANNPROP"), new RDFVariable("?ANNVAL")))
                                .AddPattern(new RDFPattern(new RDFVariable("?ANNPROP"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ANNOTATION_PROPERTY)))
                            .AddTemplate(new RDFPattern(new RDFVariable("?AXIOM"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.AXIOM))
                            .AddTemplate(new RDFPattern(new RDFVariable("?AXIOM"), RDFVocabulary.OWL.ANNOTATED_SOURCE, new RDFVariable("?ANNOTATED_SOURCE")))
                            .AddTemplate(new RDFPattern(new RDFVariable("?AXIOM"), RDFVocabulary.OWL.ANNOTATED_PROPERTY, new RDFVariable("?ANNOTATED_PROPERTY")))
                            .AddTemplate(new RDFPattern(new RDFVariable("?AXIOM"), RDFVocabulary.OWL.ANNOTATED_TARGET, new RDFVariable("?ANNOTATED_TARGET")))
                            .AddTemplate(new RDFPattern(new RDFVariable("?AXIOM"), new RDFVariable("?ANNPROP"), new RDFVariable("?ANNVAL")))
                            .AddTemplate(new RDFPattern(new RDFVariable("?ANNPROP"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ANNOTATION_PROPERTY));
                        RDFConstructQueryResult result = query.ApplyToGraph(graph);
                        annAxiomsGraph = result.ToRDFGraph();
                    }
                    void LoadOntologyAnnotations(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        //The ontology is annotated by the built-in annotation properties and by the declared ones, which the loader appends to its own copy
                        LoadIRIAnnotations(ont, new List<RDFResource>(BuiltInAnnotationProperties), new RDFResource(ont.IRI), annAxiomsGraph, out List<OWLAnnotation> ontologyAnnotations);
                        ont.Annotations = ontologyAnnotations;
                    }

                    //Axioms
                    void LoadFunctionalObjectProperties(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple funcPropTriple in typeGraph.SelectTriples(o: RDFVocabulary.OWL.FUNCTIONAL_PROPERTY))
                        {
                            LoadObjectPropertyExpression(ont, (RDFResource)funcPropTriple.Subject, out OWLObjectPropertyExpression opex);
                            if (opex != null)
                            {
                                OWLFunctionalObjectProperty functionalObjectProperty = new OWLFunctionalObjectProperty {
                                    ObjectPropertyExpression = opex };

                                LoadAxiomAnnotations(ont, funcPropTriple, functionalObjectProperty, annAxiomsGraph);

                                ont.ObjectPropertyAxioms.Add(functionalObjectProperty);
                            }
                        }
                    }
                    void LoadInverseFunctionalObjectProperties(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple invfuncPropTriple in typeGraph.SelectTriples(o: RDFVocabulary.OWL.INVERSE_FUNCTIONAL_PROPERTY))
                        {
                            LoadObjectPropertyExpression(ont, (RDFResource)invfuncPropTriple.Subject, out OWLObjectPropertyExpression opex);
                            if (opex != null)
                            {
                                OWLInverseFunctionalObjectProperty inverseFunctionalObjectProperty = new OWLInverseFunctionalObjectProperty {
                                    ObjectPropertyExpression = opex };

                                LoadAxiomAnnotations(ont, invfuncPropTriple, inverseFunctionalObjectProperty, annAxiomsGraph);

                                ont.ObjectPropertyAxioms.Add(inverseFunctionalObjectProperty);
                            }
                        }
                    }
                    void LoadSymmetricObjectProperties(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple symPropTriple in typeGraph.SelectTriples(o: RDFVocabulary.OWL.SYMMETRIC_PROPERTY))
                        {
                            LoadObjectPropertyExpression(ont, (RDFResource)symPropTriple.Subject, out OWLObjectPropertyExpression opex);
                            if (opex != null)
                            {
                                OWLSymmetricObjectProperty symmetricObjectProperty = new OWLSymmetricObjectProperty {
                                    ObjectPropertyExpression = opex };

                                LoadAxiomAnnotations(ont, symPropTriple, symmetricObjectProperty, annAxiomsGraph);

                                ont.ObjectPropertyAxioms.Add(symmetricObjectProperty);
                            }
                        }
                    }
                    void LoadAsymmetricObjectProperties(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple asymPropTriple in typeGraph.SelectTriples(o: RDFVocabulary.OWL.ASYMMETRIC_PROPERTY))
                        {
                            LoadObjectPropertyExpression(ont, (RDFResource)asymPropTriple.Subject, out OWLObjectPropertyExpression opex);
                            if (opex != null)
                            {
                                OWLAsymmetricObjectProperty asymmetricObjectProperty = new OWLAsymmetricObjectProperty {
                                    ObjectPropertyExpression = opex };

                                LoadAxiomAnnotations(ont, asymPropTriple, asymmetricObjectProperty, annAxiomsGraph);

                                ont.ObjectPropertyAxioms.Add(asymmetricObjectProperty);
                            }
                        }
                    }
                    void LoadReflexiveObjectProperties(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple refPropTriple in typeGraph.SelectTriples(o: RDFVocabulary.OWL.REFLEXIVE_PROPERTY))
                        {
                            LoadObjectPropertyExpression(ont, (RDFResource)refPropTriple.Subject, out OWLObjectPropertyExpression opex);
                            if (opex != null)
                            {
                                OWLReflexiveObjectProperty reflexiveObjectProperty = new OWLReflexiveObjectProperty {
                                    ObjectPropertyExpression = opex };

                                LoadAxiomAnnotations(ont, refPropTriple, reflexiveObjectProperty, annAxiomsGraph);

                                ont.ObjectPropertyAxioms.Add(reflexiveObjectProperty);
                            }
                        }
                    }
                    void LoadIrreflexiveObjectProperties(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple irrefPropTriple in typeGraph.SelectTriples(o: RDFVocabulary.OWL.IRREFLEXIVE_PROPERTY))
                        {
                            LoadObjectPropertyExpression(ont, (RDFResource)irrefPropTriple.Subject, out OWLObjectPropertyExpression opex);
                            if (opex != null)
                            {
                                OWLIrreflexiveObjectProperty irreflexiveObjectProperty = new OWLIrreflexiveObjectProperty {
                                    ObjectPropertyExpression = opex };

                                LoadAxiomAnnotations(ont, irrefPropTriple, irreflexiveObjectProperty, annAxiomsGraph);

                                ont.ObjectPropertyAxioms.Add(irreflexiveObjectProperty);
                            }
                        }
                    }
                    void LoadTransitiveObjectProperties(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple transPropTriple in typeGraph.SelectTriples(o: RDFVocabulary.OWL.TRANSITIVE_PROPERTY))
                        {
                            LoadObjectPropertyExpression(ont, (RDFResource)transPropTriple.Subject, out OWLObjectPropertyExpression opex);
                            if (opex != null)
                            {
                                OWLTransitiveObjectProperty transitiveObjectProperty = new OWLTransitiveObjectProperty {
                                    ObjectPropertyExpression = opex };

                                LoadAxiomAnnotations(ont, transPropTriple, transitiveObjectProperty, annAxiomsGraph);

                                ont.ObjectPropertyAxioms.Add(transitiveObjectProperty);
                            }
                        }
                    }
                    void LoadInverseObjectProperties(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        RDFPatternGroup pgOO = new RDFPatternGroup()
                            .AddPattern(new RDFPattern(new RDFVariable("?OPL"), RDFVocabulary.OWL.INVERSE_OF, new RDFVariable("?OPR")))
                            .AddFilter(new RDFFilter(new RDFIsUriExpression(new RDFVariable("?OPL"))))
                            .AddFilter(new RDFFilter(new RDFIsUriExpression(new RDFVariable("?OPR"))))
                            .AddBind(new RDFBind(new RDFConstantExpression(new RDFPlainLiteral("OO")), new RDFVariable("?CASE")));
                        RDFPatternGroup pgIO = new RDFPatternGroup()
                            .AddPattern(new RDFPattern(new RDFVariable("?IOPL"), RDFVocabulary.OWL.INVERSE_OF, new RDFVariable("?OPL")))
                            .AddPattern(new RDFPattern(new RDFVariable("?IOPL"), RDFVocabulary.OWL.INVERSE_OF, new RDFVariable("?OPR")))
                            .AddFilter(new RDFFilter(new RDFIsBlankExpression(new RDFVariable("?IOPL"))))
                            .AddFilter(new RDFFilter(new RDFIsUriExpression(new RDFVariable("?OPL"))))
                            .AddFilter(new RDFFilter(new RDFIsUriExpression(new RDFVariable("?OPR"))))
                            .AddFilter(new RDFFilter(new RDFNotExpression(new RDFSameTermExpression(new RDFVariable("?OPL"), new RDFVariable("?OPR")))))
                            .AddBind(new RDFBind(new RDFConstantExpression(new RDFPlainLiteral("IO")), new RDFVariable("?CASE")));
                        RDFPatternGroup pgOI = new RDFPatternGroup()
                            .AddPattern(new RDFPattern(new RDFVariable("?OPL"), RDFVocabulary.OWL.INVERSE_OF, new RDFVariable("?IOPR")))
                            .AddPattern(new RDFPattern(new RDFVariable("?IOPR"), RDFVocabulary.OWL.INVERSE_OF, new RDFVariable("?OPR")))
                            .AddFilter(new RDFFilter(new RDFIsBlankExpression(new RDFVariable("?IOPR"))))
                            .AddFilter(new RDFFilter(new RDFIsUriExpression(new RDFVariable("?OPL"))))
                            .AddFilter(new RDFFilter(new RDFIsUriExpression(new RDFVariable("?OPR"))))
                            .AddFilter(new RDFFilter(new RDFNotExpression(new RDFSameTermExpression(new RDFVariable("?OPL"), new RDFVariable("?OPR")))))
                            .AddBind(new RDFBind(new RDFConstantExpression(new RDFPlainLiteral("OI")), new RDFVariable("?CASE")));
                        RDFPatternGroup pgII = new RDFPatternGroup()
                            .AddPattern(new RDFPattern(new RDFVariable("?IOPL"), RDFVocabulary.OWL.INVERSE_OF, new RDFVariable("?OPL")))
                            .AddPattern(new RDFPattern(new RDFVariable("?IOPL"), RDFVocabulary.OWL.INVERSE_OF, new RDFVariable("?IOPR")))
                            .AddPattern(new RDFPattern(new RDFVariable("?IOPR"), RDFVocabulary.OWL.INVERSE_OF, new RDFVariable("?OPR")))
                            .AddFilter(new RDFFilter(new RDFIsBlankExpression(new RDFVariable("?IOPL"))))
                            .AddFilter(new RDFFilter(new RDFIsBlankExpression(new RDFVariable("?IOPR"))))
                            .AddFilter(new RDFFilter(new RDFIsUriExpression(new RDFVariable("?OPL"))))
                            .AddFilter(new RDFFilter(new RDFIsUriExpression(new RDFVariable("?OPR"))))
                            .AddFilter(new RDFFilter(new RDFNotExpression(new RDFSameTermExpression(new RDFVariable("?OPL"), new RDFVariable("?OPR")))))
                            .AddBind(new RDFBind(new RDFConstantExpression(new RDFPlainLiteral("II")), new RDFVariable("?CASE")));

                        RDFSelectQuery query = new RDFSelectQuery()
                            .AddBinaryQueryMember(pgOO.Union(pgIO).Union(pgOI).Union(pgII))
                            .AddProjectionVariable(new RDFVariable("?IOPL"))
                            .AddProjectionVariable(new RDFVariable("?OPL"))
                            .AddProjectionVariable(new RDFVariable("?IOPR"))
                            .AddProjectionVariable(new RDFVariable("?OPR"))
                            .AddProjectionVariable(new RDFVariable("?CASE"))
                            .AddModifier(new RDFOrderByModifier(new RDFVariable("?CASE"), RDFQueryEnums.RDFOrderByFlavors.DESC));
                        RDFSelectQueryResult result = query.ApplyToGraph(graph);

                        HashSet<long> ioplLookup = new HashSet<long>();
                        foreach (DataRow resultRow in result.SelectResults.Rows)
                        {
                            //Both members must be object properties, as declared or recovered in the loader's view of the types
                            if (!IsObjectProperty((RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?OPL"].ToString()))
                                 || !IsObjectProperty((RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?OPR"].ToString())))
                                continue;

                            OWLInverseObjectProperties inverseObjectProperties = new OWLInverseObjectProperties();

                            RDFResource IOPL/*InverseOfPropertyLeft*/, OPL/*ObjectPropertyLeft*/, IOPR/*InverseOfPropertyRight*/, OPR/*ObjectPropertyRight*/;
                            switch (resultRow["?CASE"].ToString())
                            {
                                case "OO":
                                    OPL = (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?OPL"].ToString());
                                    OPR = (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?OPR"].ToString());
                                    inverseObjectProperties.LeftObjectPropertyExpression = OPL.ToEntity<OWLObjectProperty>();
                                    inverseObjectProperties.RightObjectPropertyExpression = OPR.ToEntity<OWLObjectProperty>();
                                    LoadAxiomAnnotations(ont, new RDFTriple(OPL, RDFVocabulary.OWL.INVERSE_OF, OPR), inverseObjectProperties, annAxiomsGraph);
                                    break;
                                case "IO":
                                    IOPL = (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?IOPL"].ToString());
                                    #region IOPL Guard
                                    if (!ioplLookup.Add(IOPL.PatternMemberID))
                                        continue;
                                    #endregion
                                    OPL = (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?OPL"].ToString());
                                    OPR = (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?OPR"].ToString());
                                    inverseObjectProperties.LeftObjectPropertyExpression = new OWLObjectInverseOf(OPL.ToEntity<OWLObjectProperty>());
                                    inverseObjectProperties.RightObjectPropertyExpression = OPR.ToEntity<OWLObjectProperty>();
                                    LoadAxiomAnnotations(ont, new RDFTriple(IOPL, RDFVocabulary.OWL.INVERSE_OF, OPR), inverseObjectProperties, annAxiomsGraph);
                                    break;
                                case "OI":
                                    OPL = (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?OPL"].ToString());
                                    IOPR = (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?IOPR"].ToString());
                                    OPR = (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?OPR"].ToString());
                                    inverseObjectProperties.LeftObjectPropertyExpression = OPL.ToEntity<OWLObjectProperty>();
                                    inverseObjectProperties.RightObjectPropertyExpression = new OWLObjectInverseOf(OPR.ToEntity<OWLObjectProperty>());
                                    LoadAxiomAnnotations(ont, new RDFTriple(OPL, RDFVocabulary.OWL.INVERSE_OF, IOPR), inverseObjectProperties, annAxiomsGraph);
                                    break;
                                case "II":
                                    IOPL = (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?IOPL"].ToString());
                                    OPL = (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?OPL"].ToString());
                                    IOPR = (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?IOPR"].ToString());
                                    OPR = (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?OPR"].ToString());
                                    inverseObjectProperties.LeftObjectPropertyExpression = new OWLObjectInverseOf(OPL.ToEntity<OWLObjectProperty>());
                                    inverseObjectProperties.RightObjectPropertyExpression = new OWLObjectInverseOf(OPR.ToEntity<OWLObjectProperty>());
                                    LoadAxiomAnnotations(ont, new RDFTriple(IOPL, RDFVocabulary.OWL.INVERSE_OF, IOPR), inverseObjectProperties, annAxiomsGraph);
                                    break;
                            }

                            ont.ObjectPropertyAxioms.Add(inverseObjectProperties);
                        }
                    }
                    void LoadEquivalentObjectProperties(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple equivPropTriple in graph.SelectTriples(p: RDFVocabulary.OWL.EQUIVALENT_PROPERTY))
                        {
                            LoadObjectPropertyExpression(ont, (RDFResource)equivPropTriple.Subject, out OWLObjectPropertyExpression leftOPE);
                            LoadObjectPropertyExpression(ont, (RDFResource)equivPropTriple.Object, out OWLObjectPropertyExpression rightOPE);

                            if (leftOPE != null && rightOPE != null)
                            {
                                OWLEquivalentObjectProperties equivalentObjectProperties = new OWLEquivalentObjectProperties {
                                    ObjectPropertyExpressions = new List<OWLObjectPropertyExpression> { leftOPE, rightOPE } };

                                LoadAxiomAnnotations(ont, equivPropTriple, equivalentObjectProperties, annAxiomsGraph);

                                ont.ObjectPropertyAxioms.Add(equivalentObjectProperties);
                            }
                        }
                    }
                    void LoadDisjointObjectProperties(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        //Load axioms built with owl:propertyDisjointWith
                        foreach (RDFTriple propDisjointWithTriple in graph.SelectTriples(p: RDFVocabulary.OWL.PROPERTY_DISJOINT_WITH))
                        {
                            LoadObjectPropertyExpression(ont, (RDFResource)propDisjointWithTriple.Subject, out OWLObjectPropertyExpression leftOPE);
                            LoadObjectPropertyExpression(ont, (RDFResource)propDisjointWithTriple.Object, out OWLObjectPropertyExpression rightOPE);

                            if (leftOPE != null && rightOPE != null)
                            {
                                OWLDisjointObjectProperties disjointObjectProperties = new OWLDisjointObjectProperties {
                                    ObjectPropertyExpressions = new List<OWLObjectPropertyExpression> { leftOPE, rightOPE } };

                                LoadAxiomAnnotations(ont, propDisjointWithTriple, disjointObjectProperties, annAxiomsGraph);

                                ont.ObjectPropertyAxioms.Add(disjointObjectProperties);
                            }
                        }

                        //Load axioms built with owl:AllDisjointProperties
                        foreach (RDFTriple allDisjointPropertiesTriple in typeGraph.SelectTriples(o: RDFVocabulary.OWL.ALL_DISJOINT_PROPERTIES))
                            if (graph[s: (RDFResource)allDisjointPropertiesTriple.Subject, p: RDFVocabulary.OWL.MEMBERS]
                                .FirstOrDefault()?.Object is RDFResource adjpCollectionRepresentative)
                            {
                                List<OWLObjectPropertyExpression> adjpMembers = new List<OWLObjectPropertyExpression>();

                                RDFCollection adjpCollection = RDFModelUtilities.DeserializeCollectionFromGraph(graph, adjpCollectionRepresentative, RDFModelEnums.RDFTripleFlavors.SPO);
                                foreach (RDFResource adjpMember in adjpCollection.Items.Cast<RDFResource>())
                                {
                                    LoadObjectPropertyExpression(ont, adjpMember, out OWLObjectPropertyExpression opex);
                                    if (opex != null)
                                        adjpMembers.Add(opex);
                                }

                                if (adjpMembers.Count >= 2)
                                {
                                    OWLDisjointObjectProperties disjointObjectProperties = new OWLDisjointObjectProperties {
                                        ObjectPropertyExpressions = adjpMembers };

                                    //The axiom is annotated by the built-in annotation properties and by the declared ones, which the loader appends to its own copy
                                    LoadIRIAnnotations(ont, new List<RDFResource>(BuiltInAnnotationProperties), (RDFResource)allDisjointPropertiesTriple.Subject, annAxiomsGraph, out List<OWLAnnotation> adjpAnnotations);
                                    disjointObjectProperties.Annotations = adjpAnnotations;

                                    ont.ObjectPropertyAxioms.Add(disjointObjectProperties);
                                }
                            }
                    }
                    void LoadSubObjectProperties(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        //Load axioms built with owl:propertyChainAxiom
                        foreach (RDFTriple propertyChainAxiomTriple in graph.SelectTriples(p: RDFVocabulary.OWL.PROPERTY_CHAIN_AXIOM))
                        {
                            OWLObjectPropertyChain objectPropertyChain = new OWLObjectPropertyChain {
                                ObjectPropertyExpressions = new List<OWLObjectPropertyExpression>() };

                            //Left
                            RDFCollection chainAxiomMembers = RDFModelUtilities.DeserializeCollectionFromGraph(graph, (RDFResource)propertyChainAxiomTriple.Object, RDFModelEnums.RDFTripleFlavors.SPO, true);
                            foreach (RDFResource chainAxiomMember in chainAxiomMembers.Items.Cast<RDFResource>())
                            {
                                LoadObjectPropertyExpression(ont, chainAxiomMember, out OWLObjectPropertyExpression opex);
                                if (opex != null)
                                    objectPropertyChain.ObjectPropertyExpressions.Add(opex);
                            }

                            //Right
                            LoadObjectPropertyExpression(ont, (RDFResource)propertyChainAxiomTriple.Subject, out OWLObjectPropertyExpression rightOPE);
                            if (objectPropertyChain.ObjectPropertyExpressions.Count >= 2 && rightOPE != null)
                            {
                                OWLSubObjectPropertyOf subObjectPropertyOf = new OWLSubObjectPropertyOf {
                                    SubObjectPropertyChain = objectPropertyChain, SuperObjectPropertyExpression = rightOPE };

                                LoadAxiomAnnotations(ont, propertyChainAxiomTriple, subObjectPropertyOf, annAxiomsGraph);

                                ont.ObjectPropertyAxioms.Add(subObjectPropertyOf);
                            }
                        }

                        //Load axioms built with rdfs:subPropertyOf
                        foreach (RDFTriple subPropTriple in graph.SelectTriples(p: RDFVocabulary.RDFS.SUB_PROPERTY_OF))
                        {
                            LoadObjectPropertyExpression(ont, (RDFResource)subPropTriple.Subject, out OWLObjectPropertyExpression leftOPE);
                            LoadObjectPropertyExpression(ont, (RDFResource)subPropTriple.Object, out OWLObjectPropertyExpression rightOPE);

                            if (leftOPE != null && rightOPE != null)
                            {
                                OWLSubObjectPropertyOf subObjectPropertyOf = new OWLSubObjectPropertyOf {
                                    SubObjectPropertyExpression = leftOPE, SuperObjectPropertyExpression = rightOPE };

                                LoadAxiomAnnotations(ont, subPropTriple, subObjectPropertyOf, annAxiomsGraph);

                                ont.ObjectPropertyAxioms.Add(subObjectPropertyOf);
                            }
                        }
                    }
                    void LoadObjectPropertyDomain(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple domainTriple in graph.SelectTriples(p: RDFVocabulary.RDFS.DOMAIN))
                        {
                            LoadObjectPropertyExpression(ont, (RDFResource)domainTriple.Subject, out OWLObjectPropertyExpression objEXP);
                            LoadClassExpression(ont, (RDFResource)domainTriple.Object, out OWLClassExpression clsEXP);

                            if (objEXP != null && clsEXP != null)
                            {
                                OWLObjectPropertyDomain objectPropertyDomain = new OWLObjectPropertyDomain {
                                    ObjectPropertyExpression = objEXP, ClassExpression = clsEXP };

                                LoadAxiomAnnotations(ont, domainTriple, objectPropertyDomain, annAxiomsGraph);

                                ont.ObjectPropertyAxioms.Add(objectPropertyDomain);
                            }
                        }
                    }
                    void LoadObjectPropertyRange(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple rangeTriple in graph.SelectTriples(p: RDFVocabulary.RDFS.RANGE))
                        {
                            LoadObjectPropertyExpression(ont, (RDFResource)rangeTriple.Subject, out OWLObjectPropertyExpression objEXP);
                            LoadClassExpression(ont, (RDFResource)rangeTriple.Object, out OWLClassExpression clsEXP);

                            if (objEXP != null && clsEXP != null)
                            {
                                OWLObjectPropertyRange objectPropertyRange = new OWLObjectPropertyRange {
                                    ObjectPropertyExpression = objEXP, ClassExpression = clsEXP };

                                LoadAxiomAnnotations(ont, rangeTriple, objectPropertyRange, annAxiomsGraph);

                                ont.ObjectPropertyAxioms.Add(objectPropertyRange);
                            }
                        }
                    }
                    void LoadFunctionalDataProperties(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple funcPropTriple in typeGraph.SelectTriples(o: RDFVocabulary.OWL.FUNCTIONAL_PROPERTY))
                        {
                            LoadDataPropertyExpression(ont, (RDFResource)funcPropTriple.Subject, out OWLDataPropertyExpression dpex);
                            if (dpex is OWLDataProperty dp)
                            {
                                OWLFunctionalDataProperty functionalDataProperty = new OWLFunctionalDataProperty(dp);

                                LoadAxiomAnnotations(ont, funcPropTriple, functionalDataProperty, annAxiomsGraph);

                                ont.DataPropertyAxioms.Add(functionalDataProperty);
                            }
                        }
                    }
                    void LoadEquivalentDataProperties(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple equivPropTriple in graph.SelectTriples(p: RDFVocabulary.OWL.EQUIVALENT_PROPERTY))
                        {
                            LoadDataPropertyExpression(ont, (RDFResource)equivPropTriple.Subject, out OWLDataPropertyExpression leftDPex);
                            LoadDataPropertyExpression(ont, (RDFResource)equivPropTriple.Object, out OWLDataPropertyExpression rightDPex);

                            if (leftDPex is OWLDataProperty leftDP && rightDPex is OWLDataProperty rightDP)
                            {
                                OWLEquivalentDataProperties equivalentDataProperties = new OWLEquivalentDataProperties {
                                    DataProperties = new List<OWLDataProperty> { leftDP, rightDP } };

                                LoadAxiomAnnotations(ont, equivPropTriple, equivalentDataProperties, annAxiomsGraph);

                                ont.DataPropertyAxioms.Add(equivalentDataProperties);
                            }
                        }
                    }
                    void LoadDisjointDataProperties(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        //Load axioms built with owl:propertyDisjointWith
                        foreach (RDFTriple propDisjointWithTriple in graph.SelectTriples(p: RDFVocabulary.OWL.PROPERTY_DISJOINT_WITH))
                        {
                            LoadDataPropertyExpression(ont, (RDFResource)propDisjointWithTriple.Subject, out OWLDataPropertyExpression leftDPex);
                            LoadDataPropertyExpression(ont, (RDFResource)propDisjointWithTriple.Object, out OWLDataPropertyExpression rightDPex);

                            if (leftDPex is OWLDataProperty leftDP && rightDPex is OWLDataProperty rightDP)
                            {
                                OWLDisjointDataProperties disjointDataProperties = new OWLDisjointDataProperties {
                                    DataProperties = new List<OWLDataProperty> { leftDP, rightDP } };

                                LoadAxiomAnnotations(ont, propDisjointWithTriple, disjointDataProperties, annAxiomsGraph);

                                ont.DataPropertyAxioms.Add(disjointDataProperties);
                            }
                        }

                        //Load axioms built with owl:AllDisjointProperties
                        foreach (RDFTriple allDisjointPropertiesTriple in typeGraph.SelectTriples(o: RDFVocabulary.OWL.ALL_DISJOINT_PROPERTIES))
                            if (graph[s: (RDFResource)allDisjointPropertiesTriple.Subject, p: RDFVocabulary.OWL.MEMBERS]
                                  .FirstOrDefault()?.Object is RDFResource adjpCollectionRepresentative)
                            {
                                List<OWLDataProperty> adjpMembers = new List<OWLDataProperty>();

                                RDFCollection adjpCollection = RDFModelUtilities.DeserializeCollectionFromGraph(graph, adjpCollectionRepresentative, RDFModelEnums.RDFTripleFlavors.SPO);
                                foreach (RDFResource adjpMember in adjpCollection.Items.Cast<RDFResource>())
                                {
                                    LoadDataPropertyExpression(ont, adjpMember, out OWLDataPropertyExpression dpex);
                                    if (dpex is OWLDataProperty dp)
                                        adjpMembers.Add(dp);
                                }

                                if (adjpMembers.Count >= 2)
                                {
                                    OWLDisjointDataProperties disjointDataProperties = new OWLDisjointDataProperties {
                                        DataProperties = adjpMembers };

                                    //The axiom is annotated by the built-in annotation properties and by the declared ones, which the loader appends to its own copy
                                    LoadIRIAnnotations(ont, new List<RDFResource>(BuiltInAnnotationProperties), (RDFResource)allDisjointPropertiesTriple.Subject, annAxiomsGraph, out List<OWLAnnotation> adjpAnnotations);
                                    disjointDataProperties.Annotations = adjpAnnotations;

                                    ont.DataPropertyAxioms.Add(disjointDataProperties);
                                }
                            }
                    }
                    void LoadSubDataProperties(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple subPropTriple in graph.SelectTriples(p: RDFVocabulary.RDFS.SUB_PROPERTY_OF))
                        {
                            LoadDataPropertyExpression(ont, (RDFResource)subPropTriple.Subject, out OWLDataPropertyExpression leftDPex);
                            LoadDataPropertyExpression(ont, (RDFResource)subPropTriple.Object, out OWLDataPropertyExpression rightDPex);

                            if (leftDPex is OWLDataProperty leftDP && rightDPex is OWLDataProperty rightDP)
                            {
                                OWLSubDataPropertyOf subDataPropertyOf = new OWLSubDataPropertyOf {
                                    SubDataProperty = leftDP, SuperDataProperty = rightDP };

                                LoadAxiomAnnotations(ont, subPropTriple, subDataPropertyOf, annAxiomsGraph);

                                ont.DataPropertyAxioms.Add(subDataPropertyOf);
                            }
                        }
                    }
                    void LoadDataPropertyDomain(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple domainTriple in graph.SelectTriples(p: RDFVocabulary.RDFS.DOMAIN))
                        {
                            LoadDataPropertyExpression(ont, (RDFResource)domainTriple.Subject, out OWLDataPropertyExpression dtEXP);
                            LoadClassExpression(ont, (RDFResource)domainTriple.Object, out OWLClassExpression clsEXP);

                            if (dtEXP is OWLDataProperty dp && clsEXP != null)
                            {
                                OWLDataPropertyDomain dataPropertyDomain = new OWLDataPropertyDomain {
                                    DataProperty = dp, ClassExpression = clsEXP };

                                LoadAxiomAnnotations(ont, domainTriple, dataPropertyDomain, annAxiomsGraph);

                                ont.DataPropertyAxioms.Add(dataPropertyDomain);
                            }
                        }
                    }
                    void LoadDataPropertyRange(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple rangeTriple in graph.SelectTriples(p: RDFVocabulary.RDFS.RANGE))
                        {
                            LoadDataPropertyExpression(ont, (RDFResource)rangeTriple.Subject, out OWLDataPropertyExpression dtEXP);
                            LoadDataRangeExpression(ont, (RDFResource)rangeTriple.Object, out OWLDataRangeExpression drEXP);

                            if (dtEXP is OWLDataProperty dp && drEXP != null)
                            {
                                OWLDataPropertyRange dataPropertyRange = new OWLDataPropertyRange {
                                    DataProperty = dp, DataRangeExpression = drEXP };

                                LoadAxiomAnnotations(ont, rangeTriple, dataPropertyRange, annAxiomsGraph);

                                ont.DataPropertyAxioms.Add(dataPropertyRange);
                            }
                        }
                    }
                    void LoadSubClassOf(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple subClassTriple in graph.SelectTriples(p: RDFVocabulary.RDFS.SUB_CLASS_OF))
                        {
                            LoadClassExpression(ont, (RDFResource)subClassTriple.Subject, out OWLClassExpression leftCLEX);
                            LoadClassExpression(ont, (RDFResource)subClassTriple.Object, out OWLClassExpression rightCLEX);

                            if (leftCLEX != null && rightCLEX != null)
                            {
                                OWLSubClassOf subClassOf = new OWLSubClassOf
                                {
                                    SubClassExpression = leftCLEX,
                                    SuperClassExpression = rightCLEX
                                };

                                LoadAxiomAnnotations(ont, subClassTriple, subClassOf, annAxiomsGraph);

                                ont.ClassAxioms.Add(subClassOf);
                            }
                        }
                    }
                    void LoadEquivalentClasses(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        //Load axioms built with owl:equivalentClass
                        foreach (RDFTriple equivClassTriple in graph.SelectTriples(p: RDFVocabulary.OWL.EQUIVALENT_CLASS))
                        {
                            LoadClassExpression(ont, (RDFResource)equivClassTriple.Subject, out OWLClassExpression leftCLex);
                            LoadClassExpression(ont, (RDFResource)equivClassTriple.Object, out OWLClassExpression rightCLex);

                            if (leftCLex != null && rightCLex != null)
                            {
                                OWLEquivalentClasses equivalentClasses = new OWLEquivalentClasses {
                                    ClassExpressions = new List<OWLClassExpression> { leftCLex, rightCLex } };

                                LoadAxiomAnnotations(ont, equivClassTriple, equivalentClasses, annAxiomsGraph);

                                ont.ClassAxioms.Add(equivalentClasses);
                            }
                        }

                        //Load axioms of OWL 1 DL graphs, which describe a named class directly with owl:unionOf, owl:intersectionOf, owl:complementOf
                        //or owl:oneOf: the description is an equivalent of the class (OWL2 Mapping to RDF Graphs, Table 18)
                        RDFResource[] descriptionPredicates = {
                            RDFVocabulary.OWL.UNION_OF, RDFVocabulary.OWL.INTERSECTION_OF, RDFVocabulary.OWL.COMPLEMENT_OF, RDFVocabulary.OWL.ONE_OF };
                        foreach (RDFResource descriptionPredicate in descriptionPredicates)
                            foreach (RDFTriple descriptionTriple in graph[p: descriptionPredicate].Where(t => !((RDFResource)t.Subject).IsBlank && t.Object is RDFResource))
                            {
                                //Only a declared class has a description to read: the rows ask CE(*:x) to be defined, which leaves out named datatypes
                                LoadClassExpression(ont, (RDFResource)descriptionTriple.Subject, out OWLClassExpression describedCLEX);
                                if (!(describedCLEX is OWLClass))
                                    continue;

                                //The description stays null when it cannot be read, so that a half-read list gives no axiom instead of a weaker one
                                OWLClassExpression descriptionCLEX = null;
                                RDFResource descriptionObject = (RDFResource)descriptionTriple.Object;
                                if (descriptionPredicate.Equals(RDFVocabulary.OWL.COMPLEMENT_OF))
                                {
                                    //The complement needs its operand to be a class expression
                                    LoadClassExpression(ont, descriptionObject, out OWLClassExpression complementedCLEX);
                                    if (complementedCLEX != null)
                                        descriptionCLEX = new OWLObjectComplementOf(complementedCLEX);
                                }
                                else if (descriptionPredicate.Equals(RDFVocabulary.OWL.ONE_OF))
                                {
                                    //A literal is not an individual: it leaves the whole enumeration unread
                                    List<RDFPatternMember> oneOfMembers = RDFModelUtilities.DeserializeCollectionFromGraph(graph, descriptionObject, RDFModelEnums.RDFTripleFlavors.SPO).Items;
                                    if (oneOfMembers.TrueForAll(oneOfMember => oneOfMember is RDFResource))
                                    {
                                        List<OWLIndividualExpression> oneOfIndividuals = new List<OWLIndividualExpression>();
                                        foreach (RDFResource oneOfMember in oneOfMembers.Cast<RDFResource>())
                                        {
                                            LoadIndividualExpression(ont, oneOfMember, out OWLIndividualExpression idvExp);
                                            oneOfIndividuals.Add(idvExp);
                                        }
                                        //An enumeration of no individuals is empty, so the class is owl:Nothing
                                        descriptionCLEX = oneOfIndividuals.Count == 0 ? RDFVocabulary.OWL.NOTHING.ToEntity<OWLClass>()
                                                                                      : (OWLClassExpression)new OWLObjectOneOf(oneOfIndividuals);
                                    }
                                }
                                else
                                {
                                    //Every member must be a class expression, else the whole union or intersection is left unread
                                    bool isUnion = descriptionPredicate.Equals(RDFVocabulary.OWL.UNION_OF);
                                    List<OWLClassExpression> memberCLEXs = new List<OWLClassExpression>();
                                    foreach (RDFPatternMember listMember in RDFModelUtilities.DeserializeCollectionFromGraph(graph, descriptionObject, RDFModelEnums.RDFTripleFlavors.SPO).Items)
                                    {
                                        OWLClassExpression memberCLEX = null;
                                        if (listMember is RDFResource listMemberIRI)
                                            LoadClassExpression(ont, listMemberIRI, out memberCLEX);
                                        if (memberCLEX == null)
                                        {
                                            memberCLEXs = null;
                                            break;
                                        }
                                        memberCLEXs.Add(memberCLEX);
                                    }

                                    //The empty union is owl:Nothing and the empty intersection owl:Thing; a single member is the class itself
                                    //(the list is read without repetitions, so a member repeated alone counts once)
                                    if (memberCLEXs?.Count == 0)
                                        descriptionCLEX = (isUnion ? RDFVocabulary.OWL.NOTHING : RDFVocabulary.OWL.THING).ToEntity<OWLClass>();
                                    else if (memberCLEXs?.Count == 1)
                                        descriptionCLEX = memberCLEXs[0];
                                    else if (memberCLEXs != null)
                                        descriptionCLEX = isUnion ? new OWLObjectUnionOf(memberCLEXs)
                                                                  : (OWLClassExpression)new OWLObjectIntersectionOf(memberCLEXs);
                                }

                                //The equivalence carries the annotations that an owl:Axiom gives to the description triple
                                if (descriptionCLEX != null)
                                {
                                    OWLEquivalentClasses equivalentClasses = new OWLEquivalentClasses {
                                        ClassExpressions = new List<OWLClassExpression> { describedCLEX, descriptionCLEX } };

                                    LoadAxiomAnnotations(ont, descriptionTriple, equivalentClasses, annAxiomsGraph);

                                    ont.ClassAxioms.Add(equivalentClasses);
                                }
                            }
                    }
                    void LoadDisjointClasses(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        //Load axioms built with owl:disjointWith
                        foreach (RDFTriple disjointWithTriple in graph.SelectTriples(p: RDFVocabulary.OWL.DISJOINT_WITH))
                        {
                            LoadClassExpression(ont, (RDFResource)disjointWithTriple.Subject, out OWLClassExpression leftCLE);
                            LoadClassExpression(ont, (RDFResource)disjointWithTriple.Object, out OWLClassExpression rightCLE);

                            if (leftCLE != null && rightCLE != null)
                            {
                                OWLDisjointClasses disjointClasses = new OWLDisjointClasses {
                                    ClassExpressions = new List<OWLClassExpression> { leftCLE, rightCLE } };

                                LoadAxiomAnnotations(ont, disjointWithTriple, disjointClasses, annAxiomsGraph);

                                ont.ClassAxioms.Add(disjointClasses);
                            }
                        }

                        //Load axioms built with owl:AllDisjointClasses
                        foreach (RDFTriple allDisjointClassesTriple in typeGraph.SelectTriples(o: RDFVocabulary.OWL.ALL_DISJOINT_CLASSES))
                            if (graph[s: (RDFResource)allDisjointClassesTriple.Subject, p: RDFVocabulary.OWL.MEMBERS]
                                  .FirstOrDefault()?.Object is RDFResource adjcCollectionRepresentative)
                            {
                                List<OWLClassExpression> adjcMembers = new List<OWLClassExpression>();

                                RDFCollection adjcCollection = RDFModelUtilities.DeserializeCollectionFromGraph(graph, adjcCollectionRepresentative, RDFModelEnums.RDFTripleFlavors.SPO);
                                foreach (RDFResource adjcMember in adjcCollection.Items.Cast<RDFResource>())
                                {
                                    LoadClassExpression(ont, adjcMember, out OWLClassExpression clex);
                                    if (clex != null)
                                        adjcMembers.Add(clex);
                                }

                                if (adjcMembers.Count >= 2)
                                {
                                    OWLDisjointClasses disjointClasses = new OWLDisjointClasses {
                                        ClassExpressions = adjcMembers };

                                    //The axiom is annotated by the built-in annotation properties and by the declared ones, which the loader appends to its own copy
                                    LoadIRIAnnotations(ont, new List<RDFResource>(BuiltInAnnotationProperties), (RDFResource)allDisjointClassesTriple.Subject, annAxiomsGraph, out List<OWLAnnotation> adjcAnnotations);
                                    disjointClasses.Annotations = adjcAnnotations;

                                    ont.ClassAxioms.Add(disjointClasses);
                                }
                            }
                    }
                    void LoadDisjointUnion(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple disjointUnionOfTriple in graph.SelectTriples(p: RDFVocabulary.OWL.DISJOINT_UNION_OF))
                        {
                            LoadClassExpression(ont, (RDFResource)disjointUnionOfTriple.Subject, out OWLClassExpression clsExp);
                            if (!(clsExp is OWLClass classIRI))
                                continue;

                            List<OWLClassExpression> disjointUnionMembers = new List<OWLClassExpression>();
                            RDFCollection disjointUnionMembersCollection = RDFModelUtilities.DeserializeCollectionFromGraph(graph, (RDFResource)disjointUnionOfTriple.Object, RDFModelEnums.RDFTripleFlavors.SPO);
                            foreach (RDFResource disjointUnionMember in disjointUnionMembersCollection.Items.Cast<RDFResource>())
                            {
                                LoadClassExpression(ont, disjointUnionMember, out OWLClassExpression clsMemberExp);
                                if (clsMemberExp != null)
                                    disjointUnionMembers.Add(clsMemberExp);
                            }

                            if (disjointUnionMembers.Count >= 2)
                            {
                                OWLDisjointUnion disjointUnion = new OWLDisjointUnion {
                                    ClassIRI = classIRI, ClassExpressions = disjointUnionMembers };

                                LoadAxiomAnnotations(ont, disjointUnionOfTriple, disjointUnion, annAxiomsGraph);

                                ont.ClassAxioms.Add(disjointUnion);
                            }
                        }
                    }
                    void LoadHasKey(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple hasKeyTriple in graph.SelectTriples(p: RDFVocabulary.OWL.HAS_KEY))
                        {
                            LoadClassExpression(ont, (RDFResource)hasKeyTriple.Subject, out OWLClassExpression clsExp);
                            if (!(clsExp is OWLClass))
                                continue;

                            List<OWLObjectPropertyExpression> haskeyOPMembers = new List<OWLObjectPropertyExpression>();
                            List<OWLDataProperty> haskeyDPMembers = new List<OWLDataProperty>();
                            RDFCollection haskeyMembersCollection = RDFModelUtilities.DeserializeCollectionFromGraph(graph, (RDFResource)hasKeyTriple.Object, RDFModelEnums.RDFTripleFlavors.SPO);
                            foreach (RDFResource hasKeyMember in haskeyMembersCollection.Items.Cast<RDFResource>())
                            {
                                LoadObjectPropertyExpression(ont, hasKeyMember, out OWLObjectPropertyExpression objPropMember);
                                if (objPropMember != null)
                                {
                                    haskeyOPMembers.Add(objPropMember);
                                    continue;
                                }
                                LoadDataPropertyExpression(ont, hasKeyMember, out OWLDataPropertyExpression dtPropMember);
                                if (dtPropMember is OWLDataProperty dtProp)
                                    haskeyDPMembers.Add(dtProp);
                            }

                            OWLHasKey hasKey = new OWLHasKey {
                                ClassExpression = clsExp, ObjectPropertyExpressions = haskeyOPMembers, DataProperties = haskeyDPMembers };

                            LoadAxiomAnnotations(ont, hasKeyTriple, hasKey, annAxiomsGraph);

                            ont.KeyAxioms.Add(hasKey);
                        }
                    }
                    void LoadDatatypeDefinition(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple datatypeTriple in typeGraph.SelectTriples(o: RDFVocabulary.RDFS.DATATYPE)
                                                               .Where(t => !((RDFResource)t.Subject).IsBlank))
                        {
                            if (!(graph.SelectTriples(s: (RDFResource)datatypeTriple.Subject, p: RDFVocabulary.OWL.EQUIVALENT_CLASS)
                                  .FirstOrDefault()?.Object is RDFResource equivalentDatatype))
                                continue;

                            LoadDataRangeExpression(ont, equivalentDatatype, out OWLDataRangeExpression drex);
                            if (drex == null)
                                continue;

                            OWLDatatypeDefinition datatypeDefinition = new OWLDatatypeDefinition
                            {
                                Datatype = ((RDFResource)datatypeTriple.Subject).ToEntity<OWLDatatype>(),
                                DataRangeExpression = drex
                            };

                            LoadAxiomAnnotations(ont, datatypeTriple, datatypeDefinition, annAxiomsGraph);

                            ont.DatatypeDefinitionAxioms.Add(datatypeDefinition);
                        }
                    }
                    void LoadSameIndividual(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple sameAsTriple in graph.SelectTriples(p: RDFVocabulary.OWL.SAME_AS))
                        {
                            LoadIndividualExpression(ont, (RDFResource)sameAsTriple.Subject, out OWLIndividualExpression leftIE);
                            LoadIndividualExpression(ont, (RDFResource)sameAsTriple.Object, out OWLIndividualExpression rightIE);

                            if (leftIE != null && rightIE != null)
                            {
                                OWLSameIndividual sameIndividual = new OWLSameIndividual {
                                    IndividualExpressions = new List<OWLIndividualExpression> { leftIE, rightIE } };

                                LoadAxiomAnnotations(ont, sameAsTriple, sameIndividual, annAxiomsGraph);

                                ont.AssertionAxioms.Add(sameIndividual);
                            }
                        }
                    }
                    void LoadDifferentIndividuals(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        //Load axioms built with owl:differentFrom
                        foreach (RDFTriple differentFromTriple in graph.SelectTriples(p: RDFVocabulary.OWL.DIFFERENT_FROM))
                        {
                            LoadIndividualExpression(ont, (RDFResource)differentFromTriple.Subject, out OWLIndividualExpression leftIE);
                            LoadIndividualExpression(ont, (RDFResource)differentFromTriple.Object, out OWLIndividualExpression rightIE);

                            if (leftIE != null && rightIE != null)
                            {
                                OWLDifferentIndividuals differentIndividuals = new OWLDifferentIndividuals {
                                    IndividualExpressions = new List<OWLIndividualExpression> { leftIE, rightIE } };

                                LoadAxiomAnnotations(ont, differentFromTriple, differentIndividuals, annAxiomsGraph);

                                ont.AssertionAxioms.Add(differentIndividuals);
                            }
                        }

                        //Load axioms built with owl:AllDifferent
                        foreach (RDFTriple allDifferentTriple in typeGraph.SelectTriples(o: RDFVocabulary.OWL.ALL_DIFFERENT))
                            if (graph.SelectTriples(s: (RDFResource)allDifferentTriple.Subject, p: RDFVocabulary.OWL.DISTINCT_MEMBERS)
                                  .FirstOrDefault()?.Object is RDFResource adiffCollectionRepresentative)
                            {
                                List<OWLIndividualExpression> adiffMembers = new List<OWLIndividualExpression>();

                                RDFCollection adiffCollection = RDFModelUtilities.DeserializeCollectionFromGraph(graph, adiffCollectionRepresentative, RDFModelEnums.RDFTripleFlavors.SPO);
                                foreach (RDFResource adiffMember in adiffCollection.Items.Cast<RDFResource>())
                                {
                                    LoadIndividualExpression(ont, adiffMember, out OWLIndividualExpression idvex);
                                    if (idvex != null)
                                        adiffMembers.Add(idvex);
                                }

                                if (adiffMembers.Count >= 2)
                                {
                                    OWLDifferentIndividuals differentIndividuals = new OWLDifferentIndividuals {
                                        IndividualExpressions = adiffMembers };

                                    //The axiom is annotated by the built-in annotation properties and by the declared ones, which the loader appends to its own copy
                                    LoadIRIAnnotations(ont, new List<RDFResource>(BuiltInAnnotationProperties), (RDFResource)allDifferentTriple.Subject, annAxiomsGraph, out List<OWLAnnotation> adjpAnnotations);
                                    differentIndividuals.Annotations = adjpAnnotations;

                                    ont.AssertionAxioms.Add(differentIndividuals);
                                }
                            }
                    }
                    void LoadObjectPropertyAssertions(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        OWLClass skosCollection = RDFVocabulary.SKOS.COLLECTION.ToEntity<OWLClass>();
                        OWLObjectProperty skosMember = RDFVocabulary.SKOS.MEMBER.ToEntity<OWLObjectProperty>();
                        foreach (RDFTriple objPropTriple in typeGraph.SelectTriples(o: RDFVocabulary.OWL.OBJECT_PROPERTY)
                                                              .Where(t => !((RDFResource)t.Subject).IsBlank))
                        {
                            #region SKOS
                            //S36:For any resource, every item in the list given as the value of the skos:memberList property is also a value of the skos:member property.
                            if (objPropTriple.Subject.Equals(RDFVocabulary.SKOS.MEMBER_LIST))
                            {
                                foreach (RDFTriple skosMemberListTriple in graph.SelectTriples(p: RDFVocabulary.SKOS.MEMBER_LIST))
                                {
                                    LoadIndividualExpression(ont, (RDFResource)skosMemberListTriple.Subject, out OWLIndividualExpression skosOrderedCollectionIE);

                                    if (skosOrderedCollectionIE != null)
                                    {
                                        RDFCollection skosOrderedCollectionMembers = RDFModelUtilities.DeserializeCollectionFromGraph(graph, (RDFResource)skosMemberListTriple.Object, RDFModelEnums.RDFTripleFlavors.SPO);
                                        foreach (RDFResource skosOrderedCollectionMember in skosOrderedCollectionMembers.Items.Cast<RDFResource>())
                                        {
                                            LoadIndividualExpression(ont, skosOrderedCollectionMember, out OWLIndividualExpression skosOrderedCollectionMemberIE);

                                            OWLObjectPropertyAssertion objPropAsn = new OWLObjectPropertyAssertion
                                            {
                                                ObjectPropertyExpression = skosMember,
                                                SourceIndividualExpression = skosOrderedCollectionIE,
                                                TargetIndividualExpression = skosOrderedCollectionMemberIE
                                            };

                                            LoadAxiomAnnotations(ont, skosMemberListTriple, objPropAsn, annAxiomsGraph);

                                            ont.AssertionAxioms.Add(objPropAsn);
                                        }
                                        //Complete transformation of skos:OrderedCollection into skos:Collection
                                        ont.AssertionAxioms.Add(new OWLClassAssertion(skosCollection) { IndividualExpression = skosOrderedCollectionIE });
                                    }
                                }
                                continue;
                            }
                            #endregion

                            OWLObjectProperty objProp = ((RDFResource)objPropTriple.Subject).ToEntity<OWLObjectProperty>();
                            foreach (RDFTriple objPropAsnTriple in graph.SelectTriples(p: (RDFResource)objPropTriple.Subject))
                            {
                                LoadIndividualExpression(ont, (RDFResource)objPropAsnTriple.Subject, out OWLIndividualExpression leftIE);
                                LoadIndividualExpression(ont, (RDFResource)objPropAsnTriple.Object, out OWLIndividualExpression rightIE);

                                if (leftIE != null && rightIE != null)
                                {
                                    OWLObjectPropertyAssertion objPropAsn = new OWLObjectPropertyAssertion {
                                        ObjectPropertyExpression = objProp,
                                        SourceIndividualExpression = leftIE,
                                        TargetIndividualExpression = rightIE };

                                    LoadAxiomAnnotations(ont, objPropAsnTriple, objPropAsn, annAxiomsGraph);

                                    ont.AssertionAxioms.Add(objPropAsn);
                                }
                            }
                        }
                    }
                    void LoadNegativeObjectPropertyAssertions(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        RDFSelectQuery query = new RDFSelectQuery()
                            .AddPatternGroup(new RDFPatternGroup()
                                .AddPattern(new RDFPattern(new RDFVariable("?NASN"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.NEGATIVE_PROPERTY_ASSERTION))
                                .AddPattern(new RDFPattern(new RDFVariable("?NASN"), RDFVocabulary.OWL.SOURCE_INDIVIDUAL, new RDFVariable("?SIDV")))
                                .AddPattern(new RDFPattern(new RDFVariable("?NASN"), RDFVocabulary.OWL.ASSERTION_PROPERTY, new RDFVariable("?OBJP")))
                                .AddPattern(new RDFPattern(new RDFVariable("?NASN"), RDFVocabulary.OWL.TARGET_INDIVIDUAL, new RDFVariable("?TIDV")))
                                .AddFilter(new RDFFilter(new RDFIsUriExpression(new RDFVariable("?OBJP")))));
                        RDFSelectQueryResult result = query.ApplyToGraph(graph);
                        foreach (DataRow resultRow in result.SelectResults.Rows)
                        {
                            //The asserted property must be an object property, as declared or recovered in the loader's view of the types
                            if (!IsObjectProperty((RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?OBJP"].ToString())))
                                continue;

                            LoadIndividualExpression(ont, (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?SIDV"].ToString()), out OWLIndividualExpression leftIE);
                            LoadIndividualExpression(ont, (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?TIDV"].ToString()), out OWLIndividualExpression rightIE);

                            if (leftIE != null && rightIE != null)
                            {
                                RDFResource axiomIRI = (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?NASN"].ToString());
                                OWLObjectProperty objProp = ((RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?OBJP"].ToString())).ToEntity<OWLObjectProperty>();

                                OWLNegativeObjectPropertyAssertion negObjPropAsn = new OWLNegativeObjectPropertyAssertion
                                {
                                    ObjectPropertyExpression = objProp,
                                    SourceIndividualExpression = leftIE,
                                    TargetIndividualExpression = rightIE
                                };

                                //The axiom is annotated by the built-in annotation properties and by the declared ones, which the loader appends to its own copy
                                LoadIRIAnnotations(ont, new List<RDFResource>(BuiltInAnnotationProperties), axiomIRI, annAxiomsGraph, out List<OWLAnnotation> nasnAnnotations);
                                negObjPropAsn.Annotations = nasnAnnotations;

                                ont.AssertionAxioms.Add(negObjPropAsn);
                            }
                        }
                    }
                    void LoadDataPropertyAssertions(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple dtPropTriple in typeGraph.SelectTriples(o: RDFVocabulary.OWL.DATATYPE_PROPERTY))
                        {
                            OWLDataProperty dtProp = ((RDFResource)dtPropTriple.Subject).ToEntity<OWLDataProperty>();
                            foreach (RDFTriple dtPropAsnTriple in graph.SelectTriples(p: (RDFResource)dtPropTriple.Subject))
                            {
                                LoadIndividualExpression(ont, (RDFResource)dtPropAsnTriple.Subject, out OWLIndividualExpression leftIE);

                                if (leftIE != null)
                                {
                                    OWLDataPropertyAssertion dtPropAsn = new OWLDataPropertyAssertion
                                    {
                                        DataProperty = dtProp,
                                        IndividualExpression = leftIE,
                                        Literal = new OWLLiteral((RDFLiteral)dtPropAsnTriple.Object)
                                    };

                                    LoadAxiomAnnotations(ont, dtPropAsnTriple, dtPropAsn, annAxiomsGraph);

                                    ont.AssertionAxioms.Add(dtPropAsn);
                                }
                            }
                        }
                    }
                    void LoadClassAssertions(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        RDFSelectQuery query = new RDFSelectQuery()
                            .AddPatternGroup(new RDFPatternGroup()
                                .AddPattern(new RDFPattern(new RDFVariable("?IDV"), RDFVocabulary.RDF.TYPE, new RDFVariable("?CLS")))
                                .AddBinaryPatternGroupMember(
                                    new RDFPattern(new RDFVariable("?CLS"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)
                                        .Union(new RDFPattern(new RDFVariable("?CLS"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS))
                                        .Union(new RDFPattern(new RDFVariable("?CLS"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.DEPRECATED_CLASS))
                                        .Union(new RDFPattern(new RDFVariable("?CLS"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.RESTRICTION)))
                                .AddFilter(new RDFFilter(new RDFNotExpression(new RDFSameTermExpression(new RDFVariable("?IDV"), new RDFVariable("?CLS")))))
                                .AddFilter(new RDFFilter(new RDFNotExpression(new RDFInExpression(new RDFVariable("?CLS"), new List<RDFPatternMember> {
                                    RDFVocabulary.RDF.LIST, RDFVocabulary.RDFS.CLASS, RDFVocabulary.OWL.CLASS, RDFVocabulary.OWL.DEPRECATED_CLASS, RDFVocabulary.OWL.RESTRICTION })))));
                        RDFSelectQueryResult result = query.ApplyToGraph(typeGraph);
                        foreach (DataRow resultRow in result.SelectResults.Rows)
                        {
                            RDFResource clsIRI = (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?CLS"].ToString());
                            RDFResource idvIRI = (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?IDV"].ToString());
                            LoadClassExpression(ont, clsIRI, out OWLClassExpression clsEx);
                            LoadIndividualExpression(ont, idvIRI, out OWLIndividualExpression idvEx);

                            if (idvEx != null && clsEx != null)
                            {
                                OWLClassAssertion classAssertion = new OWLClassAssertion {
                                    ClassExpression = clsEx, IndividualExpression = idvEx };

                                LoadAxiomAnnotations(ont, new RDFTriple(idvIRI, RDFVocabulary.RDF.TYPE, clsIRI), classAssertion, annAxiomsGraph);

                                ont.AssertionAxioms.Add(classAssertion);
                            }
                        }
                    }
                    void LoadNegativeDataPropertyAssertions(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        RDFSelectQuery query = new RDFSelectQuery()
                            .AddPatternGroup(new RDFPatternGroup()
                                .AddPattern(new RDFPattern(new RDFVariable("?NASN"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.NEGATIVE_PROPERTY_ASSERTION))
                                .AddPattern(new RDFPattern(new RDFVariable("?NASN"), RDFVocabulary.OWL.SOURCE_INDIVIDUAL, new RDFVariable("?SIDV")))
                                .AddPattern(new RDFPattern(new RDFVariable("?NASN"), RDFVocabulary.OWL.ASSERTION_PROPERTY, new RDFVariable("?DTP")))
                                .AddPattern(new RDFPattern(new RDFVariable("?NASN"), RDFVocabulary.OWL.TARGET_VALUE, new RDFVariable("?TVAL")))
                                .AddPattern(new RDFPattern(new RDFVariable("?DTP"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.DATATYPE_PROPERTY))
                                .AddFilter(new RDFFilter(new RDFIsUriExpression(new RDFVariable("?DTP"))))
                                .AddFilter(new RDFFilter(new RDFIsLiteralExpression(new RDFVariable("?TVAL")))));
                        RDFSelectQueryResult result = query.ApplyToGraph(graph);
                        foreach (DataRow resultRow in result.SelectResults.Rows)
                        {
                            LoadIndividualExpression(ont, (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?SIDV"].ToString()), out OWLIndividualExpression leftIE);

                            if (leftIE != null)
                            {
                                RDFResource axiomIRI = (RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?NASN"].ToString());
                                OWLDataProperty dtProp = ((RDFResource)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?DTP"].ToString())).ToEntity<OWLDataProperty>();
                                OWLLiteral litVal = new OWLLiteral((RDFLiteral)RDFQueryUtilities.ParseRDFPatternMember(resultRow["?TVAL"].ToString()));

                                OWLNegativeDataPropertyAssertion negDtPropAsn = new OWLNegativeDataPropertyAssertion
                                {
                                    DataProperty = dtProp,
                                    IndividualExpression = leftIE,
                                    Literal = litVal
                                };

                                //The axiom is annotated by the built-in annotation properties and by the declared ones, which the loader appends to its own copy
                                LoadIRIAnnotations(ont, new List<RDFResource>(BuiltInAnnotationProperties), axiomIRI, annAxiomsGraph, out List<OWLAnnotation> nasnAnnotations);
                                negDtPropAsn.Annotations = nasnAnnotations;

                                ont.AssertionAxioms.Add(negDtPropAsn);
                            }
                        }
                    }
                    void LoadAnnotationAssertions(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        //Annotation properties declared in the graph
                        List<OWLAnnotationProperty> declaredAnnotationProperties = ont.DeclarationAxioms.Where(dax => dax.Entity is OWLAnnotationProperty)
                                                                                                        .Select(dax => (OWLAnnotationProperty)dax.Entity)
                                                                                                        .ToList();

                        //The built-in annotation properties are implicitly declared in every OWL2 ontology:
                        //the ones not declared in the graph still need their assertions read, but get no declaration axiom
                        List<OWLAnnotationProperty> undeclaredBuiltInAnnotationProperties = BuiltInAnnotationProperties
                            .Where(builtInIRI => !declaredAnnotationProperties.Any(declaredProp => declaredProp.GetIRI().Equals(builtInIRI)))
                            .Select(builtInIRI => builtInIRI.ToEntity<OWLAnnotationProperty>())
                            .ToList();

                        //Annotation properties whose assertions are read: a built-in declared in the graph is iterated once only
                        List<OWLAnnotationProperty> assertedAnnotationProperties = new List<OWLAnnotationProperty>(declaredAnnotationProperties);
                        assertedAnnotationProperties.AddRange(undeclaredBuiltInAnnotationProperties);

                        //Annotation axioms already present (such as the owl:deprecated ones derived from owl:DeprecatedClass) must not be asserted twice
                        HashSet<string> knownAnnotationAxiomsXML = new HashSet<string>(ont.AnnotationAxioms.Select(annAxiom => annAxiom.GetXML()), StringComparer.Ordinal);

                        //The annotations of the ontology IRI are the header ones, which are read as ontology annotations
                        RDFResource ontologyIRI = new RDFResource(ont.IRI);

                        //Anonymous individuals found in the assertions already loaded: class assertions, positive and negative property assertions
                        //(on either side of an object one) and same or different individuals assertions. Mapping 3.2.5 annotates
                        //"each blank node or IRI x such that x is not in RIND", but this loader does not consume the triples of class expressions
                        //and lists (which the Mapping removes before this step) so the blanks of those must stay out: only the individuals are taken
                        HashSet<string> anonymousIndividualIRIs = new HashSet<string>(
                            ont.AssertionAxioms.OfType<OWLClassAssertion>().Select(asn => asn.IndividualExpression)
                                .Concat(ont.AssertionAxioms.OfType<OWLObjectPropertyAssertion>().SelectMany(asn => new[] { asn.SourceIndividualExpression, asn.TargetIndividualExpression }))
                                .Concat(ont.AssertionAxioms.OfType<OWLDataPropertyAssertion>().Select(asn => asn.IndividualExpression))
                                .Concat(ont.AssertionAxioms.OfType<OWLSameIndividual>().SelectMany(asn => asn.IndividualExpressions))
                                .Concat(ont.AssertionAxioms.OfType<OWLDifferentIndividuals>().SelectMany(asn => asn.IndividualExpressions))
                                .Concat(ont.AssertionAxioms.OfType<OWLNegativeObjectPropertyAssertion>().SelectMany(asn => new[] { asn.SourceIndividualExpression, asn.TargetIndividualExpression }))
                                .Concat(ont.AssertionAxioms.OfType<OWLNegativeDataPropertyAssertion>().Select(asn => asn.IndividualExpression))
                                .OfType<OWLAnonymousIndividual>()
                                .Select(anonymousIndividual => anonymousIndividual.GetIRI().ToString()), StringComparer.Ordinal);

                        assertedAnnotationProperties.ForEach(annProp =>
                        {
                            RDFResource annPropIRI = annProp.GetIRI();
                            RDFGraph annPropGraph = graph[p: annPropIRI];

                            //Any IRI can be annotated whether it is declared or not (OWL2 Mapping to RDF Graphs, section 3.2.5):
                            //a blank subject is read only when it is an anonymous individual, since the others are axiom reifications or class expressions
                            foreach (RDFTriple annPropTriple in annPropGraph.SelectTriples()
                                                                            .Where(triple => (!((RDFResource)triple.Subject).IsBlank || anonymousIndividualIRIs.Contains(NormalizeBlankNode((RDFResource)triple.Subject).ToString()))
                                                                                               && !triple.Subject.Equals(ontologyIRI)))
                            {
                                RDFResource subjectIRI = NormalizeBlankNode((RDFResource)annPropTriple.Subject);
                                var annAsn = annPropTriple.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO
                                    ? new OWLAnnotationAssertion(annProp, subjectIRI, NormalizeBlankNode((RDFResource)annPropTriple.Object))
                                    : new OWLAnnotationAssertion(annProp, subjectIRI, new OWLLiteral((RDFLiteral)annPropTriple.Object));

                                LoadAxiomAnnotations(ont, annPropTriple, annAsn, annAxiomsGraph);

                                //The signature is taken once the axiom annotations are loaded: they are part of the assertion's identity
                                if (knownAnnotationAxiomsXML.Add(annAsn.GetXML()))
                                    ont.AnnotationAxioms.Add(annAsn);
                            }
                        });

                        //A blank subject or value of an annotation assertion is an anonymous individual: it takes the IRI given to that individual
                        //by its other assertions, otherwise a blank node label that is not an xsd:NCName would split it in two (other IRIs stay as they are)
                        RDFResource NormalizeBlankNode(RDFResource resource)
                            => resource.IsBlank ? new OWLAnonymousIndividual(resource.ToString().Substring(6)).GetIRI() : resource;
                    }
                    void LoadSubAnnotationProperties(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple subPropTriple in graph.SelectTriples(p: RDFVocabulary.RDFS.SUB_PROPERTY_OF))
                        {
                            LoadAnnotationPropertyExpression(ont, (RDFResource)subPropTriple.Subject, out OWLAnnotationPropertyExpression leftAPex);
                            LoadAnnotationPropertyExpression(ont, (RDFResource)subPropTriple.Object, out OWLAnnotationPropertyExpression rightAPex);

                            if (leftAPex is OWLAnnotationProperty leftAP && rightAPex is OWLAnnotationProperty rightAP)
                            {
                                OWLSubAnnotationPropertyOf subAnnotationPropertyOf = new OWLSubAnnotationPropertyOf {
                                    SubAnnotationProperty = leftAP, SuperAnnotationProperty = rightAP };

                                LoadAxiomAnnotations(ont, subPropTriple, subAnnotationPropertyOf, annAxiomsGraph);

                                ont.AnnotationAxioms.Add(subAnnotationPropertyOf);
                            }
                        }
                    }
                    void LoadAnnotationPropertyDomain(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple domainTriple in graph.SelectTriples(p: RDFVocabulary.RDFS.DOMAIN))
                        {
                            LoadAnnotationPropertyExpression(ont, (RDFResource)domainTriple.Subject, out OWLAnnotationPropertyExpression annEXP);

                            if (annEXP is OWLAnnotationProperty annProp && domainTriple.Object is RDFResource domainObject)
                            {
                                OWLAnnotationPropertyDomain annotationPropertyDomain = new OWLAnnotationPropertyDomain {
                                    AnnotationProperty = annProp, IRI = domainObject.ToString() };

                                LoadAxiomAnnotations(ont, domainTriple, annotationPropertyDomain, annAxiomsGraph);

                                ont.AnnotationAxioms.Add(annotationPropertyDomain);
                            }
                        }
                    }
                    void LoadAnnotationPropertyRange(OWLOntology ont, RDFGraph annAxiomsGraph)
                    {
                        foreach (RDFTriple rangeTriple in graph.SelectTriples(p: RDFVocabulary.RDFS.RANGE))
                        {
                            LoadAnnotationPropertyExpression(ont, (RDFResource)rangeTriple.Subject, out OWLAnnotationPropertyExpression annEXP);

                            if (annEXP is OWLAnnotationProperty annProp && rangeTriple.Object is RDFResource rangeObject)
                            {
                                OWLAnnotationPropertyRange annotationPropertyRange = new OWLAnnotationPropertyRange {
                                    AnnotationProperty = annProp, IRI = rangeObject.ToString() };

                                LoadAxiomAnnotations(ont, rangeTriple, annotationPropertyRange, annAxiomsGraph);

                                ont.AnnotationAxioms.Add(annotationPropertyRange);
                            }
                        }
                    }

                    //Annotations
                    void LoadAxiomAnnotations(OWLOntology ont, RDFTriple axiomTriple, OWLAxiom axiom, RDFGraph annAxiomsGraph)
                    {
                        #region Guards
                        if (annAxiomsGraph.TriplesCount == 0)
                            return;
                        #endregion

                        RDFSelectQuery query = new RDFSelectQuery()
                            .AddPatternGroup(new RDFPatternGroup()
                                .AddPattern(new RDFPattern(new RDFVariable("?AXIOM"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.AXIOM))
                                .AddPattern(new RDFPattern(new RDFVariable("?AXIOM"), RDFVocabulary.OWL.ANNOTATED_SOURCE, axiomTriple.Subject))
                                .AddPattern(new RDFPattern(new RDFVariable("?AXIOM"), RDFVocabulary.OWL.ANNOTATED_PROPERTY, axiomTriple.Predicate))
                                .AddPattern(new RDFPattern(new RDFVariable("?AXIOM"), RDFVocabulary.OWL.ANNOTATED_TARGET, axiomTriple.Object))
                                .AddPattern(new RDFPattern(new RDFVariable("?AXIOM"), new RDFVariable("?ANNPROP"), new RDFVariable("?ANNVAL")))
                                .AddPattern(new RDFPattern(new RDFVariable("?ANNPROP"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ANNOTATION_PROPERTY)));
                        RDFSelectQueryResult result = query.ApplyToGraph(annAxiomsGraph);
                        foreach (DataRow resultRow in result.SelectResults.Rows)
                        {
                            RDFPatternMember axiomIRI = RDFQueryUtilities.ParseRDFPatternMember(resultRow["?AXIOM"].ToString());
                            RDFPatternMember annProp = RDFQueryUtilities.ParseRDFPatternMember(resultRow["?ANNPROP"].ToString());
                            RDFPatternMember annVal = RDFQueryUtilities.ParseRDFPatternMember(resultRow["?ANNVAL"].ToString());
                            RDFTriple annotationTriple = annVal is RDFResource annValRes
                                ? new RDFTriple((RDFResource)axiomIRI, (RDFResource)annProp, annValRes)
                                : new RDFTriple((RDFResource)axiomIRI, (RDFResource)annProp, (RDFLiteral)annVal);
                            OWLAnnotation annotation = annVal is RDFResource annValRes2
                                ? new OWLAnnotation(((RDFResource)annProp).ToEntity<OWLAnnotationProperty>(), annValRes2)
                                : new OWLAnnotation(((RDFResource)annProp).ToEntity<OWLAnnotationProperty>(), new OWLLiteral((RDFLiteral)annVal));

                            LoadNestedAnnotation(ont, annotationTriple, annotation, annAxiomsGraph);

                            axiom.Annotations.Add(annotation);
                        }
                    }
                    void LoadIRIAnnotations(OWLOntology ont, List<RDFResource> annotationProperties, RDFResource iri, RDFGraph annAxiomsGraph, out List<OWLAnnotation> annotations)
                    {
                        annotations = new List<OWLAnnotation>();

                        foreach (RDFTriple annPropTriple in typeGraph.SelectTriples(o: RDFVocabulary.OWL.ANNOTATION_PROPERTY)
                                                              .Where(t => !t.Subject.Equals(RDFVocabulary.OWL.VERSION_IRI)))
                        {
                            RDFResource annPropIRI = (RDFResource)annPropTriple.Subject;
                            if (!annotationProperties.Any(ap => ap.Equals(annPropIRI)))
                                annotationProperties.Add(annPropIRI);
                        }

                        foreach (RDFResource workingAnnotationProperty in annotationProperties)
                        {
                            OWLAnnotationProperty annotationProperty = workingAnnotationProperty.ToEntity<OWLAnnotationProperty>();
                            foreach (RDFTriple annotationTriple in graph.SelectTriples(s: iri, p: workingAnnotationProperty))
                            {
                                OWLAnnotation annotation = annotationTriple.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO
                                    ? new OWLAnnotation(annotationProperty, (RDFResource)annotationTriple.Object)
                                    : new OWLAnnotation(annotationProperty, new OWLLiteral((RDFLiteral)annotationTriple.Object));

                                LoadNestedAnnotation(ont, annotationTriple, annotation, annAxiomsGraph);

                                annotations.Add(annotation);
                            }
                        }
                    }
                    void LoadNestedAnnotation(OWLOntology ont, RDFTriple annotationTriple, OWLAnnotation annotation, RDFGraph annAxiomsGraph)
                    {
                        #region Guards
                        if (annAxiomsGraph.TriplesCount == 0)
                            return;
                        #endregion

                        RDFSelectQuery query = new RDFSelectQuery()
                            .AddPatternGroup(new RDFPatternGroup()
                                .AddPattern(new RDFPattern(new RDFVariable("?AXIOM"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.AXIOM))
                                .AddPattern(new RDFPattern(new RDFVariable("?AXIOM"), RDFVocabulary.OWL.ANNOTATED_SOURCE, annotationTriple.Subject))
                                .AddPattern(new RDFPattern(new RDFVariable("?AXIOM"), RDFVocabulary.OWL.ANNOTATED_PROPERTY, annotationTriple.Predicate))
                                .AddPattern(new RDFPattern(new RDFVariable("?AXIOM"), RDFVocabulary.OWL.ANNOTATED_TARGET, annotationTriple.Object))
                                .AddPattern(new RDFPattern(new RDFVariable("?AXIOM"), new RDFVariable("?ANNPROP"), new RDFVariable("?ANNVAL")))
                                .AddPattern(new RDFPattern(new RDFVariable("?ANNPROP"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ANNOTATION_PROPERTY)))
                            .AddModifier(new RDFLimitModifier(1));
                        RDFSelectQueryResult result = query.ApplyToGraph(annAxiomsGraph);
                        if (result.SelectResultsCount > 0)
                        {
                            DataRow resultRow = result.SelectResults.Rows[0];
                            RDFPatternMember axiom = RDFQueryUtilities.ParseRDFPatternMember(resultRow["?AXIOM"].ToString());
                            RDFPatternMember annProp = RDFQueryUtilities.ParseRDFPatternMember(resultRow["?ANNPROP"].ToString());
                            RDFPatternMember annVal = RDFQueryUtilities.ParseRDFPatternMember(resultRow["?ANNVAL"].ToString());
                            RDFTriple nestedAnnotationTriple = annVal is RDFResource annValRes
                                ? new RDFTriple((RDFResource)axiom, (RDFResource)annProp, annValRes)
                                : new RDFTriple((RDFResource)axiom, (RDFResource)annProp, (RDFLiteral)annVal);
                            annotation.Annotation = annVal is RDFResource annValRes2
                                ? new OWLAnnotation(((RDFResource)annProp).ToEntity<OWLAnnotationProperty>(), annValRes2)
                                : new OWLAnnotation(((RDFResource)annProp).ToEntity<OWLAnnotationProperty>(), new OWLLiteral((RDFLiteral)annVal));

                            LoadNestedAnnotation(ont, nestedAnnotationTriple, annotation.Annotation, annAxiomsGraph);
                        }
                    }

                    //Rules
                    void LoadRules(OWLOntology ont)
                    {
                        OWLAnnotationProperty label = RDFVocabulary.RDFS.LABEL.ToEntity<OWLAnnotationProperty>();
                        OWLAnnotationProperty comment = RDFVocabulary.RDFS.COMMENT.ToEntity<OWLAnnotationProperty>();
                        foreach (RDFTriple ruleTriple in typeGraph.SelectTriples(o: RDFVocabulary.SWRL.IMP))
                        {
                            SWRLRule rule = new SWRLRule();
                            RDFResource ruleSubject = (RDFResource)ruleTriple.Subject;
                            RDFGraph ruleGraph = graph[s: ruleSubject];

                            //Load annotations
                            foreach (RDFTriple ruleLabel in ruleGraph.SelectTriples(p: RDFVocabulary.RDFS.LABEL))
                            {
                                switch (ruleLabel.Object)
                                {
                                    case RDFLiteral ruleLabelLit:
                                        rule.Annotations.Add(new OWLAnnotation(label, new OWLLiteral(ruleLabelLit)));
                                        break;
                                    case RDFResource ruleLabelRes:
                                        rule.Annotations.Add(new OWLAnnotation(label, ruleLabelRes));
                                        break;
                                }
                            }
                            foreach (RDFTriple ruleComment in ruleGraph.SelectTriples(p: RDFVocabulary.RDFS.COMMENT))
                            {
                                switch (ruleComment.Object)
                                {
                                    case RDFLiteral ruleCommentLit:
                                        rule.Annotations.Add(new OWLAnnotation(comment, new OWLLiteral(ruleCommentLit)));
                                        break;
                                    case RDFResource ruleCommentRes:
                                        rule.Annotations.Add(new OWLAnnotation(comment, ruleCommentRes));
                                        break;
                                }
                            }
                            foreach (OWLAnnotationProperty annProp in ont.DeclarationAxioms.Where(dax => dax.Entity is OWLAnnotationProperty)
                                                                                           .Select(dax => (OWLAnnotationProperty)dax.Entity))
                            {
                                RDFResource annPropIRI = annProp.GetIRI();
                                if (!annPropIRI.Equals(RDFVocabulary.RDFS.COMMENT) && !annPropIRI.Equals(RDFVocabulary.RDFS.LABEL))
                                {
                                    foreach (RDFTriple ruleCustomAnnotation in ruleGraph.SelectTriples(p: annPropIRI))
                                        switch (ruleCustomAnnotation.Object)
                                        {
                                            case RDFLiteral ruleCustomAnnotationLit:
                                                rule.Annotations.Add(new OWLAnnotation(annPropIRI.ToEntity<OWLAnnotationProperty>(), new OWLLiteral(ruleCustomAnnotationLit)));
                                                break;
                                            case RDFResource ruleCustomAnnotationRes:
                                                rule.Annotations.Add(new OWLAnnotation(annPropIRI.ToEntity<OWLAnnotationProperty>(), ruleCustomAnnotationRes));
                                                break;
                                        }
                                }
                            }

                            //Load antecedent
                            if (ruleGraph.SelectTriples(p: RDFVocabulary.SWRL.BODY).FirstOrDefault()?.Object is RDFResource ruleAntecedent
                                 && typeGraph.SelectTriples(s: ruleAntecedent, o: RDFVocabulary.SWRL.ATOMLIST).Count == 1)
                            {
                                RDFCollection antecedentItems = RDFModelUtilities.DeserializeCollectionFromGraph(graph, ruleAntecedent, RDFModelEnums.RDFTripleFlavors.SPO, true);
                                if (antecedentItems.ItemsCount > 0)
                                {
                                    SWRLAntecedent antecedent = new SWRLAntecedent();
                                    antecedentItems.Items.ForEach(antecedentItem =>
                                    {
                                        //ClassAtom
                                        if (TryLoadClassAtom(ont, antecedentItem, out SWRLClassAtom classAtom))
                                            antecedent.Atoms.Add(classAtom);
                                        //DataRangeAtom
                                        else if (TryLoadDataRangeAtom(ont, antecedentItem, out SWRLDataRangeAtom datarangeAtom))
                                            antecedent.Atoms.Add(datarangeAtom);
                                        //DataPropertyAtom
                                        else if (TryLoadDataPropertyAtom(ont, antecedentItem, out SWRLDataPropertyAtom datapropertyAtom))
                                            antecedent.Atoms.Add(datapropertyAtom);
                                        //ObjectPropertyAtom
                                        else if (TryLoadObjectPropertyAtom(ont, antecedentItem, out SWRLObjectPropertyAtom objectpropertyAtom))
                                            antecedent.Atoms.Add(objectpropertyAtom);
                                        //SameIndividualAtom
                                        else if (TryLoadSameIndividualAtom(ont, antecedentItem, out SWRLSameIndividualAtom sameindividualAtom))
                                            antecedent.Atoms.Add(sameindividualAtom);
                                        //DifferentIndividualsAtom
                                        else if (TryLoadDifferentIndividualsAtom(ont, antecedentItem, out SWRLDifferentIndividualsAtom differentindividualAtom))
                                            antecedent.Atoms.Add(differentindividualAtom);
                                        //BuiltinAtom
                                        else if (TryLoadBuiltinAtom(ont, antecedentItem, out SWRLBuiltIn builtin))
                                            antecedent.BuiltIns.Add(builtin);
                                        //AnnotationPropertyAtom
                                        else if (TryLoadAnnotationPropertyAtom(ont, antecedentItem, out SWRLAnnotationPropertyAtom annotationpropertyAtom))
                                            antecedent.Atoms.Add(annotationpropertyAtom);
                                    });
                                    rule.Antecedent = antecedent;
                                }
                            }

                            //Load consequent
                            if (ruleGraph.SelectTriples(p: RDFVocabulary.SWRL.HEAD).FirstOrDefault()?.Object is RDFResource ruleConsequent
                                 && typeGraph.SelectTriples(s: ruleConsequent, o: RDFVocabulary.SWRL.ATOMLIST).Count == 1)
                            {
                                RDFCollection consequentItems = RDFModelUtilities.DeserializeCollectionFromGraph(graph, ruleConsequent, RDFModelEnums.RDFTripleFlavors.SPO, true);
                                if (consequentItems.ItemsCount > 0)
                                {
                                    SWRLConsequent consequent = new SWRLConsequent();
                                    consequentItems.Items.ForEach(consequentItem =>
                                    {
                                        //ClassAtom
                                        if (TryLoadClassAtom(ont, consequentItem, out SWRLClassAtom classAtom))
                                            consequent.Atoms.Add(classAtom);
                                        //DataRangeAtom
                                        else if (TryLoadDataRangeAtom(ont, consequentItem, out SWRLDataRangeAtom datarangeAtom))
                                            consequent.Atoms.Add(datarangeAtom);
                                        //DataPropertyAtom
                                        else if (TryLoadDataPropertyAtom(ont, consequentItem, out SWRLDataPropertyAtom datapropertyAtom))
                                            consequent.Atoms.Add(datapropertyAtom);
                                        //ObjectPropertyAtom
                                        else if (TryLoadObjectPropertyAtom(ont, consequentItem, out SWRLObjectPropertyAtom objectpropertyAtom))
                                            consequent.Atoms.Add(objectpropertyAtom);
                                        //SameIndividualAtom
                                        else if (TryLoadSameIndividualAtom(ont, consequentItem, out SWRLSameIndividualAtom sameindividualAtom))
                                            consequent.Atoms.Add(sameindividualAtom);
                                        //DifferentIndividualsAtom
                                        else if (TryLoadDifferentIndividualsAtom(ont, consequentItem, out SWRLDifferentIndividualsAtom differentindividualAtom))
                                            consequent.Atoms.Add(differentindividualAtom);
                                        //AnnotationPropertyAtom
                                        else if (TryLoadAnnotationPropertyAtom(ont, consequentItem, out SWRLAnnotationPropertyAtom annotationpropertyAtom))
                                            consequent.Atoms.Add(annotationpropertyAtom);
                                    });
                                    rule.Consequent = consequent;
                                }
                            }

                            ont.Rules.Add(rule);
                        }
                    }
                    bool TryLoadClassAtom(OWLOntology ont, RDFPatternMember antecedentItem, out SWRLClassAtom classAtom)
                    {
                        if (antecedentItem is RDFResource antecedentItemResource
                             && typeGraph.SelectTriples(s: antecedentItemResource, o: RDFVocabulary.SWRL.CLASS_ATOM).Count == 1
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.CLASS_PREDICATE).FirstOrDefault()?.Object is RDFResource classPredicate
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.ARGUMENT1).FirstOrDefault()?.Object is RDFResource arg1)
                        {
                            LoadClassExpression(ont, classPredicate, out OWLClassExpression classExp);
                            if (classExp != null)
                            {
                                classAtom = new SWRLClassAtom { Predicate = classExp };

                                //Argument1
                                string arg1Str = arg1.ToString();
                                if (arg1Str.StartsWith("urn:swrl:var#", StringComparison.OrdinalIgnoreCase))
                                    classAtom.LeftArgument = new SWRLVariableArgument(new RDFVariable($"?{arg1Str.Replace("urn:swrl:var#", string.Empty)}"));
                                else
                                    classAtom.LeftArgument = new SWRLIndividualArgument(arg1);

                                return true;
                            }
                        }
                        classAtom = null;
                        return false;
                    }
                    bool TryLoadDataRangeAtom(OWLOntology ont, RDFPatternMember antecedentItem, out SWRLDataRangeAtom datarangeAtom)
                    {
                        if (antecedentItem is RDFResource antecedentItemResource
                             && typeGraph.SelectTriples(s: antecedentItemResource, o: RDFVocabulary.SWRL.DATARANGE_ATOM).Count == 1
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.DATARANGE).FirstOrDefault()?.Object is RDFResource datarange
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.ARGUMENT1).FirstOrDefault()?.Object is RDFPatternMember arg1)
                        {
                            LoadDataRangeExpression(ont, datarange, out OWLDataRangeExpression drangeExp);
                            if (drangeExp != null)
                            {
                                datarangeAtom = new SWRLDataRangeAtom { Predicate = drangeExp };
                                switch (arg1)
                                {
                                    case RDFLiteral arg1Lit:
                                        datarangeAtom.LeftArgument = new SWRLLiteralArgument(arg1Lit);
                                        return true;
                                    case RDFResource arg1Res:
                                    {
                                        string arg1Str = arg1Res.ToString();
                                        if (arg1Str.StartsWith("urn:swrl:var#", StringComparison.OrdinalIgnoreCase))
                                        {
                                            datarangeAtom.LeftArgument = new SWRLVariableArgument(new RDFVariable($"?{arg1Str.Replace("urn:swrl:var#", string.Empty)}"));
                                            return true;
                                        }

                                        break;
                                    }
                                }
                            }
                        }
                        datarangeAtom = null;
                        return false;
                    }
                    bool TryLoadDataPropertyAtom(OWLOntology ont, RDFPatternMember antecedentItem, out SWRLDataPropertyAtom datapropertyAtom)
                    {
                        if (antecedentItem is RDFResource antecedentItemResource
                             && typeGraph.SelectTriples(s: antecedentItemResource, o: RDFVocabulary.SWRL.DATAVALUED_PROPERTY_ATOM).Count == 1
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.PROPERTY_PREDICATE).FirstOrDefault()?.Object is RDFResource propertyPredicate
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.ARGUMENT1).FirstOrDefault()?.Object is RDFResource arg1
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.ARGUMENT2).FirstOrDefault()?.Object is RDFPatternMember arg2)
                        {
                            LoadDataPropertyExpression(ont, propertyPredicate, out OWLDataPropertyExpression dtpropExp);
                            if (dtpropExp != null)
                            {
                                datapropertyAtom = new SWRLDataPropertyAtom { Predicate = dtpropExp };

                                //Argument1
                                string arg1Str = arg1.ToString();
                                if (arg1Str.StartsWith("urn:swrl:var#", StringComparison.OrdinalIgnoreCase))
                                    datapropertyAtom.LeftArgument = new SWRLVariableArgument(new RDFVariable($"?{arg1Str.Replace("urn:swrl:var#", string.Empty)}"));
                                else
                                    datapropertyAtom.LeftArgument = new SWRLIndividualArgument(arg1);

                                //Argument2
                                switch (arg2)
                                {
                                    case RDFLiteral arg2Lit:
                                        datapropertyAtom.RightArgument = new SWRLLiteralArgument(arg2Lit);
                                        return true;
                                    case RDFResource arg2Res:
                                    {
                                        string arg2Str = arg2Res.ToString();
                                        if (arg2Str.StartsWith("urn:swrl:var#", StringComparison.OrdinalIgnoreCase))
                                        {
                                            datapropertyAtom.RightArgument = new SWRLVariableArgument(new RDFVariable($"?{arg2Str.Replace("urn:swrl:var#", string.Empty)}"));
                                            return true;
                                        }
                                        break;
                                    }
                                }
                            }
                        }
                        datapropertyAtom = null;
                        return false;
                    }
                    bool TryLoadObjectPropertyAtom(OWLOntology ont, RDFPatternMember antecedentItem, out SWRLObjectPropertyAtom objectpropertyAtom)
                    {
                        if (antecedentItem is RDFResource antecedentItemResource
                             && typeGraph.SelectTriples(s: antecedentItemResource, o: RDFVocabulary.SWRL.INDIVIDUAL_PROPERTY_ATOM).Count == 1
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.PROPERTY_PREDICATE).FirstOrDefault()?.Object is RDFResource propertyPredicate
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.ARGUMENT1).FirstOrDefault()?.Object is RDFResource arg1
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.ARGUMENT2).FirstOrDefault()?.Object is RDFResource arg2)
                        {
                            LoadObjectPropertyExpression(ont, propertyPredicate, out OWLObjectPropertyExpression objpropExp);
                            if (objpropExp != null)
                            {
                                objectpropertyAtom = new SWRLObjectPropertyAtom { Predicate = objpropExp };

                                //Argument1
                                string arg1Str = arg1.ToString();
                                if (arg1Str.StartsWith("urn:swrl:var#", StringComparison.OrdinalIgnoreCase))
                                    objectpropertyAtom.LeftArgument = new SWRLVariableArgument(new RDFVariable($"?{arg1Str.Replace("urn:swrl:var#", string.Empty)}"));
                                else
                                    objectpropertyAtom.LeftArgument = new SWRLIndividualArgument(arg1);

                                //Argument2
                                string arg2Str = arg2.ToString();
                                if (arg2Str.StartsWith("urn:swrl:var#", StringComparison.OrdinalIgnoreCase))
                                    objectpropertyAtom.RightArgument = new SWRLVariableArgument(new RDFVariable($"?{arg2Str.Replace("urn:swrl:var#", string.Empty)}"));
                                else
                                    objectpropertyAtom.RightArgument = new SWRLIndividualArgument(arg2);

                                return true;
                            }
                        }
                        objectpropertyAtom = null;
                        return false;
                    }
                    bool TryLoadAnnotationPropertyAtom(OWLOntology ont, RDFPatternMember antecedentItem, out SWRLAnnotationPropertyAtom annotationpropertyAtom)
                    {
                        if (antecedentItem is RDFResource antecedentItemResource
                             && typeGraph.SelectTriples(s: antecedentItemResource, o: SWRLAnnotationPropertyAtom.AnnotationPropertyAtomIRI).Count == 1
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.PROPERTY_PREDICATE).FirstOrDefault()?.Object is RDFResource propertyPredicate
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.ARGUMENT1).FirstOrDefault()?.Object is RDFResource arg1
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.ARGUMENT2).FirstOrDefault()?.Object is RDFPatternMember arg2)
                        {
                            LoadAnnotationPropertyExpression(ont, propertyPredicate, out OWLAnnotationPropertyExpression annpropExp);
                            if (annpropExp != null)
                            {
                                annotationpropertyAtom = new SWRLAnnotationPropertyAtom { Predicate = annpropExp };

                                //Argument1
                                string arg1Str = arg1.ToString();
                                if (arg1Str.StartsWith("urn:swrl:var#", StringComparison.OrdinalIgnoreCase))
                                    annotationpropertyAtom.LeftArgument = new SWRLVariableArgument(new RDFVariable($"?{arg1Str.Replace("urn:swrl:var#", string.Empty)}"));
                                else
                                    annotationpropertyAtom.LeftArgument = new SWRLIndividualArgument(arg1);

                                //Argument2
                                switch (arg2)
                                {
                                    case RDFLiteral arg2Lit:
                                        annotationpropertyAtom.RightArgument = new SWRLLiteralArgument(arg2Lit);
                                        return true;
                                    case RDFResource arg2Res:
                                        {
                                            string arg2Str = arg2Res.ToString();
                                            if (arg2Str.StartsWith("urn:swrl:var#", StringComparison.OrdinalIgnoreCase))
                                            {
                                                annotationpropertyAtom.RightArgument = new SWRLVariableArgument(new RDFVariable($"?{arg2Str.Replace("urn:swrl:var#", string.Empty)}"));
                                                return true;
                                            }
                                            break;
                                        }
                                }
                            }
                        }
                        annotationpropertyAtom = null;
                        return false;
                    }
                    bool TryLoadSameIndividualAtom(OWLOntology ont, RDFPatternMember antecedentItem, out SWRLSameIndividualAtom sameindividualAtom)
                    {
                        if (antecedentItem is RDFResource antecedentItemResource
                             && typeGraph.SelectTriples(s: antecedentItemResource, o: RDFVocabulary.SWRL.SAME_INDIVIDUAL_ATOM).Count == 1
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.ARGUMENT1).FirstOrDefault()?.Object is RDFResource arg1
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.ARGUMENT2).FirstOrDefault()?.Object is RDFResource arg2)
                        {
                            sameindividualAtom = new SWRLSameIndividualAtom { Predicate = SWRLSameIndividualAtom.SameAs };

                            //Argument1
                            string arg1Str = arg1.ToString();
                            if (arg1Str.StartsWith("urn:swrl:var#", StringComparison.OrdinalIgnoreCase))
                                sameindividualAtom.LeftArgument = new SWRLVariableArgument(new RDFVariable($"?{arg1Str.Replace("urn:swrl:var#", string.Empty)}"));
                            else
                                sameindividualAtom.LeftArgument = new SWRLIndividualArgument(arg1);

                            //Argument2
                            string arg2Str = arg2.ToString();
                            if (arg2Str.StartsWith("urn:swrl:var#", StringComparison.OrdinalIgnoreCase))
                                sameindividualAtom.RightArgument = new SWRLVariableArgument(new RDFVariable($"?{arg2Str.Replace("urn:swrl:var#", string.Empty)}"));
                            else
                                sameindividualAtom.RightArgument = new SWRLIndividualArgument(arg2);

                            return true;
                        }
                        sameindividualAtom = null;
                        return false;
                    }
                    bool TryLoadDifferentIndividualsAtom(OWLOntology ont, RDFPatternMember antecedentItem, out SWRLDifferentIndividualsAtom differentindividualsAtom)
                    {
                        if (antecedentItem is RDFResource antecedentItemResource
                             && typeGraph.SelectTriples(s: antecedentItemResource, o: RDFVocabulary.SWRL.DIFFERENT_INDIVIDUALS_ATOM).Count == 1
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.ARGUMENT1).FirstOrDefault()?.Object is RDFResource arg1
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.ARGUMENT2).FirstOrDefault()?.Object is RDFResource arg2)
                        {
                            differentindividualsAtom = new SWRLDifferentIndividualsAtom { Predicate = SWRLDifferentIndividualsAtom.DifferentFrom };

                            //Argument1
                            string arg1Str = arg1.ToString();
                            if (arg1Str.StartsWith("urn:swrl:var#", StringComparison.OrdinalIgnoreCase))
                                differentindividualsAtom.LeftArgument = new SWRLVariableArgument(new RDFVariable($"?{arg1Str.Replace("urn:swrl:var#", string.Empty)}"));
                            else
                                differentindividualsAtom.LeftArgument = new SWRLIndividualArgument(arg1);

                            //Argument2
                            string arg2Str = arg2.ToString();
                            if (arg2Str.StartsWith("urn:swrl:var#", StringComparison.OrdinalIgnoreCase))
                                differentindividualsAtom.RightArgument = new SWRLVariableArgument(new RDFVariable($"?{arg2Str.Replace("urn:swrl:var#", string.Empty)}"));
                            else
                                differentindividualsAtom.RightArgument = new SWRLIndividualArgument(arg2);

                            return true;
                        }
                        differentindividualsAtom = null;
                        return false;
                    }
                    bool TryLoadBuiltinAtom(OWLOntology ont, RDFPatternMember antecedentItem, out SWRLBuiltIn builtin)
                    {
                        if (antecedentItem is RDFResource antecedentItemResource
                             && typeGraph.SelectTriples(s: antecedentItemResource, o: RDFVocabulary.SWRL.BUILTIN_ATOM).Count == 1
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.BUILTIN_PROP).FirstOrDefault()?.Object is RDFResource builtinProperty
                             && graph.SelectTriples(s: antecedentItemResource, p: RDFVocabulary.SWRL.ARGUMENTS).FirstOrDefault()?.Object is RDFResource arguments)
                        {
                            //Predicate
                            builtin = new SWRLBuiltIn { IRI = builtinProperty.ToString() };

                            //Arguments
                            RDFCollection argumentsColl = RDFModelUtilities.DeserializeCollectionFromGraph(graph, arguments, RDFModelEnums.RDFTripleFlavors.SPO, true);
                            foreach (RDFPatternMember argument in argumentsColl.Items)
                                switch (argument)
                                {
                                    case RDFLiteral arg2Lit:
                                        builtin.Arguments.Add(new SWRLLiteralArgument(arg2Lit));
                                        break;
                                    case RDFResource arg2Res:
                                    {
                                        string arg2Str = arg2Res.ToString();
                                        if (arg2Str.StartsWith("urn:swrl:var#", StringComparison.OrdinalIgnoreCase))
                                            builtin.Arguments.Add(new SWRLVariableArgument(new RDFVariable($"?{arg2Str.Replace("urn:swrl:var#", string.Empty)}")));
                                        else
                                            builtin.Arguments.Add(new SWRLIndividualArgument(arg2Res));
                                        break;
                                    }
                                }

                            return true;
                        }
                        builtin = null;
                        return false;
                    }

                    //Expressions
                    void LoadAnnotationPropertyExpression(OWLOntology ont, RDFResource apIRI, out OWLAnnotationPropertyExpression apex)
                    {
                        apex = null;
                        if (typeGraph.SelectTriples(s: apIRI, o: RDFVocabulary.OWL.ANNOTATION_PROPERTY).Count > 0)
                            apex = apIRI.ToEntity<OWLAnnotationProperty>();
                    }
                    bool IsObjectProperty(RDFResource propIRI)
                        => typeGraph.SelectTriples(s: propIRI, o: RDFVocabulary.OWL.OBJECT_PROPERTY).Count > 0;
                    void LoadObjectPropertyExpression(OWLOntology ont, RDFResource opIRI, out OWLObjectPropertyExpression opex)
                    {
                        opex = null;
                        if (opIRI.IsBlank && graph.SelectTriples(s: opIRI, p: RDFVocabulary.OWL.INVERSE_OF).FirstOrDefault()?.Object is RDFResource objectProperty)
                            opex = new OWLObjectInverseOf(objectProperty.ToEntity<OWLObjectProperty>());
                        else if (IsObjectProperty(opIRI))
                            opex = opIRI.ToEntity<OWLObjectProperty>();
                    }
                    void LoadDataPropertyExpression(OWLOntology ont, RDFResource dpIRI, out OWLDataPropertyExpression dpex)
                    {
                        dpex = null;
                        if (typeGraph.SelectTriples(s: dpIRI, o: RDFVocabulary.OWL.DATATYPE_PROPERTY).Count > 0)
                            dpex = dpIRI.ToEntity<OWLDataProperty>();
                    }
                    void LoadIndividualExpression(OWLOntology ont, RDFResource idvIRI, out OWLIndividualExpression idvex)
                    {
                        //A blank node is an anonymous individual: every other IRI is a named individual without needing a declaration or a type (OWL2 Structural Specification, section 5.8.1)
                        if (idvIRI.IsBlank)
                            idvex = new OWLAnonymousIndividual(idvIRI.ToString().Substring(6));
                        else
                            idvex = idvIRI.ToEntity<OWLNamedIndividual>();
                    }
                    void LoadClassExpression(OWLOntology ont, RDFResource clsIRI, out OWLClassExpression clex)
                    {
                        clex = null;
                        RDFGraph clsGraph = graph[s: clsIRI];

                        #region Restriction
                        if (clsGraph.SelectTriples(p: RDFVocabulary.RDF.TYPE, o: RDFVocabulary.OWL.RESTRICTION).Count > 0)
                        {
                            #region AllValuesFrom
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.ALL_VALUES_FROM).FirstOrDefault()?.Object is RDFResource allValuesFrom)
                            {
                                LoadObjectAllValuesFrom(ont, clsIRI, allValuesFrom, out OWLObjectAllValuesFrom objAVF);
                                if (objAVF != null)
                                {
                                    clex = objAVF;
                                    return;
                                }
                                LoadDataAllValuesFrom(ont, clsIRI, allValuesFrom, out OWLDataAllValuesFrom dtAVF);
                                if (dtAVF != null)
                                {
                                    clex = dtAVF;
                                    return;
                                }
                            }
                            #endregion

                            #region SomeValuesFrom
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.SOME_VALUES_FROM).FirstOrDefault()?.Object is RDFResource someValuesFrom)
                            {
                                LoadObjectSomeValuesFrom(ont, clsIRI, someValuesFrom, out OWLObjectSomeValuesFrom objSVF);
                                if (objSVF != null)
                                {
                                    clex = objSVF;
                                    return;
                                }
                                LoadDataSomeValuesFrom(ont, clsIRI, someValuesFrom, out OWLDataSomeValuesFrom dtSVF);
                                if (dtSVF != null)
                                {
                                    clex = dtSVF;
                                    return;
                                }
                            }
                            #endregion

                            #region HasSelf
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.HAS_SELF, l: RDFTypedLiteral.True).Count > 0)
                            {
                                LoadObjectHasSelf(ont, clsIRI, out OWLObjectHasSelf objHS);
                                if (objHS != null)
                                {
                                    clex = objHS;
                                    return;
                                }
                            }
                            #endregion

                            #region HasValue
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.HAS_VALUE).Count > 0)
                            {
                                LoadObjectHasValue(ont, clsIRI, out OWLObjectHasValue objHV);
                                if (objHV != null)
                                {
                                    clex = objHV;
                                    return;
                                }
                                LoadDataHasValue(ont, clsIRI, out OWLDataHasValue dtHV);
                                if (dtHV != null)
                                {
                                    clex = dtHV;
                                    return;
                                }
                            }
                            #endregion

                            #region ExactCardinality
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.CARDINALITY).Count > 0
                                || clsGraph.SelectTriples(p: RDFVocabulary.OWL.QUALIFIED_CARDINALITY).Count > 0)
                            {
                                LoadObjectExactCardinality(ont, clsIRI, out OWLObjectExactCardinality objEXCR);
                                if (objEXCR != null)
                                {
                                    clex = objEXCR;
                                    return;
                                }
                                LoadDataExactCardinality(ont, clsIRI, out OWLDataExactCardinality dtEXCR);
                                if (dtEXCR != null)
                                {
                                    clex = dtEXCR;
                                    return;
                                }
                            }
                            #endregion

                            #region MinCardinality
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.MIN_CARDINALITY).Count > 0
                                || clsGraph.SelectTriples(p: RDFVocabulary.OWL.MIN_QUALIFIED_CARDINALITY).Count > 0)
                            {
                                LoadObjectMinCardinality(ont, clsIRI, out OWLObjectMinCardinality objMINCR);
                                if (objMINCR != null)
                                {
                                    clex = objMINCR;
                                    return;
                                }
                                LoadDataMinCardinality(ont, clsIRI, out OWLDataMinCardinality dtMINCR);
                                if (dtMINCR != null)
                                {
                                    clex = dtMINCR;
                                    return;
                                }
                            }
                            #endregion

                            #region MaxCardinality
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.MAX_CARDINALITY).Count > 0
                                || clsGraph.SelectTriples(p: RDFVocabulary.OWL.MAX_QUALIFIED_CARDINALITY).Count > 0)
                            {
                                LoadObjectMaxCardinality(ont, clsIRI, out OWLObjectMaxCardinality objMAXCR);
                                if (objMAXCR != null)
                                {
                                    clex = objMAXCR;
                                    return;
                                }
                                LoadDataMaxCardinality(ont, clsIRI, out OWLDataMaxCardinality dtMAXCR);
                                if (dtMAXCR != null)
                                {
                                    clex = dtMAXCR;
                                    return;
                                }
                            }
                            #endregion
                        }
                        #endregion

                        #region Composite/Enumerate/Class
                        if (clsGraph.SelectTriples(p: RDFVocabulary.RDF.TYPE, o: RDFVocabulary.OWL.CLASS).Count > 0
                            || clsGraph.SelectTriples(p: RDFVocabulary.RDF.TYPE, o: RDFVocabulary.RDFS.CLASS).Count > 0
                            || clsGraph.SelectTriples(p: RDFVocabulary.RDF.TYPE, o: RDFVocabulary.OWL.DEPRECATED_CLASS).Count > 0)
                        {
                            //CLASS
                            if (!clsIRI.IsBlank)
                            {
                                clex = clsIRI.ToEntity<OWLClass>();
                                return;
                            }

                            //COMPOSITE
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.UNION_OF).Count > 0
                                || clsGraph.SelectTriples(p: RDFVocabulary.OWL.INTERSECTION_OF).Count > 0
                                || clsGraph.SelectTriples(p: RDFVocabulary.OWL.COMPLEMENT_OF).Count > 0)
                            {
                                #region UnionOf
                                LoadObjectUnionOf(ont, clsIRI, out OWLObjectUnionOf objUNOF);
                                if (objUNOF != null)
                                {
                                    clex = objUNOF;
                                    return;
                                }
                                #endregion

                                #region IntersectionOf
                                LoadObjectIntersectionOf(ont, clsIRI, out OWLObjectIntersectionOf objINTOF);
                                if (objINTOF != null)
                                {
                                    clex = objINTOF;
                                    return;
                                }
                                #endregion

                                #region ComplementOf
                                LoadObjectComplementOf(ont, clsIRI, out OWLObjectComplementOf objCMPOF);
                                if (objCMPOF != null)
                                {
                                    clex = objCMPOF;
                                    return;
                                }
                                #endregion
                            }

                            //ENUMERATE
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.ONE_OF).Count > 0)
                            {
                                #region OneOf
                                LoadObjectOneOf(ont, clsIRI, out OWLObjectOneOf objONEOF);
                                if (objONEOF != null)
                                {
                                    clex = objONEOF;
                                    return;
                                }
                                #endregion
                            }

                            //COMPATIBILITY WITH OWL 1 DL: an empty enumeration and a union or intersection of no member or of a single one have no
                            //OWL 2 expression of their own, so they stand for owl:Nothing, owl:Thing or that member (OWL2 Mapping to RDF Graphs, Table 15)
                            RDFTriple shortListTriple = clsGraph.SelectTriples(p: RDFVocabulary.OWL.UNION_OF).FirstOrDefault()
                                                         ?? clsGraph.SelectTriples(p: RDFVocabulary.OWL.INTERSECTION_OF).FirstOrDefault()
                                                         ?? clsGraph.SelectTriples(p: RDFVocabulary.OWL.ONE_OF).FirstOrDefault();
                            if (shortListTriple?.Object is RDFResource shortList)
                            {
                                //The list is read without repetitions, so a member repeated alone counts once
                                List<RDFPatternMember> shortListMembers = RDFModelUtilities.DeserializeCollectionFromGraph(graph, shortList, RDFModelEnums.RDFTripleFlavors.SPO).Items;
                                bool isIntersection = shortListTriple.Predicate.Equals(RDFVocabulary.OWL.INTERSECTION_OF);

                                //The empty intersection holds every individual, the empty union and enumeration none
                                if (shortListMembers.Count == 0)
                                    clex = (isIntersection ? RDFVocabulary.OWL.THING : RDFVocabulary.OWL.NOTHING).ToEntity<OWLClass>();
                                //A single member is the expression itself, while an enumeration of one individual is already an ObjectOneOf
                                else if (shortListMembers.Count == 1 && !shortListTriple.Predicate.Equals(RDFVocabulary.OWL.ONE_OF) && shortListMembers[0] is RDFResource shortListMember)
                                    LoadClassExpression(ont, shortListMember, out clex);
                            }
                        }
                        #endregion

                        #region BuiltInClass
                        //owl:Thing and owl:Nothing are declared implicitly in every ontology (OWL2 Structural Specification, section 5.8): as filler of a
                        //restriction or operand of an axiom they are classes even if no triple of the caller's graph types them
                        if (clex == null && BuiltInClasses.Any(builtInClass => builtInClass.Equals(clsIRI)))
                            clex = clsIRI.ToEntity<OWLClass>();
                        #endregion
                    }
                    void LoadObjectAllValuesFrom(OWLOntology ont, RDFResource clsIRI, RDFResource allValuesFrom, out OWLObjectAllValuesFrom objAVF)
                    {
                        objAVF = null;

                        List<RDFTriple> onPropertyList = graph.SelectTriples(s: clsIRI, p: RDFVocabulary.OWL.ON_PROPERTY);
                        if (onPropertyList.Count == 1 && onPropertyList.Single().Object is RDFResource onProperty)
                        {
                            LoadObjectPropertyExpression(ont, onProperty, out OWLObjectPropertyExpression onPropertyOPEX);
                            if (onPropertyOPEX == null)
                                return;

                            LoadClassExpression(ont, allValuesFrom, out OWLClassExpression allValuesFromCLEX);
                            if (allValuesFromCLEX != null)
                                objAVF = new OWLObjectAllValuesFrom(onPropertyOPEX, allValuesFromCLEX);
                        }
                    }
                    void LoadObjectSomeValuesFrom(OWLOntology ont, RDFResource clsIRI, RDFResource someValuesFrom, out OWLObjectSomeValuesFrom objSVF)
                    {
                        objSVF = null;

                        List<RDFTriple> onPropertyList = graph.SelectTriples(s: clsIRI, p: RDFVocabulary.OWL.ON_PROPERTY);
                        if (onPropertyList.Count == 1 && onPropertyList.Single().Object is RDFResource onProperty)
                        {
                            LoadObjectPropertyExpression(ont, onProperty, out OWLObjectPropertyExpression onPropertyOPEX);
                            if (onPropertyOPEX == null)
                                return;

                            LoadClassExpression(ont, someValuesFrom, out OWLClassExpression someValuesFromCLEX);
                            if (someValuesFromCLEX != null)
                                objSVF = new OWLObjectSomeValuesFrom(onPropertyOPEX, someValuesFromCLEX);
                        }
                    }
                    void LoadObjectHasSelf(OWLOntology ont, RDFResource clsIRI, out OWLObjectHasSelf objHS)
                    {
                        objHS = null;

                        List<RDFTriple> onPropertyList = graph.SelectTriples(s: clsIRI, p: RDFVocabulary.OWL.ON_PROPERTY);
                        if (onPropertyList.Count == 1 && onPropertyList.Single().Object is RDFResource onProperty)
                        {
                            LoadObjectPropertyExpression(ont, onProperty, out OWLObjectPropertyExpression onPropertyOPEX);
                            if (onPropertyOPEX != null)
                                objHS = new OWLObjectHasSelf(onPropertyOPEX);
                        }
                    }
                    void LoadObjectHasValue(OWLOntology ont, RDFResource clsIRI, out OWLObjectHasValue objHV)
                    {
                        objHV = null;

                        List<RDFTriple> onPropertyList = graph.SelectTriples(s: clsIRI, p: RDFVocabulary.OWL.ON_PROPERTY);
                        if (onPropertyList.Count == 1 && onPropertyList.Single().Object is RDFResource onProperty)
                        {
                            LoadObjectPropertyExpression(ont, onProperty, out OWLObjectPropertyExpression onPropertyOPEX);
                            if (onPropertyOPEX == null)
                                return;

                            if (graph[s: clsIRI, p: RDFVocabulary.OWL.HAS_VALUE].FirstOrDefault()?.Object is RDFResource hasValue)
                            {
                                LoadIndividualExpression(ont, hasValue, out OWLIndividualExpression hasValueIDVEX);
                                if (hasValueIDVEX != null)
                                    objHV = new OWLObjectHasValue(onPropertyOPEX, hasValueIDVEX);
                            }
                        }
                    }
                    void LoadObjectExactCardinality(OWLOntology ont, RDFResource clsIRI, out OWLObjectExactCardinality objEXCR)
                    {
                        objEXCR = null;

                        RDFGraph clsGraph = graph[s: clsIRI];
                        List<RDFTriple> onPropertyList = clsGraph.SelectTriples(p: RDFVocabulary.OWL.ON_PROPERTY);
                        if (onPropertyList.Count == 1 && onPropertyList.Single().Object is RDFResource onProperty)
                        {
                            LoadObjectPropertyExpression(ont, onProperty, out OWLObjectPropertyExpression onPropertyOPEX);
                            if (onPropertyOPEX == null)
                                return;

                            //Cardinality
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.CARDINALITY).FirstOrDefault()?.Object is RDFTypedLiteral exactCardLit
                                && exactCardLit.HasDecimalDatatype()
                                && uint.TryParse(exactCardLit.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint exactCardinality))
                            {
                                objEXCR = new OWLObjectExactCardinality(onPropertyOPEX, exactCardinality);
                                return;
                            }

                            //QualifiedCardinality
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.QUALIFIED_CARDINALITY).FirstOrDefault()?.Object is RDFTypedLiteral exactQCardLit
                                 && exactQCardLit.HasDecimalDatatype()
                                 && uint.TryParse(exactQCardLit.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint exactQCardinality)
                                 && clsGraph.SelectTriples(p: RDFVocabulary.OWL.ON_CLASS).FirstOrDefault()?.Object is RDFResource onClass)
                            {
                                LoadClassExpression(ont, onClass, out OWLClassExpression onClassEX);
                                if (onClassEX != null)
                                    objEXCR = new OWLObjectExactCardinality(onPropertyOPEX, exactQCardinality, onClassEX);
                            }
                        }
                    }
                    void LoadObjectMinCardinality(OWLOntology ont, RDFResource clsIRI, out OWLObjectMinCardinality objMINCR)
                    {
                        objMINCR = null;

                        RDFGraph clsGraph = graph[s: clsIRI];
                        List<RDFTriple> onPropertyList = clsGraph.SelectTriples(p: RDFVocabulary.OWL.ON_PROPERTY);
                        if (onPropertyList.Count == 1 && onPropertyList.Single().Object is RDFResource onProperty)
                        {
                            LoadObjectPropertyExpression(ont, onProperty, out OWLObjectPropertyExpression onPropertyOPEX);
                            if (onPropertyOPEX == null)
                                return;

                            //Cardinality
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.MIN_CARDINALITY).FirstOrDefault()?.Object is RDFTypedLiteral minCardLit
                                && minCardLit.HasDecimalDatatype()
                                && uint.TryParse(minCardLit.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint minCardinality))
                            {
                                objMINCR = new OWLObjectMinCardinality(onPropertyOPEX, minCardinality);
                                return;
                            }

                            //QualifiedCardinality
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.MIN_QUALIFIED_CARDINALITY).FirstOrDefault()?.Object is RDFTypedLiteral minQCardLit
                                 && minQCardLit.HasDecimalDatatype()
                                 && uint.TryParse(minQCardLit.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint minQCardinality)
                                 && clsGraph.SelectTriples(p: RDFVocabulary.OWL.ON_CLASS).FirstOrDefault()?.Object is RDFResource onClass)
                            {
                                LoadClassExpression(ont, onClass, out OWLClassExpression onClassEX);
                                if (onClassEX != null)
                                    objMINCR = new OWLObjectMinCardinality(onPropertyOPEX, minQCardinality, onClassEX);
                            }
                        }
                    }
                    void LoadObjectMaxCardinality(OWLOntology ont, RDFResource clsIRI, out OWLObjectMaxCardinality objMAXCR)
                    {
                        objMAXCR = null;

                        RDFGraph clsGraph = graph[s: clsIRI];
                        List<RDFTriple> onPropertyList = clsGraph.SelectTriples(p: RDFVocabulary.OWL.ON_PROPERTY);
                        if (onPropertyList.Count == 1 && onPropertyList.Single().Object is RDFResource onProperty)
                        {
                            LoadObjectPropertyExpression(ont, onProperty, out OWLObjectPropertyExpression onPropertyOPEX);
                            if (onPropertyOPEX == null)
                                return;

                            //Cardinality
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.MAX_CARDINALITY).FirstOrDefault()?.Object is RDFTypedLiteral maxCardLit
                                && maxCardLit.HasDecimalDatatype()
                                && uint.TryParse(maxCardLit.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint maxCardinality))
                            {
                                objMAXCR = new OWLObjectMaxCardinality(onPropertyOPEX, maxCardinality);
                                return;
                            }

                            //QualifiedCardinality
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.MAX_QUALIFIED_CARDINALITY).FirstOrDefault()?.Object is RDFTypedLiteral maxQCardLit
                                 && maxQCardLit.HasDecimalDatatype()
                                 && uint.TryParse(maxQCardLit.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint maxQCardinality)
                                 && clsGraph.SelectTriples(p: RDFVocabulary.OWL.ON_CLASS).FirstOrDefault()?.Object is RDFResource onClass)
                            {
                                LoadClassExpression(ont, onClass, out OWLClassExpression onClassEX);
                                if (onClassEX != null)
                                    objMAXCR = new OWLObjectMaxCardinality(onPropertyOPEX, maxQCardinality, onClassEX);
                            }
                        }
                    }
                    void LoadDataAllValuesFrom(OWLOntology ont, RDFResource clsIRI, RDFResource allValuesFrom, out OWLDataAllValuesFrom dtAVF)
                    {
                        dtAVF = null;

                        LoadDataRangeExpression(ont, allValuesFrom, out OWLDataRangeExpression allValuesFromDREX);
                        if (allValuesFromDREX == null)
                            return;

                        foreach (RDFResource onProperty in graph.SelectTriples(s: clsIRI, p: RDFVocabulary.OWL.ON_PROPERTY)
                                                                .Select(t => t.Object)
                                                                .OfType<RDFResource>())
                        {
                            LoadDataPropertyExpression(ont, onProperty, out OWLDataPropertyExpression onPropertyDPEX);
                            if (onPropertyDPEX != null)
                            {
                                if (dtAVF == null)
                                    dtAVF = new OWLDataAllValuesFrom();
                                dtAVF.DataProperty = (OWLDataProperty)onPropertyDPEX;
                                dtAVF.DataRangeExpression = allValuesFromDREX;
                            }
                        }
                    }
                    void LoadDataSomeValuesFrom(OWLOntology ont, RDFResource clsIRI, RDFResource someValuesFrom, out OWLDataSomeValuesFrom dtSVF)
                    {
                        dtSVF = null;

                        LoadDataRangeExpression(ont, someValuesFrom, out OWLDataRangeExpression someValuesFromDREX);
                        if (someValuesFromDREX == null)
                            return;

                        foreach (RDFResource onProperty in graph.SelectTriples(s: clsIRI, p: RDFVocabulary.OWL.ON_PROPERTY)
                                                                .Select(t => t.Object)
                                                                .OfType<RDFResource>())
                        {
                            LoadDataPropertyExpression(ont, onProperty, out OWLDataPropertyExpression onPropertyDPEX);
                            if (onPropertyDPEX != null)
                            {
                                if (dtSVF == null)
                                    dtSVF = new OWLDataSomeValuesFrom();
                                dtSVF.DataProperty = (OWLDataProperty)onPropertyDPEX;
                                dtSVF.DataRangeExpression = someValuesFromDREX;
                            }
                        }
                    }
                    void LoadDataHasValue(OWLOntology ont, RDFResource clsIRI, out OWLDataHasValue dtHV)
                    {
                        dtHV = null;

                        RDFGraph clsGraph = graph[s: clsIRI];
                        List<RDFTriple> onPropertyList = clsGraph.SelectTriples(p: RDFVocabulary.OWL.ON_PROPERTY);
                        if (onPropertyList.Count == 1 && onPropertyList.Single().Object is RDFResource onProperty)
                        {
                            LoadDataPropertyExpression(ont, onProperty, out OWLDataPropertyExpression onPropertyDPEX);
                            if (onPropertyDPEX == null)
                                return;

                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.HAS_VALUE).FirstOrDefault()?.Object is RDFLiteral hasValueLIT)
                                dtHV = new OWLDataHasValue((OWLDataProperty)onPropertyDPEX, new OWLLiteral(hasValueLIT));
                        }
                    }
                    void LoadDataExactCardinality(OWLOntology ont, RDFResource clsIRI, out OWLDataExactCardinality dtEXCR)
                    {
                        dtEXCR = null;

                        RDFGraph clsGraph = graph[s: clsIRI];
                        List<RDFTriple> onPropertyList = clsGraph.SelectTriples(p: RDFVocabulary.OWL.ON_PROPERTY);
                        if (onPropertyList.Count == 1 && onPropertyList.Single().Object is RDFResource onProperty)
                        {
                            LoadDataPropertyExpression(ont, onProperty, out OWLDataPropertyExpression onPropertyDPEX);
                            if (onPropertyDPEX == null)
                                return;

                            //Cardinality
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.CARDINALITY).FirstOrDefault()?.Object is RDFTypedLiteral exactCardLit
                                && exactCardLit.HasDecimalDatatype()
                                && uint.TryParse(exactCardLit.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint exactCardinality))
                            {
                                dtEXCR = new OWLDataExactCardinality((OWLDataProperty)onPropertyDPEX, exactCardinality);
                                return;
                            }

                            //QualifiedCardinality
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.QUALIFIED_CARDINALITY).FirstOrDefault()?.Object is RDFTypedLiteral exactQCardLit
                                 && exactQCardLit.HasDecimalDatatype()
                                 && uint.TryParse(exactQCardLit.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint exactQCardinality)
                                 && clsGraph.SelectTriples(p: RDFVocabulary.OWL.ON_DATARANGE).FirstOrDefault()?.Object is RDFResource onDataRange)
                            {
                                LoadDataRangeExpression(ont, onDataRange, out OWLDataRangeExpression onDataRangeEX);
                                if (onDataRangeEX != null)
                                    dtEXCR = new OWLDataExactCardinality((OWLDataProperty)onPropertyDPEX, exactQCardinality, onDataRangeEX);
                            }
                        }
                    }
                    void LoadDataMinCardinality(OWLOntology ont, RDFResource clsIRI, out OWLDataMinCardinality dtMINCR)
                    {
                        dtMINCR = null;

                        RDFGraph clsGraph = graph[s: clsIRI];
                        List<RDFTriple> onPropertyList = clsGraph.SelectTriples(p: RDFVocabulary.OWL.ON_PROPERTY);
                        if (onPropertyList.Count == 1 && onPropertyList.Single().Object is RDFResource onProperty)
                        {
                            LoadDataPropertyExpression(ont, onProperty, out OWLDataPropertyExpression onPropertyDPEX);
                            if (onPropertyDPEX == null)
                                return;

                            //Cardinality
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.MIN_CARDINALITY).FirstOrDefault()?.Object is RDFTypedLiteral minCardLit
                                && minCardLit.HasDecimalDatatype()
                                && uint.TryParse(minCardLit.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint minCardinality))
                            {
                                dtMINCR = new OWLDataMinCardinality((OWLDataProperty)onPropertyDPEX, minCardinality);
                                return;
                            }

                            //QualifiedCardinality
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.MIN_QUALIFIED_CARDINALITY).FirstOrDefault()?.Object is RDFTypedLiteral minQCardLit
                                 && minQCardLit.HasDecimalDatatype()
                                 && uint.TryParse(minQCardLit.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint minQCardinality)
                                 && clsGraph.SelectTriples(p: RDFVocabulary.OWL.ON_DATARANGE).FirstOrDefault()?.Object is RDFResource onDataRange)
                            {
                                LoadDataRangeExpression(ont, onDataRange, out OWLDataRangeExpression onDataRangeEX);
                                if (onDataRangeEX != null)
                                    dtMINCR = new OWLDataMinCardinality((OWLDataProperty)onPropertyDPEX, minQCardinality, onDataRangeEX);
                            }
                        }
                    }
                    void LoadDataMaxCardinality(OWLOntology ont, RDFResource clsIRI, out OWLDataMaxCardinality dtMAXCR)
                    {
                        dtMAXCR = null;

                        RDFGraph clsGraph = graph[s: clsIRI];
                        List<RDFTriple> onPropertyList = clsGraph.SelectTriples(p: RDFVocabulary.OWL.ON_PROPERTY);
                        if (onPropertyList.Count == 1 && onPropertyList.Single().Object is RDFResource onProperty)
                        {
                            LoadDataPropertyExpression(ont, onProperty, out OWLDataPropertyExpression onPropertyDPEX);
                            if (onPropertyDPEX == null)
                                return;

                            //Cardinality
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.MAX_CARDINALITY).FirstOrDefault()?.Object is RDFTypedLiteral maxCardLit
                                && maxCardLit.HasDecimalDatatype()
                                && uint.TryParse(maxCardLit.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint maxCardinality))
                            {
                                dtMAXCR = new OWLDataMaxCardinality((OWLDataProperty)onPropertyDPEX, maxCardinality);
                                return;
                            }

                            //QualifiedCardinality
                            if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.MAX_QUALIFIED_CARDINALITY).FirstOrDefault()?.Object is RDFTypedLiteral maxQCardLit
                                 && maxQCardLit.HasDecimalDatatype()
                                 && uint.TryParse(maxQCardLit.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint maxQCardinality)
                                 && clsGraph.SelectTriples(p: RDFVocabulary.OWL.ON_DATARANGE).FirstOrDefault()?.Object is RDFResource onDataRange)
                            {
                                LoadDataRangeExpression(ont, onDataRange, out OWLDataRangeExpression onDataRangeEX);
                                if (onDataRangeEX != null)
                                    dtMAXCR = new OWLDataMaxCardinality((OWLDataProperty)onPropertyDPEX, maxQCardinality, onDataRangeEX);
                            }
                        }
                    }
                    void LoadObjectUnionOf(OWLOntology ont, RDFResource clsIRI, out OWLObjectUnionOf objUNOF)
                    {
                        objUNOF = null;

                        RDFGraph clsGraph = graph[s: clsIRI];
                        if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.UNION_OF).FirstOrDefault()?.Object is RDFResource unionOf)
                        {
                            List<OWLClassExpression> objectUnionOfMembers = new List<OWLClassExpression>();
                            RDFCollection unionOfMembers = RDFModelUtilities.DeserializeCollectionFromGraph(graph, unionOf, RDFModelEnums.RDFTripleFlavors.SPO);
                            foreach (RDFPatternMember unionOfMember in unionOfMembers.Items)
                            {
                                //A member that is not a class expression leaves the whole union unparsed, rather than read with fewer members (OWL2 Mapping to RDF Graphs, section 3.2.4)
                                if (!(unionOfMember is RDFResource unionOfMemberIRI))
                                    return;

                                LoadClassExpression(ont, unionOfMemberIRI, out OWLClassExpression clsExp);
                                if (clsExp == null)
                                    return;
                                objectUnionOfMembers.Add(clsExp);
                            }
                            //A list of fewer than 2 distinct members is no union: it is left unparsed instead of refusing the whole document
                            if (objectUnionOfMembers.Count >= 2)
                                objUNOF = new OWLObjectUnionOf(objectUnionOfMembers);
                        }
                    }
                    void LoadObjectIntersectionOf(OWLOntology ont, RDFResource clsIRI, out OWLObjectIntersectionOf objINTOF)
                    {
                        objINTOF = null;

                        RDFGraph clsGraph = graph[s: clsIRI];
                        if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.INTERSECTION_OF).FirstOrDefault()?.Object is RDFResource intersectionOf)
                        {
                            List<OWLClassExpression> objectIntersectionOfMembers = new List<OWLClassExpression>();
                            RDFCollection intersectionOfMembers = RDFModelUtilities.DeserializeCollectionFromGraph(graph, intersectionOf, RDFModelEnums.RDFTripleFlavors.SPO);
                            foreach (RDFPatternMember intersectionOfMember in intersectionOfMembers.Items)
                            {
                                //A member that is not a class expression leaves the whole intersection unparsed, rather than read with fewer members (OWL2 Mapping to RDF Graphs, section 3.2.4)
                                if (!(intersectionOfMember is RDFResource intersectionOfMemberIRI))
                                    return;

                                LoadClassExpression(ont, intersectionOfMemberIRI, out OWLClassExpression clsExp);
                                if (clsExp == null)
                                    return;
                                objectIntersectionOfMembers.Add(clsExp);
                            }
                            //A list of fewer than 2 distinct members is no intersection: it is left unparsed instead of refusing the whole document
                            if (objectIntersectionOfMembers.Count >= 2)
                                objINTOF = new OWLObjectIntersectionOf(objectIntersectionOfMembers);
                        }
                    }
                    void LoadObjectComplementOf(OWLOntology ont, RDFResource clsIRI, out OWLObjectComplementOf objCMPOF)
                    {
                        objCMPOF = null;

                        RDFGraph clsGraph = graph[s: clsIRI];
                        if (clsGraph[p: RDFVocabulary.OWL.COMPLEMENT_OF].FirstOrDefault()?.Object is RDFResource complementOf)
                        {
                            LoadClassExpression(ont, complementOf, out OWLClassExpression clsExp);
                            if (clsExp != null)
                                objCMPOF = new OWLObjectComplementOf(clsExp);
                        }
                    }
                    void LoadObjectOneOf(OWLOntology ont, RDFResource clsIRI, out OWLObjectOneOf objONEOF)
                    {
                        objONEOF = null;

                        RDFGraph clsGraph = graph[s: clsIRI];
                        if (clsGraph.SelectTriples(p: RDFVocabulary.OWL.ONE_OF).FirstOrDefault()?.Object is RDFResource oneOf)
                        {
                            List<OWLIndividualExpression> objectOneOfMembers = new List<OWLIndividualExpression>();
                            RDFCollection oneOfMembers = RDFModelUtilities.DeserializeCollectionFromGraph(graph, oneOf, RDFModelEnums.RDFTripleFlavors.SPO);
                            foreach (RDFPatternMember oneOfMember in oneOfMembers.Items)
                            {
                                //A literal is not an individual: it leaves the whole enumeration unparsed, rather than read with fewer members (OWL2 Mapping to RDF Graphs, section 3.2.4)
                                if (!(oneOfMember is RDFResource oneOfMemberIRI))
                                    return;

                                LoadIndividualExpression(ont, oneOfMemberIRI, out OWLIndividualExpression idvExp);
                                objectOneOfMembers.Add(idvExp);
                            }
                            //An empty list is no enumeration: it is left unparsed instead of refusing the whole document
                            if (objectOneOfMembers.Count >= 1)
                                objONEOF = new OWLObjectOneOf(objectOneOfMembers);
                        }
                    }
                    void LoadDataRangeExpression(OWLOntology ont, RDFResource drIRI, out OWLDataRangeExpression drex)
                    {
                        drex = null;
                        RDFGraph drGraph = graph[drIRI];

                        #region Composite
                        if (drGraph.SelectTriples(p: RDFVocabulary.RDF.TYPE, o: RDFVocabulary.OWL.DATA_RANGE).Count > 0
                            && (drGraph.SelectTriples(p: RDFVocabulary.OWL.UNION_OF).Count > 0
                                || drGraph.SelectTriples(p: RDFVocabulary.OWL.INTERSECTION_OF).Count > 0
                                || drGraph.SelectTriples(p: RDFVocabulary.OWL.COMPLEMENT_OF).Count > 0))
                        {
                            #region UnionOf
                            LoadDataUnionOf(ont, drIRI, out OWLDataUnionOf dtUNOF);
                            if (dtUNOF != null)
                            {
                                drex = dtUNOF;
                                return;
                            }
                            #endregion

                            #region IntersectionOf
                            LoadDataIntersectionOf(ont, drIRI, out OWLDataIntersectionOf dtINTOF);
                            if (dtINTOF != null)
                            {
                                drex = dtINTOF;
                                return;
                            }
                            #endregion

                            #region ComplementOf
                            LoadDataComplementOf(ont, drIRI, out OWLDataComplementOf dtCMPOF);
                            if (dtCMPOF != null)
                            {
                                drex = dtCMPOF;
                                return;
                            }
                            #endregion
                        }
                        #endregion

                        #region Enumerate
                        if (drGraph.SelectTriples(p: RDFVocabulary.RDF.TYPE, o: RDFVocabulary.OWL.DATA_RANGE).Count > 0
                            && drGraph.SelectTriples(p: RDFVocabulary.OWL.ONE_OF).Count > 0)
                        {
                            #region OneOf
                            LoadDataOneOf(ont, drIRI, out OWLDataOneOf dtONEOF);
                            if (dtONEOF != null)
                            {
                                drex = dtONEOF;
                                return;
                            }
                            #endregion
                        }
                        #endregion

                        #region DatatypeRestriction/Datatype
                        if (drGraph.SelectTriples(p: RDFVocabulary.RDF.TYPE, o: RDFVocabulary.RDFS.DATATYPE).Count > 0)
                        {
                            #region DatatypeRestriction (Faceted Datatype)
                            if (drGraph.SelectTriples(p: RDFVocabulary.OWL.WITH_RESTRICTIONS).FirstOrDefault()?.Object is RDFResource withRestrictions
                                && drGraph.SelectTriples(p: RDFVocabulary.OWL.ON_DATATYPE).FirstOrDefault()?.Object is RDFResource onDatatype)
                            {
                                LoadDatatypeRestriction(ont, drIRI, onDatatype, withRestrictions, out OWLDatatypeRestriction dtRST);
                                if (dtRST != null)
                                {
                                    drex = dtRST;
                                    return;
                                }
                            }
                            #endregion

                            #region DatatypeRestriction (Alias Datatype)
                            else if (drGraph.SelectTriples(p: RDFVocabulary.OWL.EQUIVALENT_CLASS).FirstOrDefault()?.Object is RDFResource equivalentDatatype)
                            {
                                drex = new OWLDatatypeRestriction(equivalentDatatype.ToEntity<OWLDatatype>(), null);
                                return;
                            }
                            #endregion

                            #region Datatype
                            drex = drIRI.ToEntity<OWLDatatype>();
                            #endregion
                        }
                        #endregion

                        #region BuiltInDatatype
                        //The datatypes of the OWL2 datatype map are declared implicitly in every ontology (OWL2 Structural Specification, section 5.8): no rdfs:Datatype triple is needed
                        if (drex == null && BuiltInDatatypes.Any(builtInDatatype => builtInDatatype.Equals(drIRI)))
                            drex = drIRI.ToEntity<OWLDatatype>();
                        #endregion
                    }
                    void LoadDataUnionOf(OWLOntology ont, RDFResource dtIRI, out OWLDataUnionOf dtUNOF)
                    {
                        dtUNOF = null;

                        RDFGraph dtGraph = graph[s: dtIRI];
                        if (dtGraph.SelectTriples(p: RDFVocabulary.OWL.UNION_OF).FirstOrDefault()?.Object is RDFResource unionOf)
                        {
                            List<OWLDataRangeExpression> dtUnionOfMembers = new List<OWLDataRangeExpression>();
                            RDFCollection unionOfMembers = RDFModelUtilities.DeserializeCollectionFromGraph(graph, unionOf, RDFModelEnums.RDFTripleFlavors.SPO);
                            foreach (RDFPatternMember unionOfMember in unionOfMembers.Items)
                            {
                                //A member that is not a data range leaves the whole union unparsed, rather than read with fewer members (OWL2 Mapping to RDF Graphs, section 3.2.4)
                                if (!(unionOfMember is RDFResource unionOfMemberIRI))
                                    return;
                                LoadDataRangeExpression(ont, unionOfMemberIRI, out OWLDataRangeExpression dtExp);
                                if (dtExp == null)
                                    return;
                                dtUnionOfMembers.Add(dtExp);
                            }
                            //A list of fewer than 2 distinct members is no union: it is left unparsed instead of refusing the whole document
                            if (dtUnionOfMembers.Count >= 2)
                                dtUNOF = new OWLDataUnionOf(dtUnionOfMembers);
                        }
                    }
                    void LoadDataIntersectionOf(OWLOntology ont, RDFResource dtIRI, out OWLDataIntersectionOf dtINTOF)
                    {
                        dtINTOF = null;

                        RDFGraph dtGraph = graph[s: dtIRI];
                        if (dtGraph.SelectTriples(p: RDFVocabulary.OWL.INTERSECTION_OF).FirstOrDefault()?.Object is RDFResource intersectionOf)
                        {
                            List<OWLDataRangeExpression> dtIntersectionOfMembers = new List<OWLDataRangeExpression>();
                            RDFCollection intersectionOfMembers = RDFModelUtilities.DeserializeCollectionFromGraph(graph, intersectionOf, RDFModelEnums.RDFTripleFlavors.SPO);
                            foreach (RDFPatternMember intersectionOfMember in intersectionOfMembers.Items)
                            {
                                //A member that is not a data range leaves the whole intersection unparsed, rather than read with fewer members (OWL2 Mapping to RDF Graphs, section 3.2.4)
                                if (!(intersectionOfMember is RDFResource intersectionOfMemberIRI))
                                    return;
                                LoadDataRangeExpression(ont, intersectionOfMemberIRI, out OWLDataRangeExpression dtExp);
                                if (dtExp == null)
                                    return;
                                dtIntersectionOfMembers.Add(dtExp);
                            }
                            //A list of fewer than 2 distinct members is no intersection: it is left unparsed instead of refusing the whole document
                            if (dtIntersectionOfMembers.Count >= 2)
                                dtINTOF = new OWLDataIntersectionOf(dtIntersectionOfMembers);
                        }
                    }
                    void LoadDataComplementOf(OWLOntology ont, RDFResource dtIRI, out OWLDataComplementOf dtCMPOF)
                    {
                        dtCMPOF = null;

                        RDFGraph dtGraph = graph[s: dtIRI];
                        if (dtGraph.SelectTriples(p: RDFVocabulary.OWL.COMPLEMENT_OF).FirstOrDefault()?.Object is RDFResource complementOf)
                        {
                            LoadDataRangeExpression(ont, complementOf, out OWLDataRangeExpression dtExp);
                            if (dtExp != null)
                                dtCMPOF = new OWLDataComplementOf(dtExp);
                        }
                    }
                    void LoadDataOneOf(OWLOntology ont, RDFResource drIRI, out OWLDataOneOf dtONEOF)
                    {
                        dtONEOF = null;

                        RDFGraph drGraph = graph[s: drIRI];
                        if (drGraph.SelectTriples(p: RDFVocabulary.OWL.ONE_OF).FirstOrDefault()?.Object is RDFResource oneOf)
                        {
                            List<OWLLiteral> dataOneOfMembers = new List<OWLLiteral>();
                            RDFCollection oneOfMembers = RDFModelUtilities.DeserializeCollectionFromGraph(graph, oneOf, RDFModelEnums.RDFTripleFlavors.SPL);
                            foreach (RDFPatternMember oneOfMember in oneOfMembers.Items)
                            {
                                //A member that is not a literal leaves the whole enumeration unparsed, rather than read with fewer members (OWL2 Mapping to RDF Graphs, section 3.2.4)
                                if (!(oneOfMember is RDFLiteral oneOfMemberLiteral))
                                    return;
                                dataOneOfMembers.Add(new OWLLiteral(oneOfMemberLiteral));
                            }
                            //An empty list is no enumeration: it is left unparsed instead of refusing the whole document
                            if (dataOneOfMembers.Count >= 1)
                                dtONEOF = new OWLDataOneOf(dataOneOfMembers);
                        }
                    }
                    void LoadDatatypeRestriction(OWLOntology ont, RDFResource drIRI, RDFResource onDatatype, RDFResource withRestrictions, out OWLDatatypeRestriction dtRST)
                    {
                        dtRST = null;

                        List<OWLFacetRestriction> facetRestrictions = new List<OWLFacetRestriction>();
                        RDFCollection facetRestrictionMembers = RDFModelUtilities.DeserializeCollectionFromGraph(graph, withRestrictions, RDFModelEnums.RDFTripleFlavors.SPO);
                        foreach (RDFResource facetRestrictionMember in facetRestrictionMembers.Items.Cast<RDFResource>())
                        {
                            RDFGraph facetGraph = graph[s: facetRestrictionMember];
                            if (facetGraph.SelectTriples(p: RDFVocabulary.XSD.LENGTH).FirstOrDefault()?.Object is RDFLiteral fctLengthDT)
                                facetRestrictions.Add(new OWLFacetRestriction(new OWLLiteral(fctLengthDT), RDFVocabulary.XSD.LENGTH));
                            else if (facetGraph.SelectTriples(p: RDFVocabulary.XSD.MIN_LENGTH).FirstOrDefault()?.Object is RDFLiteral fctMinLengthDT)
                                facetRestrictions.Add(new OWLFacetRestriction(new OWLLiteral(fctMinLengthDT), RDFVocabulary.XSD.MIN_LENGTH));
                            else if (facetGraph.SelectTriples(p: RDFVocabulary.XSD.MAX_LENGTH).FirstOrDefault()?.Object is RDFLiteral fctMaxLengthDT)
                                facetRestrictions.Add(new OWLFacetRestriction(new OWLLiteral(fctMaxLengthDT), RDFVocabulary.XSD.MAX_LENGTH));
                            else if (facetGraph.SelectTriples(p: RDFVocabulary.XSD.PATTERN).FirstOrDefault()?.Object is RDFLiteral fctPatternDT)
                                facetRestrictions.Add(new OWLFacetRestriction(new OWLLiteral(fctPatternDT), RDFVocabulary.XSD.PATTERN));
                            else if (facetGraph.SelectTriples(p: RDFVocabulary.XSD.MAX_INCLUSIVE).FirstOrDefault()?.Object is RDFLiteral fctMaxInclusiveDT)
                                facetRestrictions.Add(new OWLFacetRestriction(new OWLLiteral(fctMaxInclusiveDT), RDFVocabulary.XSD.MAX_INCLUSIVE));
                            else if (facetGraph.SelectTriples(p: RDFVocabulary.XSD.MAX_EXCLUSIVE).FirstOrDefault()?.Object is RDFLiteral fctMaxExclusiveDT)
                                facetRestrictions.Add(new OWLFacetRestriction(new OWLLiteral(fctMaxExclusiveDT), RDFVocabulary.XSD.MAX_INCLUSIVE));
                            else if (facetGraph.SelectTriples(p: RDFVocabulary.XSD.MIN_INCLUSIVE).FirstOrDefault()?.Object is RDFLiteral fctMinInclusiveDT)
                                facetRestrictions.Add(new OWLFacetRestriction(new OWLLiteral(fctMinInclusiveDT), RDFVocabulary.XSD.MAX_INCLUSIVE));
                            else if (facetGraph.SelectTriples(p: RDFVocabulary.XSD.MIN_EXCLUSIVE).FirstOrDefault()?.Object is RDFLiteral fctMinExclusiveDT)
                                facetRestrictions.Add(new OWLFacetRestriction(new OWLLiteral(fctMinExclusiveDT), RDFVocabulary.XSD.MAX_INCLUSIVE));
                        }

                        dtRST = new OWLDatatypeRestriction(onDatatype.ToEntity<OWLDatatype>(), facetRestrictions);
                    }
                    #endregion

                    //Ontology
                    LoadOntology(out OWLOntology ontology);
                    LoadImports(ontology);
                    LoadDeclarations(ontology);
                    PrefetchAnnotationAxioms(ontology, out RDFGraph annotationAxiomsGraph);
                    LoadOntologyAnnotations(ontology, annotationAxiomsGraph);

                    //Axioms
                    LoadFunctionalObjectProperties(ontology, annotationAxiomsGraph);
                    LoadInverseFunctionalObjectProperties(ontology, annotationAxiomsGraph);
                    LoadSymmetricObjectProperties(ontology, annotationAxiomsGraph);
                    LoadAsymmetricObjectProperties(ontology, annotationAxiomsGraph);
                    LoadReflexiveObjectProperties(ontology, annotationAxiomsGraph);
                    LoadIrreflexiveObjectProperties(ontology, annotationAxiomsGraph);
                    LoadTransitiveObjectProperties(ontology, annotationAxiomsGraph);
                    LoadInverseObjectProperties(ontology, annotationAxiomsGraph);
                    LoadEquivalentObjectProperties(ontology, annotationAxiomsGraph);
                    LoadDisjointObjectProperties(ontology, annotationAxiomsGraph);
                    LoadSubObjectProperties(ontology, annotationAxiomsGraph);
                    LoadObjectPropertyDomain(ontology, annotationAxiomsGraph);
                    LoadObjectPropertyRange(ontology, annotationAxiomsGraph);
                    LoadFunctionalDataProperties(ontology, annotationAxiomsGraph);
                    LoadEquivalentDataProperties(ontology, annotationAxiomsGraph);
                    LoadDisjointDataProperties(ontology, annotationAxiomsGraph);
                    LoadSubDataProperties(ontology, annotationAxiomsGraph);
                    LoadDataPropertyDomain(ontology, annotationAxiomsGraph);
                    LoadDataPropertyRange(ontology, annotationAxiomsGraph);
                    LoadSubClassOf(ontology, annotationAxiomsGraph);
                    LoadEquivalentClasses(ontology, annotationAxiomsGraph);
                    LoadDisjointClasses(ontology, annotationAxiomsGraph);
                    LoadDisjointUnion(ontology, annotationAxiomsGraph);
                    LoadHasKey(ontology, annotationAxiomsGraph);
                    LoadDatatypeDefinition(ontology, annotationAxiomsGraph);
                    LoadSameIndividual(ontology, annotationAxiomsGraph);
                    LoadDifferentIndividuals(ontology, annotationAxiomsGraph);
                    LoadObjectPropertyAssertions(ontology, annotationAxiomsGraph);
                    LoadNegativeObjectPropertyAssertions(ontology, annotationAxiomsGraph);
                    LoadDataPropertyAssertions(ontology, annotationAxiomsGraph);
                    LoadNegativeDataPropertyAssertions(ontology, annotationAxiomsGraph);
                    LoadClassAssertions(ontology, annotationAxiomsGraph);
                    LoadAnnotationAssertions(ontology, annotationAxiomsGraph);
                    LoadSubAnnotationProperties(ontology, annotationAxiomsGraph);
                    LoadAnnotationPropertyDomain(ontology, annotationAxiomsGraph);
                    LoadAnnotationPropertyRange(ontology, annotationAxiomsGraph);

                    //Rules
                    LoadRules(ontology);

                    return ontology;
                });
        #endregion
    }
}