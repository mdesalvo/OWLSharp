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

using OWLSharp.Ontology;
using RDFSharp.Model;
using System.Collections.Generic;
using System.Linq;

namespace OWLSharp.Validator
{
    /// <summary>
    /// <para>W3C OWL2 RL/RDF: cax-dw (A-Box shared-ClassAssertion check, Error: a genuine ontology inconsistency). The T-Box overlap check
    /// against SubClassOf/EquivalentClasses, the self-disjointness check and the check on unsatisfiable classes are an OWLSharp extension
    /// (Warning, not Error: the clash only forces the involved classes to be equivalent to owl:Nothing, which is a modeling smell rather
    /// than an ontology-level inconsistency by itself)</para>
    /// </summary>
    internal static class OWLDisjointClassesAnalysis
    {
        internal static readonly string rulename = nameof(OWLEnums.OWLValidatorRules.DisjointClassesAnalysis);
        internal const string rulesugg = "Class expressions should not belong at the same time to DisjointClasses and SubClassOf/EquivalentClasses axioms: this forces them to be equivalent to owl:Nothing!";
        internal const string rulesugg2 = "There should not be class expressions belonging to a DisjointClasses axiom and having a class assertion on the same individual!";
        internal const string rulesugg3 = "There should not be classes that are sub classes of two classes stated disjoint: this forces them to be equivalent to owl:Nothing!";

        /// <summary>
        /// What the T-Box and the A-Box say of a class named by DisjointClasses axioms, under the keys and the identities the checks compare.
        /// </summary>
        private sealed class ClassKnowledge
        {
            //The keys of its equivalent classes, against which the other members of the axiom are sought
            internal HashSet<string> EquivClsKeys { get; set; }

            //Its subclasses, among which the unsatisfiable classes are named in the issues
            internal List<OWLClassExpression> SubClsExprs { get; set; }

            //The keys of its subclasses, where a subsumption or a subclass shared with another member is sought
            internal HashSet<string> SubClsKeys { get; set; }

            //The keys of its superclasses, where a subsumption is sought from below when the hierarchy misses it from above
            internal HashSet<string> SuperClsKeys { get; set; }

            //The identities of its individuals, also through equality, which no other member of the axiom may share
            internal HashSet<long> IdvIDs { get; set; }
        }

