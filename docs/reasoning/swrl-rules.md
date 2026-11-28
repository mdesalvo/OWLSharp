---
title: SWRL rules
permalink: /reasoning/swrl-rules/
tagline: If-then rules over classes and properties, for what OWL2 cannot say
lede: A SWRL rule says that whenever some facts hold, other facts hold too. It lives in the ontology next to the axioms; the reasoner applies it together with the Fact rules.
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
| `SWRLVariableArgument(variable)` | a variable such as `?w`, the same individual or value wherever it appears in the rule |
| `SWRLIndividualArgument(iri)`, `SWRLLiteralArgument(literal)` | a fixed individual, a fixed value |

| Atom | Matches or adds |
|---|---|
| `SWRLClassAtom(class, x)` | `x` is a member of the class expression |
| `SWRLObjectPropertyAtom(property, x, y)` | `x` is linked to the individual `y` |
| `SWRLDataPropertyAtom(property, x, v)` | `x` has the value `v` |
| `SWRLDataRangeAtom(range, v)` | the value `v` is in the data range |
| `SWRLSameIndividualAtom(x, y)`, `SWRLDifferentIndividualsAtom(x, y)` | `x` and `y` are the same individual, are different ones |
| `SWRLAnnotationPropertyAtom(property, x, v)` | `x` has the annotation `v` |

`DeclareRule` adds the rule to the `Rules` of the ontology. Every reasoner runs the rules of the ontology in its Fact phase (also a reasoner with no rule of its own) and names each inference after the label of the rule that made it. The variables match the individuals and the values that the facts of the ontology name, the asserted ones and those deduced by earlier iterations.

## Grilled steak, for good

The pairing of Poggio Alto as a rule: every wine produced by Poggio Alto pairs with grilled steak.

<div class="pair" markdown="1">

```manchester
Rule:
    vr:producedBy(?w, vrd:poggio-alto)
    -> vr:pairsWith(?w, vrd:grilled-steak)
```

```functional
DLSafeRule(
    Body( ObjectPropertyAtom( vr:producedBy Variable( <urn:swrl:var#w> ) vrd:poggio-alto ) )
    Head( ObjectPropertyAtom( vr:pairsWith Variable( <urn:swrl:var#w> ) vrd:grilled-steak ) ) )
```

```xml
<DLSafeRule>
  <Body>
    <ObjectPropertyAtom>
      <ObjectProperty IRI="https://vallerosa.example/vocab#producedBy" />
      <Variable IRI="urn:swrl:var#w" />
      <NamedIndividual IRI="https://vallerosa.example/id/poggio-alto" />
    </ObjectPropertyAtom>
  </Body>
  <Head>
    <ObjectPropertyAtom>
      <ObjectProperty IRI="https://vallerosa.example/vocab#pairsWith" />
      <Variable IRI="urn:swrl:var#w" />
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
string Short(RDFResource iri) => iri.ToString().Replace(vr.ToString(), "vr:").Replace(vrd.ToString(), "vrd:");

OWLObjectProperty producedBy = new RDFResource(vr + "producedBy").ToEntity<OWLObjectProperty>();
OWLObjectProperty pairsWith = new RDFResource(vr + "pairsWith").ToEntity<OWLObjectProperty>();
OWLNamedIndividual grilledSteak = new RDFResource(vrd + "grilled-steak").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual poggioAlto = new RDFResource(vrd + "poggio-alto").ToEntity<OWLNamedIndividual>();
SWRLVariableArgument w = new SWRLVariableArgument(new RDFVariable("?w"));

vallerosa.DeclareEntity(grilledSteak);
vallerosa.DeclareRule(new SWRLRule(
    new RDFPlainLiteral("Steak"), new RDFPlainLiteral("Every wine of Poggio Alto pairs with grilled steak"),
    new SWRLAntecedent { Atoms = { new SWRLObjectPropertyAtom(producedBy, w, new SWRLIndividualArgument(poggioAlto.GetIRI())) } },
    new SWRLConsequent { Atoms = { new SWRLObjectPropertyAtom(pairsWith, w, new SWRLIndividualArgument(grilledSteak.GetIRI())) } }));
```

</div>

The Rosso of 2022 arrives after the rule, as it did after the update in the RDFSharp manual. A reasoner with no rule of its own runs the rule of the ontology:

