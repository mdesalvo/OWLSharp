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
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using OWLSharp.Profiler;
using OWLSharp.Reasoner;
using OWLSharp.Validator;
using RDFSharp.Model;

namespace OWLSharp.Test.W3C;

/// <summary>
/// Runs the approved test cases of the OWL 2 Test Case Repository against OWLSharp, one test method per area.
/// </summary>
[TestClass]
public class OWL2Test
{
    private const string ProfileArea = "profile";
    private const string ConsistencyArea = "consistency";
    private const string InconsistencyArea = "inconsistency";
    private const string PositiveEntailmentArea = "positive-entailment";
    private const string NegativeEntailmentArea = "negative-entailment";

    // A rule engine has no proof of termination on every ontology of the suite: a check that runs past this time fails instead of stalling the run
    private static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(60);

    private static readonly W3CBaseline Baseline = new W3CBaseline(Path.Combine(AppContext.BaseDirectory, "Baselines", "owl2.txt"));

    // The approved test cases are the ones that the Working Group endorsed: the proposed and extracredit ones stay out of the conformance figure
    private static readonly List<W3CTestCase> ApprovedCases = W3CManifest.Load(Path.Combine(AppContext.BaseDirectory, "Suites", "owl2", "approved", "all.rdf"));

    // Rerunning the few test cases that a fix concerns must not cost the whole suite: W3C_CASES (e.g. dotnet test -e W3C_CASES="id1 id2")
    // restricts every area to the test cases it names by identifier, with an empty selection running them all
    private static readonly HashSet<string> SelectedCases = (Environment.GetEnvironmentVariable("W3C_CASES") ?? string.Empty)
        .Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);

    // Each area runs the test cases that carry its type in the manifest: a test case of several types is checked once in each of them
    private static readonly (string Area, string TestType)[] AreaTestTypes =
    {
        (ProfileArea, "ProfileIdentificationTest"), (ConsistencyArea, "ConsistencyTest"), (InconsistencyArea, "InconsistencyTest"),
        (PositiveEntailmentArea, "PositiveEntailmentTest"), (NegativeEntailmentArea, "NegativeEntailmentTest")
    };

    #region Cases
    public static IEnumerable<TestDataRow<W3CTestCase>> ProfileCases => CasesOf(ProfileArea);
    public static IEnumerable<TestDataRow<W3CTestCase>> ConsistencyCases => CasesOf(ConsistencyArea);
    public static IEnumerable<TestDataRow<W3CTestCase>> InconsistencyCases => CasesOf(InconsistencyArea);
    public static IEnumerable<TestDataRow<W3CTestCase>> PositiveEntailmentCases => CasesOf(PositiveEntailmentArea);
    public static IEnumerable<TestDataRow<W3CTestCase>> NegativeEntailmentCases => CasesOf(NegativeEntailmentArea);
    #endregion

    #region Tests
    [TestMethod]
    [DynamicData(nameof(ProfileCases))]
    public async Task Profile(W3CTestCase testCase)
    {
        Baseline.AssertRunnable(ProfileArea, testCase.Id);
        Baseline.Settle(ProfileArea, testCase.Id, await RunWithTimeout(CheckProfiles(testCase)));
    }

    [TestMethod]
    [DynamicData(nameof(ConsistencyCases))]
    public async Task Consistency(W3CTestCase testCase)
    {
        Baseline.AssertRunnable(ConsistencyArea, testCase.Id);
        Baseline.Settle(ConsistencyArea, testCase.Id, await RunWithTimeout(CheckConsistency(testCase, expectsConsistent: true)));
    }

    [TestMethod]
    [DynamicData(nameof(InconsistencyCases))]
    public async Task Inconsistency(W3CTestCase testCase)
    {
        Baseline.AssertRunnable(InconsistencyArea, testCase.Id);
        Baseline.Settle(InconsistencyArea, testCase.Id, await RunWithTimeout(CheckConsistency(testCase, expectsConsistent: false)));
    }

    [TestMethod]
    [DynamicData(nameof(PositiveEntailmentCases))]
    public async Task PositiveEntailment(W3CTestCase testCase)
    {
        Baseline.AssertRunnable(PositiveEntailmentArea, testCase.Id);
        Baseline.Settle(PositiveEntailmentArea, testCase.Id, await RunWithTimeout(CheckEntailment(testCase, expectsEntailment: true)));
    }

    [TestMethod]
    [DynamicData(nameof(NegativeEntailmentCases))]
    public async Task NegativeEntailment(W3CTestCase testCase)
    {
        Baseline.AssertRunnable(NegativeEntailmentArea, testCase.Id);
        Baseline.Settle(NegativeEntailmentArea, testCase.Id, await RunWithTimeout(CheckEntailment(testCase, expectsEntailment: false)));
    }

    [TestMethod]
    public void ShouldHaveNoStaleBaselineEntries()
        => Baseline.AssertNoStaleEntries(AreaTestTypes.SelectMany(areaTestType => CasesOf(areaTestType.Area, honourSelection: false).Select(row => (areaTestType.Area, row.Value.Id))));
    #endregion

    #region Checks
    /// <summary>
    /// Compares the OWL 2 profiles that OWLSharp finds for the ontologies of the test case with the ones that the test case asserts or denies.
    /// </summary>
    private static async Task<string> CheckProfiles(W3CTestCase testCase)
    {
        // A profile describes all the input ontologies of the test case (Conformance 3.1.1.1): the premise with its imports and the
        // ontologies that must or must not follow, each checked as written since profiling is syntactic
        List<OWLOntology> inputOntologies = [ await LoadPremiseAsync(testCase) ];
        if (testCase.Conclusions.Count > 0)
            inputOntologies.Add(await LoadOntologyAsync(SelectDocument(testCase, testCase.Conclusions)));
        if (testCase.NonConclusions.Count > 0)
            inputOntologies.Add(await LoadOntologyAsync(SelectDocument(testCase, testCase.NonConclusions)));

        // The test case falls in a profile only when every one of its ontologies does
        HashSet<string> foundProfiles = Enum.GetValues<OWLEnums.OWLProfiles>().Select(profile => profile.ToString()).ToHashSet();
        foreach (OWLOntology inputOntology in inputOntologies)
            foreach (KeyValuePair<OWLEnums.OWLProfiles, OWLProfileReport> profileReport in await inputOntology.CheckProfilesAsync())
                if (!profileReport.Value.IsCompliant)
                    foundProfiles.Remove(profileReport.Key.ToString());

        // A profile disagrees when OWLSharp finds one that the test case denies or misses one that it asserts:
        // a profile that the test case neither asserts nor denies is unspecified and cannot disagree
        List<string> disagreements = testCase.DeniedProfiles.Where(foundProfiles.Contains).Select(profile => $"{profile} found but denied")
                                             .Concat(testCase.Profiles.Where(profile => !foundProfiles.Contains(profile)).Select(profile => $"{profile} declared but not found"))
                                             .ToList();
        return disagreements.Count == 0 ? null : string.Join("; ", disagreements) + ".";
    }

    /// <summary>
    /// Reasons over the premise ontology and compares the verdict of the validator with the one that the test case expects.
    /// </summary>
    private static async Task<string> CheckConsistency(W3CTestCase testCase, bool expectsConsistent)
    {
        // The validator looks for contradictions among the axioms it is given: the reasoner first makes explicit the ones that the premise only implies
        OWLOntology premise = await LoadPremiseAsync(testCase);
        bool isConsistent = await ReasonAndValidateAsync(premise);

        // The check fails in both directions: a missed contradiction and a contradiction that the premise does not have
        return isConsistent == expectsConsistent ? null
            : expectsConsistent ? "The validator reports an inconsistency but the ontology is consistent."
            : "The validator reports no inconsistency but the ontology is inconsistent.";
    }

    /// <summary>
    /// Reasons over the premise ontology and looks for the axioms of the conclusion among the asserted and inferred ones.
    /// </summary>
    private static async Task<string> CheckEntailment(W3CTestCase testCase, bool expectsEntailment)
    {
        // The reasoner merges its inferences into the premise: afterwards the premise holds every axiom that OWLSharp knows to follow from it
        OWLOntology premise = await LoadPremiseAsync(testCase);
        bool isConsistent = await ReasonAndValidateAsync(premise);
        HashSet<string> premiseAxiomKeys = LogicalAxioms(premise).Select(AxiomKey).ToHashSet(StringComparer.Ordinal);

        // A positive test states its conclusion and a negative one the ontology that must not follow
        W3COntologyDocument conclusionDocument = SelectDocument(testCase, expectsEntailment ? testCase.Conclusions : testCase.NonConclusions);
        OWLOntology conclusion = await LoadOntologyAsync(conclusionDocument);
        List<OWLAxiom> missingAxioms = LogicalAxioms(conclusion).Where(axiom => !premiseAxiomKeys.Contains(AxiomKey(axiom))).ToList();

        // The reasoner writes only some forms of the axioms it knows to follow: an assertion it did not write is still entailed
        // when the premise cannot hold together with its negation, which the validator finds as an inconsistency
        if (isConsistent)
        {
            List<OWLAxiom> refutedAxioms = new List<OWLAxiom>();
            foreach (OWLAxiom missingAxiom in missingAxioms)
                if (await IsEntailedByRefutationAsync(testCase, missingAxiom))
                    refutedAxioms.Add(missingAxiom);
            missingAxioms.RemoveAll(refutedAxioms.Contains);
        }

        // An inconsistent ontology entails every axiom: the conclusion follows when all of its axioms were found or when the premise has a contradiction
        bool isEntailed = missingAxioms.Count == 0 || !isConsistent;
        return isEntailed == expectsEntailment ? null
            : expectsEntailment ? $"{missingAxioms.Count} axiom(s) of the conclusion not entailed: {AxiomKey(missingAxioms.First())}"
            : isConsistent ? "Every axiom of the non-conclusion is entailed."
            : "The validator reports an inconsistency, so the non-conclusion would follow.";
    }

    /// <summary>
    /// Tells whether the premise entails the given assertion because it becomes inconsistent with every negation of the assertion.
    /// </summary>
    private static async Task<bool> IsEntailedByRefutationAsync(W3CTestCase testCase, OWLAxiom assertion)
    {
        // Each group of axioms negates the assertion as a whole: an n-ary assertion holds when every pair of its members does
        List<List<OWLAxiom>> negations = Negations(assertion);
        if (negations == null)
            return false;

        // The assertion follows only when the premise refutes every negation, each tried on a fresh copy of the premise
        foreach (List<OWLAxiom> negation in negations)
        {
            OWLOntology premise = await LoadPremiseAsync(testCase);
            premise.AssertionAxioms.AddRange(negation.Cast<OWLAssertionAxiom>());
            if (await ReasonAndValidateAsync(premise))
                return false;
        }
        return true;

        #region Utilities
        // Gives the negations of an assertion on named individuals, null for any other axiom: an anonymous individual of a conclusion
        // stands for some individual, so negating it as if it were a known one would refute the wrong statement
        static List<List<OWLAxiom>> Negations(OWLAxiom axiom)
        {
            switch (axiom)
            {
                //A class assertion is negated by the complement of its class, a double complement being the class itself
                case OWLClassAssertion { IndividualExpression: OWLNamedIndividual individual } classAssertion:
                    return [[ new OWLClassAssertion(classAssertion.ClassExpression is OWLObjectComplementOf complementOf
                                                        ? complementOf.ClassExpression : new OWLObjectComplementOf(classAssertion.ClassExpression), individual) ]];

                //An object property assertion is negated by the negative assertion on the same individuals
                case OWLObjectPropertyAssertion { SourceIndividualExpression: OWLNamedIndividual, TargetIndividualExpression: OWLNamedIndividual } objectAssertion:
                    return [[ new OWLNegativeObjectPropertyAssertion(objectAssertion.ObjectPropertyExpression, objectAssertion.SourceIndividualExpression, objectAssertion.TargetIndividualExpression) ]];

                //A data property assertion is negated by the negative assertion on the same individual and value
                case OWLDataPropertyAssertion { IndividualExpression: OWLNamedIndividual individual } dataAssertion:
                    return [[ new OWLNegativeDataPropertyAssertion(dataAssertion.DataProperty, individual, dataAssertion.Literal) ]];

                //Sameness and difference negate each other: each pair of members is refuted on its own
                case OWLSameIndividual sameIndividual when sameIndividual.IndividualExpressions.All(member => member is OWLNamedIndividual):
                    return Pairs(sameIndividual.IndividualExpressions).Select(pair => new List<OWLAxiom> { new OWLDifferentIndividuals(pair) }).ToList();
                case OWLDifferentIndividuals differentIndividuals when differentIndividuals.IndividualExpressions.All(member => member is OWLNamedIndividual):
                    return Pairs(differentIndividuals.IndividualExpressions).Select(pair => new List<OWLAxiom> { new OWLSameIndividual(pair) }).ToList();

                //A schema axiom has no assertion that negates it
                default:
                    return null;
            }
        }

        // Gives every pair of distinct members of an n-ary assertion
        static IEnumerable<List<OWLIndividualExpression>> Pairs(List<OWLIndividualExpression> members)
            => members.SelectMany((first, firstIndex) => members.Skip(firstIndex + 1).Select(second => new List<OWLIndividualExpression> { first, second }));
        #endregion
    }
    #endregion

    #region Utilities
    /// <summary>
    /// Gives the test cases of an area as data rows labelled with the identifier of the test case.
    /// </summary>
    /// <remarks>The stale check ignores the selection, since a baseline entry is stale only if no test case of the whole suite matches it.</remarks>
    private static List<TestDataRow<W3CTestCase>> CasesOf(string area, bool honourSelection=true)
    {
        // The area is one of the constants of this class: it always has its test type
        string testType = AreaTestTypes.Single(areaTestType => areaTestType.Area == area).TestType;

        // OWLSharp works on the structural model of OWL 2 DL under the Direct Semantics: OWL 2 Full documents and RDF-Based results are out of its scope
        return ApprovedCases.Where(testCase => testCase.Types.Contains(testType) && testCase.Species.Contains("DL") && testCase.Semantics.Contains("DIRECT"))
                            // A selection keeps only the test cases it names, so that a fix is checked on the cases known to concern it
                            .Where(testCase => !honourSelection || SelectedCases.Count == 0 || SelectedCases.Contains(testCase.Identifier))
                            .Select(testCase => new TestDataRow<W3CTestCase>(testCase) { DisplayName = testCase.DisplayName })
                            .ToList();
    }

    /// <summary>
    /// Waits for a check up to the timeout and turns a crash or an overrun into the failure message of the check.
    /// </summary>
    private static async Task<string> RunWithTimeout(Task<string> check)
    {
        try
        {
            return await check.WaitAsync(CheckTimeout);
        }
        // An overrun is reported apart from a crash: it points to a rule that does not reach its fixpoint on the ontology
        catch (TimeoutException)
        {
            return $"The check did not finish within {CheckTimeout.TotalSeconds} seconds.";
        }
        // A crash of the parser, the reasoner or the validator fails the check with the innermost cause, which is the one that names the construct
        catch (Exception ex)
        {
            Exception innermostException = ex;
            while (innermostException.InnerException != null)
                innermostException = innermostException.InnerException;
            return $"{innermostException.GetType().Name}: {innermostException.Message}";
        }
    }

    /// <summary>
    /// Loads the premise ontology of a test case together with the ontologies that it imports.
    /// </summary>
    private static async Task<OWLOntology> LoadPremiseAsync(W3CTestCase testCase)
    {
        OWLOntology premise = await LoadOntologyAsync(SelectDocument(testCase, testCase.Premises));

        // The imported ontologies are in the manifest and not at their IRIs: their axioms join the premise as the import closure would bring them
        foreach (W3COntologyDocument importDocument in testCase.Imports)
        {
            OWLOntology import = await LoadOntologyAsync(importDocument);
            premise.DeclarationAxioms.AddRange(import.DeclarationAxioms);
            premise.ClassAxioms.AddRange(import.ClassAxioms);
            premise.ObjectPropertyAxioms.AddRange(import.ObjectPropertyAxioms);
            premise.DataPropertyAxioms.AddRange(import.DataPropertyAxioms);
            premise.DatatypeDefinitionAxioms.AddRange(import.DatatypeDefinitionAxioms);
            premise.KeyAxioms.AddRange(import.KeyAxioms);
            premise.AssertionAxioms.AddRange(import.AssertionAxioms);
            premise.AnnotationAxioms.AddRange(import.AnnotationAxioms);
        }
        return premise;
    }

    /// <summary>
    /// Picks among the versions of an ontology of the test case the one in its normative syntax, preferring the Functional-Style one.
    /// </summary>
    private static W3COntologyDocument SelectDocument(W3CTestCase testCase, IReadOnlyList<W3COntologyDocument> documents)
        // The Functional-Style syntax is the structural specification itself: when it is normative it spares the lossy mapping from RDF
        => documents.Where(document => testCase.NormativeSyntaxes.Contains(document.Syntax)).OrderBy(document => document.Syntax == "FUNCTIONAL" ? 0 : 1).FirstOrDefault()
            ?? documents.First();

    /// <summary>
    /// Parses an ontology of the manifest: Functional-Style text with the OWLSharp parser, RDF/XML text through an RDFSharp graph.
    /// </summary>
    private static async Task<OWLOntology> LoadOntologyAsync(W3COntologyDocument document)
    {
        using MemoryStream textStream = new MemoryStream(Encoding.UTF8.GetBytes(document.Text));

        // A Functional-Style document is read straight into the structural model of OWLSharp
        if (document.Syntax == "FUNCTIONAL")
            return await OWLOntology.FromStreamAsync(OWLEnums.OWLFormats.OWL2Functional, textStream);

        // An RDF/XML document becomes a graph first and then an ontology through the mapping of OWL 2 to RDF graphs
        RDFGraph documentGraph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.RdfXml, textStream);

        return await OWLOntology.FromRDFGraphAsync(documentGraph);
    }

    /// <summary>
    /// Reasons over the ontology with every rule of OWLSharp and tells whether the validator then finds it free of errors.
    /// </summary>
    private static async Task<bool> ReasonAndValidateAsync(OWLOntology ontology)
    {
        // The reasoner and the validator are built per check with every rule: the shared default instances rewrite their rule lists on every run
        OWLReasoner reasoner = new OWLReasoner();
        foreach (OWLEnums.OWLReasonerRules reasonerRule in Enum.GetValues<OWLEnums.OWLReasonerRules>())
            reasoner.AddRule(reasonerRule);
        OWLValidator validator = new OWLValidator();
        foreach (OWLEnums.OWLValidatorRules validatorRule in Enum.GetValues<OWLEnums.OWLValidatorRules>())
            validator.AddRule(validatorRule);

        // The verdict comes from the validator on the reasoned ontology, where the contradictions that the premise only implies are explicit
        await reasoner.ApplyToOntologyAsync(ontology);
        OWLValidatorReport validatorReport = await validator.ApplyToOntologyAsync(ontology);
        return validatorReport.IsConsistent;
    }

    /// <summary>
    /// Gives the axioms of the ontology that carry meaning under the Direct Semantics.
    /// </summary>
    private static IEnumerable<OWLAxiom> LogicalAxioms(OWLOntology ontology)
        // Declarations and annotation axioms state nothing about the domain: a conclusion made of them only is entailed by any premise
        => ontology.ClassAxioms.Cast<OWLAxiom>()
                   .Concat(ontology.ObjectPropertyAxioms)
                   .Concat(ontology.DataPropertyAxioms)
                   .Concat(ontology.DatatypeDefinitionAxioms)
                   .Concat(ontology.KeyAxioms)
                   .Concat(ontology.AssertionAxioms);

    /// <summary>
    /// Gives the OWL2/XML form of an axiom without its annotations, which is what the conclusion and the premise are compared on.
    /// </summary>
    private static string AxiomKey(OWLAxiom axiom)
    {
        // Annotations on an axiom do not change what it means: a conclusion axiom is found even when the premise annotates it differently
        XElement axiomElement = XElement.Parse(axiom.GetXML());
        axiomElement.Elements().Where(element => element.Name.LocalName == "Annotation").Remove();

        // The members of an n-ary axiom form a set: DifferentIndividuals(b a) is the same axiom as DifferentIndividuals(a b)
        if (axiom is OWLEquivalentClasses or OWLDisjointClasses or OWLSameIndividual or OWLDifferentIndividuals
                  or OWLEquivalentObjectProperties or OWLDisjointObjectProperties or OWLEquivalentDataProperties or OWLDisjointDataProperties)
        {
            List<XElement> memberElements = axiomElement.Elements().OrderBy(element => element.ToString(SaveOptions.DisableFormatting), StringComparer.Ordinal).ToList();
            axiomElement.ReplaceNodes(memberElements);
        }
        return axiomElement.ToString(SaveOptions.DisableFormatting);
    }
    #endregion
}
