---
title: Running the reasoner
permalink: /reasoning/reasoner/
tagline: Rules, options, iterations and the report
lede: The reasoner applies a set of rules to an ontology and adds to it the axioms that follow from what is written. It works in 2 phases, the class and property hierarchy first and the facts after; it returns a report of what it found and how.
---

> In the [Property paths](https://mdesalvo.github.io/RDFSharp/query/property-paths/) chapter of the RDFSharp manual, every query walked by hand the routes that the vocabulary implies: `rdfs:subClassOf*` to reach every wine and `vr:producedBy/vr:locatedIn/vr:partOf*` to reach every wine of Tuscany. The chapter ended on a promise: "a reasoner knows that every sweet wine is a wine, without you writing the walk". Here neither walk is written.
{: .story}

## The reasoner

| Member | What it does |
|---|---|
| `OWLReasoner.Default` | a reasoner with all the 44 rules of `OWLEnums.OWLReasonerRules` |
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

RDFVariable wine = new RDFVariable("?WINE");
RDFResource tuscanWineIRI = new RDFResource(vr + "TuscanWine");
RDFPattern isTuscanWine = new RDFPattern(wine, RDFVocabulary.RDF.TYPE, tuscanWineIRI);
RDFSelectQuery winesOfTuscany = new RDFSelectQuery()
    .AddPatternGroup(new RDFPatternGroup().AddPattern(isTuscanWine))
    .AddProjectionVariable(wine);

RDFSelectQueryResult before = await winesOfTuscany.ApplyToOntologyAsync(vallerosa);
Console.WriteLine($"before the reasoner: {before.SelectResultsCount}");
OWLReasonerReport report = await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa);
RDFSelectQueryResult after = await winesOfTuscany.ApplyToOntologyAsync(vallerosa);
Console.WriteLine($"after the reasoner: {after.SelectResultsCount}");
```

<div class="result" markdown="1">

```
before the reasoner: 0
after the reasoner: 6
```

</div>

The query has no path: one triple pattern, a wine typed `vr:TuscanWine`. Before the reasoner no wine of the file has that type. After it all 6 have it, because the ontology says what a Tuscan wine is and how a wine comes from an area ([Class axioms]({{ '/modeling/class-axioms/' | relative_url }}), [Object property axioms]({{ '/modeling/object-properties/' | relative_url }})). Passing a reasoner as the last argument of the query's `ApplyToOntologyAsync` runs it before the query.

The Vin Santo, typed `vr:SweetWine` in the catalog, shows the other promise. The report says which rules gave it its new classes:

```csharp
OWLNamedIndividual vinsanto = new RDFResource(vrd + "vinsanto-2015").ToEntity<OWLNamedIndividual>();
foreach (OWLInference inference in report.Inferences)
    if (inference.Axiom is OWLClassAssertion assertion)
    {
        bool isAboutVinsanto = assertion.IndividualExpression.GetIRI().Equals(vinsanto.GetIRI());
        bool hasNamedClass = assertion.ClassExpression.IsClass;
        if (isAboutVinsanto && hasNamedClass)
            Console.WriteLine($"{assertion.ClassExpression.GetIRI()} by {inference.RuleName}");
    }
```

<div class="result" markdown="1">

```
https://vallerosa.example/vocab#Wine by ABoxClassAssertionEntailment
http://www.w3.org/2002/07/owl#Thing by ABoxClassAssertionEntailment
https://vallerosa.example/vocab#TuscanWine by ABoxClassAssertionEntailment
```

</div>

Every sweet wine is a wine: the Vin Santo now is one by an axiom of the ontology, not by a walk written in a query. `owl:Thing` is the class of everything. The classes without a name are left out: the reasoner also writes that the Vin Santo belongs to the expressions in the definitions of the ontology.

## 2 phases

The rules come in 2 tiers, which the reasoner runs one after the other.

- The **TBox** rules deduce axioms about classes and properties from other such axioms: a subclass of a subclass is a subclass, the domain of a property holds for its subproperties. They run in rounds until a round finds nothing new. No rule deduces a class or property axiom from a fact, so this phase is closed once and for all before the facts are touched. The [TBox rules]({{ '/reasoning/tbox-rules/' | relative_url }}) chapter lists them.
- The **ABox** rules deduce facts about individuals: class assertions, property assertions, same individuals. Each iteration works on the facts that the previous ones added, up to a cap. The SWRL rules of the ontology run with them. The [ABox rules]({{ '/reasoning/abox-rules/' | relative_url }}) chapter lists them.

The report tells how each phase went:

| Property | Says |
|---|---|
| `Inferences` | the deduced axioms, each an `OWLInference` with its `Axiom` and the `RuleName` that found it |
| `TBoxClosureRounds` | how many rounds the TBox phase took; never capped |
| `IterationsPerformed` | how many iterations the ABox phase took |
| `ReachedFixpoint` | `true` when the last ABox iteration found nothing new, `false` when the phase stopped at the cap |

```csharp
Console.WriteLine($"inferences: {report.Inferences.Count}");
Console.WriteLine($"TBox rounds: {report.TBoxClosureRounds}");
Console.WriteLine($"ABox iterations: {report.IterationsPerformed}");
Console.WriteLine($"fixpoint: {report.ReachedFixpoint}");

