---
title: Individuals and assertions
permalink: /modeling/assertions/
tagline: Facts, negative facts and the names of things
lede: Assertions are the facts of an ontology. They say which class an individual belongs to, what it is linked to and what it is not linked to, which names stand for the same thing or for different things.
---

> The 2022 vintage of the Rosso reaches the cellar. In the [Insert and delete](https://mdesalvo.github.io/RDFSharp/query/insert-delete/) chapter of the RDFSharp manual it entered the catalog as 8 triples of a SPARQL update; here it enters the ontology as assertions. The grapes linked to DBpedia by the [Federations](https://mdesalvo.github.io/RDFSharp/query/federations/) chapter get the meaning that `owl:sameAs` always promised.
{: .story}

## The assertions

| Assertion | Manchester | Says |
|---|---|---|
| `OWLClassAssertion(C, a)` | `Individual: a Types: C` | `a` belongs to the class expression `C` |
| `OWLObjectPropertyAssertion(p, a, b)` | `Individual: a Facts: p b` | `a` is linked to `b` by `p` |
| `OWLDataPropertyAssertion(d, a, v)` | `Individual: a Facts: d v` | `a` has the value `v` for `d` |
| `OWLNegativeObjectPropertyAssertion(p, a, b)` | `Individual: a Facts: not p b` | `a` is not linked to `b` by `p` |
| `OWLNegativeDataPropertyAssertion(d, a, v)` | `Individual: a Facts: not d v` | `a` does not have the value `v` for `d` |
| `OWLSameIndividual(list)` | `SameIndividual: a, b` | the names stand for one individual |
| `OWLDifferentIndividuals(list)` | `DifferentIndividuals: a, b, c` | the names stand for individuals that are all different |

They take named or anonymous individuals. `DeclareAssertionAxiom` adds one to `AssertionAxioms`. It does not look for a copy of it: the copies are dropped all together when the ontology is read, written, reasoned on, validated or profiled, or when you call `DeduplicateAsync`. The ontology answers questions about them:

| Method | Answers |
|---|---|
| `GetIndividualsOf(C)`, `CheckIsIndividualOf(C, a)` | the members of a class expression ([Class expressions]({{ '/modeling/class-expressions/' | relative_url }})) |
| `CheckIsNegativeIndividualOf(C, a)` | whether `a` is asserted to the complement of `C` |
| `GetSameIndividuals(a)`, `CheckIsSameIndividual(a, b)` | the other names of `a`, transitively |
| `GetDifferentIndividuals(a)`, `CheckAreDifferentIndividuals(a, b)` | the individuals declared different from `a` |
| `GetAssertionAxiomsOfType<T>()` | the assertions of one kind |

## A new vintage

The Rosso of 2022 as the RDFSharp manual inserted it, with the vintage counted as an integer:

<div class="pair" markdown="1">

```manchester
Individual: vrd:rosso-2022
    Types: vr:RedWine
    Facts: vr:producedBy vrd:poggio-alto,
           vr:grape vrd:sangiovese, vr:grape vrd:canaiolo,
           vr:vintage 2022, vr:alcohol 13.5, vr:price 15.00,
           vr:organic "false"^^xsd:boolean
```

```functional
Declaration( NamedIndividual( vrd:rosso-2022 ) )
ClassAssertion( vr:RedWine vrd:rosso-2022 )
ObjectPropertyAssertion( vr:producedBy vrd:rosso-2022 vrd:poggio-alto )
ObjectPropertyAssertion( vr:grape vrd:rosso-2022 vrd:sangiovese )
ObjectPropertyAssertion( vr:grape vrd:rosso-2022 vrd:canaiolo )
DataPropertyAssertion( vr:vintage vrd:rosso-2022 "2022"^^xsd:integer )
DataPropertyAssertion( vr:alcohol vrd:rosso-2022 "13.5"^^xsd:decimal )
DataPropertyAssertion( vr:price vrd:rosso-2022 "15.00"^^xsd:decimal )
DataPropertyAssertion( vr:organic vrd:rosso-2022 "false"^^xsd:boolean )
```

```xml
<Declaration>
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2022" />
</Declaration>
<ClassAssertion>
  <Class IRI="https://vallerosa.example/vocab#RedWine" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2022" />
</ClassAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="https://vallerosa.example/vocab#producedBy" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2022" />
  <NamedIndividual IRI="https://vallerosa.example/id/poggio-alto" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="https://vallerosa.example/vocab#grape" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2022" />
  <NamedIndividual IRI="https://vallerosa.example/id/sangiovese" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="https://vallerosa.example/vocab#grape" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2022" />
  <NamedIndividual IRI="https://vallerosa.example/id/canaiolo" />
</ObjectPropertyAssertion>
<DataPropertyAssertion>
  <DataProperty IRI="https://vallerosa.example/vocab#vintage" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2022" />
  <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#integer">2022</Literal>
</DataPropertyAssertion>
<DataPropertyAssertion>
  <DataProperty IRI="https://vallerosa.example/vocab#alcohol" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2022" />
  <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#decimal">13.5</Literal>
</DataPropertyAssertion>
<DataPropertyAssertion>
  <DataProperty IRI="https://vallerosa.example/vocab#price" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2022" />
  <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#decimal">15.00</Literal>
</DataPropertyAssertion>
<DataPropertyAssertion>
  <DataProperty IRI="https://vallerosa.example/vocab#organic" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2022" />
  <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#boolean">false</Literal>
</DataPropertyAssertion>
```

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

OWLClass redWine = new RDFResource(vr + "RedWine").ToEntity<OWLClass>();
OWLObjectProperty producedBy = new RDFResource(vr + "producedBy").ToEntity<OWLObjectProperty>();
OWLObjectProperty grape = new RDFResource(vr + "grape").ToEntity<OWLObjectProperty>();
OWLDataProperty vintage = new RDFResource(vr + "vintage").ToEntity<OWLDataProperty>();
OWLDataProperty alcohol = new RDFResource(vr + "alcohol").ToEntity<OWLDataProperty>();
OWLDataProperty price = new RDFResource(vr + "price").ToEntity<OWLDataProperty>();
OWLDataProperty organic = new RDFResource(vr + "organic").ToEntity<OWLDataProperty>();
OWLNamedIndividual rosso2022 = new RDFResource(vrd + "rosso-2022").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual poggioAlto = new RDFResource(vrd + "poggio-alto").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual sangiovese = new RDFResource(vrd + "sangiovese").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual canaiolo = new RDFResource(vrd + "canaiolo").ToEntity<OWLNamedIndividual>();

vallerosa.DeclareEntity(rosso2022);
vallerosa.DeclareAssertionAxiom(new OWLClassAssertion(redWine, rosso2022));
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(producedBy, rosso2022, poggioAlto));
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(grape, rosso2022, sangiovese));
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(grape, rosso2022, canaiolo));

