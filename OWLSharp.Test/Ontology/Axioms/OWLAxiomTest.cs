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
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using OWLSharp.Test.Ontology.Expressions;
using RDFSharp.Model;

namespace OWLSharp.Test.Ontology.Axioms;

[TestClass]
public class OWLAxiomTest
{
    #region Tests
    //Every axiom type holding expressions must declare them: otherwise the profilers would miss what is written in it
    [TestMethod]
    public void ShouldDeclareNestedExpressionsOfEveryAxiomType()
    {
        List<string> undeclaringTypes = typeof(OWLAxiom).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(OWLAxiom)) && OWLExpressionTest.HoldsExpressions(type))
            .Where(type => type.GetMethod("PushNestedExpressions", BindingFlags.Instance | BindingFlags.NonPublic)!.DeclaringType != type)
            .Select(type => type.Name)
            .ToList();

        Assert.IsEmpty(undeclaringTypes, string.Join(", ", undeclaringTypes));
    }

    //Each axiom type pushes exactly the expressions written at its top, a chain giving its members and a HasKey both kinds of property
    [TestMethod]
    public void ShouldPushNestedExpressionsOfEveryAxiomType()
    {
        OWLClass a = new OWLClass(new RDFResource("ex:A")), b = new OWLClass(new RDFResource("ex:B")), c = new OWLClass(new RDFResource("ex:C"));
        OWLObjectProperty p = new OWLObjectProperty(new RDFResource("ex:p")), q = new OWLObjectProperty(new RDFResource("ex:q")), r = new OWLObjectProperty(new RDFResource("ex:r"));
        OWLDataProperty d = new OWLDataProperty(new RDFResource("ex:d")), e = new OWLDataProperty(new RDFResource("ex:e"));
        OWLAnnotationProperty ap = new OWLAnnotationProperty(new RDFResource("ex:ap")), aq = new OWLAnnotationProperty(new RDFResource("ex:aq"));
        OWLNamedIndividual i = new OWLNamedIndividual(new RDFResource("ex:i"));
        OWLAnonymousIndividual x = new OWLAnonymousIndividual("x");
        OWLLiteral l = new OWLLiteral(new RDFTypedLiteral("1", RDFModelEnums.RDFDatatypes.XSD_INTEGER));
        OWLDatatype integer = new OWLDatatype(RDFVocabulary.XSD.INTEGER), named = new OWLDatatype(new RDFResource("ex:dt"));
        (OWLAxiom Axiom, OWLExpression[] Nested)[] cases =
        [
            (new OWLClassAssertion(a, i), [a, i]),
            (new OWLObjectPropertyAssertion(p, i, x), [p, i, x]),
            (new OWLNegativeObjectPropertyAssertion(p, x, i), [p, x, i]),
            (new OWLDataPropertyAssertion(d, i, l), [d, i, l]),
            (new OWLNegativeDataPropertyAssertion(d, x, l), [d, x, l]),
            (new OWLSameIndividual([i, x]), [i, x]),
            (new OWLDifferentIndividuals([i, x]), [i, x]),
            (new OWLSubClassOf(a, b), [a, b]),
            (new OWLEquivalentClasses([a, b]), [a, b]),
            (new OWLDisjointClasses([a, b]), [a, b]),
            (new OWLDisjointUnion(a, [b, c]), [a, b, c]),
            (new OWLSubObjectPropertyOf(p, q), [p, q]),
            (new OWLSubObjectPropertyOf(new OWLObjectPropertyChain([p, q]), r), [p, q, r]),
            (new OWLEquivalentObjectProperties([p, q]), [p, q]),
            (new OWLDisjointObjectProperties([p, q]), [p, q]),
            (new OWLInverseObjectProperties(p, q), [p, q]),
            (new OWLObjectPropertyDomain(p, a), [p, a]),
            (new OWLObjectPropertyRange(p, a), [p, a]),
            (new OWLFunctionalObjectProperty(p), [p]),
            (new OWLInverseFunctionalObjectProperty(p), [p]),
            (new OWLReflexiveObjectProperty(p), [p]),
            (new OWLIrreflexiveObjectProperty(p), [p]),
            (new OWLSymmetricObjectProperty(p), [p]),
            (new OWLAsymmetricObjectProperty(p), [p]),
            (new OWLTransitiveObjectProperty(p), [p]),
            (new OWLSubDataPropertyOf(d, e), [d, e]),
            (new OWLEquivalentDataProperties([d, e]), [d, e]),
            (new OWLDisjointDataProperties([d, e]), [d, e]),
            (new OWLDataPropertyDomain(d, a), [d, a]),
            (new OWLDataPropertyRange(d, integer), [d, integer]),
            (new OWLFunctionalDataProperty(d), [d]),
            (new OWLDatatypeDefinition(named, integer), [named, integer]),
            (new OWLHasKey(a, [p]), [a, p]),
            (new OWLHasKey(a, [d]), [a, d]),
            (new OWLDeclaration(a), [a]),
            (new OWLAnnotationAssertion(ap, new RDFResource("ex:s"), l), [ap, l]),
            (new OWLAnnotationAssertion(ap, new RDFResource("ex:s"), new RDFResource("ex:o")), [ap]),
            (new OWLAnnotationPropertyDomain(ap, new RDFResource("ex:D")), [ap]),
            (new OWLAnnotationPropertyRange(ap, new RDFResource("ex:R")), [ap]),
            (new OWLSubAnnotationPropertyOf(ap, aq), [ap, aq])
        ];

        foreach ((OWLAxiom axiom, OWLExpression[] nested) in cases)
            CollectionAssert.AreEquivalent(nested, PushedBy(axiom), axiom.GetType().Name);
    }

    //The annotations of an axiom say something about the axiom, not about the domain
    [TestMethod]
    public void ShouldNotPushAnnotationsOfAxiom()
    {
        OWLClass a = new OWLClass(new RDFResource("ex:A")), b = new OWLClass(new RDFResource("ex:B"));
        OWLSubClassOf subClassOf = new OWLSubClassOf(a, b);
        subClassOf.Annotations.Add(new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), new OWLLiteral(new RDFPlainLiteral("note"))));

        CollectionAssert.AreEquivalent(new OWLExpression[] { a, b }, PushedBy(subClassOf));
    }
    #endregion

    #region Utilities
    //The expressions pushed at the top of the axiom, the missing ones left out
    private static List<OWLExpression> PushedBy(OWLAxiom axiom)
    {
        Stack<OWLExpression> nestedExpressions = new Stack<OWLExpression>();
        axiom.PushNestedExpressions(nestedExpressions);
        return nestedExpressions.Where(nestedExpression => nestedExpression != null).ToList();
    }
    #endregion
}
