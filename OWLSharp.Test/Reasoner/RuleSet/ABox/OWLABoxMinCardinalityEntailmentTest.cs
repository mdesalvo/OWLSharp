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

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using OWLSharp.Validator;
using RDFSharp.Model;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OWLSharp.Test.Reasoner;

[TestClass]
public class OWLABoxMinCardinalityEntailmentTest
{
    #region Tests
    private static readonly OWLClass Human = new OWLClass(new RDFResource("ex:Human"));
    private static readonly OWLClass Parent = new OWLClass(new RDFResource("ex:Parent"));
    private static readonly OWLObjectProperty HasChild = new OWLObjectProperty(new RDFResource("ex:hasChild"));
    private static readonly OWLDataProperty HasCode = new OWLDataProperty(new RDFResource("ex:hasCode"));
    private static readonly OWLNamedIndividual Mark = new OWLNamedIndividual(new RDFResource("ex:Mark"));
    private static readonly OWLNamedIndividual Ann = new OWLNamedIndividual(new RDFResource("ex:Ann"));
    private static readonly OWLNamedIndividual Bob = new OWLNamedIndividual(new RDFResource("ex:Bob"));

    //Mark has the children Ann and Bob, of which only Ann is a Human, while the restriction is written as a superclass of Parent
    private static OWLOntology FamilyOntology(OWLClassExpression restriction, params OWLAssertionAxiom[] otherAssertions)
        => new OWLOntology
        {
            ClassAxioms = [ new OWLSubClassOf(Parent, restriction) ],
            AssertionAxioms = [
                new OWLObjectPropertyAssertion(HasChild, Mark, Ann),
                new OWLObjectPropertyAssertion(HasChild, Mark, Bob),
                new OWLClassAssertion(Human, Ann),
                ..otherAssertions
            ]
        };

    //Gives the individuals that the rule asserts to the restriction, by their IRI
    private static List<string> MembersOf(OWLOntology ontology, OWLClassExpression restriction)
    {
        List<OWLInference> inferences = OWLABoxMinCardinalityEntailment.ExecuteRule(ontology, new OWLKnowledgeContext(ontology));

        Assert.IsTrue(inferences.TrueForAll(inf => inf.Axiom.IsInference && string.Equals(inf.RuleName, OWLABoxMinCardinalityEntailment.rulename)));
        Assert.IsTrue(inferences.TrueForAll(inf => ((OWLClassAssertion)inf.Axiom).ClassExpression.GetXML() == restriction.GetXML()));
        return inferences.Select(inf => ((OWLClassAssertion)inf.Axiom).IndividualExpression.GetIRI().ToString()).ToList();
    }

    [TestMethod]
    public void ShouldEntailObjectMinCardinalityOnlyOnDifferentFillers()
    {
        OWLObjectMinCardinality restriction = new OWLObjectMinCardinality(HasChild, 2);

        CollectionAssert.AreEqual(new[] { "ex:Mark" }, MembersOf(FamilyOntology(restriction, new OWLDifferentIndividuals([Ann, Bob])), restriction));
        //Without a unique name assumption Ann and Bob may be one child
        Assert.IsEmpty(MembersOf(FamilyOntology(restriction), restriction));
        Assert.IsEmpty(MembersOf(FamilyOntology(restriction, new OWLSameIndividual([Ann, Bob])), restriction));
    }

    [TestMethod]
    public void ShouldEntailObjectMinCardinalityOfOneOnAnyFiller()
    {
        OWLObjectMinCardinality restriction = new OWLObjectMinCardinality(HasChild, 1);

        CollectionAssert.AreEqual(new[] { "ex:Mark" }, MembersOf(FamilyOntology(restriction), restriction));
    }

    [TestMethod]
    public void ShouldEntailQualifiedObjectMinCardinalityOnlyOnFillersOfTheClass()
    {
        OWLObjectMinCardinality restriction = new OWLObjectMinCardinality(HasChild, 2, Human);

        Assert.IsEmpty(MembersOf(FamilyOntology(restriction, new OWLDifferentIndividuals([Ann, Bob])), restriction));
        CollectionAssert.AreEqual(new[] { "ex:Mark" },
            MembersOf(FamilyOntology(restriction, new OWLDifferentIndividuals([Ann, Bob]), new OWLClassAssertion(Human, Bob)), restriction));
    }

