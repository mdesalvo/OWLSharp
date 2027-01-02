---
title: From RDF to OWL
permalink: /modeling/from-rdf/
tagline: Lift a vocabulary into an ontology and know what stays behind
lede: FromRDFGraphAsync reads an RDF graph as an OWL2 ontology, following the mapping that the W3C defines between the 2. An RDF Schema vocabulary goes through it once 3 things are in place; the rest of this chapter is about those 3 things.
---

> The last page of the RDFSharp manual promises that this one "starts from the same Vallerosa files and grows the vocabulary into an ontology". The cooperative hands its Turtle vocabulary and catalog to OWLSharp as they are and asks to read them as an ontology.
{: .story}

## Read a graph as an ontology

`OWLOntology.FromRDFGraphAsync(graph)` takes an `RDFGraph` of RDFSharp and returns an `OWLOntology`. It reads the graph as the [OWL 2 Mapping to RDF Graphs](https://www.w3.org/TR/owl2-mapping-to-rdf/) prescribes: `rdf:type owl:Class` becomes a class declaration, `rdfs:subClassOf` a `SubClassOf` axiom, `rdf:type` on an individual a `ClassAssertion` and so on. The way back is `ToRDFGraphAsync`.

The 2 files of the RDFSharp manual go into one graph, the way that manual merges them:

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using RDFSharp.Model;

RDFGraph vocabulary = await RDFGraph.FromFileAsync(RDFModelEnums.RDFFormats.Turtle, "vallerosa-vocab.ttl");
RDFGraph catalog = await RDFGraph.FromFileAsync(RDFModelEnums.RDFFormats.Turtle, "vallerosa-catalog.ttl");
RDFGraph graph = await vocabulary.UnionWithAsync(catalog);

try
{
    await OWLOntology.FromRDFGraphAsync(graph);
}
catch (OWLException exception)
{
    Console.WriteLine(exception.Message);
}
```

<div class="result" markdown="1">

```
Cannot find an owl:Ontology definition in the given graph. Please ensure that it correctly encodes an OWL ontology.
```

</div>

## 1. The header

An RDF graph is just triples; an ontology is a document with a name. The mapping looks for the node typed `owl:Ontology` and reads the ontology from there, so a graph without one is refused. One triple gives it a name:

```csharp
RDFResource ontologyIRI = new RDFResource("https://vallerosa.example/ontology");
graph.AddTriple(new RDFTriple(ontologyIRI, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY));

List<string> warnings = new List<string>();
OWLEvents.OnWarning += warnings.Add;
OWLOntology firstTry = await OWLOntology.FromRDFGraphAsync(graph);
OWLEvents.OnWarning -= warnings.Add;

Console.WriteLine($"declarations: {firstTry.DeclarationAxioms.Count}");
Console.WriteLine($"class axioms: {firstTry.ClassAxioms.Count}");
Console.WriteLine($"object property axioms: {firstTry.ObjectPropertyAxioms.Count}");
Console.WriteLine($"data property axioms: {firstTry.DataPropertyAxioms.Count}");
Console.WriteLine($"class assertions: {firstTry.GetAssertionAxiomsOfType<OWLClassAssertion>().Count}");
Console.WriteLine($"object property assertions: {firstTry.GetAssertionAxiomsOfType<OWLObjectPropertyAssertion>().Count}");
Console.WriteLine($"data property assertions: {firstTry.GetAssertionAxiomsOfType<OWLDataPropertyAssertion>().Count}");
Console.WriteLine($"annotation assertions: {firstTry.AnnotationAxioms.Count}");
Console.WriteLine($"warnings: {warnings.Count}");
```

<div class="result" markdown="1">

```
declarations: 35
class axioms: 4
object property axioms: 0
data property axioms: 0
class assertions: 21
object property assertions: 0
data property assertions: 0
annotation assertions: 94
warnings: 19
```

</div>

The classes are there: `rdfs:Class` counts as a class declaration and `rdfs:subClassOf` gives the 4 subclass axioms of the colours. The individuals are there too, declared because they are members of a class, with their labels. The properties are not.

## 2. What a property links

RDF Schema types every property with `rdf:Property` and says nothing more. OWL2 needs to know whether a property links an individual to another individual (an **object property**, `owl:ObjectProperty`) or to a value (a **data property**, `owl:DatatypeProperty`): the mapping has no rule for a bare `rdf:Property`, so the importer leaves those properties out, together with their domains, ranges and every assertion that uses them. It says so on `OWLEvents.OnWarning`, once for each property it drops: those are the warnings of the first try. Each one names the property and how to keep it: "type it as owl:ObjectProperty, owl:DatatypeProperty or owl:AnnotationProperty". The event is static, so the example removes its handler as soon as the import is over.

The vocabulary itself knows the answer: a range that is a class means an object property, a range that is an XML Schema type means a data property. The cooperative types the properties it wants in the ontology:

```csharp
RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");

foreach (string name in new[] { "memberOf", "locatedIn", "partOf", "producedBy", "produces", "grape", "pairsWith" })
{
    RDFResource objectProperty = new RDFResource(vr + name);
    graph.AddTriple(new RDFTriple(objectProperty, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.OBJECT_PROPERTY));
}
foreach (string name in new[] { "vintage", "alcohol", "price", "organic" })
{
    RDFResource dataProperty = new RDFResource(vr + name);
    graph.AddTriple(new RDFTriple(dataProperty, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.DATATYPE_PROPERTY));
}

OWLOntology ontology = await OWLOntology.FromRDFGraphAsync(graph);
Console.WriteLine($"declarations: {ontology.DeclarationAxioms.Count}");
Console.WriteLine($"class axioms: {ontology.ClassAxioms.Count}");
Console.WriteLine($"object property axioms: {ontology.ObjectPropertyAxioms.Count}");
Console.WriteLine($"data property axioms: {ontology.DataPropertyAxioms.Count}");
Console.WriteLine($"class assertions: {ontology.GetAssertionAxiomsOfType<OWLClassAssertion>().Count}");
Console.WriteLine($"object property assertions: {ontology.GetAssertionAxiomsOfType<OWLObjectPropertyAssertion>().Count}");
Console.WriteLine($"data property assertions: {ontology.GetAssertionAxiomsOfType<OWLDataPropertyAssertion>().Count}");
Console.WriteLine($"same individuals: {ontology.GetAssertionAxiomsOfType<OWLSameIndividual>().Count}");
```

<div class="result" markdown="1">

```
declarations: 46
class axioms: 4
object property axioms: 14
data property axioms: 7
class assertions: 21
object property assertions: 26
data property assertions: 24
same individuals: 5
```

</div>

7 object properties, 4 data properties, their domains and ranges, all the facts of the catalog and the 5 `owl:sameAs` links of the grapes to DBpedia.

The other properties of the vocabulary stay untyped on purpose. `vr:blend` holds an `rdf:List`, `vr:awards` an `rdf:Bag` and `vr:claims` reified statements: RDF structures that OWL2 does not model, so they stay in the RDF graph. `vr:score`, `vr:soldTo`, `vr:soldWine`, `vr:bottles` and `vr:date` belong to the scores of the guides and to the sales, which live in the stores of the RDFSharp manual.

## 3. Datatypes that OWL2 knows

Every data property of the vocabulary has a range. 3 of them come through, one does not:

```csharp
foreach (OWLDataPropertyRange range in ontology.GetDataPropertyAxiomsOfType<OWLDataPropertyRange>())
    Console.WriteLine($"{range.DataProperty.GetIRI()} -> {range.DataRangeExpression.GetIRI()}");
```

<div class="result" markdown="1">

```
https://vallerosa.example/vocab#alcohol -> http://www.w3.org/2001/XMLSchema#decimal
https://vallerosa.example/vocab#price -> http://www.w3.org/2001/XMLSchema#decimal
https://vallerosa.example/vocab#organic -> http://www.w3.org/2001/XMLSchema#boolean
```

</div>

OWL2 works with a fixed list of datatypes, the [OWL 2 datatype map](https://www.w3.org/TR/owl2-syntax/#Datatype_Maps): numbers, strings, booleans, binary data, IRIs and date-times, 34 in all with `rdfs:Literal`. Every ontology knows them without declaring them, so `xsd:decimal` and `xsd:boolean` are read as ranges. `xsd:gYear`, the bare year of `vr:vintage`, is not in the list: an OWL 2 DL ontology [cannot use it](https://www.w3.org/TR/owl2-syntax/#Datatypes) at all, since `xsd:` belongs to the reserved vocabulary. Its range is dropped and the vintages of the catalog keep a datatype that OWL2 reasoners refuse.

The Vallerosa ontology counts its vintages as integers instead. The assertions are rewritten and the range is stated again:

```csharp
OWLDataProperty vintage = new RDFResource(vr + "vintage").ToEntity<OWLDataProperty>();
OWLDatatype xsdInteger = RDFVocabulary.XSD.INTEGER.ToEntity<OWLDatatype>();

OWLDataPropertyView vintageView = new OWLDataPropertyView(vintage, ontology);
foreach (OWLDataPropertyAssertion yearAssertion in await vintageView.DataAssertionsAsync())
{
    // "2021Z" is the year 2021 in UTC
    string year = yearAssertion.Literal.Value.TrimEnd('Z');
    OWLLiteral integerYear = new OWLLiteral(new RDFTypedLiteral(year, RDFModelEnums.RDFDatatypes.XSD_INTEGER));
    OWLNamedIndividual wine = (OWLNamedIndividual)yearAssertion.IndividualExpression;

    ontology.AssertionAxioms.Remove(yearAssertion);
    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(vintage, wine, integerYear));
}
ontology.DeclareDataPropertyAxiom(new OWLDataPropertyRange(vintage, xsdInteger));

