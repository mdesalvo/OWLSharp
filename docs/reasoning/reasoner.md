---
title: Running the reasoner
permalink: /reasoning/reasoner/
tagline: Rules, options, iterations and the report
lede: The reasoner applies a set of rules to an ontology and adds to it the axioms that follow from what is written. It works in two phases, the class and property hierarchy first and the facts after; it returns a report of what it found and how.
---

> In the [Property paths](https://mdesalvo.github.io/RDFSharp/query/property-paths/) chapter of the RDFSharp manual, every query walked by hand the routes that the vocabulary implies: `rdfs:subClassOf*` to reach every wine and `vr:producedBy/vr:locatedIn/vr:partOf*` to reach every wine of Tuscany. The chapter ended on a promise: "a reasoner knows that every sweet wine is a wine, without you writing the walk". Here neither walk is written.
{: .story}

## The reasoner

| Member | What it does |
|---|---|
| `OWLReasoner.Default` | a reasoner with all the 42 rules of `OWLEnums.OWLReasonerRules` |
| `new OWLReasoner().AddRule(rule)` | a reasoner with the rules you choose; `AddRule` returns the reasoner, so the calls chain |
| `Rules` | the rules that the reasoner applies |
| `ApplyToOntologyAsync(ontology, options)` | applies the rules, adds the inferred axioms to the ontology and returns an `OWLReasonerReport`; `options` is optional |

The reasoner changes the ontology it is given: every axiom it deduces goes into the ontology with `IsInference` set, so that every helper, view and query sees it afterwards. The report lists the same axioms with the name of the rule that found each one. `OWLReasoner.Default` is one object shared by the whole program: `AddRule` on it changes it for every later caller, so a set of your own starts from `new OWLReasoner()`.

## A first run

The question of the RDFSharp manual, every wine of Tuscany, asked in SPARQL to the ontology before and after the reasoner. `ApplyToOntologyAsync` on a SPARQL query, an extension method of OWLSharp, runs the query on the ontology written as an RDF graph:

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

RDFSelectQuery winesOfTuscany = new RDFSelectQuery()
    .AddPatternGroup(new RDFPatternGroup()
        .AddPattern(new RDFPattern(new RDFVariable("?WINE"), RDFVocabulary.RDF.TYPE, new RDFResource(vr + "TuscanWine"))))
    .AddProjectionVariable(new RDFVariable("?WINE"));

Console.WriteLine((await winesOfTuscany.ApplyToOntologyAsync(vallerosa)).SelectResultsCount);
OWLReasonerReport report = await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa);
Console.WriteLine((await winesOfTuscany.ApplyToOntologyAsync(vallerosa)).SelectResultsCount);
```

<div class="result" markdown="1">

```
0
6
```

</div>

The query has no path: one triple pattern, a wine typed `vr:TuscanWine`. Before the reasoner no wine of the file has that type. After it all six have it, because the ontology says what a Tuscan wine is and how a wine comes from an area ([Class axioms]({{ '/modeling/class-axioms/' | relative_url }}), [Object property axioms]({{ '/modeling/object-properties/' | relative_url }})). Passing a reasoner as the last argument of the query's `ApplyToOntologyAsync` runs it before the query.

The Vin Santo, typed `vr:SweetWine` in the catalog, shows the other promise. The report says which rules gave it its new classes:

```csharp
OWLNamedIndividual vinsanto = new OWLNamedIndividual(new RDFResource(vrd + "vinsanto-2015"));
foreach (OWLInference inference in report.Inferences.Where(inference => inference.Axiom is OWLClassAssertion assertion
                                                                        && assertion.IndividualExpression.GetIRI().Equals(vinsanto.GetIRI())
                                                                        && assertion.ClassExpression.IsClass))
    Console.WriteLine($"{Short(((OWLClassAssertion)inference.Axiom).ClassExpression.GetIRI())} by {inference.RuleName}");