```csharp
OWLNamedIndividual rosso2022 = new RDFResource(vrd + "rosso-2022").ToEntity<OWLNamedIndividual>();
vallerosa.DeclareEntity(rosso2022);
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(producedBy, rosso2022, poggioAlto));

OWLReasonerReport report = await new OWLReasoner().ApplyToOntologyAsync(vallerosa);
foreach (OWLInference inference in report.Inferences)
    Console.WriteLine($"{Short(((OWLObjectPropertyAssertion)inference.Axiom).SourceIndividualExpression.GetIRI())} pairs with grilled steak, by {inference.RuleName}");
```

<div class="result" markdown="1">

```
vrd:rosso-2021 pairs with grilled steak, by Steak
vrd:riserva-2019 pairs with grilled steak, by Steak
vrd:rosso-2022 pairs with grilled steak, by Steak
```

</div>

The new vintage pairs with grilled steak because it is a wine of Poggio Alto, today and whenever the reasoner runs again. This rule OWL2 could also say, as a general class inclusion from `vr:producedBy value vrd:poggio-alto` to `vr:pairsWith value vrd:grilled-steak` ([Class axioms]({{ '/modeling/class-axioms/' | relative_url }})). The next one it cannot.

## What OWL2 cannot say

A **vertical** is a tasting of several vintages of one wine: same winery, same grape, different years. The class and property axioms of OWL2 describe one individual at a time and the individuals it links to, along a tree; they cannot ask that 2 wines share a producer and a grape at once, nor compare the years of 2 wines. A rule can, because its variables tie the atoms together:

<div class="pair" markdown="1">

```manchester
Rule:
    vr:producedBy(?a, ?p), vr:producedBy(?b, ?p),
    vr:grape(?a, ?g), vr:grape(?b, ?g),
    vr:vintage(?a, ?ya), vr:vintage(?b, ?yb),
    swrlb:notEqual(?ya, ?yb)
    -> vr:verticalWith(?a, ?b)
```

```functional
DLSafeRule(
    Body(
        ObjectPropertyAtom( vr:producedBy Variable( <urn:swrl:var#a> ) Variable( <urn:swrl:var#p> ) )
        ObjectPropertyAtom( vr:producedBy Variable( <urn:swrl:var#b> ) Variable( <urn:swrl:var#p> ) )
        ObjectPropertyAtom( vr:grape Variable( <urn:swrl:var#a> ) Variable( <urn:swrl:var#g> ) )
        ObjectPropertyAtom( vr:grape Variable( <urn:swrl:var#b> ) Variable( <urn:swrl:var#g> ) )
        DataPropertyAtom( vr:vintage Variable( <urn:swrl:var#a> ) Variable( <urn:swrl:var#ya> ) )
        DataPropertyAtom( vr:vintage Variable( <urn:swrl:var#b> ) Variable( <urn:swrl:var#yb> ) )
        BuiltInAtom( swrlb:notEqual Variable( <urn:swrl:var#ya> ) Variable( <urn:swrl:var#yb> ) ) )
    Head( ObjectPropertyAtom( vr:verticalWith Variable( <urn:swrl:var#a> ) Variable( <urn:swrl:var#b> ) ) ) )
```

