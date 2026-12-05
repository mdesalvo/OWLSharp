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

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RDFSharp.Model;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLAssertionAxiomHelper simplifies assertion axiom modeling and analysis with a set of facilities
    /// </summary>
    public static class OWLAssertionAxiomHelper
    {
        #region Methods
        /// <summary>
        /// Enlists the given type of assertion axiom from the A-BOX of the given ontology
        /// </summary>
        public static List<T> GetAssertionAxiomsOfType<T>(this OWLOntology ontology) where T : OWLAssertionAxiom
            => ontology?.AssertionAxioms.OfType<T>().ToList() ?? new List<T>();

        /// <summary>
        /// Checks if the given ontology has the given assertion axiom in its A-BOX
        /// </summary>
        public static bool CheckHasAssertionAxiom<T>(this OWLOntology ontology, T assertionAxiom) where T : OWLAssertionAxiom
            => GetAssertionAxiomsOfType<T>(ontology).Any(ax => string.Equals(ax.GetXML(), assertionAxiom?.GetXML()));

        /// <summary>
        /// Declares the given assertion axiom to the A-BOX of the given ontology
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static void DeclareAssertionAxiom<T>(this OWLOntology ontology, T assertionAxiom) where T : OWLAssertionAxiom
        {
            #region Guards
            if (assertionAxiom == null)
                throw new OWLException($"Cannot declare assertion axiom because given '{nameof(assertionAxiom)}' parameter is null");
            #endregion

            if (!CheckHasAssertionAxiom(ontology, assertionAxiom))
                ontology?.AssertionAxioms.Add(assertionAxiom);
        }

        /// <summary>
        /// Checks for the existence of an OWLSameIndividual axiom directly or indirectly relating the given individual expressions in the A-BOX of the given ontology
        /// </summary>
        public static bool CheckIsSameIndividual(this OWLOntology ontology, OWLIndividualExpression leftIdvExpr, OWLIndividualExpression rightIdvExpr)
            => ontology != null && leftIdvExpr != null && rightIdvExpr != null && GetSameIndividuals(ontology, leftIdvExpr).Any(iex => iex.GetIRI().Equals(rightIdvExpr.GetIRI()));

        /// <summary>
        /// Enlists the individual expressions which are directly or indirectly related as same to the given individual expression in the A-BOX of the given ontology
        /// </summary>
        public static List<OWLIndividualExpression> GetSameIndividuals(this OWLOntology ontology, OWLIndividualExpression idvExpr)
        {
            #region Utilities
            //Facility for recursive traversal of the OWLSameIndividual releations
            List<OWLIndividualExpression> FindSameIndividuals(RDFResource idvExprIRI, List<OWLSameIndividual> axioms, HashSet<long> visitContext)
            {
                List<OWLIndividualExpression> foundSameIndividuals = new List<OWLIndividualExpression>();

                #region VisitContext
                if (!visitContext.Add(idvExprIRI.PatternMemberID))
                    return foundSameIndividuals;
                #endregion

                #region Discovery
                foreach (OWLSameIndividual axiom in axioms.Where(ax => ax.IndividualExpressions.Any(iex => iex.GetIRI().Equals(idvExprIRI))))
                    foundSameIndividuals.AddRange(axiom.IndividualExpressions);

                //SameIndividual(I1,I2) ^ SameIndividual(I2,I3) -> SameIndividual(I1,I3)
                foreach (OWLIndividualExpression sameIndividual in foundSameIndividuals.ToList())
                    foundSameIndividuals.AddRange(FindSameIndividuals(sameIndividual.GetIRI(), axioms, visitContext));
                #endregion

                foundSameIndividuals.RemoveAll(res => res.GetIRI().Equals(idvExprIRI));
                return OWLExpressionHelper.RemoveDuplicates(foundSameIndividuals);
            }
            #endregion

            List<OWLIndividualExpression> sameIndividuals = new List<OWLIndividualExpression>();
            if (ontology != null && idvExpr != null)
                sameIndividuals.AddRange(FindSameIndividuals(idvExpr.GetIRI(), GetAssertionAxiomsOfType<OWLSameIndividual>(ontology), new HashSet<long>()));
            return sameIndividuals;
        }

        /// <summary>
        /// Checks for the existence of an OWLDifferentIndividuals axiom directly or indirectly relating the given individual expressions in the A-BOX of the given ontology
        /// </summary>
        public static bool CheckAreDifferentIndividuals(this OWLOntology ontology, OWLIndividualExpression leftIdvExpr, OWLIndividualExpression rightIdvExpr)
            => ontology != null && leftIdvExpr != null && rightIdvExpr != null && GetDifferentIndividuals(ontology, leftIdvExpr).Any(iex => iex.GetIRI().Equals(rightIdvExpr.GetIRI()));

        /// <summary>
        /// Enlists the individual expressions which are directly or indirectly related as different to the given individual expression in the A-BOX of the given ontology
        /// </summary>
        public static List<OWLIndividualExpression> GetDifferentIndividuals(this OWLOntology ontology, OWLIndividualExpression idvExpr)
        {
            List<OWLIndividualExpression> differentIndividuals = new List<OWLIndividualExpression>();

            if (ontology != null && idvExpr != null)
            {
                //We can only enlist explicitly declared different individuals: no other kind
                //of reasoning is possible, since this relation is technically a constraint.
                RDFResource idvExprIRI = idvExpr.GetIRI();
                foreach (OWLDifferentIndividuals axiom in GetAssertionAxiomsOfType<OWLDifferentIndividuals>(ontology).Where(ax => ax.IndividualExpressions.Any(iex => iex.GetIRI().Equals(idvExprIRI))))
                    differentIndividuals.AddRange(axiom.IndividualExpressions);
                differentIndividuals.RemoveAll(res => res.GetIRI().Equals(idvExprIRI));
            }

            return OWLExpressionHelper.RemoveDuplicates(differentIndividuals);
        }

        /// <summary>
        /// Checks for the existence of an OWLClassAssertion axiom directly or indirectly assigning the given individual expression to the given class expression in the A-BOX of the given ontology
        /// </summary>
        public static bool CheckIsIndividualOf(this OWLOntology ontology, OWLClassExpression clsExpr, OWLIndividualExpression idvExpr, bool enableSameAsEntailment=true)
            => ontology != null && clsExpr != null && idvExpr != null && GetIndividualsOf(ontology, clsExpr, enableSameAsEntailment).Any(iex => iex.GetIRI().Equals(idvExpr.GetIRI()));

        /// <summary>
        /// Enlists the individual expressions which are directly or indirectly assigned to the given class expression in the A-BOX of the given ontology
        /// </summary>
        public static List<OWLIndividualExpression> GetIndividualsOf(this OWLOntology ontology, OWLClassExpression clsExpr, bool enableSameAsEntailment=true)
            => GetIndividualsOf(ontology, clsExpr, GetAssertionAxiomsOfType<OWLClassAssertion>(ontology), enableSameAsEntailment);
        internal static List<OWLIndividualExpression> GetIndividualsOf(this OWLOntology ontology, OWLClassExpression clsExpr, List<OWLClassAssertion> clsAsns, bool enableSameAsEntailment=true)
        {
            List<OWLObjectPropertyAssertion> objectPropertyAssertions = GetAssertionAxiomsOfType<OWLObjectPropertyAssertion>(ontology);
            List<OWLDataPropertyAssertion> dataPropertyAssertions = GetAssertionAxiomsOfType<OWLDataPropertyAssertion>(ontology);

            #region Utilities
            List<OWLIndividualExpression> FindIndividualsOf(OWLClassExpression visitingClsExpr, Dictionary<long, List<OWLIndividualExpression>> visitContext)
            {
                RDFResource visitingClsExprIRI = visitingClsExpr.GetIRI();

                #region VisitContext
                if (visitContext.TryGetValue(visitingClsExprIRI.PatternMemberID, out List<OWLIndividualExpression> visitingClsExprIndividuals))
                    return visitingClsExprIndividuals;
                List<OWLIndividualExpression> foundVisitingClsExprIndividuals = new List<OWLIndividualExpression>();
                visitContext.Add(visitingClsExprIRI.PatternMemberID, foundVisitingClsExprIndividuals);
                #endregion

                #region Discovery
                foundVisitingClsExprIndividuals.AddRange(clsAsns.Where(ax => ax.ClassExpression.GetIRI().Equals(visitingClsExprIRI))
                                                                .Select(ax => ax.IndividualExpression));

                //ClassAssertion(C1,I) ^ SubClassOf(C1,C2) -> ClassAssertion(C2,I)
                //A named subclass is answered by the class assertions made on it. An anonymous subclass (a general class inclusion such as
                //an intersection on the left of SubClassOf) is evaluated by its own kind: OWL 2 Direct Semantics 2.3.1 (Table 5) satisfies
                //SubClassOf(CE1 CE2) when the extension of CE1 is contained in that of CE2, as OWL 2 RL rules cls-int1 and cax-sco
                //(Profiles 4.3, Tables 6 and 7) derive the members of CE1 and then those of CE2.
                foreach (OWLClassExpression subClsExpr in ontology.GetSubClassesOf(visitingClsExpr))
                {
                    //The anonymous subclass is visited like any other expression, which also includes the class assertions made on it
                    if (!subClsExpr.IsClass)
                    {
                        foundVisitingClsExprIndividuals.AddRange(FindIndividualsOf(subClsExpr, visitContext));
                        continue;
                    }

                    //The named subclass contributes the individuals asserted to it
                    RDFResource subClsExprIRI = subClsExpr.GetIRI();
                    foundVisitingClsExprIndividuals.AddRange(clsAsns.Where(ax => ax.ClassExpression.GetIRI().Equals(subClsExprIRI))
                                                                    .Select(ax => ax.IndividualExpression));
                }

                //An anonymous expression (an operand of an intersection or union, a restriction asked directly) is evaluated by its own kind
                //before its equivalent classes: OWL 2 Direct Semantics 2.2.3 (Table 4) interprets intersections and unions from the extensions
                //of their operands, whatever their kind. A named class is left out, since the class assertions on it and on its subclasses answer for it.
                IEnumerable<OWLClassExpression> equivClsExprs = visitingClsExpr.IsClass
                    ? ontology.GetEquivalentClasses(visitingClsExpr)
                    : new[] { visitingClsExpr }.Concat(ontology.GetEquivalentClasses(visitingClsExpr));

                //ClassAssertion(C1,I) ^ EquivalentClasses(C1,C2) -> ClassAssertion(C2,I)
                foreach (OWLClassExpression equivClsExpr in equivClsExprs)
                {
                    RDFResource equivClsExprIRI = equivClsExpr.GetIRI();

                    #region Class
                    if (equivClsExpr.IsClass)
                    {
                        foundVisitingClsExprIndividuals.AddRange(FindIndividualsOf(equivClsExpr, visitContext));
                        continue;
                    }
                    #endregion

                    #region Enumerate
                    if (equivClsExpr.IsEnumerate)
                    {
                        foundVisitingClsExprIndividuals.AddRange(((OWLObjectOneOf)equivClsExpr).IndividualExpressions);
                        continue;
                    }
                    #endregion

                    #region Composite
                    if (equivClsExpr.IsComposite)
                    {
                        switch (equivClsExpr)
                        {
                            case OWLObjectUnionOf objUnionOf:
                            {
                                foreach (OWLClassExpression objUnionOfElement in objUnionOf.ClassExpressions)
                                    foundVisitingClsExprIndividuals.AddRange(FindIndividualsOf(objUnionOfElement, visitContext));
                                break;
                            }
                            case OWLObjectIntersectionOf objIntersectionOf:
                            {
                                //The members of the intersection are computed apart from the individuals collected so far: an individual asserted to the
                                //visiting class or member of its subclasses stays a member whatever the equivalent definitions (Direct Semantics 2.3.6 Table 10
                                //for ClassAssertion and 2.3.1 Table 5 for EquivalentClasses), so the intersection can only add to them.
                                List<OWLIndividualExpression> objIntersectionOfIdvExprs = new List<OWLIndividualExpression>();
                                bool isFirstIntersectionElement = true;
                                foreach (OWLClassExpression objIntersectionOfElement in objIntersectionOf.ClassExpressions)
                                {
                                    List<OWLIndividualExpression> objIntersectionOfElementIdvExprs = FindIndividualsOf(objIntersectionOfElement, visitContext);
                                    if (isFirstIntersectionElement)
                                    {
                                        isFirstIntersectionElement = false;
                                        objIntersectionOfIdvExprs.AddRange(objIntersectionOfElementIdvExprs);
                                    }
                                    else
                                    {
                                        objIntersectionOfIdvExprs.RemoveAll(iex => !objIntersectionOfElementIdvExprs.Any(objIntOfElmIdv => objIntOfElmIdv.GetIRI().Equals(iex.GetIRI())));
                                    }
                                }
                                foundVisitingClsExprIndividuals.AddRange(objIntersectionOfIdvExprs);

                                break;
                            }
                        }

                        continue;
                    }
                    #endregion

                    #region ObjectRestriction
                    if (equivClsExpr.IsObjectRestriction)
                    {
                        foundVisitingClsExprIndividuals.AddRange(clsAsns.Where(ax => ax.ClassExpression.GetIRI().Equals(equivClsExprIRI))
                                                                        .Select(ax => ax.IndividualExpression));

                        //Object[Exact|Max]Cardinality and ObjectAllValuesFrom can only be answered with their assigned individuals (OWA)
                        if (equivClsExpr is OWLObjectExactCardinality || equivClsExpr is OWLObjectMaxCardinality || equivClsExpr is OWLObjectAllValuesFrom)
                            continue;

                        #region ObjectHasValue/ObjectHasSelf/ObjectMinCardinality/ObjectSomeValuesFrom
                        switch (equivClsExpr)
                        {
                            case OWLObjectHasValue objHasValue:
                            {
                                RDFResource objHasValueIdvExprIRI = objHasValue.IndividualExpression.GetIRI();

                                //Compute same individuals of OHV restriction value
                                List<OWLIndividualExpression> sameIndividuals = ontology.GetSameIndividuals(objHasValue.IndividualExpression);

                                //Compute object property assertions in scope of OHV restriction
                                bool shouldSwitchObjPropIdvs = objHasValue.ObjectPropertyExpression is OWLObjectInverseOf;

                                //Compute individuals satisfying OHV restriction
                                foreach (OWLObjectPropertyAssertion inScopeObjPropAssertion in SelectObjectAssertionsByOPEX(objectPropertyAssertions, objHasValue.ObjectPropertyExpression))
                                {
                                    OWLIndividualExpression inScopeObjPropAsnSourceIdvExpr = inScopeObjPropAssertion.SourceIndividualExpression;
                                    OWLIndividualExpression inScopeObjPropAsnTargetIdvExpr = inScopeObjPropAssertion.TargetIndividualExpression;
                                    if (inScopeObjPropAssertion.ObjectPropertyExpression is OWLObjectInverseOf)
                                    {
                                        inScopeObjPropAsnSourceIdvExpr = inScopeObjPropAssertion.TargetIndividualExpression;
                                        inScopeObjPropAsnTargetIdvExpr = inScopeObjPropAssertion.SourceIndividualExpression;
                                    }

                                    if (shouldSwitchObjPropIdvs)
                                    {
                                        if (inScopeObjPropAsnSourceIdvExpr.GetIRI().Equals(objHasValueIdvExprIRI) || sameIndividuals.Any(idv => idv.GetIRI().Equals(inScopeObjPropAsnSourceIdvExpr.GetIRI())))
                                            foundVisitingClsExprIndividuals.Add(inScopeObjPropAsnTargetIdvExpr);
                                    }
                                    else
                                    {
                                        if (inScopeObjPropAsnTargetIdvExpr.GetIRI().Equals(objHasValueIdvExprIRI) || sameIndividuals.Any(idv => idv.GetIRI().Equals(inScopeObjPropAsnTargetIdvExpr.GetIRI())))
                                            foundVisitingClsExprIndividuals.Add(inScopeObjPropAsnSourceIdvExpr);
                                    }
                                }
                                continue;
                            }
                            case OWLObjectHasSelf objHasSelf:
                            {
                                //Compute object property assertions in scope of OHS restriction


                                //Compute individuals satisfying OHS restriction
                                foreach (OWLObjectPropertyAssertion inScopeObjPropAssertion in SelectObjectAssertionsByOPEX(objectPropertyAssertions, objHasSelf.ObjectPropertyExpression))
                                {
                                    if (inScopeObjPropAssertion.SourceIndividualExpression.GetIRI().Equals(inScopeObjPropAssertion.TargetIndividualExpression.GetIRI()))
                                        foundVisitingClsExprIndividuals.Add(inScopeObjPropAssertion.SourceIndividualExpression);
                                }
                                continue;
                            }
                            case OWLObjectMinCardinality _:
                            case OWLObjectSomeValuesFrom _:
                            {
                                //ObjectSomeValuesFrom is an OWL-DL syntactic shortcut for qualified ObjectMinCardinality(1)
                                //so we threat them the same way, fetching restricted object property and qualified class
                                OWLObjectPropertyExpression onPropExpr =
                                    (equivClsExpr as OWLObjectMinCardinality)?.ObjectPropertyExpression ??
                                    (equivClsExpr as OWLObjectSomeValuesFrom)?.ObjectPropertyExpression;
                                OWLClassExpression onClassExpr =
                                    (equivClsExpr as OWLObjectMinCardinality)?.ClassExpression ??
                                    (equivClsExpr as OWLObjectSomeValuesFrom)?.ClassExpression;
                                int objMinCardValue = 1;
                                if (equivClsExpr is OWLObjectMinCardinality objMNC && !int.TryParse(objMNC.Cardinality, NumberStyles.Integer, CultureInfo.InvariantCulture, out objMinCardValue))
                                    throw new OWLException($"Cannot get individuals of class expression {clsExpr.GetIRI()} because it is equivalent to an ObjectMinCardinality class expression specifying an invalid Cardinality value!");

                                //Compute object property assertions in scope of OMNC/OSVF restriction
                                bool shouldSwitchObjPropIdvs = onPropExpr is OWLObjectInverseOf;
                                List<OWLObjectPropertyAssertion> inScopeObjPropAssertions = SelectObjectAssertionsByOPEX(objectPropertyAssertions, onPropExpr);

                                //Compute qualified individuals eventually in scope of OMNC/OSVF restriction: the filler is visited within the same
                                //visit context, so that a class defined through a restriction on itself stops at the cycle (#140)
                                bool isQualified = onClassExpr != null;
                                List<OWLIndividualExpression> qualifiedIdvExprs = new List<OWLIndividualExpression>();
                                if (isQualified)
                                {
                                    qualifiedIdvExprs.AddRange(FindIndividualsOf(onClassExpr, visitContext));

                                    //A filler member is also known by the individuals declared the same as it
                                    foreach (OWLIndividualExpression qualifiedIdvExpr in qualifiedIdvExprs.ToList())
                                        qualifiedIdvExprs.AddRange(ontology.GetSameIndividuals(qualifiedIdvExpr));
                                }

                                //Compute individuals participating to OMNC/OSVF restriction
                                var occurrenceRegistry = new Dictionary<long, (OWLIndividualExpression, long)>();
                                foreach (OWLObjectPropertyAssertion inScopeObjPropAssertion in inScopeObjPropAssertions)
                                {
                                    OWLIndividualExpression inScopeObjPropAsnSourceIdvExpr = inScopeObjPropAssertion.SourceIndividualExpression;
                                    OWLIndividualExpression inScopeObjPropAsnTargetIdvExpr = inScopeObjPropAssertion.TargetIndividualExpression;
                                    if (inScopeObjPropAssertion.ObjectPropertyExpression is OWLObjectInverseOf)
                                    {
                                        inScopeObjPropAsnSourceIdvExpr = inScopeObjPropAssertion.TargetIndividualExpression;
                                        inScopeObjPropAsnTargetIdvExpr = inScopeObjPropAssertion.SourceIndividualExpression;
                                    }
                                    if (shouldSwitchObjPropIdvs)
                                        (inScopeObjPropAsnTargetIdvExpr, inScopeObjPropAsnSourceIdvExpr) = (inScopeObjPropAsnSourceIdvExpr, inScopeObjPropAsnTargetIdvExpr);

                                    //Initialize individual counter
                                    RDFResource inScopeObjPropAsnSourceIdvExprIRI = inScopeObjPropAsnSourceIdvExpr.GetIRI();
                                    if (!occurrenceRegistry.ContainsKey(inScopeObjPropAsnSourceIdvExprIRI.PatternMemberID))
                                        occurrenceRegistry.Add(inScopeObjPropAsnSourceIdvExprIRI.PatternMemberID, (inScopeObjPropAsnSourceIdvExpr, 0));
                                    long occurrencyCounter = occurrenceRegistry[inScopeObjPropAsnSourceIdvExprIRI.PatternMemberID].Item2;

                                    //Collect occurrence of individual
                                    if (!isQualified  || qualifiedIdvExprs.Any(qiex => qiex.GetIRI().Equals(inScopeObjPropAsnTargetIdvExpr.GetIRI())))
                                        occurrenceRegistry[inScopeObjPropAsnSourceIdvExprIRI.PatternMemberID] = (inScopeObjPropAsnSourceIdvExpr, occurrencyCounter + 1);
                                }

                                //Filter individuals satisfying OMNC/OSVF restriction
                                var occurrenceRegistryEnumerator = occurrenceRegistry.Values.GetEnumerator();
                                while (occurrenceRegistryEnumerator.MoveNext())
                                {
                                    if (occurrenceRegistryEnumerator.Current.Item2 >= objMinCardValue)
                                        foundVisitingClsExprIndividuals.Add(occurrenceRegistryEnumerator.Current.Item1);
                                }
                                continue;
                            }
                        }
                        #endregion
                    }
                    #endregion

                    #region DataRestriction
                    if (equivClsExpr.IsDataRestriction)
                    {
                        foundVisitingClsExprIndividuals.AddRange(clsAsns.Where(ax => ax.ClassExpression.GetIRI().Equals(equivClsExprIRI))
                                                                        .Select(ax => ax.IndividualExpression));

                        //Data[Exact|Max]Cardinality and DataAllValuesFrom can only be answered with their assigned individuals (OWA)
                        if (equivClsExpr is OWLDataExactCardinality || equivClsExpr is OWLDataMaxCardinality || equivClsExpr is OWLDataAllValuesFrom)
                            continue;

                        #region DataHasValue/DataMinCardinality/DataSomeValuesFrom
                        switch (equivClsExpr)
                        {
                            case OWLDataHasValue dtHasValue:
                            {
                                RDFLiteral dtHasValueLiteral = dtHasValue.Literal.GetLiteral();

                                //Compute object property assertions in scope of OHV restriction


                                //Compute individuals satisfying OHV restriction
                                foreach (OWLDataPropertyAssertion inScopeDtPropAssertion in SelectDataAssertionsByDPEX(dataPropertyAssertions, dtHasValue.DataProperty))
                                {
                                    if (inScopeDtPropAssertion.Literal.GetLiteral().Equals(dtHasValueLiteral))
                                        foundVisitingClsExprIndividuals.Add(inScopeDtPropAssertion.IndividualExpression);
                                }
                                continue;
                            }
                            case OWLDataMinCardinality _:
                            case OWLDataSomeValuesFrom _:
                            {
                                //DataSomeValuesFrom is an OWL-DL syntactic shortcut for qualified DataMinCardinality(1)
                                //so we threat them the same way, fetching restricted data property and qualified datarange
                                List<OWLDataProperty> onProps = new List<OWLDataProperty>();
                                switch (equivClsExpr)
                                {
                                    case OWLDataMinCardinality dtMinCard:
                                        onProps.Add(dtMinCard.DataProperty);
                                        break;
                                    case OWLDataSomeValuesFrom dtSVF:
                                        onProps.Add(dtSVF.DataProperty);
                                        break;
                                }
                                OWLDataRangeExpression onDataRangeExpr =
                                    (equivClsExpr as OWLDataMinCardinality)?.DataRangeExpression ??
                                    (equivClsExpr as OWLDataSomeValuesFrom)?.DataRangeExpression;
                                int dtMinCardValue = 1;
                                if (equivClsExpr is OWLDataMinCardinality dtMNC && !int.TryParse(dtMNC.Cardinality, NumberStyles.Integer, CultureInfo.InvariantCulture, out dtMinCardValue))
                                    throw new OWLException($"Cannot get individuals of class expression {clsExpr.GetIRI()} because it is equivalent to a DataMinCardinality class expression specifying an invalid Cardinality value!");

                                //Compute data property assertions in scope of DMNC/DSVF restriction
                                bool isQualified = onDataRangeExpr != null;
                                List<OWLDataPropertyAssertion> inScopeDtPropAssertions = new List<OWLDataPropertyAssertion>();
                                foreach (OWLDataProperty onProp in onProps)
                                    inScopeDtPropAssertions.AddRange(SelectDataAssertionsByDPEX(dataPropertyAssertions, onProp));

                                //Compute individuals participating to DMNC/DSVF restriction
                                var occurrenceRegistry = new Dictionary<long, (OWLIndividualExpression, long)>();
                                foreach (OWLDataPropertyAssertion inScopeDtPropAssertion in inScopeDtPropAssertions)
                                {
                                    //Initialize individual counter
                                    RDFResource inScopeDtPropAsnIdvExprIRI = inScopeDtPropAssertion.IndividualExpression.GetIRI();
                                    if (!occurrenceRegistry.ContainsKey(inScopeDtPropAsnIdvExprIRI.PatternMemberID))
                                        occurrenceRegistry.Add(inScopeDtPropAsnIdvExprIRI.PatternMemberID, (inScopeDtPropAssertion.IndividualExpression, 0));
                                    long occurrencyCounter = occurrenceRegistry[inScopeDtPropAsnIdvExprIRI.PatternMemberID].Item2;

                                    //Collect occurrence of individual
                                    if (!isQualified || CheckIsLiteralOf(ontology, onDataRangeExpr, inScopeDtPropAssertion.Literal))
                                        occurrenceRegistry[inScopeDtPropAsnIdvExprIRI.PatternMemberID] = (inScopeDtPropAssertion.IndividualExpression, occurrencyCounter + 1);
                                }

                                //Filter individuals satisfying DMNC/DSVF restriction
                                var occurrenceRegistryEnumerator = occurrenceRegistry.Values.GetEnumerator();
                                while (occurrenceRegistryEnumerator.MoveNext())
                                {
                                    if (occurrenceRegistryEnumerator.Current.Item2 >= dtMinCardValue)
                                        foundVisitingClsExprIndividuals.Add(occurrenceRegistryEnumerator.Current.Item1);
                                }
                                continue;
                            }
                        }
                        #endregion
                    }
                    #endregion
                }
                #endregion

                //The visit context only stops cycles, which live on the current path of the visit: once this
                //expression is answered it is released, so another branch of the same query (an operand shared by two intersections) can visit it again.
                visitContext.Remove(visitingClsExprIRI.PatternMemberID);

                return foundVisitingClsExprIndividuals;
            }
            #endregion

            List<OWLIndividualExpression> classIndividuals = new List<OWLIndividualExpression>();
            if (ontology != null && clsExpr != null)
            {
                classIndividuals.AddRange(FindIndividualsOf(clsExpr, new Dictionary<long, List<OWLIndividualExpression>>()));

                if (enableSameAsEntailment)
                {
                    //ClassAssertion(C,I1) ^ SameIndividual(I1,I2) -> ClassAssertion(C,I2)
                    foreach (OWLIndividualExpression classIndividual in classIndividuals.ToList())
                        classIndividuals.AddRange(ontology.GetSameIndividuals(classIndividual));
                }
                return OWLExpressionHelper.RemoveDuplicates(classIndividuals);
            }
            return classIndividuals;
        }

        /// <summary>
        /// Checks for the existence of an OWLClassAssertion axiom directly or indirectly assigning the given individual expression to an OWLObjectComplementOf of the given class expression in the A-BOX of the given ontology
        /// </summary>
        public static bool CheckIsNegativeIndividualOf(this OWLOntology ontology, OWLClassExpression clsExpr, OWLIndividualExpression idvExpr)
            => CheckIsNegativeIndividualOf(ontology, clsExpr, idvExpr, GetAssertionAxiomsOfType<OWLClassAssertion>(ontology));
        internal static bool CheckIsNegativeIndividualOf(this OWLOntology ontology, OWLClassExpression clsExpr, OWLIndividualExpression idvExpr, List<OWLClassAssertion> clsAsnAxioms)
        {
            bool answer = false;

            if (ontology != null && clsExpr != null && idvExpr != null)
            {
                RDFResource idvExprIRI = idvExpr.GetIRI();
                RDFResource clsExprIRI = clsExpr.GetIRI();

                foreach (OWLClassAssertion idvExprClassAsn in clsAsnAxioms.Where(ax => ax.IndividualExpression.GetIRI().Equals(idvExprIRI)))
                {
                    //Direct
                    if (idvExprClassAsn.ClassExpression is OWLObjectComplementOf directObjComplOf
                         && directObjComplOf.ClassExpression.GetIRI().Equals(clsExprIRI))
                    {
                        answer = true;
                        break;
                    }

                    //Indirect
                    if (ontology.GetSuperClassesOf(idvExprClassAsn.ClassExpression)
                                .Union(ontology.GetEquivalentClasses(idvExprClassAsn.ClassExpression))
                                .Any(cex => cex is OWLObjectComplementOf indirectObjComplOf && indirectObjComplOf.ClassExpression.GetIRI().Equals(clsExprIRI)))
                    {
                        answer = true;
                        break;
                    }
                }
            }

            return answer;
        }

        /// <summary>
        /// Checks if the given literal belongs to the given OWLDataRange expression, resolving the datatypes defined by the OWLDatatypeDefinition axioms of the given ontology
        /// </summary>
        public static bool CheckIsLiteralOf(this OWLOntology ontology, OWLDataRangeExpression drExpr, OWLLiteral literal)
        {
            #region Utilities
            //The set holds the defined datatypes under resolution on the current path: meeting one again means a cyclic definition
            bool CheckIsLiteralOfDataRange(OWLDataRangeExpression currentDrExpr, HashSet<string> resolvingDatatypeIRIs)
            {
                if (ontology != null && currentDrExpr != null && literal != null)
                {
                    RDFLiteral rdfLiteral = literal.GetLiteral();
                    RDFResource drExprIRI = currentDrExpr.GetIRI();

                    #region Datatype
                    if (currentDrExpr.IsDatatype)
                    {
                        //Literals are instances of rdfs:Literal
                        if (drExprIRI.Equals(RDFVocabulary.RDFS.LITERAL))
                            return true;

                        //Plain literals are instances of rdf:langString when having language,
                        //are instances of rdf:dirLangString when having direction language,
                        //otherwise they are instances of rdf:PlainLiteral
                        if (drExprIRI.Equals(RDFVocabulary.RDF.LANG_STRING))
                            return rdfLiteral is RDFPlainLiteral rdfPlainLiteral && rdfPlainLiteral.HasLanguage();
                        if (drExprIRI.Equals(RDFVocabulary.RDF.DIR_LANG_STRING))
                            return rdfLiteral is RDFPlainLiteral rdfPlainLiteral && rdfPlainLiteral.HasDirection();
                        if (drExprIRI.Equals(RDFVocabulary.RDF.PLAIN_LITERAL))
                            return rdfLiteral is RDFPlainLiteral;

                        //Typed literals are instances of their explicit datatype
                        if (rdfLiteral is RDFTypedLiteral rdfTypedDatatypeLiteral
                             && string.Equals(rdfTypedDatatypeLiteral.Datatype.ToString(), drExprIRI.ToString()))
                            return true;

                        //A defined datatype has exactly the values of its definition (also plain ones):
                        //a datatype already under resolution on this path is a cyclic definition and has no values
                        List<OWLDatatypeDefinition> datatypeDefinitions = ontology.DatatypeDefinitionAxioms.Where(ax => ax.Datatype.GetIRI().Equals(drExprIRI)).ToList();
                        if (datatypeDefinitions.Count > 0 && resolvingDatatypeIRIs.Add(drExprIRI.ToString()))
                        {
                            bool belongsToDefinition = datatypeDefinitions.Any(ax => CheckIsLiteralOfDataRange(ax.DataRangeExpression, resolvingDatatypeIRIs));

                            //The datatype leaves the path so that a sibling branch reaching it again is not mistaken for a cycle
                            resolvingDatatypeIRIs.Remove(drExprIRI.ToString());
                            return belongsToDefinition;
                        }
                        return false;
                    }
                    #endregion

                    #region Enumerate
                    if (currentDrExpr.IsEnumerate)
                        return ((OWLDataOneOf)currentDrExpr).Literals.Any(lit => lit.GetLiteral().Equals(rdfLiteral));
                    #endregion

                    #region Composite
                    if (currentDrExpr.IsComposite)
                    {
                        switch (currentDrExpr)
                        {
                            case OWLDataUnionOf dtUnionOf:
                                return dtUnionOf.DataRangeExpressions.Any(drex => CheckIsLiteralOfDataRange(drex, resolvingDatatypeIRIs));
                            case OWLDataIntersectionOf dtIntersectionOf:
                                return dtIntersectionOf.DataRangeExpressions.All(drex => CheckIsLiteralOfDataRange(drex, resolvingDatatypeIRIs));
                            case OWLDataComplementOf dtComplementOf:
                                return !CheckIsLiteralOfDataRange(dtComplementOf.DataRangeExpression, resolvingDatatypeIRIs);
                        }
                    }
                    #endregion

                    #region DatatypeRestriction
                    if (currentDrExpr.IsDatatypeRestriction)
                    {
                        //No way to check a plain literal against a datarange expression
                        if (rdfLiteral is RDFPlainLiteral)
                            return false;

                        OWLDatatypeRestriction dtRestr = (OWLDatatypeRestriction)currentDrExpr;
                        RDFTypedLiteral rdfTypedLiteral = (RDFTypedLiteral)rdfLiteral;

                        //We must build the RDF datatype corresponding to the OWL datatype restriction
                        RDFDatatype drExprDatatype = new RDFDatatype(drExprIRI.URI, dtRestr.Datatype.GetIRI().ToString().GetEnumFromDatatype(), null);
                        foreach (OWLFacetRestriction dtRestrFacet in dtRestr.FacetRestrictions ?? Enumerable.Empty<OWLFacetRestriction>())
                        {
                            //Length facets are non-negative integers
                            if ((string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.LENGTH.ToString())
                                 || string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MIN_LENGTH.ToString())
                                 || string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MAX_LENGTH.ToString()))
                                   && dtRestrFacet.Literal.GetLiteral() is RDFTypedLiteral dtRestrFacetTypedLiteralLF
                                   && dtRestrFacetTypedLiteralLF.HasDecimalDatatype()
                                   && uint.TryParse(dtRestrFacetTypedLiteralLF.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint dtRestrFacetLengthValue))
                            {
                                if (string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.LENGTH.ToString()))
                                    drExprDatatype.Facets.Add(new RDFLengthFacet(dtRestrFacetLengthValue));
                                else if (string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MIN_LENGTH.ToString()))
                                    drExprDatatype.Facets.Add(new RDFMinLengthFacet(dtRestrFacetLengthValue));
                                else
                                    drExprDatatype.Facets.Add(new RDFMaxLengthFacet(dtRestrFacetLengthValue));
                                continue;
                            }

                            //Bound facets are signed numbers with an optional fractional part
                            if ((string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MIN_EXCLUSIVE.ToString())
                                 || string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MIN_INCLUSIVE.ToString())
                                 || string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MAX_EXCLUSIVE.ToString())
                                 || string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MAX_INCLUSIVE.ToString()))
                                   && dtRestrFacet.Literal.GetLiteral() is RDFTypedLiteral dtRestrFacetTypedLiteralBF
                                   && dtRestrFacetTypedLiteralBF.HasDecimalDatatype()
                                   && double.TryParse(dtRestrFacetTypedLiteralBF.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double dtRestrFacetBoundValue))
                            {
                                if (string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MIN_EXCLUSIVE.ToString()))
                                    drExprDatatype.Facets.Add(new RDFMinExclusiveFacet(dtRestrFacetBoundValue));
                                else if (string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MIN_INCLUSIVE.ToString()))
                                    drExprDatatype.Facets.Add(new RDFMinInclusiveFacet(dtRestrFacetBoundValue));
                                else if (string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MAX_EXCLUSIVE.ToString()))
                                    drExprDatatype.Facets.Add(new RDFMaxExclusiveFacet(dtRestrFacetBoundValue));
                                else
                                    drExprDatatype.Facets.Add(new RDFMaxInclusiveFacet(dtRestrFacetBoundValue));
                                continue;
                            }

                            //Pattern
                            if (string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.PATTERN.ToString())
                                 && dtRestrFacet.Literal.GetLiteral() is RDFTypedLiteral dtRestrFacetTypedLiteralPF
                                 && dtRestrFacetTypedLiteralPF.Datatype.URI.Equals(RDFVocabulary.XSD.STRING.URI))
                            {
                                drExprDatatype.Facets.Add(new RDFPatternFacet(dtRestrFacetTypedLiteralPF.Value));
                            }
                        }

                        //Then we try validate the given literal against the reconstructed RDF datatype
                        try
                        {
                            _ = new RDFTypedLiteral(rdfTypedLiteral.Value, drExprDatatype);
                            return true;
                        }
                        catch { /* NO-OP */ }
                    }
                    #endregion
                }
                return false;
            }
            #endregion

            return CheckIsLiteralOfDataRange(drExpr, new HashSet<string>(StringComparer.Ordinal));
        }
        #endregion

        #region Utilities
        /// <summary>
        /// Filters the given set of OWLObjectPropertyAssertion by searching those using the given object property expression
        /// </summary>
        internal static List<OWLObjectPropertyAssertion> SelectObjectAssertionsByOPEX(List<OWLObjectPropertyAssertion> objPropAsnAxioms, OWLObjectPropertyExpression objPropExpr)
        {
            RDFResource opexIRI = objPropExpr is OWLObjectInverseOf objPropExprInvOf ? objPropExprInvOf.ObjectProperty.GetIRI() : objPropExpr.GetIRI();
            return objPropAsnAxioms.Where(ax => (ax.ObjectPropertyExpression is OWLObjectInverseOf asnObjInvOf && asnObjInvOf.ObjectProperty.GetIRI().Equals(opexIRI))
                                                  || (ax.ObjectPropertyExpression is OWLObjectProperty asnObjProp && asnObjProp.GetIRI().Equals(opexIRI))).ToList();
        }

        /// <summary>
        /// Filters the given set of OWLDataPropertyAssertion by searching those using the given data property
        /// </summary>
        internal static List<OWLDataPropertyAssertion> SelectDataAssertionsByDPEX(List<OWLDataPropertyAssertion> dtPropAsnAxioms, OWLDataProperty dtProp)
            => dtPropAsnAxioms.Where(ax => ax.DataProperty.GetIRI().Equals(dtProp.GetIRI())).ToList();

        /// <summary>
        /// Filters the given set of OWLNegativeObjectPropertyAssertion by searching those using the given object property expression
        /// </summary>
        internal static List<OWLNegativeObjectPropertyAssertion> SelectNegativeObjectAssertionsByOPEX(List<OWLNegativeObjectPropertyAssertion> negObjPropAsnAxioms, OWLObjectPropertyExpression objPropExpr)
        {
            RDFResource opexIRI = objPropExpr is OWLObjectInverseOf objPropExprInvOf ? objPropExprInvOf.ObjectProperty.GetIRI() : objPropExpr.GetIRI();
            return negObjPropAsnAxioms.Where(ax => (ax.ObjectPropertyExpression is OWLObjectInverseOf asnObjInvOf && asnObjInvOf.ObjectProperty.GetIRI().Equals(opexIRI))
                                                       || (ax.ObjectPropertyExpression is OWLObjectProperty asnObjProp && asnObjProp.GetIRI().Equals(opexIRI))).ToList();
        }

        /// <summary>
        /// Filters the given set of OWLNegativeDataPropertyAssertion by searching those using the given data property
        /// </summary>
        internal static List<OWLNegativeDataPropertyAssertion> SelectNegativeDataAssertionsByDPEX(List<OWLNegativeDataPropertyAssertion> negDtPropAsnAxioms, OWLDataProperty dtProp)
            => negDtPropAsnAxioms.Where(ax => ax.DataProperty.GetIRI().Equals(dtProp.GetIRI())).ToList();

        /// <summary>
        /// Scans the OWLObjectPropertyAssertion axioms of the given ontology and "adjusts" the verse of ones using OWLObjectInverseOf semantic
        /// </summary>
        internal static List<OWLObjectPropertyAssertion> CalibrateObjectAssertions(OWLOntology ontology)
        {
            List<OWLObjectPropertyAssertion> objPropAsns = ontology.GetAssertionAxiomsOfType<OWLObjectPropertyAssertion>();
            foreach (OWLObjectPropertyAssertion objPropAsn in objPropAsns)
            {
                if (objPropAsn.ObjectPropertyExpression is OWLObjectInverseOf objInvOf)
                {
                    (objPropAsn.SourceIndividualExpression, objPropAsn.TargetIndividualExpression) = (objPropAsn.TargetIndividualExpression, objPropAsn.SourceIndividualExpression);
                    objPropAsn.ObjectPropertyExpression = objInvOf.ObjectProperty;
                }
            }
            return OWLAxiomHelper.RemoveDuplicates(objPropAsns);
        }

        /// <summary>
        /// Scans the OWLNegativeObjectPropertyAssertion axioms of the given ontology and "adjusts" the verse of ones using OWLObjectInverseOf semantic
        /// </summary>
        internal static List<OWLNegativeObjectPropertyAssertion> CalibrateNegativeObjectAssertions(OWLOntology ontology)
        {
            List<OWLNegativeObjectPropertyAssertion> negObjPropAsns = ontology.GetAssertionAxiomsOfType<OWLNegativeObjectPropertyAssertion>();
            foreach (OWLNegativeObjectPropertyAssertion negObjPropAsn in negObjPropAsns)
            {
                if (negObjPropAsn.ObjectPropertyExpression is OWLObjectInverseOf objInvOf)
                {
                    (negObjPropAsn.SourceIndividualExpression, negObjPropAsn.TargetIndividualExpression) = (negObjPropAsn.TargetIndividualExpression, negObjPropAsn.SourceIndividualExpression);
                    negObjPropAsn.ObjectPropertyExpression = objInvOf.ObjectProperty;
                }
            }
            return OWLAxiomHelper.RemoveDuplicates(negObjPropAsns);
        }
        #endregion
    }
}