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
using System.Text.RegularExpressions;
using RDFSharp.Model;
using RDFSharp.Query;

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

            //Looking for a copy at each declaration would make populating an ontology quadratic (#171): the uses of the ontology drop the copies in one pass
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
            //A query asked alone works out for itself what it needs to know of the ontology; a rule asking many of them hands over its knowledge context
            => ontology == null || clsExpr == null ? new List<OWLIndividualExpression>() : GetIndividualsOf(ontology, clsExpr, enableSameAsEntailment, new OWLKnowledgeContext(ontology));
        internal static List<OWLIndividualExpression> GetIndividualsOf(this OWLOntology ontology, OWLClassExpression clsExpr, bool enableSameAsEntailment, OWLKnowledgeContext knowledgeContext)
        {
            //An expression is answered from those it depends on (subclasses, operands, fillers), which may depend back on it: C ≡ ObjectSomeValuesFrom(p,C)
            //depends on itself. Expressions depending on each other form a group (a strongly connected component of the T-Box) that is answered
            //as a whole, after every group it depends on (Tarjan): nextVisitIndex numbers the expressions in the order the visit enters them,
            //openNodes holds those entered and not yet answered.
            int nextVisitIndex = 0;
            Stack<OWLKnowledgeContext.IndividualsOfNode> openNodes = new Stack<OWLKnowledgeContext.IndividualsOfNode>();

            #region Utilities
            //Gives the node holding the members of the given expression. Equivalent expressions have the same members, so a new expression brings
            //its equivalent classes into its node: reached through any of them (the reasoner derives SubClassOf between equivalents, which then
            //meet as subclasses, fillers or operands of each other), the members are worked out once
            OWLKnowledgeContext.IndividualsOfNode NodeOf(OWLClassExpression nodeClsExpr)
            {
                //The node is known by the key equivalences use: a copy of an anonymous expression (the reasoner derives axioms holding
                //fresh copies) is the same class and must join the same group, which its own blank node would hide
                string nodeClsExprKey = OWLClassAxiomHelper.GetEquivalenceKey(nodeClsExpr);
                if (knowledgeContext.IndividualsOfNodes.TryGetValue(nodeClsExprKey, out OWLKnowledgeContext.IndividualsOfNode metNode))
                    return metNode;

                //A new expression gets its node, which its equivalent classes join unless already met on their own; owl:Thing stays apart,
                //answered by every individual wherever met
                OWLKnowledgeContext.IndividualsOfNode clsExprNode = new OWLKnowledgeContext.IndividualsOfNode { ClassExpression = nodeClsExpr };
                knowledgeContext.IndividualsOfNodes.Add(nodeClsExprKey, clsExprNode);
                foreach (OWLClassExpression equivClsExpr in knowledgeContext.GetTBoxView(nodeClsExpr).EquivClsExprs.Where(equivClsExpr => !equivClsExpr.GetIRI().Equals(RDFVocabulary.OWL.THING)))
                {
                    //An equivalent already holding a node of its own keeps it: its answer is the same extension, reached through it
                    string equivClsExprKey = OWLClassAxiomHelper.GetEquivalenceKey(equivClsExpr);
                    if (!knowledgeContext.IndividualsOfNodes.ContainsKey(equivClsExprKey))
                        knowledgeContext.IndividualsOfNodes.Add(equivClsExprKey, clsExprNode);
                }
                return clsExprNode;
            }

            //Gives the members of the given expression, which the dependent node needs to work out its own: all of them if the expression is answered,
            //else those found so far, telling the dependent node whether they may be incomplete and whether it belongs to a group still open
            List<OWLIndividualExpression> MembersOf(OWLClassExpression dependencyClsExpr, OWLKnowledgeContext.IndividualsOfNode dependentNode)
            {
                //An expression answered by this query or by an earlier one of the rule gives its final members, read without any visit
                OWLKnowledgeContext.IndividualsOfNode dependencyNode = NodeOf(dependencyClsExpr);
                if (dependencyNode.IsAnswered)
                    return dependencyNode.Members;

                //An expression never entered is visited now. If it led back to a node still open (one entered before it and not yet answered),
                //it stays open in that node's group and so does the dependent node, which reaches that node through it: the members it gives
                //are then only those found so far, which the dependent node marks as possibly incomplete
                if (dependencyNode.VisitIndex < 0)
                {
                    Visit(dependencyNode);
                    dependentNode.EarliestReachedIndex = Math.Min(dependentNode.EarliestReachedIndex, dependencyNode.EarliestReachedIndex);
                    dependentNode.HasReadPartialMembers |= !dependencyNode.IsAnswered;
                    return dependencyNode.Members;
                }

                //An expression entered and not yet answered is being worked out higher on the path of the visit, so it depends on the dependent node
                //and the dependent node on it: they are one group. It gives the members found so far (for C ≡ ObjectSomeValuesFrom(p,C), C reads
                //itself while being worked out, #140), which the dependent node marks as possibly incomplete
                dependentNode.EarliestReachedIndex = Math.Min(dependentNode.EarliestReachedIndex, dependencyNode.VisitIndex);
                dependentNode.HasReadPartialMembers = true;
                return dependencyNode.Members;
            }

            //Gives the identities of the members of the given expression, for an intersection to look up its operands after asking their members
            HashSet<long> MemberIDsOf(OWLClassExpression dependencyClsExpr)
                //The identities are kept along with the members, so they are the same members the operand gave a moment before
                => NodeOf(dependencyClsExpr).MemberIDs;

            //Enters the given node, works out its members and, if it turns out to be the first node of its group, answers the whole group
            void Visit(OWLKnowledgeContext.IndividualsOfNode visitingNode)
            {
                //The node is numbered in the order of entry and joins the open ones: until a dependency leads back to an earlier open node,
                //it is the first of a group of its own
                visitingNode.VisitIndex = nextVisitIndex;
                visitingNode.EarliestReachedIndex = nextVisitIndex;
                nextVisitIndex++;
                openNodes.Push(visitingNode);

                //The first evaluation finds the members it can with what is known now, visiting the dependencies never entered
                EvaluateMembers(visitingNode);

                //No dependency led back to a node entered before this one: it is the first of its group, which holds every node entered after it
                //and still open (they lead back to it). Nothing outside the group can add to them any more, so the group is answered now
                if (visitingNode.EarliestReachedIndex == visitingNode.VisitIndex)
                {
                    //The group is taken off the open nodes, where it lies on top, down to this node
                    List<OWLKnowledgeContext.IndividualsOfNode> groupNodes = new List<OWLKnowledgeContext.IndividualsOfNode>();
                    OWLKnowledgeContext.IndividualsOfNode groupNode;
                    do
                    {
                        groupNode = openNodes.Pop();
                        groupNodes.Add(groupNode);
                    } while (groupNode != visitingNode);

                    //The first evaluations read members of the group while they were still being found, so they may have missed some: with
                    //ObjectPropertyAssertion(p,a1,a2), ObjectPropertyAssertion(p,a2,a3), ClassAssertion(C,a3) and C ≡ ObjectSomeValuesFrom(p,C),
                    //the first evaluation of C reads C still empty and finds only a3. A group whose nodes read no open node has nothing to recover.
                    if (groupNodes.Exists(node => node.HasReadPartialMembers))
                    {
                        //Each round evaluates every node of the group again, reading the members its group mates hold now: in the example the
                        //first round adds a2 (p toward a3), the second a1 (p toward a2), the third nothing, which ends the rounds. They always end:
                        //no evaluation loses a member (ObjectComplementOf is not evaluated) and no node holds more than the individuals of the ontology.
                        //Every member found follows from the assertions through the definitions, so it is a member in every model of the ontology
                        bool isGroupGrowing;
                        do
                        {
                            isGroupGrowing = false;
                            foreach (OWLKnowledgeContext.IndividualsOfNode node in groupNodes)
                                isGroupGrowing |= EvaluateMembers(node);
                        } while (isGroupGrowing);
                    }

                    //The members of the group are final: later queries of the rule read them without visiting
                    groupNodes.ForEach(node => node.IsAnswered = true);
                }
            }

            //Works out the members of the given node (those asserted to it, those of its subclasses, those satisfying its equivalent definitions
            //read by their kind) from the members its dependencies hold now, telling whether it found new ones
            bool EvaluateMembers(OWLKnowledgeContext.IndividualsOfNode visitingNode)
            {
                //The members are worked out from the expression the node was entered with, gathered apart and then joined to the node,
                //so that a round over its group tells whether it found any member the node did not hold
                OWLClassExpression visitingClsExpr = visitingNode.ClassExpression;
                RDFResource visitingClsExprIRI = visitingClsExpr.GetIRI();
                List<OWLIndividualExpression> foundVisitingClsExprIndividuals = new List<OWLIndividualExpression>();

                #region Discovery
                //Direct Semantics 2.2: the extension of owl:Thing is the whole object domain, so every individual of the ontology
                //is a member and no assertion, subclass or equivalent class can add to it
                if (visitingClsExprIRI.Equals(RDFVocabulary.OWL.THING))
                    return AddMembers(visitingNode, knowledgeContext.Individuals);

                //ClassAssertion(C,I): the individuals asserted to the expression itself
                foundVisitingClsExprIndividuals.AddRange(knowledgeContext.GetClassMembers(visitingClsExprIRI));

                //The T-Box view of the expression, worked out once for the whole rule
                (List<OWLClassExpression> EquivClsExprs, List<OWLClassExpression> SubClsExprs) visitingTBoxView = knowledgeContext.GetTBoxView(visitingClsExpr);

                //An anonymous expression (an operand of an intersection or union, a restriction asked directly) is evaluated by its own kind
                //before its equivalent classes: OWL 2 Direct Semantics 2.2.3 (Table 4) interprets intersections and unions from the extensions
                //of their operands, whatever their kind. A named class is left out, since the class assertions on it and on its subclasses answer for it.
                IEnumerable<OWLClassExpression> equivClsExprs = visitingClsExpr.IsClass
                    ? visitingTBoxView.EquivClsExprs
                    : new[] { visitingClsExpr }.Concat(visitingTBoxView.EquivClsExprs);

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
                        foundVisitingClsExprIndividuals.AddRange(MembersOf(subClsExpr, visitingNode));
                        continue;
                    }

                    //The named subclass contributes the individuals asserted to it
                    RDFResource subClsExprIRI = subClsExpr.GetIRI();
                    foundVisitingClsExprIndividuals.AddRange(knowledgeContext.GetClassMembers(subClsExprIRI));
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
                            foundVisitingClsExprIndividuals.AddRange(MembersOf(equivClsExpr, visitingNode));
                            continue;
                        }

                        //A named equivalent contributes the individuals asserted to it: its subclasses are among those of the visiting expression
                        //and its equivalents are the set being visited
                        foundVisitingClsExprIndividuals.AddRange(knowledgeContext.GetClassMembers(equivClsExprIRI));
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
                                    foundVisitingClsExprIndividuals.AddRange(MembersOf(objUnionOfElement, visitingNode));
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
                                    List<OWLIndividualExpression> objIntersectionOfElementIdvExprs = MembersOf(objIntersectionOfElement, visitingNode);
                                    if (isFirstIntersectionElement)
                                    {
                                        isFirstIntersectionElement = false;
                                        objIntersectionOfIdvExprs.AddRange(objIntersectionOfElementIdvExprs);
                                    }
                                    else
                                    {
                                        //An individual stays in the intersection only if this operand has it too, looked up among the identities of its members
                                        HashSet<long> objIntersectionOfElementIdvIDs = MemberIDsOf(objIntersectionOfElement);
                                        objIntersectionOfIdvExprs.RemoveAll(iex => !objIntersectionOfElementIdvIDs.Contains(iex.GetIRI().PatternMemberID));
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
                        foundVisitingClsExprIndividuals.AddRange(knowledgeContext.GetClassMembers(equivClsExprIRI));

                        //Object[Exact|Max]Cardinality and ObjectAllValuesFrom can only be answered with their assigned individuals (OWA)
                        if (equivClsExpr is OWLObjectExactCardinality || equivClsExpr is OWLObjectMaxCardinality || equivClsExpr is OWLObjectAllValuesFrom)
                            continue;

                        #region ObjectHasValue/ObjectHasSelf/ObjectMinCardinality/ObjectSomeValuesFrom
                        switch (equivClsExpr)
                        {
                            case OWLObjectHasValue objHasValue:
                            {
                                //The value of the restriction is reached also through the individuals the same as it, looked up for every assertion
                                HashSet<long> objHasValueIdvIDs = new HashSet<long>(knowledgeContext.GetEqualityClass(objHasValue.IndividualExpression)
                                                                                                      .Select(sameIdvExpr => sameIdvExpr.GetIRI().PatternMemberID));

                                //Compute object property assertions in scope of OHV restriction
                                bool shouldSwitchObjPropIdvs = objHasValue.ObjectPropertyExpression is OWLObjectInverseOf;

                                //Compute individuals satisfying OHV restriction
                                foreach (OWLObjectPropertyAssertion inScopeObjPropAssertion in knowledgeContext.GetObjectAssertions(objHasValue.ObjectPropertyExpression))
                                {
                                    //The assertions come oriented on the named property, so source and target are read as written
                                    OWLIndividualExpression inScopeObjPropAsnSourceIdvExpr = inScopeObjPropAssertion.SourceIndividualExpression;
                                    OWLIndividualExpression inScopeObjPropAsnTargetIdvExpr = inScopeObjPropAssertion.TargetIndividualExpression;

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
                                foreach (OWLObjectPropertyAssertion inScopeObjPropAssertion in knowledgeContext.GetObjectAssertions(objHasSelf.ObjectPropertyExpression))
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
                                List<OWLObjectPropertyAssertion> inScopeObjPropAssertions = knowledgeContext.GetObjectAssertions(onPropExpr);

                                //Compute qualified individuals eventually in scope of OMNC/OSVF restriction: a filler in the group of the visiting expression
                                //(a class defined through a restriction on itself, #140) gives its members so far, which the rounds of the group complete
                                bool isQualified = onClassExpr != null;
                                HashSet<long> qualifiedIdvIDs = new HashSet<long>();
                                if (isQualified)
                                {
                                    //A filler member is also known by the individuals the same as it; looked up for every assertion, they are kept as a set.
                                    //A member already in the set came with its whole equality class, which needs no second pass
                                    foreach (OWLIndividualExpression qualifiedIdvExpr in MembersOf(onClassExpr, visitingNode))
                                        if (qualifiedIdvIDs.Add(qualifiedIdvExpr.GetIRI().PatternMemberID))
                                            qualifiedIdvIDs.UnionWith(knowledgeContext.GetEqualityClass(qualifiedIdvExpr).Select(sameIdvExpr => sameIdvExpr.GetIRI().PatternMemberID));
                                }

                                //Gather the fillers of each individual participating to OMNC/OSVF restriction
                                Dictionary<long, (OWLIndividualExpression Individual, List<OWLIndividualExpression> Fillers)> fillersRegistry = new Dictionary<long, (OWLIndividualExpression Individual, List<OWLIndividualExpression> Fillers)>();
                                foreach (OWLObjectPropertyAssertion inScopeObjPropAssertion in inScopeObjPropAssertions)
                                {
                                    //The assertions come oriented on the named property: a restriction on its inverse reads them backwards
                                    OWLIndividualExpression inScopeObjPropAsnSourceIdvExpr = inScopeObjPropAssertion.SourceIndividualExpression;
                                    OWLIndividualExpression inScopeObjPropAsnTargetIdvExpr = inScopeObjPropAssertion.TargetIndividualExpression;
                                    if (shouldSwitchObjPropIdvs)
                                        (inScopeObjPropAsnTargetIdvExpr, inScopeObjPropAsnSourceIdvExpr) = (inScopeObjPropAsnSourceIdvExpr, inScopeObjPropAsnTargetIdvExpr);

                                    //An individual enters the registry at its first assertion, whatever its filler: a minimum of zero asks no filler of it
                                    long inScopeObjPropAsnSourceIdvID = inScopeObjPropAsnSourceIdvExpr.GetIRI().PatternMemberID;
                                    if (!fillersRegistry.TryGetValue(inScopeObjPropAsnSourceIdvID, out (OWLIndividualExpression Individual, List<OWLIndividualExpression> Fillers) fillersEntry))
                                    {
                                        fillersEntry = (inScopeObjPropAsnSourceIdvExpr, new List<OWLIndividualExpression>());
                                        fillersRegistry.Add(inScopeObjPropAsnSourceIdvID, fillersEntry);
                                    }

                                    //A filler outside the qualifying class does not count
                                    if (!isQualified || qualifiedIdvIDs.Contains(inScopeObjPropAsnTargetIdvExpr.GetIRI().PatternMemberID))
                                        fillersEntry.Fillers.Add(inScopeObjPropAsnTargetIdvExpr);
                                }

                                //Two names may denote one individual (no unique name assumption), so a minimum above one is reached only by fillers known to be different
                                foreach ((OWLIndividualExpression Individual, List<OWLIndividualExpression> Fillers) fillersEntry in fillersRegistry.Values)
                                    if (knowledgeContext.CheckContainsDifferentIndividuals(fillersEntry.Fillers, objMinCardValue))
                                        foundVisitingClsExprIndividuals.Add(fillersEntry.Individual);
                                continue;
                            }
                        }
                        #endregion
                    }
                    #endregion

                    #region DataRestriction
                    if (equivClsExpr.IsDataRestriction)
                    {
                        foundVisitingClsExprIndividuals.AddRange(knowledgeContext.GetClassMembers(equivClsExprIRI));

                        //Data[Exact|Max]Cardinality and DataAllValuesFrom can only be answered with their assigned individuals (OWA)
                        if (equivClsExpr is OWLDataExactCardinality || equivClsExpr is OWLDataMaxCardinality || equivClsExpr is OWLDataAllValuesFrom)
                            continue;

                        #region DataHasValue/DataMinCardinality/DataSomeValuesFrom
                        switch (equivClsExpr)
                        {
                            case OWLDataHasValue dtHasValue:
                            {
                                RDFLiteral dtHasValueLiteral = dtHasValue.Literal.GetValueLiteral();

                                //Compute object property assertions in scope of OHV restriction


                                //Compute individuals satisfying OHV restriction
                                foreach (OWLDataPropertyAssertion inScopeDtPropAssertion in knowledgeContext.GetDataAssertions(dtHasValue.DataProperty))
                                {
                                    if (inScopeDtPropAssertion.Literal.GetValueLiteral().Equals(dtHasValueLiteral))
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
                                    inScopeDtPropAssertions.AddRange(knowledgeContext.GetDataAssertions(onProp));

                                //Compute individuals participating to DMNC/DSVF restriction
                                Dictionary<long, (OWLIndividualExpression Individual, HashSet<string> Values)> valuesRegistry = new Dictionary<long, (OWLIndividualExpression Individual, HashSet<string> Values)>();
                                foreach (OWLDataPropertyAssertion inScopeDtPropAssertion in inScopeDtPropAssertions)
                                {
                                    //An individual enters the registry at its first assertion, whatever its literal: a minimum of zero asks no literal of it
                                    long inScopeDtPropAsnIdvID = inScopeDtPropAssertion.IndividualExpression.GetIRI().PatternMemberID;
                                    if (!valuesRegistry.TryGetValue(inScopeDtPropAsnIdvID, out (OWLIndividualExpression Individual, HashSet<string> Values) valuesEntry))
                                    {
                                        valuesEntry = (inScopeDtPropAssertion.IndividualExpression, new HashSet<string>(StringComparer.Ordinal));
                                        valuesRegistry.Add(inScopeDtPropAsnIdvID, valuesEntry);
                                    }

                                    //A literal outside the qualifying data range does not count, while literals having the same value count once
                                    if (!isQualified || CheckIsLiteralOf(ontology, onDataRangeExpr, inScopeDtPropAssertion.Literal))
                                        valuesEntry.Values.Add(inScopeDtPropAssertion.Literal.GetValueLiteral().ToString());
                                }

                                //Filter individuals satisfying DMNC/DSVF restriction
                                foreach ((OWLIndividualExpression Individual, HashSet<string> Values) valuesEntry in valuesRegistry.Values)
                                    if (valuesEntry.Values.Count >= dtMinCardValue)
                                        foundVisitingClsExprIndividuals.Add(valuesEntry.Individual);
                                continue;
                            }
                        }
                        #endregion
                    }
                    #endregion
                }
                #endregion

                //The members found join those of the node, each once
                return AddMembers(visitingNode, foundVisitingClsExprIndividuals);
            }

            //Adds to the given node the given members it does not hold yet, telling whether it grew
            bool AddMembers(OWLKnowledgeContext.IndividualsOfNode node, List<OWLIndividualExpression> foundIdvExprs)
            {
                //A member reached through several branches or rounds counts once: the answer never outgrows the individuals of the ontology
                bool isNodeGrowing = false;
                foreach (OWLIndividualExpression foundIdvExpr in foundIdvExprs)
                    if (node.MemberIDs.Add(foundIdvExpr.GetIRI().PatternMemberID))
                    {
                        node.Members.Add(foundIdvExpr);
                        isNodeGrowing = true;
                    }
                return isNodeGrowing;
            }
            #endregion

            List<OWLIndividualExpression> classIndividuals = new List<OWLIndividualExpression>();
            if (ontology != null && clsExpr != null)
            {
                //The queried expression is visited unless an earlier query of the rule answered it already
                OWLKnowledgeContext.IndividualsOfNode queriedNode = NodeOf(clsExpr);
                if (!queriedNode.IsAnswered)
                    Visit(queriedNode);
                classIndividuals.AddRange(queriedNode.Members);

                if (enableSameAsEntailment)
                {
                    //ClassAssertion(C,I1) ^ SameIndividual(I1,I2) -> ClassAssertion(C,I2): the equality class of each member joins the answer once,
                    //a member already met having brought its whole class with it
                    HashSet<long> expandedIdvIDs = new HashSet<long>();
                    foreach (OWLIndividualExpression classIndividual in classIndividuals.ToList())
                    {
                        if (expandedIdvIDs.Add(classIndividual.GetIRI().PatternMemberID))
                        {
                            foreach (OWLIndividualExpression sameIdvExpr in knowledgeContext.GetEqualityClass(classIndividual))
                                if (expandedIdvIDs.Add(sameIdvExpr.GetIRI().PatternMemberID))
                                    classIndividuals.Add(sameIdvExpr);
                        }
                    }
                }
                return OWLExpressionHelper.RemoveDuplicates(classIndividuals);
            }
            return classIndividuals;
        }

        /// <summary>
        /// Checks for the existence of an OWLClassAssertion axiom directly or indirectly assigning the given individual expression to an OWLObjectComplementOf of the given class expression in the A-BOX of the given ontology
        /// </summary>
        public static bool CheckIsNegativeIndividualOf(this OWLOntology ontology, OWLClassExpression clsExpr, OWLIndividualExpression idvExpr)
        {
            bool answer = false;

            if (ontology != null && clsExpr != null && idvExpr != null)
            {
                RDFResource idvExprIRI = idvExpr.GetIRI();
                RDFResource clsExprIRI = clsExpr.GetIRI();

                foreach (OWLClassAssertion idvExprClassAsn in new OWLKnowledgeContext(ontology).ClassAssertions.Where(ax => ax.IndividualExpression.GetIRI().Equals(idvExprIRI)))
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
                    //The value of the literal decides where it belongs, whichever datatype and digits it is written with
                    RDFLiteral rdfLiteral = literal.GetValueLiteral();
                    RDFResource drExprIRI = currentDrExpr.GetIRI();

                    #region Datatype
                    if (currentDrExpr.IsDatatype)
                    {
                        //Literals are instances of rdfs:Literal
                        if (drExprIRI.Equals(RDFVocabulary.RDFS.LITERAL))
                            return true;

                        //Plain literals are instances of rdf:langString when having language,
                        //are instances of rdf:dirLangString when having direction language,
                        //otherwise they are instances of rdf:PlainLiteral, whose values are the strings with and without language
                        if (drExprIRI.Equals(RDFVocabulary.RDF.LANG_STRING))
                            return rdfLiteral is RDFPlainLiteral rdfPlainLiteral && rdfPlainLiteral.HasLanguage();
                        if (drExprIRI.Equals(RDFVocabulary.RDF.DIR_LANG_STRING))
                            return rdfLiteral is RDFPlainLiteral rdfPlainLiteral && rdfPlainLiteral.HasDirection();
                        if (drExprIRI.Equals(RDFVocabulary.RDF.PLAIN_LITERAL))
                            return rdfLiteral is RDFPlainLiteral
                                    || (rdfLiteral is RDFTypedLiteral rdfStringLiteral && string.Equals(rdfStringLiteral.Datatype.ToString(), RDFVocabulary.XSD.STRING.ToString()));

                        //Typed literals are instances of their explicit datatype
                        if (string.Equals(literal.DatatypeIRI, drExprIRI.ToString()))
                            return true;

                        //Typed literals are also instances of every datatype of the OWL 2 datatype map whose value space holds their value:
                        //an unknown datatype is read as rdfs:Literal, which says nothing of its values
                        RDFModelEnums.RDFDatatypes drExprBuiltInDatatype = drExprIRI.ToString().GetEnumFromDatatype();
                        if (drExprBuiltInDatatype != RDFModelEnums.RDFDatatypes.RDFS_LITERAL)
                            return HasValueSpaceOf(rdfLiteral, drExprBuiltInDatatype)
                                    && (drExprBuiltInDatatype == RDFModelEnums.RDFDatatypes.OWL_REAL
                                         || drExprBuiltInDatatype == RDFModelEnums.RDFDatatypes.OWL_RATIONAL
                                         || RDFModelUtilities.ValidateTypedLiteral(rdfLiteral.Value, drExprBuiltInDatatype).Item1);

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
                        return ((OWLDataOneOf)currentDrExpr).Literals.Any(lit => lit.GetValueLiteral().Equals(rdfLiteral));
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
                        //The facets restrict the values of their datatype, so a literal out of it is out of them as well
                        OWLDatatypeRestriction dtRestr = (OWLDatatypeRestriction)currentDrExpr;
                        if (!CheckIsLiteralOfDataRange(dtRestr.Datatype, resolvingDatatypeIRIs))
                            return false;

                        foreach (OWLFacetRestriction dtRestrFacet in dtRestr.FacetRestrictions ?? Enumerable.Empty<OWLFacetRestriction>())
                        {
                            //Length facets are non-negative integers measuring the literal as it is written
                            if ((string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.LENGTH.ToString())
                                 || string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MIN_LENGTH.ToString())
                                 || string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MAX_LENGTH.ToString()))
                                   && dtRestrFacet.Literal.GetLiteral() is RDFTypedLiteral dtRestrFacetTypedLiteralLF
                                   && dtRestrFacetTypedLiteralLF.HasDecimalDatatype()
                                   && uint.TryParse(dtRestrFacetTypedLiteralLF.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint dtRestrFacetLengthValue))
                            {
                                //The unit is the one of the literal's own datatype, octets if binary and characters otherwise, since the restricted one may be wider
                                RDFModelEnums.RDFDatatypes literalDatatype = (literal.GetLiteral() as RDFTypedLiteral)?.Datatype.TargetDatatype ?? RDFModelEnums.RDFDatatypes.XSD_STRING;
                                int literalLength = RDFModelUtilities.GetValueLength(literal.Value, literalDatatype);

                                if ((string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.LENGTH.ToString()) && literalLength != dtRestrFacetLengthValue)
                                     || (string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MIN_LENGTH.ToString()) && literalLength < dtRestrFacetLengthValue)
                                     || (string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MAX_LENGTH.ToString()) && literalLength > dtRestrFacetLengthValue))
                                    return false;
                                continue;
                            }

                            //Bound facets restrict numbers and instants by comparing their value with the one of the bound:
                            //a bound of another kind, such as a string or a date for a time, restricts nothing
                            if (rdfLiteral is RDFTypedLiteral rdfTypedLiteral
                                 && dtRestrFacet.Literal.GetLiteral() is RDFTypedLiteral dtRestrFacetBound
                                 && ((rdfTypedLiteral.HasDecimalDatatype() && dtRestrFacetBound.HasDecimalDatatype())
                                      || (rdfTypedLiteral.HasDatetimeDatatype() && HasValueSpaceOf(rdfTypedLiteral, dtRestrFacetBound.Datatype.TargetDatatype))))
                            {
                                //A value that has no order with the bound, as "NaN"^^xsd:double has with no number, is on neither side of it
                                int boundComparison = RDFQueryUtilities.CompareRDFPatternMembers(rdfTypedLiteral, dtRestrFacetBound);
                                bool isUnordered = boundComparison == RDFQueryUtilities.ComparisonTypeError;
                                if ((string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MIN_INCLUSIVE.ToString()) && (isUnordered || boundComparison < 0))
                                     || (string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MIN_EXCLUSIVE.ToString()) && (isUnordered || boundComparison <= 0))
                                     || (string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MAX_INCLUSIVE.ToString()) && (isUnordered || boundComparison > 0))
                                     || (string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.MAX_EXCLUSIVE.ToString()) && (isUnordered || boundComparison >= 0)))
                                    return false;
                            }

                            //Pattern facets restrict how a value is written ("14.50" has 2 decimals, "14.5" has not), so they read the literal as it is:
                            //as in XSD the expression must cover all of it, since a matching part would let "abc" respect the pattern "b"
                            if (string.Equals(dtRestrFacet.FacetIRI, RDFVocabulary.XSD.PATTERN.ToString())
                                 && dtRestrFacet.Literal.GetLiteral() is RDFTypedLiteral dtRestrFacetTypedLiteralPF
                                 && dtRestrFacetTypedLiteralPF.Datatype.URI.Equals(RDFVocabulary.XSD.STRING.URI)
                                 && !Regex.IsMatch(literal.Value ?? string.Empty, $@"\A(?:{dtRestrFacetTypedLiteralPF.Value})\z"))
                            {
                                return false;
                            }
                        }

                        //Every facet is respected
                        return true;
                    }
                    #endregion
                }
                return false;
            }

            //Tells whether the given literal has a value in the same space as those of the given datatype
            bool HasValueSpaceOf(RDFLiteral valueLiteral, RDFModelEnums.RDFDatatypes datatype)
                => valueLiteral is RDFTypedLiteral valueTypedLiteral
                    && OWLExpressionHelper.GetValueSpaceOfDatatype(valueTypedLiteral.Datatype.TargetDatatype) == OWLExpressionHelper.GetValueSpaceOfDatatype(datatype);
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
        /// Gives the object property assertions of the given ontology with each ObjectInverseOf(P) assertion turned into the P assertion it states, on a copy
        /// </summary>
        internal static List<OWLObjectPropertyAssertion> CalibrateObjectAssertions(OWLOntology ontology)
        {
            //ObjectPropertyAssertion(ObjectInverseOf(P) a b) states P(b a): the copy says it on the named property, which the rules match on,
            //while the axiom of the ontology stays as written (a read must not change what it reads, #138)
            List<OWLObjectPropertyAssertion> objPropAsns = ontology.GetAssertionAxiomsOfType<OWLObjectPropertyAssertion>()
                .Select(objPropAsn => objPropAsn.ObjectPropertyExpression is OWLObjectInverseOf objInvOf
                    ? new OWLObjectPropertyAssertion(objInvOf.ObjectProperty, objPropAsn.TargetIndividualExpression, objPropAsn.SourceIndividualExpression) { Annotations = objPropAsn.Annotations }
                    : objPropAsn)
                .ToList();

            //An inverse assertion and the direct one stating the same fact become equal once oriented: the fact counts once
            return OWLAxiomHelper.RemoveDuplicates(objPropAsns);
        }

        /// <summary>
        /// Gives the negative object property assertions of the given ontology with each ObjectInverseOf(P) assertion turned into the P assertion it states, on a copy
        /// </summary>
        internal static List<OWLNegativeObjectPropertyAssertion> CalibrateNegativeObjectAssertions(OWLOntology ontology)
        {
            //NegativeObjectPropertyAssertion(ObjectInverseOf(P) a b) denies P(b a): the copy denies it on the named property,
            //while the axiom of the ontology stays as written (a read must not change what it reads, #138)
            List<OWLNegativeObjectPropertyAssertion> negObjPropAsns = ontology.GetAssertionAxiomsOfType<OWLNegativeObjectPropertyAssertion>()
                .Select(negObjPropAsn => negObjPropAsn.ObjectPropertyExpression is OWLObjectInverseOf objInvOf
                    ? new OWLNegativeObjectPropertyAssertion(objInvOf.ObjectProperty, negObjPropAsn.TargetIndividualExpression, negObjPropAsn.SourceIndividualExpression) { Annotations = negObjPropAsn.Annotations }
                    : negObjPropAsn)
                .ToList();

            //An inverse denial and the direct one denying the same fact become equal once oriented: the denial counts once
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