```xml
<DLSafeRule>
  <Body>
    <ObjectPropertyAtom>
      <ObjectProperty IRI="https://vallerosa.example/vocab#producedBy" />
      <Variable IRI="urn:swrl:var#a" />
      <Variable IRI="urn:swrl:var#p" />
    </ObjectPropertyAtom>
    <ObjectPropertyAtom>
      <ObjectProperty IRI="https://vallerosa.example/vocab#producedBy" />
      <Variable IRI="urn:swrl:var#b" />
      <Variable IRI="urn:swrl:var#p" />
    </ObjectPropertyAtom>
    <ObjectPropertyAtom>
      <ObjectProperty IRI="https://vallerosa.example/vocab#grape" />
      <Variable IRI="urn:swrl:var#a" />
      <Variable IRI="urn:swrl:var#g" />
    </ObjectPropertyAtom>
    <ObjectPropertyAtom>
      <ObjectProperty IRI="https://vallerosa.example/vocab#grape" />
      <Variable IRI="urn:swrl:var#b" />
      <Variable IRI="urn:swrl:var#g" />
    </ObjectPropertyAtom>
    <DataPropertyAtom>
      <DataProperty IRI="https://vallerosa.example/vocab#vintage" />
      <Variable IRI="urn:swrl:var#a" />
      <Variable IRI="urn:swrl:var#ya" />
    </DataPropertyAtom>
    <DataPropertyAtom>
      <DataProperty IRI="https://vallerosa.example/vocab#vintage" />
      <Variable IRI="urn:swrl:var#b" />
      <Variable IRI="urn:swrl:var#yb" />
    </DataPropertyAtom>
    <BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#notEqual">
      <Variable IRI="urn:swrl:var#ya" />
      <Variable IRI="urn:swrl:var#yb" />
    </BuiltInAtom>
  </Body>
  <Head>
    <ObjectPropertyAtom>
      <ObjectProperty IRI="https://vallerosa.example/vocab#verticalWith" />
      <Variable IRI="urn:swrl:var#a" />
      <Variable IRI="urn:swrl:var#b" />
    </ObjectPropertyAtom>
  </Head>
</DLSafeRule>
```

```csharp
OWLObjectProperty grape = new RDFResource(vr + "grape").ToEntity<OWLObjectProperty>();
OWLObjectProperty verticalWith = new RDFResource(vr + "verticalWith").ToEntity<OWLObjectProperty>();
OWLDataProperty vintage = new RDFResource(vr + "vintage").ToEntity<OWLDataProperty>();
SWRLVariableArgument a = new SWRLVariableArgument(new RDFVariable("?a"));
SWRLVariableArgument b = new SWRLVariableArgument(new RDFVariable("?b"));
SWRLVariableArgument p = new SWRLVariableArgument(new RDFVariable("?p"));
SWRLVariableArgument g = new SWRLVariableArgument(new RDFVariable("?g"));
SWRLVariableArgument ya = new SWRLVariableArgument(new RDFVariable("?ya"));
SWRLVariableArgument yb = new SWRLVariableArgument(new RDFVariable("?yb"));

vallerosa.DeclareEntity(verticalWith);
vallerosa.DeclareRule(new SWRLRule(
    new RDFPlainLiteral("Vertical"), new RDFPlainLiteral("Two vintages of the same winery and the same grape"),
    new SWRLAntecedent {
        Atoms = { new SWRLObjectPropertyAtom(producedBy, a, p), new SWRLObjectPropertyAtom(producedBy, b, p),
                  new SWRLObjectPropertyAtom(grape, a, g), new SWRLObjectPropertyAtom(grape, b, g),
                  new SWRLDataPropertyAtom(vintage, a, ya), new SWRLDataPropertyAtom(vintage, b, yb) },
        BuiltIns = { SWRLBuiltIn.NotEqual(ya, yb) } },
    new SWRLConsequent { Atoms = { new SWRLObjectPropertyAtom(verticalWith, a, b) } }));

OWLReasonerReport verticals = await new OWLReasoner().ApplyToOntologyAsync(vallerosa);
foreach (OWLInference inference in verticals.Inferences.Where(inference => inference.RuleName == "Vertical"))
    Console.WriteLine($"{Short(((OWLObjectPropertyAssertion)inference.Axiom).SourceIndividualExpression.GetIRI())} with {Short(((OWLObjectPropertyAssertion)inference.Axiom).TargetIndividualExpression.GetIRI())}");
```

</div>

<div class="result" markdown="1">

```
vrd:rosso-2021 with vrd:riserva-2019
vrd:riserva-2019 with vrd:rosso-2021
vrd:bianco-2023 with vrd:vinsanto-2015
vrd:vinsanto-2015 with vrd:bianco-2023
```

</div>

2 verticals in the catalog: the Sangiovese of Poggio Alto in the Red and the Reserve; the Trebbiano with Malvasia of Le Crete in the White and the Vin Santo. Each comes in both directions, since the rule does not tell `?a` from `?b`. The Rosso of 2022 is in neither: this page gave it a producer only, with no grape and no vintage for the rule to match. `swrlb:notEqual` keeps a wine from being a vertical with itself; the [built-ins]({{ '/reasoning/swrl-builtins/' | relative_url }}) are the subject of the next chapter.
