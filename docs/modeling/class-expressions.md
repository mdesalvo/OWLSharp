---
title: Class expressions
permalink: /modeling/class-expressions/
tagline: Describe a class by what its members are
lede: A class expression describes a set of individuals without naming it, by combining classes and by restricting properties. It is the piece of OWL2 that turns the filters of a query into knowledge the ontology holds.
---

> The RDFSharp manual asked its questions in SPARQL: reds and whites together in [Variables and patterns](https://mdesalvo.github.io/RDFSharp/query/patterns/), the light whites under 13 degrees in [Filters](https://mdesalvo.github.io/RDFSharp/query/filters/), the wines of the 2 grapes of a tasting night in [Values](https://mdesalvo.github.io/RDFSharp/query/values/). Each of those questions is a set of wines; OWL2 can describe each set.
{: .story}

## Expressions and their members

Every class expression is an `OWLClassExpression`; a named class, `OWLClass`, is the simplest one. The others are built from classes, properties, individuals and values:

| Expression | Manchester | Members |
|---|---|---|
| `OWLObjectIntersectionOf(list)` | `A and B` | the individuals of all the expressions |
| `OWLObjectUnionOf(list)` | `A or B` | the individuals of at least one expression |
| `OWLObjectComplementOf(A)` | `not A` | the individuals that are not in `A` |
| `OWLObjectOneOf(list)` | `{a, b}` | exactly the individuals listed |
| `OWLObjectSomeValuesFrom(p, A)` | `p some A` | linked by `p` to at least one individual of `A` |
| `OWLObjectAllValuesFrom(p, A)` | `p only A` | linked by `p` to individuals of `A` only |
| `OWLObjectHasValue(p, a)` | `p value a` | linked by `p` to the individual `a` |
| `OWLObjectHasSelf(p)` | `p Self` | linked by `p` to themselves |
| `OWLObjectMinCardinality(p, n, A)` | `p min n A` | linked by `p` to at least `n` individuals (of `A`) |
| `OWLObjectMaxCardinality(p, n, A)` | `p max n A` | linked by `p` to at most `n` individuals (of `A`) |
| `OWLObjectExactCardinality(p, n, A)` | `p exactly n A` | linked by `p` to exactly `n` individuals (of `A`) |
| `OWLDataSomeValuesFrom(d, R)` | `d some R` | with at least one value of `d` in the data range `R` |
| `OWLDataAllValuesFrom(d, R)` | `d only R` | with values of `d` in `R` only |
| `OWLDataHasValue(d, v)` | `d value v` | with the value `v` for `d` |
| `OWLDataMinCardinality`, `OWLDataMaxCardinality`, `OWLDataExactCardinality` | `d min n R`, ... | with at least, at most, exactly `n` values of `d` (in `R`) |

The property `p` of the object restrictions is an object property or its inverse, `OWLObjectInverseOf(p)`, written `inverse p`: `inverse vr:producedBy` links a winery to its wines. The data range `R` of the data restrictions is a datatype or one of the data ranges of [Data properties and datatypes]({{ '/modeling/data-properties/' | relative_url }}). The cardinalities without a class or a data range count every link.

## Asking for the members

`GetIndividualsOf(expression)`, an extension method on the ontology, returns the individuals of a class expression: those asserted to it or to its subclasses and equivalent classes, plus those that satisfy its definition according to the facts of the ontology. The examples of this chapter load the Vallerosa ontology and print the members of each expression with one small function:

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

void PrintMembers(OWLClassExpression expression)
{
    foreach (OWLIndividualExpression member in vallerosa.GetIndividualsOf(expression))
        Console.WriteLine(member.GetIRI());
}

OWLClass wine = new RDFResource(vr + "Wine").ToEntity<OWLClass>();
OWLClass redWine = new RDFResource(vr + "RedWine").ToEntity<OWLClass>();
OWLClass whiteWine = new RDFResource(vr + "WhiteWine").ToEntity<OWLClass>();
OWLObjectProperty producedBy = new RDFResource(vr + "producedBy").ToEntity<OWLObjectProperty>();
OWLObjectProperty grape = new RDFResource(vr + "grape").ToEntity<OWLObjectProperty>();
OWLObjectProperty method = new RDFResource(vr + "method").ToEntity<OWLObjectProperty>();
OWLDataProperty alcohol = new RDFResource(vr + "alcohol").ToEntity<OWLDataProperty>();
OWLDataProperty organic = new RDFResource(vr + "organic").ToEntity<OWLDataProperty>();

PrintMembers(wine);
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/rosso-2021
https://vallerosa.example/id/riserva-2019
https://vallerosa.example/id/bianco-2023
https://vallerosa.example/id/vermentino-2023
https://vallerosa.example/id/rosato-2024
https://vallerosa.example/id/vinsanto-2015
```

</div>

No wine of the file is asserted to be a `vr:Wine`: the 6 come from the 4 subclasses of the colours.

## Intersection, union, complement

Reds and whites together, the union of the [patterns](https://mdesalvo.github.io/RDFSharp/query/patterns/) chapter:

<div class="pair" markdown="1">

```manchester
vr:RedWine or vr:WhiteWine
```

```functional
ObjectUnionOf( vr:RedWine vr:WhiteWine )
```

```xml
<ObjectUnionOf>
  <Class IRI="https://vallerosa.example/vocab#RedWine" />
  <Class IRI="https://vallerosa.example/vocab#WhiteWine" />
</ObjectUnionOf>
```

```csharp
OWLObjectUnionOf redOrWhite = new OWLObjectUnionOf(new List<OWLClassExpression> { redWine, whiteWine });
PrintMembers(redOrWhite);
```

</div>

<div class="result" markdown="1">

```
https://vallerosa.example/id/rosso-2021
https://vallerosa.example/id/riserva-2019
https://vallerosa.example/id/bianco-2023
https://vallerosa.example/id/vermentino-2023
```

</div>

The Vin Santo is not among them: the catalog says it is a sweet wine and nothing says it is a white one.

An intersection keeps the individuals of all its parts. The organic wines, where the RDFSharp manual tested the organic flag in a filter:

<div class="pair" markdown="1">

```manchester
vr:Wine and (vr:organic value "true"^^xsd:boolean)
```

```functional
ObjectIntersectionOf( vr:Wine DataHasValue( vr:organic "true"^^xsd:boolean ) )
```

```xml
<ObjectIntersectionOf>
  <Class IRI="https://vallerosa.example/vocab#Wine" />
  <DataHasValue>
    <DataProperty IRI="https://vallerosa.example/vocab#organic" />
    <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#boolean">true</Literal>
  </DataHasValue>
</ObjectIntersectionOf>
```

```csharp
OWLLiteral yes = new OWLLiteral(RDFTypedLiteral.True);
OWLDataHasValue flaggedOrganic = new OWLDataHasValue(organic, yes);
OWLObjectIntersectionOf organicWines = new OWLObjectIntersectionOf(new List<OWLClassExpression> { wine, flaggedOrganic });
PrintMembers(organicWines);
```

</div>

<div class="result" markdown="1">

```
https://vallerosa.example/id/bianco-2023
https://vallerosa.example/id/vermentino-2023
```

</div>

The complement is where OWL2 stops behaving like a query. The wines that are not organic look like an easy question:

```csharp
OWLClass organicWine = new RDFResource(vr + "OrganicWine").ToEntity<OWLClass>();
OWLObjectComplementOf notOrganic = new OWLObjectComplementOf(organicWine);
OWLObjectIntersectionOf notOrganicWines = new OWLObjectIntersectionOf(new List<OWLClassExpression> { wine, notOrganic });
Console.WriteLine($"members: {vallerosa.GetIndividualsOf(notOrganicWines).Count}");
```

<div class="result" markdown="1">

```
members: 0
```

</div>

None. The reason is worth knowing. OWL2 reasons under the **open world assumption**: what the ontology does not say is unknown, not false. A SPARQL query with `FILTER NOT EXISTS` answers on what is written; OWL2 answers only with what follows from it. For the Vallerosa Red something does follow: `vr:organic` is functional and the Red has the value `false`, so it cannot also have `true` and a complete OWL2 reasoner proves that it is not an organic wine. OWLSharp works with rules, like the reasoners of the OWL 2 RL profile. Rules do not derive that an individual belongs to a complement: `GetIndividualsOf` gives for `not A` only the individuals asserted to it. To ask for the wines that are not organic, ask for what the ontology states, `vr:organic value false`.

## Enumerations

The tasting night of the [Values](https://mdesalvo.github.io/RDFSharp/query/values/) chapter needed the 2 grapes as a fixed list, because "nothing in the catalog says that these two belong together". An enumeration is that list as a class:

<div class="pair" markdown="1">

```manchester
{vrd:sangiovese, vrd:vermentino}
```

```functional
ObjectOneOf( vrd:sangiovese vrd:vermentino )
```

```xml
<ObjectOneOf>
  <NamedIndividual IRI="https://vallerosa.example/id/sangiovese" />
  <NamedIndividual IRI="https://vallerosa.example/id/vermentino" />
</ObjectOneOf>
```

```csharp
OWLNamedIndividual sangiovese = new RDFResource(vrd + "sangiovese").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual vermentino = new RDFResource(vrd + "vermentino").ToEntity<OWLNamedIndividual>();
OWLObjectOneOf tastingGrapes = new OWLObjectOneOf(new List<OWLIndividualExpression> { sangiovese, vermentino });
PrintMembers(tastingGrapes);
```

</div>

<div class="result" markdown="1">

```
https://vallerosa.example/id/sangiovese
https://vallerosa.example/id/vermentino
http://dbpedia.org/resource/Sangiovese
http://dbpedia.org/resource/Vermentino
```

</div>

4 members for 2 names: the catalog says that `vrd:sangiovese` is the same individual as `dbr:Sangiovese` of DBpedia, so the enumeration holds it under both names. `GetIndividualsOf` follows `SameIndividual` unless its second argument, `enableSameAsEntailment`, is `false`.

## Object restrictions

A restriction describes individuals by their links. The wines made from a grape of the tasting night:

<div class="pair" markdown="1">

```manchester
vr:grape some {vrd:sangiovese, vrd:vermentino}
```

```functional
ObjectSomeValuesFrom( vr:grape ObjectOneOf( vrd:sangiovese vrd:vermentino ) )
```

```xml
<ObjectSomeValuesFrom>
  <ObjectProperty IRI="https://vallerosa.example/vocab#grape" />
  <ObjectOneOf>
    <NamedIndividual IRI="https://vallerosa.example/id/sangiovese" />
    <NamedIndividual IRI="https://vallerosa.example/id/vermentino" />
  </ObjectOneOf>
</ObjectSomeValuesFrom>
```

```csharp
OWLObjectSomeValuesFrom fromTastingGrapes = new OWLObjectSomeValuesFrom(grape, tastingGrapes);
PrintMembers(fromTastingGrapes);
```

</div>

<div class="result" markdown="1">

```
https://vallerosa.example/id/rosso-2021
https://vallerosa.example/id/riserva-2019
https://vallerosa.example/id/vermentino-2023
https://vallerosa.example/id/rosato-2024
```

</div>

The wines of one winery, then the wineries of the red wines through the inverse of `vr:producedBy`:

<div class="pair" markdown="1">

```manchester
vr:producedBy value vrd:poggio-alto

inverse vr:producedBy some vr:RedWine
```

```functional
ObjectHasValue( vr:producedBy vrd:poggio-alto )

ObjectSomeValuesFrom( ObjectInverseOf( vr:producedBy ) vr:RedWine )
```

```xml
<ObjectHasValue>
  <ObjectProperty IRI="https://vallerosa.example/vocab#producedBy" />
  <NamedIndividual IRI="https://vallerosa.example/id/poggio-alto" />
</ObjectHasValue>

<ObjectSomeValuesFrom>
  <ObjectInverseOf>
    <ObjectProperty IRI="https://vallerosa.example/vocab#producedBy" />
  </ObjectInverseOf>
  <Class IRI="https://vallerosa.example/vocab#RedWine" />
</ObjectSomeValuesFrom>
```

```csharp
OWLNamedIndividual poggioAlto = new RDFResource(vrd + "poggio-alto").ToEntity<OWLNamedIndividual>();
Console.WriteLine("made by Poggio Alto:");
OWLObjectHasValue madeByPoggioAlto = new OWLObjectHasValue(producedBy, poggioAlto);
PrintMembers(madeByPoggioAlto);

Console.WriteLine("makers of a red wine:");
OWLObjectInverseOf makes = new OWLObjectInverseOf(producedBy);
OWLObjectSomeValuesFrom makersOfRed = new OWLObjectSomeValuesFrom(makes, redWine);
PrintMembers(makersOfRed);
```

</div>

<div class="result" markdown="1">

```
made by Poggio Alto:
https://vallerosa.example/id/rosso-2021
https://vallerosa.example/id/riserva-2019
makers of a red wine:
https://vallerosa.example/id/poggio-alto
```

</div>

Cardinalities count the individuals at the other end of the links. The blends, wines of 2 grapes or more, against the wines of exactly one grape:

<div class="pair" markdown="1">

```manchester
vr:grape min 2

vr:grape exactly 1
```

```functional
ObjectMinCardinality( 2 vr:grape )

ObjectExactCardinality( 1 vr:grape )
```

```xml
<ObjectMinCardinality cardinality="2">
  <ObjectProperty IRI="https://vallerosa.example/vocab#grape" />
</ObjectMinCardinality>

<ObjectExactCardinality cardinality="1">
  <ObjectProperty IRI="https://vallerosa.example/vocab#grape" />
</ObjectExactCardinality>
```

```csharp
OWLObjectMinCardinality atLeastTwoGrapes = new OWLObjectMinCardinality(grape, 2);
OWLObjectExactCardinality exactlyOneGrape = new OWLObjectExactCardinality(grape, 1);
Console.WriteLine($"at least 2 grapes: {vallerosa.GetIndividualsOf(atLeastTwoGrapes).Count}");
Console.WriteLine($"exactly 1 grape: {vallerosa.GetIndividualsOf(exactlyOneGrape).Count}");
```

</div>

<div class="result" markdown="1">

```
at least 2 grapes: 0
exactly 1 grape: 0
```

</div>

No blend, though the catalog gives the Rosso both Sangiovese and Canaiolo. OWL2 makes no unique name assumption: 2 names may well stand for the same grape, as it happens among winemakers, so 2 links do not prove 2 grapes. The cooperative knows that its 5 varieties are different and says so with one axiom, which [Individuals and assertions]({{ '/modeling/assertions/' | relative_url }}) explains:

```csharp
OWLNamedIndividual canaiolo = new RDFResource(vrd + "canaiolo").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual trebbiano = new RDFResource(vrd + "trebbiano").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual malvasia = new RDFResource(vrd + "malvasia").ToEntity<OWLNamedIndividual>();
List<OWLIndividualExpression> varieties = new List<OWLIndividualExpression> { sangiovese, canaiolo, trebbiano, malvasia, vermentino };
vallerosa.DeclareAssertionAxiom(new OWLDifferentIndividuals(varieties));

Console.WriteLine("at least 2 grapes:");
PrintMembers(atLeastTwoGrapes);
Console.WriteLine($"exactly 1 grape: {vallerosa.GetIndividualsOf(exactlyOneGrape).Count}");
```

<div class="result" markdown="1">

```
at least 2 grapes:
https://vallerosa.example/id/rosso-2021
https://vallerosa.example/id/bianco-2023
https://vallerosa.example/id/vinsanto-2015
exactly 1 grape: 0
```

</div>

Now the blends are there, while "exactly one" still has no member. The open world again: the ontology knows that the Vallerosa Reserve has the grape Sangiovese, not that it has no other grape, so "exactly one" cannot be proved. `OWLObjectMaxCardinality`, `OWLObjectExactCardinality` and `OWLObjectAllValuesFrom`, like their data counterparts, get from `GetIndividualsOf` only the individuals asserted to them; the reasoner uses them the other way round, to deduce facts about the individuals that belong to them ([ABox rules]({{ '/reasoning/abox-rules/' | relative_url }})).

## Data restrictions

A data restriction looks at values. The light whites of the [Filters](https://mdesalvo.github.io/RDFSharp/query/filters/) chapter, white wines with an alcohol under 13, use a datatype restricted by a facet:

<div class="pair" markdown="1">

```manchester
vr:WhiteWine and (vr:alcohol some xsd:decimal[< "13"^^xsd:decimal])
```

```functional
ObjectIntersectionOf(
    vr:WhiteWine
    DataSomeValuesFrom( vr:alcohol DatatypeRestriction( xsd:decimal xsd:maxExclusive "13"^^xsd:decimal ) ) )
```

```xml
<ObjectIntersectionOf>
  <Class IRI="https://vallerosa.example/vocab#WhiteWine" />
  <DataSomeValuesFrom>
    <DataProperty IRI="https://vallerosa.example/vocab#alcohol" />
    <DatatypeRestriction>
      <Datatype IRI="http://www.w3.org/2001/XMLSchema#decimal" />
      <FacetRestriction facet="http://www.w3.org/2001/XMLSchema#maxExclusive">
        <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#decimal">13</Literal>
      </FacetRestriction>
    </DatatypeRestriction>
  </DataSomeValuesFrom>
</ObjectIntersectionOf>
```

```csharp
OWLDatatype xsdDecimal = RDFVocabulary.XSD.DECIMAL.ToEntity<OWLDatatype>();
OWLLiteral thirteen = new OWLLiteral(new RDFTypedLiteral("13", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
OWLFacetRestriction lessThanThirteen = new OWLFacetRestriction(thirteen, RDFVocabulary.XSD.MAX_EXCLUSIVE);
OWLDatatypeRestriction underThirteen = new OWLDatatypeRestriction(xsdDecimal, new List<OWLFacetRestriction> { lessThanThirteen });

OWLDataSomeValuesFrom light = new OWLDataSomeValuesFrom(alcohol, underThirteen);
OWLObjectIntersectionOf lightWhites = new OWLObjectIntersectionOf(new List<OWLClassExpression> { whiteWine, light });
PrintMembers(lightWhites);
```

</div>

<div class="result" markdown="1">

```
https://vallerosa.example/id/bianco-2023
https://vallerosa.example/id/vermentino-2023
```

</div>

## A promise of the RDFSharp manual

The last page of the RDFSharp manual says that RDF Schema cannot express "that a wine above 15 degrees made from dried grapes is a sweet wine". The first half of that sentence is a class expression: wines, with an alcohol above 15, made with the `vrd:appassimento` method.

<div class="pair" markdown="1">

```manchester
vr:Wine
    and (vr:alcohol some xsd:decimal[> "15"^^xsd:decimal])
    and (vr:method value vrd:appassimento)
```

```functional
ObjectIntersectionOf(
    vr:Wine
    DataSomeValuesFrom( vr:alcohol DatatypeRestriction( xsd:decimal xsd:minExclusive "15"^^xsd:decimal ) )
    ObjectHasValue( vr:method vrd:appassimento ) )
```

```xml
<ObjectIntersectionOf>
  <Class IRI="https://vallerosa.example/vocab#Wine" />
  <DataSomeValuesFrom>
    <DataProperty IRI="https://vallerosa.example/vocab#alcohol" />
    <DatatypeRestriction>
      <Datatype IRI="http://www.w3.org/2001/XMLSchema#decimal" />
      <FacetRestriction facet="http://www.w3.org/2001/XMLSchema#minExclusive">
        <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#decimal">15</Literal>
      </FacetRestriction>
    </DatatypeRestriction>
  </DataSomeValuesFrom>
  <ObjectHasValue>
    <ObjectProperty IRI="https://vallerosa.example/vocab#method" />
    <NamedIndividual IRI="https://vallerosa.example/id/appassimento" />
  </ObjectHasValue>
</ObjectIntersectionOf>
```

```csharp
OWLNamedIndividual appassimento = new RDFResource(vrd + "appassimento").ToEntity<OWLNamedIndividual>();

OWLLiteral fifteen = new OWLLiteral(new RDFTypedLiteral("15", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
OWLFacetRestriction moreThanFifteen = new OWLFacetRestriction(fifteen, RDFVocabulary.XSD.MIN_EXCLUSIVE);
OWLDatatypeRestriction overFifteen = new OWLDatatypeRestriction(xsdDecimal, new List<OWLFacetRestriction> { moreThanFifteen });

OWLDataSomeValuesFrom strong = new OWLDataSomeValuesFrom(alcohol, overFifteen);
OWLObjectHasValue fromDriedGrapes = new OWLObjectHasValue(method, appassimento);
OWLObjectIntersectionOf strongFromDriedGrapes = new OWLObjectIntersectionOf(
    new List<OWLClassExpression> { wine, strong, fromDriedGrapes });
PrintMembers(strongFromDriedGrapes);
```

</div>

<div class="result" markdown="1">

```
https://vallerosa.example/id/vinsanto-2015
```

</div>

The second half, "is a sweet wine", is an axiom: [Class axioms]({{ '/modeling/class-axioms/' | relative_url }}) makes this expression a subclass of `vr:SweetWine`.

## What GetIndividualsOf answers

| Expression | Answered from |
|---|---|
| a class | its assertions, its subclasses, its equivalent classes |
| `and`, `or`, `{...}` | their parts, evaluated one by one |
| `some`, `value`, `Self`, `min` (object and data) | the property assertions of the ontology |
| `not`, `only`, `max`, `exactly` (object and data) | the class assertions made on the expression only: proving them needs what the ontology does not say, which the rules of OWLSharp never assume |

The members of an expression are computed on the facts that the ontology holds when it is asked. The [reasoner]({{ '/reasoning/reasoner/' | relative_url }}) adds the facts that follow from the axioms, after which the same question can have more answers.
