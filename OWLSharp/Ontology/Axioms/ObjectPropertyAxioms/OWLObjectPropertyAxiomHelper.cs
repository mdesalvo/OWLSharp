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

using System.Collections.Generic;
using System.Linq;
using RDFSharp.Model;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLObjectPropertyAxiomHelper simplifies object property axiom modeling and analysis with a set of facilities
    /// </summary>
    public static class OWLObjectPropertyAxiomHelper
    {
        #region Methods
        /// <summary>
        /// Enlists the given type of object property axiom from the T-BOX of the given ontology
        /// </summary>
        public static List<T> GetObjectPropertyAxiomsOfType<T>(this OWLOntology ontology) where T : OWLObjectPropertyAxiom
            => ontology?.ObjectPropertyAxioms.OfType<T>().ToList() ?? new List<T>();

        /// <summary>
        /// Checks if the given ontology has the given object property axiom in its T-BOX
        /// </summary>
        public static bool CheckHasObjectPropertyAxiom<T>(this OWLOntology ontology, T objectPropertyAxiom) where T : OWLObjectPropertyAxiom
            => GetObjectPropertyAxiomsOfType<T>(ontology).Any(ax => string.Equals(ax.GetXML(), objectPropertyAxiom?.GetXML()));

        /// <summary>
        /// Declares the given object property axiom to the T-BOX of the given ontology
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static void DeclareObjectPropertyAxiom<T>(this OWLOntology ontology, T objectPropertyAxiom) where T : OWLObjectPropertyAxiom
        {
            #region Guards
            if (objectPropertyAxiom == null)
                throw new OWLException($"Cannot declare object property axiom because given '{nameof(objectPropertyAxiom)}' parameter is null");
            #endregion

            //Looking for a copy at each declaration would make populating an ontology quadratic (#171): the uses of the ontology drop the copies in one pass
            ontology?.ObjectPropertyAxioms.Add(objectPropertyAxiom);
        }

        /// <summary>
        /// Checks for the existence of an OWLSubObjectPropertyOf axiom directly or indirectly relating the given child->mother object property expressions in the T-BOX of the given ontology
        /// </summary>
        public static bool CheckIsSubObjectPropertyOf(this OWLOntology ontology, OWLObjectPropertyExpression childObjPropExpr, OWLObjectPropertyExpression motherObjPropExpr)
            => ontology != null && childObjPropExpr != null && motherObjPropExpr != null && GetSubObjectPropertiesOf(ontology, motherObjPropExpr).Any(opex => opex.GetIRI().Equals(childObjPropExpr.GetIRI()));

        /// <summary>
        /// Enlists the object property expressions which are directly or indirectly related as children to the given mother object property expression in the T-BOX of the given ontology
        /// </summary>
        public static List<OWLObjectPropertyExpression> GetSubObjectPropertiesOf(this OWLOntology ontology, OWLObjectPropertyExpression objPropExpr)
        {
            #region Utilities
            //Facility for recursive traversal of the OWLSubObjectPropertyOf hierarchy
            List<OWLObjectPropertyExpression> FindSubObjectPropertiesOf(OWLObjectPropertyExpression visitingObjPropExpr, List<OWLSubObjectPropertyOf> axioms, HashSet<(long, bool)> visitContext)
            {
                List<OWLObjectPropertyExpression> foundSubObjPropExprs = new List<OWLObjectPropertyExpression>();
                (RDFResource visitingObjPropIRI, bool isVisitingInverse) = GetObjectPropertyIRIAndInversion(visitingObjPropExpr);

                #region VisitContext
                if (!visitContext.Add((visitingObjPropIRI.PatternMemberID, isVisitingInverse)))
                    return foundSubObjPropExprs;
                #endregion

                #region Discovery
                //SubObjectPropertyOf(ObjectInverseOf(P1),ObjectInverseOf(P2)) states SubObjectPropertyOf(P1,P2): an axiom written on the other
                //side of the visiting property is read on its side by inverting both members (OWL 2 Direct Semantics 2.2.1, Table 2)
                foreach (OWLSubObjectPropertyOf axiom in axioms.Where(ax => ax.SubObjectPropertyExpression != null))
                {
                    (RDFResource superObjPropIRI, bool isSuperInverse) = GetObjectPropertyIRIAndInversion(axiom.SuperObjectPropertyExpression);
                    if (superObjPropIRI.Equals(visitingObjPropIRI))
                        foundSubObjPropExprs.Add(isSuperInverse == isVisitingInverse ? axiom.SubObjectPropertyExpression : InvertObjectPropertyExpression(axiom.SubObjectPropertyExpression));
                }

                //SubObjectPropertyOf(P1,P2) ^ SubObjectPropertyOf(P2,P3) -> SubObjectPropertyOf(P1,P3)
                foreach (OWLObjectPropertyExpression subObjPropExpr in foundSubObjPropExprs.ToList())
                    foundSubObjPropExprs.AddRange(FindSubObjectPropertiesOf(subObjPropExpr, axioms, visitContext));
                #endregion

                return foundSubObjPropExprs;
            }
            #endregion

            List<OWLObjectPropertyExpression> subObjPropExprs = new List<OWLObjectPropertyExpression>();
            if (ontology != null && objPropExpr != null)
            {
                HashSet<(long, bool)> visitContext = new HashSet<(long, bool)>();
                List<OWLSubObjectPropertyOf> subObjPropOfAxs = GetObjectPropertyAxiomsOfType<OWLSubObjectPropertyOf>(ontology);

                //SubObjectPropertyOf(P1,P2) ^ SubObjectPropertyOf(P2,P3) -> SubObjectPropertyOf(P1,P3)
                subObjPropExprs.AddRange(FindSubObjectPropertiesOf(objPropExpr, subObjPropOfAxs, visitContext));

                //EquivalentObjectProperties(P1,P2) ^ SubObjectPropertyOf(P2,P3) -> SubObjectPropertyOf(P1,P3)
                foreach (OWLObjectPropertyExpression equivObjPropExpr in GetEquivalentObjectProperties(ontology, objPropExpr))
                    subObjPropExprs.AddRange(FindSubObjectPropertiesOf(equivObjPropExpr, subObjPropOfAxs, visitContext));

                //SubObjectPropertyOf(P1,P2) ^ EquivalentObjectProperties(P2,P3) -> SubObjectPropertyOf(P1,P3)
                foreach (OWLObjectPropertyExpression subObjPropExpr in subObjPropExprs.ToList())
                    subObjPropExprs.AddRange(GetEquivalentObjectProperties(ontology, subObjPropExpr));

                return OWLExpressionHelper.RemoveDuplicates(subObjPropExprs);
            }
            return subObjPropExprs;
        }

        /// <summary>
        /// Checks for the existence of an OWLSubObjectPropertyOf axiom directly or indirectly relating the given mother->child object property expressions in the T-BOX of the given ontology
        /// </summary>
        public static bool CheckIsSuperObjectPropertyOf(this OWLOntology ontology, OWLObjectPropertyExpression motherObjPropExpr, OWLObjectPropertyExpression childObjPropExpr)
            => ontology != null && motherObjPropExpr != null && childObjPropExpr != null && GetSuperObjectPropertiesOf(ontology, childObjPropExpr).Any(opex => opex.GetIRI().Equals(motherObjPropExpr.GetIRI()));

        /// <summary>
        /// Enlists the object property expressions which are directly or indirectly related as mother to the given child object property expression in the T-BOX of the given ontology
        /// </summary>
        public static List<OWLObjectPropertyExpression> GetSuperObjectPropertiesOf(this OWLOntology ontology, OWLObjectPropertyExpression objPropExpr)
        {
            #region Utilities
            //Facility for recursive traversal of the OWLSubObjectPropertyOf hierarchy
            List<OWLObjectPropertyExpression> FindSuperObjectPropertiesOf(OWLObjectPropertyExpression visitingObjPropExpr, List<OWLSubObjectPropertyOf> axioms, HashSet<(long, bool)> visitContext)
            {
                List<OWLObjectPropertyExpression> foundSuperObjPropExprs = new List<OWLObjectPropertyExpression>();
                (RDFResource visitingObjPropIRI, bool isVisitingInverse) = GetObjectPropertyIRIAndInversion(visitingObjPropExpr);

                #region VisitContext
                if (!visitContext.Add((visitingObjPropIRI.PatternMemberID, isVisitingInverse)))
                    return foundSuperObjPropExprs;
                #endregion

                #region Discovery
                //A property chain axiom has no single sub property, so it says nothing about the super properties of one property.
                //SubObjectPropertyOf(ObjectInverseOf(P1),ObjectInverseOf(P2)) states SubObjectPropertyOf(P1,P2): an axiom written on the other
                //side of the visiting property is read on its side by inverting both members (OWL 2 Direct Semantics 2.2.1, Table 2)
                foreach (OWLSubObjectPropertyOf axiom in axioms.Where(ax => ax.SubObjectPropertyExpression != null))
                {
                    (RDFResource subObjPropIRI, bool isSubInverse) = GetObjectPropertyIRIAndInversion(axiom.SubObjectPropertyExpression);
                    if (subObjPropIRI.Equals(visitingObjPropIRI))
                        foundSuperObjPropExprs.Add(isSubInverse == isVisitingInverse ? axiom.SuperObjectPropertyExpression : InvertObjectPropertyExpression(axiom.SuperObjectPropertyExpression));
                }

                //SubObjectPropertyOf(P1,P2) ^ SubObjectPropertyOf(P2,P3) -> SubObjectPropertyOf(P1,P3)
                foreach (OWLObjectPropertyExpression superObjPropExpr in foundSuperObjPropExprs.ToList())
                    foundSuperObjPropExprs.AddRange(FindSuperObjectPropertiesOf(superObjPropExpr, axioms, visitContext));
                #endregion

                return foundSuperObjPropExprs;
            }
            #endregion

            List<OWLObjectPropertyExpression> superObjPropExprs = new List<OWLObjectPropertyExpression>();
            if (ontology != null && objPropExpr != null)
            {
                HashSet<(long, bool)> visitContext = new HashSet<(long, bool)>();
                List<OWLSubObjectPropertyOf> subObjPropOfAxs = GetObjectPropertyAxiomsOfType<OWLSubObjectPropertyOf>(ontology);

                //SubObjectPropertyOf(P1,P2) ^ SubObjectPropertyOf(P2,P3) -> SubObjectPropertyOf(P1,P3)
                superObjPropExprs.AddRange(FindSuperObjectPropertiesOf(objPropExpr, subObjPropOfAxs, visitContext));

                //EquivalentObjectProperties(P1,P2) ^ SubObjectPropertyOf(P2,P3) -> SubObjectPropertyOf(P1,P3)
                foreach (OWLObjectPropertyExpression equivObjPropExpr in GetEquivalentObjectProperties(ontology, objPropExpr))
                    superObjPropExprs.AddRange(FindSuperObjectPropertiesOf(equivObjPropExpr, subObjPropOfAxs, visitContext));

                //SubObjectPropertyOf(P1,P2) ^ EquivalentObjectProperties(P2,P3) -> SubObjectPropertyOf(P1,P3)
                foreach (OWLObjectPropertyExpression superObjPropExpr in superObjPropExprs.ToList())
                    superObjPropExprs.AddRange(GetEquivalentObjectProperties(ontology, superObjPropExpr));

                return OWLExpressionHelper.RemoveDuplicates(superObjPropExprs);
            }
            return superObjPropExprs;
        }

        /// <summary>
        /// Checks for the existence of an OWLEquivalentObjectProperties axiom directly or indirectly relating the given object property expressions in the T-BOX of the given ontology
        /// </summary>
        public static bool CheckAreEquivalentObjectProperties(this OWLOntology ontology, OWLObjectPropertyExpression leftObjPropExpr, OWLObjectPropertyExpression rightObjPropExpr)
            => ontology != null && leftObjPropExpr != null && rightObjPropExpr != null && GetEquivalentObjectProperties(ontology, leftObjPropExpr).Any(oex => oex.GetIRI().Equals(rightObjPropExpr.GetIRI()));

        /// <summary>
        /// Enlists the object property expressions which are directly or indirectly related as equivalent object properties to the given object property expression in the T-BOX of the given ontology
        /// </summary>
        public static List<OWLObjectPropertyExpression> GetEquivalentObjectProperties(this OWLOntology ontology, OWLObjectPropertyExpression objPropExpr)
        {
            #region Utilities
            //Facility for recursive traversal of the OWLEquivalentObjectProperties relations
            List<OWLObjectPropertyExpression> FindEquivalentObjectProperties(RDFResource objPropExprIRI, List<OWLEquivalentObjectProperties> axioms, HashSet<long> visitContext)
            {
                List<OWLObjectPropertyExpression> foundEquivObjPropExprs = new List<OWLObjectPropertyExpression>();

                #region VisitContext
                if (!visitContext.Add(objPropExprIRI.PatternMemberID))
                    return foundEquivObjPropExprs;
                #endregion

                #region Discovery
                foreach (OWLEquivalentObjectProperties axiom in axioms.Where(ax => ax.ObjectPropertyExpressions.Any(opex => opex.GetIRI().Equals(objPropExprIRI))))
                    foundEquivObjPropExprs.AddRange(axiom.ObjectPropertyExpressions);

                //EquivalentObjectProperties(P1,P2) ^ EquivalentObjectProperties(P2,P3) -> EquivalentObjectProperties(P1,P3)
                foreach (OWLObjectPropertyExpression equivObjPropExpr in foundEquivObjPropExprs.ToList())
                    foundEquivObjPropExprs.AddRange(FindEquivalentObjectProperties(equivObjPropExpr.GetIRI(), axioms, visitContext));
                #endregion

                foundEquivObjPropExprs.RemoveAll(res => res.GetIRI().Equals(objPropExprIRI));
                return OWLExpressionHelper.RemoveDuplicates(foundEquivObjPropExprs);
            }
            #endregion

            List<OWLObjectPropertyExpression> equivObjPropExprs = new List<OWLObjectPropertyExpression>();
            if (ontology != null && objPropExpr != null)
                equivObjPropExprs.AddRange(FindEquivalentObjectProperties(objPropExpr.GetIRI(), GetObjectPropertyAxiomsOfType<OWLEquivalentObjectProperties>(ontology), new HashSet<long>()));
            return equivObjPropExprs;
        }

        /// <summary>
        /// Checks for the existence of an OWLDisjointObjectProperties axiom directly or indirectly relating the given object property expressions in the T-BOX of the given ontology
        /// </summary>
        public static bool CheckAreDisjointObjectProperties(this OWLOntology ontology, OWLObjectPropertyExpression leftObjPropExpr, OWLObjectPropertyExpression rightObjPropExpr)
            => ontology != null && leftObjPropExpr != null && rightObjPropExpr != null && GetDisjointObjectProperties(ontology, leftObjPropExpr).Any(opex => opex.GetIRI().Equals(rightObjPropExpr.GetIRI()));

        /// <summary>
        /// Enlists the object property expressions which are directly or indirectly related as disjoint object properties to the given object property expression in the T-BOX of the given ontology
        /// </summary>
        public static List<OWLObjectPropertyExpression> GetDisjointObjectProperties(this OWLOntology ontology, OWLObjectPropertyExpression objPropExpr)
        {
            List<OWLObjectPropertyExpression> disjointObjPropExprs = new List<OWLObjectPropertyExpression>();
            if (ontology != null && objPropExpr != null)
            {
                RDFResource objPropExprIRI = objPropExpr.GetIRI();

                //We can only enlist explicitly declared disjoint object properties: no other kind
                //of reasoning is possible, since this relation is technically a constraint.
                foreach (OWLDisjointObjectProperties axiom in GetObjectPropertyAxiomsOfType<OWLDisjointObjectProperties>(ontology).Where(ax => ax.ObjectPropertyExpressions.Any(dp => dp.GetIRI().Equals(objPropExprIRI))))
                    disjointObjPropExprs.AddRange(axiom.ObjectPropertyExpressions);

                disjointObjPropExprs.RemoveAll(res => res.GetIRI().Equals(objPropExprIRI));
                return OWLExpressionHelper.RemoveDuplicates(disjointObjPropExprs);
            }
            return disjointObjPropExprs;
        }

        /// <summary>
        /// Checks for the existence of an OWLFunctionalObjectProperty axiom about the given object property expression in the T-BOX of the given ontology
        /// </summary>
        public static bool CheckHasFunctionalObjectProperty(this OWLOntology ontology, OWLObjectPropertyExpression objPropExpr)
            => ontology != null && objPropExpr != null && GetObjectPropertyAxiomsOfType<OWLFunctionalObjectProperty>(ontology).Any(fop => fop.ObjectPropertyExpression.GetIRI().Equals(objPropExpr.GetIRI()));

        /// <summary>
        /// Checks for the existence of an OWLInverseFunctionalObjectProperty axiom about the given object property expression in the T-BOX of the given ontology
        /// </summary>
        public static bool CheckHasInverseFunctionalObjectProperty(this OWLOntology ontology, OWLObjectPropertyExpression objPropExpr)
            => ontology != null && objPropExpr != null && GetObjectPropertyAxiomsOfType<OWLInverseFunctionalObjectProperty>(ontology).Any(ifop => ifop.ObjectPropertyExpression.GetIRI().Equals(objPropExpr.GetIRI()));

        /// <summary>
        /// Checks for the existence of an OWLSymmetricObjectProperty axiom about the given object property expression in the T-BOX of the given ontology
        /// </summary>
        public static bool CheckHasSymmetricObjectProperty(this OWLOntology ontology, OWLObjectPropertyExpression objPropExpr)
            => ontology != null && objPropExpr != null && GetObjectPropertyAxiomsOfType<OWLSymmetricObjectProperty>(ontology).Any(sop => sop.ObjectPropertyExpression.GetIRI().Equals(objPropExpr.GetIRI()));

        /// <summary>
        /// Checks for the existence of an OWLAsymmetricObjectProperty axiom about the given object property expression in the T-BOX of the given ontology
        /// </summary>
        public static bool CheckHasAsymmetricObjectProperty(this OWLOntology ontology, OWLObjectPropertyExpression objPropExpr)
            => ontology != null && objPropExpr != null && GetObjectPropertyAxiomsOfType<OWLAsymmetricObjectProperty>(ontology).Any(asop => asop.ObjectPropertyExpression.GetIRI().Equals(objPropExpr.GetIRI()));

        /// <summary>
        /// Checks for the existence of an OWLReflexiveObjectProperty axiom about the given object property expression in the T-BOX of the given ontology
        /// </summary>
        public static bool CheckHasReflexiveObjectProperty(this OWLOntology ontology, OWLObjectPropertyExpression objPropExpr)
            => ontology != null && objPropExpr != null && GetObjectPropertyAxiomsOfType<OWLReflexiveObjectProperty>(ontology).Any(rop => rop.ObjectPropertyExpression.GetIRI().Equals(objPropExpr.GetIRI()));

        /// <summary>
        /// Checks for the existence of an OWLIrreflexiveObjectProperty axiom about the given object property expression in the T-BOX of the given ontology
        /// </summary>
        public static bool CheckHasIrreflexiveObjectProperty(this OWLOntology ontology, OWLObjectPropertyExpression objPropExpr)
            => ontology != null && objPropExpr != null && GetObjectPropertyAxiomsOfType<OWLIrreflexiveObjectProperty>(ontology).Any(irop => irop.ObjectPropertyExpression.GetIRI().Equals(objPropExpr.GetIRI()));

        /// <summary>
        /// Checks for the existence of an OWLTransitiveObjectProperty axiom about the given object property expression in the T-BOX of the given ontology
        /// </summary>
        public static bool CheckHasTransitiveObjectProperty(this OWLOntology ontology, OWLObjectPropertyExpression objPropExpr)
            => ontology != null && objPropExpr != null && GetObjectPropertyAxiomsOfType<OWLTransitiveObjectProperty>(ontology).Any(top => top.ObjectPropertyExpression.GetIRI().Equals(objPropExpr.GetIRI()));

        /// <summary>
        /// Checks whether the given object property expression is non-simple in the given ontology (OWL2 DL, section 11.1)
        /// </summary>
        internal static bool CheckIsNonSimpleObjectProperty(this OWLOntology ontology, OWLObjectPropertyExpression objPropExpr)
        {
            //Without a property there is nothing that could break the OWL2 DL restrictions on simple properties
            if (ontology == null || objPropExpr == null)
                return false;

            //An inverse is non-simple exactly when its property is, since both are entailed by the same composite axioms
            OWLObjectPropertyExpression namedObjPropExpr = objPropExpr is OWLObjectInverseOf objInverseOf ? objInverseOf.ObjectProperty : objPropExpr;

            //A property defined as the superproperty of a chain is composite: its pairs are built by joining other pairs
            HashSet<long> chainSuperPropertyIDs = new HashSet<long>(GetObjectPropertyAxiomsOfType<OWLSubObjectPropertyOf>(ontology)
                                                                     .Where(ax => ax.SubObjectPropertyChain != null)
                                                                     .Select(ax => ax.SuperObjectPropertyExpression.GetIRI().PatternMemberID));

            //Non-simplicity flows upward: a property is non-simple when it, or any of its subproperties, is transitive or chain-defined,
            //while a subproperty of a transitive property stays simple (e.g. a functional hasMother under a transitive hasAncestor)
            return new List<OWLObjectPropertyExpression> { namedObjPropExpr }
                    .Concat(GetSubObjectPropertiesOf(ontology, namedObjPropExpr))
                    .Any(opex => CheckHasTransitiveObjectProperty(ontology, opex) || chainSuperPropertyIDs.Contains(opex.GetIRI().PatternMemberID));
        }

        /// <summary>
        /// Tells the named object property an expression is about and whether the expression is its inverse
        /// </summary>
        private static (RDFResource, bool) GetObjectPropertyIRIAndInversion(OWLObjectPropertyExpression objPropExpr)
            //Every ObjectInverseOf instance has its own anonymous IRI, so two inverses of the same property can only be matched through it
            => objPropExpr is OWLObjectInverseOf objInverseOf ? (objInverseOf.ObjectProperty.GetIRI(), true) : (objPropExpr.GetIRI(), false);

        /// <summary>
        /// Gives the inverse of the given object property expression, reading ObjectInverseOf(ObjectInverseOf(P)) as P
        /// </summary>
        private static OWLObjectPropertyExpression InvertObjectPropertyExpression(OWLObjectPropertyExpression objPropExpr)
            //OWL 2 has no double inverse: the inverse of an inverse is the named property itself (Structural Specification 6.1.1)
            => objPropExpr is OWLObjectInverseOf objInverseOf ? (OWLObjectPropertyExpression)objInverseOf.ObjectProperty : new OWLObjectInverseOf((OWLObjectProperty)objPropExpr);
        #endregion
    }
}