foreach (IGrouping<string, OWLInference> rule in report.Inferences.GroupBy(inference => inference.RuleName))
    Console.WriteLine($"{rule.Key}: {rule.Count()}");
```

<div class="result" markdown="1">

```
inferences: 400
TBox rounds: 5
ABox iterations: 3
fixpoint: False
TBoxClassEntailment: 60
TBoxDisjointClassesEntailment: 174
TBoxObjectPropertyEntailment: 18
TBoxDataPropertyEntailment: 8
TBoxPropertyDomainEntailment: 13
TBoxPropertyRangeEntailment: 8
TBoxSubClassOfEntailment: 6
ABoxClassAssertionEntailment: 57
ABoxInverseObjectPropertiesEntailment: 6
ABoxObjectPropertyChainEntailment: 24
ABoxSameIndividualEntailment: 19
ABoxTransitiveObjectPropertyEntailment: 7
```

</div>

Most of the inferences are about the schema. The disjointness of the colours and of the top classes passes to their subclasses, one `DisjointClasses` axiom per pair. Each of the 15 classes gets 4 axioms that OWL 2 RL writes for every class: a subclass of itself, equivalent to itself, a subclass of `owl:Thing`, a superclass of `owl:Nothing`. The ABox phase stopped at its cap, which is the subject of the next section.

## Iterations and the fixpoint

`OWLReasonerOptions` sets how far the reasoner goes:

| Option | Default | Effect |
|---|---|---|
| `EnableIterativeReasoning` | `true` | `false` runs one TBox round and one ABox iteration |
| `MaxAllowedIterations` | `3` | the cap of the ABox phase |
| `ForceRLFixpointConvergence` | `false` | checks that the ontology is in [OWL 2 RL]({{ '/profiling/profiles/' | relative_url }}); if it is and the cap was left at its default, the ABox phase runs until it finds nothing new |

A Tuscan wine is a fact deduced from deduced facts. The rules of an iteration all read the ontology as the previous iteration left it: the first iteration gives each wine the subzone of its producer, through the first link of the `vr:comesFrom` chain, while transitivity closes `vr:partOf`; the second one climbs from the subzone to every area that contains it, Tuscany included; only the third can match the definition of `vr:TuscanWine`. The same ontology, reasoned with a growing cap:

```csharp
OWLClass tuscanWine = new RDFResource(vr + "TuscanWine").ToEntity<OWLClass>();
foreach (uint cap in new uint[] { 1, 2, 3, 4 })
{
    OWLOntology fresh = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");
    OWLReasonerOptions options = new OWLReasonerOptions { MaxAllowedIterations = cap };
    OWLReasonerReport cappedReport = await OWLReasoner.Default.ApplyToOntologyAsync(fresh, options);

    int tuscanWines = 0;
    foreach (OWLClassAssertion assertion in fresh.GetAssertionAxiomsOfType<OWLClassAssertion>())
        if (assertion.ClassExpression.GetIRI().Equals(tuscanWine.GetIRI()))
            tuscanWines++;

    Console.WriteLine($"cap {cap}: {tuscanWines} Tuscan wines, fixpoint {cappedReport.ReachedFixpoint}");
}
```

<div class="result" markdown="1">

```
cap 1: 0 Tuscan wines, fixpoint False
cap 2: 0 Tuscan wines, fixpoint False
cap 3: 6 Tuscan wines, fixpoint False
cap 4: 6 Tuscan wines, fixpoint True
```

</div>

3 iterations, the default, find every Tuscan wine, yet the report cannot say so: the third iteration still found something, so the phase stopped at the cap with `ReachedFixpoint` at `false`. The fourth iteration finds nothing new and only then the reasoner knows that it is done. On an ontology of your own, `ReachedFixpoint` is the answer to whether the cap was enough.

`ForceRLFixpointConvergence` does the same without guessing a cap, on the ontologies where OWL 2 RL guarantees that the closure ends. The Vallerosa ontology is not one of them: its datatype `vr:abv` is outside OWL 2 RL ([Data properties and datatypes]({{ '/modeling/data-properties/' | relative_url }})), so the option keeps the default cap:

```csharp
OWLOntology forced = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");
OWLReasonerOptions untilFixpoint = new OWLReasonerOptions { ForceRLFixpointConvergence = true };
OWLReasonerReport forcedReport = await OWLReasoner.Default.ApplyToOntologyAsync(forced, untilFixpoint);
Console.WriteLine($"iterations: {forcedReport.IterationsPerformed}");
Console.WriteLine($"fixpoint: {forcedReport.ReachedFixpoint}");
```

<div class="result" markdown="1">

```
iterations: 3
fixpoint: False
```

</div>

## Choosing the rules

A reasoner with fewer rules does less work and answers a narrower question. Only the property chains, on a fresh copy of the ontology, with a cap high enough to climb every level:

```csharp
OWLOntology chainsOnly = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");
OWLReasoner chainReasoner = new OWLReasoner()
    .AddRule(OWLEnums.OWLReasonerRules.ABoxObjectPropertyChainEntailment);