OWLLiteral year2022 = new OWLLiteral(new RDFTypedLiteral("2022", RDFModelEnums.RDFDatatypes.XSD_INTEGER));
OWLLiteral thirteenAndHalf = new OWLLiteral(new RDFTypedLiteral("13.5", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
OWLLiteral fifteenEuros = new OWLLiteral(new RDFTypedLiteral("15.00", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
OWLLiteral no = new OWLLiteral(RDFTypedLiteral.False);
vallerosa.DeclareAssertionAxiom(new OWLDataPropertyAssertion(vintage, rosso2022, year2022));
vallerosa.DeclareAssertionAxiom(new OWLDataPropertyAssertion(alcohol, rosso2022, thirteenAndHalf));
vallerosa.DeclareAssertionAxiom(new OWLDataPropertyAssertion(price, rosso2022, fifteenEuros));
vallerosa.DeclareAssertionAxiom(new OWLDataPropertyAssertion(organic, rosso2022, no));

foreach (OWLIndividualExpression wine in vallerosa.GetIndividualsOf(redWine))
    Console.WriteLine(wine.GetIRI());
```

</div>

<div class="result" markdown="1">

```
https://vallerosa.example/id/rosso-2021
https://vallerosa.example/id/riserva-2019
https://vallerosa.example/id/rosso-2022
```

</div>

An object property assertion links 2 individuals; it is also written the other way round with an inverse property, `OWLObjectInverseOf(producedBy)`, from the winery to the wine. A data property assertion takes an `OWLLiteral`, which wraps an RDFSharp literal: typed, as here, or plain with a language tag.

## Same names, different names

The catalog links each grape to its DBpedia resource with `owl:sameAs`, which the lift reads as `SameIndividual`. 2 names, one grape:

```csharp
foreach (OWLIndividualExpression sameGrape in vallerosa.GetSameIndividuals(sangiovese))
    Console.WriteLine(sameGrape.GetIRI());

OWLNamedIndividual dbpediaSangiovese = new RDFResource("http://dbpedia.org/resource/Sangiovese").ToEntity<OWLNamedIndividual>();
Console.WriteLine(vallerosa.CheckIsSameIndividual(dbpediaSangiovese, sangiovese));
```

<div class="result" markdown="1">

```
http://dbpedia.org/resource/Sangiovese
True
```

</div>

The other way round is less obvious. OWL2 makes **no unique name assumption**: 2 different IRIs may well name the same individual, unless the ontology says otherwise. Nothing in the catalog says that Poggio Alto, Le Crete and Tre Ulivi are 3 wineries. Usually it does not matter; it matters as soon as an axiom could merge them. `vr:producedBy` is functional, so a wine recorded with 2 producers makes the reasoner conclude that the 2 names are one winery. The cooperative knows better and says so:

<div class="pair" markdown="1">

```manchester
DifferentIndividuals: vrd:poggio-alto, vrd:le-crete, vrd:tre-ulivi
```

```functional
DifferentIndividuals( vrd:poggio-alto vrd:le-crete vrd:tre-ulivi )
```

```xml
<DifferentIndividuals>
  <NamedIndividual IRI="https://vallerosa.example/id/poggio-alto" />
  <NamedIndividual IRI="https://vallerosa.example/id/le-crete" />
  <NamedIndividual IRI="https://vallerosa.example/id/tre-ulivi" />
</DifferentIndividuals>
```

```csharp
OWLNamedIndividual leCrete = new RDFResource(vrd + "le-crete").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual treUlivi = new RDFResource(vrd + "tre-ulivi").ToEntity<OWLNamedIndividual>();
List<OWLIndividualExpression> wineries = new List<OWLIndividualExpression> { poggioAlto, leCrete, treUlivi };

Console.WriteLine($"known to be different before: {vallerosa.CheckAreDifferentIndividuals(poggioAlto, leCrete)}");
vallerosa.DeclareAssertionAxiom(new OWLDifferentIndividuals(wineries));
Console.WriteLine($"known to be different after: {vallerosa.CheckAreDifferentIndividuals(poggioAlto, leCrete)}");
```

</div>

<div class="result" markdown="1">

```
known to be different before: False
known to be different after: True
```

</div>

With the 3 wineries different, a wine with 2 producers is no longer a merger: it is a contradiction, which the [validator]({{ '/validation/' | relative_url }}) reports.

## Negative facts

Under the open world, a fact that is not stated is unknown. A **negative assertion** states that a fact does not hold. The RDFSharp manual paired grilled steak, `vrd:grilled-steak`, with the wines of Poggio Alto; the cooperative wants it on record that the Vin Santo does not go with it:

<div class="pair" markdown="1">

```manchester
Individual: vrd:vinsanto-2015
    Facts: not vr:pairsWith vrd:grilled-steak
```

```functional
NegativeObjectPropertyAssertion( vr:pairsWith vrd:vinsanto-2015 vrd:grilled-steak )
```

```xml
<NegativeObjectPropertyAssertion>
  <ObjectProperty IRI="https://vallerosa.example/vocab#pairsWith" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015" />
  <NamedIndividual IRI="https://vallerosa.example/id/grilled-steak" />
</NegativeObjectPropertyAssertion>
```

```csharp
OWLObjectProperty pairsWith = new RDFResource(vr + "pairsWith").ToEntity<OWLObjectProperty>();
OWLNamedIndividual vinsanto = new RDFResource(vrd + "vinsanto-2015").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual grilledSteak = new RDFResource(vrd + "grilled-steak").ToEntity<OWLNamedIndividual>();

vallerosa.DeclareEntity(grilledSteak);
OWLNegativeObjectPropertyAssertion noSteakForVinsanto = new OWLNegativeObjectPropertyAssertion(pairsWith, vinsanto, grilledSteak);
vallerosa.DeclareAssertionAxiom(noSteakForVinsanto);
Console.WriteLine($"on record: {vallerosa.CheckHasAssertionAxiom(noSteakForVinsanto)}");
```

</div>

<div class="result" markdown="1">

```
on record: True
```

</div>

A negative assertion adds no fact for the reasoner to propagate; it forbids one. If an import later pairs the Vin Santo with grilled steak, the ontology contradicts itself and the validator says so (`NegativeObjectAssertionsAnalysis`, in [Analysis rules]({{ '/validation/analysis-rules/' | relative_url }})).
