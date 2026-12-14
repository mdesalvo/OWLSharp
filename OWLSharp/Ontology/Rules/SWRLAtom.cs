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

using OWLSharp.Reasoner;
using RDFSharp.Model;
using RDFSharp.Query;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using System.Xml.Serialization;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// SWRLAtom is the basic building block of rules, representing an atomic formula that can be either true or false
    /// for specific variable bindings or constant values. Atoms can take various forms including class assertions
    /// (checking if an individual belongs to a class), property assertions (relating individuals or individuals to data values),
    /// built-in predicates (performing comparisons or calculations), equality/inequality tests,
    /// or same/different individual assertions, providing the elementary conditions and conclusions that compose rule bodies and heads.
    /// </summary>
    [XmlInclude(typeof(SWRLAnnotationPropertyAtom))]
    [XmlInclude(typeof(SWRLClassAtom))]
    [XmlInclude(typeof(SWRLDataPropertyAtom))]
    [XmlInclude(typeof(SWRLDataRangeAtom))]
    [XmlInclude(typeof(SWRLDifferentIndividualsAtom))]
    [XmlInclude(typeof(SWRLObjectPropertyAtom))]
    [XmlInclude(typeof(SWRLSameIndividualAtom))]
    public abstract class SWRLAtom
    {
        #region Properties
        /// <summary>
        /// The OWL expression representing the predicate of the atom
        /// </summary>
        [XmlElement(typeof(OWLClass), ElementName="Class", Order=1)]
        [XmlElement(typeof(OWLObjectIntersectionOf), ElementName="ObjectIntersectionOf", Order=1)]
        [XmlElement(typeof(OWLObjectUnionOf), ElementName="ObjectUnionOf", Order=1)]
        [XmlElement(typeof(OWLObjectComplementOf), ElementName="ObjectComplementOf", Order=1)]
        [XmlElement(typeof(OWLObjectOneOf), ElementName="ObjectOneOf", Order=1)]
        [XmlElement(typeof(OWLObjectSomeValuesFrom), ElementName="ObjectSomeValuesFrom", Order=1)]
        [XmlElement(typeof(OWLObjectAllValuesFrom), ElementName="ObjectAllValuesFrom", Order=1)]
        [XmlElement(typeof(OWLObjectHasValue), ElementName="ObjectHasValue", Order=1)]
        [XmlElement(typeof(OWLObjectHasSelf), ElementName="ObjectHasSelf", Order=1)]
        [XmlElement(typeof(OWLObjectMinCardinality), ElementName="ObjectMinCardinality", Order=1)]
        [XmlElement(typeof(OWLObjectMaxCardinality), ElementName="ObjectMaxCardinality", Order=1)]
        [XmlElement(typeof(OWLObjectExactCardinality), ElementName="ObjectExactCardinality", Order=1)]
        [XmlElement(typeof(OWLDataSomeValuesFrom), ElementName="DataSomeValuesFrom", Order=1)]
        [XmlElement(typeof(OWLDataAllValuesFrom), ElementName="DataAllValuesFrom", Order=1)]
        [XmlElement(typeof(OWLDataHasValue), ElementName="DataHasValue", Order=1)]
        [XmlElement(typeof(OWLDataMinCardinality), ElementName="DataMinCardinality", Order=1)]
        [XmlElement(typeof(OWLDataMaxCardinality), ElementName="DataMaxCardinality", Order=1)]
        [XmlElement(typeof(OWLDataExactCardinality), ElementName="DataExactCardinality", Order=1)]
        [XmlElement(typeof(OWLDatatype), ElementName="Datatype", Order=1)]
        [XmlElement(typeof(OWLDataIntersectionOf), ElementName="DataIntersectionOf", Order=1)]
        [XmlElement(typeof(OWLDataUnionOf), ElementName="DataUnionOf", Order=1)]
        [XmlElement(typeof(OWLDataComplementOf), ElementName="DataComplementOf", Order=1)]
        [XmlElement(typeof(OWLDataOneOf), ElementName="DataOneOf", Order=1)]
        [XmlElement(typeof(OWLDatatypeRestriction), ElementName="DatatypeRestriction", Order=1)]
        [XmlElement(typeof(OWLAnnotationProperty), ElementName="AnnotationProperty", Order=1)]
        [XmlElement(typeof(OWLDataProperty), ElementName="DataProperty", Order=1)]
        [XmlElement(typeof(OWLObjectProperty), ElementName="ObjectProperty", Order=1)]
        [XmlElement(typeof(OWLExpression), Order=1)]
        public OWLExpression Predicate { get; set; }
        /// <summary>
        /// Indicates to the XML serializer if this atoms predicate should be serialized or not
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public bool ShouldSerializePredicate()
            //A SameIndividual or DifferentIndividuals atom read from OWL2/XML has no predicate. One built in code has only the owl:sameAs
            //or owl:differentFrom marker: neither is written, since the element name of the atom already says it
            => Predicate != null && Predicate.GetType() != typeof(OWLExpression);

        /// <summary>
        /// The left argument of the atom
        /// </summary>
        [XmlElement(typeof(SWRLIndividualArgument), ElementName="NamedIndividual", Order=2)]
        [XmlElement(typeof(SWRLLiteralArgument), ElementName="Literal", Order=2)]
        [XmlElement(typeof(SWRLVariableArgument), ElementName="Variable", Order=2)]
        public SWRLArgument LeftArgument { get; set; }

        /// <summary>
        /// The right argument of the atom (required in case of binary semantic)
        /// </summary>
        [XmlElement(typeof(SWRLIndividualArgument), ElementName="NamedIndividual", Order=3)]
        [XmlElement(typeof(SWRLLiteralArgument), ElementName="Literal", Order=3)]
        [XmlElement(typeof(SWRLVariableArgument), ElementName="Variable", Order=3)]
        public SWRLArgument RightArgument { get; set; }
        #endregion

        #region Ctors
        internal SWRLAtom() { }

        /// <summary>
        /// Builds an atom with the given predicate and arguments
        /// </summary>
        /// <exception cref="SWRLException"></exception>
        internal SWRLAtom(OWLExpression predicate, SWRLArgument leftArgument, SWRLArgument rightArgument)
        {
            Predicate = predicate ?? throw new SWRLException($"Cannot create atom because given '{nameof(predicate)}' parameter is null");
            LeftArgument = leftArgument ?? throw new SWRLException($"Cannot create atom because given '{nameof(leftArgument)}' parameter is null");
            RightArgument = rightArgument;
        }
        #endregion

        #region Interfaces
        /// <summary>
        /// Gets the string representation of the atom
        /// </summary>
        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();

            //Predicate
            sb.Append(Predicate.ToSWRLString());
            sb.Append('(');

            switch (LeftArgument)
            {
                //Left Argument
                case SWRLIndividualArgument leftArgumentIndividual:
                    sb.Append($"{leftArgumentIndividual.GetResource().URI.GetShortUri()}");
                    break;
                case SWRLLiteralArgument leftArgumentLiteral:
                    sb.Append($"{RDFQueryPrinter.PrintPatternMember(leftArgumentLiteral.GetLiteral(), RDFNamespaceRegister.Instance.Register)}");
                    break;
                case SWRLVariableArgument leftArgumentVariable:
                    sb.Append($"{RDFQueryPrinter.PrintPatternMember(leftArgumentVariable.GetVariable(), RDFNamespaceRegister.Instance.Register)}");
                    break;
            }

            //Right Argument
            if (RightArgument != null)
            {
                switch (RightArgument)
                {
                    case SWRLIndividualArgument rightArgumentIndividual:
                        sb.Append($",{rightArgumentIndividual.GetResource().URI.GetShortUri()}");
                        break;
                    case SWRLLiteralArgument rightArgumentLiteral:
                        sb.Append($",{RDFQueryPrinter.PrintPatternMember(rightArgumentLiteral.GetLiteral(), RDFNamespaceRegister.Instance.Register)}");
                        break;
                    case SWRLVariableArgument rightArgumentVariable:
                        sb.Append($",{RDFQueryPrinter.PrintPatternMember(rightArgumentVariable.GetVariable(), RDFNamespaceRegister.Instance.Register)}");
                        break;
                }
            }

            sb.Append(')');
            return sb.ToString();
        }
        #endregion

        #region Methods
        /// <summary>
        /// Evaluates the atom in the context of being part of a SWRL antecedent
        /// </summary>
        internal abstract RDFTable EvaluateOnAntecedent(OWLOntology ontology);

        /// <summary>
        /// Evaluates the atom in the context of being part of a SWRL consequent
        /// </summary>
        internal abstract List<OWLInference> EvaluateOnConsequent(RDFTable antecedentResults, OWLOntology ontology);

        /// <summary>
        /// Exports this SWRL atom to an equivalent RDFGraph object
        /// </summary>
        internal abstract RDFGraph ToRDFGraph(RDFCollection atomsList);
        #endregion
    }
}