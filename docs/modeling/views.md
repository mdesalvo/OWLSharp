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

OWLNamedIndividual poggioAlto = new RDFResource(vrd + "poggio-alto").ToEntity<OWLNamedIndividual>();
OWLNamedIndividualView poggioAltoView = new OWLNamedIndividualView(poggioAlto, vallerosa);

async Task DescribePoggioAltoAsync()
{
    foreach (OWLClassAssertion assertion in await poggioAltoView.ClassAssertionsAsync())
        Console.WriteLine($"is a {assertion.ClassExpression.GetIRI()}");

    foreach (OWLObjectPropertyAssertion assertion in await poggioAltoView.ObjectAssertionsAsync())
    {
        Console.WriteLine(assertion.ObjectPropertyExpression.GetIRI());
        Console.WriteLine($"    {assertion.TargetIndividualExpression.GetIRI()}");
    }

    foreach (OWLAnnotationAssertion annotation in await poggioAltoView.DataAnnotationsAsync())
        Console.WriteLine($"is called {annotation.ValueLiteral.GetLiteral()}");
}

await DescribePoggioAltoAsync();
```

<div class="result" markdown="1">

```
is a https://vallerosa.example/vocab#Producer
https://vallerosa.example/vocab#memberOf
    https://vallerosa.example/id/vallerosa
https://vallerosa.example/vocab#locatedIn
    https://vallerosa.example/id/poggio
is called Fattoria Poggio Alto
```

</div>

A member of the cooperative, located on the Hilltop, called Fattoria Poggio Alto: the 3 facts of the catalog. Its wines are not there, because the catalog states them from the side of the wines. After the reasoner, the same view knows more:

```csharp
await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa);
await DescribePoggioAltoAsync();
```

<div class="result" markdown="1">

```
is a https://vallerosa.example/vocab#Producer
is a http://www.w3.org/2002/07/owl#Thing
https://vallerosa.example/vocab#memberOf
    https://vallerosa.example/id/vallerosa
https://vallerosa.example/vocab#locatedIn
    https://vallerosa.example/id/poggio
https://vallerosa.example/vocab#produces
    https://vallerosa.example/id/rosso-2021
https://vallerosa.example/vocab#produces
    https://vallerosa.example/id/riserva-2019
is called Fattoria Poggio Alto
```

</div>

The 2 wines come from the inverse of `vr:producedBy`. `owl:Thing` comes from the class hierarchy that the TBox rules close, where every class is a subclass of `owl:Thing`; the same closure puts it among the domains of `vr:comesFrom` below. `vr:Producer` is not repeated: the domain of `vr:produces` infers it again, but an inference equal to an asserted axiom is left out.

## A property and a class

The property that the RDFSharp manual walked by hand and the class it queried for every subclass:

```csharp
OWLObjectProperty comesFrom = new RDFResource(vr + "comesFrom").ToEntity<OWLObjectProperty>();
OWLObjectPropertyView comesFromView = new OWLObjectPropertyView(comesFrom, vallerosa);
List<OWLObjectPropertyAssertion> comesFromLinks = await comesFromView.ObjectAssertionsAsync();
Console.WriteLine($"comesFrom links: {comesFromLinks.Count}");
foreach (OWLClassExpression domain in await comesFromView.DomainsAsync())
    Console.WriteLine($"comesFrom domain: {domain.GetIRI()}");

OWLClass wine = new RDFResource(vr + "Wine").ToEntity<OWLClass>();
OWLClassView wineView = new OWLClassView(wine, vallerosa);
List<OWLIndividualExpression> wines = await wineView.IndividualsAsync();
List<OWLClassExpression> subClasses = await wineView.SubClassesAsync();
List<OWLClassExpression> disjointClasses = await wineView.DisjointClassesAsync();
Console.WriteLine($"wines: {wines.Count}");
Console.WriteLine($"named subclasses: {subClasses.Count(subClass => subClass.IsClass)}");
Console.WriteLine($"disjoint classes: {disjointClasses.Count}");
```

<div class="result" markdown="1">

```
comesFrom links: 24
comesFrom domain: https://vallerosa.example/vocab#Wine
comesFrom domain: http://www.w3.org/2002/07/owl#Thing
wines: 6
named subclasses: 8
disjoint classes: 8
```

</div>

## The whole ontology

`OWLOntologyView` counts. On the Vallerosa ontology, now reasoned:

```csharp
OWLOntologyView summary = new OWLOntologyView(vallerosa);
Console.WriteLine($"classes: {await summary.ClassCountAsync()}");
Console.WriteLine($"object properties: {await summary.ObjectPropertyCountAsync()}");
Console.WriteLine($"data properties: {await summary.DataPropertyCountAsync()}");
Console.WriteLine($"named individuals: {await summary.NamedIndividualCountAsync()}");
Console.WriteLine($"SubClassOf axioms: {await summary.SubClassOfCountAsync()}");
Console.WriteLine($"class assertions: {await summary.ClassAssertionCountAsync()}");
Console.WriteLine($"object property assertions: {await summary.ObjectPropertyAssertionCountAsync()}");
```

<div class="result" markdown="1">

```
classes: 15
object properties: 9
data properties: 4
named individuals: 22
SubClassOf axioms: 55
class assertions: 83
object property assertions: 73
```

</div>

The counts include the inferences: a view does not tell an asserted axiom from an inferred one. [Working with inferences]({{ '/reasoning/inferences/' | relative_url }}) shows how to tell them apart.
