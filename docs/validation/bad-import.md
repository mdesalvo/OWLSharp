---
title: A bad import
permalink: /validation/bad-import/
tagline: Find and fix what a sloppy import breaks
lede: The wine that SHACL caught in the RDFSharp manual comes back. OWL2 finds a different set of mistakes in it because it asks a different question; it also finds others that no shape could see.
---

> In the [SHACL validation](https://mdesalvo.github.io/RDFSharp/model/shacl-validation/) chapter of the RDFSharp manual, an import brought `vrd:nero-2024` with "four mistakes in three lines of data": no vintage, an alcohol of 135, a label in French only, no producer. The shapes caught all four.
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
OWLNamedIndividual nero = new OWLNamedIndividual(new RDFResource(vrd + "nero-2024"));
OWLDataProperty alcohol = new OWLDataProperty(new RDFResource(vr + "alcohol"));

vallerosa.DeclareEntity(nero);
vallerosa.AssertionAxioms.Add(new OWLClassAssertion(new OWLClass(new RDFResource(vr + "RedWine")), nero));
vallerosa.AnnotationAxioms.Add(new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.RDFS.LABEL), nero.GetIRI(),
    new OWLLiteral(new RDFPlainLiteral("Vin rouge de Vallerosa", "fr"))));
OWLDataPropertyAssertion wrongAlcohol = new OWLDataPropertyAssertion(alcohol, nero, new OWLLiteral(new RDFTypedLiteral("135", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)));
vallerosa.AssertionAxioms.Add(wrongAlcohol);

async Task ValidateAsync(OWLOntology ontology)
{
    await OWLReasoner.Default.ApplyToOntologyAsync(ontology, new OWLReasonerOptions { MaxAllowedIterations = 4 });
    OWLValidatorReport report = await OWLValidator.Default.ApplyToOntologyAsync(ontology);
    Console.WriteLine($"consistent {report.IsConsistent}");
    foreach (IGrouping<string, OWLIssue> rule in report.Issues.Where(issue => issue.Severity == OWLEnums.OWLIssueSeverity.Error).GroupBy(issue => issue.RuleName))
        Console.WriteLine($"{rule.Count()} from {rule.Key}: {rule.First().Description.Split(" with signature")[0]}");
}
await ValidateAsync(vallerosa);
```

<div class="result" markdown="1">

```
consistent False
1 from DataPropertyRangeAnalysis: Violated DataPropertyRange axiom
```

</div>

One error out of four mistakes. The alcohol is outside `vr:abv`, the range of `vr:alcohol` ([Data properties and datatypes]({{ '/modeling/data-properties/' | relative_url }})): a value that the ontology says cannot exist. The other three are not contradictions:

- a missing vintage or producer is a fact that the import does not state. Under the **open world assumption** what is not stated is unknown, not false: the wine has a vintage and a producer, the ontology just does not know them. A SHACL shape that asks for at least one value checks a document; OWL2 describes a world;
- a label in one language is an annotation: annotations say nothing about wines ([Annotations]({{ '/modeling/annotations/' | relative_url }})).

Both views are useful. SHACL says whether the data is complete enough for an application; OWL2 says whether what the data says can be true. The cooperative fixes the alcohol, the one thing that cannot be true:

```csharp
vallerosa.AssertionAxioms.RemoveAll(axiom => axiom.IsInference);
vallerosa.AssertionAxioms.Remove(wrongAlcohol);
vallerosa.AssertionAxioms.Add(new OWLDataPropertyAssertion(alcohol, nero, new OWLLiteral(new RDFTypedLiteral("13.5", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
await ValidateAsync(vallerosa);
```

<div class="result" markdown="1">

```
consistent True
```

</div>

## What no shape sees

A second import of the same wine is sloppier in other ways. It records the Nero as a white wine too; it gives it two producers, Tenuta Le Crete and Podere Tre Ulivi. Each line is fine for a shape that counts values or checks their type. The ontology knows two more things: the colours are disjoint and a wine has one producer. With the three wineries declared different, as the cooperative did in [Individuals and assertions]({{ '/modeling/assertions/' | relative_url }}):

```csharp
OWLObjectProperty producedBy = new OWLObjectProperty(new RDFResource(vr + "producedBy"));
OWLNamedIndividual poggioAlto = new OWLNamedIndividual(new RDFResource(vrd + "poggio-alto"));
OWLNamedIndividual leCrete = new OWLNamedIndividual(new RDFResource(vrd + "le-crete"));
OWLNamedIndividual treUlivi = new OWLNamedIndividual(new RDFResource(vrd + "tre-ulivi"));

vallerosa.AssertionAxioms.RemoveAll(axiom => axiom.IsInference);
vallerosa.AssertionAxioms.Add(new OWLDifferentIndividuals(new List<OWLIndividualExpression> { poggioAlto, leCrete, treUlivi }));
vallerosa.AssertionAxioms.Add(new OWLClassAssertion(new OWLClass(new RDFResource(vr + "WhiteWine")), nero));
vallerosa.AssertionAxioms.Add(new OWLObjectPropertyAssertion(producedBy, nero, leCrete));
vallerosa.AssertionAxioms.Add(new OWLObjectPropertyAssertion(producedBy, nero, treUlivi));
await ValidateAsync(vallerosa);
```

<div class="result" markdown="1">

```
consistent False
3 from DifferentIndividualsAnalysis: Violated DifferentIndividuals axiom
3 from DisjointClassesAnalysis: Violated DisjointClasses axiom (A-BOX)
5 from FunctionalObjectPropertyAnalysis: Violated FunctionalObjectProperty axiom
```

</div>

A wine both red and white is in two disjoint classes. A wine with two producers breaks the functional property. The reasoner concludes from it that the two wineries are one ([Fact rules]({{ '/reasoning/fact-rules/' | relative_url }})) and runs into the `DifferentIndividuals` that the cooperative stated: three rules say the same mistake from three sides. These are the mistakes that need the meaning of the vocabulary; the meaning is what an ontology adds to the data.
