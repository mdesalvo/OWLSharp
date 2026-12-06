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
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLFunctionalContext carries the contextual knowledge (prefixes) needed for translating
    /// ontology expressions and axioms to their OWL2/Functional-Style representation, along with
    /// the shared rendering utilities (IRI abbreviation, annotation rendering).
    /// Unlike OWLManchesterContext, this context does not need a "frame aggregation" concept:
    /// the Functional-Style Syntax has no notion of grouping axioms under an entity frame
    /// (e.g: "Class: Foo ... SubClassOf: ..."). Every construct - be it an expression or an axiom -
    /// is a fully self-delimiting "Keyword( arg1 arg2 ... )" token, so axioms can simply be emitted
    /// one after another inside the enclosing Ontology( ... ) block, in any order the serializer picks.
    /// </summary>
    public sealed class OWLFunctionalContext
    {
        #region Properties
        /// <summary>
        /// The set of prefixes usable for abbreviating IRIs during Functional-Style rendering
        /// </summary>
        internal List<OWLPrefix> Prefixes { get; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a Functional-Style rendering context on the given set of prefixes
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLFunctionalContext(List<OWLPrefix> prefixes)
            => Prefixes = prefixes ?? throw new OWLException($"Cannot create OWLFunctionalContext because given '{nameof(prefixes)}' parameter is null");
        #endregion

        #region Methods
        /// <summary>
        /// Abbreviates the given IRI into a Functional-Style prefixed name (abbreviatedIRI production),
        /// if a declared prefix matches it; otherwise emits the full IRI form &lt;iri&gt;
        /// (fullIRI production, enclosed in angle brackets as mandated by the grammar)
        /// </summary>
        public string Abbreviate(RDFResource iri)
            => OWLSyntaxHelper.Abbreviate(Prefixes, iri);

        /// <summary>
        /// Renders the given resource as an anonymous individual (_:x) when it is a blank node with the bnode: scheme
        /// otherwise as an abbreviated IRI
        /// </summary>
        internal string RenderResource(RDFResource resource)
            //A blank node written as <bnode:x> would read back as a named IRI: only _:x keeps it anonymous
            => resource.IsBlank ? OWLAnonymousIndividual.FromIRI(resource).ToFunctionalString(this) : Abbreviate(resource);

        /// <summary>
        /// Renders the given annotation as "Annotation( annProp annValue )", recursively prepending
        /// its eventual nested annotation (annotationAnnotations production) as further
        /// "Annotation( ... )" arguments preceding the annotation property and value
        /// </summary>
        internal string RenderAnnotation(OWLAnnotation annotation)
        {
            StringBuilder functionalAnnotation = new StringBuilder("Annotation( ");

            //Nested annotations-on-annotations render as further Annotation(...) tokens injected
            //before the property/value pair, mirroring the annotationAnnotations production
            if (annotation.Annotation != null)
                functionalAnnotation.Append(RenderAnnotation(annotation.Annotation)).Append(' ');

            functionalAnnotation.Append(annotation.AnnotationProperty.ToFunctionalString(this));
            functionalAnnotation.Append(' ');

            //AnnotationValue is one of IRI | AnonymousIndividual | Literal: the OWLAnnotation model
            //keeps these as mutually-exclusive optional fields, so exactly one branch below fires
            if (annotation.ValueIRI != null)
                functionalAnnotation.Append(RenderResource(new RDFResource(annotation.ValueIRI)));
            else if (annotation.ValueAbbreviatedIRI != null)
                functionalAnnotation.Append(Abbreviate(new RDFResource(string.Concat(annotation.ValueAbbreviatedIRI.Namespace, annotation.ValueAbbreviatedIRI.Name))));
            else if (annotation.ValueAnonymousIndividual != null)
                functionalAnnotation.Append(annotation.ValueAnonymousIndividual.ToFunctionalString(this));
            else if (annotation.ValueLiteral != null)
                functionalAnnotation.Append(annotation.ValueLiteral.ToFunctionalString(this));

            functionalAnnotation.Append(" )");
            return functionalAnnotation.ToString();
        }

        /// <summary>
        /// Renders the axiomAnnotations production shared by every axiom: zero or more
        /// "Annotation( ... )" tokens, space-separated and followed by a trailing space so callers
        /// can directly concatenate it in front of the axiom's own arguments (empty string if there
        /// are no annotations, so the concatenation is a no-op and no stray space is introduced)
        /// </summary>
        internal string RenderAxiomAnnotations(List<OWLAnnotation> annotations)
            => annotations?.Count > 0
                ? string.Concat(annotations.Select(annotation => RenderAnnotation(annotation) + " "))
                : string.Empty;
        #endregion
    }
}