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
using OWLSharp.Validator;
using RDFSharp.Model;

namespace OWLSharp.Test.Validator;

[TestClass]
public class OWLDataValueSpaceAnalysisTest
{
    #region Tests
    [TestMethod]
    public void ShouldAnalyzeDataValueSpaces()
    {
        //Each case gives the axioms and how many contradictions they hold
        (string Title, OWLAxiom[] Axioms, int IssuesCount)[] cases =
        [
            ("crossing facets",
             [ new OWLSubClassOf(C, new OWLDataAllValuesFrom(DP, Between(0, 10))), new OWLSubClassOf(C, new OWLDataSomeValuesFrom(DP, Between(18, 99))), new OWLClassAssertion(C, I) ], 1),
            ("disjoint value spaces",
             [ new OWLDataPropertyRange(DP, Datatype(RDFVocabulary.XSD.STRING)), new OWLClassAssertion(new OWLDataSomeValuesFrom(DP, Datatype(RDFVocabulary.XSD.INTEGER)), I) ], 1),
            ("fewer values than the minimum", [ new OWLClassAssertion(new OWLDataMinCardinality(DP, 3, OneOf(4, 5)), I) ], 1),
            ("one error for a member of 2 classes of the restriction",
             [ new OWLSubClassOf(C, new OWLDataMinCardinality(DP, 3, OneOf(4, 5))), new OWLSubClassOf(D, C), new OWLClassAssertion(C, I), new OWLClassAssertion(D, I) ], 1),
            ("more values than an unqualified minimum finds in the range",
             [ new OWLDataPropertyRange(DP, Datatype(RDFVocabulary.XSD.BOOLEAN)), new OWLClassAssertion(new OWLDataExactCardinality(DP, 3), I) ], 1),
            ("asserted value out of a universal restriction",
             [ new OWLClassAssertion(new OWLDataAllValuesFrom(DP, OneOf(1)), I), new OWLDataPropertyAssertion(DP, Integer(2)) { IndividualExpression = I } ], 1),
            ("all the values denied by negative assertions",
             [ new OWLClassAssertion(new OWLDataSomeValuesFrom(DP, OneOf(1, 2)), I), new OWLNegativeDataPropertyAssertion(DP, I, Integer(1)), new OWLNegativeDataPropertyAssertion(DP, I, Integer(2)) ], 1),
            ("all the values denied by a negative assertion and by a disjoint property",
             [ new OWLDisjointDataProperties([DP, DP2]), new OWLClassAssertion(new OWLDataSomeValuesFrom(DP, OneOf(1, 2)), I),
               new OWLNegativeDataPropertyAssertion(DP, I, Integer(1)), new OWLDataPropertyAssertion(DP2, I, Integer(2)) ], 1),
            ("fewer values than the minimum once the denied one is taken away",
             [ new OWLClassAssertion(new OWLDataMinCardinality(DP, 2, OneOf(4, 5)), I), new OWLNegativeDataPropertyAssertion(DP, I, Integer(4)) ], 1),

            //No contradiction
            ("a value left by the denied ones",
             [ new OWLClassAssertion(new OWLDataSomeValuesFrom(DP, OneOf(1, 2)), I), new OWLNegativeDataPropertyAssertion(DP, I, Integer(1)) ], 0),
            ("enough values", [ new OWLClassAssertion(new OWLDataMinCardinality(DP, 2, Between(4, 5)), I) ], 0),
            ("bounds around the values out of a universal restriction",
             [ new OWLClassAssertion(new OWLDataSomeValuesFrom(DP, Between(1, 3)), I), new OWLClassAssertion(new OWLDataAllValuesFrom(DP, new OWLDataComplementOf(OneOf(1, 3))), I) ], 0),
            ("a class without members", [ new OWLSubClassOf(C, new OWLDataSomeValuesFrom(DP, new OWLDataIntersectionOf([ OneOf(1), OneOf(2) ]))) ], 0),
            ("asserted value in a universal restriction",
             [ new OWLClassAssertion(new OWLDataAllValuesFrom(DP, OneOf(1)), I), new OWLDataPropertyAssertion(DP, Integer(1)) { IndividualExpression = I } ], 0),
            ("asserted value of another property",
             [ new OWLClassAssertion(new OWLDataAllValuesFrom(DP, OneOf(1)), I), new OWLDataPropertyAssertion(DP2, Integer(2)) { IndividualExpression = I } ], 0)
        ];

        foreach ((string title, OWLAxiom[] axioms, int issuesCount) in cases)
        {
            OWLOntology ontology = Ontology(axioms);
            List<OWLIssue> issues = OWLDataValueSpaceAnalysis.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));
            Assert.HasCount(issuesCount, issues, title);
            Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error
                                                    && string.Equals(iss.RuleName, OWLDataValueSpaceAnalysis.rulename)
                                                    && iss.Suggestion is OWLDataValueSpaceAnalysis.rulesugg or OWLDataValueSpaceAnalysis.rulesugg2), title);
        }
    }

    [TestMethod]
    public async Task ShouldAnalyzeDataValueSpacesThroughValidatorAsync()
    {
        OWLOntology ontology = Ontology(
            new OWLSubClassOf(C, new OWLDataAllValuesFrom(DP, Between(0, 10))),
            new OWLSubClassOf(C, new OWLDataSomeValuesFrom(DP, Between(18, 99))),
            new OWLClassAssertion(C, I));

        Assert.IsFalse((await OWLValidator.Default.ApplyToOntologyAsync(ontology)).IsConsistent);
    }

    [TestMethod]
    public async Task ShouldFindTheAllowedValuesDeniedAfterReasoningAsync()
    {
        //The reasoner asserts none of the denied values, so that the validator finds the individual left without any
        OWLOntology deniedValue = Ontology(
            new OWLClassAssertion(new OWLDataSomeValuesFrom(DP, OneOf(1)), I),
            new OWLNegativeDataPropertyAssertion(DP, Integer(1)) { IndividualExpression = I });
        OWLOntology disjointProperties = Ontology(
            new OWLDisjointDataProperties([DP, DP2]),
            new OWLClassAssertion(new OWLDataSomeValuesFrom(DP, OneOf(1)), I),
            new OWLDataPropertyAssertion(DP2, Integer(1)) { IndividualExpression = I });

        foreach (OWLOntology ontology in new[] { deniedValue, disjointProperties })
        {
            await OWLReasoner.Default.ApplyToOntologyAsync(ontology);
            Assert.IsFalse((await OWLValidator.Default.ApplyToOntologyAsync(ontology)).IsConsistent);
        }
    }
    #endregion

    #region Utilities
    private static readonly OWLClass C = new OWLClass(new RDFResource("ex:C"));
    private static readonly OWLClass D = new OWLClass(new RDFResource("ex:D"));
    private static readonly OWLDataProperty DP = new OWLDataProperty(new RDFResource("ex:dp"));
    private static readonly OWLDataProperty DP2 = new OWLDataProperty(new RDFResource("ex:dp2"));
    private static readonly OWLNamedIndividual I = new OWLNamedIndividual(new RDFResource("ex:I"));

    private static OWLDatatype Datatype(RDFResource datatypeIRI)
        => new OWLDatatype(datatypeIRI);

    private static OWLLiteral Integer(int value)
        => new OWLLiteral(new RDFTypedLiteral(value.ToString(), RDFModelEnums.RDFDatatypes.XSD_INTEGER));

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