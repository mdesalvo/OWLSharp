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
using System.Linq;
using System.Text;
using System.Xml.Serialization;
using RDFSharp.Model;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLObjectIntersectionOf is a class expression that represents the intersection of two or more classes,
    /// containing only individuals that simultaneously belong to ALL specified classes.
    /// For example, ObjectIntersectionOf(Student, Employee) defines the class of individuals that are both students and employees,
    /// allowing you to create more specific classes through logical conjunction.
    /// </summary>
    [XmlRoot("ObjectIntersectionOf")]
    public sealed class OWLObjectIntersectionOf : OWLClassExpression
    {
        #region Properties
        /// <summary>
        /// The set of class expressions on which this intersection is defined
        /// </summary>
        [XmlElement(typeof(OWLClass), ElementName="Class")]
        [XmlElement(typeof(OWLObjectIntersectionOf), ElementName="ObjectIntersectionOf")]
        [XmlElement(typeof(OWLObjectUnionOf), ElementName="ObjectUnionOf")]
        [XmlElement(typeof(OWLObjectComplementOf), ElementName="ObjectComplementOf")]
        [XmlElement(typeof(OWLObjectOneOf), ElementName="ObjectOneOf")]
        [XmlElement(typeof(OWLObjectSomeValuesFrom), ElementName="ObjectSomeValuesFrom")]
        [XmlElement(typeof(OWLObjectAllValuesFrom), ElementName="ObjectAllValuesFrom")]
        [XmlElement(typeof(OWLObjectHasValue), ElementName="ObjectHasValue")]
        [XmlElement(typeof(OWLObjectHasSelf), ElementName="ObjectHasSelf")]
        [XmlElement(typeof(OWLObjectMinCardinality), ElementName="ObjectMinCardinality")]
        [XmlElement(typeof(OWLObjectMaxCardinality), ElementName="ObjectMaxCardinality")]
        [XmlElement(typeof(OWLObjectExactCardinality), ElementName="ObjectExactCardinality")]
        [XmlElement(typeof(OWLDataSomeValuesFrom), ElementName="DataSomeValuesFrom")]
        [XmlElement(typeof(OWLDataAllValuesFrom), ElementName="DataAllValuesFrom")]
        [XmlElement(typeof(OWLDataHasValue), ElementName="DataHasValue")]
        [XmlElement(typeof(OWLDataMinCardinality), ElementName="DataMinCardinality")]
        [XmlElement(typeof(OWLDataMaxCardinality), ElementName="DataMaxCardinality")]
        [XmlElement(typeof(OWLDataExactCardinality), ElementName="DataExactCardinality")]
        public List<OWLClassExpression> ClassExpressions { get; set; }
        #endregion

        #region Ctors
        internal OWLObjectIntersectionOf() { }

        /// <summary>
        /// Builds an OWLObjectIntersectionOf on the given set of class expressions (must be at least 2)
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLObjectIntersectionOf(List<OWLClassExpression> classExpressions)
        {
            #region Guards
            if (classExpressions == null)
                throw new OWLException($"Cannot create OWLObjectIntersectionOf because given '{nameof(classExpressions)}' parameter is null");
            if (classExpressions.Count < 2)
                throw new OWLException($"Cannot create OWLObjectIntersectionOf because given '{nameof(classExpressions)}' parameter must contain at least 2 elements");
            if (classExpressions.Any(cex => cex == null))
                throw new OWLException($"Cannot create OWLObjectIntersectionOf because given '{nameof(classExpressions)}' parameter contains a null element");
            #endregion

            ClassExpressions = classExpressions;
        }
        #endregion

        #region Methods
        /// <inheritdoc/>
        internal override void PushNestedExpressions(Stack<OWLExpression> nestedExpressions)
        {
            //An intersection holds each of its members
            PushEach(nestedExpressions, ClassExpressions);
        }

        /// <summary>
        /// Gets the SWRL representation of this OWLObjectIntersectionOf expression
        /// </summary>
        public override string ToSWRLString()
        {
            StringBuilder sb = new StringBuilder();

            sb.Append('(');
            sb.Append(string.Join(" and ", ClassExpressions.Select(clsExpr => clsExpr.ToSWRLString())));
            sb.Append(')');

            return sb.ToString();
        }

        /// <summary>
        /// Gets the OWL2/Manchester representation of this OWLObjectIntersectionOf expression
        /// </summary>
        public override string ToManchesterString(OWLManchesterContext manchesterContext)
            => string.Join(" and ", ClassExpressions.Select(manchesterContext.Nest));

        /// <summary>
        /// Gets the OWL2/Functional-Style representation of this OWLObjectIntersectionOf expression
        /// </summary>
        public override string ToFunctionalString(OWLFunctionalContext functionalContext)
            => $"ObjectIntersectionOf( {string.Join(" ", ClassExpressions.Select(classExpression => classExpression.ToFunctionalString(functionalContext)))} )";

        /// <summary>
        /// Exports this OWLObjectIntersectionOf expression to an equivalent RDFGraph object
        /// </summary>
        internal override RDFGraph ToRDFGraph(RDFResource expressionIRI=null)
        {
            RDFGraph graph = new RDFGraph();
            expressionIRI = expressionIRI ?? GetIRI();

            RDFCollection objectIntersectionOfCollection = new RDFCollection(RDFModelEnums.RDFItemTypes.Resource);
            foreach (OWLClassExpression classExpression in ClassExpressions)
            {
                RDFResource clsExpressionIRI = classExpression.GetIRI();
                objectIntersectionOfCollection.AddItem(clsExpressionIRI);
                graph = graph.UnionWith(classExpression.ToRDFGraph(clsExpressionIRI));
            }
            graph.AddCollection(objectIntersectionOfCollection);
            graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS));
            graph.AddTriple(new RDFTriple(expressionIRI, RDFVocabulary.OWL.INTERSECTION_OF, objectIntersectionOfCollection.ReificationSubject));

            return graph;
        }
        #endregion
    }
}