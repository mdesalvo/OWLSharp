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
using RDFSharp.Model;
using System.Xml.Serialization;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLSubDataPropertyOf axiom asserts that one datatype property is a specialization of another, meaning that
    /// whenever the subproperty relates an individual to a literal, the superproperty also relates them.
    /// For example, SubDataPropertyOf(hasBirthDate hasDate) states that every birth date relationship implies
    /// a more general date relationship, allowing reasoners to propagate property assertions up the property hierarchy
    /// and infer additional datatype property connections.
    /// </summary>
    [XmlRoot("SubDataPropertyOf")]
    public sealed class OWLSubDataPropertyOf : OWLDataPropertyAxiom
    {
        #region Properties
        /// <summary>
        /// The data property representing the "child" in the hierarchy (e.g: http://example.org/hasBirthDate)
        /// </summary>
        [XmlElement(ElementName="DataProperty", Order=2)]
        public OWLDataProperty SubDataProperty { get; set; }

        /// <summary>
        /// The data property representing the "mother" in the hierarchy (e.g: http://example.org/hasDate)
        /// </summary>
        [XmlElement(ElementName="DataProperty", Order=3)]
        public OWLDataProperty SuperDataProperty { get; set; }
        #endregion

        #region Ctors
        internal OWLSubDataPropertyOf() { }

        /// <summary>
        /// Builds an OWLSubDataPropertyOf with the given child and mother data properties
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLSubDataPropertyOf(OWLDataProperty subDataProperty, OWLDataProperty superDataProperty) : this()
        {
            SubDataProperty = subDataProperty ?? throw new OWLException($"Cannot create OWLSubDataPropertyOf because given '{nameof(subDataProperty)}' parameter is null");
            SuperDataProperty = superDataProperty ?? throw new OWLException($"Cannot create OWLSubDataPropertyOf because given '{nameof(superDataProperty)}' parameter is null");
        }
        #endregion

        #region Methods
        /// <inheritdoc/>
        internal override void PushNestedExpressions(Stack<OWLExpression> nestedExpressions)
        {
            //A SubDataPropertyOf holds its two properties
            nestedExpressions.Push(SubDataProperty);
            nestedExpressions.Push(SuperDataProperty);
        }

        /// <summary>
        /// Gets the contribution of this OWLSubDataPropertyOf to the OWL2/Manchester rendering of the ontology
        /// </summary>
        internal override OWLManchesterFrameItem ToManchesterFrameItem(OWLManchesterContext manchesterContext)
            => new OWLManchesterFrameItem {
                FrameKind = OWLManchesterFrameKind.DataProperty,
                EntityName = SubDataProperty.ToManchesterString(manchesterContext),
                SectionKeyword = "SubPropertyOf:",
                ItemText = $"{manchesterContext.RenderAxiomAnnotations(Annotations)}{SuperDataProperty.ToManchesterString(manchesterContext)}" };

        /// <summary>
        /// Gets the OWL2/Functional-Style representation of this SubDataPropertyOf axiom
        /// </summary>
        internal override string ToFunctionalString(OWLFunctionalContext functionalContext)
            => $"SubDataPropertyOf( {functionalContext.RenderAxiomAnnotations(Annotations)}{SubDataProperty.ToFunctionalString(functionalContext)} {SuperDataProperty.ToFunctionalString(functionalContext)} )";

        /// <summary>
        /// Exports this OWLSubDataPropertyOf to an equivalent RDFGraph object
        /// </summary>
        public override RDFGraph ToRDFGraph()
        {
            RDFGraph graph = SubDataProperty.ToRDFGraph()
                              .UnionWith(SuperDataProperty.ToRDFGraph());

            //Axiom Triple
            RDFTriple axiomTriple = new RDFTriple(SubDataProperty.GetIRI(), RDFVocabulary.RDFS.SUB_PROPERTY_OF, SuperDataProperty.GetIRI());
            graph.AddTriple(axiomTriple);

            //Annotations
            foreach (OWLAnnotation annotation in Annotations)
                graph = graph.UnionWith(annotation.ToRDFGraph(axiomTriple));

            return graph;
        }
        #endregion
    }
}