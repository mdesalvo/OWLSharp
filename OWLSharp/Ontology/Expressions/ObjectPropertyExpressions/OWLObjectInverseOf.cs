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
using System.Text;
using System.Xml.Serialization;
using RDFSharp.Model;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLObjectInverseOf represents an OWL2 construct that creates an anonymous inverse property without explicitly naming it,
    /// reversing the direction of an existing object property. This allows you to reference the inverse relationship inline
    /// (e.g., ObjectInverseOf(hasParent) means "hasChild") without having to formally declare a separate named inverse property in the ontology.
    /// </summary>
    [XmlRoot("ObjectInverseOf")]
    public sealed class OWLObjectInverseOf : OWLObjectPropertyExpression
    {
        #region Properties
        /// <summary>
        /// The object property on which this OWLObjectInverseOf expression is acting as anonymous inverse (e.g: http://example.org/loves)
        /// </summary>
        [XmlElement]
        public OWLObjectProperty ObjectProperty { get; set; }
        #endregion

        #region Ctors
        internal OWLObjectInverseOf() { }

        /// <summary>
        /// Builds an OWLObjectInverseOf on the given object property
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLObjectInverseOf(OWLObjectProperty objectProperty)
            => ObjectProperty = objectProperty ?? throw new OWLException($"Cannot create OWLObjectInverseOf because given '{nameof(objectProperty)}' parameter is null");
        #endregion

        #region Methods
        /// <inheritdoc/>
        internal override void PushNestedExpressions(Stack<OWLExpression> nestedExpressions)
        {
            //An inverse holds the property it reads backwards
            nestedExpressions.Push(ObjectProperty);
        }

        /// <summary>
        /// Gets the SWRL representation of this OWLObjectInverseOf expression
        /// </summary>
        public override string ToSWRLString()
        {
            StringBuilder sb = new StringBuilder();

            sb.Append("inverse(");
            sb.Append(ObjectProperty.ToSWRLString());
            sb.Append(')');

            return sb.ToString();
        }

        /// <summary>
        /// Gets the OWL2/Manchester representation of this OWLObjectInverseOf expression
        /// </summary>
        public override string ToManchesterString(OWLManchesterContext manchesterContext)
            => $"inverse {ObjectProperty.ToManchesterString(manchesterContext)}";

        /// <summary>
        /// Gets the OWL2/Functional-Style representation of this OWLObjectInverseOf expression
        /// </summary>
        public override string ToFunctionalString(OWLFunctionalContext functionalContext)
            => $"ObjectInverseOf( {ObjectProperty.ToFunctionalString(functionalContext)} )";

        /// <summary>
        /// Exports this OWLObjectInverseOf expression to an equivalent RDFGraph object
        /// </summary>
        internal override RDFGraph ToRDFGraph(RDFResource expressionIRI=null)
        {
            RDFGraph graph = new RDFGraph();
            expressionIRI = expressionIRI ?? GetIRI();

            graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.OWL.INVERSE_OF, ObjectProperty.GetIRI()));
            return graph.UnionWith(ObjectProperty.ToRDFGraph());
        }
        #endregion
    }
}