        internal static List<OWLIssue> ExecuteRule(OWLOntology ontology, OWLKnowledgeContext knowledgeContext)
        {
            List<OWLIssue> issues = new List<OWLIssue>();

            List<OWLDisjointClasses> disjClassesAxioms = ontology.GetClassAxiomsOfType<OWLDisjointClasses>();
            if (disjClassesAxioms.Count > 0)
            {
                //What the T-Box and the A-Box say of each class named by the axioms, known by the key equivalences use: after reasoning the axioms
                //are thousands, since every disjointness is carried down the hierarchy, while the classes they name are a few dozen
                Dictionary<string, ClassKnowledge> classKnowledge = new Dictionary<string, ClassKnowledge>();
                string nothingKey = RDFVocabulary.OWL.NOTHING.ToString();

                foreach (OWLDisjointClasses disjClasses in disjClassesAxioms)
                {
                    //The members of the axiom with their keys, each class read from the T-Box and the A-Box at its first axiom
                    List<(string ClsKey, ClassKnowledge Knowledge)> disjMembers = new List<(string, ClassKnowledge)>();
                    foreach (OWLClassExpression clsExpr in disjClasses.ClassExpressions)
                    {
                        //A class met for the first time gets its equivalents, its subclasses, its superclasses and its individuals (also through equality),
                        //compared by key and by identity: two copies of an anonymous expression are the same class, whatever their blank nodes
                        string clsKey = OWLClassAxiomHelper.GetEquivalenceKey(clsExpr);
                        if (!classKnowledge.TryGetValue(clsKey, out ClassKnowledge clsKnowledge))
                        {
                            (List<OWLClassExpression> equivClsExprs, List<OWLClassExpression> subClsExprs) = knowledgeContext.GetTBoxView(clsExpr);
                            clsKnowledge = new ClassKnowledge
                            {
                                EquivClsKeys = new HashSet<string>(equivClsExprs.Select(OWLClassAxiomHelper.GetEquivalenceKey)),
                                SubClsExprs = subClsExprs,
                                SubClsKeys = new HashSet<string>(subClsExprs.Select(OWLClassAxiomHelper.GetEquivalenceKey)),
                                SuperClsKeys = new HashSet<string>(knowledgeContext.GetSuperClassesView(clsExpr).Select(OWLClassAxiomHelper.GetEquivalenceKey)),
                                IdvIDs = new HashSet<long>(ontology.GetIndividualsOf(clsExpr, true, knowledgeContext).Select(idvExpr => idvExpr.GetIRI().PatternMemberID))
                            };
                            classKnowledge.Add(clsKey, clsKnowledge);
                        }
                        disjMembers.Add((clsKey, clsKnowledge));
                    }

                    //DisjointClasses(CLS1,CLS2) ^ SubClassOf(CLS1,CLS2) -> WARNING
                    //DisjointClasses(CLS1,CLS2) ^ SubClassOf(CLS2,CLS1) -> WARNING
                    //DisjointClasses(CLS1,CLS2) ^ EquivalentClasses(CLS1,CLS2) -> WARNING
                    //DisjointClasses(CLS,CLS) -> WARNING
                    //Warning, not Error: this combination only forces the involved classes to be equivalent to owl:Nothing (an
                    //unsatisfiable-class modeling smell), not an ontology-level inconsistency -- that only follows if some individual
                    //is actually (or entailed to be) a member of one of them, which is exactly what the A-BOX Analysis below checks.
                    //One violating pair is enough for the axiom, which is reported once
                    #region T-BOX Analysis
                    bool violatesTBox = false;
                    for (int i = 0; i < disjMembers.Count && !violatesTBox; i++)
                        for (int j = i + 1; j < disjMembers.Count; j++)
                        {
                            //owl:Nothing is below every class and disjoint with every class, so a pair holding it clashes with nothing
                            (string outerKey, ClassKnowledge outerKnowledge) = disjMembers[i];
                            (string innerKey, ClassKnowledge innerKnowledge) = disjMembers[j];
                            if (string.Equals(outerKey, nothingKey) || string.Equals(innerKey, nothingKey))
                                continue;

                            //A class repeated in the axiom is disjoint with itself. A subsumption is sought from both ends, below the one and above
                            //the other: the hierarchy reaches an anonymous expression only through its own copy, so a copy in the axiom misses it from below
                            if (string.Equals(outerKey, innerKey)
                                 || innerKnowledge.SubClsKeys.Contains(outerKey) || outerKnowledge.SuperClsKeys.Contains(innerKey)
                                 || outerKnowledge.SubClsKeys.Contains(innerKey) || innerKnowledge.SuperClsKeys.Contains(outerKey)
                                 || outerKnowledge.EquivClsKeys.Contains(innerKey))
                            {
                                violatesTBox = true;
                                issues.Add(new OWLIssue(
                                    OWLEnums.OWLIssueSeverity.Warning,
                                    rulename,
                                    $"Violated DisjointClasses axiom (T-BOX) with signature: '{disjClasses.GetXML()}'",
                                    rulesugg));
                                break;
                            }
                        }
                    #endregion

                    //SubClassOf*(CLS,CLS1) ^ SubClassOf*(CLS,CLS2) ^ DisjointClasses(CLS1,CLS2) -> WARNING
                    //Warning, not Error: such a class is equivalent to owl:Nothing (a modeling smell) and only its individuals would make the ontology inconsistent
                    #region Unsatisfiable Classes
                    //A class below several disjoint pairs of the same axiom is reported once: the issue is per (axiom,class)
                    HashSet<string> unsatisfiableClassKeys = new HashSet<string>();
                    for (int i = 0; i < disjMembers.Count; i++)
                        for (int j = i + 1; j < disjMembers.Count; j++)
                        {
                            //A class below both members of the pair (and being none of them) can have no individuals;
                            //owl:Nothing is below every class once the schema is reasoned and being empty is its very definition
                            (string outerKey, ClassKnowledge outerKnowledge) = disjMembers[i];
                            (string innerKey, ClassKnowledge innerKnowledge) = disjMembers[j];
                            foreach (OWLClassExpression commonSubClass in outerKnowledge.SubClsExprs)
                            {
                                //The common subclass is found by key in the subclasses of the other member, so that its copies count as one class
                                string commonSubClassKey = OWLClassAxiomHelper.GetEquivalenceKey(commonSubClass);
                                if (!string.Equals(commonSubClassKey, outerKey)
                                     && !string.Equals(commonSubClassKey, innerKey)
                                     && !string.Equals(commonSubClassKey, nothingKey)
                                     && innerKnowledge.SubClsKeys.Contains(commonSubClassKey)
                                     && unsatisfiableClassKeys.Add(commonSubClassKey))
                                {
                                    issues.Add(new OWLIssue(
                                        OWLEnums.OWLIssueSeverity.Warning,
                                        rulename,
                                        $"Violated DisjointClasses axiom (T-BOX) with signature: '{disjClasses.GetXML()}' (unsatisfiable class: '{commonSubClass.GetIRI()}')",
                                        rulesugg3));
                                }
                            }
                        }
                    #endregion

                    //DisjointClasses(CLS1,CLS2) ^ ClassAssertion(CLS1,IDV) ^ ClassAssertion(CLS2,IDV) -> ERROR
                    //An individual met in a second member of the axiom belongs to two classes stated disjoint: one such individual is enough for the axiom
                    #region A-BOX Analysis
                    HashSet<long> metIdvIDs = new HashSet<long>();
                    foreach ((string _, ClassKnowledge memberKnowledge) in disjMembers)
                    {
                        //The members of each class join those of the classes before it, unless they share one with them
                        if (metIdvIDs.Overlaps(memberKnowledge.IdvIDs))
                        {
                            issues.Add(new OWLIssue(
                                OWLEnums.OWLIssueSeverity.Error,
                                rulename,
                                $"Violated DisjointClasses axiom (A-BOX) with signature: '{disjClasses.GetXML()}'",
                                rulesugg2));
                            break;
                        }
                        metIdvIDs.UnionWith(memberKnowledge.IdvIDs);
                    }
                    #endregion
                }
            }

            return issues;
        }
    }
}