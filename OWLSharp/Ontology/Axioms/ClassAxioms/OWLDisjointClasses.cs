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
    /// OWLDisjointClasses axiom asserts that two or more classes have no individuals in common,
    /// meaning their extensions are mutually exclusive. For example, DisjointClasses(Male Female)
    /// states that no individual can be both Male and Female simultaneously, allowing reasoners
    /// to detect inconsistencies when an individual is asserted or inferred to belong to multiple disjoint classes.
    /// </summary>
    [XmlRoot("DisjointClasses")]
    public sealed class OWLDisjointClasses : OWLClassAxiom
    {
        #region Properties
        /// <summary>
        /// The set of class expressions asserted to be pairwise disjoint (e.g: http://example.org/Male, http://example.org/Female)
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
        internal OWLDisjointClasses() { }

        /// <summary>
        /// Builds an OWLDisjointClasses with the given set of pairwise disjoint class expressions (must be at least 2)
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLDisjointClasses(List<OWLClassExpression> classExpressions) : this()
        {
            #region Guards
            if (classExpressions == null)
                throw new OWLException($"Cannot create OWLDisjointClasses because given '{nameof(classExpressions)}' parameter is null");
            if (classExpressions.Count < 2)
                throw new OWLException($"Cannot create OWLDisjointClasses because given '{nameof(classExpressions)}' parameter must contain at least 2 elements");
            if (classExpressions.Any(cex => cex == null))
                throw new OWLException($"Cannot create OWLDisjointClasses because given '{nameof(classExpressions)}' parameter contains a null element");
            #endregion

            ClassExpressions = classExpressions;
        }
        #endregion

        #region Methods
        /// <inheritdoc/>
        internal override void PushNestedExpressions(Stack<OWLExpression> nestedExpressions)
        {
            //A DisjointClasses holds every class it keeps apart
            OWLExpression.PushEach(nestedExpressions, ClassExpressions);
        }

        /// <summary>
        /// Gets the contribution of this OWLDisjointClasses to the OWL2/Manchester rendering of the ontology
        /// </summary>
        internal override OWLManchesterFrameItem ToManchesterFrameItem(OWLManchesterContext manchesterContext)
            => new OWLManchesterFrameItem {
                FrameKind = OWLManchesterFrameKind.Misc,
                SectionKeyword = "DisjointClasses:",
                ItemText = $"{manchesterContext.RenderAxiomAnnotations(Annotations)}{string.Join(", ", ClassExpressions.Select(clsExpr => clsExpr.ToManchesterString(manchesterContext)))}" };

        /// <summary>
        /// Gets the OWL2/Functional-Style representation of this DisjointClasses axiom
        /// </summary>
        internal override string ToFunctionalString(OWLFunctionalContext functionalContext)
            => $"DisjointClasses( {functionalContext.RenderAxiomAnnotations(Annotations)}{string.Join(" ", ClassExpressions.Select(clsExpr => clsExpr.ToFunctionalString(functionalContext)))} )";

        /// <summary>
        /// Exports this OWLDisjointClasses to an equivalent RDFGraph object
        /// </summary>
        public override RDFGraph ToRDFGraph()
        {
            RDFGraph graph = new RDFGraph();

            //owl:disjointWith
            if (ClassExpressions.Count == 2)
            {
                RDFResource leftClsExpressionIRI = ClassExpressions[0].GetIRI();
                RDFResource rightClsExpressionIRI = ClassExpressions[1].GetIRI();
                graph = graph.UnionWith(ClassExpressions[0].ToRDFGraph(leftClsExpressionIRI))
                             .UnionWith(ClassExpressions[1].ToRDFGraph(rightClsExpressionIRI));

                //Axiom Triple
                RDFTriple axiomTriple = new RDFTriple(leftClsExpressionIRI, RDFVocabulary.OWL.DISJOINT_WITH, rightClsExpressionIRI);
                graph.AddTriple(axiomTriple);

                //Annotations
                foreach (OWLAnnotation annotation in Annotations)
                    graph = graph.UnionWith(annotation.ToRDFGraph(axiomTriple));
            }

            //owl:AllDisjointClasses
            else
            {
                RDFResource allDisjointClassesIRI = new RDFResource();
                RDFCollection disjointClassesCollection = new RDFCollection(RDFModelEnums.RDFItemTypes.Resource);
                foreach (OWLClassExpression clsExpression in ClassExpressions)
                {
                    RDFResource clsExpressionIRI = clsExpression.GetIRI();
                    disjointClassesCollection.AddItem(clsExpressionIRI);
                    graph = graph.UnionWith(clsExpression.ToRDFGraph(clsExpressionIRI));
                }
                graph.AddCollection(disjointClassesCollection);
                graph.AddTriple(new RDFTriple(allDisjointClassesIRI, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ALL_DISJOINT_CLASSES));
                graph.AddTriple(new RDFTriple(allDisjointClassesIRI, RDFVocabulary.OWL.MEMBERS, disjointClassesCollection.ReificationSubject));

                //Annotations
                foreach (OWLAnnotation annotation in Annotations)
                    graph = graph.UnionWith(annotation.ToRDFGraphInternal(allDisjointClassesIRI));
            }

            return graph;
        }
        #endregion
    }
}