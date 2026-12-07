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
        #region Types
        /// <summary>
        /// An expression met by a query of GetIndividualsOf: open while it is on the path of the visit, answered once its members are all found.
        /// </summary>
        internal sealed class IndividualsOfVisit
        {
            //The members collected so far while open, all of them once answered: the equivalents of the expression share the visit and so the list
            internal List<OWLIndividualExpression> Individuals { get; set; }

            //How deep the expression entered the path of the visit, against which the cycles reaching it from below are measured
            internal int Depth { get; set; }

            //Whether the expression is still on the path of the visit: met again, it closes a cycle instead of giving a full answer
            internal bool IsOpen { get; set; }
        }

        /// <summary>
        /// What the queries of GetIndividualsOf on one ontology learn and share: full answers, T-Box views, property assertions and the members of owl:Thing.
        /// </summary>
        /// <remarks>It holds only while neither the ontology nor the class assertions given to the queries change, as during the execution of a rule.</remarks>
        internal sealed class IndividualsOfCache
        {
            //The visit context of the queries: between two of them it holds only the expressions answered in full, true for every later query
            internal Dictionary<string, IndividualsOfVisit> Visits { get; } = new Dictionary<string, IndividualsOfVisit>();

            //What the T-Box says of each expression met, its equivalent classes and its subclasses: a visit asks it of the same expressions
            //over and over, while each answer means a walk over all the class axioms
            private readonly Dictionary<string, (List<OWLClassExpression> EquivClsExprs, List<OWLClassExpression> SubClsExprs)> tboxViews
                = new Dictionary<string, (List<OWLClassExpression> EquivClsExprs, List<OWLClassExpression> SubClsExprs)>();

            //The equality classes that the SameIndividual axioms draw among the individuals, each member keyed to the one list of its class:
            //a query meets many individuals the same as one another (the reasoner materializes their equalities pairwise), while walking
            //the axioms for each of them would cost far more than reading them once
            private Dictionary<long, List<OWLIndividualExpression>> equalityClasses;

            //Every individual of the ontology, the members of owl:Thing, gathered at its first visit: a query never reaching owl:Thing does not pay for it
            internal List<OWLIndividualExpression> OntologyIndividuals { get; set; }

            //The object and data property assertions of the ontology, from which the restrictions met by the queries find their members
            internal List<OWLObjectPropertyAssertion> ObjectPropertyAssertions { get; set; }
            internal List<OWLDataPropertyAssertion> DataPropertyAssertions { get; set; }

            /// <summary>
            /// Gives what the T-Box says of the given class expression, its equivalent classes and its subclasses, read at the first request only.
            /// </summary>
            internal (List<OWLClassExpression> EquivClsExprs, List<OWLClassExpression> SubClsExprs) GetTBoxView(OWLOntology ontology, OWLClassExpression clsExpr)
            {
                //An expression is known by the key equivalences use, so that the copies of an anonymous expression share one view
                string clsExprKey = OWLClassAxiomHelper.GetEquivalenceKey(clsExpr);

                //The T-Box does not change while the cache is in use, so the view read once answers every later request
                if (!tboxViews.TryGetValue(clsExprKey, out (List<OWLClassExpression> EquivClsExprs, List<OWLClassExpression> SubClsExprs) tboxView))
                {
                    tboxView = (ontology.GetEquivalentClasses(clsExpr), ontology.GetSubClassesOf(clsExpr));
                    tboxViews.Add(clsExprKey, tboxView);
                }
                return tboxView;
            }

            /// <summary>
            /// Gives the equality class of the given individual: itself and every individual the same as it, or nothing when no SameIndividual axiom names it.
            /// </summary>
            internal List<OWLIndividualExpression> GetEqualityClass(OWLOntology ontology, OWLIndividualExpression idvExpr)
            {
                //The classes are drawn at the first request, the A-Box not changing while the cache is in use
                if (equalityClasses == null)
                {
                    equalityClasses = new Dictionary<long, List<OWLIndividualExpression>>();
                    foreach (OWLSameIndividual sameIdvAxiom in GetAssertionAxiomsOfType<OWLSameIndividual>(ontology))
                    {
                        //The individuals of one axiom end up in one class, which absorbs the classes some of them already belong to
                        List<OWLIndividualExpression> joinedClass = null;
                        foreach (OWLIndividualExpression sameIdvExpr in sameIdvAxiom.IndividualExpressions)
                        {
                            //An individual met for the first time starts a class of its own
                            long sameIdvExprID = sameIdvExpr.GetIRI().PatternMemberID;
                            if (!equalityClasses.TryGetValue(sameIdvExprID, out List<OWLIndividualExpression> sameIdvExprClass))
                            {
                                sameIdvExprClass = new List<OWLIndividualExpression> { sameIdvExpr };
                                equalityClasses.Add(sameIdvExprID, sameIdvExprClass);
                            }

                            //The first individual gives the class that the others join, unless they are already in it
                            if (joinedClass == null || sameIdvExprClass == joinedClass)
                            {
                                joinedClass = sameIdvExprClass;
                                continue;
                            }

                            //The smaller class moves into the larger one, so that an individual changes class only a few times in all
                            (List<OWLIndividualExpression> largerClass, List<OWLIndividualExpression> smallerClass) =
                                joinedClass.Count >= sameIdvExprClass.Count ? (joinedClass, sameIdvExprClass) : (sameIdvExprClass, joinedClass);
                            largerClass.AddRange(smallerClass);
                            foreach (OWLIndividualExpression movedIdvExpr in smallerClass)
                                equalityClasses[movedIdvExpr.GetIRI().PatternMemberID] = largerClass;
                            joinedClass = largerClass;
                        }
                    }
                }

                //An individual named by no SameIndividual axiom is the same only as itself
                return equalityClasses.TryGetValue(idvExpr.GetIRI().PatternMemberID, out List<OWLIndividualExpression> equalityClass)
                    ? equalityClass : new List<OWLIndividualExpression> { idvExpr };
            }
        }
        #endregion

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
        internal static List<OWLIndividualExpression> GetIndividualsOf(this OWLOntology ontology, OWLClassExpression clsExpr, List<OWLClassAssertion> clsAsns, bool enableSameAsEntailment=true, IndividualsOfCache individualsOfCache=null)
        {
            //A query asked alone learns only for itself; a rule asking many of them on the same ontology hands over one cache for all
            if (individualsOfCache == null)
                individualsOfCache = new IndividualsOfCache();

            //The property assertions that restrictions are answered from, gathered once for all the queries sharing the cache
            if (individualsOfCache.ObjectPropertyAssertions == null)
                individualsOfCache.ObjectPropertyAssertions = GetAssertionAxiomsOfType<OWLObjectPropertyAssertion>(ontology);
            if (individualsOfCache.DataPropertyAssertions == null)
                individualsOfCache.DataPropertyAssertions = GetAssertionAxiomsOfType<OWLDataPropertyAssertion>(ontology);
            List<OWLObjectPropertyAssertion> objectPropertyAssertions = individualsOfCache.ObjectPropertyAssertions;
            List<OWLDataPropertyAssertion> dataPropertyAssertions = individualsOfCache.DataPropertyAssertions;

            //The depth of the expression being visited and the shallowest open expression that a cycle reached from the subgraph being visited:
            //an answer is full only if no cycle of its subgraph went above it
            int visitDepth = 0;
            int cycleFloor = int.MaxValue;

            #region Utilities
            List<OWLIndividualExpression> FindIndividualsOf(OWLClassExpression visitingClsExpr, Dictionary<string, IndividualsOfVisit> visitContext)
            {
                RDFResource visitingClsExprIRI = visitingClsExpr.GetIRI();

                //The visit knows an expression by the key equivalences use: a copy of an anonymous expression (the reasoner derives axioms
                //holding fresh copies) is the same class and must close the same cycles, which its own blank node would hide
                string visitingClsExprKey = OWLClassAxiomHelper.GetEquivalenceKey(visitingClsExpr);

                #region VisitContext
                if (visitContext.TryGetValue(visitingClsExprKey, out IndividualsOfVisit metVisit))
                {
                    //An expression met again on the path answers with the members it has collected so far, which a class defined through a restriction
                    //on itself needs (#140); the callers only read them and the duplicates they gather are dropped when each expression is answered.
                    //Every expression visited since it opened now depends on it, so none of them is answered in full before it is.
                    if (metVisit.IsOpen)
                        cycleFloor = Math.Min(cycleFloor, metVisit.Depth);

                    //An expression answered in full, by this query or by an earlier one sharing the cache, has its members whatever path reaches it again:
                    //a branch sharing it (an operand or filler of several definitions) does not visit its whole subgraph once more
                    return metVisit.Individuals;
                }

                //The expression opens one level deeper than its caller; the cycles of its own subgraph are counted apart from those of the caller's
                IndividualsOfVisit visitingClsExprVisit = new IndividualsOfVisit { Individuals = new List<OWLIndividualExpression>(), Depth = ++visitDepth, IsOpen = true };
                List<OWLIndividualExpression> foundVisitingClsExprIndividuals = visitingClsExprVisit.Individuals;
                visitContext.Add(visitingClsExprKey, visitingClsExprVisit);
                int enclosingCycleFloor = cycleFloor;
                cycleFloor = int.MaxValue;
                #endregion

                #region Discovery
                //Direct Semantics 2.2: the extension of owl:Thing is the whole object domain, so every individual of the ontology
                //is a member and no assertion, subclass or equivalent class can add to it
                if (visitingClsExprIRI.Equals(RDFVocabulary.OWL.THING))
                {
                    //owl:Thing can be reached from several branches and queries, the individuals are gathered at the first of them
                    if (individualsOfCache.OntologyIndividuals == null)
                        individualsOfCache.OntologyIndividuals = GetIndividuals(ontology);
                    foundVisitingClsExprIndividuals.AddRange(individualsOfCache.OntologyIndividuals);

                    //owl:Thing leaves the path of the visit as soon as it is answered, like any other expression below: visiting nothing
                    //further it closes no cycle, so its caller's cycles are those it had before
                    visitContext.Remove(visitingClsExprKey);
                    visitDepth--;
                    cycleFloor = enclosingCycleFloor;
                    return foundVisitingClsExprIndividuals;
                }

                foundVisitingClsExprIndividuals.AddRange(clsAsns.Where(ax => ax.ClassExpression.GetIRI().Equals(visitingClsExprIRI))
                                                                .Select(ax => ax.IndividualExpression));

                //The T-Box view of the expression is read once, at its first visit
                (List<OWLClassExpression> EquivClsExprs, List<OWLClassExpression> SubClsExprs) visitingTBoxView = individualsOfCache.GetTBoxView(ontology, visitingClsExpr);
                List<OWLClassExpression> visitingEquivClsExprs = visitingTBoxView.EquivClsExprs;

                //An anonymous expression (an operand of an intersection or union, a restriction asked directly) is evaluated by its own kind
                //before its equivalent classes: OWL 2 Direct Semantics 2.2.3 (Table 4) interprets intersections and unions from the extensions
                //of their operands, whatever their kind. A named class is left out, since the class assertions on it and on its subclasses answer for it.
                IEnumerable<OWLClassExpression> equivClsExprs = visitingClsExpr.IsClass
                    ? visitingEquivClsExprs
                    : new[] { visitingClsExpr }.Concat(visitingEquivClsExprs);

                //Equivalent expressions share one extension, so the visit enters them together, collecting into one list: met deeper (as subclasses,
                //which the reasoner derives between equivalents, fillers or operands) they answer with what it has collected so far, as a cycle does,
                //instead of opening the equivalence set once more along every path among its members. owl:Thing stays out, answered in full wherever met.
                List<string> visitingEquivClsExprKeys = new List<string>();
                foreach (OWLClassExpression visitingEquivClsExpr in visitingEquivClsExprs.Where(equivClsExpr => !equivClsExpr.GetIRI().Equals(RDFVocabulary.OWL.THING)))
                {
                    //Only the keys entering the path now leave it with this expression, sharing its visit
                    string visitingEquivClsExprKey = OWLClassAxiomHelper.GetEquivalenceKey(visitingEquivClsExpr);
                    if (!visitContext.ContainsKey(visitingEquivClsExprKey))
                    {
                        visitContext.Add(visitingEquivClsExprKey, visitingClsExprVisit);
                        visitingEquivClsExprKeys.Add(visitingEquivClsExprKey);
                    }
                }

                //ClassAssertion(C1,I) ^ SubClassOf(C1,C2) -> ClassAssertion(C2,I)
                //A named subclass is answered by the class assertions made on it. An anonymous subclass (a general class inclusion such as
                //an intersection on the left of SubClassOf) is evaluated by its own kind: OWL 2 Direct Semantics 2.3.1 (Table 5) satisfies
                //SubClassOf(CE1 CE2) when the extension of CE1 is contained in that of CE2, as OWL 2 RL rules cls-int1 and cax-sco
                //(Profiles 4.3, Tables 6 and 7) derive the members of CE1 and then those of CE2.
                foreach (OWLClassExpression subClsExpr in visitingTBoxView.SubClsExprs)
                {
                    //The anonymous subclass is visited like any other expression, which also includes the class assertions made on it;
                    //so is owl:Thing, whose members are every individual of the ontology and not only those asserted to it
                    if (!subClsExpr.IsClass || subClsExpr.GetIRI().Equals(RDFVocabulary.OWL.THING))
                    {
                        foundVisitingClsExprIndividuals.AddRange(FindIndividualsOf(subClsExpr, visitContext));
                        continue;
                    }

                    //The named subclass contributes the individuals asserted to it
                    RDFResource subClsExprIRI = subClsExpr.GetIRI();
                    foundVisitingClsExprIndividuals.AddRange(clsAsns.Where(ax => ax.ClassExpression.GetIRI().Equals(subClsExprIRI))
                                                                    .Select(ax => ax.IndividualExpression));
                }

                //ClassAssertion(C1,I) ^ EquivalentClasses(C1,C2) -> ClassAssertion(C2,I)
                foreach (OWLClassExpression equivClsExpr in equivClsExprs)
                {
                    RDFResource equivClsExprIRI = equivClsExpr.GetIRI();

                    #region Class
                    if (equivClsExpr.IsClass)
                    {
                        //owl:Thing as an equivalent makes every individual of the ontology a member
                        if (equivClsExprIRI.Equals(RDFVocabulary.OWL.THING))
                        {
                            foundVisitingClsExprIndividuals.AddRange(FindIndividualsOf(equivClsExpr, visitContext));
                            continue;
                        }

                        //A named equivalent contributes the individuals asserted to it: its subclasses are among those of the visiting expression
                        //and its equivalents are the set being visited
                        foundVisitingClsExprIndividuals.AddRange(clsAsns.Where(ax => ax.ClassExpression.GetIRI().Equals(equivClsExprIRI))
                                                                        .Select(ax => ax.IndividualExpression));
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
                                //The value of the restriction is reached also through the individuals the same as it, looked up for every assertion
                                HashSet<long> objHasValueIdvIDs = new HashSet<long>(individualsOfCache.GetEqualityClass(ontology, objHasValue.IndividualExpression)
                                                                                                      .Select(sameIdvExpr => sameIdvExpr.GetIRI().PatternMemberID));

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
                                        if (objHasValueIdvIDs.Contains(inScopeObjPropAsnSourceIdvExpr.GetIRI().PatternMemberID))
                                            foundVisitingClsExprIndividuals.Add(inScopeObjPropAsnTargetIdvExpr);
                                    }
                                    else
                                    {
                                        if (objHasValueIdvIDs.Contains(inScopeObjPropAsnTargetIdvExpr.GetIRI().PatternMemberID))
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
                                HashSet<long> qualifiedIdvIDs = new HashSet<long>();
                                if (isQualified)
                                {
                                    //A filler member is also known by the individuals the same as it; looked up for every assertion, they are kept as a set.
                                    //A member already in the set came with its whole equality class, which needs no second pass
                                    foreach (OWLIndividualExpression qualifiedIdvExpr in FindIndividualsOf(onClassExpr, visitContext))
                                        if (qualifiedIdvIDs.Add(qualifiedIdvExpr.GetIRI().PatternMemberID))
                                            qualifiedIdvIDs.UnionWith(individualsOfCache.GetEqualityClass(ontology, qualifiedIdvExpr).Select(sameIdvExpr => sameIdvExpr.GetIRI().PatternMemberID));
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
                                    if (!isQualified || qualifiedIdvIDs.Contains(inScopeObjPropAsnTargetIdvExpr.GetIRI().PatternMemberID))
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

                //A member reached through several branches counts once: the answer never outgrows the individuals of the ontology
                visitingClsExprVisit.Individuals = OWLExpressionHelper.RemoveDuplicates(foundVisitingClsExprIndividuals);
                visitingClsExprVisit.IsOpen = false;

                //The answer is full when no cycle of its subgraph went above this expression (those reaching it or its equivalents are closed by now):
                //it then stays in the visit context for the expression and its equivalents until the end of the query, while an answer cut short
                //by a cycle leaves it with them, so that another branch of the query (an operand shared by two intersections) visits them anew
                bool isFullAnswer = cycleFloor >= visitingClsExprVisit.Depth;
                if (!isFullAnswer)
                {
                    visitContext.Remove(visitingClsExprKey);
                    foreach (string visitingEquivClsExprKey in visitingEquivClsExprKeys)
                        visitContext.Remove(visitingEquivClsExprKey);
                }

                //The caller inherits the cycles that went above this expression, which make its own answer partial as well
                cycleFloor = Math.Min(enclosingCycleFloor, isFullAnswer ? int.MaxValue : cycleFloor);
                visitDepth--;

                return visitingClsExprVisit.Individuals;
            }
            #endregion

            List<OWLIndividualExpression> classIndividuals = new List<OWLIndividualExpression>();
            if (ontology != null && clsExpr != null)
            {
                classIndividuals.AddRange(FindIndividualsOf(clsExpr, individualsOfCache.Visits));

                if (enableSameAsEntailment)
                {
                    //ClassAssertion(C,I1) ^ SameIndividual(I1,I2) -> ClassAssertion(C,I2): the equality class of each member joins the answer once,
                    //a member already met having brought its whole class with it
                    HashSet<long> expandedIdvIDs = new HashSet<long>();
                    foreach (OWLIndividualExpression classIndividual in classIndividuals.ToList())
                        if (expandedIdvIDs.Add(classIndividual.GetIRI().PatternMemberID))
                            foreach (OWLIndividualExpression sameIdvExpr in individualsOfCache.GetEqualityClass(ontology, classIndividual))
                                if (expandedIdvIDs.Add(sameIdvExpr.GetIRI().PatternMemberID))
                                    classIndividuals.Add(sameIdvExpr);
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

        /// <summary>
        /// Enlists every individual expression of the given ontology: declared, asserted in an assertion axiom or appearing in a class expression of its axioms
        /// </summary>
        internal static List<OWLIndividualExpression> GetIndividuals(OWLOntology ontology)
        {
            //Under the Direct Semantics every individual of the ontology is an element of the domain, whichever axiom names it
            List<OWLIndividualExpression> individuals = new List<OWLIndividualExpression>();

            //A declared named individual belongs to the ontology even when no other axiom uses it
            individuals.AddRange(ontology.GetDeclaredEntitiesOfType<OWLNamedIndividual>());

            //Every assertion names its individuals; an assertion kind not listed here names none
            foreach (OWLAssertionAxiom asnAxiom in ontology.AssertionAxioms)
                switch (asnAxiom)
                {
                    //The asserted individual and those named by the class expression it is asserted to
                    case OWLClassAssertion clsAsn:
                        individuals.Add(clsAsn.IndividualExpression);
                        CollectIndividualsOf(clsAsn.ClassExpression);
                        break;
                    //Both ends of the object assertion
                    case OWLObjectPropertyAssertion objPropAsn:
                        individuals.Add(objPropAsn.SourceIndividualExpression);
                        individuals.Add(objPropAsn.TargetIndividualExpression);
                        break;
                    //Both ends of the negative object assertion
                    case OWLNegativeObjectPropertyAssertion negObjPropAsn:
                        individuals.Add(negObjPropAsn.SourceIndividualExpression);
                        individuals.Add(negObjPropAsn.TargetIndividualExpression);
                        break;
                    //The subject of the data assertion, its object being a literal
                    case OWLDataPropertyAssertion dtPropAsn:
                        individuals.Add(dtPropAsn.IndividualExpression);
                        break;
                    //The subject of the negative data assertion, its object being a literal
                    case OWLNegativeDataPropertyAssertion negDtPropAsn:
                        individuals.Add(negDtPropAsn.IndividualExpression);
                        break;
                    //Every individual equated by the axiom
                    case OWLSameIndividual sameIndividual:
                        individuals.AddRange(sameIndividual.IndividualExpressions);
                        break;
                    //Every individual told apart by the axiom
                    case OWLDifferentIndividuals differentIndividuals:
                        individuals.AddRange(differentIndividuals.IndividualExpressions);
                        break;
                }

            //A class axiom names individuals only inside its class expressions; a class axiom kind not listed here has none
            foreach (OWLClassAxiom clsAxiom in ontology.ClassAxioms)
                switch (clsAxiom)
                {
                    //Both sides of the inclusion
                    case OWLSubClassOf subClassOf:
                        CollectIndividualsOf(subClassOf.SubClassExpression);
                        CollectIndividualsOf(subClassOf.SuperClassExpression);
                        break;
                    //Every expression made equivalent
                    case OWLEquivalentClasses equivalentClasses:
                        equivalentClasses.ClassExpressions.ForEach(CollectIndividualsOf);
                        break;
                    //Every expression made disjoint
                    case OWLDisjointClasses disjointClasses:
                        disjointClasses.ClassExpressions.ForEach(CollectIndividualsOf);
                        break;
                    //Every operand of the union, the class it defines being a named one
                    case OWLDisjointUnion disjointUnion:
                        disjointUnion.ClassExpressions.ForEach(CollectIndividualsOf);
                        break;
                }

            //The domains and ranges of the properties, then the classes given a key, may name individuals as well
            foreach (OWLObjectPropertyDomain objPropDomain in ontology.GetObjectPropertyAxiomsOfType<OWLObjectPropertyDomain>())
                CollectIndividualsOf(objPropDomain.ClassExpression);
            foreach (OWLObjectPropertyRange objPropRange in ontology.GetObjectPropertyAxiomsOfType<OWLObjectPropertyRange>())
                CollectIndividualsOf(objPropRange.ClassExpression);
            foreach (OWLDataPropertyDomain dtPropDomain in ontology.GetDataPropertyAxiomsOfType<OWLDataPropertyDomain>())
                CollectIndividualsOf(dtPropDomain.ClassExpression);
            foreach (OWLHasKey hasKey in ontology.KeyAxioms)
                CollectIndividualsOf(hasKey.ClassExpression);

            //An individual named by several axioms is enlisted once
            return OWLExpressionHelper.RemoveDuplicates(individuals);

            #region Utilities
            //An individual can sit at any depth of a class expression, as the value of ObjectHasValue or a member of ObjectOneOf;
            //an expression kind not listed here (a class, a data restriction, ObjectHasSelf, an unqualified cardinality) names none
            void CollectIndividualsOf(OWLClassExpression clsExpr)
            {
                switch (clsExpr)
                {
                    //The value of the restriction is an individual of the ontology
                    case OWLObjectHasValue objHasValue:
                        individuals.Add(objHasValue.IndividualExpression);
                        break;
                    //Every member of the enumeration is an individual of the ontology
                    case OWLObjectOneOf objOneOf:
                        individuals.AddRange(objOneOf.IndividualExpressions);
                        break;
                    //The operands of an intersection may name individuals in turn
                    case OWLObjectIntersectionOf objIntersectionOf:
                        objIntersectionOf.ClassExpressions.ForEach(CollectIndividualsOf);
                        break;
                    //The operands of a union may name individuals in turn
                    case OWLObjectUnionOf objUnionOf:
                        objUnionOf.ClassExpressions.ForEach(CollectIndividualsOf);
                        break;
                    //The complemented expression may name individuals in turn
                    case OWLObjectComplementOf objComplementOf:
                        CollectIndividualsOf(objComplementOf.ClassExpression);
                        break;
                    //The filler of an existential restriction may name individuals in turn
                    case OWLObjectSomeValuesFrom objSomeValuesFrom:
                        CollectIndividualsOf(objSomeValuesFrom.ClassExpression);
                        break;
                    //The filler of a universal restriction may name individuals in turn
                    case OWLObjectAllValuesFrom objAllValuesFrom:
                        CollectIndividualsOf(objAllValuesFrom.ClassExpression);
                        break;
                    //The filler of a qualified minimum cardinality may name individuals in turn
                    case OWLObjectMinCardinality objMinCardinality:
                        CollectIndividualsOf(objMinCardinality.ClassExpression);
                        break;
                    //The filler of a qualified maximum cardinality may name individuals in turn
                    case OWLObjectMaxCardinality objMaxCardinality:
                        CollectIndividualsOf(objMaxCardinality.ClassExpression);
                        break;
                    //The filler of a qualified exact cardinality may name individuals in turn
                    case OWLObjectExactCardinality objExactCardinality:
                        CollectIndividualsOf(objExactCardinality.ClassExpression);
                        break;
                }
            }
            #endregion
        }
        #endregion
    }
}