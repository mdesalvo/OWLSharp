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

namespace OWLSharp.Reasoner
{
    internal static class OWLTBoxEquivalentClassesEntailment
    {
        internal static readonly string rulename = nameof(OWLEnums.OWLReasonerRules.TBoxEquivalentClassesEntailment);

        internal static List<OWLInference> ExecuteRule(OWLOntology ontology, OWLKnowledgeContext knowledgeContext)
        {
            List<OWLInference> inferences = new List<OWLInference>();

            //Equivalences are deduced only for the classes the ontology declares
            List<OWLClass> declaredClasses = ontology.GetDeclarationAxiomsOfType<OWLClass>()
                                                     .Select(ax => (OWLClass)ax.Entity)
                                                     .ToList();

            //Cheap short-circuit: skip the O(declaredClasses) scan below entirely when the T-Box has no EquivalentClasses axiom at all
            if (ontology.ClassAxioms.Any(clsAxm => clsAxm is OWLEquivalentClasses))
            {
                //EquivalentClasses(C1,C2) ^ EquivalentClasses(C2,C3) -> EquivalentClasses(C1,C3)
                foreach (OWLClass declaredClass in declaredClasses)
                {
                    foreach (OWLClassExpression equivalentClass in knowledgeContext.GetTBoxView(declaredClass).EquivClsExprs)
                    {
                        OWLEquivalentClasses inference = new OWLEquivalentClasses(new List<OWLClassExpression> { declaredClass, equivalentClass }) { IsInference=true };
                        inference.GetXML();
                        inferences.Add(new OWLInference(rulename, inference));
                    }
                }
            }

            //Cheap short-circuit: two classes can include each other only through SubClassOf axioms
            if (ontology.ClassAxioms.Any(clsAxm => clsAxm is OWLSubClassOf))
            {
                //Superclasses of every declared class, direct or reached through other inclusions and equivalences, kept by IRI: each class is met again
                //as superclass of the classes it includes, so they are looked up once; an anonymous superclass is read with a fresh blank node in every axiom
                //and never matches a declared class, which leaves the rule to pairs of named classes
                Dictionary<string, HashSet<string>> superClassIRIsByClassIRI = declaredClasses.GroupBy(declaredClass => declaredClass.GetIRI().ToString())
                                                                                              .ToDictionary(sameIRIClasses => sameIRIClasses.Key,
                                                                                                            sameIRIClasses => new HashSet<string>(knowledgeContext.GetSuperClassesView(sameIRIClasses.First())
                                                                                                                                                          .Select(superClass => superClass.GetIRI().ToString())));

                //SubClassOf(C1,C2) ^ SubClassOf(C2,C1) -> EquivalentClasses(C1,C2)
                foreach (KeyValuePair<string, HashSet<string>> classSuperClassIRIs in superClassIRIsByClassIRI)
                {
                    //A superclass is equivalent to the class when it is in turn included in it; the class itself is skipped, since SubClassOf(C,C) makes it
                    //its own superclass and its reflexive equivalence belongs to scm-cls
                    foreach (string superClassIRI in classSuperClassIRIs.Value.Where(superClassIRI => !string.Equals(superClassIRI, classSuperClassIRIs.Key)
                                                                                                        && superClassIRIsByClassIRI.TryGetValue(superClassIRI, out HashSet<string> superClassIRIsOfSuperClass)
                                                                                                        && superClassIRIsOfSuperClass.Contains(classSuperClassIRIs.Key)))
                    {
                        OWLEquivalentClasses inference = new OWLEquivalentClasses(new List<OWLClassExpression> { new OWLClass(new RDFResource(classSuperClassIRIs.Key)), new OWLClass(new RDFResource(superClassIRI)) }) { IsInference=true };
                        inference.GetXML();
                        inferences.Add(new OWLInference(rulename, inference));
                    }
                }
            }

            return inferences;
        }
    }
}