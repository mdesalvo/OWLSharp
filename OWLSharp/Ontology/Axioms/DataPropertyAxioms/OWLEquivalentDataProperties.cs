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

using RDFSharp.Model;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLEquivalentDataProperties axiom asserts that two or more datatype properties have exactly
    /// the same set of individual-literal pairs, meaning they are logically equivalent and interchangeable.
    /// For example, EquivalentDataProperties(hasAge age) states that the properties hasAge and age
    /// relate individuals to data values in exactly the same way, allowing reasoners to infer that
    /// any assertion using one property implies the corresponding assertion with the other property.
    /// </summary>
    [XmlRoot("EquivalentDataProperties")]
    public sealed class OWLEquivalentDataProperties : OWLDataPropertyAxiom
    {
        #region Properties
        /// <summary>
        /// The set of data properties asserted to be equivalent (e.g: http://example.org/hasAge, http://example.org/age)
        /// </summary>
        [XmlElement(ElementName="DataProperty", Order=2)]
        public List<OWLDataProperty> DataProperties { get; set; }
        #endregion

        #region Ctors
        internal OWLEquivalentDataProperties() { }

        /// <summary>
        /// Builds an OWLEquivalentDataProperties with the given set of data properties (must be at least 2)
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLEquivalentDataProperties(List<OWLDataProperty> dataProperties) : this()
        {
            #region Guards
            if (dataProperties == null)
                throw new OWLException($"Cannot create OWLEquivalentDataProperties because given '{nameof(dataProperties)}' parameter is null");
            if (dataProperties.Count < 2)
                throw new OWLException($"Cannot create OWLEquivalentDataProperties because given '{nameof(dataProperties)}' parameter must contain at least 2 elements");
            if (dataProperties.Any(dp => dp == null))
                throw new OWLException($"Cannot create OWLEquivalentDataProperties because given '{nameof(dataProperties)}' parameter contains a null element");
            #endregion

            DataProperties = dataProperties;
        }
        #endregion

        #region Methods
        /// <inheritdoc/>
        internal override void PushNestedExpressions(Stack<OWLExpression> nestedExpressions)
        {
            //An EquivalentDataProperties holds every property it equates
            OWLExpression.PushEach(nestedExpressions, DataProperties);
        }

        /// <summary>
        /// Gets the contribution of this OWLEquivalentDataProperties to the OWL2/Manchester rendering of the ontology
        /// </summary>
        internal override OWLManchesterFrameItem ToManchesterFrameItem(OWLManchesterContext manchesterContext)
            => new OWLManchesterFrameItem {
                FrameKind = OWLManchesterFrameKind.Misc,
                SectionKeyword = "EquivalentProperties:",
                ItemText = $"{manchesterContext.RenderAxiomAnnotations(Annotations)}{string.Join(", ", DataProperties.Select(dtProp => dtProp.ToManchesterString(manchesterContext)))}" };

        /// <summary>
        /// Gets the OWL2/Functional-Style representation of this EquivalentDataProperties axiom
        /// </summary>
        internal override string ToFunctionalString(OWLFunctionalContext functionalContext)
            => $"EquivalentDataProperties( {functionalContext.RenderAxiomAnnotations(Annotations)}{string.Join(" ", DataProperties.Select(dtProp => dtProp.ToFunctionalString(functionalContext)))} )";

        /// <summary>
        /// Exports this OWLEquivalentDataProperties to an equivalent RDFGraph object
        /// </summary>
        public override RDFGraph ToRDFGraph()
        {
            RDFGraph graph = new RDFGraph();

            List<RDFResource> dtPropIRIs = new List<RDFResource>();
            foreach (OWLDataProperty dataProperty in DataProperties)
            {
                dtPropIRIs.Add(dataProperty.GetIRI());
                graph = graph.UnionWith(dataProperty.ToRDFGraph());
            }

            //Axiom Triple(s)
            List<RDFTriple> axiomTriples = new List<RDFTriple>();
            for (int i = 0; i < DataProperties.Count - 1; i++)
                for (int j = i+1; j < DataProperties.Count; j++)
                {
                    RDFTriple axiomTriple = new RDFTriple(dtPropIRIs[i], RDFVocabulary.OWL.EQUIVALENT_PROPERTY, dtPropIRIs[j]);
                    axiomTriples.Add(axiomTriple);
                    graph.AddTriple(axiomTriple);
                }

            //Annotations
            foreach (OWLAnnotation annotation in Annotations)
                foreach (RDFTriple axiomTriple in axiomTriples)
                    graph = graph.UnionWith(annotation.ToRDFGraph(axiomTriple));

            return graph;
        }
        #endregion
    }
}