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
        {
            #region Utilities
            //Facility for recursive traversal of the OWLSubClassOf hierarchy
            List<OWLClassExpression> FindSubClassesOf(string classExprKey, List<OWLSubClassOf> axioms, HashSet<string> visitContext)
            {
                List<OWLClassExpression> foundSubClassExprs = new List<OWLClassExpression>();

                #region VisitContext
                if (!visitContext.Add(classExprKey))
                    return foundSubClassExprs;
                #endregion

                #region Discovery
                //A restriction written in more axioms is one class, which only its structure tells: each copy has a blank node of its own
                foreach (OWLSubClassOf axiom in axioms.Where(ax => string.Equals(GetEquivalenceKey(ax.SuperClassExpression), classExprKey)))
                    foundSubClassExprs.Add(axiom.SubClassExpression);

                //SubClassOf(C1,C2) ^ SubClassOf(C2,C3) -> SubClassOf(C1,C3)
                foreach (OWLClassExpression subClassExpr in foundSubClassExprs.ToList())
                    foundSubClassExprs.AddRange(FindSubClassesOf(GetEquivalenceKey(subClassExpr), axioms, visitContext));
                #endregion

                return foundSubClassExprs;
            }
            #endregion

            List<OWLClassExpression> subClassExprs = new List<OWLClassExpression>();
            if (ontology != null && classExpr != null)
            {
                string clsExprKey = GetEquivalenceKey(classExpr);
                HashSet<string> visitContext = new HashSet<string>();
                List<OWLSubClassOf> subClassOfAxs = GetClassAxiomsOfType<OWLSubClassOf>(ontology);
                List<OWLClassExpression> equivClassesOfClassExpr = GetEquivalentClasses(ontology, classExpr);

                //SubClassOf(C1,C2) ^ SubClassOf(C2,C3) -> SubClassOf(C1,C3)
                subClassExprs.AddRange(FindSubClassesOf(clsExprKey, subClassOfAxs, visitContext));

                //EquivalentClasses(C1,C2) ^ SubClassOf(C2,C3) -> SubClassOf(C1,C3)
                foreach (OWLClassExpression equivClassExpr in equivClassesOfClassExpr)
                    subClassExprs.AddRange(FindSubClassesOf(GetEquivalenceKey(equivClassExpr), subClassOfAxs, visitContext));

                //SubClassOf(C1,C2) ^ EquivalentClasses(C2,C3) -> SubClassOf(C1,C3)
                foreach (OWLClassExpression subClassExpr in subClassExprs.ToList())
                    subClassExprs.AddRange(GetEquivalentClasses(ontology, subClassExpr));

                //DisjointUnion(C1,(C2 C3)) -> SubClassOf(C2,C1) ^ SubClassOf(C3,C1)
                foreach (OWLDisjointUnion disjointUnion in GetClassAxiomsOfType<OWLDisjointUnion>(ontology).Where(ax => string.Equals(GetEquivalenceKey(ax.ClassIRI), clsExprKey)))
                    subClassExprs.AddRange(disjointUnion.ClassExpressions);

                //EquivalentClasses(C1,ObjectUnionOf(C2 C3)) -> SubClassOf(C2,C1) ^ SubClassOf(C3,C1)
                foreach (OWLObjectUnionOf objectUnionOf in equivClassesOfClassExpr.OfType<OWLObjectUnionOf>())
                    subClassExprs.AddRange(objectUnionOf.ClassExpressions);

                return OWLExpressionHelper.RemoveDuplicates(subClassExprs);
            }
            return subClassExprs;
        }

        /// <summary>
        /// Checks for the existence of an OWLSubClassOf axiom directly or indirectly relating the given mother->child class expressions in the T-BOX of the given ontology
        /// </summary>
        public static bool CheckIsSuperClassOf(this OWLOntology ontology, OWLClassExpression motherClassExpr, OWLClassExpression childClassExpr)
            => ontology != null && motherClassExpr != null && childClassExpr != null && GetSuperClassesOf(ontology, childClassExpr).Any(cex => cex.GetIRI().Equals(motherClassExpr.GetIRI()));

        /// <summary>
        /// Enlists the class expressions which are directly or indirectly related as mother to the given child class expression in the T-BOX of the given ontology
        /// </summary>
        public static List<OWLClassExpression> GetSuperClassesOf(this OWLOntology ontology, OWLClassExpression classExpr)
        {
            #region Utilities
            //Facility for recursive traversal of the OWLSubClassOf hierarchy
            List<OWLClassExpression> FindSuperClassesOf(string classExprKey, List<OWLSubClassOf> axioms, HashSet<string> visitContext)
            {
                List<OWLClassExpression> foundSuperClassExprs = new List<OWLClassExpression>();

                #region VisitContext
                if (!visitContext.Add(classExprKey))
                    return foundSuperClassExprs;
                #endregion

                #region Discovery
                //A restriction written in more axioms is one class, which only its structure tells: each copy has a blank node of its own
                foreach (OWLSubClassOf axiom in axioms.Where(ax => string.Equals(GetEquivalenceKey(ax.SubClassExpression), classExprKey)))
                    foundSuperClassExprs.Add(axiom.SuperClassExpression);

                //SubClassOf(C1,C2) ^ SubClassOf(C2,C3) -> SubClassOf(C1,C3)
                foreach (OWLClassExpression superClassExpr in foundSuperClassExprs.ToList())
                    foundSuperClassExprs.AddRange(FindSuperClassesOf(GetEquivalenceKey(superClassExpr), axioms, visitContext));
                #endregion

                return foundSuperClassExprs;
            }
            #endregion

            List<OWLClassExpression> superClassExprs = new List<OWLClassExpression>();
            if (ontology != null && classExpr != null)
            {
                string clsExprKey = GetEquivalenceKey(classExpr);
                HashSet<string> visitContext = new HashSet<string>();
                List<OWLSubClassOf> subClassOfAxs = GetClassAxiomsOfType<OWLSubClassOf>(ontology);

                //SubClassOf(C1,C2) ^ SubClassOf(C2,C3) -> SubClassOf(C1,C3)
                superClassExprs.AddRange(FindSuperClassesOf(clsExprKey, subClassOfAxs, visitContext));

                //EquivalentClasses(C1,C2) ^ SubClassOf(C2,C3) -> SubClassOf(C1,C3)
                foreach (OWLClassExpression equivClassExpr in GetEquivalentClasses(ontology, classExpr))
                    superClassExprs.AddRange(FindSuperClassesOf(GetEquivalenceKey(equivClassExpr), subClassOfAxs, visitContext));

                //SubClassOf(C1,C2) ^ EquivalentClasses(C2,C3) -> SubClassOf(C1,C3)
                foreach (OWLClassExpression superClassExpr in superClassExprs.ToList())
                    superClassExprs.AddRange(GetEquivalentClasses(ontology, superClassExpr));

                //DisjointUnion(C1,(C2 C3)) -> SubClassOf(C2,C1) ^ SubClassOf(C3,C1)
                foreach (OWLDisjointUnion disjointUnion in GetClassAxiomsOfType<OWLDisjointUnion>(ontology).Where(ax => ax.ClassExpressions.Any(cex => string.Equals(GetEquivalenceKey(cex), clsExprKey))))
                    superClassExprs.Add(disjointUnion.ClassIRI);

                return OWLExpressionHelper.RemoveDuplicates(superClassExprs);
            }
            return superClassExprs;
        }

        /// <summary>
        /// Checks for the existence of an OWLEquivalentClasses axiom directly or indirectly relating the given class expressions in the T-BOX of the given ontology
        /// </summary>
        public static bool CheckAreEquivalentClasses(this OWLOntology ontology, OWLClassExpression leftClassExpr, OWLClassExpression rightClassExpr)
            => ontology != null && leftClassExpr != null && rightClassExpr != null && GetEquivalentClasses(ontology, leftClassExpr).Any(cex => string.Equals(GetEquivalenceKey(cex), GetEquivalenceKey(rightClassExpr)));

        /// <summary>
        /// Enlists the class expressions which are directly or indirectly related as equivalent classes to the given class expression in the T-BOX of the given ontology
        /// </summary>
        public static List<OWLClassExpression> GetEquivalentClasses(this OWLOntology ontology, OWLClassExpression classExpr)
        {
            #region Utilities
            //Facility for recursive traversal of the OWLEquivalentClasses relations
            List<OWLClassExpression> FindEquivalentClasses(string classExprKey, List<OWLEquivalentClasses> axioms, HashSet<string> visitContext)
            {
                List<OWLClassExpression> foundEquivClassExprs = new List<OWLClassExpression>();

                #region VisitContext
                if (!visitContext.Add(classExprKey))
                    return foundEquivClassExprs;
                #endregion

                #region Discovery
                foreach (OWLEquivalentClasses axiom in axioms.Where(ax => ax.ClassExpressions.Any(cex => string.Equals(GetEquivalenceKey(cex), classExprKey))))
                    foundEquivClassExprs.AddRange(axiom.ClassExpressions);

                //EquivalentClass(C1,C2) ^ EquivalentClass(C2,C3) -> EquivalentClass(C1,C3)
                foreach (OWLClassExpression equivClassExpr in foundEquivClassExprs.ToList())
                    foundEquivClassExprs.AddRange(FindEquivalentClasses(GetEquivalenceKey(equivClassExpr), axioms, visitContext));
                #endregion

                //The given expression is not its own equivalent, while copies of one expression met through different axioms are the same equivalent
                foundEquivClassExprs.RemoveAll(cex => string.Equals(GetEquivalenceKey(cex), classExprKey));
                return foundEquivClassExprs.GroupBy(GetEquivalenceKey).Select(sameKeyExprs => sameKeyExprs.First()).ToList();
            }
            #endregion

            List<OWLClassExpression> equivClassExprs = new List<OWLClassExpression>();
            if (ontology != null && classExpr != null)
                equivClassExprs.AddRange(FindEquivalentClasses(GetEquivalenceKey(classExpr), GetClassAxiomsOfType<OWLEquivalentClasses>(ontology), new HashSet<string>()));
            return equivClassExprs;
        }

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
        {
            #region Utilities
            List<OWLClassExpression> FindDisjointClasses(string classExprKey, List<OWLDisjointClasses> axioms, List<OWLDisjointUnion> unionAxioms, HashSet<string> visitContext)
            {
                List<OWLClassExpression> foundDisjClassExprs = new List<OWLClassExpression>();

                #region VisitContext
                if (!visitContext.Add(classExprKey))
                    return foundDisjClassExprs;
                #endregion

                #region Discovery
                //A restriction written in more axioms is one class, which only its structure tells: each copy has a blank node of its own
                foreach (OWLDisjointClasses axiom in axioms.Where(ax => ax.ClassExpressions.Any(cex => string.Equals(GetEquivalenceKey(cex), classExprKey))))
                    foundDisjClassExprs.AddRange(axiom.ClassExpressions);

                //DisjointUnion(C,CE1..CEn) makes only the parts pairwise disjoint: C is their union so it is never disjoint with them
                foreach (OWLDisjointUnion unionAxiom in unionAxioms.Where(ax => ax.ClassExpressions.Any(cex => string.Equals(GetEquivalenceKey(cex), classExprKey))))
                    foundDisjClassExprs.AddRange(unionAxiom.ClassExpressions);
                #endregion

                foundDisjClassExprs.RemoveAll(cex => string.Equals(GetEquivalenceKey(cex), classExprKey));
                return OWLExpressionHelper.RemoveDuplicates(foundDisjClassExprs);
            }
            #endregion

            List<OWLClassExpression> disjClassExprs = new List<OWLClassExpression>();
            if (ontology != null && classExpr != null)
            {
                HashSet<string> visitContext = new HashSet<string>();
                List<OWLDisjointClasses> disjointClassAxioms = GetClassAxiomsOfType<OWLDisjointClasses>(ontology);
                List<OWLDisjointUnion> disjointUnionAxioms = GetClassAxiomsOfType<OWLDisjointUnion>(ontology);
                disjClassExprs.AddRange(FindDisjointClasses(GetEquivalenceKey(classExpr), disjointClassAxioms, disjointUnionAxioms, visitContext));

                //EquivalentClasses(C1,C2) ^ DisjointWith(C2,C3) -> DisjointWith(C1,C3)
                foreach (OWLClassExpression equivClassExpr in GetEquivalentClasses(ontology, classExpr))
                    disjClassExprs.AddRange(FindDisjointClasses(GetEquivalenceKey(equivClassExpr), disjointClassAxioms, disjointUnionAxioms, visitContext));

                //SubClassOf(C1,C2) ^ DisjointWith(C2,C3) -> DisjointWith(C1,C3)
                foreach (OWLClassExpression superClassExpr in GetSuperClassesOf(ontology, classExpr))
                    disjClassExprs.AddRange(FindDisjointClasses(GetEquivalenceKey(superClassExpr), disjointClassAxioms, disjointUnionAxioms, visitContext));
            }
            return OWLExpressionHelper.RemoveDuplicates(disjClassExprs);
        }
        #endregion
    }
}