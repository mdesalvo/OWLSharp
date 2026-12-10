---
title: Views
permalink: /modeling/views/
tagline: Everything the ontology says about one thing
lede: A view gathers in one object the questions you would ask about a class, a property, an individual or the whole ontology, each answered by a method you await.
---

> In the [Query forms](https://mdesalvo.github.io/RDFSharp/query/query-forms/) chapter of the RDFSharp manual, a `DESCRIBE` asked for "everything about one resource": Fattoria Poggio Alto, as triples. A view asks the same of the ontology and answers with axioms, before reasoning and after.
{: .story}

## 5 views

| View | Built on | Answers |
|---|---|---|
| `OWLOntologyView(ontology)` | the ontology | how many entities and axioms of each kind it holds (`ClassCountAsync`, `SubClassOfCountAsync`, ...) |
| `OWLClassView(class, ontology)` | a class | `SubClassesAsync`, `SuperClassesAsync`, `EquivalentClassesAsync`, `DisjointClassesAsync`, `IndividualsAsync`, `NegativeIndividualsAsync`, `KeysAsync`, annotations, `IsDeprecatedAsync` |
| `OWLObjectPropertyView(property, ontology)` | an object property | sub, super, equivalent, disjoint and inverse properties, `DomainsAsync`, `RangesAsync`, `ObjectAssertionsAsync`, the characteristics (`IsTransitiveAsync`, `IsFunctionalAsync`, ...) |
| `OWLDataPropertyView(property, ontology)` | a data property | sub, super, equivalent and disjoint properties, domains, ranges, `DataAssertionsAsync`, `IsFunctionalAsync` |
| `OWLNamedIndividualView(individual, ontology)` | a named individual | `ClassAssertionsAsync`, `ObjectAssertionsAsync`, `DataAssertionsAsync`, the negative assertions, `SameIndividualsAsync`, `DifferentIndividualsAsync`, annotations |

Every view answers on the ontology as it is when the method is called: the same view gives more answers after the [reasoner]({{ '/reasoning/reasoner/' | relative_url }}) has added its inferences. The answer is worked out in memory, at once: each method returns a `ValueTask` already complete, which you `await` as any other. The annotations come in 2 methods, `ObjectAnnotationsAsync` for the annotations whose value is an IRI and `DataAnnotationsAsync` for those whose value is a literal.

## A winery

Fattoria Poggio Alto, as the files describe it:

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");
string Short(RDFResource iri) => iri.ToString().Replace(vr.ToString(), "vr:").Replace(vrd.ToString(), "vrd:");

OWLNamedIndividual poggioAlto = new RDFResource(vrd + "poggio-alto").ToEntity<OWLNamedIndividual>();
OWLNamedIndividualView poggioAltoView = new OWLNamedIndividualView(poggioAlto, vallerosa);

async Task DescribeAsync()
{
    foreach (OWLClassAssertion assertion in await poggioAltoView.ClassAssertionsAsync())
        Console.WriteLine($"a {Short(assertion.ClassExpression.GetIRI())}");
    foreach (OWLObjectPropertyAssertion assertion in (await poggioAltoView.ObjectAssertionsAsync()).OrderBy(assertion => Short(assertion.ObjectPropertyExpression.GetIRI())))
        Console.WriteLine($"{Short(assertion.ObjectPropertyExpression.GetIRI())} {Short(assertion.TargetIndividualExpression.GetIRI())}");
    foreach (OWLAnnotationAssertion annotation in await poggioAltoView.DataAnnotationsAsync())
        Console.WriteLine($"label {annotation.ValueLiteral.GetLiteral()}");
}

await DescribeAsync();
```

<div class="result" markdown="1">

```
a vr:Producer
vr:locatedIn vrd:poggio
vr:memberOf vrd:vallerosa
label Fattoria Poggio Alto
```

</div>

A member of the cooperative, located on the Hilltop, called Fattoria Poggio Alto: the 3 facts of the catalog. Its wines are not there, because the catalog states them from the side of the wines. After the reasoner, the same view knows more:

```csharp
await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa);
await DescribeAsync();
```

<div class="result" markdown="1">

```
a vr:Producer
a http://www.w3.org/2002/07/owl#Thing
vr:locatedIn vrd:poggio
vr:memberOf vrd:vallerosa
vr:produces vrd:rosso-2021
vr:produces vrd:riserva-2019
label Fattoria Poggio Alto
```

</div>

The 2 wines come from the inverse of `vr:producedBy`. `owl:Thing` comes from the class hierarchy that the Schema rules close, where every class is a subclass of `owl:Thing`; the same closure puts it among the domains of `vr:comesFrom` below. `vr:Producer` is not repeated: the domain of `vr:produces` infers it again, but an inference equal to an asserted axiom is left out.

## A property and a class

The property that the RDFSharp manual walked by hand and the class it queried for every subclass:

```csharp
OWLObjectProperty comesFrom = new RDFResource(vr + "comesFrom").ToEntity<OWLObjectProperty>();
OWLObjectPropertyView comesFromView = new OWLObjectPropertyView(comesFrom, vallerosa);
Console.WriteLine($"{(await comesFromView.ObjectAssertionsAsync()).Count} comesFrom links, domain {string.Join(" ", (await comesFromView.DomainsAsync()).Select(domain => Short(domain.GetIRI())))}");

OWLClass wine = new RDFResource(vr + "Wine").ToEntity<OWLClass>();
OWLClassView wineView = new OWLClassView(wine, vallerosa);
Console.WriteLine($"{(await wineView.IndividualsAsync()).Count} wines, {(await wineView.SubClassesAsync()).Count(subclass => subclass.IsClass)} named subclasses, disjoint with {(await wineView.DisjointClassesAsync()).Count} classes");
```

<div class="result" markdown="1">

```
24 comesFrom links, domain vr:Wine http://www.w3.org/2002/07/owl#Thing
6 wines, 8 named subclasses, disjoint with 8 classes
```

</div>

## The whole ontology

`OWLOntologyView` counts. On the Vallerosa ontology, now reasoned:

```csharp
OWLOntologyView summary = new OWLOntologyView(vallerosa);
Console.WriteLine($"{await summary.ClassCountAsync()} classes, {await summary.ObjectPropertyCountAsync()} object properties, {await summary.DataPropertyCountAsync()} data properties, {await summary.NamedIndividualCountAsync()} named individuals");
Console.WriteLine($"{await summary.SubClassOfCountAsync()} SubClassOf, {await summary.ClassAssertionCountAsync()} class assertions, {await summary.ObjectPropertyAssertionCountAsync()} object property assertions");
```

<div class="result" markdown="1">

```
15 classes, 9 object properties, 4 data properties, 22 named individuals
55 SubClassOf, 83 class assertions, 73 object property assertions
```

</div>

The counts include the inferences: a view does not tell an asserted axiom from an inferred one. [Working with inferences]({{ '/reasoning/inferences/' | relative_url }}) shows how to tell them apart.
