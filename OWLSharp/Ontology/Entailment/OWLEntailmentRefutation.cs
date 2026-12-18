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
    /// OWLEntailmentRefutation is a negation of an entailment goal, written as assertions that the ontology is expected to contradict.
    /// </summary>
    internal sealed class OWLEntailmentRefutation
    {
        #region Properties
        /// <summary>
        /// The assertions stating the negation
        /// </summary>
        internal List<OWLAssertionAxiom> Assertions { get; } = new List<OWLAssertionAxiom>();

        /// <summary>
        /// The IRIs of the individuals that the negation talks about, the only ones where a contradiction is looked for and fillers are created
        /// </summary>
        internal HashSet<string> Individuals { get; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// The rounds of fillers worth creating: one for each level of restrictions that the goal nests, at least one for those of the ontology
        /// </summary>
        internal int FillerRounds { get; private set; } = 1;

        /// <summary>
        /// Indicates that the negation introduces individuals that the ontology does not know
        /// </summary>
        internal bool HasFreshIndividuals { get; private set; }

        /// <summary>
        /// Indicates that the fresh individuals stand for named ones, as those of a HasKey axiom do
        /// </summary>
        internal bool HasNamedFreshIndividuals { get; set; }
        #endregion

        #region Fields
        //The validator proves fillers pairwise different up to this number (one beyond its bound of 3): more of them would prove nothing
        private const uint maxFillersPerRestriction = 4;

        //The restrictions that already got their fillers, by individual and structure: the same one comes back at each round
        private readonly HashSet<string> filledRestrictions = new HashSet<string>(StringComparer.Ordinal);

        //The class expressions stating each denial, by the identity of the denied one: the same denial may concern every individual of the ontology
        private readonly Dictionary<long, List<OWLClassExpression>> denials = new Dictionary<long, List<OWLClassExpression>>();
        #endregion

        #region Methods
        /// <summary>
        /// Introduces an individual that the ontology does not know, standing for an arbitrary one
        /// </summary>
        internal OWLNamedIndividual AddFreshIndividual()
        {
            //Nothing but the assertions of the refutation may speak of the individual, so its name must occur nowhere else
            HasFreshIndividuals = true;
            OWLNamedIndividual freshIndividual = new OWLNamedIndividual(new RDFResource($"urn:uuid:{Guid.NewGuid()}"));

            //What the ontology says of everything, such as SubClassOf(owl:Thing,C), reaches the individual only if it is asserted to be a thing
            Assertions.Add(new OWLClassAssertion(RDFVocabulary.OWL.THING.ToEntity<OWLClass>(), freshIndividual));
            return freshIndividual;
        }

        /// <summary>
        /// States that the given individual belongs to the given class expression
        /// </summary>
        internal void Assume(OWLClassExpression clsExpr, OWLIndividualExpression idvExpr)
        {
            //The individual joins those under observation, with the levels of fillers that the expression calls for
            Observe(clsExpr, idvExpr);
            Assertions.Add(new OWLClassAssertion(clsExpr) { IndividualExpression = idvExpr });

            //A member of an intersection belongs to each operand, which the rules read only when it is asserted on its own
            if (clsExpr is OWLObjectIntersectionOf objIntersectionOf)
                objIntersectionOf.ClassExpressions.ForEach(operand => Assume(operand, idvExpr));
        }

        /// <summary>
        /// States that the given individual does not belong to the given class expression
        /// </summary>
        internal void Deny(OWLClassExpression clsExpr, OWLIndividualExpression idvExpr)
        {
            //The individual joins those under observation, with the levels of fillers that the expression calls for
            Observe(clsExpr, idvExpr);
            foreach (OWLClassExpression denialClsExpr in GetDenials(clsExpr))
                Assertions.Add(new OWLClassAssertion(denialClsExpr) { IndividualExpression = idvExpr });

            //The same denial is also stated on the relations of the individual, where the rules read it at once (Direct Semantics 2.2.3):
            //the expressions not listed say nothing of them that is free of alternatives
            switch (clsExpr)
            {
                //Out of a complement means in the complemented class
                case OWLObjectComplementOf objComplementOf:
                    Assume(objComplementOf.ClassExpression, idvExpr);
                    break;

                //Out of a union means out of each operand
                case OWLObjectUnionOf objUnionOf:
                    objUnionOf.ClassExpressions.ForEach(operand => Deny(operand, idvExpr));
                    break;

                //Out of an enumeration means different from each of its individuals
                case OWLObjectOneOf objOneOf:
                    foreach (OWLIndividualExpression enumeratedIdvExpr in objOneOf.IndividualExpressions)
                        Assertions.Add(new OWLDifferentIndividuals(new List<OWLIndividualExpression> { idvExpr, enumeratedIdvExpr }));
                    break;

                //Out of a universal restriction means having a filler out of its class
                case OWLObjectAllValuesFrom objAllValuesFrom:
                    OWLNamedIndividual outerFiller = AddFreshIndividual();
                    Relate(objAllValuesFrom.ObjectPropertyExpression, idvExpr, outerFiller);
                    Deny(objAllValuesFrom.ClassExpression, outerFiller);
                    break;

                //Out of a value restriction means not related to its individual
                case OWLObjectHasValue objHasValue:
                    DenyRelation(objHasValue.ObjectPropertyExpression, idvExpr, objHasValue.IndividualExpression);
                    break;

                //Out of a self restriction means not related to itself
                case OWLObjectHasSelf objHasSelf:
                    DenyRelation(objHasSelf.ObjectPropertyExpression, idvExpr, idvExpr);
                    break;

                //Out of a data value restriction means not having its literal
                case OWLDataHasValue dtHasValue:
                    Assertions.Add(new OWLNegativeDataPropertyAssertion(dtHasValue.DataProperty, dtHasValue.Literal) { IndividualExpression = idvExpr });
                    break;
            }
        }

        /// <summary>
        /// States that the given individuals are related by the given object property expression
        /// </summary>
        internal void Relate(OWLObjectPropertyExpression objPropExpr, OWLIndividualExpression sourceIdvExpr, OWLIndividualExpression targetIdvExpr)
        {
            //What the ontology says of the relation may contradict either end of it
            Individuals.Add(sourceIdvExpr.GetIRI().ToString());
            Individuals.Add(targetIdvExpr.GetIRI().ToString());
            Assertions.Add(new OWLObjectPropertyAssertion(objPropExpr, sourceIdvExpr, targetIdvExpr));
        }

        /// <summary>
        /// States that the given individuals are not related by the given object property expression
        /// </summary>
        internal void DenyRelation(OWLObjectPropertyExpression objPropExpr, OWLIndividualExpression sourceIdvExpr, OWLIndividualExpression targetIdvExpr)
        {
            //What the ontology says of the relation may contradict either end of it
            Individuals.Add(sourceIdvExpr.GetIRI().ToString());
            Individuals.Add(targetIdvExpr.GetIRI().ToString());
            Assertions.Add(new OWLNegativeObjectPropertyAssertion(objPropExpr, sourceIdvExpr, targetIdvExpr));
        }

        /// <summary>
        /// Adds to the given ontology the fillers that its restrictions require for the individuals of the refutation, telling whether any was missing
        /// </summary>
        internal bool AddFillers(OWLOntology ontology)
        {
            //The memberships are read before adding any: those of the new fillers wait for the next round, which keeps the rounds bounded
            List<OWLAssertionAxiom> fillerAssertions = new List<OWLAssertionAxiom>();
            foreach (OWLClassAssertion clsAsn in ontology.GetAssertionAxiomsOfType<OWLClassAssertion>().Where(asn => Individuals.Contains(asn.IndividualExpression.GetIRI().ToString())).ToList())
            {
                //A restriction may be written inside an intersection, whose operands all bind the individual
                Stack<OWLClassExpression> pendingClsExprs = new Stack<OWLClassExpression>();
                pendingClsExprs.Push(clsAsn.ClassExpression);
                while (pendingClsExprs.Count > 0)
                {
                    //A restriction met at an earlier round already has its fillers
                    OWLClassExpression clsExpr = pendingClsExprs.Pop();
                    if (clsExpr.IsClass || !filledRestrictions.Add($"{clsAsn.IndividualExpression.GetIRI()} {clsExpr.GetXML()}"))
                        continue;

                    //Only the expressions requiring fillers are opened: the others either bind the fillers found or leave alternatives
                    switch (clsExpr)
                    {
                        //Each operand is asserted on its own, so that the rules read also those requiring no filler
                        case OWLObjectIntersectionOf objIntersectionOf:
                            foreach (OWLClassExpression operand in objIntersectionOf.ClassExpressions)
                            {
                                fillerAssertions.Add(new OWLClassAssertion(operand) { IndividualExpression = clsAsn.IndividualExpression });
                                pendingClsExprs.Push(operand);
                            }
                            break;

                        //The existential restriction requires one filler
                        case OWLObjectSomeValuesFrom objSomeValuesFrom:
                            CreateFillers(objSomeValuesFrom.ObjectPropertyExpression, objSomeValuesFrom.ClassExpression, 1, clsAsn.IndividualExpression);
                            break;

                        //The minimum cardinality requires as many different fillers
                        case OWLObjectMinCardinality objMinCardinality:
                            CreateFillers(objMinCardinality.ObjectPropertyExpression, objMinCardinality.ClassExpression, GetCardinality(objMinCardinality.Cardinality), clsAsn.IndividualExpression);
                            break;

                        //The exact cardinality requires them as well: its upper bound is left to the validator
                        case OWLObjectExactCardinality objExactCardinality:
                            CreateFillers(objExactCardinality.ObjectPropertyExpression, objExactCardinality.ClassExpression, GetCardinality(objExactCardinality.Cardinality), clsAsn.IndividualExpression);
                            break;
                    }
                }
            }

            //With nothing new to say, another round of reasoning would find what the last one did
            ontology.AssertionAxioms.AddRange(fillerAssertions);
            return fillerAssertions.Count > 0;

            #region Utilities
            //Relates the given individual to as many different fresh fillers of the given class
            void CreateFillers(OWLObjectPropertyExpression objPropExpr, OWLClassExpression fillerClsExpr, uint fillersCount, OWLIndividualExpression idvExpr)
            {
                //Fewer fillers than required are still implied by the restriction, so the cut proves nothing false
                List<OWLIndividualExpression> fillers = new List<OWLIndividualExpression>();
                for (uint fillerIndex = 0; fillerIndex < Math.Min(fillersCount, maxFillersPerRestriction); fillerIndex++)
                {
                    //The filler is under observation from now on: the contradiction may show on it and not on the individual of the goal
                    OWLNamedIndividual filler = AddFreshIndividual();
                    Individuals.Add(filler.GetIRI().ToString());
                    fillers.Add(filler);
                    fillerAssertions.Add(new OWLObjectPropertyAssertion(objPropExpr, idvExpr, filler));

                    //A qualified restriction also tells the class of the filler
                    if (fillerClsExpr != null)
                        fillerAssertions.Add(new OWLClassAssertion(fillerClsExpr, filler));
                }

                //Without being declared different, the fillers could turn out to be the same individual and count as one
                if (fillers.Count > 1)
                    fillerAssertions.Add(new OWLDifferentIndividuals(fillers));
            }
            #endregion
        }

        /// <summary>
        /// Gets the class expressions that an individual out of the given one belongs to
        /// </summary>
        private List<OWLClassExpression> GetDenials(OWLClassExpression clsExpr)
        {
            //The rules work each expression out once by its identity, so every individual out of the same one gets the same denials
            long clsExprID = clsExpr.GetIRI().PatternMemberID;
            if (denials.TryGetValue(clsExprID, out List<OWLClassExpression> denialClsExprs))
                return denialClsExprs;

            //The complement always states the denial: it clashes with a membership that the rules find as it is written
            denialClsExprs = new List<OWLClassExpression> { GetNegation(clsExpr) };
            denials.Add(clsExprID, denialClsExprs);

            //A restriction is also denied by the opposite one, which the rules propagate to the fillers and the validator counts:
            //the expressions not listed have no opposite of their own
            switch (clsExpr)
            {
                //Out of an existential restriction means having every filler out of its class
                case OWLObjectSomeValuesFrom objSomeValuesFrom:
                    denialClsExprs.Add(new OWLObjectAllValuesFrom(objSomeValuesFrom.ObjectPropertyExpression, GetNegation(objSomeValuesFrom.ClassExpression)));
                    break;

                //Below a minimum of one means having no filler at all in its class, as for the existential restriction
                case OWLObjectMinCardinality objMinCardinality when GetCardinality(objMinCardinality.Cardinality) == 1:
                    denialClsExprs.Add(new OWLObjectAllValuesFrom(objMinCardinality.ObjectPropertyExpression,
                        GetNegation(objMinCardinality.ClassExpression ?? RDFVocabulary.OWL.THING.ToEntity<OWLClass>())));
                    break;

                //Below a minimum of N means within a maximum of N-1 (nobody is below zero: the complement alone states that absurdity)
                case OWLObjectMinCardinality objMinCardinality when GetCardinality(objMinCardinality.Cardinality) > 1:
                    uint objUpperBound = GetCardinality(objMinCardinality.Cardinality) - 1;
                    denialClsExprs.Add(objMinCardinality.ClassExpression == null
                        ? new OWLObjectMaxCardinality(objMinCardinality.ObjectPropertyExpression, objUpperBound)
                        : new OWLObjectMaxCardinality(objMinCardinality.ObjectPropertyExpression, objUpperBound, objMinCardinality.ClassExpression));
                    break;

                //Beyond a maximum of N means reaching a minimum of N+1
                case OWLObjectMaxCardinality objMaxCardinality:
                    uint objLowerBound = GetCardinality(objMaxCardinality.Cardinality) + 1;
                    denialClsExprs.Add(objMaxCardinality.ClassExpression == null
                        ? new OWLObjectMinCardinality(objMaxCardinality.ObjectPropertyExpression, objLowerBound)
                        : new OWLObjectMinCardinality(objMaxCardinality.ObjectPropertyExpression, objLowerBound, objMaxCardinality.ClassExpression));
                    break;

                //Out of a data existential restriction means having no literal in its range
                case OWLDataSomeValuesFrom dtSomeValuesFrom:
                    denialClsExprs.Add(new OWLDataMaxCardinality(dtSomeValuesFrom.DataProperty, 0, dtSomeValuesFrom.DataRangeExpression));
                    break;

                //Below a data minimum of N means within a maximum of N-1, as for the object one
                case OWLDataMinCardinality dtMinCardinality when GetCardinality(dtMinCardinality.Cardinality) > 0:
                    uint dtUpperBound = GetCardinality(dtMinCardinality.Cardinality) - 1;
                    denialClsExprs.Add(dtMinCardinality.DataRangeExpression == null
                        ? new OWLDataMaxCardinality(dtMinCardinality.DataProperty, dtUpperBound)
                        : new OWLDataMaxCardinality(dtMinCardinality.DataProperty, dtUpperBound, dtMinCardinality.DataRangeExpression));
                    break;
            }
            return denialClsExprs;
        }

        /// <summary>
        /// Gets the class expression holding exactly the individuals out of the given one
        /// </summary>
        internal static OWLClassExpression GetNegation(OWLClassExpression clsExpr)
        {
            switch (clsExpr)
            {
                //A double complement is the class itself
                case OWLObjectComplementOf objComplementOf:
                    return objComplementOf.ClassExpression;

                //Nobody is out of owl:Thing, which the validator reads on owl:Nothing
                case OWLClass cls when cls.GetIRI().Equals(RDFVocabulary.OWL.THING):
                    return RDFVocabulary.OWL.NOTHING.ToEntity<OWLClass>();

                //Everybody is out of owl:Nothing
                case OWLClass cls when cls.GetIRI().Equals(RDFVocabulary.OWL.NOTHING):
                    return RDFVocabulary.OWL.THING.ToEntity<OWLClass>();

                //Any other class expression is negated by its complement
                default:
                    return new OWLObjectComplementOf(clsExpr);
            }
        }

        /// <summary>
        /// Gets the number written in a cardinality restriction
        /// </summary>
        internal static uint GetCardinality(string cardinality)
            => uint.Parse(cardinality, CultureInfo.InvariantCulture);

        /// <summary>
        /// Checks whether the given expression asks somewhere for more than one filler
        /// </summary>
        internal static bool CountsFillers(OWLExpression expression)
        {
            //An unqualified cardinality has no filler class to open
            if (expression == null)
                return false;

            //Evaluating such a minimum counts fillers that could be the same individual, which proves nothing without a unique name assumption:
            //its denial as a maximum cardinality compares them properly instead
            if (expression is OWLObjectMinCardinality objMinCardinality && GetCardinality(objMinCardinality.Cardinality) > 1)
                return true;

            //A minimum nested in another expression decides its members as well
            Stack<OWLExpression> nestedExpressions = new Stack<OWLExpression>();
            expression.PushNestedExpressions(nestedExpressions);
            return nestedExpressions.Any(CountsFillers);
        }

        /// <summary>
        /// Puts the given individual under observation, with a round of fillers for each level of restrictions nested in the given class expression
        /// </summary>
        private void Observe(OWLClassExpression clsExpr, OWLIndividualExpression idvExpr)
        {
            //A contradiction with a restriction inside another shows only on the fillers of the fillers
            Individuals.Add(idvExpr.GetIRI().ToString());
            FillerRounds = Math.Max(FillerRounds, CountRestrictionLevels(clsExpr));

            #region Utilities
            //Counts the object restrictions on the deepest path of the given expression
            int CountRestrictionLevels(OWLExpression expression)
            {
                //An unqualified cardinality has no filler class to open
                if (expression == null)
                    return 0;

                //The deepest operand decides: the fillers of the others come along in the same rounds
                Stack<OWLExpression> nestedExpressions = new Stack<OWLExpression>();
                expression.PushNestedExpressions(nestedExpressions);
                int nestedLevels = nestedExpressions.Select(CountRestrictionLevels).DefaultIfEmpty(0).Max();

                //Only an object restriction leads from an individual to another one
                return expression is OWLClassExpression nestedClsExpr && nestedClsExpr.IsObjectRestriction ? nestedLevels + 1 : nestedLevels;
            }
            #endregion
        }
        #endregion
    }
}