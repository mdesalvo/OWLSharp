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
    /// OWLDataHasValue is a class expression that restricts a class to individuals having a specific literal value for a given datatype property.
    /// For example, DataHasValue(hasCountryCode "IT") defines the class of all individuals whose hasCountryCode property has the exact value "IT",
    /// allowing you to define classes based on the presence of particular data values.
    /// </summary>
    [XmlRoot("DataHasValue")]
    public sealed class OWLDataHasValue : OWLClassExpression
    {
        #region Properties
        /// <summary>
        /// The data property on which this class expression is defined
        /// </summary>
        [XmlElement(Order=1)]
        public OWLDataProperty DataProperty { get; set; }

        /// <summary>
        /// The literal value required to be assumed by the data property
        /// </summary>
        [XmlElement(Order=2)]
        public OWLLiteral Literal { get; set; }
        #endregion

        #region Ctors
        internal OWLDataHasValue() { }

        /// <summary>
        /// Builds an OWLDataHasValue expression with the given data property and required literal value
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLDataHasValue(OWLDataProperty dataProperty, OWLLiteral literal)
        {
            DataProperty = dataProperty ?? throw new OWLException($"Cannot create OWLDataHasValue because given '{nameof(dataProperty)}' parameter is null");
            Literal = literal ?? throw new OWLException($"Cannot create OWLDataHasValue because given '{nameof(literal)}' parameter is null");
        }
        #endregion

        #region Methods
        /// <inheritdoc/>
        internal override void PushNestedExpressions(Stack<OWLExpression> nestedExpressions)
        {
            //A value restriction holds its property and its literal
            nestedExpressions.Push(DataProperty);
            nestedExpressions.Push(Literal);
        }

        /// <summary>
        /// Gets the SWRL representation of this OWLDataHasValue expression
        /// </summary>
        public override string ToSWRLString()
        {
            StringBuilder sb = new StringBuilder();

            sb.Append('(');
            sb.Append(DataProperty.ToSWRLString());
            sb.Append(" value ");
            sb.Append(Literal.ToSWRLString());
            sb.Append(')');

            return sb.ToString();
        }

        /// <summary>
        /// Gets the OWL2/Manchester representation of this OWLDataHasValue expression
        /// </summary>
        public override string ToManchesterString(OWLManchesterContext manchesterContext)
            => $"{DataProperty.ToManchesterString(manchesterContext)} value {Literal.ToManchesterString(manchesterContext)}";

        /// <summary>
        /// Gets the OWL2/Functional-Style representation of this OWLDataHasValue expression
        /// </summary>
        public override string ToFunctionalString(OWLFunctionalContext functionalContext)
            => $"DataHasValue( {DataProperty.ToFunctionalString(functionalContext)} {Literal.ToFunctionalString(functionalContext)} )";

        /// <summary>
        /// Exports this OWLDataHasValue expression to an equivalent RDFGraph object
        /// </summary>
        internal override RDFGraph ToRDFGraph(RDFResource expressionIRI=null)
        {
            RDFGraph graph = new RDFGraph();
            expressionIRI = expressionIRI ?? GetIRI();

            graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.RESTRICTION));
            graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.OWL.ON_PROPERTY, DataProperty.GetIRI()));
            graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.OWL.HAS_VALUE, Literal.GetLiteral()));
            return graph.UnionWith(DataProperty.ToRDFGraph());
        }
        #endregion
    }
}