    [TestMethod]
    public void ShouldEntailObjectMinCardinalityOnInverseProperty()
    {
        OWLObjectMinCardinality restriction = new OWLObjectMinCardinality(new OWLObjectInverseOf(HasChild), 1);

        CollectionAssert.AreEquivalent(new[] { "ex:Ann", "ex:Bob" }, MembersOf(FamilyOntology(restriction), restriction));
    }

    [TestMethod]
    [DataRow("5", "6", true)]
    [DataRow("5", "5.0", false)]
    public void ShouldEntailDataMinCardinalityOnlyOnDistinctValues(string leftValue, string rightValue, bool expectsMember)
    {
        OWLDataMinCardinality restriction = new OWLDataMinCardinality(HasCode, 2);
        OWLOntology ontology = FamilyOntology(restriction,
            new OWLDataPropertyAssertion(HasCode, Mark, new OWLLiteral(new RDFTypedLiteral(leftValue, RDFModelEnums.RDFDatatypes.XSD_INTEGER))),
            new OWLDataPropertyAssertion(HasCode, Mark, new OWLLiteral(new RDFTypedLiteral(rightValue, RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));

        Assert.HasCount(expectsMember ? 1 : 0, MembersOf(ontology, restriction));
    }

    [TestMethod]
    public void ShouldEntailQualifiedDataMinCardinalityOnlyOnValuesOfTheRange()
    {
        OWLDataMinCardinality restriction = new OWLDataMinCardinality(HasCode, 2, new OWLDatatype(RDFVocabulary.XSD.INTEGER));
        OWLDataPropertyAssertion CodeOf(OWLNamedIndividual individual, string value, RDFModelEnums.RDFDatatypes datatype)
            => new OWLDataPropertyAssertion(HasCode, individual, new OWLLiteral(new RDFTypedLiteral(value, datatype)));
        OWLOntology ontology = FamilyOntology(restriction,
            CodeOf(Mark, "5", RDFModelEnums.RDFDatatypes.XSD_INTEGER), CodeOf(Mark, "6", RDFModelEnums.RDFDatatypes.XSD_INTEGER),
            CodeOf(Ann, "5", RDFModelEnums.RDFDatatypes.XSD_INTEGER), CodeOf(Ann, "six", RDFModelEnums.RDFDatatypes.XSD_STRING));

        CollectionAssert.AreEqual(new[] { "ex:Mark" }, MembersOf(ontology, restriction));
    }

    [TestMethod]
    public async Task ShouldMakeValidatorFindDeniedMinCardinalitiesAsync()
    {
        //Mark is denied what his children and his codes give him, through restrictions written only inside a complement
        foreach (OWLClassExpression restriction in new OWLClassExpression[] { new OWLObjectMinCardinality(HasChild, 2), new OWLDataMinCardinality(HasCode, 2) })
        {
            OWLOntology ontology = FamilyOntology(Human,
                new OWLClassAssertion(new OWLObjectComplementOf(restriction), Mark),
                new OWLDifferentIndividuals([Ann, Bob]),
                new OWLDataPropertyAssertion(HasCode, Mark, new OWLLiteral(new RDFPlainLiteral("A"))),
                new OWLDataPropertyAssertion(HasCode, Mark, new OWLLiteral(new RDFPlainLiteral("B"))));
            Assert.IsTrue((await OWLValidator.Default.ApplyToOntologyAsync(ontology)).IsConsistent);

            OWLReasoner reasoner = new OWLReasoner { Rules = [ OWLEnums.OWLReasonerRules.ABoxMinCardinalityEntailment ] };
            OWLReasonerReport report = await reasoner.ApplyToOntologyAsync(ontology);

            Assert.HasCount(1, report.Inferences);
            Assert.IsTrue(report.ReachedFixpoint);
            Assert.IsFalse((await OWLValidator.Default.ApplyToOntologyAsync(ontology)).IsConsistent);
        }
    }

    [TestMethod]
    public void ShouldEntailMinCardinalityOnMembersOfItsSubClassesWhicheverCopyIsAsked()
    {
        //The complement holds a copy of the restriction written as a superclass of Parent: both are the same class
        OWLObjectMinCardinality restriction = new OWLObjectMinCardinality(HasChild, 3);
        OWLOntology ontology = FamilyOntology(restriction,
            new OWLClassAssertion(Parent, Bob),
            new OWLClassAssertion(new OWLObjectComplementOf(new OWLObjectMinCardinality(HasChild, 3)), Bob));

        CollectionAssert.AreEqual(new[] { "ex:Bob" }, MembersOf(ontology, restriction).Distinct().ToList());
    }
    #endregion
}