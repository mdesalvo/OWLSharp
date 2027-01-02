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
using System.Linq;
using System.Xml.Linq;
using RDFSharp.Model;
using OWLSharp.Ontology;

namespace OWLSharp.Entailer
{
    /// <summary>
    /// OWLEntailmentTranslator turns the axioms of a question into goals, each with the negations that the ontology must contradict.
    /// </summary>
    internal sealed class OWLEntailmentTranslator
    {
        #region Properties
        /// <summary>
        /// The ontology with the inferences of the reasoner, which already answers for the axioms it holds
        /// </summary>
        private OWLOntology Closure { get; }

        /// <summary>
        /// What is already known of the closure
        /// </summary>
        private OWLKnowledgeContext ClosureContext { get; }

        /// <summary>
        /// The OWL2/XML of the axioms of the closure, without their annotations
        /// </summary>
        private HashSet<string> ClosureAxiomKeys { get; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a translator of questions about the ontology whose closure is known by the given context
        /// </summary>
        internal OWLEntailmentTranslator(OWLKnowledgeContext closureContext)
        {
            //Every aspect of knowledge may hold the axiom of a question, those that no refutation can prove included
            Closure = closureContext.Ontology;
            ClosureContext = closureContext;
            ClosureAxiomKeys = new HashSet<string>(
                Closure.DeclarationAxioms.Cast<OWLAxiom>()
                       .Concat(Closure.ClassAxioms)
                       .Concat(Closure.ObjectPropertyAxioms)
                       .Concat(Closure.DataPropertyAxioms)
                       .Concat(Closure.DatatypeDefinitionAxioms)
                       .Concat(Closure.KeyAxioms)
                       .Concat(Closure.AssertionAxioms)
                       .Concat(Closure.AnnotationAxioms)
                       .Select(GetAxiomKey), StringComparer.Ordinal);
        }
        #endregion

        #region Methods
        /// <summary>
        /// Gets the goals that together prove the given question
        /// </summary>
        internal List<OWLEntailmentGoal> GetGoals(OWLEntailmentQuestion question)
        {
            //An anonymous individual is the same in every axiom naming it, so those axioms can only be proven together
            List<OWLAxiom> anonymousAxioms = question.Axioms.Where(HasAnonymousIndividual).ToList();
            List<OWLEntailmentGoal> goals = GetAnonymousGoals(anonymousAxioms);

            //Any other axiom follows or not on its own
            foreach (OWLAxiom axiom in question.Axioms.Where(axiom => !HasAnonymousIndividual(axiom)))
            {
                OWLEntailmentGoal goal = new OWLEntailmentGoal(new List<OWLAxiom> { axiom });
                Negate(axiom, goal);
                goals.Add(goal);
            }
            return goals;

            #region Utilities
            //Tells whether the given axiom asserts something of an anonymous individual
            bool HasAnonymousIndividual(OWLAxiom axiom)
            {
                //Only an assertion names individuals at its top: a schema axiom has no existential variable to solve
                if (!(axiom is OWLAssertionAxiom))
                    return false;
                Stack<OWLExpression> axiomExpressions = new Stack<OWLExpression>();
                axiom.PushNestedExpressions(axiomExpressions);
                return axiomExpressions.Any(expression => expression is OWLAnonymousIndividual);
            }
            #endregion
        }

        /// <summary>
        /// Gets the OWL2/XML of the given axiom without its annotations, which do not change what it says of the domain
        /// </summary>
        private static string GetAxiomKey(OWLAxiom axiom)
        {
            //Most axioms carry no annotation, so their OWL2/XML is already the key
            if (axiom.Annotations == null || axiom.Annotations.Count == 0)
                return axiom.GetXML();

            //The serializer indents as it writes, so the annotations are taken out of the text leaving the rest as an axiom without them
            XElement axiomElement = XElement.Parse(axiom.GetXML(), LoadOptions.PreserveWhitespace);
            axiomElement.Elements().Where(element => element.Name.LocalName == "Annotation").Remove();
            return axiomElement.ToString(SaveOptions.DisableFormatting);
        }

        /// <summary>
        /// Adds to the given goal the negations of the given axiom, so that contradicting all of them proves it
        /// </summary>
        private void Negate(OWLAxiom axiom, OWLEntailmentGoal goal)
        {
            //What the ontology states or the reasoner inferred needs no proof, parts of an axiom included: each proof costs a round of reasoning
            if (ClosureAxiomKeys.Contains(GetAxiomKey(axiom)))
                return;

            //The fresh individuals x, y and z stand for arbitrary ones: what is contradicted on them is contradicted on any (Direct Semantics 2.3).
            //An axiom not listed has no negation made of assertions
            switch (axiom)
            {
                #region Assertions
                //The individual belongs to the class when it belongs to each of its conjuncts
                case OWLClassAssertion clsAsn:
                    foreach (OWLClassExpression conjunct in GetConjuncts(clsAsn.ClassExpression))
                        AddRefutation().Deny(conjunct, clsAsn.IndividualExpression);
                    break;

                //The negative assertion denies the relation
                case OWLObjectPropertyAssertion objPropAsn:
                    AddRefutation().DenyRelation(objPropAsn.ObjectPropertyExpression, objPropAsn.SourceIndividualExpression, objPropAsn.TargetIndividualExpression);
                    break;

                //The positive assertion denies the negative one
                case OWLNegativeObjectPropertyAssertion negObjPropAsn:
                    AddRefutation().Relate(negObjPropAsn.ObjectPropertyExpression, negObjPropAsn.SourceIndividualExpression, negObjPropAsn.TargetIndividualExpression);
                    break;

                //The negative assertion denies the literal
                case OWLDataPropertyAssertion dtPropAsn:
                    AddRefutation().Assertions.Add(new OWLNegativeDataPropertyAssertion(dtPropAsn.DataProperty, dtPropAsn.Literal) { IndividualExpression = dtPropAsn.IndividualExpression });
                    break;

                //The positive assertion denies the negative one
                case OWLNegativeDataPropertyAssertion negDtPropAsn:
                    AddRefutation().Assertions.Add(new OWLDataPropertyAssertion(negDtPropAsn.DataProperty, negDtPropAsn.Literal) { IndividualExpression = negDtPropAsn.IndividualExpression });
                    break;

                //Every pair of individuals must be the same: being different denies it
                case OWLSameIndividual sameIdv:
                    foreach ((OWLIndividualExpression left, OWLIndividualExpression right) in GetPairs(sameIdv.IndividualExpressions, pair => new OWLSameIndividual(pair)))
                        AddRefutation().Assertions.Add(new OWLDifferentIndividuals(new List<OWLIndividualExpression> { left, right }));
                    break;

                //Every pair of individuals must be different: being the same denies it
                case OWLDifferentIndividuals diffIdvs:
                    foreach ((OWLIndividualExpression left, OWLIndividualExpression right) in GetPairs(diffIdvs.IndividualExpressions, pair => new OWLDifferentIndividuals(pair)))
                        AddRefutation().Assertions.Add(new OWLSameIndividual(new List<OWLIndividualExpression> { left, right }));
                    break;
                #endregion

                #region Class axioms
                //Each disjunct of the subclass must be within each conjunct of the superclass: an x in the first and out of the second denies it
                case OWLSubClassOf subClassOf:
                    foreach (OWLClassExpression disjunct in GetDisjuncts(subClassOf.SubClassExpression))
                        foreach (OWLClassExpression conjunct in GetConjuncts(subClassOf.SuperClassExpression))
                        {
                            OWLEntailmentRefutation refutation = AddRefutation();
                            OWLNamedIndividual x = refutation.AddFreshIndividual();
                            refutation.Assume(disjunct, x);
                            refutation.Deny(conjunct, x);
                        }
                    break;

                //Each class within the next one and the last within the first make them all equivalent
                case OWLEquivalentClasses equivClasses:
                    for (int classIndex = 0; classIndex < equivClasses.ClassExpressions.Count; classIndex++)
                        Negate(new OWLSubClassOf(equivClasses.ClassExpressions[classIndex], equivClasses.ClassExpressions[(classIndex + 1) % equivClasses.ClassExpressions.Count]), goal);
                    break;

                //An x in both classes of a pair denies that they are disjoint
                case OWLDisjointClasses disjClasses:
                    foreach ((OWLClassExpression left, OWLClassExpression right) in GetPairs(disjClasses.ClassExpressions, pair => new OWLDisjointClasses(pair)))
                    {
                        OWLEntailmentRefutation refutation = AddRefutation();
                        OWLNamedIndividual x = refutation.AddFreshIndividual();
                        refutation.Assume(left, x);
                        refutation.Assume(right, x);
                    }
                    break;

                //A disjoint union is the equivalence with the union and the disjointness of its members (Structural Specification 9.1.4)
                case OWLDisjointUnion disjUnion:
                    Negate(new OWLEquivalentClasses(new List<OWLClassExpression> { disjUnion.ClassIRI, new OWLObjectUnionOf(disjUnion.ClassExpressions) }), goal);
                    Negate(new OWLDisjointClasses(disjUnion.ClassExpressions), goal);
                    break;
                #endregion

                #region Object property axioms
                //A path of the subproperty (one step, or those of its chain) whose ends are not related by the superproperty denies the inclusion
                case OWLSubObjectPropertyOf subObjPropOf:
                {
                    OWLEntailmentRefutation refutation = AddRefutation();
                    OWLNamedIndividual pathStart = refutation.AddFreshIndividual();
                    OWLNamedIndividual pathEnd = pathStart;
                    foreach (OWLObjectPropertyExpression step in subObjPropOf.SubObjectPropertyChain?.ObjectPropertyExpressions ?? new List<OWLObjectPropertyExpression> { subObjPropOf.SubObjectPropertyExpression })
                    {
                        OWLNamedIndividual stepEnd = refutation.AddFreshIndividual();
                        refutation.Relate(step, pathEnd, stepEnd);
                        pathEnd = stepEnd;
                    }
                    refutation.DenyRelation(subObjPropOf.SuperObjectPropertyExpression, pathStart, pathEnd);
                    break;
                }

                //Each property within the next one and the last within the first make them all equivalent
                case OWLEquivalentObjectProperties equivObjProps:
                    for (int propertyIndex = 0; propertyIndex < equivObjProps.ObjectPropertyExpressions.Count; propertyIndex++)
                        Negate(new OWLSubObjectPropertyOf(equivObjProps.ObjectPropertyExpressions[propertyIndex], equivObjProps.ObjectPropertyExpressions[(propertyIndex + 1) % equivObjProps.ObjectPropertyExpressions.Count]), goal);
                    break;

                //An x and a y related by both properties of a pair deny that they are disjoint
                case OWLDisjointObjectProperties disjObjProps:
                    foreach ((OWLObjectPropertyExpression left, OWLObjectPropertyExpression right) in GetPairs(disjObjProps.ObjectPropertyExpressions, pair => new OWLDisjointObjectProperties(pair)))
                    {
                        OWLEntailmentRefutation refutation = AddRefutation();
                        OWLNamedIndividual x = refutation.AddFreshIndividual();
                        OWLNamedIndividual y = refutation.AddFreshIndividual();
                        refutation.Relate(left, x, y);
                        refutation.Relate(right, x, y);
                    }
                    break;

                //A relation of either property without the other one backwards denies that they are inverse
                case OWLInverseObjectProperties inverseObjProps:
                    NegateInverse(inverseObjProps.LeftObjectPropertyExpression, inverseObjProps.RightObjectPropertyExpression);
                    NegateInverse(inverseObjProps.RightObjectPropertyExpression, inverseObjProps.LeftObjectPropertyExpression);
                    break;

                //A symmetric property is its own inverse
                case OWLSymmetricObjectProperty symObjProp:
                    NegateInverse(symObjProp.ObjectPropertyExpression, symObjProp.ObjectPropertyExpression);
                    break;

                //A relation holding both ways denies the asymmetry
                case OWLAsymmetricObjectProperty asymObjProp:
                {
                    OWLEntailmentRefutation refutation = AddRefutation();
                    OWLNamedIndividual x = refutation.AddFreshIndividual();
                    OWLNamedIndividual y = refutation.AddFreshIndividual();
                    refutation.Relate(asymObjProp.ObjectPropertyExpression, x, y);
                    refutation.Relate(asymObjProp.ObjectPropertyExpression, y, x);
                    break;
                }

                //An x not related to itself denies the reflexivity
                case OWLReflexiveObjectProperty reflObjProp:
                {
                    OWLEntailmentRefutation refutation = AddRefutation();
                    OWLNamedIndividual x = refutation.AddFreshIndividual();
                    refutation.DenyRelation(reflObjProp.ObjectPropertyExpression, x, x);
                    break;
                }

                //An x related to itself denies the irreflexivity
                case OWLIrreflexiveObjectProperty irreflObjProp:
                {
                    OWLEntailmentRefutation refutation = AddRefutation();
                    OWLNamedIndividual x = refutation.AddFreshIndividual();
                    refutation.Relate(irreflObjProp.ObjectPropertyExpression, x, x);
                    break;
                }

                //Transitivity is the inclusion of the property chained with itself
                case OWLTransitiveObjectProperty transObjProp:
                    Negate(new OWLSubObjectPropertyOf(new OWLObjectPropertyChain(new List<OWLObjectPropertyExpression> { transObjProp.ObjectPropertyExpression, transObjProp.ObjectPropertyExpression }),
                                                      transObjProp.ObjectPropertyExpression), goal);
                    break;

                //An x related to two different individuals denies that the property is functional
                case OWLFunctionalObjectProperty funcObjProp:
                {
                    OWLEntailmentRefutation refutation = AddRefutation();
                    OWLNamedIndividual x = refutation.AddFreshIndividual();
                    OWLNamedIndividual y = refutation.AddFreshIndividual();
                    OWLNamedIndividual z = refutation.AddFreshIndividual();
                    refutation.Relate(funcObjProp.ObjectPropertyExpression, x, y);
                    refutation.Relate(funcObjProp.ObjectPropertyExpression, x, z);
                    refutation.Assertions.Add(new OWLDifferentIndividuals(new List<OWLIndividualExpression> { y, z }));
                    break;
                }

                //Two different individuals related to the same z deny that the property is inverse functional
                case OWLInverseFunctionalObjectProperty invFuncObjProp:
                {
                    OWLEntailmentRefutation refutation = AddRefutation();
                    OWLNamedIndividual x = refutation.AddFreshIndividual();
                    OWLNamedIndividual y = refutation.AddFreshIndividual();
                    OWLNamedIndividual z = refutation.AddFreshIndividual();
                    refutation.Relate(invFuncObjProp.ObjectPropertyExpression, x, z);
                    refutation.Relate(invFuncObjProp.ObjectPropertyExpression, y, z);
                    refutation.Assertions.Add(new OWLDifferentIndividuals(new List<OWLIndividualExpression> { x, y }));
                    break;
                }

                //A relation starting out of a conjunct of the class denies the domain
                case OWLObjectPropertyDomain objPropDomain:
                    foreach (OWLClassExpression conjunct in GetConjuncts(objPropDomain.ClassExpression))
                    {
                        OWLEntailmentRefutation refutation = AddRefutation();
                        OWLNamedIndividual x = refutation.AddFreshIndividual();
                        refutation.Relate(objPropDomain.ObjectPropertyExpression, x, refutation.AddFreshIndividual());
                        refutation.Deny(conjunct, x);
                    }
                    break;

                //A relation ending out of a conjunct of the class denies the range
                case OWLObjectPropertyRange objPropRange:
                    foreach (OWLClassExpression conjunct in GetConjuncts(objPropRange.ClassExpression))
                    {
                        OWLEntailmentRefutation refutation = AddRefutation();
                        OWLNamedIndividual y = refutation.AddFreshIndividual();
                        refutation.Relate(objPropRange.ObjectPropertyExpression, refutation.AddFreshIndividual(), y);
                        refutation.Deny(conjunct, y);
                    }
                    break;
                #endregion

                #region Data property axioms
                //No literal can stand for an arbitrary one as a fresh individual does: ranges, cardinalities and enumerations would judge it
                //for what it is and report contradictions of their own. The closure answers instead, where the reasoner completed the hierarchy

                //The closure knows the superproperties of each data property, every property being within itself
                case OWLSubDataPropertyOf subDtPropOf:
                    goal.IsBeyondRefutation |= !GetIncludingProperties(subDtPropOf.SubDataProperty).Contains(subDtPropOf.SuperDataProperty.GetIRI().PatternMemberID);
                    break;

                //Each property within the next one and the last within the first make them all equivalent
                case OWLEquivalentDataProperties equivDtProps:
                    for (int propertyIndex = 0; propertyIndex < equivDtProps.DataProperties.Count; propertyIndex++)
                        goal.IsBeyondRefutation |= !GetIncludingProperties(equivDtProps.DataProperties[propertyIndex])
                            .Contains(equivDtProps.DataProperties[(propertyIndex + 1) % equivDtProps.DataProperties.Count].GetIRI().PatternMemberID);
                    break;

                //The closure knows the disjointness of each pair
                case OWLDisjointDataProperties disjDtProps:
                    goal.IsBeyondRefutation |= GetPairs(disjDtProps.DataProperties, pair => new OWLDisjointDataProperties(pair)).Any(pair => !Closure.CheckAreDisjointDataProperties(pair.Left, pair.Right));
                    break;

                //A property within a functional one cannot give more literals than it
                case OWLFunctionalDataProperty funcDtProp:
                {
                    HashSet<long> includingPropertyIDs = GetIncludingProperties(funcDtProp.DataProperty);
                    goal.IsBeyondRefutation |= !Closure.GetDataPropertyAxiomsOfType<OWLFunctionalDataProperty>().Any(knownAxiom => includingPropertyIDs.Contains(knownAxiom.DataProperty.GetIRI().PatternMemberID));
                    break;
                }

                //Having some literal and belonging to every known domain, an x out of a conjunct of the class denies the domain
                case OWLDataPropertyDomain dtPropDomain:
                {
                    HashSet<long> includingPropertyIDs = GetIncludingProperties(dtPropDomain.DataProperty);
                    List<OWLDataPropertyDomain> knownDomains = Closure.GetDataPropertyAxiomsOfType<OWLDataPropertyDomain>().Where(domain => includingPropertyIDs.Contains(domain.DataProperty.GetIRI().PatternMemberID)).ToList();
                    foreach (OWLClassExpression conjunct in GetConjuncts(dtPropDomain.ClassExpression))
                    {
                        OWLEntailmentRefutation refutation = AddRefutation();
                        OWLNamedIndividual x = refutation.AddFreshIndividual();
                        refutation.Assume(new OWLDataSomeValuesFrom(dtPropDomain.DataProperty, RDFVocabulary.RDFS.LITERAL.ToEntity<OWLDatatype>()), x);
                        knownDomains.ForEach(knownDomain => refutation.Assume(knownDomain.ClassExpression, x));
                        refutation.Deny(conjunct, x);
                    }
                    break;
                }

                //The literals allowed by all the known ranges must be within the given one
                case OWLDataPropertyRange dtPropRange:
                {
                    HashSet<long> includingPropertyIDs = GetIncludingProperties(dtPropRange.DataProperty);
                    goal.IsBeyondRefutation |= !AreKnownRangesWithin(dtPropRange.DataRangeExpression,
                        Closure.GetDataPropertyAxiomsOfType<OWLDataPropertyRange>().Where(range => includingPropertyIDs.Contains(range.DataProperty.GetIRI().PatternMemberID)).Select(range => range.DataRangeExpression));
                    break;
                }
                #endregion

                //Two different individuals of the class sharing a filler for each property deny the key; literals cannot be shared without choosing one
                case OWLHasKey hasKey when (hasKey.DataProperties?.Count ?? 0) == 0:
                {
                    OWLEntailmentRefutation refutation = AddRefutation();
                    OWLNamedIndividual x = refutation.AddFreshIndividual();
                    OWLNamedIndividual y = refutation.AddFreshIndividual();
                    refutation.Assume(hasKey.ClassExpression, x);
                    refutation.Assume(hasKey.ClassExpression, y);
                    foreach (OWLObjectPropertyExpression keyProperty in hasKey.ObjectPropertyExpressions)
                    {
                        OWLNamedIndividual z = refutation.AddFreshIndividual();
                        refutation.Relate(keyProperty, x, z);
                        refutation.Relate(keyProperty, y, z);
                    }
                    refutation.Assertions.Add(new OWLDifferentIndividuals(new List<OWLIndividualExpression> { x, y }));

                    //A key binds only named individuals (Direct Semantics 2.3.5), so the arbitrary ones it is tried on are named as well
                    refutation.HasNamedFreshIndividuals = true;
                    break;
                }

                //Declarations, annotations and datatype definitions hold only when the closure has them
                default:
                    goal.IsBeyondRefutation = true;
                    break;
            }

            #region Utilities
            //Adds to the goal a negation to be stated
            OWLEntailmentRefutation AddRefutation()
            {
                OWLEntailmentRefutation refutation = new OWLEntailmentRefutation();
                goal.Refutations.Add(refutation);
                return refutation;
            }

            //Denies that each relation of the first property is one of the second property backwards
            void NegateInverse(OWLObjectPropertyExpression objPropExpr, OWLObjectPropertyExpression inverseObjPropExpr)
            {
                OWLEntailmentRefutation refutation = AddRefutation();
                OWLNamedIndividual x = refutation.AddFreshIndividual();
                OWLNamedIndividual y = refutation.AddFreshIndividual();
                refutation.Relate(objPropExpr, x, y);
                refutation.DenyRelation(inverseObjPropExpr, y, x);
            }

            //Gives the identities of the data properties that the closure knows to include the given one, which includes itself
            HashSet<long> GetIncludingProperties(OWLDataProperty dtProp)
                => new HashSet<long>(Closure.GetSuperDataPropertiesOf(dtProp).Concat(Closure.GetEquivalentDataProperties(dtProp)).Append(dtProp)
                                            .Select(includingDtProp => includingDtProp.GetIRI().PatternMemberID));

            //Gives the pairs of members that the closure does not already hold, in either order, as the given kind of axiom
            IEnumerable<(T Left, T Right)> GetPairs<T>(List<T> members, Func<List<T>, OWLAxiom> buildPairAxiom)
                => members.SelectMany((left, leftIndex) => members.Skip(leftIndex + 1).Select(right => (left, right)))
                          .Where(pair => !ClosureAxiomKeys.Contains(GetAxiomKey(buildPairAxiom(new List<T> { pair.left, pair.right })))
                                          && !ClosureAxiomKeys.Contains(GetAxiomKey(buildPairAxiom(new List<T> { pair.right, pair.left }))));
            #endregion
        }

        /// <summary>
        /// Gets the goals proving the given assertions on anonymous individuals, rolled up into class expressions
        /// </summary>
        private List<OWLEntailmentGoal> GetAnonymousGoals(List<OWLAxiom> anonymousAxioms)
        {
            //Each anonymous individual collects what the question says of it, together with its relations to the other anonymous ones
            List<OWLEntailmentGoal> goals = new List<OWLEntailmentGoal>();
            Dictionary<string, AnonymousVariable> variables = new Dictionary<string, AnonymousVariable>(StringComparer.Ordinal);
            foreach (OWLAxiom axiom in anonymousAxioms)
            {
                switch (axiom)
                {
                    //The variable belongs to the class
                    case OWLClassAssertion clsAsn:
                        GetVariable(clsAsn.IndividualExpression, axiom).Conditions.Add(clsAsn.ClassExpression);
                        break;

                    //The variable has the literal
                    case OWLDataPropertyAssertion dtPropAsn:
                        GetVariable(dtPropAsn.IndividualExpression, axiom).Conditions.Add(new OWLDataHasValue(dtPropAsn.DataProperty, dtPropAsn.Literal));
                        break;

                    //The variable is related to itself
                    case OWLObjectPropertyAssertion objPropAsn when objPropAsn.SourceIndividualExpression.GetIRI().Equals(objPropAsn.TargetIndividualExpression.GetIRI()):
                        GetVariable(objPropAsn.SourceIndividualExpression, axiom).Conditions.Add(new OWLObjectHasSelf(objPropAsn.ObjectPropertyExpression));
                        break;

                    //A named individual reaches the variable through the property
                    case OWLObjectPropertyAssertion objPropAsn when objPropAsn.SourceIndividualExpression is OWLNamedIndividual:
                        GetVariable(objPropAsn.TargetIndividualExpression, axiom).NamedNeighbours.Add((objPropAsn.SourceIndividualExpression, objPropAsn.ObjectPropertyExpression));
                        break;

                    //A named individual reaches the variable through the inverse of the property
                    case OWLObjectPropertyAssertion objPropAsn when objPropAsn.TargetIndividualExpression is OWLNamedIndividual:
                        GetVariable(objPropAsn.SourceIndividualExpression, axiom).NamedNeighbours.Add((objPropAsn.TargetIndividualExpression, GetInverse(objPropAsn.ObjectPropertyExpression)));
                        break;

                    //Two variables are related
                    case OWLObjectPropertyAssertion objPropAsn:
                        AnonymousVariable sourceVariable = GetVariable(objPropAsn.SourceIndividualExpression, axiom);
                        AnonymousVariable targetVariable = GetVariable(objPropAsn.TargetIndividualExpression, axiom);
                        sourceVariable.Relations.Add((objPropAsn.ObjectPropertyExpression, targetVariable));
                        targetVariable.Relations.Add((GetInverse(objPropAsn.ObjectPropertyExpression), sourceVariable));
                        break;

                    //OWL 2 DL forbids anonymous individuals in the other assertions (Structural Specification 11.2)
                    default:
                        goals.Add(new OWLEntailmentGoal(new List<OWLAxiom> { axiom }) { IsBeyondRefutation = true });
                        break;
                }
            }

            //The variables form trees that are folded from the leaves: what is asked of a leaf becomes an existential restriction of the variable it hangs from.
            //Trees reached by a named individual are best rooted in the variable it reaches, so that one is folded only when no other leaf is left
            Queue<AnonymousVariable> freeLeaves = new Queue<AnonymousVariable>(variables.Values.Where(variable => variable.Relations.Count == 1 && variable.NamedNeighbours.Count == 0));
            Queue<AnonymousVariable> reachedLeaves = new Queue<AnonymousVariable>(variables.Values.Where(variable => variable.Relations.Count == 1 && variable.NamedNeighbours.Count > 0));
            while (freeLeaves.Count + reachedLeaves.Count > 0)
            {
                //The last two variables of a tree are both leaves: once one is folded, the other is the root and has nothing to hang from
                AnonymousVariable leaf = freeLeaves.Count > 0 ? freeLeaves.Dequeue() : reachedLeaves.Dequeue();
                if (leaf.Relations.Count == 0)
                    continue;

                //The leaf is folded into the variable at the other end of its only relation
                (OWLObjectPropertyExpression property, AnonymousVariable parentVariable) = leaf.Relations[0];
                parentVariable.Conditions.Add(new OWLObjectSomeValuesFrom(GetInverse(property), GetDescription(leaf, 0)));
                parentVariable.Axioms.AddRange(leaf.Axioms);
                parentVariable.Relations.RemoveAll(relation => relation.Variable == leaf);
                variables.Remove(leaf.IRI);

                //Without the leaf, its parent may have become a leaf in turn
                if (parentVariable.Relations.Count == 1)
                    (parentVariable.NamedNeighbours.Count == 0 ? freeLeaves : reachedLeaves).Enqueue(parentVariable);
            }

            //Variables still related form a ring, which has no equivalent class expression: OWL 2 DL forbids it for this reason
            foreach (AnonymousVariable ringVariable in variables.Values.Where(variable => variable.Relations.Count > 0).ToList())
            {
                goals.Add(new OWLEntailmentGoal(ringVariable.Axioms.Distinct().ToList()) { IsBeyondRefutation = true });
                variables.Remove(ringVariable.IRI);
            }

            //Each variable left holds all that its tree asks
            foreach (AnonymousVariable rootVariable in variables.Values)
            {
                OWLEntailmentGoal goal = new OWLEntailmentGoal(rootVariable.Axioms.Distinct().ToList());
                goals.Add(goal);

                //A named individual reaching the tree must have such a filler, which is a question about it alone
                if (rootVariable.NamedNeighbours.Count > 0)
                {
                    (OWLIndividualExpression neighbour, OWLObjectPropertyExpression property) = rootVariable.NamedNeighbours[0];
                    Negate(new OWLClassAssertion(new OWLObjectSomeValuesFrom(property, GetDescription(rootVariable, 1))) { IndividualExpression = neighbour }, goal);
                    continue;
                }

                //The domain is never empty (Direct Semantics 2.2), so asking for some individual and nothing more of it always holds
                OWLClassExpression rootDescription = GetDescription(rootVariable, 0);
                if (IsThing(rootDescription))
                    continue;

                //A single known member settles the question, without denying the description to every individual
                if (Closure.GetIndividualsOf(rootDescription, false, ClosureContext).Count > 0)
                    continue;

                //Nobody answers the description when no individual does, neither those of the ontology nor an arbitrary one
                OWLEntailmentRefutation refutation = new OWLEntailmentRefutation();
                foreach (OWLIndividualExpression idvExpr in ClosureContext.Individuals)
                    refutation.Deny(rootDescription, idvExpr);
                refutation.Deny(rootDescription, refutation.AddFreshIndividual());
                goal.Refutations.Add(refutation);
            }
            return goals;

            #region Utilities
            //Gives the variable of the given anonymous individual, which the given axiom speaks of
            AnonymousVariable GetVariable(OWLIndividualExpression anonymousIdvExpr, OWLAxiom axiom)
            {
                string anonymousIdvIRI = anonymousIdvExpr.GetIRI().ToString();
                if (!variables.TryGetValue(anonymousIdvIRI, out AnonymousVariable variable))
                {
                    variable = new AnonymousVariable(anonymousIdvIRI);
                    variables.Add(anonymousIdvIRI, variable);
                }
                variable.Axioms.Add(axiom);
                return variable;
            }

            //Gives the class expression saying all that is asked of the given variable, but for its first named neighbours
            OWLClassExpression GetDescription(AnonymousVariable variable, int skippedNeighbours)
            {
                //Being a thing asks nothing, while a named neighbour is a value that the variable has through the inverse property
                List<OWLClassExpression> conditions = variable.Conditions.Where(condition => !IsThing(condition))
                    .Concat(variable.NamedNeighbours.Skip(skippedNeighbours).Select(neighbour => new OWLObjectHasValue(GetInverse(neighbour.Property), neighbour.Individual)))
                    .ToList();

                //An intersection needs at least two operands
                return conditions.Count == 0 ? RDFVocabulary.OWL.THING.ToEntity<OWLClass>()
                     : conditions.Count == 1 ? conditions[0]
                     : new OWLObjectIntersectionOf(conditions);
            }

            //Gives the property expression reading the given one backwards
            OWLObjectPropertyExpression GetInverse(OWLObjectPropertyExpression objPropExpr)
                => objPropExpr is OWLObjectInverseOf objInverseOf ? (OWLObjectPropertyExpression)objInverseOf.ObjectProperty : new OWLObjectInverseOf((OWLObjectProperty)objPropExpr);

            //Tells whether the given class expression is owl:Thing
            bool IsThing(OWLClassExpression clsExpr)
                => clsExpr.IsClass && clsExpr.GetIRI().Equals(RDFVocabulary.OWL.THING);
            #endregion
        }

        /// <summary>
        /// Gets the class expressions whose intersection is the given one, each to be proven on its own
        /// </summary>
        private static List<OWLClassExpression> GetConjuncts(OWLClassExpression clsExpr)
        {
            //The denial of a whole conjunction would leave open which part fails, an alternative that no rule explores
            switch (clsExpr)
            {
                //An intersection is the conjunction of its operands
                case OWLObjectIntersectionOf objIntersectionOf:
                    return objIntersectionOf.ClassExpressions.SelectMany(GetConjuncts).ToList();

                //An exact cardinality is a minimum together with a maximum
                case OWLObjectExactCardinality objExactCardinality:
                {
                    uint cardinality = OWLEntailmentRefutation.GetCardinality(objExactCardinality.Cardinality);
                    return objExactCardinality.ClassExpression == null
                        ? new List<OWLClassExpression> { new OWLObjectMinCardinality(objExactCardinality.ObjectPropertyExpression, cardinality), new OWLObjectMaxCardinality(objExactCardinality.ObjectPropertyExpression, cardinality) }
                        : new List<OWLClassExpression> { new OWLObjectMinCardinality(objExactCardinality.ObjectPropertyExpression, cardinality, objExactCardinality.ClassExpression),
                                                         new OWLObjectMaxCardinality(objExactCardinality.ObjectPropertyExpression, cardinality, objExactCardinality.ClassExpression) };
                }

                //Any other class expression is proven as a whole: the data exact cardinality too, whose literals cannot be made up
                default:
                    return new List<OWLClassExpression> { clsExpr };
            }
        }

        /// <summary>
        /// Gets the class expressions whose union is the given one, each to be assumed on its own
        /// </summary>
        private static List<OWLClassExpression> GetDisjuncts(OWLClassExpression clsExpr)
            //Assuming a whole union would leave open which operand holds, an alternative that no rule explores
            => clsExpr is OWLObjectUnionOf objUnionOf ? objUnionOf.ClassExpressions.SelectMany(GetDisjuncts).ToList() : new List<OWLClassExpression> { clsExpr };

        /// <summary>
        /// Checks whether the integers allowed by all the given known ranges are within the given data range
        /// </summary>
        private static bool AreKnownRangesWithin(OWLDataRangeExpression dataRange, IEnumerable<OWLDataRangeExpression> knownRanges)
        {
            //Every literal is in rdfs:Literal, whatever is known of the property
            if (dataRange.IsDatatype && dataRange.GetIRI().Equals(RDFVocabulary.RDFS.LITERAL))
                return true;

            //Only the integer datatypes are compared, which are intervals of one value space: the other ranges can only narrow the known ones
            List<(decimal Min, decimal Max)> knownIntervals = knownRanges.Select(GetIntegerIntervalOf).Where(interval => interval.HasValue).Select(interval => interval.Value).ToList();
            (decimal Min, decimal Max)? dataRangeInterval = GetIntegerIntervalOf(dataRange);
            if (knownIntervals.Count == 0 || dataRangeInterval == null)
                return false;

            //The property gives the integers common to every known interval: when there are none, it gives no literal and any range holds
            decimal knownMin = knownIntervals.Max(interval => interval.Min);
            decimal knownMax = knownIntervals.Min(interval => interval.Max);
            return knownMin > knownMax || (knownMin >= dataRangeInterval.Value.Min && knownMax <= dataRangeInterval.Value.Max);
        }

        /// <summary>
        /// Gives the bounds of the given integer datatype (XSD 1.1 Part 2, 3.4), null for any other data range
        /// </summary>
        /// <remarks>The limits of decimal stand for the missing bounds, being beyond those of every bounded datatype.</remarks>
        internal static (decimal Min, decimal Max)? GetIntegerIntervalOf(OWLDataRangeExpression dataRangeExpression)
        {
            //Only datatypes are searched: a restriction or an enumeration is not an integer datatype
            if (!dataRangeExpression.IsDatatype)
                return null;

            //Each integer datatype tells by itself its interval
            switch (dataRangeExpression.GetIRI().ToString().GetEnumFromDatatype())
            {
                case RDFModelEnums.RDFDatatypes.XSD_INTEGER:
                    return (decimal.MinValue, decimal.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_NONNEGATIVEINTEGER:
                    return (0, decimal.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_POSITIVEINTEGER:
                    return (1, decimal.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_NONPOSITIVEINTEGER:
                    return (decimal.MinValue, 0);
                case RDFModelEnums.RDFDatatypes.XSD_NEGATIVEINTEGER:
                    return (decimal.MinValue, -1);
                case RDFModelEnums.RDFDatatypes.XSD_LONG:
                    return (long.MinValue, long.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_INT:
                    return (int.MinValue, int.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_SHORT:
                    return (short.MinValue, short.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_BYTE:
                    return (sbyte.MinValue, sbyte.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDLONG:
                    return (0, ulong.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDINT:
                    return (0, uint.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDSHORT:
                    return (0, ushort.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDBYTE:
                    return (0, byte.MaxValue);
                //Any other datatype is not an interval of integers
                default:
                    return null;
            }
        }
        #endregion

        #region Types
        /// <summary>
        /// An anonymous individual of the question with all that the question says of it.
        /// </summary>
        private sealed class AnonymousVariable
        {
            //The blank node that the axioms of the question share
            internal string IRI { get; }

            //The axioms speaking of the variable, reported together when it cannot be solved
            internal List<OWLAxiom> Axioms { get; } = new List<OWLAxiom>();

            //The class expressions that the variable must belong to
            internal List<OWLClassExpression> Conditions { get; } = new List<OWLClassExpression>();

            //The other variables related to this one, each with the property leading from this one to it
            internal List<(OWLObjectPropertyExpression Property, AnonymousVariable Variable)> Relations { get; } = new List<(OWLObjectPropertyExpression, AnonymousVariable)>();

            //The named individuals related to the variable, each with the property leading from it to the variable
            internal List<(OWLIndividualExpression Individual, OWLObjectPropertyExpression Property)> NamedNeighbours { get; } = new List<(OWLIndividualExpression, OWLObjectPropertyExpression)>();

            /// <summary>
            /// Builds the variable of the anonymous individual having the given IRI
            /// </summary>
            internal AnonymousVariable(string iri)
                => IRI = iri;
        }
        #endregion
    }
}