```

<div class="result" markdown="1">

```
vr:Wine by FactClassAssertionEntailment
http://www.w3.org/2002/07/owl#Thing by FactClassAssertionEntailment
vr:TuscanWine by FactClassAssertionEntailment
```

</div>

Every sweet wine is a wine: the Vin Santo now is one by an axiom of the ontology, not by a walk written in a query. `owl:Thing` is printed with its full IRI: it is the class of everything.

## Two phases

The rules come in two tiers, which the reasoner runs one after the other.

- The **Schema** rules deduce axioms about classes and properties from other such axioms: a subclass of a subclass is a subclass, the domain of a property holds for its subproperties. They run in rounds until a round finds nothing new. No rule deduces a class or property axiom from a fact, so this phase is closed once and for all before the facts are touched. The [Schema rules]({{ '/reasoning/schema-rules/' | relative_url }}) chapter lists them.
- The **Fact** rules deduce facts about individuals: class assertions, property assertions, same individuals. Each iteration works on the facts that the previous ones added, up to a cap. The SWRL rules of the ontology run with them. The [Fact rules]({{ '/reasoning/fact-rules/' | relative_url }}) chapter lists them.

The report tells how each phase went:

| Property | Says |
|---|---|
| `Inferences` | the deduced axioms, each an `OWLInference` with its `Axiom` and the `RuleName` that found it |
| `SchemaClosureRounds` | how many rounds the Schema phase took; never capped |
| `IterationsPerformed` | how many iterations the Fact phase took |
| `ReachedFixpoint` | `true` when the last Fact iteration found nothing new, `false` when the phase stopped at the cap |

```csharp
Console.WriteLine($"{report.Inferences.Count} inferences: {report.SchemaClosureRounds} Schema rounds, {report.IterationsPerformed} Fact iterations, fixpoint {report.ReachedFixpoint}");
foreach (IGrouping<string, OWLInference> rule in report.Inferences.GroupBy(inference => inference.RuleName).OrderByDescending(rule => rule.Count()).Take(5))
    Console.WriteLine($"{rule.Count(),4} {rule.Key}");
```

<div class="result" markdown="1">

```
399 inferences: 5 Schema rounds, 3 Fact iterations, fixpoint False
 174 SchemaDisjointClassesEntailment
  60 SchemaClassEntailment
  56 FactClassAssertionEntailment
  24 FactObjectPropertyChainEntailment
  19 FactSameIndividualEntailment
