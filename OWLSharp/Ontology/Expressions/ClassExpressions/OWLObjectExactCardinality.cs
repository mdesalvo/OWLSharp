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
    /// OWLObjectExactCardinality is a class expression that restricts a class to individuals having exactly a specified number of related individuals for a given object property.
    /// For example, ObjectExactCardinality(2 hasParent) defines the class of individuals that have exactly two parents,
    /// allowing precise control over the number of object property assertions without permitting more or fewer relationships.
    /// </summary>
    [XmlRoot("ObjectExactCardinality")]
    public sealed class OWLObjectExactCardinality : OWLClassExpression
    {
        #region Properties
        /// <summary>
        /// The object property expression on which this class expression is defined
        /// </summary>
        [XmlElement(typeof(OWLObjectProperty), ElementName="ObjectProperty", Order=1)]
        [XmlElement(typeof(OWLObjectInverseOf), ElementName="ObjectInverseOf", Order=1)]
        public OWLObjectPropertyExpression ObjectPropertyExpression { get; set; }

        /// <summary>
        /// The qualifying class expression required on the individuals targeted by the object property expression
        /// </summary>
        [XmlElement(typeof(OWLClass), ElementName="Class", Order=2)]
        [XmlElement(typeof(OWLObjectIntersectionOf), ElementName="ObjectIntersectionOf", Order=2)]
        [XmlElement(typeof(OWLObjectUnionOf), ElementName="ObjectUnionOf", Order=2)]
        [XmlElement(typeof(OWLObjectComplementOf), ElementName="ObjectComplementOf", Order=2)]
        [XmlElement(typeof(OWLObjectOneOf), ElementName="ObjectOneOf", Order=2)]
        [XmlElement(typeof(OWLObjectSomeValuesFrom), ElementName="ObjectSomeValuesFrom", Order=2)]
        [XmlElement(typeof(OWLObjectAllValuesFrom), ElementName="ObjectAllValuesFrom", Order=2)]
        [XmlElement(typeof(OWLObjectHasValue), ElementName="ObjectHasValue", Order=2)]
        [XmlElement(typeof(OWLObjectHasSelf), ElementName="ObjectHasSelf", Order=2)]
        [XmlElement(typeof(OWLObjectMinCardinality), ElementName="ObjectMinCardinality", Order=2)]
        [XmlElement(typeof(OWLObjectMaxCardinality), ElementName="ObjectMaxCardinality", Order=2)]
        [XmlElement(typeof(OWLObjectExactCardinality), ElementName="ObjectExactCardinality", Order=2)]
        [XmlElement(typeof(OWLDataSomeValuesFrom), ElementName="DataSomeValuesFrom", Order=2)]
        [XmlElement(typeof(OWLDataAllValuesFrom), ElementName="DataAllValuesFrom", Order=2)]
        [XmlElement(typeof(OWLDataHasValue), ElementName="DataHasValue", Order=2)]
        [XmlElement(typeof(OWLDataMinCardinality), ElementName="DataMinCardinality", Order=2)]
        [XmlElement(typeof(OWLDataMaxCardinality), ElementName="DataMaxCardinality", Order=2)]
        [XmlElement(typeof(OWLDataExactCardinality), ElementName="DataExactCardinality", Order=2)]
        public OWLClassExpression ClassExpression { get; set; }

        /// <summary>
        /// The cardinality required on the individuals targeted by the object property expressions
        /// </summary>
        [XmlAttribute("cardinality", DataType="nonNegativeInteger")]
        public string Cardinality { get; set; } = "0";
        #endregion

        #region Ctors
        internal OWLObjectExactCardinality() { }

        /// <summary>
        /// Builds an OWLObjectExactCardinality with the given object property expression and cardinality
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLObjectExactCardinality(OWLObjectPropertyExpression objectPropertyExpression, uint cardinality)
        {
            ObjectPropertyExpression = objectPropertyExpression ?? throw new OWLException($"Cannot create OWLObjectExactCardinality because given '{nameof(objectPropertyExpression)}' parameter is null");
            Cardinality = cardinality.ToString();
        }

        /// <summary>
        /// Builds an OWLObjectExactCardinality with the given object property expression, cardinality and qualifying class expression
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLObjectExactCardinality(OWLObjectPropertyExpression objectPropertyExpression, uint cardinality, OWLClassExpression classExpression) : this(objectPropertyExpression, cardinality)
            => ClassExpression = classExpression ?? throw new OWLException($"Cannot create OWLObjectExactCardinality because given '{nameof(classExpression)}' parameter is null");
        #endregion

        #region Methods
        /// <inheritdoc/>
        internal override void PushNestedExpressions(Stack<OWLExpression> nestedExpressions)
        {
            //A cardinality restriction holds its property and, when qualified, its filler
            nestedExpressions.Push(ObjectPropertyExpression);
            nestedExpressions.Push(ClassExpression);
        }

        /// <summary>
        /// Gets the SWRL representation of this OWLObjectExactCardinality expression
        /// </summary>
        public override string ToSWRLString()
        {
            StringBuilder sb = new StringBuilder();

            sb.Append('(');
            sb.Append(ObjectPropertyExpression.ToSWRLString());
            sb.Append(" exactly ");
            sb.Append(Cardinality);
            if (ClassExpression != null)
            {
                sb.Append(' ');
                sb.Append(ClassExpression.ToSWRLString());
            }
            sb.Append(')');

            return sb.ToString();
        }

        /// <summary>
        /// Gets the OWL2/Manchester representation of this OWLObjectExactCardinality expression
        /// </summary>
        public override string ToManchesterString(OWLManchesterContext manchesterContext)
            => $"{ObjectPropertyExpression.ToManchesterString(manchesterContext)} exactly {Cardinality}{(ClassExpression != null ? $" {manchesterContext.Nest(ClassExpression)}" : string.Empty)}";

        /// <summary>
        /// Gets the OWL2/Functional-Style representation of this OWLObjectExactCardinality expression
        /// </summary>
        public override string ToFunctionalString(OWLFunctionalContext functionalContext)
            //The qualifying class expression is optional in the grammar (unqualified cardinality restriction),
            //so it is only appended when present, mirroring the same conditional already used for Manchester
            => $"ObjectExactCardinality( {Cardinality} {ObjectPropertyExpression.ToFunctionalString(functionalContext)}{(ClassExpression != null ? $" {ClassExpression.ToFunctionalString(functionalContext)}" : string.Empty)} )";

        /// <summary>
        /// Exports this OWLObjectExactCardinality expression to an equivalent RDFGraph object
        /// </summary>
        internal override RDFGraph ToRDFGraph(RDFResource expressionIRI=null)
        {
            RDFGraph graph = new RDFGraph();
            expressionIRI = expressionIRI ?? GetIRI();

            RDFResource objPropExpressionIRI = ObjectPropertyExpression.GetIRI();
            graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.RESTRICTION));
            graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.OWL.ON_PROPERTY, objPropExpressionIRI));
            graph = graph.UnionWith(ObjectPropertyExpression.ToRDFGraph(objPropExpressionIRI));
            if (ClassExpression == null)
            {
                graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.OWL.CARDINALITY, new RDFTypedLiteral(Cardinality, RDFModelEnums.RDFDatatypes.XSD_NONNEGATIVEINTEGER)));
            }
            else
            {
                RDFResource clsExpressionIRI = ClassExpression.GetIRI();
                graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.OWL.ON_CLASS, clsExpressionIRI));
                graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.OWL.QUALIFIED_CARDINALITY, new RDFTypedLiteral(Cardinality, RDFModelEnums.RDFDatatypes.XSD_NONNEGATIVEINTEGER)));
                graph = graph.UnionWith(ClassExpression.ToRDFGraph(clsExpressionIRI));
            }

            return graph;
        }
        #endregion
    }
}