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
    /// OWLDataExactCardinality is a class expression that restricts a class to individuals having exactly a specified number of values for a given datatype property.
    /// For example, DataExactCardinality(2 hasPhoneNumber) defines the class of individuals that have exactly two phone numbers,
    /// allowing precise control over the number of data property assertions without permitting more or fewer values.
    /// </summary>
    [XmlRoot("DataExactCardinality")]
    public sealed class OWLDataExactCardinality : OWLClassExpression
    {
        #region Properties
        /// <summary>
        /// The data property on which this class expression is defined
        /// </summary>
        [XmlElement(ElementName="DataProperty", Order=1)]
        public OWLDataProperty DataProperty { get; set; }

        /// <summary>
        /// The qualifying datarange expression required on the literal values assumed by the data property
        /// </summary>
        [XmlElement(typeof(OWLDatatype), ElementName="Datatype", Order=2)]
        [XmlElement(typeof(OWLDataIntersectionOf), ElementName="DataIntersectionOf", Order=2)]
        [XmlElement(typeof(OWLDataUnionOf), ElementName="DataUnionOf", Order=2)]
        [XmlElement(typeof(OWLDataComplementOf), ElementName="DataComplementOf", Order=2)]
        [XmlElement(typeof(OWLDataOneOf), ElementName="DataOneOf", Order=2)]
        [XmlElement(typeof(OWLDatatypeRestriction), ElementName="DatatypeRestriction", Order=2)]
        public OWLDataRangeExpression DataRangeExpression { get; set; }

        /// <summary>
        /// The cardinality required on the literal values assumed by the data property
        /// </summary>
        [XmlAttribute("cardinality", DataType="nonNegativeInteger")]
        public string Cardinality { get; set; } = "0";
        #endregion

        #region Ctors
        internal OWLDataExactCardinality() { }

        /// <summary>
        /// Builds an OWLDataExactCardinality with the given data property and cardinality
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLDataExactCardinality(OWLDataProperty dataProperty, uint cardinality)
        {
            DataProperty = dataProperty ?? throw new OWLException($"Cannot create OWLDataExactCardinality because given '{nameof(dataProperty)}' parameter is null");
            Cardinality = cardinality.ToString();
        }

        /// <summary>
        /// Builds an OWLDataExactCardinality with the given data property, cardinality and qualifying datarange expression
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLDataExactCardinality(OWLDataProperty dataProperty, uint cardinality, OWLDataRangeExpression datarangeExpression) : this(dataProperty, cardinality)
            => DataRangeExpression = datarangeExpression ?? throw new OWLException($"Cannot create OWLDataExactCardinality because given '{nameof(datarangeExpression)}' parameter is null");
        #endregion

        #region Methods
        /// <inheritdoc/>
        internal override void PushNestedExpressions(Stack<OWLExpression> nestedExpressions)
        {
            //A cardinality restriction holds its property and, when qualified, its data range
            nestedExpressions.Push(DataProperty);
            nestedExpressions.Push(DataRangeExpression);
        }

        /// <summary>
        /// Gets the SWRL representation of this OWLDataExactCardinality expression
        /// </summary>
        public override string ToSWRLString()
        {
            StringBuilder sb = new StringBuilder();

            sb.Append('(');
            sb.Append(DataProperty.ToSWRLString());
            sb.Append(" exactly ");
            sb.Append(Cardinality);
            if (DataRangeExpression != null)
            {
                sb.Append(' ');
                sb.Append(DataRangeExpression.ToSWRLString());
            }
            sb.Append(')');

            return sb.ToString();
        }

        /// <summary>
        /// Gets the OWL2/Manchester representation of this OWLDataExactCardinality expression
        /// </summary>
        public override string ToManchesterString(OWLManchesterContext manchesterContext)
            => $"{DataProperty.ToManchesterString(manchesterContext)} exactly {Cardinality}{(DataRangeExpression != null ? $" {manchesterContext.Nest(DataRangeExpression)}" : string.Empty)}";

        /// <summary>
        /// Gets the OWL2/Functional-Style representation of this OWLDataExactCardinality expression
        /// </summary>
        public override string ToFunctionalString(OWLFunctionalContext functionalContext)
            //The qualifying datarange is optional in the grammar (unqualified cardinality restriction),
            //so it is only appended when present, mirroring the same conditional already used for Manchester
            => $"DataExactCardinality( {Cardinality} {DataProperty.ToFunctionalString(functionalContext)}{(DataRangeExpression != null ? $" {DataRangeExpression.ToFunctionalString(functionalContext)}" : string.Empty)} )";

        /// <summary>
        /// Exports this OWLDataExactCardinality expression to an equivalent RDFGraph object
        /// </summary>
        internal override RDFGraph ToRDFGraph(RDFResource expressionIRI=null)
        {
            RDFGraph graph = new RDFGraph();
            expressionIRI = expressionIRI ?? GetIRI();

            graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.RESTRICTION));
            graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.OWL.ON_PROPERTY, DataProperty.GetIRI()));
            graph = graph.UnionWith(DataProperty.ToRDFGraph());
            if (DataRangeExpression == null)
            {
                graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.OWL.CARDINALITY, new RDFTypedLiteral(Cardinality, RDFModelEnums.RDFDatatypes.XSD_NONNEGATIVEINTEGER)));
            }
            else
            {
                RDFResource drExpressionIRI = DataRangeExpression.GetIRI();
                graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.OWL.ON_DATARANGE, drExpressionIRI));
                graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.OWL.QUALIFIED_CARDINALITY, new RDFTypedLiteral(Cardinality, RDFModelEnums.RDFDatatypes.XSD_NONNEGATIVEINTEGER)));
                graph = graph.UnionWith(DataRangeExpression.ToRDFGraph(drExpressionIRI));
            }

            return graph;
        }
        #endregion
    }
}