OWLReasonerOptions tenIterations = new OWLReasonerOptions { MaxAllowedIterations = 10 };

OWLReasonerReport chainReport = await chainReasoner.ApplyToOntologyAsync(chainsOnly, tenIterations);
Console.WriteLine($"comesFrom links: {chainReport.Inferences.Count}");
Console.WriteLine($"iterations: {chainReport.IterationsPerformed}");
Console.WriteLine($"fixpoint: {chainReport.ReachedFixpoint}");
```

<div class="result" markdown="1">

```
comesFrom links: 24
iterations: 5
fixpoint: True
```

</div>

Alone, the chain climbs one level at each iteration: the subzone of the producer, the valley, Tuscany, Italy, then an iteration that finds nothing. 4 areas for each of the 6 wines make the same 24 links that the full reasoner finds, where transitivity shortens the climb; there is no class assertion and no hierarchy. A reasoner of your own fits when the ontology is large and the question is known.

## Following the reasoner

The reasoner reports its progress on `OWLEvents.OnInfo`, as the importer reports its warnings on `OWLEvents.OnWarning`: one message when each phase starts and ends, one when each rule runs, one when the inferences of an ABox iteration are merged. Each message starts with the time and the word `INFO`, separated by semicolons. Any method that takes a string can listen, `Console.WriteLine` included:

<!-- pagecheck: sample -->
```csharp
OWLOntology followed = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

OWLEvents.OnInfo += Console.WriteLine;
await OWLReasoner.Default.ApplyToOntologyAsync(followed);
OWLEvents.OnInfo -= Console.WriteLine;
```

<div class="result" markdown="1" data-label="The messages of the phases">

```
2027-01-02T11:40:08Z;INFO;Launching two-phase reasoner on ontology 'https://vallerosa.example/ontology'...
2027-01-02T11:40:08Z;INFO;Launching TBox phase (T-Box closure)...
2027-01-02T11:40:08Z;INFO;Completed TBox phase in 5 round(s) => 287 inferences
2027-01-02T11:40:08Z;INFO;Launching ABox phase (assertion/individual-level propagation and SWRL rules)...
2027-01-02T11:40:08Z;INFO;Merging inferences after ABox-phase iteration 1...
2027-01-02T11:40:08Z;INFO;Merging inferences after ABox-phase iteration 2...
2027-01-02T11:40:08Z;INFO;Merging inferences after ABox-phase iteration 3...
2027-01-02T11:40:08Z;INFO;Completed ABox phase in 3 iteration(s) => 113 inferences
2027-01-02T11:40:08Z;INFO;Completed two-phase reasoner on ontology 'https://vallerosa.example/ontology' => 400 total inferences
```

</div>

These are the messages of the phases, which always come in this order. Among them the program prints 2 more for each rule, when it starts and when it ends: the rules of a phase run in parallel, so theirs come in no fixed order.
