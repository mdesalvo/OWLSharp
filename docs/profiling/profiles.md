---
title: OWL2 profiles
permalink: /profiling/profiles/
tagline: EL, QL and RL, what each one gives up and what it buys
lede: A profile is a part of OWL2 cut so that reasoning stays fast. Each of the three profiles keeps the constructs that a family of applications needs and leaves out those that would make reasoning on them expensive.
---

> The [Data properties and datatypes]({{ '/modeling/data-properties/' | relative_url }}) chapter said that `vr:abv` keeps the Vallerosa ontology out of OWL 2 RL. This chapter tells what a profile is, so that the next one can show the profiler finding it.
{: .story}

## Why profiles

Reasoning on the whole of OWL 2 DL is decidable, but expensive in the worst case. The [OWL 2 Profiles](https://www.w3.org/TR/owl2-profiles/) recommendation defines three sublanguages, each a restriction of the grammar of OWL2, for which the usual reasoning tasks can be done in polynomial time or better. A profile is a property of the axioms as they are written: an ontology is in a profile when each of its axioms fits the grammar of the profile.

| Profile | Made for | Reasoning |
|---|---|---|
| **EL** | large class hierarchies, such as the medical terminologies | classification in polynomial time in the size of the ontology |
| **QL** | many facts kept in a database, queried through the ontology | queries rewritten into queries over the data, in logarithmic space in the size of the data |
| **RL** | rule engines and RDF stores | the [OWL 2 RL/RDF rules](https://www.w3.org/TR/owl2-profiles/#Reasoning_in_OWL_2_RL_and_RDF_Graphs_using_Rules), in polynomial time |

## What each profile leaves out

**OWL 2 EL** keeps existential restrictions (`some`), intersections, `hasValue`, `Self`, property chains and transitive properties: what a large hierarchy of classes defined by their parts needs. It leaves out universal restrictions (`only`), cardinalities, unions and complements, inverse properties, functional object properties, enumerations of more than one individual, plus the datatypes whose values are finite or hard to compare, such as `xsd:boolean` and `xsd:double`.

**OWL 2 QL** keeps what can be translated into a query on a relational database: subclasses, existential restrictions on the superclass side, inverse properties, domains and ranges, disjointness. It leaves out property chains, transitive and functional properties, keys, `hasValue`, enumerations, unions, universal restrictions, cardinalities and the equality of individuals (`SameIndividual`).

**OWL 2 RL** keeps what a rule can compute, which depends on the side of the axiom: a subclass may be a union, an existential restriction, a `hasValue` or an enumeration, because a rule can test them; a superclass may be a universal restriction, a cardinality of 0 or 1, a `hasValue` or a complement, because a rule can conclude them. It leaves out the expressions that would need the reasoner to invent individuals, such as an existential restriction as superclass. It allows no datatype restriction either: a data range is a datatype or an intersection of datatypes.

## The Vallerosa ontology in the three profiles

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Profiler;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

foreach (KeyValuePair<OWLEnums.OWLProfiles, OWLProfileReport> report in await vallerosa.CheckProfilesAsync())
    Console.WriteLine($"{report.Key}: {(report.Value.IsCompliant ? "compliant" : $"{report.Value.Violations.Count} violation{(report.Value.Violations.Count == 1 ? "" : "s")}")} ({string.Join(", ", report.Value.Violations.Select(violation => violation.RuleName).Distinct())})");
```

<div class="result" markdown="1">

```
EL: 4 violations (EL.Datatype, EL.ObjectPropertyAxiomType)
QL: 17 violations (QL.ClassExpression, QL.Datatype, QL.ObjectPropertyAxiomType, QL.DataPropertyAxiomType, QL.AssertionAxiomType)
RL: 1 violation (RL.Datatype)
```

</div>

The ontology is written for the rules of the reasoner: the chain of `vr:comesFrom`, the transitive `vr:partOf`, the inverse and functional `vr:producedBy` and the definitions by `hasValue` are all at home in OWL 2 RL. The one axiom that RL refuses is the range of `vr:alcohol`: `vr:abv` is a datatype of the cooperative, outside the datatypes that OWL 2 RL admits. EL refuses the datatypes `xsd:boolean` and `vr:abv`, the inverse properties and the functional `vr:producedBy`. QL refuses the same datatypes, the two class definitions (an intersection where QL admits none), the chain, the transitive `vr:partOf`, every functional property and the `SameIndividual` that links the grapes to DBpedia. The ontology was never meant for those two profiles.
