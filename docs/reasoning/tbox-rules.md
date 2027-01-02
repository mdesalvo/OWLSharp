---
title: TBox rules
permalink: /reasoning/tbox-rules/
tagline: The rules that close the class and property hierarchy
lede: The 18 TBox rules deduce axioms about classes and properties from other axioms about classes and properties. They run first, in rounds, until a round finds nothing new.
---

> In the [Property paths](https://mdesalvo.github.io/RDFSharp/query/property-paths/) chapter of the RDFSharp manual, `rdfs:subClassOf*` walked the hierarchy at every query. The TBox rules walk it once when the reasoner runs; they write down what they find.
{: .story}

## The rules

Each rule reads axioms of the T-BOX and adds the ones they imply. The **Deduces** column gives the rule in the notation of the Functional-Style syntax, premises on the left of the arrow; `[declared]` means that the rule applies to every entity of that kind declared in the ontology, `[referenced]` to every expression of that shape that the ontology uses somewhere. A rule with neither mark works on every entity that the axioms use, declared or not. The **OWL 2 RL** column names the rule of the [OWL 2 RL/RDF rule set](https://www.w3.org/TR/owl2-profiles/#Reasoning_in_OWL_2_RL_and_RDF_Graphs_using_Rules) that the rule implements; an OWLSharp extension has no single counterpart there, usually because it writes down in one step what the RL rules reach in several.

| Rule | Deduces | OWL 2 RL |
|---|---|---|
| `TBoxClassEntailment` | `Class(C) [declared] -> SubClassOf(C,C) ^ EquivalentClasses(C,C) ^ SubClassOf(C,owl:Thing) ^ SubClassOf(owl:Nothing,C)` | scm-cls |
| `TBoxDisjointClassesEntailment` | `EquivalentClasses(C1,C2) ^ DisjointClasses(C2,C3) -> DisjointClasses(C1,C3)`<br>`SubClassOf(C1,C2) ^ DisjointClasses(C2,C3) -> DisjointClasses(C1,C3)`<br>`DisjointUnion(C1,(C2 C3)) -> DisjointClasses(C2,C3)`<br>`DisjointUnion(C1,(C2 C3)) -> SubClassOf(C2,C1) ^ SubClassOf(C3,C1)` | OWLSharp extension |
| `TBoxDisjointDataPropertiesEntailment` | `AllDisjointProperties(DP1,DP2,...DPN) -> DisjointDataProperties(DP1,DP2) ^ DisjointDataProperties(DP1,DPN) ^ ...` | OWLSharp extension |
| `TBoxDisjointObjectPropertiesEntailment` | `AllDisjointProperties(OP1,OP2,...OPN) -> DisjointObjectProperties(OP1,OP2) ^ DisjointObjectProperties(OP1,OPN) ^ ...` | OWLSharp extension |
| `TBoxEquivalentClassesEntailment` | `EquivalentClasses(C1,C2) ^ EquivalentClasses(C2,C3) -> EquivalentClasses(C1,C3)`<br>`SubClassOf(C1,C2) ^ SubClassOf(C2,C1) -> EquivalentClasses(C1,C2)` | scm-eqc2 (pairs of named classes); transitivity of the equivalence is an OWLSharp extension |
| `TBoxEquivalentDataPropertiesEntailment` | `EquivalentDataProperties(P1,P2) ^ EquivalentDataProperties(P2,P3) -> EquivalentDataProperties(P1,P3)` | OWLSharp extension |
| `TBoxEquivalentObjectPropertiesEntailment` | `EquivalentObjectProperties(P1,P2) ^ EquivalentObjectProperties(P2,P3) -> EquivalentObjectProperties(P1,P3)` | OWLSharp extension |
| `TBoxHasValueEntailment` | `ObjectHasValue(OP1,I) [referenced] ^ ObjectHasValue(OP2,I) [referenced] ^ SubObjectPropertyOf(OP1,OP2) -> SubClassOf(ObjectHasValue(OP1,I),ObjectHasValue(OP2,I))`<br>`DataHasValue(DP1,LIT) [referenced] ^ DataHasValue(DP2,LIT) [referenced] ^ SubDataPropertyOf(DP1,DP2) -> SubClassOf(DataHasValue(DP1,LIT),DataHasValue(DP2,LIT))` | scm-hv |
| `TBoxObjectAllValuesFromEntailment` | `ObjectAllValuesFrom(OP,Y1) [referenced] ^ ObjectAllValuesFrom(OP,Y2) [referenced] ^ SubClassOf(Y1,Y2) -> SubClassOf(ObjectAllValuesFrom(OP,Y1),ObjectAllValuesFrom(OP,Y2))`<br>`ObjectAllValuesFrom(OP1,Y) [referenced] ^ ObjectAllValuesFrom(OP2,Y) [referenced] ^ SubObjectPropertyOf(OP1,OP2) -> SubClassOf(ObjectAllValuesFrom(OP2,Y),ObjectAllValuesFrom(OP1,Y))` | scm-avf1, scm-avf2 |
| `TBoxObjectPropertyEntailment` | `ObjectProperty(OP) [declared] -> SubObjectPropertyOf(OP,OP) ^ EquivalentObjectProperties(OP,OP)` | scm-op |
| `TBoxObjectSomeValuesFromEntailment` | `ObjectSomeValuesFrom(OP,Y1) [referenced] ^ ObjectSomeValuesFrom(OP,Y2) [referenced] ^ SubClassOf(Y1,Y2) -> SubClassOf(ObjectSomeValuesFrom(OP,Y1),ObjectSomeValuesFrom(OP,Y2))`<br>`ObjectSomeValuesFrom(OP1,Y) [referenced] ^ ObjectSomeValuesFrom(OP2,Y) [referenced] ^ SubObjectPropertyOf(OP1,OP2) -> SubClassOf(ObjectSomeValuesFrom(OP1,Y),ObjectSomeValuesFrom(OP2,Y))` | scm-svf1, scm-svf2 |
| `TBoxObjectUnionOfEntailment` | `ObjectUnionOf(C,(C1..CN)) [referenced] -> SubClassOf(C1,C) ^ ... ^ SubClassOf(CN,C)` | scm-uni |
| `TBoxPropertyDomainEntailment` | `ObjectPropertyDomain(OP,C1) ^ SubClassOf(C1,C2) -> ObjectPropertyDomain(OP,C2)`<br>`ObjectPropertyDomain(OP2,C) ^ SubObjectPropertyOf(OP1,OP2) -> ObjectPropertyDomain(OP1,C)`<br>`DataPropertyDomain(DP,C1) ^ SubClassOf(C1,C2) -> DataPropertyDomain(DP,C2)`<br>`DataPropertyDomain(DP2,C) ^ SubDataPropertyOf(DP1,DP2) -> DataPropertyDomain(DP1,C)` | scm-dom1, scm-dom2 (both the ObjectProperty and DataProperty variants, since the table's ?p is generic over property kind) |
| `TBoxPropertyRangeEntailment` | `ObjectPropertyRange(OP,C1) ^ SubClassOf(C1,C2) -> ObjectPropertyRange(OP,C2)`<br>`ObjectPropertyRange(OP2,C) ^ SubObjectPropertyOf(OP1,OP2) -> ObjectPropertyRange(OP1,C)`<br>`DataPropertyRange(DP2,DR) ^ SubDataPropertyOf(DP1,DP2) -> DataPropertyRange(DP1,DR)` | scm-rng1, scm-rng2 |
| `TBoxDataPropertyEntailment` | `DataProperty(DP) [declared] -> SubDataPropertyOf(DP,DP) ^ EquivalentDataProperties(DP,DP)` | scm-dp |
| `TBoxSubClassOfEntailment` | `SubClassOf(C1,C2) ^ SubClassOf(C2,C3) -> SubClassOf(C1,C3)`<br>`SubClassOf(C1,C2) ^ EquivalentClasses(C2,C3) -> SubClassOf(C1,C3)`<br>`EquivalentClasses(C1,C2) ^ SubClassOf(C2,C3) -> SubClassOf(C1,C3)`<br>`DisjointUnion(C1,(C2 C3)) -> SubClassOf(C2,C1) ^ SubClassOf(C3,C1)`<br>`SubClassOf(C1,ObjectIntersectionOf(C2,C3)) -> SubClassOf(C1,C2) ^ SubClassOf(C1,C3)` | scm-sco, scm-eqc1, scm-int |
| `TBoxSubDataPropertyOfEntailment` | `SubDataPropertyOf(P1,P2) ^ SubDataPropertyOf(P2,P3) -> SubDataPropertyOf(P1,P3)`<br>`SubDataPropertyOf(P1,P2) ^ EquivalentDataProperties(P2,P3) -> SubDataPropertyOf(P1,P3)` | scm-spo |
| `TBoxSubObjectPropertyOfEntailment` | `SubObjectPropertyOf(P1,P2) ^ SubObjectPropertyOf(P2,P3) -> SubObjectPropertyOf(P1,P3)`<br>`SubObjectPropertyOf(P1,P2) ^ EquivalentObjectProperties(P2,P3) -> SubObjectPropertyOf(P1,P3)` | scm-spo |

## A TBox-only reasoner

A reasoner made of the TBox rules alone closes the hierarchy and touches no individual. On the Vallerosa ontology, the helpers and the axioms before and after:

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
OWLClass wine = new RDFResource(vr + "Wine").ToEntity<OWLClass>();
OWLClass tuscanWine = new RDFResource(vr + "TuscanWine").ToEntity<OWLClass>();
OWLClass sweetWine = new RDFResource(vr + "SweetWine").ToEntity<OWLClass>();
OWLSubClassOf tuscanIsWine = new OWLSubClassOf(tuscanWine, wine);

Console.WriteLine($"the helper knows: {vallerosa.CheckIsSubClassOf(tuscanWine, wine)}");
Console.WriteLine($"the axiom is there: {vallerosa.CheckHasClassAxiom(tuscanIsWine)}");

OWLReasoner tboxReasoner = new OWLReasoner();
foreach (OWLEnums.OWLReasonerRules rule in Enum.GetValues<OWLEnums.OWLReasonerRules>())
    if (rule.ToString().StartsWith("TBox"))
        tboxReasoner.AddRule(rule);
OWLReasonerReport report = await tboxReasoner.ApplyToOntologyAsync(vallerosa);

Console.WriteLine($"rules: {tboxReasoner.Rules.Count}");
Console.WriteLine($"inferences: {report.Inferences.Count}");
Console.WriteLine($"TBox rounds: {report.TBoxClosureRounds}");
Console.WriteLine($"ABox iterations: {report.IterationsPerformed}");

Console.WriteLine($"the axiom is there now: {vallerosa.CheckHasClassAxiom(tuscanIsWine)}");
foreach (OWLInference inference in report.Inferences)
    if (inference.Axiom.GetXML() == tuscanIsWine.GetXML())
        Console.WriteLine($"written by: {inference.RuleName}");
```

<div class="result" markdown="1">

```
the helper knows: False
the axiom is there: False
rules: 18
inferences: 287
TBox rounds: 5
ABox iterations: 0
the axiom is there now: True
written by: TBoxSubClassOfEntailment
```

</div>

`vr:TuscanWine` is equivalent to an intersection that contains `vr:Wine`, so it is a subclass of `vr:Wine`. The helper `CheckIsSubClassOf` follows subclass, equivalence and disjoint union axioms but does not open the intersection. `TBoxSubClassOfEntailment` does: the equivalence makes the intersection a superclass and the last line of the rule, `scm-int` in OWL 2 RL, splits it into its parts. After the TBox phase the subclass axiom is in the ontology for everyone who reads it, a SPARQL query on the RDF graph included. The ABox phase did not run: no ABox rule was in the set.

## Disjointness, down the hierarchy

The ontology says that a wine is never a winery, an area or a grape, at the level of the top classes. The TBox rules carry it down to every subclass:

```csharp
foreach (OWLDisjointClasses disjointness in vallerosa.GetClassAxiomsOfType<OWLDisjointClasses>())
    if (disjointness.ClassExpressions[0].GetIRI().Equals(sweetWine.GetIRI()))
        Console.WriteLine(disjointness.ClassExpressions[1].GetIRI());
```

<div class="result" markdown="1">

```
https://vallerosa.example/vocab#Cooperative
https://vallerosa.example/vocab#Producer
https://vallerosa.example/vocab#Area
https://vallerosa.example/vocab#Grape
https://vallerosa.example/vocab#Dish
https://vallerosa.example/vocab#Person
https://vallerosa.example/vocab#Shop
https://vallerosa.example/vocab#Sale
```

</div>

The sweet wines are disjoint with the 8 other top classes, one `DisjointClasses` axiom per pair, which the [validator]({{ '/validation/' | relative_url }}) reads to catch an individual that is both. Each pair is written twice, once in each order: the axioms are equal for OWL2, so the count of the report is about twice the number of pairs.
