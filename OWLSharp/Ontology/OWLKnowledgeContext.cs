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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using RDFSharp.Model;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLKnowledgeContext keeps what the rules of the reasoner and of the validator learn about an ontology, so that each fact is worked out once.
    /// </summary>
    /// <remarks>It describes the ontology as it stands: whoever changes the ontology calls Refresh, as the reasoner does after merging its inferences.</remarks>
    internal sealed class OWLKnowledgeContext
    {
        #region Types
        /// <summary>
        /// An expression met by a query of GetIndividualsOf, with its equivalent classes: its members grow while its group is worked out, then hold.
        /// </summary>
        internal sealed class IndividualsOfNode
        {
            //The expression whose kind, assertions and T-Box view give the members: its equivalents share the node and so the answer
            internal OWLClassExpression ClassExpression { get; set; }

            //The members found so far, all of them once answered, with their identities: a member reached again by any branch counts once
            internal List<OWLIndividualExpression> Members { get; } = new List<OWLIndividualExpression>();
            internal HashSet<long> MemberIDs { get; } = new HashSet<long>();

            //The order in which the visit entered the node and the earliest entry still open that the node leads back to through its dependencies:
            //equal, the node is the first of a group of expressions depending on each other (a strongly connected component of the T-Box, Tarjan)
            internal int VisitIndex { get; set; } = -1;
            internal int EarliestReachedIndex { get; set; }

            //Whether the node read the members of a dependency still being worked out: only then its own may be incomplete, to be worked out
            //again with its group until no node of the group gains a member
            internal bool HasReadPartialMembers { get; set; }

            //Whether the members are all found: the node then answers any later query of the rule at no cost
            internal bool IsAnswered { get; set; }
        }
        #endregion

        #region Properties
        /// <summary>
        /// The ontology whose knowledge the context keeps.
        /// </summary>
        internal OWLOntology Ontology { get; private set; }

        /// <summary>
        /// The expressions met by the queries of GetIndividualsOf, under the key equivalences use: between two queries they are all answered.
        /// </summary>
        /// <remarks>Each rule gets its own (see ForRule), since a visit in progress changes it: the answers depend on the A-Box and go at each Refresh.</remarks>
        internal Dictionary<string, IndividualsOfNode> IndividualsOfNodes { get; private set; } = new Dictionary<string, IndividualsOfNode>();

        /// <summary>
        /// The class assertions of the ontology, followed by those that their intersections imply on each operand and that no assertion writes yet.
        /// </summary>
        internal List<OWLClassAssertion> ClassAssertions => classAssertions.Value;

        /// <summary>
        /// The object property assertions of the ontology with their inverse ones turned on the named property, on copies.
        /// </summary>
        internal List<OWLObjectPropertyAssertion> ObjectPropertyAssertions => objectPropertyAssertions.Value.Assertions;

        /// <summary>
        /// The data property assertions of the ontology.
        /// </summary>
        internal List<OWLDataPropertyAssertion> DataPropertyAssertions => dataPropertyAssertions.Value.Assertions;

        /// <summary>
        /// Every individual of the ontology, the members of owl:Thing.
        /// </summary>
        internal List<OWLIndividualExpression> Individuals => individuals.Value;
        #endregion

        #region Fields
        //The class axioms gathered by the classes they relate, read by the first view of the T-Box: a visit from class to class then meets
        //only the axioms of the classes it goes through, while the reasoner fills the T-Box with every inclusion it finds (#185)
        private Lazy<OWLClassHierarchy> classHierarchy;

        //What the T-Box says of each class expression met, its equivalent classes and its subclasses, under the key equivalences use:
        //every query asks it of the same expressions over and over, while each answer means a visit of the hierarchy.
        //Rules running side by side share it: two of them asking for a new view at once both work it out, to the same result.
        private ConcurrentDictionary<string, (List<OWLClassExpression> EquivClsExprs, List<OWLClassExpression> SubClsExprs)> tboxViews;

        //What the T-Box says above each class expression met, its superclasses: more than one rule of the TBox phase asks it of every
        //declared class, while the queries of GetIndividualsOf never do, so it stays apart from the views they pay for
        private ConcurrentDictionary<string, List<OWLClassExpression>> superClassViews;

        //What the T-Box says against each class expression met, its disjoint classes: the validator compares with them the classes
        //of every SubClassOf and EquivalentClasses axiom, which after reasoning are thousands of pairs over far fewer classes
        private ConcurrentDictionary<string, List<OWLClassExpression>> disjointClassViews;

        //What the T-Box says against each data property met, its disjoint properties: each answer means reading all the axioms on data properties,
        //while the entailment checker needs the same one for every refutation
        private ConcurrentDictionary<long, List<OWLDataProperty>> disjointDataPropertyViews;

        //Every class and every property that the T-Box declares or names: OWL 2 asks no declaration, so the rules working on one entity at a time
        //must find also those just used by the axioms
        private Lazy<List<OWLExpression>> tboxEntities;

        //The class assertions with those that the intersections imply: a restriction asserted only as the operand of an intersection
        //binds its individual all the same, so the rules and the analyses must find it like the ones asserted on their own (#183)
        private Lazy<List<OWLClassAssertion>> classAssertions;

        //The individuals asserted to each class expression, under the identity of its IRI: finding them by a scan of every class assertion,
        //for every expression a query visits, makes the cost grow with each class assertion the reasoner merges (#170)
        private Lazy<Dictionary<long, List<OWLIndividualExpression>>> classMembers;

        //The object property assertions oriented on their named property, with those of each property apart: nearly every rule
        //and every restriction met by a query needs the assertions of one property only (#138)
        private Lazy<(List<OWLObjectPropertyAssertion> Assertions, Dictionary<long, List<OWLObjectPropertyAssertion>> AssertionsByProperty)> objectPropertyAssertions;

        //The data property assertions, with those of each property apart: the rules and the data restrictions met by the queries
        //need the assertions of one property at a time
        private Lazy<(List<OWLDataPropertyAssertion> Assertions, Dictionary<long, List<OWLDataPropertyAssertion>> AssertionsByProperty)> dataPropertyAssertions;

        //The negative data property assertions of each property: the literals denied to the individuals are asked for one property at a time
        private Lazy<ILookup<long, OWLNegativeDataPropertyAssertion>> negativeDataPropertyAssertions;

        //The literals denied to each individual for each data property met: many restrictions may require values of the same property,
        //so gathering them for each restriction would read its assertions over and over (#197)
        private ConcurrentDictionary<long, ILookup<long, OWLLiteral>> deniedLiteralViews;

        //The equality classes that the SameIndividual axioms draw among the individuals, each member keyed to the one list of its class:
        //the reasoner materializes the equalities pairwise, so walking the axioms for each individual would cost far more than reading them once
        private Lazy<Dictionary<long, List<OWLIndividualExpression>>> equalityClasses;

        //The DifferentIndividuals axioms naming each individual, by their position: two individuals are different when one axiom names both,
        //which a restriction counting fillers asks of every pair of them
        private Lazy<Dictionary<long, HashSet<int>>> differenceAxioms;

        //Finding the largest set of different individuals explores their combinations: beyond this number it would grow too much
        private const int exactDifferenceSearchLimit = 4;

        //Every individual of the ontology, gathered by the first query reaching owl:Thing
        private Lazy<List<OWLIndividualExpression>> individuals;

        //Every class expression the ontology names, those nested inside other expressions included: a restriction gets its members
        //wherever it is written, even as the operand of a complement asserted to an individual, or no contradiction can meet it (#163)
        private Lazy<List<OWLClassExpression>> classExpressions;

        //The classes each individual is asserted not to belong to, by an assertion of their complement or of a class under it: the validator
        //asks it for every assertion of a property with a domain or a range, while each answer means walking the superclasses of its classes
        private Lazy<Dictionary<long, HashSet<long>>> negatedClasses;
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a context on the given ontology, whose knowledge is worked out as the rules ask for it.
        /// </summary>
        internal OWLKnowledgeContext(OWLOntology ontology)
        {
            //Every piece of knowledge is read from this ontology, which callers outside the reasoner may hand over unchecked
            Ontology = ontology ?? throw new OWLException($"Cannot create OWLKnowledgeContext because given '{nameof(ontology)}' parameter is null");

            //Nothing is read yet: a query asking one named class pays only for the class assertions
            ResetTBox();
            ResetABox();
        }
        #endregion

        #region Methods
        /// <summary>
        /// Gives the context that a rule works with: the knowledge of this context, with nodes of GetIndividualsOf of its own.
        /// </summary>
        internal OWLKnowledgeContext ForRule()
        {
            //The knowledge stands still while the rules of a round run side by side, so they share it; a visit in progress changes the nodes
            //of GetIndividualsOf, so each rule keeps its own, starting empty and gone with the rule
            OWLKnowledgeContext ruleContext = (OWLKnowledgeContext)MemberwiseClone();
            ruleContext.IndividualsOfNodes = new Dictionary<string, IndividualsOfNode>();
            return ruleContext;
        }

        /// <summary>
        /// Gives the context of another ontology having the same T-Box: the T-Box knowledge of this context, with the A-Box read anew.
        /// </summary>
        internal OWLKnowledgeContext ForOntology(OWLOntology ontology)
        {
            //The entailment checker tries many assertions against one T-Box: what one attempt learns of the classes serves all the others,
            //while the views are keyed by expression and say nothing of which ontology asked for them
            OWLKnowledgeContext ontologyContext = (OWLKnowledgeContext)MemberwiseClone();
            ontologyContext.Ontology = ontology;

            //The assertions are what the two ontologies differ in, so nothing read from them can be shared
            ontologyContext.IndividualsOfNodes = new Dictionary<string, IndividualsOfNode>();
            ontologyContext.ResetABox();
            return ontologyContext;
        }

        /// <summary>
        /// Forgets what the ontology no longer says after a change: the A-Box knowledge always, the T-Box knowledge if the T-Box changed.
        /// </summary>
        internal void Refresh(bool tboxChanged)
        {
            //The T-Box views hold until a class axiom comes in, which the ABox phase of the reasoner never brings
            if (tboxChanged)
                ResetTBox();

            //Every answer of GetIndividualsOf and every A-Box view may change with the merged assertions: they are worked out anew when asked
            IndividualsOfNodes = new Dictionary<string, IndividualsOfNode>();
            ResetABox();
        }

        /// <summary>
        /// Gives what the T-Box says of the given class expression, its equivalent classes and its subclasses.
        /// </summary>
        internal (List<OWLClassExpression> EquivClsExprs, List<OWLClassExpression> SubClsExprs) GetTBoxView(OWLClassExpression clsExpr)
            //An expression is known by the key equivalences use, so that the copies of an anonymous expression share one view
            => tboxViews.GetOrAdd(OWLClassAxiomHelper.GetEquivalenceKey(clsExpr), _ => (classHierarchy.Value.GetEquivalentClasses(clsExpr), classHierarchy.Value.GetSubClassesOf(clsExpr)));

        /// <summary>
        /// Gives what the T-Box says above the given class expression, its superclasses.
        /// </summary>
        internal List<OWLClassExpression> GetSuperClassesView(OWLClassExpression clsExpr)
            //An expression is known by the key equivalences use, as in the views of its equivalent classes and subclasses
            => superClassViews.GetOrAdd(OWLClassAxiomHelper.GetEquivalenceKey(clsExpr), _ => classHierarchy.Value.GetSuperClassesOf(clsExpr));

        /// <summary>
        /// Gives what the T-Box says against the given class expression, its disjoint classes.
        /// </summary>
        internal List<OWLClassExpression> GetDisjointClassesView(OWLClassExpression clsExpr)
            //An expression is known by the key equivalences use, as in the other views of the T-Box
            => disjointClassViews.GetOrAdd(OWLClassAxiomHelper.GetEquivalenceKey(clsExpr), _ => classHierarchy.Value.GetDisjointClasses(clsExpr));

        /// <summary>
        /// Gives what the T-Box says against the given data property, its disjoint data properties.
        /// </summary>
        internal List<OWLDataProperty> GetDisjointDataPropertiesView(OWLDataProperty dtProp)
            //A data property is always named, so the identity of its IRI is enough to know it
            => disjointDataPropertyViews.GetOrAdd(dtProp.GetIRI().PatternMemberID, _ => Ontology.GetDisjointDataProperties(dtProp));

        /// <summary>
        /// Gives the classes or the properties, depending on the given type, that the T-Box declares or names in its axioms.
        /// </summary>
        internal List<T> GetTBoxEntitiesOfType<T>() where T : OWLExpression, IOWLEntity
            //A rule on one kind of entity reads only the entities of that kind
            => tboxEntities.Value.OfType<T>().ToList();

        /// <summary>
        /// Gives the individuals asserted to the class expression having the given IRI.
        /// </summary>
        internal List<OWLIndividualExpression> GetClassMembers(RDFResource clsExprIRI)
            //A class expression that no assertion names has no asserted member
            => classMembers.Value.TryGetValue(clsExprIRI.PatternMemberID, out List<OWLIndividualExpression> members) ? members : new List<OWLIndividualExpression>();

        /// <summary>
        /// Gives the individuals asserted to the given class expression, to its equivalent classes or to its subclasses.
        /// </summary>
        internal IEnumerable<OWLIndividualExpression> GetAssertedMembers(OWLClassExpression clsExpr)
        {
            //A restriction binds the members the T-Box gives it at once, without waiting for their assertion to the restriction to be merged
            (List<OWLClassExpression> equivClsExprs, List<OWLClassExpression> subClsExprs) = GetTBoxView(clsExpr);
            return equivClsExprs.Concat(subClsExprs).Prepend(clsExpr).SelectMany(memberClsExpr => GetClassMembers(memberClsExpr.GetIRI()));
        }

        /// <summary>
        /// Gives the object property assertions of the named property under the given object property expression, oriented on it.
        /// </summary>
        /// <remarks>An expression ObjectInverseOf(P) gives the assertions of P: the caller reads them backwards.</remarks>
        internal List<OWLObjectPropertyAssertion> GetObjectAssertions(OWLObjectPropertyExpression objPropExpr)
        {
            //The assertions are kept under the named property, which an inverse expression names inside it
            RDFResource objPropIRI = objPropExpr is OWLObjectInverseOf objInvOf ? objInvOf.ObjectProperty.GetIRI() : objPropExpr.GetIRI();

            //A property that no assertion uses relates no individuals
            return objectPropertyAssertions.Value.AssertionsByProperty.TryGetValue(objPropIRI.PatternMemberID, out List<OWLObjectPropertyAssertion> assertions)
                ? assertions : new List<OWLObjectPropertyAssertion>();
        }

        /// <summary>
        /// Gives the data property assertions of the given data property.
        /// </summary>
        internal List<OWLDataPropertyAssertion> GetDataAssertions(OWLDataProperty dtProp)
            //A property that no assertion uses gives no literal to any individual
            => dataPropertyAssertions.Value.AssertionsByProperty.TryGetValue(dtProp.GetIRI().PatternMemberID, out List<OWLDataPropertyAssertion> assertions)
                ? assertions : new List<OWLDataPropertyAssertion>();

        /// <summary>
        /// Gives the literals that the given individual cannot have for the given data property.
        /// </summary>
        internal List<OWLLiteral> GetDeniedLiterals(OWLDataProperty dtProp, OWLIndividualExpression idvExpr)
        {
            //NegativeDataPropertyAssertion(DP,I,LIT) denies LIT to I, as DisjointDataProperties(DP,DP2) ^ DataPropertyAssertion(DP2,I,LIT) does
            long dtPropID = dtProp.GetIRI().PatternMemberID;
            ILookup<long, OWLLiteral> deniedLiteralsByIndividual = deniedLiteralViews.GetOrAdd(dtPropID, _ =>
                negativeDataPropertyAssertions.Value[dtPropID]
                    .Select(asn => (asn.IndividualExpression, asn.Literal))
                    .Concat(GetDisjointDataPropertiesView(dtProp).SelectMany(GetDataAssertions)
                                                                 .Select(asn => (asn.IndividualExpression, asn.Literal)))
                    .ToLookup(denied => denied.IndividualExpression.GetIRI().PatternMemberID, denied => denied.Literal));

            //An individual that no such axiom names is denied no literal
            return deniedLiteralsByIndividual[idvExpr.GetIRI().PatternMemberID].ToList();
        }

        /// <summary>
        /// Gives the equality class of the given individual: itself and every individual the same as it.
        /// </summary>
        internal List<OWLIndividualExpression> GetEqualityClass(OWLIndividualExpression idvExpr)
            //An individual named by no SameIndividual axiom is the same only as itself
            => equalityClasses.Value.TryGetValue(idvExpr.GetIRI().PatternMemberID, out List<OWLIndividualExpression> equalityClass)
                ? equalityClass : new List<OWLIndividualExpression> { idvExpr };

        /// <summary>
        /// Checks whether at least the given number of the given individuals are known to be different from each other.
        /// </summary>
        internal bool CheckContainsDifferentIndividuals(List<OWLIndividualExpression> idvExprs, int differentIdvsCount)
        {
            //Individuals stated to be the same count once, taking part in the DifferentIndividuals axioms of all their names
            List<HashSet<int>> differenceAxiomsByClass = new List<HashSet<int>>();
            HashSet<long> metIdvIDs = new HashSet<long>();
            foreach (OWLIndividualExpression idvExpr in idvExprs)
            {
                //An individual met before came with its whole equality class
                if (metIdvIDs.Contains(idvExpr.GetIRI().PatternMemberID))
                    continue;

                //The equality class gathers the axioms naming any of its members
                HashSet<int> classDifferenceAxioms = new HashSet<int>();
                foreach (OWLIndividualExpression sameIdvExpr in GetEqualityClass(idvExpr))
                {
                    long sameIdvExprID = sameIdvExpr.GetIRI().PatternMemberID;
                    metIdvIDs.Add(sameIdvExprID);
                    if (differenceAxioms.Value.TryGetValue(sameIdvExprID, out HashSet<int> idvDifferenceAxioms))
                        classDifferenceAxioms.UnionWith(idvDifferenceAxioms);
                }
                differenceAxiomsByClass.Add(classDifferenceAxioms);
            }

            //Without a unique name assumption one individual is all that different names guarantee, while too few classes cannot be enough
            if (differentIdvsCount <= 1 || differenceAxiomsByClass.Count < differentIdvsCount)
                return differenceAxiomsByClass.Count >= differentIdvsCount;

            //Taking each class different from all those taken so far answers at once the usual case, where one axiom names all the individuals
            List<HashSet<int>> takenClasses = new List<HashSet<int>>();
            foreach (HashSet<int> candidateClass in differenceAxiomsByClass)
                if (takenClasses.TrueForAll(takenClass => takenClass.Overlaps(candidateClass)))
                    takenClasses.Add(candidateClass);
            if (takenClasses.Count >= differentIdvsCount)
                return true;

            //A class taken too early may keep better ones out, which only trying the other combinations tells:
            //for a larger number the answer stays negative, since nothing false may be concluded from it
            return differentIdvsCount <= exactDifferenceSearchLimit && ExtendSelection(new List<HashSet<int>>(), 0);

            #region Utilities
            //Tells whether the given selection of different classes can grow to the requested number with the classes from the given position on
            bool ExtendSelection(List<HashSet<int>> selectedClasses, int firstCandidateIndex)
            {
                //The requested number of different individuals is reached
                if (selectedClasses.Count == differentIdvsCount)
                    return true;

                for (int candidateIndex = firstCandidateIndex; candidateIndex < differenceAxiomsByClass.Count; candidateIndex++)
                {
                    //A candidate that may be the same as a selected one would not count apart from it
                    HashSet<int> candidateClass = differenceAxiomsByClass[candidateIndex];
                    if (!selectedClasses.TrueForAll(selectedClass => selectedClass.Overlaps(candidateClass)))
                        continue;

                    //The candidate stays only if the following ones complete the selection
                    selectedClasses.Add(candidateClass);
                    if (ExtendSelection(selectedClasses, candidateIndex + 1))
                        return true;
                    selectedClasses.RemoveAt(selectedClasses.Count - 1);
                }
                return false;
            }
            #endregion
        }

        /// <summary>
        /// Gives the class expressions of the given type that the ontology names, those nested inside other class expressions included.
        /// </summary>
        internal List<T> GetClassExpressionsOfType<T>() where T : OWLClassExpression
            //A rule materializing one kind of restriction reads only the expressions of that kind
            => classExpressions.Value.OfType<T>().ToList();

        /// <summary>
        /// Checks whether the given individual is asserted, directly or through the superclasses of its classes, to belong to the complement of the given class expression.
        /// </summary>
        internal bool CheckIsNegativeIndividualOf(OWLClassExpression clsExpr, OWLIndividualExpression idvExpr)
            //An individual whose classes complement no class is a negative individual of none
            => negatedClasses.Value.TryGetValue(idvExpr.GetIRI().PatternMemberID, out HashSet<long> negatedClsExprIDs)
                && negatedClsExprIDs.Contains(clsExpr.GetIRI().PatternMemberID);

        /// <summary>
        /// Prepares the T-Box knowledge to be read again from the ontology at its first request.
        /// </summary>
        private void ResetTBox()
        {
            //Rules racing for the unread hierarchy both read it and one of the results is kept, as for the views of the A-Box
            classHierarchy = new Lazy<OWLClassHierarchy>(() => new OWLClassHierarchy(Ontology), LazyThreadSafetyMode.PublicationOnly);

            //The views are visits of that hierarchy, so none of them outlives it
            tboxViews = new ConcurrentDictionary<string, (List<OWLClassExpression> EquivClsExprs, List<OWLClassExpression> SubClsExprs)>();
            superClassViews = new ConcurrentDictionary<string, List<OWLClassExpression>>();
            disjointClassViews = new ConcurrentDictionary<string, List<OWLClassExpression>>();

            //The disjoint data properties are read from axioms of their own, which the hierarchy of the classes does not hold
            disjointDataPropertyViews = new ConcurrentDictionary<long, List<OWLDataProperty>>();

            //The declared entities come first, followed by those that only the axioms name
            tboxEntities = new Lazy<List<OWLExpression>>(() =>
            {
                //An entity is known by its IRI together with its type, since OWL 2 lets a class and a property share one IRI (punning)
                HashSet<(Type, long)> metEntities = new HashSet<(Type, long)>();
                List<OWLExpression> entities = new List<OWLExpression>();

                //A declared entity counts even when no axiom names it
                foreach (OWLDeclaration declaration in Ontology.DeclarationAxioms)
                    AddEntity((OWLExpression)declaration.Entity);

                //The entities are at any depth of the axioms, as the property inside an inverse
                Stack<OWLExpression> pendingExpressions = new Stack<OWLExpression>();
                foreach (OWLAxiom tboxAxiom in Ontology.ClassAxioms.Cast<OWLAxiom>()
                                                                   .Concat(Ontology.ObjectPropertyAxioms)
                                                                   .Concat(Ontology.DataPropertyAxioms))
                {
                    //The axiom gives the expressions that it relates, such as the two classes of a SubClassOf
                    tboxAxiom.PushNestedExpressions(pendingExpressions);

                    //Each expression is opened in turn, until only entities and literals are left: they hold nothing else
                    while (pendingExpressions.Count > 0)
                    {
                        //An unqualified cardinality leaves an empty place where its filler would be
                        OWLExpression pendingExpression = pendingExpressions.Pop();
                        if (pendingExpression == null)
                            continue;

                        //owl:Nothing is below every class and disjoint with every class: working on it would only fill the T-Box with what its definition says
                        if (!pendingExpression.GetIRI().Equals(RDFVocabulary.OWL.NOTHING))
                            AddEntity(pendingExpression);

                        //A restriction names its property and its filler, which may be a restriction in turn
                        pendingExpression.PushNestedExpressions(pendingExpressions);
                    }
                }

                //Every class and every property of the T-Box, each once
                return entities;

                #region Utilities
                //Keeps the given expression if it is a class or a property not met yet
                void AddEntity(OWLExpression expression)
                {
                    //Datatypes and individuals are entities as well, but no rule works on them from the T-Box
                    bool isClassOrProperty = expression is OWLClass || expression is OWLObjectProperty || expression is OWLDataProperty;
                    if (isClassOrProperty && metEntities.Add((expression.GetType(), expression.GetIRI().PatternMemberID)))
                        entities.Add(expression);
                }
                #endregion
            }, LazyThreadSafetyMode.PublicationOnly);
        }

        /// <summary>
        /// Prepares the A-Box knowledge to be read again from the ontology at its first request.
        /// </summary>
        private void ResetABox()
        {
            //ClassAssertion(ObjectIntersectionOf(C1..CN),I) -> ClassAssertion(C1,I) ^ ... ^ ClassAssertion(CN,I), as OWL 2 RL cls-int2
            classAssertions = new Lazy<List<OWLClassAssertion>>(() =>
            {
                //The asserted ones come first: without any intersection among them there is nothing to add
                List<OWLClassAssertion> openedClsAsns = Ontology.GetAssertionAxiomsOfType<OWLClassAssertion>();
                if (!openedClsAsns.Exists(clsAsn => clsAsn.ClassExpression is OWLObjectIntersectionOf))
                    return openedClsAsns;

                //The reasoner asserts the operands on their own, so after it most are written already: telling them again
                //would make the validator report each of their violations twice
                HashSet<string> metMemberships = new HashSet<string>(openedClsAsns.Select(GetMembershipKey), StringComparer.Ordinal);

                //The walk goes on over the assertions it appends, so that the operands of a nested intersection are reached as well
                for (int clsAsnIndex = 0; clsAsnIndex < openedClsAsns.Count; clsAsnIndex++)
                {
                    //Any other expression tells nothing certain about the expressions inside it
                    OWLClassAssertion clsAsn = openedClsAsns[clsAsnIndex];
                    if (!(clsAsn.ClassExpression is OWLObjectIntersectionOf objIntOf))
                        continue;

                    //The individual of the intersection is one of each operand
                    foreach (OWLClassExpression operandClsExpr in objIntOf.ClassExpressions)
                    {
                        OWLClassAssertion operandClsAsn = new OWLClassAssertion(operandClsExpr) { IndividualExpression = clsAsn.IndividualExpression };
                        if (metMemberships.Add(GetMembershipKey(operandClsAsn)))
                            openedClsAsns.Add(operandClsAsn);
                    }
                }

                //Every membership that the assertions state, each once
                return openedClsAsns;

                //A membership is known by its individual and by the key equivalences use, which the copies of an anonymous expression share
                string GetMembershipKey(OWLClassAssertion clsAsn)
                    => $"{clsAsn.IndividualExpression.GetIRI().PatternMemberID} {OWLClassAxiomHelper.GetEquivalenceKey(clsAsn.ClassExpression)}";
            }, LazyThreadSafetyMode.PublicationOnly);

            //Each class expression collects the individuals of its assertions, with the duplicates a query drops as it gathers the members
            //Rules racing for an unread view both read it and one of the results is kept, which spares any waiting
            classMembers = new Lazy<Dictionary<long, List<OWLIndividualExpression>>>(() =>
            {
                //The individuals are grouped under the identity of the IRI, which a lookup can match without comparing strings
                Dictionary<long, List<OWLIndividualExpression>> membersByClass = new Dictionary<long, List<OWLIndividualExpression>>();
                foreach (OWLClassAssertion clsAsn in ClassAssertions)
                {
                    //A class expression gets its list at its first assertion
                    long clsExprID = clsAsn.ClassExpression.GetIRI().PatternMemberID;
                    if (!membersByClass.TryGetValue(clsExprID, out List<OWLIndividualExpression> members))
                    {
                        members = new List<OWLIndividualExpression>();
                        membersByClass.Add(clsExprID, members);
                    }
                    members.Add(clsAsn.IndividualExpression);
                }

                //Every class expression that some assertion names is now a key
                return membersByClass;
            }, LazyThreadSafetyMode.PublicationOnly);

            //The assertions are oriented on copies, leaving the ontology as it is, then grouped by their named property
            objectPropertyAssertions = new Lazy<(List<OWLObjectPropertyAssertion>, Dictionary<long, List<OWLObjectPropertyAssertion>>)>(() =>
            {
                //Once oriented, every assertion names its property directly, which is the key a rule asks for
                List<OWLObjectPropertyAssertion> calibratedAsns = OWLAssertionAxiomHelper.CalibrateObjectAssertions(Ontology);
                Dictionary<long, List<OWLObjectPropertyAssertion>> asnsByProperty = calibratedAsns.GroupBy(asn => asn.ObjectPropertyExpression.GetIRI().PatternMemberID)
                                                                                                  .ToDictionary(asnGroup => asnGroup.Key, asnGroup => asnGroup.ToList());

                //Rules scanning every assertion read the whole list, rules asking one property read its group
                return (calibratedAsns, asnsByProperty);
            }, LazyThreadSafetyMode.PublicationOnly);

            //The data property assertions are read as they are and grouped by their property
            dataPropertyAssertions = new Lazy<(List<OWLDataPropertyAssertion>, Dictionary<long, List<OWLDataPropertyAssertion>>)>(() =>
            {
                //Every data property assertion names its property directly, which is the key a rule asks for
                List<OWLDataPropertyAssertion> dtPropAsns = Ontology.GetAssertionAxiomsOfType<OWLDataPropertyAssertion>();
                Dictionary<long, List<OWLDataPropertyAssertion>> asnsByProperty = dtPropAsns.GroupBy(asn => asn.DataProperty.GetIRI().PatternMemberID)
                                                                                            .ToDictionary(asnGroup => asnGroup.Key, asnGroup => asnGroup.ToList());

                //Rules scanning every assertion read the whole list, rules asking one property read its group
                return (dtPropAsns, asnsByProperty);
            }, LazyThreadSafetyMode.PublicationOnly);

            //The negative assertions are grouped by their property, as the positive ones
            negativeDataPropertyAssertions = new Lazy<ILookup<long, OWLNegativeDataPropertyAssertion>>(() =>
                Ontology.GetAssertionAxiomsOfType<OWLNegativeDataPropertyAssertion>()
                        .ToLookup(asn => asn.DataProperty.GetIRI().PatternMemberID), LazyThreadSafetyMode.PublicationOnly);

            //New assertions may deny other literals
            deniedLiteralViews = new ConcurrentDictionary<long, ILookup<long, OWLLiteral>>();

            //The equality classes are drawn from the SameIndividual axioms in one pass
            equalityClasses = new Lazy<Dictionary<long, List<OWLIndividualExpression>>>(() =>
            {
                //Each individual named by a SameIndividual axiom is keyed to the list of its equality class, shared with the other members
                Dictionary<long, List<OWLIndividualExpression>> classesByIndividual = new Dictionary<long, List<OWLIndividualExpression>>();
                foreach (OWLSameIndividual sameIdvAxiom in Ontology.GetAssertionAxiomsOfType<OWLSameIndividual>())
                {
                    //The individuals of one axiom end up in one class, which absorbs the classes some of them already belong to
                    List<OWLIndividualExpression> joinedClass = null;
                    foreach (OWLIndividualExpression sameIdvExpr in sameIdvAxiom.IndividualExpressions)
                    {
                        //An individual met for the first time starts a class of its own
                        long sameIdvExprID = sameIdvExpr.GetIRI().PatternMemberID;
                        if (!classesByIndividual.TryGetValue(sameIdvExprID, out List<OWLIndividualExpression> sameIdvExprClass))
                        {
                            sameIdvExprClass = new List<OWLIndividualExpression> { sameIdvExpr };
                            classesByIndividual.Add(sameIdvExprID, sameIdvExprClass);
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
                            classesByIndividual[movedIdvExpr.GetIRI().PatternMemberID] = largerClass;
                        joinedClass = largerClass;
                    }
                }

                //Individuals named by no SameIndividual axiom stay out: GetEqualityClass answers for them alone
                return classesByIndividual;
            }, LazyThreadSafetyMode.PublicationOnly);

            //Each individual collects the positions of the DifferentIndividuals axioms naming it
            differenceAxioms = new Lazy<Dictionary<long, HashSet<int>>>(() =>
            {
                //An axiom naming many individuals costs one entry for each of them, not one for each of their pairs
                Dictionary<long, HashSet<int>> axiomsByIndividual = new Dictionary<long, HashSet<int>>();
                List<OWLDifferentIndividuals> diffIdvsAxioms = Ontology.GetAssertionAxiomsOfType<OWLDifferentIndividuals>();
                for (int axiomIndex = 0; axiomIndex < diffIdvsAxioms.Count; axiomIndex++)
                    foreach (OWLIndividualExpression diffIdvExpr in diffIdvsAxioms[axiomIndex].IndividualExpressions)
                    {
                        //An individual gets its set at the first axiom naming it
                        long diffIdvExprID = diffIdvExpr.GetIRI().PatternMemberID;
                        if (!axiomsByIndividual.TryGetValue(diffIdvExprID, out HashSet<int> idvAxioms))
                        {
                            idvAxioms = new HashSet<int>();
                            axiomsByIndividual.Add(diffIdvExprID, idvAxioms);
                        }
                        idvAxioms.Add(axiomIndex);
                    }

                //Individuals named by no DifferentIndividuals axiom stay out: nothing tells them apart from any other
                return axiomsByIndividual;
            }, LazyThreadSafetyMode.PublicationOnly);

            //Every individual of the ontology is gathered once, by the first query reaching owl:Thing
            individuals = new Lazy<List<OWLIndividualExpression>>(() => OWLAssertionAxiomHelper.GetIndividuals(Ontology), LazyThreadSafetyMode.PublicationOnly);

            //The class expressions are gathered from every axiom able to name one: the class assertions are among them, so they are read anew with the A-Box
            classExpressions = new Lazy<List<OWLClassExpression>>(() =>
            {
                //The walk starts from the expressions the axioms write at their top, each to be opened in turn
                Stack<OWLClassExpression> pendingClsExprs = new Stack<OWLClassExpression>(
                    Ontology.GetClassAxiomsOfType<OWLSubClassOf>().SelectMany(scof => new[] { scof.SubClassExpression, scof.SuperClassExpression })
                    .Concat(Ontology.GetClassAxiomsOfType<OWLEquivalentClasses>().SelectMany(eqcls => eqcls.ClassExpressions))
                    .Concat(Ontology.GetClassAxiomsOfType<OWLDisjointClasses>().SelectMany(djcls => djcls.ClassExpressions))
                    .Concat(Ontology.GetClassAxiomsOfType<OWLDisjointUnion>().SelectMany(djun => djun.ClassExpressions.Prepend(djun.ClassIRI)))
                    .Concat(Ontology.GetObjectPropertyAxiomsOfType<OWLObjectPropertyDomain>().Select(opdom => opdom.ClassExpression))
                    .Concat(Ontology.GetObjectPropertyAxiomsOfType<OWLObjectPropertyRange>().Select(oprng => oprng.ClassExpression))
                    .Concat(Ontology.GetDataPropertyAxiomsOfType<OWLDataPropertyDomain>().Select(dpdom => dpdom.ClassExpression))
                    .Concat(Ontology.KeyAxioms.Select(hasKey => hasKey.ClassExpression))
                    .Concat(Ontology.GetAssertionAxiomsOfType<OWLClassAssertion>().Select(clsAsn => clsAsn.ClassExpression)));

                //An expression written many times is kept once, by the identity of its IRI that the copies of an anonymous expression share
                HashSet<long> metClsExprIDs = new HashSet<long>();
                List<OWLClassExpression> clsExprs = new List<OWLClassExpression>();
                while (pendingClsExprs.Count > 0)
                {
                    //An unqualified cardinality has no filler, while an expression met before has already given its operands
                    OWLClassExpression clsExpr = pendingClsExprs.Pop();
                    if (clsExpr == null || !metClsExprIDs.Add(clsExpr.GetIRI().PatternMemberID))
                        continue;
                    clsExprs.Add(clsExpr);

                    //The operands of an expression are expressions the ontology names as well, down to the named classes
                    switch (clsExpr)
                    {
                        //The complement names the expression it denies
                        case OWLObjectComplementOf objComplOf:
                            pendingClsExprs.Push(objComplOf.ClassExpression);
                            break;
                        //The intersection names each of its members
                        case OWLObjectIntersectionOf objIntOf:
                            objIntOf.ClassExpressions.ForEach(pendingClsExprs.Push);
                            break;
                        //The union names each of its members
                        case OWLObjectUnionOf objUnOf:
                            objUnOf.ClassExpressions.ForEach(pendingClsExprs.Push);
                            break;
                        //The existential restriction names its filler
                        case OWLObjectSomeValuesFrom objSVF:
                            pendingClsExprs.Push(objSVF.ClassExpression);
                            break;
                        //The universal restriction names its filler
                        case OWLObjectAllValuesFrom objAVF:
                            pendingClsExprs.Push(objAVF.ClassExpression);
                            break;
                        //The minimum cardinality names its filler, when qualified
                        case OWLObjectMinCardinality objMinCard:
                            pendingClsExprs.Push(objMinCard.ClassExpression);
                            break;
                        //The maximum cardinality names its filler, when qualified
                        case OWLObjectMaxCardinality objMaxCard:
                            pendingClsExprs.Push(objMaxCard.ClassExpression);
                            break;
                        //The exact cardinality names its filler, when qualified
                        case OWLObjectExactCardinality objExactCard:
                            pendingClsExprs.Push(objExactCard.ClassExpression);
                            break;
                        //Classes, enumerations, self and value restrictions, data restrictions: no class expression inside
                        default:
                            break;
                    }
                }

                //Every class expression of the ontology, each once
                return clsExprs;
            }, LazyThreadSafetyMode.PublicationOnly);

            //Each individual collects the classes complemented by its classes, by their superclasses and by their equivalent classes
            negatedClasses = new Lazy<Dictionary<long, HashSet<long>>>(() =>
            {
                //After reasoning the individuals share a few classes through many assertions, so each class is resolved once
                Dictionary<long, HashSet<long>> negatedClsExprIDsByIndividual = new Dictionary<long, HashSet<long>>();
                Dictionary<long, List<long>> negatedClsExprIDsByClass = new Dictionary<long, List<long>>();
                foreach (OWLClassAssertion clsAsn in ClassAssertions)
                {
                    //A class met for the first time gathers the classes that it, its superclasses and its equivalent classes complement
                    long clsExprID = clsAsn.ClassExpression.GetIRI().PatternMemberID;
                    if (!negatedClsExprIDsByClass.TryGetValue(clsExprID, out List<long> negatedClsExprIDs))
                    {
                        negatedClsExprIDs = new List<OWLClassExpression> { clsAsn.ClassExpression }
                                             .Concat(GetSuperClassesView(clsAsn.ClassExpression))
                                             .Concat(GetTBoxView(clsAsn.ClassExpression).EquivClsExprs)
                                             .OfType<OWLObjectComplementOf>()
                                             .Select(objComplOf => objComplOf.ClassExpression.GetIRI().PatternMemberID)
                                             .Distinct()
                                             .ToList();
                        negatedClsExprIDsByClass.Add(clsExprID, negatedClsExprIDs);
                    }

                    //A class complementing nothing denies its members no class
                    if (negatedClsExprIDs.Count == 0)
                        continue;

                    //The individual gets its set at its first class complementing something
                    long idvExprID = clsAsn.IndividualExpression.GetIRI().PatternMemberID;
                    if (!negatedClsExprIDsByIndividual.TryGetValue(idvExprID, out HashSet<long> idvNegatedClsExprIDs))
                    {
                        idvNegatedClsExprIDs = new HashSet<long>();
                        negatedClsExprIDsByIndividual.Add(idvExprID, idvNegatedClsExprIDs);
                    }
                    idvNegatedClsExprIDs.UnionWith(negatedClsExprIDs);
                }

                //Individuals denied no class stay out: CheckIsNegativeIndividualOf answers false for them
                return negatedClsExprIDsByIndividual;
            }, LazyThreadSafetyMode.PublicationOnly);
        }
        #endregion
    }
}