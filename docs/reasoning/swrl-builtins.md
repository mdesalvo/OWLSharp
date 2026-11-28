---
title: SWRL built-ins
permalink: /reasoning/swrl-builtins/
tagline: Compare, compute and transform values inside a rule
lede: A built-in is a condition on values, written in the antecedent of a rule. Some only compare; the others compute a value and, when their first argument is a free variable, bind it to the result, so that the consequent can use it.
---

> In the [Bind and expressions](https://mdesalvo.github.io/RDFSharp/query/expressions/) chapter of the RDFSharp manual, a `BIND` computed the price of each wine with VAT and its age at the moment of the query. A rule with a built-in computes them when the reasoner runs and keeps them in the ontology, where another rule can use them.
{: .story}

## How a built-in works

A built-in is an `SWRLBuiltIn` in the `BuiltIns` of an antecedent, made by one of its factory methods: `SWRLBuiltIn.Multiply(result, x, y)` is `swrlb:multiply`. The [SWRL submission](https://www.w3.org/submissions/SWRL/) defines the built-ins as predicates on their arguments, with the meaning of the [XPath functions](https://www.w3.org/TR/xpath-functions-31/) they are named after; OWLSharp follows it with 3 rules:

- a built-in that **computes** (the math, the string functions, `booleanNot`) compares its first argument with the value it computes from the others. When the first argument is a variable that nothing has bound yet, the built-in binds it to the computed value instead;
- a built-in that **tests** (comparisons, string tests, dates and durations) is true or false on its arguments;
- an argument that should already have a value and has none, a variable that no atom binds, makes the built-in false: the rule does not fire on that match.

The atoms bind their variables first, then the built-ins are evaluated in the order they are listed, so a built-in can use the value bound by the one before it.

| Family | Built-ins | Binds the first argument |
|---|---|---|
| comparison | `equal`, `notEqual`, `lessThan`, `lessThanOrEqual`, `greaterThan`, `greaterThanOrEqual` | no |
| math | `add`, `subtract`, `multiply`, `divide`, `integerDivide`, `mod`, `pow`, `unaryPlus`, `unaryMinus`, `abs`, `ceiling`, `floor`, `round`, `roundHalfToEven`, `sin`, `cos`, `tan` | yes |
| boolean | `booleanNot` | yes |
| string | `stringConcat`, `substring`, `stringLength`, `normalizeSpace`, `upperCase`, `lowerCase`, `replace`, `substringBefore`, `substringAfter` | yes |
| string test | `stringEqualIgnoreCase`, `contains`, `containsIgnoreCase`, `startsWith`, `endsWith`, `matches`, `langMatches` | no |
| date and time | `date`, `time`, `dateTime`, `dayTimeDuration`, `yearMonthDuration` | no |

All of them are in the `swrlb:` namespace of the submission, except `langMatches`, an OWLSharp extension with the meaning of the [SPARQL function](https://www.w3.org/TR/sparql11-query/#func-langMatches) of the same name: the language tag of the first argument matches the language range given by the second (`"en"` matches `en` and `en-US`, `"*"` any tag, `""` no tag). A few behaviours worth knowing, all as in XPath: `round` rounds halves upwards (2.5 gives 3, -2.5 gives -2) while `roundHalfToEven` rounds them to the even neighbour; `upperCase` and `lowerCase` do not depend on the culture of the machine; `substringBefore` and `substringAfter` give the empty string when the separator is missing; `normalizeSpace` trims the ends and collapses the inner whitespace.

## The price with VAT

Italian VAT on wine is 22%. A rule computes the price with VAT of every wine into a new data property:

<div class="pair" markdown="1">

```manchester
Rule:
    vr:Wine(?w), vr:price(?w, ?p),
    swrlb:multiply(?t, ?p, "1.22"^^xsd:decimal)
    -> vr:priceWithVAT(?w, ?t)
```

```functional
DLSafeRule(
    Body(
        ClassAtom( vr:Wine Variable( <urn:swrl:var#w> ) )
        DataPropertyAtom( vr:price Variable( <urn:swrl:var#w> ) Variable( <urn:swrl:var#p> ) )
        BuiltInAtom(
            swrlb:multiply
            Variable( <urn:swrl:var#t> )
            Variable( <urn:swrl:var#p> )
            "1.22"^^xsd:decimal ) )
    Head( DataPropertyAtom( vr:priceWithVAT Variable( <urn:swrl:var#w> ) Variable( <urn:swrl:var#t> ) ) ) )
```

```xml
<DLSafeRule>
  <Body>
    <ClassAtom>
      <Class IRI="https://vallerosa.example/vocab#Wine" />
      <Variable IRI="urn:swrl:var#w" />
    </ClassAtom>
    <DataPropertyAtom>
      <DataProperty IRI="https://vallerosa.example/vocab#price" />
      <Variable IRI="urn:swrl:var#w" />
      <Variable IRI="urn:swrl:var#p" />
    </DataPropertyAtom>
    <BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#multiply">
      <Variable IRI="urn:swrl:var#t" />
      <Variable IRI="urn:swrl:var#p" />
      <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#decimal">1.22</Literal>
    </BuiltInAtom>
  </Body>
  <Head>
    <DataPropertyAtom>
      <DataProperty IRI="https://vallerosa.example/vocab#priceWithVAT" />
      <Variable IRI="urn:swrl:var#w" />
      <Variable IRI="urn:swrl:var#t" />
    </DataPropertyAtom>
  </Head>
</DLSafeRule>
```

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;
using RDFSharp.Query;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");
string Short(RDFResource iri) => iri.ToString().Replace(vr.ToString(), "vr:").Replace(vrd.ToString(), "vrd:");
OWLLiteral Decimal(string value) => new OWLLiteral(new RDFTypedLiteral(value, RDFModelEnums.RDFDatatypes.XSD_DECIMAL));

OWLClass wine = new RDFResource(vr + "Wine").ToEntity<OWLClass>();
OWLDataProperty price = new RDFResource(vr + "price").ToEntity<OWLDataProperty>();
OWLDataProperty priceWithVAT = new RDFResource(vr + "priceWithVAT").ToEntity<OWLDataProperty>();
SWRLVariableArgument w = new SWRLVariableArgument(new RDFVariable("?w"));
SWRLVariableArgument p = new SWRLVariableArgument(new RDFVariable("?p"));
SWRLVariableArgument t = new SWRLVariableArgument(new RDFVariable("?t"));

vallerosa.DeclareEntity(priceWithVAT);
vallerosa.DeclareRule(new SWRLRule(
    new RDFPlainLiteral("VAT"), new RDFPlainLiteral("The price with Italian VAT"),
    new SWRLAntecedent {
        Atoms = { new SWRLClassAtom(wine, w), new SWRLDataPropertyAtom(price, w, p) },
        BuiltIns = { SWRLBuiltIn.Multiply(t, p, new SWRLLiteralArgument(Decimal("1.22").GetLiteral())) } },
    new SWRLConsequent { Atoms = { new SWRLDataPropertyAtom(priceWithVAT, w, t) } }));
```

</div>

`?t` appears in no atom of the antecedent, so `swrlb:multiply` binds it to the product of `?p` and 1.22; the consequent writes it down. The rule needs the members of `vr:Wine`, which the catalog states through the subclasses, so the reasoner is the default one:

```csharp
OWLReasonerReport report = await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa);
foreach (OWLInference inference in report.Inferences.Where(inference => inference.RuleName == "VAT")
                                                    .OrderBy(inference => ((OWLDataPropertyAssertion)inference.Axiom).IndividualExpression.GetIRI().ToString()))
{
    OWLDataPropertyAssertion assertion = (OWLDataPropertyAssertion)inference.Axiom;
    Console.WriteLine($"{Short(assertion.IndividualExpression.GetIRI())} {assertion.Literal.GetLiteral()}");
}
```

<div class="result" markdown="1">

```
vrd:bianco-2023 13.42^^http://www.w3.org/2001/XMLSchema#decimal
vrd:riserva-2019 39.04^^http://www.w3.org/2001/XMLSchema#decimal
vrd:rosato-2024 12.2^^http://www.w3.org/2001/XMLSchema#decimal
vrd:rosso-2021 17.69^^http://www.w3.org/2001/XMLSchema#decimal
vrd:vermentino-2023 15.86^^http://www.w3.org/2001/XMLSchema#decimal
vrd:vinsanto-2015 46.36^^http://www.w3.org/2001/XMLSchema#decimal
```

</div>

The Vallerosa Red costs 14.50 euros, 17.69 with VAT. The Rosé shows 12.2: a decimal keeps no trailing zero.

## A rule on a computed value

A wine above 40 euros with VAT is a premium wine. The rule reads the value that the first rule computes: when both run in the same reasoning, it fires in the iteration after the one that computed the value. Here the values are already in the ontology from the run above:

<div class="pair" markdown="1">

```manchester
Rule:
    vr:Wine(?w), vr:priceWithVAT(?w, ?t),
    swrlb:greaterThan(?t, "40"^^xsd:decimal)
    -> vr:PremiumWine(?w)
```

```functional
DLSafeRule(
    Body(
        ClassAtom( vr:Wine Variable( <urn:swrl:var#w> ) )
        DataPropertyAtom( vr:priceWithVAT Variable( <urn:swrl:var#w> ) Variable( <urn:swrl:var#t> ) )
        BuiltInAtom( swrlb:greaterThan Variable( <urn:swrl:var#t> ) "40"^^xsd:decimal ) )
    Head( ClassAtom( vr:PremiumWine Variable( <urn:swrl:var#w> ) ) ) )
```

```xml
<DLSafeRule>
  <Body>
    <ClassAtom>
      <Class IRI="https://vallerosa.example/vocab#Wine" />
      <Variable IRI="urn:swrl:var#w" />
    </ClassAtom>
    <DataPropertyAtom>
      <DataProperty IRI="https://vallerosa.example/vocab#priceWithVAT" />
      <Variable IRI="urn:swrl:var#w" />
      <Variable IRI="urn:swrl:var#t" />
    </DataPropertyAtom>
    <BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#greaterThan">
      <Variable IRI="urn:swrl:var#t" />
      <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#decimal">40</Literal>
    </BuiltInAtom>
  </Body>
  <Head>
    <ClassAtom>
      <Class IRI="https://vallerosa.example/vocab#PremiumWine" />
      <Variable IRI="urn:swrl:var#w" />
    </ClassAtom>
  </Head>
</DLSafeRule>
```

```csharp
OWLClass premiumWine = new RDFResource(vr + "PremiumWine").ToEntity<OWLClass>();
vallerosa.DeclareEntity(premiumWine);
vallerosa.DeclareRule(new SWRLRule(
    new RDFPlainLiteral("Premium"), new RDFPlainLiteral("Above 40 euros with VAT"),
    new SWRLAntecedent {
        Atoms = { new SWRLClassAtom(wine, w), new SWRLDataPropertyAtom(priceWithVAT, w, t) },
        BuiltIns = { SWRLBuiltIn.GreaterThan(t, new SWRLLiteralArgument(Decimal("40").GetLiteral())) } },
    new SWRLConsequent { Atoms = { new SWRLClassAtom(premiumWine, w) } }));

OWLReasonerReport premium = await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa);
Console.WriteLine(string.Join(" ", premium.Inferences.Where(inference => inference.RuleName == "Premium")
                                                     .Select(inference => Short(((OWLClassAssertion)inference.Axiom).IndividualExpression.GetIRI()))));
```

</div>

<div class="result" markdown="1">

```
vrd:vinsanto-2015
```

</div>

Here `?t` is bound by the atom `vr:priceWithVAT(?w, ?t)`, so `swrlb:greaterThan` only tests it. Written in one rule with the multiplication, the same condition would read `swrlb:multiply(?t, ?p, 1.22), swrlb:greaterThan(?t, 40)`: the built-ins run in order, so the second one sees the value bound by the first.

## The age of a wine

The vintages are integers ([From RDF to OWL]({{ '/modeling/from-rdf/' | relative_url }})), so an age is a subtraction. In 2026:

<div class="pair" markdown="1">

```manchester
Rule:
    vr:Wine(?w), vr:vintage(?w, ?y),
    swrlb:subtract(?age, "2026"^^xsd:integer, ?y)
    -> vr:age(?w, ?age)
```

```functional
DLSafeRule(
    Body(
        ClassAtom( vr:Wine Variable( <urn:swrl:var#w> ) )
        DataPropertyAtom( vr:vintage Variable( <urn:swrl:var#w> ) Variable( <urn:swrl:var#y> ) )
        BuiltInAtom(
            swrlb:subtract
            Variable( <urn:swrl:var#age> )
            "2026"^^xsd:integer
            Variable( <urn:swrl:var#y> ) ) )
    Head( DataPropertyAtom( vr:age Variable( <urn:swrl:var#w> ) Variable( <urn:swrl:var#age> ) ) ) )
```

```xml
<DLSafeRule>
  <Body>
    <ClassAtom>
      <Class IRI="https://vallerosa.example/vocab#Wine" />
      <Variable IRI="urn:swrl:var#w" />
    </ClassAtom>
    <DataPropertyAtom>
      <DataProperty IRI="https://vallerosa.example/vocab#vintage" />
      <Variable IRI="urn:swrl:var#w" />
      <Variable IRI="urn:swrl:var#y" />
    </DataPropertyAtom>
    <BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#subtract">
      <Variable IRI="urn:swrl:var#age" />
      <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#integer">2026</Literal>
      <Variable IRI="urn:swrl:var#y" />
    </BuiltInAtom>
  </Body>
  <Head>
    <DataPropertyAtom>
      <DataProperty IRI="https://vallerosa.example/vocab#age" />
      <Variable IRI="urn:swrl:var#w" />
      <Variable IRI="urn:swrl:var#age" />
    </DataPropertyAtom>
  </Head>
</DLSafeRule>
```

```csharp
OWLDataProperty vintage = new RDFResource(vr + "vintage").ToEntity<OWLDataProperty>();
OWLDataProperty age = new RDFResource(vr + "age").ToEntity<OWLDataProperty>();
SWRLVariableArgument y = new SWRLVariableArgument(new RDFVariable("?y"));
SWRLVariableArgument years = new SWRLVariableArgument(new RDFVariable("?age"));

vallerosa.DeclareEntity(age);
vallerosa.DeclareRule(new SWRLRule(
    new RDFPlainLiteral("Age"), new RDFPlainLiteral("Years since the vintage, in 2026"),
    new SWRLAntecedent {
        Atoms = { new SWRLClassAtom(wine, w), new SWRLDataPropertyAtom(vintage, w, y) },
        BuiltIns = { SWRLBuiltIn.Subtract(years, new SWRLLiteralArgument(new RDFTypedLiteral("2026", RDFModelEnums.RDFDatatypes.XSD_INTEGER)), y) } },
    new SWRLConsequent { Atoms = { new SWRLDataPropertyAtom(age, w, years) } }));

OWLReasonerReport ages = await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa);
foreach (OWLInference inference in ages.Inferences.Where(inference => inference.RuleName == "Age")
                                                  .OrderBy(inference => ((OWLDataPropertyAssertion)inference.Axiom).IndividualExpression.GetIRI().ToString()))
{
    OWLDataPropertyAssertion assertion = (OWLDataPropertyAssertion)inference.Axiom;
    Console.WriteLine($"{Short(assertion.IndividualExpression.GetIRI())} {assertion.Literal.GetLiteral()}");
}
```

</div>

<div class="result" markdown="1">

```
vrd:bianco-2023 3^^http://www.w3.org/2001/XMLSchema#integer
vrd:riserva-2019 7^^http://www.w3.org/2001/XMLSchema#integer
vrd:rosato-2024 2^^http://www.w3.org/2001/XMLSchema#integer
vrd:rosso-2021 5^^http://www.w3.org/2001/XMLSchema#integer
vrd:vermentino-2023 3^^http://www.w3.org/2001/XMLSchema#integer
vrd:vinsanto-2015 11^^http://www.w3.org/2001/XMLSchema#integer
```

</div>

The year is a literal of the rule: next year the cooperative changes one value.
