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
    /// OWLInverseObjectProperties axiom asserts that two object properties are inverses of each other,
    /// meaning that if one property relates individual A to B, then the other property relates B to A.
    /// For example, InverseObjectProperties(hasParent hasChild) states that whenever John hasParent Mary,
    /// it follows that Mary hasChild John (and vice versa), allowing reasoners to bidirectionally infer
    /// property assertions and enabling symmetric navigation of relationships in both directions.
    /// </summary>
    [XmlRoot("InverseObjectProperties")]
    public sealed class OWLInverseObjectProperties : OWLObjectPropertyAxiom
    {
        #region Properties
        /// <summary>
        /// Represents the object property expression involved at "left" side of the relation (e.g: http://example.org/hasParent)
        /// </summary>
        [XmlElement(typeof(OWLObjectProperty), ElementName="ObjectProperty", Order=2)]
        [XmlElement(typeof(OWLObjectInverseOf), ElementName="ObjectInverseOf", Order=2)]
        public OWLObjectPropertyExpression LeftObjectPropertyExpression { get; set; }

        /// <summary>
        /// Represents the object property expression involved at "right" side of the relation (e.g: http://example.org/hasChild)
        /// </summary>
        [XmlElement(typeof(OWLObjectProperty), ElementName="ObjectProperty", Order=3)]
        [XmlElement(typeof(OWLObjectInverseOf), ElementName="ObjectInverseOf", Order=3)]
        public OWLObjectPropertyExpression RightObjectPropertyExpression { get; set; }
        #endregion

        #region Ctors
        internal OWLInverseObjectProperties() { }

        /// <summary>
        /// Builds an OWLInverseObjectProperties with the given "left" and "right" object property expressions
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLInverseObjectProperties(OWLObjectPropertyExpression leftObjectPropertyExpression, OWLObjectPropertyExpression rightObjectPropertyExpression) : this()
        {
            LeftObjectPropertyExpression = leftObjectPropertyExpression ?? throw new OWLException($"Cannot create OWLInverseObjectProperties because given '{nameof(leftObjectPropertyExpression)}' parameter is null");
            RightObjectPropertyExpression = rightObjectPropertyExpression ?? throw new OWLException($"Cannot create OWLInverseObjectProperties because given '{nameof(rightObjectPropertyExpression)}' parameter is null");
        }
        #endregion

        #region Methods
        /// <inheritdoc/>
        internal override void PushNestedExpressions(Stack<OWLExpression> nestedExpressions)
        {
            //An InverseObjectProperties holds the two properties it pairs
            nestedExpressions.Push(LeftObjectPropertyExpression);
            nestedExpressions.Push(RightObjectPropertyExpression);
        }

        /// <summary>
        /// Gets the contribution of this OWLInverseObjectProperties to the OWL2/Manchester rendering of the ontology
        /// (anchored to whichever of the two property expressions is named, or to the left one when both are inverse)
        /// </summary>
        internal override OWLManchesterFrameItem ToManchesterFrameItem(OWLManchesterContext manchesterContext)
        {
            if (LeftObjectPropertyExpression is OWLObjectProperty leftObjProp)
                return new OWLManchesterFrameItem {
                    FrameKind = OWLManchesterFrameKind.ObjectProperty,
                    EntityName = leftObjProp.ToManchesterString(manchesterContext),
                    SectionKeyword = "InverseOf:",
                    ItemText = $"{manchesterContext.RenderAxiomAnnotations(Annotations)}{RightObjectPropertyExpression.ToManchesterString(manchesterContext)}" };

            if (RightObjectPropertyExpression is OWLObjectProperty rightObjProp)
                return new OWLManchesterFrameItem {
                    FrameKind = OWLManchesterFrameKind.ObjectProperty,
                    EntityName = rightObjProp.ToManchesterString(manchesterContext),
                    SectionKeyword = "InverseOf:",
                    ItemText = $"{manchesterContext.RenderAxiomAnnotations(Annotations)}{LeftObjectPropertyExpression.ToManchesterString(manchesterContext)}" };

            //Inverting both sides of "inverse P is the inverse of inverse Q" cancels the two inverses: P is the inverse of Q
            if (LeftObjectPropertyExpression is OWLObjectInverseOf leftInverse && RightObjectPropertyExpression is OWLObjectInverseOf rightInverse)
                return new OWLManchesterFrameItem {
                    FrameKind = OWLManchesterFrameKind.ObjectProperty,
                    EntityName = leftInverse.ObjectProperty.ToManchesterString(manchesterContext),
                    SectionKeyword = "InverseOf:",
                    ItemText = $"{manchesterContext.RenderAxiomAnnotations(Annotations)}{rightInverse.ObjectProperty.ToManchesterString(manchesterContext)}" };

            //Neither side is a plain or inverse property, so no named property is left to own a frame
            return null;
        }

        /// <summary>
        /// Gets the OWL2/Functional-Style representation of this InverseObjectProperties axiom
        /// </summary>
        internal override string ToFunctionalString(OWLFunctionalContext functionalContext)
            => $"InverseObjectProperties( {functionalContext.RenderAxiomAnnotations(Annotations)}{LeftObjectPropertyExpression.ToFunctionalString(functionalContext)} {RightObjectPropertyExpression.ToFunctionalString(functionalContext)} )";

        /// <summary>
        /// Exports this OWLInverseObjectProperties to an equivalent RDFGraph object
        /// </summary>
        public override RDFGraph ToRDFGraph()
        {
            RDFGraph graph = new RDFGraph();
            RDFResource leftObjPropExpressionIRI = LeftObjectPropertyExpression.GetIRI();
            RDFResource rightObjPropExpressionIRI = RightObjectPropertyExpression.GetIRI();
            graph = graph.UnionWith(LeftObjectPropertyExpression.ToRDFGraph(leftObjPropExpressionIRI))
                         .UnionWith(RightObjectPropertyExpression.ToRDFGraph(rightObjPropExpressionIRI));

            //Axiom Triple
            RDFTriple axiomTriple = new RDFTriple(leftObjPropExpressionIRI, RDFVocabulary.OWL.INVERSE_OF, rightObjPropExpressionIRI);
            graph.AddTriple(axiomTriple);

            //Annotations
            foreach (OWLAnnotation annotation in Annotations)
                graph = graph.UnionWith(annotation.ToRDFGraph(axiomTriple));

            return graph;
        }
        #endregion
    }
}