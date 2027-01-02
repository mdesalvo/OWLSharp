---
title: Data properties and datatypes
permalink: /modeling/data-properties/
tagline: Values, the ranges they live in and the keys they make
lede: Data property axioms say what a relation between an individual and a value is like. Data ranges describe sets of values, from a plain datatype to a decimal between 0 and 20; a datatype definition gives such a set a name. Keys turn values into identity.
---

> In the [Datatypes and facets](https://mdesalvo.github.io/RDFSharp/model/datatypes/) chapter of the RDFSharp manual, a spreadsheet import brought a wine with an alcohol of 135 and the cooperative taught the library that an alcohol by volume is a decimal from 0 to 20. The Vallerosa ontology keeps that lesson as a datatype of its own, `vr:abv`.
{: .story}

## Data property axioms

| Axiom | Manchester | Says |
|---|---|---|
| `OWLDataPropertyDomain(d, C)` | `Domain: C` | whatever has a `d` value is a `C` |
| `OWLDataPropertyRange(d, R)` | `Range: R` | every `d` value is in the data range `R` |
| `OWLSubDataPropertyOf(d, e)` | `SubPropertyOf: e` | every `d` value is an `e` value |
| `OWLEquivalentDataProperties(list)` | `EquivalentTo:` | the properties have the same values |
| `OWLDisjointDataProperties(list)` | `DisjointWith:` | no individual has the same value for 2 of them |
| `OWLFunctionalDataProperty(d)` | `Characteristics: Functional` | an individual has at most one `d` value |

`DeclareDataPropertyAxiom` adds them to `DataPropertyAxioms`. It does not look for copies of them: the copies are dropped all together when the ontology is read, written, reasoned on, validated or profiled, or when you call `DeduplicateAsync`. The ontology answers with `GetSubDataPropertiesOf`, `GetSuperDataPropertiesOf`, `GetEquivalentDataProperties`, `GetDisjointDataProperties`, their `Check...` forms and `CheckHasFunctionalDataProperty`. The 4 data properties of the Vallerosa ontology are functional, each with its range:

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

foreach (OWLFunctionalDataProperty functional in vallerosa.GetDataPropertyAxiomsOfType<OWLFunctionalDataProperty>())
    Console.WriteLine($"functional: {functional.DataProperty.GetIRI()}");

foreach (OWLDataPropertyRange range in vallerosa.GetDataPropertyAxiomsOfType<OWLDataPropertyRange>())
    Console.WriteLine($"{range.DataProperty.GetIRI()} -> {range.DataRangeExpression.GetIRI()}");
```

<div class="result" markdown="1">

```
functional: https://vallerosa.example/vocab#vintage
functional: https://vallerosa.example/vocab#alcohol
functional: https://vallerosa.example/vocab#price
functional: https://vallerosa.example/vocab#organic
https://vallerosa.example/vocab#price -> http://www.w3.org/2001/XMLSchema#decimal
https://vallerosa.example/vocab#organic -> http://www.w3.org/2001/XMLSchema#boolean
https://vallerosa.example/vocab#vintage -> http://www.w3.org/2001/XMLSchema#integer
https://vallerosa.example/vocab#alcohol -> https://vallerosa.example/vocab#abv
```

</div>

## Data ranges

A data range is a set of values, as a class is a set of individuals. Every data range is an `OWLDataRangeExpression`:

| Data range | Manchester | Values |
|---|---|---|
| `OWLDatatype(iri)` | `xsd:decimal` | the values of a datatype |
| `OWLDatatypeRestriction(datatype, facets)` | `xsd:decimal[>= 0, <= 20]` | the values of a datatype that satisfy every facet |
| `OWLDataOneOf(literals)` | `{"it", "en"}` | exactly the values listed |
| `OWLDataIntersectionOf(list)` | `R and S` | the values in all the ranges |
| `OWLDataUnionOf(list)` | `R or S` | the values in at least one range |
| `OWLDataComplementOf(R)` | `not R` | the values outside `R` |

A facet is an `OWLFacetRestriction(literal, facet)`, where the facet is one of the IRIs of XML Schema that RDFSharp has in `RDFVocabulary.XSD`:

| Facet | Manchester | For |
|---|---|---|
| `MIN_INCLUSIVE`, `MIN_EXCLUSIVE`, `MAX_INCLUSIVE`, `MAX_EXCLUSIVE` | `>=`, `>`, `<=`, `<` | numbers and dates: the bound is a value of the datatype, decimals and negatives included |
| `LENGTH`, `MIN_LENGTH`, `MAX_LENGTH` | `length`, `minLength`, `maxLength` | strings and binary data: a count, a non-negative integer |
| `PATTERN` | `pattern` | strings: a regular expression the whole value must match |

`CheckIsLiteralOf(range, literal)` tells whether a value belongs to a data range. The import of the RDFSharp manual, 135 instead of 13.5, against the alcohol of the cooperative:

```csharp
OWLDatatype xsdDecimal = RDFVocabulary.XSD.DECIMAL.ToEntity<OWLDatatype>();
OWLLiteral zero = new OWLLiteral(new RDFTypedLiteral("0", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
OWLLiteral twenty = new OWLLiteral(new RDFTypedLiteral("20", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
OWLFacetRestriction fromZero = new OWLFacetRestriction(zero, RDFVocabulary.XSD.MIN_INCLUSIVE);
OWLFacetRestriction upToTwenty = new OWLFacetRestriction(twenty, RDFVocabulary.XSD.MAX_INCLUSIVE);
List<OWLFacetRestriction> fromZeroToTwenty = new List<OWLFacetRestriction> { fromZero, upToTwenty };
OWLDatatypeRestriction alcoholByVolume = new OWLDatatypeRestriction(xsdDecimal, fromZeroToTwenty);
OWLDataComplementOf anythingElse = new OWLDataComplementOf(alcoholByVolume);

OWLLiteral rightAlcohol = new OWLLiteral(new RDFTypedLiteral("13.5", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
OWLLiteral wrongAlcohol = new OWLLiteral(new RDFTypedLiteral("135", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));

Console.WriteLine($"13.5 is in the range: {vallerosa.CheckIsLiteralOf(alcoholByVolume, rightAlcohol)}");
Console.WriteLine($"135 is in the range: {vallerosa.CheckIsLiteralOf(alcoholByVolume, wrongAlcohol)}");
Console.WriteLine($"135 is in the complement: {vallerosa.CheckIsLiteralOf(anythingElse, wrongAlcohol)}");
```

<div class="result" markdown="1">

```
13.5 is in the range: True
135 is in the range: False
135 is in the complement: True
```

</div>

## Datatype definitions

A restriction written in every axiom that needs it is a restriction copied by hand. `OWLDatatypeDefinition(datatype, range)` gives it a name: the datatype has exactly the values of the range. The Vallerosa ontology defines `vr:abv` and uses it as the range of `vr:alcohol`:

<div class="pair" markdown="1">

```manchester
Datatype: vr:abv
    EquivalentTo: xsd:decimal[>= "0"^^xsd:decimal, <= "20"^^xsd:decimal]

DataProperty: vr:alcohol
    Characteristics: Functional
    Range: vr:abv
```

```functional
DatatypeDefinition(
    vr:abv
    DatatypeRestriction( xsd:decimal xsd:minInclusive "0"^^xsd:decimal xsd:maxInclusive "20"^^xsd:decimal ) )
FunctionalDataProperty( vr:alcohol )
DataPropertyRange( vr:alcohol vr:abv )
```

```xml
<FunctionalDataProperty>
  <DataProperty IRI="https://vallerosa.example/vocab#alcohol" />
</FunctionalDataProperty>
<DataPropertyRange>
  <DataProperty IRI="https://vallerosa.example/vocab#alcohol" />
  <Datatype IRI="https://vallerosa.example/vocab#abv" />
</DataPropertyRange>
<DatatypeDefinition>
  <Datatype IRI="https://vallerosa.example/vocab#abv" />
  <DatatypeRestriction>
    <Datatype IRI="http://www.w3.org/2001/XMLSchema#decimal" />
    <FacetRestriction facet="http://www.w3.org/2001/XMLSchema#minInclusive">
      <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#decimal">0</Literal>
    </FacetRestriction>
    <FacetRestriction facet="http://www.w3.org/2001/XMLSchema#maxInclusive">
      <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#decimal">20</Literal>
    </FacetRestriction>
  </DatatypeRestriction>
</DatatypeDefinition>
```

```csharp
OWLDatatype abv = new RDFResource(vr + "abv").ToEntity<OWLDatatype>();

OWLDatatypeDefinition abvDefinition = new OWLDatatypeDefinition(abv, alcoholByVolume);

Console.WriteLine($"vr:abv is defined: {vallerosa.CheckHasDatatypeDefinition(abvDefinition)}");
Console.WriteLine($"13.5 is a vr:abv: {vallerosa.CheckIsLiteralOf(abv, rightAlcohol)}");
Console.WriteLine($"135 is a vr:abv: {vallerosa.CheckIsLiteralOf(abv, wrongAlcohol)}");
```

</div>

<div class="result" markdown="1">

```
vr:abv is defined: True
13.5 is a vr:abv: True
135 is a vr:abv: False
```

</div>

The named datatype answers like its definition. A definition can use other defined datatypes. OWL 2 DL forbids cycles among them; on a cyclic definition `CheckIsLiteralOf` answers `false` rather than loop.

2 things to know about datatypes outside the [OWL 2 datatype map](https://www.w3.org/TR/owl2-syntax/#Datatype_Maps). A datatype of your own, such as `vr:abv`, is fine as long as a definition says what it is. A datatype of XML Schema outside the map, such as `xsd:gYear` or `xsd:date`, is not allowed in OWL 2 DL, which is why the Vallerosa ontology counts its vintages as integers ([From RDF to OWL]({{ '/modeling/from-rdf/' | relative_url }})). The [OWL2 profiles]({{ '/profiling/profiles/' | relative_url }}) are stricter still: none of them admits a datatype restriction, so the definition of `vr:abv` and the range that uses it are what keeps the Vallerosa ontology out of OWL 2 RL.

## Keys

A key says that the individuals of a class with the same values for some properties are the same individual. `OWLHasKey(class, properties)` takes object properties or data properties; `DeclareHasKey` adds it to `KeyAxioms`; keys apply only to named individuals.

The cooperative registers its wineries with their VAT numbers. An import from the regional register brings Poggio Alto under another name, with the same number:

<div class="pair" markdown="1">

```manchester
Class: vr:Producer
    HasKey: vr:vatNumber
```

```functional
HasKey( vr:Producer ( ) ( vr:vatNumber ) )
```

```xml
<HasKey>
  <Class IRI="https://vallerosa.example/vocab#Producer" />
  <DataProperty IRI="https://vallerosa.example/vocab#vatNumber" />
</HasKey>
```

```csharp
OWLClass producer = new RDFResource(vr + "Producer").ToEntity<OWLClass>();
OWLDataProperty vatNumber = new RDFResource(vr + "vatNumber").ToEntity<OWLDataProperty>();
OWLNamedIndividual poggioAlto = new RDFResource(vrd + "poggio-alto").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual registered = new RDFResource(vrd + "IT01234560527").ToEntity<OWLNamedIndividual>();
OWLLiteral number = new OWLLiteral(new RDFTypedLiteral("IT01234560527", RDFModelEnums.RDFDatatypes.XSD_STRING));

vallerosa.DeclareEntity(vatNumber);
vallerosa.DeclareEntity(registered);
vallerosa.DeclareHasKey(new OWLHasKey(producer, new List<OWLDataProperty> { vatNumber }));
vallerosa.DeclareAssertionAxiom(new OWLDataPropertyAssertion(vatNumber, poggioAlto, number));
vallerosa.DeclareAssertionAxiom(new OWLClassAssertion(producer, registered));
vallerosa.DeclareAssertionAxiom(new OWLDataPropertyAssertion(vatNumber, registered, number));

await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa);
foreach (OWLIndividualExpression sameWinery in vallerosa.GetSameIndividuals(poggioAlto))
    Console.WriteLine($"Poggio Alto is also {sameWinery.GetIRI()}");
```

</div>

<div class="result" markdown="1">

```
Poggio Alto is also https://vallerosa.example/id/IT01234560527
```

</div>

The reasoner concludes that the 2 names are the same winery: from there every fact about one is a fact about the other ([ABox rules]({{ '/reasoning/abox-rules/' | relative_url }})). A functional property does the same from the other side: 2 values of `vr:producedBy` for one wine make 2 names of one winery.
