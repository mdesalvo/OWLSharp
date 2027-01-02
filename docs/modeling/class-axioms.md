---
title: Class axioms
permalink: /modeling/class-axioms/
tagline: Subclasses, definitions and classes that never meet
lede: 4 axioms relate classes to each other. A subclass is contained in its superclass, equivalent classes have the same members, disjoint classes share none and a disjoint union splits a class into parts that do not overlap.
---

> In the [Property paths](https://mdesalvo.github.io/RDFSharp/query/property-paths/) chapter of the RDFSharp manual, every query that wanted "every wine, whatever its subclass" walked `rdfs:subClassOf*` by hand. In the ontology the hierarchy is stated once; so are 2 things RDF Schema could not say: that a red wine is never a white wine and what makes a wine Tuscan.
{: .story}

## The 4 axioms

| Axiom | Manchester | Says |
|---|---|---|
| `OWLSubClassOf(sub, super)` | `Class: sub SubClassOf: super` | every individual of `sub` is an individual of `super` |
| `OWLEquivalentClasses(list)` | `EquivalentClasses: A, B` | the expressions have the same individuals |
| `OWLDisjointClasses(list)` | `DisjointClasses: A, B, C` | no individual belongs to 2 of them |
| `OWLDisjointUnion(C, list)` | `Class: C DisjointUnionOf: A, B` | `C` is the union of the expressions, which are disjoint |

They take class expressions, named or not. `DeclareClassAxiom` adds one to `ClassAxioms`. It does not look for a copy of it: the copies are dropped all together when the ontology is read, written, reasoned on, validated or profiled, or when you call `DeduplicateAsync`. On the ontology, a family of extension methods answers questions about them:

| Method | Answers |
|---|---|
| `GetSubClassesOf(C)`, `GetSuperClassesOf(C)` | the class expressions below or above `C`, following subclasses, equivalences and disjoint unions |
| `GetEquivalentClasses(C)` | the class expressions equivalent to `C`, transitively |
| `GetDisjointClasses(C)` | the class expressions disjoint with `C`, through `DisjointClasses` and `DisjointUnion` axioms, equivalences and subclasses |
| `CheckIsSubClassOf(A, B)`, `CheckIsSuperClassOf(A, B)`, `CheckAreEquivalentClasses(A, B)`, `CheckAreDisjointClasses(A, B)` | the same questions as yes or no |
| `GetClassAxiomsOfType<T>()` | the class axioms of one kind |

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

OWLClass wine = new RDFResource(vr + "Wine").ToEntity<OWLClass>();
OWLClass redWine = new RDFResource(vr + "RedWine").ToEntity<OWLClass>();
OWLClass whiteWine = new RDFResource(vr + "WhiteWine").ToEntity<OWLClass>();
OWLClass sweetWine = new RDFResource(vr + "SweetWine").ToEntity<OWLClass>();

foreach (OWLClassExpression subClass in vallerosa.GetSubClassesOf(wine))
    Console.WriteLine(subClass.GetIRI());
Console.WriteLine($"a sweet wine is a wine: {vallerosa.CheckIsSubClassOf(sweetWine, wine)}");
```

<div class="result" markdown="1">

```
https://vallerosa.example/vocab#RedWine
https://vallerosa.example/vocab#WhiteWine
https://vallerosa.example/vocab#RoseWine
https://vallerosa.example/vocab#SweetWine
a sweet wine is a wine: True
```

</div>

## Subclasses

`SubClassOf` is the one class axiom that RDF Schema has too, as `rdfs:subClassOf`: the lift of the [previous chapter]({{ '/modeling/from-rdf/' | relative_url }}) brought the 4 colours below `vr:Wine`. With it, the members of a class include those of its subclasses, without any walk:

```csharp
foreach (OWLIndividualExpression member in vallerosa.GetIndividualsOf(wine))
    Console.WriteLine(member.GetIRI());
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

The subclass of a `SubClassOf` can be any class expression, not only a named class. Such an axiom, a **general class inclusion**, states a sufficient condition: whatever satisfies the expression belongs to the superclass. It is the second half of the sentence that the RDFSharp manual leaves to OWL2, "a wine above 15 degrees made from dried grapes is a sweet wine". The first half was the expression of the [previous chapter]({{ '/modeling/class-expressions/' | relative_url }}):

<div class="pair" markdown="1">

```functional
SubClassOf(
    ObjectIntersectionOf(
        vr:Wine
        DataSomeValuesFrom( vr:alcohol DatatypeRestriction( xsd:decimal xsd:minExclusive "15"^^xsd:decimal ) )
        ObjectHasValue( vr:method vrd:appassimento ) )
    vr:SweetWine )
```

```xml
<SubClassOf>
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
  <Class IRI="https://vallerosa.example/vocab#SweetWine" />
</SubClassOf>
```

```csharp
OWLDataProperty alcohol = new RDFResource(vr + "alcohol").ToEntity<OWLDataProperty>();
OWLObjectProperty method = new RDFResource(vr + "method").ToEntity<OWLObjectProperty>();
OWLNamedIndividual appassimento = new RDFResource(vrd + "appassimento").ToEntity<OWLNamedIndividual>();
OWLDatatype xsdDecimal = RDFVocabulary.XSD.DECIMAL.ToEntity<OWLDatatype>();

OWLLiteral fifteen = new OWLLiteral(new RDFTypedLiteral("15", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
OWLFacetRestriction moreThanFifteen = new OWLFacetRestriction(fifteen, RDFVocabulary.XSD.MIN_EXCLUSIVE);
OWLDatatypeRestriction overFifteen = new OWLDatatypeRestriction(xsdDecimal, new List<OWLFacetRestriction> { moreThanFifteen });

OWLDataSomeValuesFrom strong = new OWLDataSomeValuesFrom(alcohol, overFifteen);
OWLObjectHasValue fromDriedGrapes = new OWLObjectHasValue(method, appassimento);
OWLObjectIntersectionOf strongFromDriedGrapes = new OWLObjectIntersectionOf(
    new List<OWLClassExpression> { wine, strong, fromDriedGrapes });

vallerosa.DeclareClassAxiom(new OWLSubClassOf(strongFromDriedGrapes, sweetWine));
```

</div>

This pair shows the Functional-Style syntax: [Manchester syntax](https://www.w3.org/TR/owl2-manchester-syntax/) has no place for a general class inclusion, since its `SubClassOf:` belongs to the frame of a named class. An ontology saved as Manchester leaves the axiom out and says so on `OWLEvents.OnWarning`; OWL2/XML and Functional-Style keep it.

The Vin Santo is already a sweet wine in the catalog. The axiom shows what it is for when a new wine comes in: Tenuta Le Crete adds a straw wine of 2022, made from dried grapes with an alcohol of 15.5, but records it only as a wine.

```csharp
OWLNamedIndividual passito = new RDFResource(vrd + "passito-2022").ToEntity<OWLNamedIndividual>();
OWLLiteral fifteenAndHalf = new OWLLiteral(new RDFTypedLiteral("15.5", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));

vallerosa.DeclareEntity(passito);
vallerosa.DeclareAssertionAxiom(new OWLClassAssertion(wine, passito));
vallerosa.DeclareAssertionAxiom(new OWLDataPropertyAssertion(alcohol, passito, fifteenAndHalf));
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(method, passito, appassimento));

foreach (OWLIndividualExpression member in vallerosa.GetIndividualsOf(sweetWine))
    Console.WriteLine(member.GetIRI());
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/vinsanto-2015
https://vallerosa.example/id/passito-2022
```

</div>

Nobody wrote that the straw wine is sweet: it is, because it satisfies the condition.

## Equivalent classes

`EquivalentClasses` states that the expressions have the same members. Between a named class and an anonymous expression it is a **definition**: the expression is both a necessary and a sufficient condition. The 2 defined classes of the Vallerosa ontology are of this kind:

```csharp
OWLClass tuscanWine = new RDFResource(vr + "TuscanWine").ToEntity<OWLClass>();
OWLClass organicWine = new RDFResource(vr + "OrganicWine").ToEntity<OWLClass>();

foreach (OWLEquivalentClasses definition in vallerosa.GetClassAxiomsOfType<OWLEquivalentClasses>())
    Console.WriteLine($"defined class: {definition.ClassExpressions[0].GetIRI()}");

foreach (OWLIndividualExpression member in vallerosa.GetIndividualsOf(organicWine))
    Console.WriteLine($"organic wine: {member.GetIRI()}");
Console.WriteLine($"Tuscan wines: {vallerosa.GetIndividualsOf(tuscanWine).Count}");
```

<div class="result" markdown="1">

```
defined class: https://vallerosa.example/vocab#TuscanWine
defined class: https://vallerosa.example/vocab#OrganicWine
organic wine: https://vallerosa.example/id/bianco-2023
organic wine: https://vallerosa.example/id/vermentino-2023
Tuscan wines: 0
```

</div>

The organic wines are found at once: their definition asks for a value that the catalog states. The Tuscan wines are none, yet: their definition asks for `vr:comesFrom vrd:tuscany`, a fact that no wine of the file has. It follows from a chain of properties and a transitive one, which only the [reasoner]({{ '/reasoning/reasoner/' | relative_url }}) works out.

## Disjoint classes

`DisjointClasses` says that no individual belongs to 2 of the classes. RDF Schema had no way to say it: the catalog of the RDFSharp manual could hold a wine both red and white and nothing would object. The Vallerosa ontology states 2 disjointness axioms, the 3 colours and the 9 top classes of the vocabulary:

<div class="pair" markdown="1">

```manchester
DisjointClasses: vr:RedWine, vr:WhiteWine, vr:RoseWine
```

```functional
DisjointClasses( vr:RedWine vr:WhiteWine vr:RoseWine )
```

```xml
<DisjointClasses>
  <Class IRI="https://vallerosa.example/vocab#RedWine" />
  <Class IRI="https://vallerosa.example/vocab#WhiteWine" />
  <Class IRI="https://vallerosa.example/vocab#RoseWine" />
</DisjointClasses>
```

```csharp
Console.WriteLine($"red and white are disjoint: {vallerosa.CheckAreDisjointClasses(redWine, whiteWine)}");
Console.WriteLine($"sweet and white are disjoint: {vallerosa.CheckAreDisjointClasses(sweetWine, whiteWine)}");
foreach (OWLClassExpression disjointClass in vallerosa.GetDisjointClasses(wine))
    Console.WriteLine($"never a wine: {disjointClass.GetIRI()}");
```

</div>

<div class="result" markdown="1">

```
red and white are disjoint: True
sweet and white are disjoint: False
never a wine: https://vallerosa.example/vocab#Cooperative
never a wine: https://vallerosa.example/vocab#Producer
never a wine: https://vallerosa.example/vocab#Area
never a wine: https://vallerosa.example/vocab#Grape
never a wine: https://vallerosa.example/vocab#Dish
never a wine: https://vallerosa.example/vocab#Person
never a wine: https://vallerosa.example/vocab#Shop
never a wine: https://vallerosa.example/vocab#Sale
```

</div>

A sweet wine and a white wine are not disjoint: the Vin Santo is made from white grapes and a sweet white is possible. A wine is disjoint from the 8 other top classes: it is never a winery, an area or a grape. Disjointness does not add facts; it forbids some. A wine asserted both red and white makes the ontology **inconsistent**, a contradiction that the [validator]({{ '/validation/' | relative_url }}) reports.

## Disjoint unions

`DisjointUnion` says 2 things at once: a class is the union of some class expressions and those expressions are pairwise disjoint. The cooperative sells still wines and sparkling wines; every wine is exactly one of the 2:

<div class="pair" markdown="1">

```manchester
Class: vr:Wine
    DisjointUnionOf: vr:StillWine, vr:SparklingWine
```

```functional
DisjointUnion( vr:Wine vr:StillWine vr:SparklingWine )
```

```xml
<DisjointUnion>
  <Class IRI="https://vallerosa.example/vocab#Wine" />
  <Class IRI="https://vallerosa.example/vocab#StillWine" />
  <Class IRI="https://vallerosa.example/vocab#SparklingWine" />
</DisjointUnion>
```

```csharp
OWLClass stillWine = new RDFResource(vr + "StillWine").ToEntity<OWLClass>();
OWLClass sparklingWine = new RDFResource(vr + "SparklingWine").ToEntity<OWLClass>();
List<OWLClassExpression> kindsOfWine = new List<OWLClassExpression> { stillWine, sparklingWine };

vallerosa.DeclareEntity(stillWine);
vallerosa.DeclareEntity(sparklingWine);
vallerosa.DeclareClassAxiom(new OWLDisjointUnion(wine, kindsOfWine));

Console.WriteLine($"still and sparkling are disjoint: {vallerosa.CheckAreDisjointClasses(stillWine, sparklingWine)}");
Console.WriteLine($"a still wine is a wine: {vallerosa.CheckIsSubClassOf(stillWine, wine)}");
```

</div>

<div class="result" markdown="1">

```
still and sparkling are disjoint: True
a still wine is a wine: True
```

</div>

Both halves of the axiom are visible to the helpers. `CheckAreDisjointClasses` reads the parts of a disjoint union as pairwise disjoint, so a still wine is never a sparkling one. `CheckIsSubClassOf` follows the union, so the still wines are wines. A part is not disjoint with the class it splits: `CheckAreDisjointClasses(stillWine, wine)` answers `false`. The reasoner writes the same knowledge down as explicit `DisjointClasses` axioms (`TBoxDisjointClassesEntailment` in [TBox rules]({{ '/reasoning/tbox-rules/' | relative_url }})), which matters for the tools that read the axioms rather than the helpers.
