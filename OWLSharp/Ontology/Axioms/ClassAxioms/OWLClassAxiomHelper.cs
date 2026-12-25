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
using RDFSharp.Model;
using System.Collections.Generic;
using System.Linq;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLClassAxiomHelper simplifies class axiom modeling and analysis with a set of facilities
    /// </summary>
    public static class OWLClassAxiomHelper
    {
        #region Methods
        /// <summary>
        /// Enlists the given type of class axiom from the T-BOX of the given ontology
        /// </summary>
        public static List<T> GetClassAxiomsOfType<T>(this OWLOntology ontology) where T : OWLClassAxiom
            => ontology?.ClassAxioms.OfType<T>().ToList() ?? new List<T>();

        /// <summary>
        /// Checks if the given ontology has the given class axiom in its T-BOX
        /// </summary>
        public static bool CheckHasClassAxiom<T>(this OWLOntology ontology, T classAxiom) where T : OWLClassAxiom
            => GetClassAxiomsOfType<T>(ontology).Any(ax => string.Equals(ax.GetXML(), classAxiom?.GetXML()));

        /// <summary>
        /// Declares the given class axiom to the T-BOX of the given ontology
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static void DeclareClassAxiom<T>(this OWLOntology ontology, T classAxiom) where T : OWLClassAxiom
        {
            #region Guards
            if (classAxiom == null)
                throw new OWLException($"Cannot declare class axiom because given '{nameof(classAxiom)}' parameter is null");
            #endregion

            //Looking for a copy at each declaration would make populating an ontology quadratic (#171): the uses of the ontology drop the copies in one pass
            ontology?.ClassAxioms.Add(classAxiom);
        }

        /// <summary>
        /// Checks for the existence of an OWLSubClassOf axiom directly or indirectly relating the given child->mother class expressions in the T-BOX of the given ontology
        /// </summary>
        public static bool CheckIsSubClassOf(this OWLOntology ontology, OWLClassExpression childClassExpr, OWLClassExpression motherClassExpr)
            => ontology != null && childClassExpr != null && motherClassExpr != null && GetSubClassesOf(ontology, motherClassExpr).Any(cex => cex.GetIRI().Equals(childClassExpr.GetIRI()));

        /// <summary>
        /// Enlists the class expressions which are directly or indirectly related as children to the given mother class expression in the T-BOX of the given ontology
        /// </summary>
        public static List<OWLClassExpression> GetSubClassesOf(this OWLOntology ontology, OWLClassExpression classExpr)
            //One question reads the class axioms once: who asks many keeps the hierarchy, as the knowledge context does
            => ontology != null && classExpr != null ? new OWLClassHierarchy(ontology).GetSubClassesOf(classExpr) : new List<OWLClassExpression>();

        /// <summary>
        /// Checks for the existence of an OWLSubClassOf axiom directly or indirectly relating the given mother->child class expressions in the T-BOX of the given ontology
        /// </summary>
        public static bool CheckIsSuperClassOf(this OWLOntology ontology, OWLClassExpression motherClassExpr, OWLClassExpression childClassExpr)
            => ontology != null && motherClassExpr != null && childClassExpr != null && GetSuperClassesOf(ontology, childClassExpr).Any(cex => cex.GetIRI().Equals(motherClassExpr.GetIRI()));

        /// <summary>
        /// Enlists the class expressions which are directly or indirectly related as mother to the given child class expression in the T-BOX of the given ontology
        /// </summary>
        public static List<OWLClassExpression> GetSuperClassesOf(this OWLOntology ontology, OWLClassExpression classExpr)
            //One question reads the class axioms once: who asks many keeps the hierarchy, as the knowledge context does
            => ontology != null && classExpr != null ? new OWLClassHierarchy(ontology).GetSuperClassesOf(classExpr) : new List<OWLClassExpression>();

        /// <summary>
        /// Checks for the existence of an OWLEquivalentClasses axiom directly or indirectly relating the given class expressions in the T-BOX of the given ontology
        /// </summary>
        public static bool CheckAreEquivalentClasses(this OWLOntology ontology, OWLClassExpression leftClassExpr, OWLClassExpression rightClassExpr)
            => ontology != null && leftClassExpr != null && rightClassExpr != null && GetEquivalentClasses(ontology, leftClassExpr).Any(cex => string.Equals(GetEquivalenceKey(cex), GetEquivalenceKey(rightClassExpr)));

        /// <summary>
        /// Enlists the class expressions which are directly or indirectly related as equivalent classes to the given class expression in the T-BOX of the given ontology
        /// </summary>
        public static List<OWLClassExpression> GetEquivalentClasses(this OWLOntology ontology, OWLClassExpression classExpr)
            //One question reads the class axioms once: who asks many keeps the hierarchy, as the knowledge context does
            => ontology != null && classExpr != null ? new OWLClassHierarchy(ontology).GetEquivalentClasses(classExpr) : new List<OWLClassExpression>();

        /// <summary>
        /// Gets the key under which equivalences meet the given class expression: its IRI if named, its structure if anonymous
        /// </summary>
        internal static string GetEquivalenceKey(OWLClassExpression classExpr)
        {
            //An anonymous expression gets a fresh blank node every time it is read, so two equal restrictions are the same class only by structure (OWL2 Structural Specification, section 3.3)
            RDFResource classExprIRI = classExpr.GetIRI();
            return classExprIRI.IsBlank ? classExpr.GetXML() : classExprIRI.ToString();
        }

        /// <summary>
        /// Checks for the existence of an OWLDisjointClasses or OWLDisjointUnion axiom directly or indirectly relating the given class expressions as disjoint in the T-BOX of the given ontology
        /// </summary>
        public static bool CheckAreDisjointClasses(this OWLOntology ontology, OWLClassExpression leftClassExpr, OWLClassExpression rightClassExpr)
            => ontology != null && leftClassExpr != null && rightClassExpr != null && GetDisjointClasses(ontology, leftClassExpr).Any(cex => cex.GetIRI().Equals(rightClassExpr.GetIRI()));

        /// <summary>
        /// Enlists the class expressions which OWLDisjointClasses or OWLDisjointUnion axioms directly or indirectly relate as disjoint to the given class expression in the T-BOX of the given ontology
        /// </summary>
        public static List<OWLClassExpression> GetDisjointClasses(this OWLOntology ontology, OWLClassExpression classExpr)
            //One question reads the class axioms once: who asks many keeps the hierarchy, as the knowledge context does
            => ontology != null && classExpr != null ? new OWLClassHierarchy(ontology).GetDisjointClasses(classExpr) : new List<OWLClassExpression>();
        #endregion
    }

    /// <summary>
    /// OWLClassHierarchy keeps what the class axioms of an ontology say of each class expression, so that moving from one class to the related ones reads no other axiom.
    /// </summary>
    /// <remarks>It describes the class axioms as they stand when it is built: whoever adds one builds another.</remarks>
    internal sealed class OWLClassHierarchy
    {
        #region Fields
        //The classes one SubClassOf axiom below and above each class: the reasoner writes in the T-Box every inclusion it finds,
        //so looking for those of one class among all the axioms makes each step of a visit cost as much as the whole hierarchy (#185)
        private readonly Dictionary<string, List<OWLClassExpression>> directSubClsExprs = new Dictionary<string, List<OWLClassExpression>>();
        private readonly Dictionary<string, List<OWLClassExpression>> directSuperClsExprs = new Dictionary<string, List<OWLClassExpression>>();

        //The parts that DisjointUnion axioms give to each class and the classes having each expression as a part
        private readonly Dictionary<string, List<OWLClassExpression>> partClsExprs = new Dictionary<string, List<OWLClassExpression>>();
        private readonly Dictionary<string, List<OWLClassExpression>> wholeClsExprs = new Dictionary<string, List<OWLClassExpression>>();

        //The sets of classes that one axiom declares equivalent or disjoint, under each of their members: the members share the set of the axiom,
        //since an axiom keeping apart a thousand classes would otherwise cost a million entries
        private readonly Dictionary<string, List<List<OWLClassExpression>>> equivalentClsExprSets = new Dictionary<string, List<List<OWLClassExpression>>>();
        private readonly Dictionary<string, List<List<OWLClassExpression>>> disjointClsExprSets = new Dictionary<string, List<List<OWLClassExpression>>>();
        #endregion

        #region Ctors
        /// <summary>
        /// Reads the class axioms of the given ontology.
        /// </summary>
        internal OWLClassHierarchy(OWLOntology ontology)
        {
            //A restriction written in more axioms is one class, which only its structure tells (each copy has a blank node of its own):
            //every relation goes under the key equivalences use
            foreach (OWLSubClassOf subClassOf in ontology.GetClassAxiomsOfType<OWLSubClassOf>())
            {
                Relate(directSubClsExprs, subClassOf.SuperClassExpression, subClassOf.SubClassExpression);
                Relate(directSuperClsExprs, subClassOf.SubClassExpression, subClassOf.SuperClassExpression);
            }

            //EquivalentClasses(C1..CN) makes each member equivalent to all the others
            foreach (OWLEquivalentClasses equivalentClasses in ontology.GetClassAxiomsOfType<OWLEquivalentClasses>())
                RelateMembers(equivalentClsExprSets, equivalentClasses.ClassExpressions);

            //DisjointClasses(C1..CN) keeps each member apart from all the others
            foreach (OWLDisjointClasses disjointClasses in ontology.GetClassAxiomsOfType<OWLDisjointClasses>())
                RelateMembers(disjointClsExprSets, disjointClasses.ClassExpressions);

            foreach (OWLDisjointUnion disjointUnion in ontology.GetClassAxiomsOfType<OWLDisjointUnion>())
            {
                //DisjointUnion(C,CE1..CEn) makes only the parts pairwise disjoint: C is their union so it is never disjoint with them
                RelateMembers(disjointClsExprSets, disjointUnion.ClassExpressions);

                //The union includes each of its parts
                foreach (OWLClassExpression partClsExpr in disjointUnion.ClassExpressions)
                {
                    Relate(partClsExprs, disjointUnion.ClassIRI, partClsExpr);
                    Relate(wholeClsExprs, partClsExpr, disjointUnion.ClassIRI);
                }
            }

            #region Utilities
            //Records that the first class expression is related to the second one
            void Relate(Dictionary<string, List<OWLClassExpression>> relation, OWLClassExpression clsExpr, OWLClassExpression relatedClsExpr)
            {
                //A class gets its list at the first axiom relating it
                string clsExprKey = OWLClassAxiomHelper.GetEquivalenceKey(clsExpr);
                if (!relation.TryGetValue(clsExprKey, out List<OWLClassExpression> relatedClsExprs))
                {
                    relatedClsExprs = new List<OWLClassExpression>();
                    relation.Add(clsExprKey, relatedClsExprs);
                }
                relatedClsExprs.Add(relatedClsExpr);
            }

            //Records that the given class expressions are related to each other by one axiom
            void RelateMembers(Dictionary<string, List<List<OWLClassExpression>>> relation, List<OWLClassExpression> memberClsExprs)
            {
                //A member named twice by its axiom, as in the reflexive EquivalentClasses(C,C) of scm-cls, holds the set once
                foreach (string memberClsExprKey in memberClsExprs.Select(OWLClassAxiomHelper.GetEquivalenceKey).Distinct())
                {
                    //A class gets its sets at the first axiom naming it
                    if (!relation.TryGetValue(memberClsExprKey, out List<List<OWLClassExpression>> clsExprSets))
                    {
                        clsExprSets = new List<List<OWLClassExpression>>();
                        relation.Add(memberClsExprKey, clsExprSets);
                    }
                    clsExprSets.Add(memberClsExprs);
                }
            }
            #endregion
        }
        #endregion

        #region Methods
        /// <summary>
        /// Gives the class expressions directly or indirectly included in the given one.
        /// </summary>
        internal List<OWLClassExpression> GetSubClassesOf(OWLClassExpression clsExpr)
        {
            string clsExprKey = OWLClassAxiomHelper.GetEquivalenceKey(clsExpr);
            List<OWLClassExpression> equivClsExprs = GetEquivalentClasses(clsExpr);

            //SubClassOf(C1,C2) ^ SubClassOf(C2,C3) -> SubClassOf(C1,C3)
            //EquivalentClasses(C1,C2) ^ SubClassOf(C2,C3) -> SubClassOf(C1,C3)
            List<OWLClassExpression> subClsExprs = GetReachedClasses(equivClsExprs.Prepend(clsExpr), reachedClsExprKey => GetRelatedTo(reachedClsExprKey, directSubClsExprs));

            //SubClassOf(C1,C2) ^ EquivalentClasses(C2,C3) -> SubClassOf(C1,C3)
            subClsExprs.AddRange(subClsExprs.SelectMany(GetEquivalentClasses).ToList());

            //DisjointUnion(C1,(C2 C3)) -> SubClassOf(C2,C1) ^ SubClassOf(C3,C1)
            subClsExprs.AddRange(GetRelatedTo(clsExprKey, partClsExprs));

            //EquivalentClasses(C1,ObjectUnionOf(C2 C3)) -> SubClassOf(C2,C1) ^ SubClassOf(C3,C1)
            subClsExprs.AddRange(equivClsExprs.OfType<OWLObjectUnionOf>().SelectMany(objUnOf => objUnOf.ClassExpressions));

            //A class reached along more paths is one subclass
            return OWLExpressionHelper.RemoveDuplicates(subClsExprs);
        }

        /// <summary>
        /// Gives the class expressions directly or indirectly including the given one.
        /// </summary>
        internal List<OWLClassExpression> GetSuperClassesOf(OWLClassExpression clsExpr)
        {
            //SubClassOf(C1,C2) ^ SubClassOf(C2,C3) -> SubClassOf(C1,C3)
            //EquivalentClasses(C1,C2) ^ SubClassOf(C2,C3) -> SubClassOf(C1,C3)
            List<OWLClassExpression> superClsExprs = GetReachedClasses(GetEquivalentClasses(clsExpr).Prepend(clsExpr), reachedClsExprKey => GetRelatedTo(reachedClsExprKey, directSuperClsExprs));

            //SubClassOf(C1,C2) ^ EquivalentClasses(C2,C3) -> SubClassOf(C1,C3)
            superClsExprs.AddRange(superClsExprs.SelectMany(GetEquivalentClasses).ToList());

            //DisjointUnion(C1,(C2 C3)) -> SubClassOf(C2,C1) ^ SubClassOf(C3,C1)
            superClsExprs.AddRange(GetRelatedTo(OWLClassAxiomHelper.GetEquivalenceKey(clsExpr), wholeClsExprs));

            //A class reached along more paths is one superclass
            return OWLExpressionHelper.RemoveDuplicates(superClsExprs);
        }

        /// <summary>
        /// Gives the class expressions directly or indirectly equivalent to the given one, which is not among them.
        /// </summary>
        internal List<OWLClassExpression> GetEquivalentClasses(OWLClassExpression clsExpr)
        {
            //EquivalentClasses(C1,C2) ^ EquivalentClasses(C2,C3) -> EquivalentClasses(C1,C3)
            List<OWLClassExpression> reachedClsExprs = GetReachedClasses(new[] { clsExpr },
                clsExprKey => GetRelatedTo(clsExprKey, equivalentClsExprSets).SelectMany(equivClsExprSet => equivClsExprSet));

            //Copies of one expression met through different axioms are the same equivalent, while the given one is not its own
            HashSet<string> metClsExprKeys = new HashSet<string> { OWLClassAxiomHelper.GetEquivalenceKey(clsExpr) };
            return reachedClsExprs.Where(reachedClsExpr => metClsExprKeys.Add(OWLClassAxiomHelper.GetEquivalenceKey(reachedClsExpr))).ToList();
        }

        /// <summary>
        /// Gives the class expressions directly or indirectly disjoint with the given one.
        /// </summary>
        internal List<OWLClassExpression> GetDisjointClasses(OWLClassExpression clsExpr)
        {
            List<OWLClassExpression> disjClsExprs = new List<OWLClassExpression>();

            //EquivalentClasses(C1,C2) ^ DisjointClasses(C2,C3) -> DisjointClasses(C1,C3)
            //SubClassOf(C1,C2) ^ DisjointClasses(C2,C3) -> DisjointClasses(C1,C3)
            foreach (string includingClsExprKey in GetEquivalentClasses(clsExpr).Prepend(clsExpr)
                                                    .Concat(GetSuperClassesOf(clsExpr))
                                                    .Select(OWLClassAxiomHelper.GetEquivalenceKey)
                                                    .Distinct())
                //The class an axiom is read for is one of its members, disjoint with the others only
                disjClsExprs.AddRange(GetRelatedTo(includingClsExprKey, disjointClsExprSets).SelectMany(disjClsExprSet => disjClsExprSet)
                                       .Where(disjClsExpr => !string.Equals(OWLClassAxiomHelper.GetEquivalenceKey(disjClsExpr), includingClsExprKey)));

            //A class kept apart by more axioms is one disjoint class
            return OWLExpressionHelper.RemoveDuplicates(disjClsExprs);
        }

        /// <summary>
        /// Gives what the given relation says of the class expression having the given key.
        /// </summary>
        private static List<T> GetRelatedTo<T>(string clsExprKey, Dictionary<string, List<T>> relation)
            //A class that no axiom names in this relation is related to nothing
            => relation.TryGetValue(clsExprKey, out List<T> relatedItems) ? relatedItems : new List<T>();

        /// <summary>
        /// Gives the class expressions reached from the given ones by following the given relation at any depth.
        /// </summary>
        private static List<OWLClassExpression> GetReachedClasses(IEnumerable<OWLClassExpression> startClsExprs, Func<string, IEnumerable<OWLClassExpression>> getRelatedClsExprs)
        {
            //The keys already left behind stop the visit on cyclic axioms, while copies of an anonymous expression are all given,
            //since assertions are found by the blank node of the copy they name
            HashSet<string> visitedClsExprKeys = new HashSet<string>();
            HashSet<long> reachedClsExprIDs = new HashSet<long>();
            List<OWLClassExpression> reachedClsExprs = new List<OWLClassExpression>();

            //A hierarchy may be thousands of classes deep, more than nested calls could follow: the classes to open wait here, the next one on top
            Stack<string> pendingClsExprKeys = new Stack<string>(startClsExprs.Select(OWLClassAxiomHelper.GetEquivalenceKey).Reverse());
            while (pendingClsExprKeys.Count > 0)
            {
                //A class waiting from more than one path is opened once
                string clsExprKey = pendingClsExprKeys.Pop();
                if (!visitedClsExprKeys.Add(clsExprKey))
                    continue;

                //After reasoning each class is related to all those its relatives reach too: only the first meeting gives it to the answer
                List<OWLClassExpression> relatedClsExprs = getRelatedClsExprs(clsExprKey).ToList();
                reachedClsExprs.AddRange(relatedClsExprs.Where(relatedClsExpr => reachedClsExprIDs.Add(relatedClsExpr.GetIRI().PatternMemberID)));

                //The first related class is opened first, so that the answer follows the order of the axioms
                for (int relatedIndex = relatedClsExprs.Count - 1; relatedIndex >= 0; relatedIndex--)
                    pendingClsExprKeys.Push(OWLClassAxiomHelper.GetEquivalenceKey(relatedClsExprs[relatedIndex]));
            }

            return reachedClsExprs;
        }
        #endregion
    }
}