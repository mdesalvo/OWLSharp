---
title: Object property axioms
permalink: /modeling/object-properties/
tagline: What a link between individuals implies
lede: Object property axioms say what a relation between individuals is like. A part of a part is a part, a wine has one producer, a winery produces what is produced by it and a wine comes from wherever its producer is. Each of these is one axiom.
---

> In the [Property paths](https://mdesalvo.github.io/RDFSharp/query/property-paths/) chapter of the RDFSharp manual, the cooperative wanted every wine of Tuscany, at the end of "a chain of unknown length": wine, producer, subzone, valley, region. The path `vr:producedBy/vr:locatedIn/vr:partOf*` had to be written in every query that needed it. The ontology says it once.
{: .story}

## The axioms

| Axiom | Manchester | Says |
|---|---|---|
| `OWLObjectPropertyDomain(p, C)` | `Domain: C` | whatever has a `p` link is a `C` |
| `OWLObjectPropertyRange(p, C)` | `Range: C` | whatever a `p` link reaches is a `C` |
| `OWLSubObjectPropertyOf(p, q)` | `SubPropertyOf: q` | every `p` link is a `q` link |
| `OWLSubObjectPropertyOf(chain, q)` | `SubPropertyChain: p1 o p2` | following `p1` then `p2` gives a `q` link |
| `OWLEquivalentObjectProperties(list)` | `EquivalentTo:` | the properties have the same links |
| `OWLDisjointObjectProperties(list)` | `DisjointWith:` | no 2 individuals are linked by 2 of them |
| `OWLInverseObjectProperties(p, q)` | `InverseOf: q` | `a p b` exactly when `b q a` |
| `OWLFunctionalObjectProperty(p)` | `Characteristics: Functional` | an individual has at most one `p` link |
| `OWLInverseFunctionalObjectProperty(p)` | `Characteristics: InverseFunctional` | an individual is reached by at most one `p` link |
| `OWLTransitiveObjectProperty(p)` | `Characteristics: Transitive` | `a p b` and `b p c` give `a p c` |
| `OWLSymmetricObjectProperty(p)` | `Characteristics: Symmetric` | `a p b` gives `b p a` |
| `OWLAsymmetricObjectProperty(p)` | `Characteristics: Asymmetric` | `a p b` excludes `b p a` |
| `OWLReflexiveObjectProperty(p)` | `Characteristics: Reflexive` | every individual is linked to itself |
| `OWLIrreflexiveObjectProperty(p)` | `Characteristics: Irreflexive` | no individual is linked to itself |

`DeclareObjectPropertyAxiom` adds them to `ObjectPropertyAxioms`. It does not look for copies of them: the copies are dropped all together when the ontology is read, written, reasoned on, validated or profiled, or when you call `DeduplicateAsync`. The characteristics take an object property or its inverse; the other axioms take any object property expression. The ontology answers questions about them with `GetSubObjectPropertiesOf`, `GetSuperObjectPropertiesOf`, `GetEquivalentObjectProperties`, `GetDisjointObjectProperties` and their `Check...` forms, plus one `CheckHas...ObjectProperty` method for each characteristic.

## Characteristics

The Vallerosa ontology gives 3 of its properties a characteristic or an inverse:

<div class="pair" markdown="1">

```manchester
ObjectProperty: vr:partOf
    Characteristics: Transitive

ObjectProperty: vr:producedBy
    InverseOf: vr:produces
    Characteristics: Functional
```

```functional
TransitiveObjectProperty( vr:partOf )
InverseObjectProperties( vr:producedBy vr:produces )
FunctionalObjectProperty( vr:producedBy )
```

```xml
<TransitiveObjectProperty>
  <ObjectProperty IRI="https://vallerosa.example/vocab#partOf" />
</TransitiveObjectProperty>
<InverseObjectProperties>
  <ObjectProperty IRI="https://vallerosa.example/vocab#producedBy" />
  <ObjectProperty IRI="https://vallerosa.example/vocab#produces" />
</InverseObjectProperties>
<FunctionalObjectProperty>
  <ObjectProperty IRI="https://vallerosa.example/vocab#producedBy" />
</FunctionalObjectProperty>
```

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

OWLObjectProperty partOf = new RDFResource(vr + "partOf").ToEntity<OWLObjectProperty>();
OWLObjectProperty producedBy = new RDFResource(vr + "producedBy").ToEntity<OWLObjectProperty>();
OWLObjectProperty produces = new RDFResource(vr + "produces").ToEntity<OWLObjectProperty>();
OWLObjectProperty locatedIn = new RDFResource(vr + "locatedIn").ToEntity<OWLObjectProperty>();
OWLObjectProperty comesFrom = new RDFResource(vr + "comesFrom").ToEntity<OWLObjectProperty>();

Console.WriteLine($"vr:partOf is transitive: {vallerosa.CheckHasTransitiveObjectProperty(partOf)}");
Console.WriteLine($"vr:producedBy is functional: {vallerosa.CheckHasFunctionalObjectProperty(producedBy)}");
foreach (OWLInverseObjectProperties inverse in vallerosa.GetObjectPropertyAxiomsOfType<OWLInverseObjectProperties>())
{
    Console.WriteLine($"inverse: {inverse.LeftObjectPropertyExpression.GetIRI()}");
    Console.WriteLine($"     of: {inverse.RightObjectPropertyExpression.GetIRI()}");
}
```

</div>

<div class="result" markdown="1">

```
vr:partOf is transitive: True
vr:producedBy is functional: True
inverse: https://vallerosa.example/vocab#producedBy
     of: https://vallerosa.example/vocab#produces
```

</div>

What each one buys:

- `vr:partOf` is **transitive**: the catalog says that the Hilltop is part of the valley and the valley part of Tuscany, so the Hilltop is part of Tuscany and of Italy as well.
- `vr:producedBy` is **functional**: a wine has one producer. If an import gives a wine a second producer, either the 2 names are the same winery or the import is wrong; the reasoner deduces the first ([ABox rules]({{ '/reasoning/abox-rules/' | relative_url }})) and the [validator]({{ '/validation/' | relative_url }}) reports the second when the 2 wineries are known to be different.
- `vr:produces` is the **inverse** of `vr:producedBy`: the catalog writes only `vrd:rosso-2021 vr:producedBy vrd:poggio-alto`; the ontology knows that Poggio Alto produces the Vallerosa Red.

## Chains of properties

A chain makes one property out of several in a row. `vr:comesFrom` has 2:

<div class="pair" markdown="1">

```manchester
ObjectProperty: vr:comesFrom
    SubPropertyChain: vr:producedBy o vr:locatedIn, vr:comesFrom o vr:partOf
    Domain: vr:Wine
    Range: vr:Area
```

```functional
SubObjectPropertyOf( ObjectPropertyChain( vr:producedBy vr:locatedIn ) vr:comesFrom )
SubObjectPropertyOf( ObjectPropertyChain( vr:comesFrom vr:partOf ) vr:comesFrom )
ObjectPropertyDomain( vr:comesFrom vr:Wine )
ObjectPropertyRange( vr:comesFrom vr:Area )
```

```xml
<SubObjectPropertyOf>
  <ObjectPropertyChain>
    <ObjectProperty IRI="https://vallerosa.example/vocab#producedBy" />
    <ObjectProperty IRI="https://vallerosa.example/vocab#locatedIn" />
  </ObjectPropertyChain>
  <ObjectProperty IRI="https://vallerosa.example/vocab#comesFrom" />
</SubObjectPropertyOf>
<SubObjectPropertyOf>
  <ObjectPropertyChain>
    <ObjectProperty IRI="https://vallerosa.example/vocab#comesFrom" />
    <ObjectProperty IRI="https://vallerosa.example/vocab#partOf" />
  </ObjectPropertyChain>
  <ObjectProperty IRI="https://vallerosa.example/vocab#comesFrom" />
</SubObjectPropertyOf>
<ObjectPropertyDomain>
  <ObjectProperty IRI="https://vallerosa.example/vocab#comesFrom" />
  <Class IRI="https://vallerosa.example/vocab#Wine" />
</ObjectPropertyDomain>
<ObjectPropertyRange>
  <ObjectProperty IRI="https://vallerosa.example/vocab#comesFrom" />
  <Class IRI="https://vallerosa.example/vocab#Area" />
</ObjectPropertyRange>
```

```csharp
foreach (OWLSubObjectPropertyOf chainAxiom in vallerosa.GetObjectPropertyAxiomsOfType<OWLSubObjectPropertyOf>())
{
    Console.WriteLine($"{chainAxiom.SuperObjectPropertyExpression.GetIRI()} follows from");
    foreach (OWLObjectPropertyExpression link in chainAxiom.SubObjectPropertyChain.ObjectPropertyExpressions)
        Console.WriteLine($"    {link.GetIRI()}");
}
```

</div>

<div class="result" markdown="1">

```
https://vallerosa.example/vocab#comesFrom follows from
    https://vallerosa.example/vocab#producedBy
    https://vallerosa.example/vocab#locatedIn
https://vallerosa.example/vocab#comesFrom follows from
    https://vallerosa.example/vocab#comesFrom
    https://vallerosa.example/vocab#partOf
```

</div>

The first chain says that a wine comes from the area of its producer. The second, recursive, says that whatever a wine comes from, it also comes from every area containing it. Together they are the property path of the RDFSharp manual, `vr:producedBy/vr:locatedIn/vr:partOf*`, as a property of the ontology.

A chain is built with `OWLObjectPropertyChain`, a list of object property expressions; it goes in the `OWLSubObjectPropertyOf` constructor that takes a chain:

<!-- pagecheck: skip -->
```csharp
List<OWLObjectPropertyExpression> links = new List<OWLObjectPropertyExpression> { producedBy, locatedIn };
OWLObjectPropertyChain areaOfTheProducer = new OWLObjectPropertyChain(links);
vallerosa.DeclareObjectPropertyAxiom(new OWLSubObjectPropertyOf(areaOfTheProducer, comesFrom));
```

## What OWL 2 DL forbids

A property defined by a chain, or a transitive one, is **not simple**: its links follow from other links. OWL 2 DL keeps reasoning decidable by [not allowing such properties](https://www.w3.org/TR/owl2-syntax/#Global_Restrictions_on_Axioms_in_OWL_2_DL) in some places: in cardinality restrictions, in `Self` and in functional, inverse functional, irreflexive, asymmetric and disjointness axioms. `vr:comesFrom` cannot be made functional and `vr:partOf` cannot be made irreflexive, however true that might be: the ontology would leave OWL 2 DL. The chains must also be regular: a chain may use the property it defines only as its first or its last link, as the second chain above does.

## What the reasoner makes of them

The axioms add no fact by themselves; the [reasoner]({{ '/reasoning/reasoner/' | relative_url }}) applies them. A preview, on the Vin Santo:

```csharp
OWLNamedIndividual vinsanto = new RDFResource(vrd + "vinsanto-2015").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual leCrete = new RDFResource(vrd + "le-crete").ToEntity<OWLNamedIndividual>();

await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa);

