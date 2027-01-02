---
title: Getting started
permalink: /getting-started/
tagline: From an empty project to a first deduction
lede: 3 steps to a console program that loads an OWL2 ontology, defines a class and lets the reasoner find its members.
---

## 1. Install

OWLSharp is one NuGet package for `netstandard2.0`, `net8.0` and `net10.0`. It brings [RDFSharp](https://mdesalvo.github.io/RDFSharp/) along, on which it is built.

```shell
dotnet new console -n Vallerosa
cd Vallerosa
dotnet add package OWLSharp
```

## 2. Get the ontology

Download [vallerosa.owx]({{ '/assets/data/vallerosa.owx' | relative_url }}) into the project folder. It is the ontology that every example of this manual uses, written in OWL2/XML: [Meet Vallerosa]({{ '/vallerosa/' | relative_url }}) tells what is inside.

## 3. Let the reasoner answer

The RDFSharp manual opens with a SPARQL query for the red wines under 20 euros. Here the same question becomes a class: an affordable red is a red wine with a price under 20. Nobody says which wines belong to it; the reasoner works it out.

Replace `Program.cs` with this program:

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");

OWLClass redWine = new RDFResource(vr + "RedWine").ToEntity<OWLClass>();
OWLClass affordableRed = new RDFResource(vr + "AffordableRed").ToEntity<OWLClass>();
OWLDataProperty price = new RDFResource(vr + "price").ToEntity<OWLDataProperty>();
OWLDatatype xsdDecimal = RDFVocabulary.XSD.DECIMAL.ToEntity<OWLDatatype>();

OWLLiteral twentyEuros = new OWLLiteral(new RDFTypedLiteral("20", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
OWLFacetRestriction lessThanTwenty = new OWLFacetRestriction(twentyEuros, RDFVocabulary.XSD.MAX_EXCLUSIVE);
OWLDatatypeRestriction underTwenty = new OWLDatatypeRestriction(xsdDecimal, new List<OWLFacetRestriction> { lessThanTwenty });

// A red wine with a price under 20 euros
OWLDataSomeValuesFrom pricedUnderTwenty = new OWLDataSomeValuesFrom(price, underTwenty);
OWLObjectIntersectionOf redUnderTwenty = new OWLObjectIntersectionOf(new List<OWLClassExpression> { redWine, pricedUnderTwenty });

vallerosa.DeclareEntity(affordableRed);
vallerosa.DeclareClassAxiom(new OWLEquivalentClasses(new List<OWLClassExpression> { affordableRed, redUnderTwenty }));

// The reasoner writes the members of the new class into the ontology
OWLReasonerReport report = await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa);
foreach (OWLClassAssertion assertion in vallerosa.GetAssertionAxiomsOfType<OWLClassAssertion>())
    if (assertion.ClassExpression.GetIRI().Equals(affordableRed.GetIRI()))
        Console.WriteLine(assertion.IndividualExpression.GetIRI());

Console.WriteLine($"axioms deduced in all: {report.Inferences.Count}");
```

Run it with `dotnet run`:

<div class="result" markdown="1">

```
https://vallerosa.example/id/rosso-2021
axioms deduced in all: 434
```

</div>

The Vallerosa Red costs 14.50 euros and is a red wine, so it is an affordable red; the Vallerosa Reserve, at 32.00 euros, is not. The reasoner deduced much more than that: its report lists every axiom it added, with the rule that found it. The next pages explain each piece: the [ontology]({{ '/modeling/ontologies/' | relative_url }}), the [class expressions]({{ '/modeling/class-expressions/' | relative_url }}) and the [reasoner]({{ '/reasoning/reasoner/' | relative_url }}).
