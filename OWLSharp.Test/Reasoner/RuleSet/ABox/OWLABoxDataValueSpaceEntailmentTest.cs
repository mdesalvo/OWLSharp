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
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;

namespace OWLSharp.Test.Reasoner;

[TestClass]
public class OWLABoxDataValueSpaceEntailmentTest
{
    #region Tests
    [TestMethod]
    public void ShouldEntailTheOnlyAdmittedValues()
    {
        //Each case gives the axioms and the values that the individual must have for the property
        (string Title, OWLAxiom[] Axioms, string[] Values)[] cases =
        [
            ("range of the property",
             [ new OWLDataPropertyRange(DP, Datatype(RDFVocabulary.XSD.NON_NEGATIVE_INTEGER)), new OWLClassAssertion(new OWLDataSomeValuesFrom(DP, Datatype(RDFVocabulary.XSD.NON_POSITIVE_INTEGER)), I) ], ["0"]),
            ("universal restriction of the class",
             [ new OWLSubClassOf(C, new OWLDataSomeValuesFrom(DP, OneOf(1, 2))), new OWLSubClassOf(C, new OWLDataAllValuesFrom(DP, OneOf(2, 3))), new OWLClassAssertion(C, I) ], ["2"]),
            ("restrictions inside an intersection",
             [ new OWLClassAssertion(new OWLObjectIntersectionOf([ new OWLDataSomeValuesFrom(DP, OneOf(1, 2)), new OWLDataAllValuesFrom(DP, OneOf(2, 3)) ]), I) ], ["2"]),
            ("minimum cardinality reached by all the values",
             [ new OWLClassAssertion(new OWLDataMinCardinality(DP, 2, OneOf(4, 5)), I) ], ["4", "5"]),
            ("bounds reaching each other",
             [ new OWLClassAssertion(new OWLDataSomeValuesFrom(DP, Between(4, 9)), I), new OWLClassAssertion(new OWLDataAllValuesFrom(DP, Between(0, 4)), I) ], ["4"]),
            ("exact cardinality on the range of the property",
             [ new OWLDataPropertyRange(DP, OneOf(7)), new OWLClassAssertion(new OWLDataExactCardinality(DP, 1), I) ], ["7"]),
            ("value left by a negative assertion",
             [ new OWLClassAssertion(new OWLDataSomeValuesFrom(DP, OneOf(1, 2)), I), new OWLNegativeDataPropertyAssertion(DP, I, Decimal("1.0")) ], ["2"]),
            ("value left by a disjoint property",
             [ new OWLDisjointDataProperties([DP, DP2]), new OWLClassAssertion(new OWLDataSomeValuesFrom(DP, OneOf(1, 2)), I), new OWLDataPropertyAssertion(DP2, I, Decimal("1.0")) ], ["2"]),
            ("values left to a minimum cardinality",
             [ new OWLDisjointDataProperties([DP, DP2]), new OWLClassAssertion(new OWLDataMinCardinality(DP, 2, OneOf(1, 2, 3, 4)), I),
               new OWLNegativeDataPropertyAssertion(DP, I, Integer(1)), new OWLDataPropertyAssertion(DP2, I, Integer(4)) ], ["2", "3"]),

            //Nothing certain
            ("values denied to another individual or for another property",
             [ new OWLClassAssertion(new OWLDataSomeValuesFrom(DP, OneOf(1, 2)), I), new OWLNegativeDataPropertyAssertion(DP, J, Integer(1)), new OWLNegativeDataPropertyAssertion(DP2, I, Integer(1)) ], []),
            ("value of a property that is not disjoint",
             [ new OWLClassAssertion(new OWLDataSomeValuesFrom(DP, OneOf(1, 2)), I), new OWLDataPropertyAssertion(DP2, I, Integer(1)) ], []),
            ("only value denied", [ new OWLClassAssertion(new OWLDataSomeValuesFrom(DP, OneOf(1)), I), new OWLNegativeDataPropertyAssertion(DP, I, Integer(1)) ], []),
            ("integers between 2 bounds", [ new OWLClassAssertion(new OWLDataMinCardinality(DP, 2, Between(4, 5)), I) ], []),
            ("2 values to choose from", [ new OWLClassAssertion(new OWLDataSomeValuesFrom(DP, OneOf(1, 2)), I) ], []),
            ("a universal restriction demands no value", [ new OWLClassAssertion(new OWLDataAllValuesFrom(DP, OneOf(1)), I) ], []),
            ("a minimum of zero demands no value", [ new OWLClassAssertion(new OWLDataMinCardinality(DP, 0, OneOf(1)), I) ], []),
            ("universal restriction of a sub property",
             [ new OWLSubDataPropertyOf(DP2, DP), new OWLClassAssertion(new OWLDataAllValuesFrom(DP2, OneOf(2)), I), new OWLClassAssertion(new OWLDataSomeValuesFrom(DP, OneOf(1, 2)), I) ], [])
        ];

        foreach ((string title, OWLAxiom[] axioms, string[] values) in cases)
        {
            OWLOntology ontology = Ontology(axioms);
            List<OWLInference> inferences = OWLABoxDataValueSpaceEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));
            Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference && string.Equals(inf.RuleName, OWLABoxDataValueSpaceEntailment.rulename)), title);
            Assert.AreEqual(string.Join(" ", values), string.Join(" ", inferences.Select(inf => ((OWLDataPropertyAssertion)inf.Axiom).Literal.Value).Order()), title);
            Assert.IsTrue(inferences.TrueForAll(inf => ((OWLDataPropertyAssertion)inf.Axiom).DataProperty.GetIRI().Equals(DP.GetIRI())
                                                        && ((OWLDataPropertyAssertion)inf.Axiom).IndividualExpression.GetIRI().Equals(I.GetIRI())), title);
        }
    }

    [TestMethod]
    public async Task ShouldEntailTheOnlyAdmittedValueThroughReasonerAsync()
    {
        OWLOntology ontology = Ontology(
            new OWLDataPropertyRange(DP, Datatype(RDFVocabulary.XSD.NON_NEGATIVE_INTEGER)),
            new OWLClassAssertion(new OWLDataSomeValuesFrom(DP, Datatype(RDFVocabulary.XSD.NON_POSITIVE_INTEGER)), I));
        OWLReasonerReport report = await OWLReasoner.Default.ApplyToOntologyAsync(ontology);

        Assert.IsTrue(report.Inferences.Exists(inf => string.Equals(inf.RuleName, OWLABoxDataValueSpaceEntailment.rulename)
                                                       && inf.Axiom is OWLDataPropertyAssertion { Literal.Value: "0" }));
    }
    #endregion

    #region Utilities
    private static readonly OWLClass C = new OWLClass(new RDFResource("ex:C"));
    private static readonly OWLDataProperty DP = new OWLDataProperty(new RDFResource("ex:dp"));
    private static readonly OWLDataProperty DP2 = new OWLDataProperty(new RDFResource("ex:dp2"));
    private static readonly OWLNamedIndividual I = new OWLNamedIndividual(new RDFResource("ex:I"));
    private static readonly OWLNamedIndividual J = new OWLNamedIndividual(new RDFResource("ex:J"));

    private static OWLDatatype Datatype(RDFResource datatypeIRI)
        => new OWLDatatype(datatypeIRI);

    private static OWLLiteral Integer(int value)
        => new OWLLiteral(new RDFTypedLiteral(value.ToString(), RDFModelEnums.RDFDatatypes.XSD_INTEGER));

    private static OWLLiteral Decimal(string value)
        => new OWLLiteral(new RDFTypedLiteral(value, RDFModelEnums.RDFDatatypes.XSD_DECIMAL));

    private static OWLDataOneOf OneOf(params int[] values)
        => new OWLDataOneOf(values.Select(Integer).ToList());

    private static OWLDatatypeRestriction Between(int min, int max)
        => new OWLDatatypeRestriction(Datatype(RDFVocabulary.XSD.INTEGER), [
            new OWLFacetRestriction(Integer(min), RDFVocabulary.XSD.MIN_INCLUSIVE), new OWLFacetRestriction(Integer(max), RDFVocabulary.XSD.MAX_INCLUSIVE) ]);

    //Builds an ontology from axioms of any kind
    private static OWLOntology Ontology(params OWLAxiom[] axioms)
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        foreach (OWLAxiom axiom in axioms)
            ontology.DeclareAxiom(axiom);
        return ontology;
    }
    #endregion
}