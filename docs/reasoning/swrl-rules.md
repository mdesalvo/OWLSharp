---
title: SWRL rules
permalink: /reasoning/swrl-rules/
tagline: If-then rules over classes and properties, for what OWL2 cannot say
lede: A SWRL rule says that whenever some facts hold, other facts hold too. It lives in the ontology next to the axioms; the reasoner applies it together with the ABox rules.
---

> In the [Insert and delete](https://mdesalvo.github.io/RDFSharp/query/insert-delete/) chapter of the RDFSharp manual, Poggio Alto wanted every one of its wines to pair with grilled steak: an `INSERT … WHERE` added the pairing to the wines it found. The update ran once: a wine added afterwards gets no pairing unless someone runs it again. A rule does not run once, it stays.
{: .story}

## Anatomy of a rule

A rule has an **antecedent** (the facts it looks for) and a **consequent** (the facts it adds for every match). Both are made of atoms, whose arguments are variables, individuals or literals:

| Type | Holds |
|---|---|
| `SWRLRule(name, description, antecedent, consequent)` | the rule; `name` and `description` become its `rdfs:label` and `rdfs:comment` |
| `SWRLAntecedent` | `Atoms` for the facts to match and `BuiltIns` for the conditions on their values ([SWRL built-ins]({{ '/reasoning/swrl-builtins/' | relative_url }})) |
| `SWRLConsequent` | `Atoms`, the facts to add |
| `SWRLVariableArgument(variable)` | a variable such as `?wine`, the same individual or value wherever it appears in the rule |
| `SWRLIndividualArgument(iri)`, `SWRLLiteralArgument(literal)` | a fixed individual, a fixed value |

| Atom | Matches or adds |
|---|---|
| `SWRLClassAtom(class, x)` | `x` is a member of the class expression |
| `SWRLObjectPropertyAtom(property, x, y)` | `x` is linked to the individual `y` |
| `SWRLDataPropertyAtom(property, x, v)` | `x` has the value `v` |
| `SWRLDataRangeAtom(range, v)` | the value `v` is in the data range |
| `SWRLSameIndividualAtom(x, y)`, `SWRLDifferentIndividualsAtom(x, y)` | `x` and `y` are the same individual, are different ones |
| `SWRLAnnotationPropertyAtom(property, x, v)` | `x` has the annotation `v` |

`DeclareRule` adds the rule to the `Rules` of the ontology. Every reasoner runs the rules of the ontology in its ABox phase (also a reasoner with no rule of its own) and names each inference after the label of the rule that made it. The variables match the individuals and the values that the facts of the ontology name, the asserted ones and those deduced by earlier iterations.

## Grilled steak, for good

The pairing of Poggio Alto as a rule: every wine produced by Poggio Alto pairs with grilled steak.

<div class="pair" markdown="1">

```manchester
Rule:
    vr:producedBy(?wine, vrd:poggio-alto)
    -> vr:pairsWith(?wine, vrd:grilled-steak)
```

```functional
DLSafeRule(
    Body( ObjectPropertyAtom( vr:producedBy Variable( <urn:swrl:var#wine> ) vrd:poggio-alto ) )
    Head( ObjectPropertyAtom( vr:pairsWith Variable( <urn:swrl:var#wine> ) vrd:grilled-steak ) ) )
```

```xml
<DLSafeRule>
  <Body>
    <ObjectPropertyAtom>
      <ObjectProperty IRI="https://vallerosa.example/vocab#producedBy" />
      <Variable IRI="urn:swrl:var#wine" />
      <NamedIndividual IRI="https://vallerosa.example/id/poggio-alto" />
    </ObjectPropertyAtom>
  </Body>
  <Head>
    <ObjectPropertyAtom>
      <ObjectProperty IRI="https://vallerosa.example/vocab#pairsWith" />
      <Variable IRI="urn:swrl:var#wine" />
      <NamedIndividual IRI="https://vallerosa.example/id/grilled-steak" />
    </ObjectPropertyAtom>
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

OWLObjectProperty producedBy = new RDFResource(vr + "producedBy").ToEntity<OWLObjectProperty>();
OWLObjectProperty pairsWith = new RDFResource(vr + "pairsWith").ToEntity<OWLObjectProperty>();
OWLNamedIndividual grilledSteak = new RDFResource(vrd + "grilled-steak").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual poggioAlto = new RDFResource(vrd + "poggio-alto").ToEntity<OWLNamedIndividual>();
SWRLVariableArgument wineVariable = new SWRLVariableArgument(new RDFVariable("?wine"));
SWRLIndividualArgument poggioAltoArgument = new SWRLIndividualArgument(poggioAlto.GetIRI());
SWRLIndividualArgument steakArgument = new SWRLIndividualArgument(grilledSteak.GetIRI());

vallerosa.DeclareEntity(grilledSteak);
vallerosa.DeclareRule(new SWRLRule(
    new RDFPlainLiteral("Steak"),
    new RDFPlainLiteral("Every wine of Poggio Alto pairs with grilled steak"),
    new SWRLAntecedent { Atoms = { new SWRLObjectPropertyAtom(producedBy, wineVariable, poggioAltoArgument) } },
    new SWRLConsequent { Atoms = { new SWRLObjectPropertyAtom(pairsWith, wineVariable, steakArgument) } }));
```

</div>

The Rosso of 2022 arrives after the rule, as it did after the update in the RDFSharp manual. A reasoner with no rule of its own runs the rule of the ontology:

```csharp
OWLNamedIndividual rosso2022 = new RDFResource(vrd + "rosso-2022").ToEntity<OWLNamedIndividual>();
vallerosa.DeclareEntity(rosso2022);
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(producedBy, rosso2022, poggioAlto));

OWLReasonerReport report = await new OWLReasoner().ApplyToOntologyAsync(vallerosa);
foreach (OWLInference inference in report.Inferences)
    if (inference.Axiom is OWLObjectPropertyAssertion pairing)
        Console.WriteLine($"{pairing.SourceIndividualExpression.GetIRI()} by {inference.RuleName}");
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/rosso-2021 by Steak
https://vallerosa.example/id/riserva-2019 by Steak
https://vallerosa.example/id/rosso-2022 by Steak
```

</div>

The new vintage pairs with grilled steak because it is a wine of Poggio Alto, today and whenever the reasoner runs again. This rule OWL2 could also say, as a general class inclusion from `vr:producedBy value vrd:poggio-alto` to `vr:pairsWith value vrd:grilled-steak` ([Class axioms]({{ '/modeling/class-axioms/' | relative_url }})). The next one it cannot.

## What OWL2 cannot say

A **vertical** is a tasting of several vintages of one wine: same winery, same grape, different years. The class and property axioms of OWL2 describe one individual at a time and the individuals it links to, along a tree; they cannot ask that 2 wines share a producer and a grape at once, nor compare the years of 2 wines. A rule can, because its variables tie the atoms together:

<div class="pair" markdown="1">

```manchester
Rule:
    vr:producedBy(?wine, ?winery), vr:producedBy(?otherWine, ?winery),
    vr:grape(?wine, ?grape), vr:grape(?otherWine, ?grape),
    vr:vintage(?wine, ?year), vr:vintage(?otherWine, ?otherYear),
    swrlb:notEqual(?year, ?otherYear)
    -> vr:verticalWith(?wine, ?otherWine)
```

```functional
DLSafeRule(
    Body(
        ObjectPropertyAtom( vr:producedBy Variable( <urn:swrl:var#wine> ) Variable( <urn:swrl:var#winery> ) )
        ObjectPropertyAtom( vr:producedBy Variable( <urn:swrl:var#otherWine> ) Variable( <urn:swrl:var#winery> ) )
        ObjectPropertyAtom( vr:grape Variable( <urn:swrl:var#wine> ) Variable( <urn:swrl:var#grape> ) )
        ObjectPropertyAtom( vr:grape Variable( <urn:swrl:var#otherWine> ) Variable( <urn:swrl:var#grape> ) )
        DataPropertyAtom( vr:vintage Variable( <urn:swrl:var#wine> ) Variable( <urn:swrl:var#year> ) )
        DataPropertyAtom( vr:vintage Variable( <urn:swrl:var#otherWine> ) Variable( <urn:swrl:var#otherYear> ) )
        BuiltInAtom( swrlb:notEqual Variable( <urn:swrl:var#year> ) Variable( <urn:swrl:var#otherYear> ) ) )
    Head( ObjectPropertyAtom( vr:verticalWith Variable( <urn:swrl:var#wine> ) Variable( <urn:swrl:var#otherWine> ) ) ) )
```

```xml
<DLSafeRule>
  <Body>
    <ObjectPropertyAtom>
      <ObjectProperty IRI="https://vallerosa.example/vocab#producedBy" />
      <Variable IRI="urn:swrl:var#wine" />
      <Variable IRI="urn:swrl:var#winery" />
    </ObjectPropertyAtom>
    <ObjectPropertyAtom>
      <ObjectProperty IRI="https://vallerosa.example/vocab#producedBy" />
      <Variable IRI="urn:swrl:var#otherWine" />
      <Variable IRI="urn:swrl:var#winery" />
    </ObjectPropertyAtom>
    <ObjectPropertyAtom>
      <ObjectProperty IRI="https://vallerosa.example/vocab#grape" />
      <Variable IRI="urn:swrl:var#wine" />
      <Variable IRI="urn:swrl:var#grape" />
    </ObjectPropertyAtom>
    <ObjectPropertyAtom>
      <ObjectProperty IRI="https://vallerosa.example/vocab#grape" />
      <Variable IRI="urn:swrl:var#otherWine" />
      <Variable IRI="urn:swrl:var#grape" />
    </ObjectPropertyAtom>
    <DataPropertyAtom>
      <DataProperty IRI="https://vallerosa.example/vocab#vintage" />
      <Variable IRI="urn:swrl:var#wine" />
      <Variable IRI="urn:swrl:var#year" />
    </DataPropertyAtom>
    <DataPropertyAtom>
      <DataProperty IRI="https://vallerosa.example/vocab#vintage" />
      <Variable IRI="urn:swrl:var#otherWine" />
      <Variable IRI="urn:swrl:var#otherYear" />
    </DataPropertyAtom>
    <BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#notEqual">
      <Variable IRI="urn:swrl:var#year" />
      <Variable IRI="urn:swrl:var#otherYear" />
    </BuiltInAtom>
  </Body>
  <Head>
    <ObjectPropertyAtom>
      <ObjectProperty IRI="https://vallerosa.example/vocab#verticalWith" />
      <Variable IRI="urn:swrl:var#wine" />
      <Variable IRI="urn:swrl:var#otherWine" />
    </ObjectPropertyAtom>
  </Head>
</DLSafeRule>
```

```csharp
OWLObjectProperty grape = new RDFResource(vr + "grape").ToEntity<OWLObjectProperty>();
OWLObjectProperty verticalWith = new RDFResource(vr + "verticalWith").ToEntity<OWLObjectProperty>();
OWLDataProperty vintage = new RDFResource(vr + "vintage").ToEntity<OWLDataProperty>();
SWRLVariableArgument otherWineVariable = new SWRLVariableArgument(new RDFVariable("?otherWine"));
SWRLVariableArgument wineryVariable = new SWRLVariableArgument(new RDFVariable("?winery"));
SWRLVariableArgument grapeVariable = new SWRLVariableArgument(new RDFVariable("?grape"));
SWRLVariableArgument yearVariable = new SWRLVariableArgument(new RDFVariable("?year"));
SWRLVariableArgument otherYearVariable = new SWRLVariableArgument(new RDFVariable("?otherYear"));

SWRLAntecedent sameWineInOtherYear = new SWRLAntecedent
{
    Atoms =
    {
        new SWRLObjectPropertyAtom(producedBy, wineVariable, wineryVariable),
        new SWRLObjectPropertyAtom(producedBy, otherWineVariable, wineryVariable),
        new SWRLObjectPropertyAtom(grape, wineVariable, grapeVariable),
        new SWRLObjectPropertyAtom(grape, otherWineVariable, grapeVariable),
        new SWRLDataPropertyAtom(vintage, wineVariable, yearVariable),
        new SWRLDataPropertyAtom(vintage, otherWineVariable, otherYearVariable)
    },
    BuiltIns = { SWRLBuiltIn.NotEqual(yearVariable, otherYearVariable) }
};
SWRLConsequent areVertical = new SWRLConsequent
{
    Atoms = { new SWRLObjectPropertyAtom(verticalWith, wineVariable, otherWineVariable) }
};

vallerosa.DeclareEntity(verticalWith);
vallerosa.DeclareRule(new SWRLRule(
    new RDFPlainLiteral("Vertical"),
    new RDFPlainLiteral("Two vintages of the same winery and the same grape"),
    sameWineInOtherYear,
    areVertical));

await new OWLReasoner().ApplyToOntologyAsync(vallerosa);

OWLObjectPropertyView verticalWithView = new OWLObjectPropertyView(verticalWith, vallerosa);
foreach (OWLObjectPropertyAssertion vertical in await verticalWithView.ObjectAssertionsAsync())
{
    Console.WriteLine(vertical.SourceIndividualExpression.GetIRI());
    Console.WriteLine($"    with {vertical.TargetIndividualExpression.GetIRI()}");
}
```

</div>

<div class="result" markdown="1">

```
https://vallerosa.example/id/rosso-2021
    with https://vallerosa.example/id/riserva-2019
https://vallerosa.example/id/riserva-2019
    with https://vallerosa.example/id/rosso-2021
https://vallerosa.example/id/bianco-2023
    with https://vallerosa.example/id/vinsanto-2015
https://vallerosa.example/id/vinsanto-2015
    with https://vallerosa.example/id/bianco-2023
```

</div>

2 verticals in the catalog: the Sangiovese of Poggio Alto in the Red and the Reserve; the Trebbiano with Malvasia of Le Crete in the White and the Vin Santo. Each comes in both directions, since the rule does not tell `?wine` from `?otherWine`. The Rosso of 2022 is in neither: this page gave it a producer only, with no grape and no vintage for the rule to match. `swrlb:notEqual` keeps a wine from being a vertical with itself; the [built-ins]({{ '/reasoning/swrl-builtins/' | relative_url }}) are the subject of the next chapter.
