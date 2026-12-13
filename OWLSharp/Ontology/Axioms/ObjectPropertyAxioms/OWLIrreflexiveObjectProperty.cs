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
    /// OWLIrreflexiveObjectProperty axiom asserts that an object property cannot relate any individual to itself,
    /// prohibiting reflexive relationships. For example, IrreflexiveObjectProperty(isParentOf) states that
    /// no individual can be their own parent, allowing reasoners to detect inconsistencies when self-referential
    /// assertions would violate irreflexivity, ensuring the property never holds between an individual and itself.
    /// </summary>
    [XmlRoot("IrreflexiveObjectProperty")]
    public sealed class OWLIrreflexiveObjectProperty : OWLObjectPropertyAxiom
    {
        #region Properties
        /// <summary>
        /// The object property expression asserted to have irreflexive behavior (e.g: http://example.org/isParentOf)
        /// </summary>
        [XmlElement(typeof(OWLObjectProperty), ElementName="ObjectProperty", Order=2)]
        [XmlElement(typeof(OWLObjectInverseOf), ElementName="ObjectInverseOf", Order=2)]
        public OWLObjectPropertyExpression ObjectPropertyExpression { get; set; }
        #endregion

        #region Ctors
        internal OWLIrreflexiveObjectProperty() { }

        /// <summary>
        /// Builds an OWLIrreflexiveObjectProperty with the given object property
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLIrreflexiveObjectProperty(OWLObjectProperty objectProperty) : this()
            => ObjectPropertyExpression = objectProperty ?? throw new OWLException($"Cannot create OWLIrreflexiveObjectProperty because given '{nameof(objectProperty)}' parameter is null");

        /// <summary>
        /// Builds an OWLIrreflexiveObjectProperty with the given anonymous inverse property
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLIrreflexiveObjectProperty(OWLObjectInverseOf objectInverseOf) : this()
            => ObjectPropertyExpression = objectInverseOf ?? throw new OWLException($"Cannot create OWLIrreflexiveObjectProperty because given '{nameof(objectInverseOf)}' parameter is null");
        #endregion

        #region Methods
        /// <inheritdoc/>
        internal override void PushNestedExpressions(Stack<OWLExpression> nestedExpressions)
        {
            //A characteristic of an object property holds the property alone
            nestedExpressions.Push(ObjectPropertyExpression);
        }

        /// <summary>
        /// Gets the contribution of this OWLIrreflexiveObjectProperty to the OWL2/Manchester rendering of the ontology
        /// </summary>
        internal override OWLManchesterFrameItem ToManchesterFrameItem(OWLManchesterContext manchesterContext)
        {
            //Reversing a pair (x,x) changes nothing, so "inverse P" is irreflexive exactly when P is
            OWLObjectProperty objProp = OWLManchesterContext.GetNamedObjectProperty(ObjectPropertyExpression);
            //Without a named property there is no frame to host the axiom
            if (objProp == null)
                return null;

            return new OWLManchesterFrameItem {
                FrameKind = OWLManchesterFrameKind.ObjectProperty,
                EntityName = objProp.ToManchesterString(manchesterContext),
                SectionKeyword = "Characteristics:",
                ItemText = $"{manchesterContext.RenderAxiomAnnotations(Annotations)}Irreflexive" };
        }

        /// <summary>
        /// Gets the OWL2/Functional-Style representation of this IrreflexiveObjectProperty axiom
        /// </summary>
        internal override string ToFunctionalString(OWLFunctionalContext functionalContext)
            => $"IrreflexiveObjectProperty( {functionalContext.RenderAxiomAnnotations(Annotations)}{ObjectPropertyExpression.ToFunctionalString(functionalContext)} )";

        /// <summary>
        /// Exports this OWLIrreflexiveObjectProperty to an equivalent RDFGraph object
        /// </summary>
        public override RDFGraph ToRDFGraph()
        {
            RDFGraph graph = new RDFGraph();
            RDFResource objPropExpressionIRI = ObjectPropertyExpression.GetIRI();
            graph = graph.UnionWith(ObjectPropertyExpression.ToRDFGraph(objPropExpressionIRI));

            //Axiom Triple
            RDFTriple axiomTriple = new RDFTriple(objPropExpressionIRI, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.IRREFLEXIVE_PROPERTY);
            graph.AddTriple(axiomTriple);

            //Annotations
            foreach (OWLAnnotation annotation in Annotations)
                graph = graph.UnionWith(annotation.ToRDFGraph(axiomTriple));

            return graph;
        }
        #endregion
    }
}