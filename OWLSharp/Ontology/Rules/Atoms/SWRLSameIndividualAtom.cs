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
using System.Linq;
using System.Xml.Serialization;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// SWRLSameIndividualAtom is an atom that asserts or tests the identity between two individual arguments,
    /// expressing that they refer to the same individual in the ontology.
    /// For example, sameAs(?x, ?y) in a rule body checks whether variables ?x and ?y are bound to the same individual,
    /// while in the head it would entail that two individuals are identical, allowing rules to reason about
    /// and enforce individual equality relationships.
    /// </summary>
    [XmlRoot("SameIndividualAtom")]
    public sealed class SWRLSameIndividualAtom : SWRLAtom
    {
        internal static readonly OWLExpression SameAs = new OWLExpression { ExpressionIRI = RDFVocabulary.OWL.SAME_AS };

        #region Ctors
        internal SWRLSameIndividualAtom() { }

        /// <summary>
        /// Builds a same indvidual atom with the given arguments
        /// </summary>
        /// <exception cref="SWRLException"></exception>
        public SWRLSameIndividualAtom(SWRLVariableArgument leftArgument, SWRLVariableArgument rightArgument)
            : base(SameAs, leftArgument, rightArgument)
        {
            #region Guards
            if (rightArgument == null)
                throw new SWRLException($"Cannot create atom because given '{nameof(rightArgument)}' parameter is null");
            #endregion
        }

        /// <summary>
        /// Builds a same indvidual atom with the given arguments
        /// </summary>
        /// <exception cref="SWRLException"></exception>
        public SWRLSameIndividualAtom(SWRLVariableArgument leftArgument, SWRLIndividualArgument rightArgument)
            : base(SameAs, leftArgument, rightArgument)
        {
            #region Guards
            if (rightArgument == null)
                throw new SWRLException($"Cannot create atom because given '{nameof(rightArgument)}' parameter is null");
            #endregion
        }
        #endregion

        #region Methods
        /// <summary>
        /// Evaluates the atom in the context of being part of a SWRL antecedent
        /// </summary>
        internal override RDFTable EvaluateOnAntecedent(OWLOntology ontology)
        {
            string leftArgumentString = LeftArgument.ToString();
            string rightArgumentString = RightArgument.ToString();

            //Initialize the structure of the atom result
            RDFTable atomResult = new RDFTable();
            atomResult.AddColumn(leftArgumentString);
            if (RightArgument is SWRLVariableArgument)
                atomResult.AddColumn(rightArgumentString);

            //In case the atom's right argument is an individual, directly enlist its same individuals
            if (RightArgument is SWRLIndividualArgument rightArgumentIndividual)
            {
                //Build the atom's right argument individual
                OWLIndividualExpression rightArgumentIdvExpr;
                if (rightArgumentIndividual.GetResource().IsBlank)
                    rightArgumentIdvExpr = new OWLAnonymousIndividual(rightArgumentIndividual.ToString().Substring(6));
                else
                    rightArgumentIdvExpr = rightArgumentIndividual.GetResource().ToEntity<OWLNamedIndividual>();

                //Calculate same individuals of the atom's right argument
                List<OWLIndividualExpression> sameIndividuals = ontology.GetSameIndividuals(rightArgumentIdvExpr);

                //Save them into the atom result
                Dictionary<string, string> atomResultBindings = new Dictionary<string, string>();
                foreach (OWLIndividualExpression sameIndividual in sameIndividuals)
                {
                    atomResultBindings.Add(leftArgumentString, sameIndividual.GetIRI().ToString());

                    atomResult.AddRow(atomResultBindings);

                    atomResultBindings.Clear();
                }
            }

            //In case the atom's right argument is a variable, iterate the individuals occurring in SameIndividual
            //axioms in order to enlist, foreach of them, their same individuals: only those can have any, declared or not
            else
            {
                List<OWLIndividualExpression> pivotIdvs = OWLExpressionHelper.RemoveDuplicates(
                    ontology.GetAssertionAxiomsOfType<OWLSameIndividual>().SelectMany(ax => ax.IndividualExpressions).ToList());

                //Every pivot asks for its same individuals: the equality classes are drawn once for all of them
                OWLAssertionAxiomHelper.IndividualsOfCache individualsOfCache = new OWLAssertionAxiomHelper.IndividualsOfCache();
                foreach (OWLIndividualExpression pivotIdv in pivotIdvs)
                {
                    //Calculate same individuals of the current, the pivot itself left out of its own class
                    RDFResource pivotIdvResource = pivotIdv.GetIRI();
                    List<OWLIndividualExpression> sameIndividuals = individualsOfCache.GetEqualityClass(ontology, pivotIdv)
                                                                                      .Where(sameIdv => !sameIdv.GetIRI().Equals(pivotIdvResource))
                                                                                      .ToList();

                    //Save them into the atom result
                    string pivotIdvIRI = pivotIdv.GetIRI().ToString();
                    Dictionary<string, string> atomResultBindings = new Dictionary<string, string>();
                    foreach (OWLIndividualExpression sameIndividual in sameIndividuals)
                    {
                        atomResultBindings.Add(leftArgumentString, pivotIdvIRI);
                        atomResultBindings.Add(rightArgumentString, sameIndividual.GetIRI().ToString());

                        atomResult.AddRow(atomResultBindings);

                        atomResultBindings.Clear();
                    }
                }
            }

            //Return the atom result
            return atomResult;
        }

        /// <summary>
        /// Evaluates the atom in the context of being part of a SWRL consequent
        /// </summary>
        internal override List<OWLInference> EvaluateOnConsequent(RDFTable antecedentResults, OWLOntology ontology)
        {
            List<OWLInference> inferences = new List<OWLInference>();
            string leftArgumentString = LeftArgument.ToString();
            string rightArgumentString = RightArgument.ToString();
            string sameAsAtomString = ToString();

            #region Guards
            //The antecedent results table MUST have a column corresponding to the atom's left argument
            if (!antecedentResults.HasColumn(leftArgumentString))
                return inferences;

            //The antecedent results table MUST have a column corresponding to the atom's right argument (if variable)
            if (RightArgument is SWRLVariableArgument && !antecedentResults.HasColumn(rightArgumentString))
                return inferences;
            #endregion

            //Iterate the antecedent results table to materialize the atom's reasoner evidences
            foreach (RDFTableRow currentRow in antecedentResults.Rows)
            {
                #region Guards
                //The current row MUST have a BOUND value in the column corresponding to the atom's left argument
                if (currentRow.IsUnbound(leftArgumentString))
                    continue;

                //The current row MUST have a BOUND value in the column corresponding to the atom's right argument (if variable)
                if (RightArgument is SWRLVariableArgument && currentRow.IsUnbound(rightArgumentString))
                    continue;
                #endregion

                //Parse the value of the column corresponding to the atom's left argument
                RDFPatternMember leftArgumentValue = RDFQueryUtilities.ParseRDFPatternMember(currentRow[leftArgumentString]);

                //Parse the value of the column corresponding to the atom's right argument
                RDFPatternMember rightArgumentValue = RightArgument is SWRLVariableArgument ? RDFQueryUtilities.ParseRDFPatternMember(currentRow[rightArgumentString])
                                                                                            : ((SWRLIndividualArgument)RightArgument).GetResource(); //Resource

                if (leftArgumentValue is RDFResource leftArgumentValueResource
                     && rightArgumentValue is RDFResource rightArgumentValueResource)
                {
                    //Build the inference individual (source)
                    OWLIndividualExpression leftArgIdvExpr;
                    if (leftArgumentValueResource.IsBlank)
                        leftArgIdvExpr = new OWLAnonymousIndividual(leftArgumentValueResource.ToString().Substring(6));
                    else
                        leftArgIdvExpr = leftArgumentValueResource.ToEntity<OWLNamedIndividual>();

                    //Build the inference individual (target)
                    OWLIndividualExpression rightArgIdvExpr;
                    if (rightArgumentValueResource.IsBlank)
                        rightArgIdvExpr = new OWLAnonymousIndividual(rightArgumentValueResource.ToString().Substring(6));
                    else
                        rightArgIdvExpr = rightArgumentValueResource.ToEntity<OWLNamedIndividual>();

                    //Create the inference
                    OWLSameIndividual inference = new OWLSameIndividual(new List<OWLIndividualExpression> { leftArgIdvExpr, rightArgIdvExpr }) { IsInference = true };
                    inference.GetXML();
                    inferences.Add(new OWLInference(sameAsAtomString, inference));
                }
            }

            return inferences;
        }

        /// <summary>
        /// Exports this SWRL atom to an equivalent RDFGraph object
        /// </summary>
        internal override RDFGraph ToRDFGraph(RDFCollection atomsList)
        {
            RDFGraph graph = new RDFGraph();

            RDFResource atomBN = new RDFResource();
            atomsList.AddItem(atomBN);

            graph.AddTriple(new RDFTriple(atomBN, RDFVocabulary.RDF.TYPE, RDFVocabulary.SWRL.SAME_INDIVIDUAL_ATOM));

            switch (LeftArgument)
            {
                case SWRLVariableArgument leftArgVar:
                {
                    RDFResource leftArgVarIRI = new RDFResource(leftArgVar.IRI);
                    graph.AddTriple(new RDFTriple(atomBN, RDFVocabulary.SWRL.ARGUMENT1, leftArgVarIRI));
                    graph.AddTriple(new RDFTriple(leftArgVarIRI, RDFVocabulary.RDF.TYPE, RDFVocabulary.SWRL.VARIABLE));
                    break;
                }
                case SWRLIndividualArgument leftArgIdv:
                    graph.AddTriple(new RDFTriple(atomBN, RDFVocabulary.SWRL.ARGUMENT1, leftArgIdv.GetResource()));
                    break;
                case SWRLLiteralArgument leftArgLit:
                    graph.AddTriple(new RDFTriple(atomBN, RDFVocabulary.SWRL.ARGUMENT1, leftArgLit.GetLiteral()));
                    break;
            }

            switch (RightArgument)
            {
                case SWRLVariableArgument rightArgVar:
                {
                    RDFResource rightArgVarIRI = new RDFResource(rightArgVar.IRI);
                    graph.AddTriple(new RDFTriple(atomBN, RDFVocabulary.SWRL.ARGUMENT2, rightArgVarIRI));
                    graph.AddTriple(new RDFTriple(rightArgVarIRI, RDFVocabulary.RDF.TYPE, RDFVocabulary.SWRL.VARIABLE));
                    break;
                }
                case SWRLIndividualArgument rightArgIdv:
                    graph.AddTriple(new RDFTriple(atomBN, RDFVocabulary.SWRL.ARGUMENT2, rightArgIdv.GetResource()));
                    break;
                case SWRLLiteralArgument rightArgLit:
                    graph.AddTriple(new RDFTriple(atomBN, RDFVocabulary.SWRL.ARGUMENT2, rightArgLit.GetLiteral()));
                    break;
            }

            return graph;
        }
        #endregion
    }
}