foreach (OWLDataPropertyAssertion vintageAssertion in await vintageView.DataAssertionsAsync())
    Console.WriteLine(vintageAssertion.Literal.GetLiteral());
```

<div class="result" markdown="1">

```
2021^^http://www.w3.org/2001/XMLSchema#integer
2019^^http://www.w3.org/2001/XMLSchema#integer
2023^^http://www.w3.org/2001/XMLSchema#integer
2015^^http://www.w3.org/2001/XMLSchema#integer
2023^^http://www.w3.org/2001/XMLSchema#integer
2024^^http://www.w3.org/2001/XMLSchema#integer
```

</div>

The `TrimEnd('Z')` is there because RDFSharp writes every date and time in UTC: the `"2021"^^xsd:gYear` of the catalog reaches the ontology as `2021Z`.

## How the pieces map

| In the RDF graph | In the ontology |
|---|---|
| `x rdf:type owl:Ontology` | the ontology header, required |
| `C rdf:type rdfs:Class` or `owl:Class` | `Declaration(Class(C))` |
| `p rdf:type owl:ObjectProperty`, `owl:DatatypeProperty`, `owl:AnnotationProperty` | the declaration of the property |
| `p rdf:type rdf:Property` and nothing more | nothing: the property and its uses are left out, with a warning |
| `C1 rdfs:subClassOf C2` | `SubClassOf(C1 C2)` |
| `p rdfs:domain C`, `p rdfs:range R` | `ObjectPropertyDomain`, `DataPropertyRange` and the like, by the kind of `p` |
| a range in the OWL 2 datatype map (`xsd:decimal`, `xsd:boolean`, ...) | a data range, with no declaration needed |
| a range outside the map (`xsd:gYear`, `xsd:date`, ...) | a data range only if the graph types it `rdfs:Datatype` |
| `i rdf:type C`, with `C` a class | `ClassAssertion(C i)` and, for an IRI, `Declaration(NamedIndividual(i))` |
| `i p j`, `i p "v"` | `ObjectPropertyAssertion`, `DataPropertyAssertion`, by the kind of `p` |
| `i owl:sameAs j` | `SameIndividual(i j)`, even when `j` has no type (a DBpedia resource) |
| `x rdfs:label "..."` and the other built-in annotation properties | `AnnotationAssertion`, on any IRI and on the anonymous individuals of the assertions |
| `rdf:List`, `rdf:Bag`, reified statements | nothing: RDF structures with no OWL2 counterpart |

## Back to RDF

`ToRDFGraphAsync()` gives the ontology back as an RDFSharp graph, in the same mapping, ready for the writers, the stores and the SPARQL engine of RDFSharp. The triples it produces are the OWL2 ones: the properties now carry their `owl:` types.

```csharp
RDFGraph lifted = await ontology.ToRDFGraphAsync();
RDFResource partOf = new RDFResource(vr + "partOf");
RDFTriple typedByOwl = new RDFTriple(partOf, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.OBJECT_PROPERTY);
RDFTriple typedByRdf = new RDFTriple(partOf, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.PROPERTY);

Console.WriteLine($"vr:partOf is an owl:ObjectProperty: {lifted.ContainsTriple(typedByOwl)}");
Console.WriteLine($"vr:partOf is an rdf:Property: {lifted.ContainsTriple(typedByRdf)}");
```

<div class="result" markdown="1">

```
vr:partOf is an owl:ObjectProperty: True
vr:partOf is an rdf:Property: False
```

</div>

What the lift gives is an ontology with the knowledge of the RDFSharp vocabulary and nothing more. The file [vallerosa.owx]({{ '/assets/data/vallerosa.owx' | relative_url }}) is this ontology plus what OWL2 can say and RDF Schema cannot; the next chapters add those pieces one by one.
