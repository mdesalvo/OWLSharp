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
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using RDFSharp.Model;

namespace OWLSharp.Test.Ontology.Expressions;

[TestClass]
public class OWLExpressionTest
{
    #region Tests
    //Every expression type holding other expressions must declare them: otherwise the profilers would miss what is nested in it
    [TestMethod]
    public void ShouldDeclareNestedExpressionsOfEveryCompositeExpressionType()
    {
        List<string> undeclaringTypes = typeof(OWLExpression).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(OWLExpression)) && HoldsExpressions(type))
            .Where(type => type.GetMethod("PushNestedExpressions", BindingFlags.Instance | BindingFlags.NonPublic)!.DeclaringType != type)
            .Select(type => type.Name)
            .ToList();

        Assert.IsEmpty(undeclaringTypes, string.Join(", ", undeclaringTypes));
    }

    //Each composite expression pushes exactly the expressions it holds one level down, while entities, individuals and literals push none
    [TestMethod]
    public void ShouldPushNestedExpressionsOfEveryExpressionType()
    {
        OWLClass a = new OWLClass(new RDFResource("ex:A")), b = new OWLClass(new RDFResource("ex:B"));
        OWLObjectProperty p = new OWLObjectProperty(new RDFResource("ex:p"));
        OWLDataProperty d = new OWLDataProperty(new RDFResource("ex:d"));
        OWLNamedIndividual i = new OWLNamedIndividual(new RDFResource("ex:i"));
        OWLAnonymousIndividual x = new OWLAnonymousIndividual("x");
        OWLLiteral l1 = new OWLLiteral(new RDFTypedLiteral("1", RDFModelEnums.RDFDatatypes.XSD_INTEGER));
        OWLLiteral l2 = new OWLLiteral(new RDFPlainLiteral("two"));
        OWLDatatype integer = new OWLDatatype(RDFVocabulary.XSD.INTEGER), str = new OWLDatatype(RDFVocabulary.XSD.STRING);
        (OWLExpression Expression, OWLExpression[] Nested)[] cases =
        [
            (a, []), (p, []), (d, []), (i, []), (x, []), (l1, []), (integer, []),
            (new OWLObjectIntersectionOf([a, b]), [a, b]),
            (new OWLObjectUnionOf([a, b]), [a, b]),
            (new OWLObjectComplementOf(a), [a]),
            (new OWLObjectOneOf([i, x]), [i, x]),
            (new OWLObjectSomeValuesFrom(p, a), [p, a]),
            (new OWLObjectAllValuesFrom(p, a), [p, a]),
            (new OWLObjectHasValue(p, x), [p, x]),
            (new OWLObjectHasSelf(p), [p]),
            (new OWLObjectMinCardinality(p, 1, a), [p, a]),
            (new OWLObjectMaxCardinality(p, 1), [p]),
            (new OWLObjectExactCardinality(p, 1, a), [p, a]),
            (new OWLDataSomeValuesFrom(d, integer), [d, integer]),
            (new OWLDataAllValuesFrom(d, integer), [d, integer]),
            (new OWLDataHasValue(d, l1), [d, l1]),
            (new OWLDataMinCardinality(d, 1, integer), [d, integer]),
            (new OWLDataMaxCardinality(d, 1), [d]),
            (new OWLDataExactCardinality(d, 1, integer), [d, integer]),
            (new OWLObjectInverseOf(p), [p]),
            (new OWLDataIntersectionOf([integer, str]), [integer, str]),
            (new OWLDataUnionOf([integer, str]), [integer, str]),
            (new OWLDataComplementOf(integer), [integer]),
            (new OWLDataOneOf([l1, l2]), [l1, l2]),
            (new OWLDatatypeRestriction(integer, [new OWLFacetRestriction(l1, RDFVocabulary.XSD.MIN_INCLUSIVE)]), [integer, l1]),
            (new OWLDatatypeRestriction(integer, null), [integer])
        ];

        foreach ((OWLExpression expression, OWLExpression[] nested) in cases)
            CollectionAssert.AreEquivalent(nested, PushedBy(expression), expression.GetType().Name);
    }

    //A list with no members in an OWL2/XML document is read as missing
    [TestMethod]
    public void ShouldPushNothingForMissingList()
    {
        Stack<OWLExpression> nestedExpressions = new Stack<OWLExpression>();

        OWLExpression.PushEach<OWLClassExpression>(nestedExpressions, null);

        Assert.IsEmpty(nestedExpressions);
    }
    #endregion

    #region Utilities
    //The expressions pushed one level down, the missing ones (an unqualified filler) left out
    private static List<OWLExpression> PushedBy(OWLExpression expression)
    {
        Stack<OWLExpression> nestedExpressions = new Stack<OWLExpression>();
        expression.PushNestedExpressions(nestedExpressions);
        return nestedExpressions.Where(nestedExpression => nestedExpression != null).ToList();
    }

    //A type holds expressions when one of its properties is an expression, a list of them, a chain or the facets of a restriction
    internal static bool HoldsExpressions(Type type)
        => type.GetProperties(BindingFlags.Instance | BindingFlags.Public).Any(property =>
               typeof(OWLExpression).IsAssignableFrom(property.PropertyType)
               || (property.PropertyType.IsGenericType && property.PropertyType.GetGenericTypeDefinition() == typeof(List<>)
                   && (typeof(OWLExpression).IsAssignableFrom(property.PropertyType.GetGenericArguments()[0]) || property.PropertyType.GetGenericArguments()[0] == typeof(OWLFacetRestriction)))
               || property.PropertyType == typeof(OWLObjectPropertyChain));
    #endregion
}
