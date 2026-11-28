---
title: Schema rules
permalink: /reasoning/schema-rules/
tagline: The rules that close the class and property hierarchy
lede: The 18 Schema rules deduce axioms about classes and properties from other axioms about classes and properties. They run first, in rounds, until a round finds nothing new.
---

> In the [Property paths](https://mdesalvo.github.io/RDFSharp/query/property-paths/) chapter of the RDFSharp manual, `rdfs:subClassOf*` walked the hierarchy at every query. The Schema rules walk it once when the reasoner runs; they write down what they find.
{: .story}

## The rules

Each rule reads axioms of the T-BOX and adds the ones they imply. The **Deduces** column gives the rule in the notation of the Functional-Style syntax, premises on the left of the arrow; `[declared]` means that the rule applies to every entity of that kind declared in the ontology, `[referenced]` to every expression of that shape that the ontology uses somewhere. The **OWL 2 RL** column names the rule of the [OWL 2 RL/RDF rule set](https://www.w3.org/TR/owl2-profiles/#Reasoning_in_OWL_2_RL_and_RDF_Graphs_using_Rules) that the rule implements; an OWLSharp extension has no single counterpart there, usually because it writes down in one step what the RL rules reach in several.

| Rule | Deduces | OWL 2 RL |
|---|---|---|
| `SchemaClassEntailment` | `Class(C) [declared] -> SubClassOf(C,C) ^ EquivalentClasses(C,C) ^ SubClassOf(C,owl:Thing) ^ SubClassOf(owl:Nothing,C)` | scm-cls |
| `SchemaDisjointClassesEntailment` | `EquivalentClasses(C1,C2) ^ DisjointClasses(C2,C3) -> DisjointClasses(C1,C3)`<br>`SubClassOf(C1,C2) ^ DisjointClasses(C2,C3) -> DisjointClasses(C1,C3)`<br>`DisjointUnion(C1,(C2 C3)) -> DisjointClasses(C2,C3)`<br>`DisjointUnion(C1,(C2 C3)) -> SubClassOf(C2,C1) ^ SubClassOf(C3,C1)` | OWLSharp extension |
| `SchemaDisjointDataPropertiesEntailment` | `AllDisjointProperties(DP1,DP2,...DPN) -> DisjointDataProperties(DP1,DP2) ^ DisjointDataProperties(DP1,DPN) ^ ...` | OWLSharp extension |
| `SchemaDisjointObjectPropertiesEntailment` | `AllDisjointProperties(OP1,OP2,...OPN) -> DisjointObjectProperties(OP1,OP2) ^ DisjointObjectProperties(OP1,OPN) ^ ...` | OWLSharp extension |
| `SchemaEquivalentClassesEntailment` | `EquivalentClasses(C1,C2) ^ EquivalentClasses(C2,C3) -> EquivalentClasses(C1,C3)` | scm-eqc1, scm-eqc2 |
| `SchemaEquivalentDataPropertiesEntailment` | `EquivalentDataProperties(P1,P2) ^ EquivalentDataProperties(P2,P3) -> EquivalentDataProperties(P1,P3)` | OWLSharp extension |
| `SchemaEquivalentObjectPropertiesEntailment` | `EquivalentObjectProperties(P1,P2) ^ EquivalentObjectProperties(P2,P3) -> EquivalentObjectProperties(P1,P3)` | OWLSharp extension |
| `SchemaHasValueEntailment` | `ObjectHasValue(OP1,I) [referenced] ^ ObjectHasValue(OP2,I) [referenced] ^ SubObjectPropertyOf(OP1,OP2) -> SubClassOf(ObjectHasValue(OP1,I),ObjectHasValue(OP2,I))`<br>`DataHasValue(DP1,LIT) [referenced] ^ DataHasValue(DP2,LIT) [referenced] ^ SubDataPropertyOf(DP1,DP2) -> SubClassOf(DataHasValue(DP1,LIT),DataHasValue(DP2,LIT))` | scm-hv |
| `SchemaObjectAllValuesFromEntailment` | `ObjectAllValuesFrom(OP,Y1) [referenced] ^ ObjectAllValuesFrom(OP,Y2) [referenced] ^ SubClassOf(Y1,Y2) -> SubClassOf(ObjectAllValuesFrom(OP,Y1),ObjectAllValuesFrom(OP,Y2))`<br>`ObjectAllValuesFrom(OP1,Y) [referenced] ^ ObjectAllValuesFrom(OP2,Y) [referenced] ^ SubObjectPropertyOf(OP1,OP2) -> SubClassOf(ObjectAllValuesFrom(OP2,Y),ObjectAllValuesFrom(OP1,Y))` | scm-avf1, scm-avf2 |
| `SchemaObjectPropertyEntailment` | `ObjectProperty(OP) [declared] -> SubObjectPropertyOf(OP,OP) ^ EquivalentObjectProperties(OP,OP)` | scm-op |
| `SchemaObjectSomeValuesFromEntailment` | `ObjectSomeValuesFrom(OP,Y1) [referenced] ^ ObjectSomeValuesFrom(OP,Y2) [referenced] ^ SubClassOf(Y1,Y2) -> SubClassOf(ObjectSomeValuesFrom(OP,Y1),ObjectSomeValuesFrom(OP,Y2))`<br>`ObjectSomeValuesFrom(OP1,Y) [referenced] ^ ObjectSomeValuesFrom(OP2,Y) [referenced] ^ SubObjectPropertyOf(OP1,OP2) -> SubClassOf(ObjectSomeValuesFrom(OP1,Y),ObjectSomeValuesFrom(OP2,Y))` | scm-svf1, scm-svf2 |
| `SchemaObjectUnionOfEntailment` | `ObjectUnionOf(C,(C1..CN)) [referenced] -> SubClassOf(C1,C) ^ ... ^ SubClassOf(CN,C)` | scm-uni |
| `SchemaPropertyDomainEntailment` | `ObjectPropertyDomain(OP,C1) ^ SubClassOf(C1,C2) -> ObjectPropertyDomain(OP,C2)`<br>`ObjectPropertyDomain(OP2,C) ^ SubObjectPropertyOf(OP1,OP2) -> ObjectPropertyDomain(OP1,C)`<br>`DataPropertyDomain(DP,C1) ^ SubClassOf(C1,C2) -> DataPropertyDomain(DP,C2)`<br>`DataPropertyDomain(DP2,C) ^ SubDataPropertyOf(DP1,DP2) -> DataPropertyDomain(DP1,C)` | scm-dom1, scm-dom2 (both the ObjectProperty and DataProperty variants, since the table's ?p is generic over property kind) |
| `SchemaPropertyRangeEntailment` | `ObjectPropertyRange(OP,C1) ^ SubClassOf(C1,C2) -> ObjectPropertyRange(OP,C2)`<br>`ObjectPropertyRange(OP2,C) ^ SubObjectPropertyOf(OP1,OP2) -> ObjectPropertyRange(OP1,C)`<br>`DataPropertyRange(DP2,DR) ^ SubDataPropertyOf(DP1,DP2) -> DataPropertyRange(DP1,DR)` | scm-rng1, scm-rng2 |
| `SchemaDataPropertyEntailment` | `DataProperty(DP) [declared] -> SubDataPropertyOf(DP,DP) ^ EquivalentDataProperties(DP,DP)` | scm-dp |
| `SchemaSubClassOfEntailment` | `SubClassOf(C1,C2) ^ SubClassOf(C2,C3) -> SubClassOf(C1,C3)`<br>`SubClassOf(C1,C2) ^ EquivalentClasses(C2,C3) -> SubClassOf(C1,C3)`<br>`EquivalentClasses(C1,C2) ^ SubClassOf(C2,C3) -> SubClassOf(C1,C3)`<br>`DisjointUnion(C1,(C2 C3)) -> SubClassOf(C2,C1) ^ SubClassOf(C3,C1)`<br>`SubClassOf(C1,ObjectIntersectionOf(C2,C3)) -> SubClassOf(C1,C2) ^ SubClassOf(C1,C3)` | scm-sco, scm-eqc1, scm-eqc2, scm-int |
| `SchemaSubDataPropertyOfEntailment` | `SubDataPropertyOf(P1,P2) ^ SubDataPropertyOf(P2,P3) -> SubDataPropertyOf(P1,P3)`<br>`SubDataPropertyOf(P1,P2) ^ EquivalentDataProperties(P2,P3) -> SubDataPropertyOf(P1,P3)` | scm-spo |
| `SchemaSubObjectPropertyOfEntailment` | `SubObjectPropertyOf(P1,P2) ^ SubObjectPropertyOf(P2,P3) -> SubObjectPropertyOf(P1,P3)`<br>`SubObjectPropertyOf(P1,P2) ^ EquivalentObjectProperties(P2,P3) -> SubObjectPropertyOf(P1,P3)` | scm-spo |

## A Schema-only reasoner

A reasoner made of the Schema rules alone closes the hierarchy and touches no individual. On the Vallerosa ontology, the helpers and the axioms before and after:

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
string Short(RDFResource iri) => iri.ToString().Replace(vr.ToString(), "vr:");
OWLClass wine = new OWLClass(new RDFResource(vr + "Wine"));
OWLClass tuscanWine = new OWLClass(new RDFResource(vr + "TuscanWine"));
OWLClass sweetWine = new OWLClass(new RDFResource(vr + "SweetWine"));
bool HasSubClassOf(OWLClass subClass, OWLClass superClass)
    => vallerosa.GetClassAxiomsOfType<OWLSubClassOf>().Any(axiom => axiom.SubClassExpression.GetIRI().Equals(subClass.GetIRI())
                                                                    && axiom.SuperClassExpression.GetIRI().Equals(superClass.GetIRI()));

Console.WriteLine($"helper {vallerosa.CheckIsSubClassOf(tuscanWine, wine)}, axiom {HasSubClassOf(tuscanWine, wine)}");

OWLReasoner schemaReasoner = new OWLReasoner();
foreach (OWLEnums.OWLReasonerRules rule in Enum.GetValues(typeof(OWLEnums.OWLReasonerRules)))
    if (rule.ToString().StartsWith("Schema"))
        schemaReasoner.AddRule(rule);
OWLReasonerReport report = await schemaReasoner.ApplyToOntologyAsync(vallerosa);

Console.WriteLine($"{schemaReasoner.Rules.Count} rules, {report.Inferences.Count} inferences in {report.SchemaClosureRounds} rounds, {report.IterationsPerformed} Fact iterations");
Console.WriteLine($"axiom {HasSubClassOf(tuscanWine, wine)}, by " + string.Join(", ", report.Inferences
    .Where(inference => inference.Axiom is OWLSubClassOf axiom && axiom.SubClassExpression.GetIRI().Equals(tuscanWine.GetIRI()) && axiom.SuperClassExpression.GetIRI().Equals(wine.GetIRI()))
    .Select(inference => inference.RuleName)));
```

<div class="result" markdown="1">

```
helper False, axiom False
18 rules, 287 inferences in 5 rounds, 0 Fact iterations
axiom True, by SchemaSubClassOfEntailment
```

</div>

`vr:TuscanWine` is equivalent to an intersection that contains `vr:Wine`, so it is a subclass of `vr:Wine`. The helper `CheckIsSubClassOf` follows subclass, equivalence and disjoint union axioms but does not open the intersection. `SchemaSubClassOfEntailment` does: the equivalence makes the intersection a superclass and the last line of the rule, `scm-int` in OWL 2 RL, splits it into its parts. After the Schema phase the subclass axiom is in the ontology for everyone who reads it, a SPARQL query on the RDF graph included. The Fact phase did not run: no Fact rule was in the set.

## Disjointness, down the hierarchy

The ontology says that a wine is never a winery, an area or a grape, at the level of the top classes. The Schema rules carry it down to every subclass:

```csharp
foreach (string disjoint in report.Inferences
    .Where(inference => inference.Axiom is OWLDisjointClasses axiom && axiom.ClassExpressions[0].GetIRI().Equals(sweetWine.GetIRI()))
    .Select(inference => Short(((OWLDisjointClasses)inference.Axiom).ClassExpressions[1].GetIRI()))
    .OrderBy(name => name))
    Console.WriteLine(disjoint);
```

<div class="result" markdown="1">

```
vr:Area
vr:Cooperative
vr:Dish
vr:Grape
vr:Person
vr:Producer
vr:Sale
vr:Shop
```

</div>

The sweet wines are disjoint with the eight other top classes, one `DisjointClasses` axiom per pair, which the [validator]({{ '/validation/' | relative_url }}) reads to catch an individual that is both. Each pair is written twice, once in each order: the axioms are equal for OWL2, so the count of the report is about twice the number of pairs.
