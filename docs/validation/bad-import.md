---
title: A bad import
permalink: /validation/bad-import/
tagline: Find and fix what a sloppy import breaks
lede: The wine that SHACL caught in the RDFSharp manual comes back. OWL2 finds a different set of mistakes in it because it asks a different question; it also finds others that no shape could see.
---

> In the [SHACL validation](https://mdesalvo.github.io/RDFSharp/model/shacl-validation/) chapter of the RDFSharp manual, an import brought `vrd:nero-2024` with "four mistakes in three lines of data": no vintage, an alcohol of 135, a label in French only, no producer. The shapes caught all 4.
{: .story}

## The same import, in OWL2

The wine as the import wrote it: a red wine with a French label and an alcohol of 135.

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using OWLSharp.Validator;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");
OWLNamedIndividual nero = new RDFResource(vrd + "nero-2024").ToEntity<OWLNamedIndividual>();
OWLDataProperty alcohol = new RDFResource(vr + "alcohol").ToEntity<OWLDataProperty>();
OWLClass redWine = new RDFResource(vr + "RedWine").ToEntity<OWLClass>();
OWLAnnotationProperty label = RDFVocabulary.RDFS.LABEL.ToEntity<OWLAnnotationProperty>();

OWLLiteral frenchLabel = new OWLLiteral(new RDFPlainLiteral("Vin rouge de Vallerosa", "fr"));
OWLLiteral oneHundredThirtyFive = new OWLLiteral(new RDFTypedLiteral("135", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
OWLDataPropertyAssertion wrongAlcohol = new OWLDataPropertyAssertion(alcohol, nero, oneHundredThirtyFive);

vallerosa.DeclareEntity(nero);
vallerosa.DeclareAssertionAxiom(new OWLClassAssertion(redWine, nero));
vallerosa.DeclareAssertionAxiom(wrongAlcohol);
vallerosa.DeclareAnnotationAxiom(new OWLAnnotationAssertion(label, nero.GetIRI(), frenchLabel));

async Task ReasonAndValidateAsync()
{
    OWLReasonerOptions fourIterations = new OWLReasonerOptions { MaxAllowedIterations = 4 };
    await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa, fourIterations);

    OWLValidatorReport report = await OWLValidator.Default.ApplyToOntologyAsync(vallerosa);
    Console.WriteLine($"consistent: {report.IsConsistent}");

    List<OWLIssue> errors = report.Issues.Where(issue => issue.Severity == OWLEnums.OWLIssueSeverity.Error).ToList();
    Console.WriteLine($"errors: {errors.Count}");
    foreach (string ruleName in errors.Select(error => error.RuleName).Distinct())
        Console.WriteLine($"    {ruleName}");
}
await ReasonAndValidateAsync();
```

<div class="result" markdown="1">

```
consistent: False
errors: 1
    DataPropertyRangeAnalysis
```

</div>

One error out of 4 mistakes. The alcohol is outside `vr:abv`, the range of `vr:alcohol` ([Data properties and datatypes]({{ '/modeling/data-properties/' | relative_url }})): a value that the ontology says cannot exist. The other 3 are not contradictions:

- a missing vintage or producer is a fact that the import does not state. Under the **open world assumption** what is not stated is unknown, not false: the wine has a vintage and a producer, the ontology just does not know them. A SHACL shape that asks for at least one value checks a document; OWL2 describes a world;
- a label in one language is an annotation: annotations say nothing about wines ([Annotations]({{ '/modeling/annotations/' | relative_url }})).

Both views are useful. SHACL says whether the data is complete enough for an application; OWL2 says whether what the data says can be true. The cooperative fixes the alcohol, the one thing that cannot be true:

```csharp
// The deductions made from the old facts go first
vallerosa.AssertionAxioms.RemoveAll(axiom => axiom.IsInference);
vallerosa.AssertionAxioms.Remove(wrongAlcohol);

OWLLiteral thirteenAndHalf = new OWLLiteral(new RDFTypedLiteral("13.5", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
vallerosa.DeclareAssertionAxiom(new OWLDataPropertyAssertion(alcohol, nero, thirteenAndHalf));
await ReasonAndValidateAsync();
```

<div class="result" markdown="1">

```
consistent: True
errors: 0
```

</div>

## What no shape sees

A second import of the same wine is sloppier in other ways. It records the Nero as a white wine too; it gives it 2 producers, Tenuta Le Crete and Podere Tre Ulivi. Each line is fine for a shape that counts values or checks their type. The ontology knows 2 more things: the colours are disjoint and a wine has one producer. With the 3 wineries declared different, as the cooperative did in [Individuals and assertions]({{ '/modeling/assertions/' | relative_url }}):

```csharp
OWLObjectProperty producedBy = new RDFResource(vr + "producedBy").ToEntity<OWLObjectProperty>();
OWLNamedIndividual poggioAlto = new RDFResource(vrd + "poggio-alto").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual leCrete = new RDFResource(vrd + "le-crete").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual treUlivi = new RDFResource(vrd + "tre-ulivi").ToEntity<OWLNamedIndividual>();
OWLClass whiteWine = new RDFResource(vr + "WhiteWine").ToEntity<OWLClass>();

// The deductions made from the old facts go first
vallerosa.AssertionAxioms.RemoveAll(axiom => axiom.IsInference);
List<OWLIndividualExpression> wineries = new List<OWLIndividualExpression> { poggioAlto, leCrete, treUlivi };
vallerosa.DeclareAssertionAxiom(new OWLDifferentIndividuals(wineries));
vallerosa.DeclareAssertionAxiom(new OWLClassAssertion(whiteWine, nero));
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(producedBy, nero, leCrete));
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(producedBy, nero, treUlivi));
await ReasonAndValidateAsync();
```

<div class="result" markdown="1">

```
consistent: False
errors: 11
    DifferentIndividualsAnalysis
    DisjointClassesAnalysis
    FunctionalObjectPropertyAnalysis
```

</div>

A wine both red and white is in 2 disjoint classes. A wine with 2 producers breaks the functional property. The reasoner concludes from it that the 2 wineries are one ([ABox rules]({{ '/reasoning/abox-rules/' | relative_url }})) and runs into the `DifferentIndividuals` that the cooperative stated: 3 rules say the same mistake from 3 sides. These are the mistakes that need the meaning of the vocabulary; the meaning is what an ontology adds to the data.

A contradiction is also a way to prove something. If supposing that a wine is white breaks the ontology, then the wine is not white: the next chapter, [Asking the ontology]({{ '/entailment/' | relative_url }}), turns this remark into a tool.
