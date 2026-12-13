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
    /// OWLEquivalentClasses axiom asserts that two or more classes have exactly the same set of individuals,
    /// meaning they are logically equivalent and interchangeable. For example, EquivalentClasses(Human Person)
    /// states that the classes Human and Person contain precisely the same instances, allowing reasoners to infer
    /// that any individual belonging to one class also belongs to the other and enabling bidirectional subsumption reasoning.
    /// </summary>
    [XmlRoot("EquivalentClasses")]
    public sealed class OWLEquivalentClasses : OWLClassAxiom
    {
        #region Properties
        /// <summary>
        /// The set of class expressions asserted to be equivalent (e.g: http://example.org/Human, http://example.org/Person)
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
        public List<OWLClassExpression> ClassExpressions { get; set; }
        #endregion

        #region Ctors
        internal OWLEquivalentClasses() { }

        /// <summary>
        /// Builds an OWLEquivalentClasses with the given set of equivalent class expressions (must be at least 2)
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLEquivalentClasses(List<OWLClassExpression> classExpressions) : this()
        {
            #region Guards
            if (classExpressions == null)
                throw new OWLException($"Cannot create OWLEquivalentClasses because given '{nameof(classExpressions)}' parameter is null");
            if (classExpressions.Count < 2)
                throw new OWLException($"Cannot create OWLEquivalentClasses because given '{nameof(classExpressions)}' parameter must contain at least 2 elements");
            if (classExpressions.Any(cex => cex == null))
                throw new OWLException($"Cannot create OWLEquivalentClasses because given '{nameof(classExpressions)}' parameter contains a null element");
            #endregion

            ClassExpressions = classExpressions;
        }
        #endregion

        #region Methods
        /// <inheritdoc/>
        internal override void PushNestedExpressions(Stack<OWLExpression> nestedExpressions)
        {
            //An EquivalentClasses holds every class it equates
            OWLExpression.PushEach(nestedExpressions, ClassExpressions);
        }

        /// <summary>
        /// Gets the contribution of this OWLEquivalentClasses to the OWL2/Manchester rendering of the ontology
        /// </summary>
        internal override OWLManchesterFrameItem ToManchesterFrameItem(OWLManchesterContext manchesterContext)
            => new OWLManchesterFrameItem {
                FrameKind = OWLManchesterFrameKind.Misc,
                SectionKeyword = "EquivalentClasses:",
                ItemText = $"{manchesterContext.RenderAxiomAnnotations(Annotations)}{string.Join(", ", ClassExpressions.Select(clsExpr => clsExpr.ToManchesterString(manchesterContext)))}" };

        /// <summary>
        /// Gets the OWL2/Functional-Style representation of this EquivalentClasses axiom
        /// </summary>
        internal override string ToFunctionalString(OWLFunctionalContext functionalContext)
            => $"EquivalentClasses( {functionalContext.RenderAxiomAnnotations(Annotations)}{string.Join(" ", ClassExpressions.Select(clsExpr => clsExpr.ToFunctionalString(functionalContext)))} )";

        /// <summary>
        /// Exports this OWLEquivalentClasses to an equivalent RDFGraph object
        /// </summary>
        public override RDFGraph ToRDFGraph()
        {
            RDFGraph graph = new RDFGraph();

            List<RDFResource> clsExpressionIRIs = new List<RDFResource>();
            foreach (OWLClassExpression classExpression in ClassExpressions)
            {
                RDFResource clsExpressionIRI = classExpression.GetIRI();
                clsExpressionIRIs.Add(clsExpressionIRI);
                graph = graph.UnionWith(classExpression.ToRDFGraph(clsExpressionIRI));
            }

            //Axiom Triple(s)
            List<RDFTriple> axiomTriples = new List<RDFTriple>();
            for (int i = 0; i < ClassExpressions.Count - 1; i++)
                for (int j = i+1; j < ClassExpressions.Count; j++)
                {
                    RDFTriple axiomTriple = new RDFTriple(clsExpressionIRIs[i], RDFVocabulary.OWL.EQUIVALENT_CLASS, clsExpressionIRIs[j]);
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