```

</div>

Most of the inferences are about the schema. The disjointness of the colours and of the top classes passes to their subclasses, one `DisjointClasses` axiom per pair. Each of the 15 classes gets four axioms that OWL 2 RL writes for every class: a subclass of itself, equivalent to itself, a subclass of `owl:Thing`, a superclass of `owl:Nothing`. The Fact phase stopped at its cap, which is the subject of the next section.

## Iterations and the fixpoint

`OWLReasonerOptions` sets how far the reasoner goes:

| Option | Default | Effect |
|---|---|---|
| `EnableIterativeReasoning` | `true` | `false` runs one Schema round and one Fact iteration |
| `MaxAllowedIterations` | `3` | the cap of the Fact phase |
| `ForceRLFixpointConvergence` | `false` | checks that the ontology is in [OWL 2 RL]({{ '/profiling/profiles/' | relative_url }}); if it is and the cap was left at its default, the Fact phase runs until it finds nothing new |

A Tuscan wine is a fact deduced from deduced facts. The rules of an iteration all read the ontology as the previous iteration left it: the first iteration gives each wine the subzone of its producer, through the first link of the `vr:comesFrom` chain, while transitivity closes `vr:partOf`; the second one climbs from the subzone to every area that contains it, Tuscany included; only the third can match the definition of `vr:TuscanWine`. The same ontology, reasoned with a growing cap:

```csharp
OWLClass tuscanWine = new OWLClass(new RDFResource(vr + "TuscanWine"));
foreach (uint cap in new uint[] { 1, 2, 3, 4 })
{
    OWLOntology fresh = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");
    OWLReasonerReport capped = await OWLReasoner.Default.ApplyToOntologyAsync(fresh, new OWLReasonerOptions { MaxAllowedIterations = cap });
    int tuscan = fresh.GetAssertionAxiomsOfType<OWLClassAssertion>().Count(assertion => assertion.ClassExpression.GetIRI().Equals(tuscanWine.GetIRI()));
    Console.WriteLine($"cap {cap}: {capped.IterationsPerformed} iterations, {capped.Inferences.Count} inferences, {tuscan} Tuscan wines, fixpoint {capped.ReachedFixpoint}");
}
```

<div class="result" markdown="1">

```
cap 1: 1 iterations, 358 inferences, 0 Tuscan wines, fixpoint False
cap 2: 2 iterations, 381 inferences, 0 Tuscan wines, fixpoint False
cap 3: 3 iterations, 399 inferences, 6 Tuscan wines, fixpoint False
cap 4: 4 iterations, 399 inferences, 6 Tuscan wines, fixpoint True
```

</div>

Three iterations, the default, find every Tuscan wine, yet the report cannot say so: the third iteration still found something, so the phase stopped at the cap with `ReachedFixpoint` at `false`. The fourth iteration finds nothing new and only then the reasoner knows that it is done. On an ontology of your own, `ReachedFixpoint` is the answer to whether the cap was enough.

`ForceRLFixpointConvergence` does the same without guessing a cap, on the ontologies where OWL 2 RL guarantees that the closure ends. The Vallerosa ontology is not one of them: its datatype `vr:abv` is outside OWL 2 RL ([Data properties and datatypes]({{ '/modeling/data-properties/' | relative_url }})), so the option keeps the default cap:

```csharp
OWLOntology forced = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");
OWLReasonerReport forcedReport = await OWLReasoner.Default.ApplyToOntologyAsync(forced, new OWLReasonerOptions { ForceRLFixpointConvergence = true });
Console.WriteLine($"{forcedReport.IterationsPerformed} iterations, fixpoint {forcedReport.ReachedFixpoint}");
```

<div class="result" markdown="1">

```
3 iterations, fixpoint False
```

</div>

## Choosing the rules

A reasoner with fewer rules does less work and answers a narrower question. Only the property chains, on a fresh copy of the ontology, with a cap high enough to climb every level:

```csharp
OWLOntology chainsOnly = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");
OWLReasoner chainReasoner = new OWLReasoner().AddRule(OWLEnums.OWLReasonerRules.FactObjectPropertyChainEntailment);
OWLReasonerReport chainReport = await chainReasoner.ApplyToOntologyAsync(chainsOnly, new OWLReasonerOptions { MaxAllowedIterations = 10 });
Console.WriteLine($"{chainReport.Inferences.Count} comesFrom links in {chainReport.IterationsPerformed} iterations, fixpoint {chainReport.ReachedFixpoint}");
```

<div class="result" markdown="1">

```
24 comesFrom links in 5 iterations, fixpoint True
```

</div>

Alone, the chain climbs one level at each iteration: the subzone of the producer, the valley, Tuscany, Italy, then an iteration that finds nothing. Four areas for each of the six wines make the same 24 links that the full reasoner finds, where transitivity shortens the climb; there is no class assertion and no hierarchy. A reasoner of your own fits when the ontology is large and the question is known.

## Following the reasoner

The reasoner reports its progress on `OWLEvents.OnInfo`, as the importer reports its warnings on `OWLEvents.OnWarning`: one message when each phase starts and ends, one when each rule runs, one when the inferences of a Fact iteration are merged. Each message starts with the time and the word `INFO`, separated by semicolons. The phases of a run:

```csharp
List<string> phases = new List<string>();
void CollectPhase(string message)
{
    string text = message.Split(';')[2];
    if (text.Contains("phase") || text.Contains("two-phase"))
        phases.Add(text);
}
OWLEvents.OnInfo += CollectPhase;
await OWLReasoner.Default.ApplyToOntologyAsync(await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx"));
OWLEvents.OnInfo -= CollectPhase;
phases.ForEach(Console.WriteLine);
```

<div class="result" markdown="1">

```
Launching two-phase reasoner on ontology 'https://vallerosa.example/ontology'...
Launching Schema phase (T-Box closure)...
Completed Schema phase in 5 round(s) => 287 inferences
Launching Fact phase (assertion/individual-level propagation and SWRL rules)...
Merging inferences after Fact-phase iteration 1...
Merging inferences after Fact-phase iteration 2...
Merging inferences after Fact-phase iteration 3...
Completed Fact phase in 3 iteration(s) => 112 inferences
Completed two-phase reasoner on ontology 'https://vallerosa.example/ontology' => 399 total inferences
```

</div>

The rules of a phase run in parallel, so their own messages come in no fixed order; the phase messages above always come in this one.