OWLNamedIndividualView vinsantoView = new OWLNamedIndividualView(vinsanto, vallerosa);
foreach (OWLObjectPropertyAssertion link in await vinsantoView.ObjectAssertionsAsync())
    if (link.ObjectPropertyExpression.GetIRI().Equals(comesFrom.GetIRI()))
        Console.WriteLine($"the Vin Santo comes from {link.TargetIndividualExpression.GetIRI()}");

OWLNamedIndividualView leCreteView = new OWLNamedIndividualView(leCrete, vallerosa);
foreach (OWLObjectPropertyAssertion link in await leCreteView.ObjectAssertionsAsync())
    if (link.ObjectPropertyExpression.GetIRI().Equals(produces.GetIRI()))
        Console.WriteLine($"Le Crete produces {link.TargetIndividualExpression.GetIRI()}");
```

<div class="result" markdown="1">

```
the Vin Santo comes from https://vallerosa.example/id/colle-nord
the Vin Santo comes from https://vallerosa.example/id/valle-rosa
the Vin Santo comes from https://vallerosa.example/id/tuscany
the Vin Santo comes from https://vallerosa.example/id/italy
Le Crete produces https://vallerosa.example/id/bianco-2023
Le Crete produces https://vallerosa.example/id/vinsanto-2015
```

</div>

The Vin Santo comes from the North Hill, the Rose Valley, Tuscany and Italy, 4 facts that no file states. Tenuta Le Crete produces its 2 wines, though the catalog only says it the other way round.
