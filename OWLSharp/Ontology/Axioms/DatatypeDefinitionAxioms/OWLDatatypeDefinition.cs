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
    /// OWLDatatypeDefinition axiom defines a new named datatype by equating it with a data range expression,
    /// allowing creation of custom datatypes with specific constraints.
    /// For example, DatatypeDefinition(AdultAge DataRangeRestriction(xsd:integer minInclusive "18")) defines
    /// AdultAge as integers greater than or equal to 18, enabling reusable, semantically meaningful datatype names
    /// that encapsulate complex value restrictions for use throughout the ontology.
    /// </summary>
    [XmlRoot("DatatypeDefinition")]
    public sealed class OWLDatatypeDefinition : OWLAxiom
    {
        #region Properties
        /// <summary>
        /// Represents the datatype defined with this axiom (e.g: http://example.org/AdultAge)
        /// </summary>
        [XmlElement(Order=2)]
        public OWLDatatype Datatype { get; set; }

        /// <summary>
        /// Represents the datarange expression constraining the datatype to a specific behavior (e.g: DataRangeRestriction(xsd:integer minInclusive "18"))
        /// </summary>
        [XmlElement(typeof(OWLDatatype), ElementName="Datatype", Order=3)]
        [XmlElement(typeof(OWLDataIntersectionOf), ElementName="DataIntersectionOf", Order=3)]
        [XmlElement(typeof(OWLDataUnionOf), ElementName="DataUnionOf", Order=3)]
        [XmlElement(typeof(OWLDataComplementOf), ElementName="DataComplementOf", Order=3)]
        [XmlElement(typeof(OWLDataOneOf), ElementName="DataOneOf", Order=3)]
        [XmlElement(typeof(OWLDatatypeRestriction), ElementName="DatatypeRestriction", Order=3)]
        public OWLDataRangeExpression DataRangeExpression { get; set; }
        #endregion

        #region Ctors
        internal OWLDatatypeDefinition() { }

        /// <summary>
        /// Builds an OWLDatatypeDefinition with the given datatype and constraining datarange expression
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLDatatypeDefinition(OWLDatatype datatype, OWLDataRangeExpression dataRangeExpression) : this()
        {
            Datatype = datatype ?? throw new OWLException($"Cannot create OWLDatatypeDefinition because given {nameof(datatype)} parameter is null");
            DataRangeExpression = dataRangeExpression ?? throw new OWLException($"Cannot create OWLDatatypeDefinition because given '{nameof(dataRangeExpression)}' parameter is null");
        }
        #endregion

        #region Methods
        /// <inheritdoc/>
        internal override void PushNestedExpressions(Stack<OWLExpression> nestedExpressions)
        {
            //A DatatypeDefinition holds the datatype it names and the data range it gives it
            nestedExpressions.Push(Datatype);
            nestedExpressions.Push(DataRangeExpression);
        }

        /// <summary>
        /// Gets the contribution of this OWLDatatypeDefinition to the OWL2/Manchester rendering of the ontology
        /// </summary>
        internal override OWLManchesterFrameItem ToManchesterFrameItem(OWLManchesterContext manchesterContext)
            => new OWLManchesterFrameItem {
                FrameKind = OWLManchesterFrameKind.Datatype,
                EntityName = Datatype.ToManchesterString(manchesterContext),
                SectionKeyword = "EquivalentTo:",
                ItemText = $"{manchesterContext.RenderAxiomAnnotations(Annotations)}{DataRangeExpression.ToManchesterString(manchesterContext)}" };

        /// <summary>
        /// Gets the OWL2/Functional-Style representation of this DatatypeDefinition axiom
        /// </summary>
        internal override string ToFunctionalString(OWLFunctionalContext functionalContext)
            => $"DatatypeDefinition( {functionalContext.RenderAxiomAnnotations(Annotations)}{Datatype.ToFunctionalString(functionalContext)} {DataRangeExpression.ToFunctionalString(functionalContext)} )";

        /// <summary>
        /// Exports this OWLDatatypeDefinition to an equivalent RDFGraph object
        /// </summary>
        public override RDFGraph ToRDFGraph()
        {
            RDFGraph graph = new RDFGraph();
            RDFResource datatypeIRI = Datatype.GetIRI();
            RDFResource drExpressionIRI = DataRangeExpression.GetIRI();
            graph.AddTriple(new RDFTriple(datatypeIRI, RDFVocabulary.OWL.EQUIVALENT_CLASS, drExpressionIRI));
            graph = graph.UnionWith(DataRangeExpression.ToRDFGraph(drExpressionIRI));

            //Axiom Triple
            RDFTriple axiomTriple = new RDFTriple(datatypeIRI, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.DATATYPE);
            graph.AddTriple(axiomTriple);

            //Annotations
            foreach (OWLAnnotation annotation in Annotations)
                graph = graph.UnionWith(annotation.ToRDFGraph(axiomTriple));

            return graph;
        }
        #endregion
    }
}