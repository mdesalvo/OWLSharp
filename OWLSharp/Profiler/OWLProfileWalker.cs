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
using OWLSharp.Ontology;

namespace OWLSharp.Profiler
{
    /// <summary>
    /// OWLProfileWalker gives the EL, QL and RL profilers the parts of an ontology their grammars constrain, one kind of part per method.
    /// </summary>
    internal static class OWLProfileWalker
    {
        /// <summary>
        /// Inverts a subClassExpression/superClassExpression position, leaving equivClassExpression unchanged
        /// </summary>
        internal static OWLEnums.OWLClassExpressionPosition InvertPosition(OWLEnums.OWLClassExpressionPosition position)
        {
            //ObjectComplementOf is the only construct of the QL/RL grammars that flips polarity: admitted as superclass,
            //it wraps a subclass operand. No grammar admits it in equivClassExpression, so that position stays as it is
            switch (position)
            {
                case OWLEnums.OWLClassExpressionPosition.SubClass:
                    return OWLEnums.OWLClassExpressionPosition.SuperClass;
                case OWLEnums.OWLClassExpressionPosition.SuperClass:
                    return OWLEnums.OWLClassExpressionPosition.SubClass;
                default:
                    return position;
            }
        }

        /// <summary>
        /// Walks SubClassOf, EquivalentClasses and DisjointClasses, yielding each class expression with its axiom and grammar position
        /// </summary>
        internal static IEnumerable<(OWLClassAxiom Axiom, OWLClassExpression ClassExpression, OWLEnums.OWLClassExpressionPosition Position)> WalkClassAxioms(OWLOntology ontology)
        {
            //The two sides of SubClassOf obey different productions in QL and RL (e.g. RL: union only as subclass, universal only as superclass)
            foreach (OWLSubClassOf subClassOf in ontology.GetClassAxiomsOfType<OWLSubClassOf>())
            {
                yield return (subClassOf, subClassOf.SubClassExpression, OWLEnums.OWLClassExpressionPosition.SubClass);
                yield return (subClassOf, subClassOf.SuperClassExpression, OWLEnums.OWLClassExpressionPosition.SuperClass);
            }

            //RL gives the members of EquivalentClasses a production of their own, narrower than both sides of SubClassOf
            foreach (OWLEquivalentClasses equivalentClasses in ontology.GetClassAxiomsOfType<OWLEquivalentClasses>())
                foreach (OWLClassExpression classExpression in equivalentClasses.ClassExpressions)
                    yield return (equivalentClasses, classExpression, OWLEnums.OWLClassExpressionPosition.EquivalentClass);

            //QL and RL write every member of DisjointClasses as a subClassExpression
            foreach (OWLDisjointClasses disjointClasses in ontology.GetClassAxiomsOfType<OWLDisjointClasses>())
                foreach (OWLClassExpression classExpression in disjointClasses.ClassExpressions)
                    yield return (disjointClasses, classExpression, OWLEnums.OWLClassExpressionPosition.SubClass);
        }

        /// <summary>
        /// Walks ObjectPropertyDomain, ObjectPropertyRange and DataPropertyDomain, yielding each class expression with its axiom
        /// </summary>
        internal static IEnumerable<(OWLAxiom Axiom, OWLClassExpression ClassExpression)> WalkPropertyDomainRangeClassExpressions(OWLOntology ontology)
        {
            //A domain or a range is always a superclass (ObjectPropertyDomain(P,C) is SubClassOf(ObjectSomeValuesFrom(P,owl:Thing),C)):
            //no position is yielded, since EL has none and QL/RL pass SuperClass themselves
            foreach (OWLObjectPropertyDomain domain in ontology.GetObjectPropertyAxiomsOfType<OWLObjectPropertyDomain>())
                yield return (domain, domain.ClassExpression);
            foreach (OWLObjectPropertyRange range in ontology.GetObjectPropertyAxiomsOfType<OWLObjectPropertyRange>())
                yield return (range, range.ClassExpression);
            foreach (OWLDataPropertyDomain domain in ontology.GetDataPropertyAxiomsOfType<OWLDataPropertyDomain>())
                yield return (domain, domain.ClassExpression);
        }

        /// <summary>
        /// Walks DataPropertyRange, yielding each data range with its axiom
        /// </summary>
        internal static IEnumerable<(OWLAxiom Axiom, OWLDataRangeExpression DataRangeExpression)> WalkPropertyRangeDataRanges(OWLOntology ontology)
        {
            //The range of a data property is a data range reached without a class expression in between
            foreach (OWLDataPropertyRange range in ontology.GetDataPropertyAxiomsOfType<OWLDataPropertyRange>())
                yield return (range, range.DataRangeExpression);
        }

        /// <summary>
        /// Walks the logical axioms, yielding each one with the expressions written in it outside its annotations
        /// </summary>
        internal static IEnumerable<(OWLAxiom Axiom, List<OWLExpression> Expressions)> WalkAxiomExpressions(OWLOntology ontology)
        {
            //Declarations and annotation axioms are left out: they state nothing about the individuals of the domain
            IEnumerable<OWLAxiom> logicalAxioms = ontology.ClassAxioms.Cast<OWLAxiom>()
                .Concat(ontology.ObjectPropertyAxioms)
                .Concat(ontology.DataPropertyAxioms)
                .Concat(ontology.DatatypeDefinitionAxioms)
                .Concat(ontology.KeyAxioms)
                .Concat(ontology.AssertionAxioms);

            //Checking the 3 profiles walks every axiom 3 times: one list serves all the axioms of a walk, so that the profiler allocates
            //as little as before these checks. Each caller reads the expressions of an axiom before asking for the next one
            List<OWLExpression> axiomExpressions = new List<OWLExpression>();

            //The expressions still to open wait on a stack instead of a chain of calls: an expression nested at any depth cannot overflow the call stack
            Stack<OWLExpression> pendingExpressions = new Stack<OWLExpression>();
            foreach (OWLAxiom axiom in logicalAxioms)
            {
                //The expressions are read from the model the axiom is held in, never from its annotations: the profile grammars leave their values free
                axiomExpressions.Clear();
                axiom.PushNestedExpressions(pendingExpressions);
                while (pendingExpressions.Count > 0)
                {
                    //A missing part (the filler of an unqualified cardinality) holds nothing
                    OWLExpression expression = pendingExpressions.Pop();
                    if (expression == null)
                        continue;

                    //Every expression met on the way is gathered, from the composite ones down to entities, individuals and literals
                    axiomExpressions.Add(expression);
                    expression.PushNestedExpressions(pendingExpressions);
                }

                //The stack is empty once every expression of the axiom has been opened: its expressions are complete
                yield return (axiom, axiomExpressions);
            }
        }
    }
}