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
using System.Text;
using System.Xml.Serialization;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLObjectHasSelf is a class expression that restricts a class to individuals that are related to themselves through a specified object property.
    /// For example, ObjectHasSelf(knows) defines the class of individuals where the knows property relates them to themselves (i.e., they know themselves),
    /// allowing you to express reflexive relationships and self-referential properties.
    /// </summary>
    [XmlRoot("ObjectHasSelf")]
    public sealed class OWLObjectHasSelf : OWLClassExpression
    {
        #region Properties
        /// <summary>
        /// The object property expression on which this class expression is defined
        /// </summary>
        [XmlElement(typeof(OWLObjectProperty), ElementName="ObjectProperty")]
        [XmlElement(typeof(OWLObjectInverseOf), ElementName="ObjectInverseOf")]
        public OWLObjectPropertyExpression ObjectPropertyExpression { get; set; }
        #endregion

        #region Ctors
        internal OWLObjectHasSelf() { }

        /// <summary>
        /// Builds an OWLObjectHasSelf expression with the given object property expression
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLObjectHasSelf(OWLObjectPropertyExpression objectPropertyExpression)
            => ObjectPropertyExpression = objectPropertyExpression ?? throw new OWLException($"Cannot create OWLObjectHasSelf because given '{nameof(objectPropertyExpression)}' parameter is null");
        #endregion

        #region Methods
        /// <inheritdoc/>
        internal override void PushNestedExpressions(Stack<OWLExpression> nestedExpressions)
        {
            //A self restriction holds its property alone
            nestedExpressions.Push(ObjectPropertyExpression);
        }

        /// <summary>
        /// Gets the SWRL representation of this OWLObjectHasSelf expression
        /// </summary>
        public override string ToSWRLString()
        {
            StringBuilder sb = new StringBuilder();

            sb.Append('(');
            sb.Append(ObjectPropertyExpression.ToSWRLString());
            sb.Append(" Self)");

            return sb.ToString();
        }

        /// <summary>
        /// Gets the OWL2/Manchester representation of this OWLObjectHasSelf expression
        /// </summary>
        public override string ToManchesterString(OWLManchesterContext manchesterContext)
            => $"{ObjectPropertyExpression.ToManchesterString(manchesterContext)} Self";

        /// <summary>
        /// Gets the OWL2/Functional-Style representation of this OWLObjectHasSelf expression
        /// </summary>
        public override string ToFunctionalString(OWLFunctionalContext functionalContext)
            => $"ObjectHasSelf( {ObjectPropertyExpression.ToFunctionalString(functionalContext)} )";

        /// <summary>
        /// Exports this OWLObjectHasSelf expression to an equivalent RDFGraph object
        /// </summary>
        internal override RDFGraph ToRDFGraph(RDFResource expressionIRI=null)
        {
            RDFGraph graph = new RDFGraph();
            expressionIRI = expressionIRI ?? GetIRI();

            RDFResource objPropExpressionIRI = ObjectPropertyExpression.GetIRI();
            graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.RESTRICTION));
            graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.OWL.ON_PROPERTY, objPropExpressionIRI));
            graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.OWL.HAS_SELF, RDFTypedLiteral.True));
            return graph.UnionWith(ObjectPropertyExpression.ToRDFGraph(objPropExpressionIRI));
        }
        #endregion
    }
}