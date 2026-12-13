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
    /// OWLNegativeObjectPropertyAssertion axiom explicitly states that a specific individual is NOT related to
    /// another individual through a given object property. For example, NegativeObjectPropertyAssertion(knows :John :Mary)
    /// asserts that :John does not know :Mary, allowing expression of negative knowledge about relationships and
    /// enabling reasoners to detect inconsistencies when other axioms would entail the negated relationship.
    /// </summary>
    [XmlRoot("NegativeObjectPropertyAssertion")]
    public sealed class OWLNegativeObjectPropertyAssertion : OWLAssertionAxiom
    {
        #region Properties
        /// <summary>
        /// Represents the object property expression used by this negative assertion (e.g: http://xmlns.com/foaf/0.1/knows)
        /// </summary>
        [XmlElement(typeof(OWLObjectProperty), ElementName="ObjectProperty", Order=2)]
        [XmlElement(typeof(OWLObjectInverseOf), ElementName="ObjectInverseOf", Order=2)]
        public OWLObjectPropertyExpression ObjectPropertyExpression { get; set; }

        /// <summary>
        /// Represents the individual owner of this negative assertion (e.g: http://example.org/John)
        /// </summary>
        [XmlElement(typeof(OWLNamedIndividual), ElementName="NamedIndividual", Order=3)]
        [XmlElement(typeof(OWLAnonymousIndividual), ElementName="AnonymousIndividual", Order=3)]
        public OWLIndividualExpression SourceIndividualExpression { get; set; }

        /// <summary>
        /// Represents the individual target of this negative assertion (e.g: http://example.org/Mary)
        /// </summary>
        [XmlElement(typeof(OWLNamedIndividual), ElementName="NamedIndividual", Order=4)]
        [XmlElement(typeof(OWLAnonymousIndividual), ElementName="AnonymousIndividual", Order=4)]
        public OWLIndividualExpression TargetIndividualExpression { get; set; }
        #endregion

        #region Ctors
        internal OWLNegativeObjectPropertyAssertion() { }

        /// <summary>
        /// Builds an OWLNegativeObjectPropertyAssertion with the given object property expression and given source/target individuals
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLNegativeObjectPropertyAssertion(OWLObjectPropertyExpression objectPropertyExpression, OWLIndividualExpression sourceIndividualExpression, OWLIndividualExpression targetIndividualExpression) : this()
        {
            ObjectPropertyExpression = objectPropertyExpression ?? throw new OWLException($"Cannot create OWLNegativeObjectPropertyAssertion because given '{nameof(objectPropertyExpression)}' parameter is null");
            SourceIndividualExpression = sourceIndividualExpression ?? throw new OWLException($"Cannot create OWLNegativeObjectPropertyAssertion because given '{nameof(sourceIndividualExpression)}' parameter is null");
            TargetIndividualExpression = targetIndividualExpression ?? throw new OWLException($"Cannot create OWLNegativeObjectPropertyAssertion because given '{nameof(targetIndividualExpression)}' parameter is null");
        }
        #endregion

        #region Methods
        /// <inheritdoc/>
        internal override void PushNestedExpressions(Stack<OWLExpression> nestedExpressions)
        {
            //A negative object property assertion holds its property and the two individuals it denies to relate
            nestedExpressions.Push(ObjectPropertyExpression);
            nestedExpressions.Push(SourceIndividualExpression);
            nestedExpressions.Push(TargetIndividualExpression);
        }

        /// <summary>
        /// Gets the contribution of this OWLNegativeObjectPropertyAssertion to the OWL2/Manchester rendering of the ontology
        /// (Manchester facts only admit named properties, so ObjectInverseOf assertions are normalized by swapping individuals)
        /// </summary>
        internal override OWLManchesterFrameItem ToManchesterFrameItem(OWLManchesterContext manchesterContext)
        {
            OWLObjectProperty objProp = ObjectPropertyExpression as OWLObjectProperty ?? ((OWLObjectInverseOf)ObjectPropertyExpression).ObjectProperty;
            OWLIndividualExpression sourceIdvExpr = ObjectPropertyExpression is OWLObjectInverseOf ? TargetIndividualExpression : SourceIndividualExpression;
            OWLIndividualExpression targetIdvExpr = ObjectPropertyExpression is OWLObjectInverseOf ? SourceIndividualExpression : TargetIndividualExpression;
            return new OWLManchesterFrameItem {
                FrameKind = OWLManchesterFrameKind.Individual,
                EntityName = sourceIdvExpr.ToManchesterString(manchesterContext),
                SectionKeyword = "Facts:",
                ItemText = $"{manchesterContext.RenderAxiomAnnotations(Annotations)}not {objProp.ToManchesterString(manchesterContext)} {targetIdvExpr.ToManchesterString(manchesterContext)}" };
        }

        /// <summary>
        /// Gets the OWL2/Functional-Style representation of this NegativeObjectPropertyAssertion axiom
        /// (unlike Manchester rendering, the Functional-Style grammar allows ObjectInverseOf directly as the
        /// property expression argument, so source/target individuals are emitted as-is, with no normalization)
        /// </summary>
        internal override string ToFunctionalString(OWLFunctionalContext functionalContext)
            => $"NegativeObjectPropertyAssertion( {functionalContext.RenderAxiomAnnotations(Annotations)}{ObjectPropertyExpression.ToFunctionalString(functionalContext)} {SourceIndividualExpression.ToFunctionalString(functionalContext)} {TargetIndividualExpression.ToFunctionalString(functionalContext)} )";

        /// <summary>
        /// Exports this OWLNegativeObjectPropertyAssertion to an equivalent RDFGraph object
        /// </summary>
        public override RDFGraph ToRDFGraph()
        {
            RDFGraph graph = new RDFGraph();

            RDFResource sidvExpressionIRI = SourceIndividualExpression.GetIRI();
            RDFResource tidvExpressionIRI = TargetIndividualExpression.GetIRI();
            RDFResource negativeObjectPropertyAssertionIRI = new RDFResource();

            //ObjectInverseOf
            if (ObjectPropertyExpression is OWLObjectInverseOf objectInverseOf)
            {
                RDFResource objectInverseOfIRI = objectInverseOf.ObjectProperty.GetIRI();
                graph.AddTriple(new RDFTriple(negativeObjectPropertyAssertionIRI, RDFVocabulary.OWL.SOURCE_INDIVIDUAL, tidvExpressionIRI));
                graph.AddTriple(new RDFTriple(negativeObjectPropertyAssertionIRI, RDFVocabulary.OWL.ASSERTION_PROPERTY, objectInverseOfIRI));
                graph.AddTriple(new RDFTriple(negativeObjectPropertyAssertionIRI, RDFVocabulary.OWL.TARGET_INDIVIDUAL, sidvExpressionIRI));
                graph = graph.UnionWith(objectInverseOf.ObjectProperty.ToRDFGraph())
                             .UnionWith(SourceIndividualExpression.ToRDFGraph(sidvExpressionIRI))
                             .UnionWith(TargetIndividualExpression.ToRDFGraph(tidvExpressionIRI));
            }

            //ObjectProperty
            else
            {
                RDFResource objPropExpressionIRI = ObjectPropertyExpression.GetIRI();
                graph.AddTriple(new RDFTriple(negativeObjectPropertyAssertionIRI, RDFVocabulary.OWL.SOURCE_INDIVIDUAL, sidvExpressionIRI));
                graph.AddTriple(new RDFTriple(negativeObjectPropertyAssertionIRI, RDFVocabulary.OWL.ASSERTION_PROPERTY, objPropExpressionIRI));
                graph.AddTriple(new RDFTriple(negativeObjectPropertyAssertionIRI, RDFVocabulary.OWL.TARGET_INDIVIDUAL, tidvExpressionIRI));
                graph = graph.UnionWith(ObjectPropertyExpression.ToRDFGraph(objPropExpressionIRI))
                             .UnionWith(SourceIndividualExpression.ToRDFGraph(sidvExpressionIRI))
                             .UnionWith(TargetIndividualExpression.ToRDFGraph(tidvExpressionIRI));
            }

            //Axiom Triple
            RDFTriple axiomTriple = new RDFTriple(negativeObjectPropertyAssertionIRI, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.NEGATIVE_PROPERTY_ASSERTION);
            graph.AddTriple(axiomTriple);

            //Annotations
            foreach (OWLAnnotation annotation in Annotations)
                graph = graph.UnionWith(annotation.ToRDFGraphInternal(negativeObjectPropertyAssertionIRI));

            return graph;
        }
        #endregion
    }
}