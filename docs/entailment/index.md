---
title: Asking the ontology
permalink: /entailment/
eyebrow: Entailment
tagline: Does this follow from what we wrote?
lede: The reasoner writes what its rules deduce and the validator finds what contradicts itself. The entailment checker puts the 2 to work on a question of yours and answers whether an axiom follows from the ontology, also when no rule would ever write it.
---

> A shop calls the cooperative: "a customer is allergic to something in white wines, can you promise that the Rosso di Vallerosa is not one of them?" The ontology knows the answer, since the colours are disjoint. Yet nobody wrote it in the catalog and the reasoner does not write it either.
{: .story}

## What the reasoner does not write

```csharp
using OWLSharp;
using OWLSharp.Entailer;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using OWLSharp.Validator;
using RDFSharp.Model;

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");
OWLClass whiteWine = new RDFResource(vr + "WhiteWine").ToEntity<OWLClass>();
OWLNamedIndividual rosso = new RDFResource(vrd + "rosso-2021").ToEntity<OWLNamedIndividual>();
OWLClassAssertion rossoIsNotWhite = new OWLClassAssertion(new OWLObjectComplementOf(whiteWine), rosso);

OWLOntology reasoned = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");
await OWLReasoner.Default.ApplyToOntologyAsync(reasoned);
Console.WriteLine($"written by the reasoner: {reasoned.CheckHasAssertionAxiom(rossoIsNotWhite)}");
```

<div class="result" markdown="1">

```
written by the reasoner: False
```

</div>

This is no gap in the rules. Everything that the Rosso is not, every union it belongs to, every minimum it reaches: the consequences of an ontology have no end, so a reasoner writes the useful ones and stops. For the others there is a question to ask:

```csharp
OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

OWLEntailmentQuestion question = new OWLEntailmentQuestion(rossoIsNotWhite);
OWLEntailmentChecker checker = new OWLEntailmentChecker(OWLReasoner.Default, OWLValidator.Default, question);
OWLEntailmentReport report = await checker.ApplyToOntologyAsync(vallerosa);
Console.WriteLine($"follows from the ontology: {report.IsEntailed}");
```

<div class="result" markdown="1">

```
follows from the ontology: True
```

</div>

## How it finds the answer

The checker argues by contradiction. It supposes the opposite of the axiom, here that the Rosso is a white wine; it lets the reasoner draw the consequences and the validator look at them. A wine both red and white is the mistake of [A bad import]({{ '/validation/bad-import/' | relative_url }}): the opposite cannot be true, so the axiom is. All of this happens on copies: the ontology you pass stays as it is, with no inference added.

| Member | What it does |
|---|---|
| `new OWLEntailmentQuestion(axiom)` | asks whether an axiom follows; a `List<OWLAxiom>` asks whether all of its axioms do |
| `new OWLEntailmentChecker(reasoner, validator, question)` | a checker that answers the question with the rules of that reasoner and of that validator |
| `ApplyToOntologyAsync(ontology, options)` | answers about an ontology and returns an `OWLEntailmentReport`; `options` are those of the [reasoner]({{ '/reasoning/reasoner/' | relative_url }}) and are optional |

| Property of the report | Says |
|---|---|
| `IsEntailed` | `true` when every axiom of the question was proven |
| `UnprovenAxioms` | the axioms that were not |
| `IsOntologyConsistent` | `false` when the ontology contradicts itself, which makes every axiom follow |

Without options the reasoner runs here until it finds nothing new, unless the ontology has SWRL rules: those keep the default cap of 3 iterations, because a built-in can compute new values forever.

## No, or nobody knows

`IsEntailed` at `true` is a proof. At `false` it says that no proof was found, which is not the same as the opposite being true. To tell the 2 apart, ask the opposite too. Of the 2 functions below, the first asks whether some axioms follow; the second asks about a wine and a class, then about the opposite. The cooperative tries them on 3 promises that it might make:

```csharp
async Task<bool> FollowsAsync(params OWLAxiom[] axioms)
{
    OWLEntailmentQuestion axiomsQuestion = new OWLEntailmentQuestion(axioms.ToList());
    OWLEntailmentChecker axiomsChecker = new OWLEntailmentChecker(OWLReasoner.Default, OWLValidator.Default, axiomsQuestion);
    OWLEntailmentReport axiomsReport = await axiomsChecker.ApplyToOntologyAsync(vallerosa);
    return axiomsReport.IsEntailed;
}

async Task<string> IsMemberAsync(OWLNamedIndividual bottle, OWLClass wineClass)
{
    OWLClassAssertion promise = new OWLClassAssertion(wineClass, bottle);
    if (await FollowsAsync(promise))
        return "yes";

    OWLClassAssertion opposite = new OWLClassAssertion(new OWLObjectComplementOf(wineClass), bottle);
    if (await FollowsAsync(opposite))
        return "no";

    return "nobody knows";
}

OWLClass redWine = new RDFResource(vr + "RedWine").ToEntity<OWLClass>();
OWLClass organicWine = new RDFResource(vr + "OrganicWine").ToEntity<OWLClass>();
OWLNamedIndividual bianco = new RDFResource(vrd + "bianco-2023").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual rosato = new RDFResource(vrd + "rosato-2024").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual vinsanto = new RDFResource(vrd + "vinsanto-2015").ToEntity<OWLNamedIndividual>();

Console.WriteLine($"Is the Bianco delle Crete organic? {await IsMemberAsync(bianco, organicWine)}");
Console.WriteLine($"Is the Rosa di Valle organic? {await IsMemberAsync(rosato, organicWine)}");
Console.WriteLine($"Is the Vin Santo a red wine? {await IsMemberAsync(vinsanto, redWine)}");
```

<div class="result" markdown="1">

```
Is the Bianco delle Crete organic? yes
Is the Rosa di Valle organic? no
Is the Vin Santo a red wine? nobody knows
```

</div>

The Rosa di Valle has `vr:organic` at `false` and the property is functional, so it cannot also be `true`, which the definition of `vr:OrganicWine` asks: a real no. The Vin Santo is typed `vr:SweetWine` and the ontology never says that a sweet wine has no colour. Red sweet wines exist, so the honest answer is that nobody knows. If the cooperative wants a no, this is where it learns that an axiom is missing.

A `false` can also mean that the proof is out of reach: the checker knows what the rules of its reasoner and its validator know. With fewer rules it proves less, never something wrong.

## Questions about the vocabulary

The axiom can be about classes and properties, with no wine in sight. The checker supposes an arbitrary individual that breaks it. Before telling the shops what the catalog guarantees, the cooperative asks whether it does:

```csharp
OWLClass wine = new RDFResource(vr + "Wine").ToEntity<OWLClass>();
OWLClass tuscanWine = new RDFResource(vr + "TuscanWine").ToEntity<OWLClass>();
OWLObjectProperty producedBy = new RDFResource(vr + "producedBy").ToEntity<OWLObjectProperty>();
OWLObjectProperty produces = new RDFResource(vr + "produces").ToEntity<OWLObjectProperty>();
OWLObjectProperty locatedIn = new RDFResource(vr + "locatedIn").ToEntity<OWLObjectProperty>();
OWLObjectProperty partOf = new RDFResource(vr + "partOf").ToEntity<OWLObjectProperty>();
OWLNamedIndividual valleRosa = new RDFResource(vrd + "valle-rosa").ToEntity<OWLNamedIndividual>();

// What is made by a producer located in an area of the Rose Valley
OWLObjectHasValue areaOfTheValley = new OWLObjectHasValue(partOf, valleRosa);
OWLObjectSomeValuesFrom locatedInTheValley = new OWLObjectSomeValuesFrom(locatedIn, areaOfTheValley);
OWLObjectSomeValuesFrom madeInTheValley = new OWLObjectSomeValuesFrom(producedBy, locatedInTheValley);

OWLObjectMaxCardinality atMostOneProducer = new OWLObjectMaxCardinality(producedBy, 1);
OWLObjectMinCardinality atLeastOneProducer = new OWLObjectMinCardinality(producedBy, 1);

Dictionary<string, OWLAxiom> guarantees = new Dictionary<string, OWLAxiom>
{
    ["whatever is made in the valley is a Tuscan wine"] = new OWLSubClassOf(madeInTheValley, tuscanWine),
    ["no wine has 2 producers"] = new OWLSubClassOf(wine, atMostOneProducer),
    ["a wine belongs to one producer only"] = new OWLInverseFunctionalObjectProperty(produces),
    ["every wine has a producer"] = new OWLSubClassOf(wine, atLeastOneProducer)
};
foreach (KeyValuePair<string, OWLAxiom> guarantee in guarantees)
    Console.WriteLine($"{guarantee.Key}: {await FollowsAsync(guarantee.Value)}");
```

<div class="result" markdown="1">

```
whatever is made in the valley is a Tuscan wine: True
no wine has 2 producers: True
a wine belongs to one producer only: True
every wine has a producer: False
```

</div>

The first answer holds for wines that do not exist yet: any future producer of the valley makes Tuscan wines, by the chain of [Object property axioms]({{ '/modeling/object-properties/' | relative_url }}). The third reads a functional property from its inverse. The last one is the missing producer of the bad import, seen from the other side: the ontology allows one producer at most and never asks for one at least.

## Somebody, whoever it is

Some questions are about individuals without a name: "is there an organic wine made by a member of the cooperative?" An anonymous individual in the question stands for somebody and the axioms that share it are about the same one, so they go in one question:

```csharp
OWLObjectProperty memberOf = new RDFResource(vr + "memberOf").ToEntity<OWLObjectProperty>();
OWLObjectProperty pairsWith = new RDFResource(vr + "pairsWith").ToEntity<OWLObjectProperty>();
OWLNamedIndividual cooperative = new RDFResource(vrd + "vallerosa").ToEntity<OWLNamedIndividual>();
OWLAnonymousIndividual someWine = new OWLAnonymousIndividual("someWine");
OWLAnonymousIndividual someProducer = new OWLAnonymousIndividual("someProducer");
OWLAnonymousIndividual someDish = new OWLAnonymousIndividual("someDish");

// Somebody who is a member makes some wine, which is organic
bool hasOrganicWine = await FollowsAsync(
    new OWLClassAssertion(organicWine, someWine),
    new OWLObjectPropertyAssertion(producedBy, someWine, someProducer),
    new OWLObjectPropertyAssertion(memberOf, someProducer, cooperative));
Console.WriteLine($"an organic wine made by a member: {hasOrganicWine}");

bool hasDish = await FollowsAsync(new OWLObjectPropertyAssertion(pairsWith, rosso, someDish));
Console.WriteLine($"a dish for the Rosso: {hasDish}");
```

<div class="result" markdown="1">

```
an organic wine made by a member: True
a dish for the Rosso: False
```

</div>

The anonymous individuals of one question must form a tree, as OWL 2 DL asks: 2 of them related in a ring are reported among the unproven axioms.

## A test suite for the ontology

The best use of the checker comes after the first answer. The guarantees above are what the cooperative counts on: put in one question, they tell after every change whether the ontology still keeps them. Someone tidies up the vocabulary and drops the chains of `vr:comesFrom`, which look like a detail:

```csharp
Dictionary<OWLAxiom, string> promises = new Dictionary<OWLAxiom, string>
{
    [rossoIsNotWhite] = "the Rosso is not a white wine",
    [new OWLClassAssertion(tuscanWine, rosso)] = "the Rosso is a Tuscan wine",
    [new OWLSubClassOf(madeInTheValley, tuscanWine)] = "whatever is made in the valley is a Tuscan wine",
    [new OWLSubClassOf(wine, atMostOneProducer)] = "no wine has 2 producers"
};
OWLEntailmentQuestion promisesQuestion = new OWLEntailmentQuestion(promises.Keys.ToList());
OWLEntailmentChecker promisesChecker = new OWLEntailmentChecker(OWLReasoner.Default, OWLValidator.Default, promisesQuestion);

OWLEntailmentReport before = await promisesChecker.ApplyToOntologyAsync(vallerosa);
Console.WriteLine($"all kept before: {before.IsEntailed}");

// The same ontology without its chains
OWLOntology tidied = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");
tidied.ObjectPropertyAxioms.RemoveAll(axiom => axiom is OWLSubObjectPropertyOf);

OWLEntailmentReport after = await promisesChecker.ApplyToOntologyAsync(tidied);
Console.WriteLine($"all kept after: {after.IsEntailed}");
Console.WriteLine($"consistent after: {after.IsOntologyConsistent}");
foreach (OWLAxiom brokenPromise in after.UnprovenAxioms)
    Console.WriteLine($"broken: {promises[brokenPromise]}");
```

<div class="result" markdown="1">

```
all kept before: True
all kept after: False
consistent after: True
broken: the Rosso is a Tuscan wine
broken: whatever is made in the valley is a Tuscan wine
```

</div>

The ontology is still consistent: nothing in it is wrong, 2 promises are gone. The validator looks for contradictions and finds none, while a unit test that asserts `IsEntailed` fails at once and names what broke.

One answer needs care. An ontology that contradicts itself entails everything, the true and the absurd, so the report keeps the 2 cases apart:

```csharp
OWLOntology contradictory = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");
contradictory.DeclareAssertionAxiom(new OWLClassAssertion(whiteWine, rosso));

OWLEntailmentReport contradictoryReport = await promisesChecker.ApplyToOntologyAsync(contradictory);
Console.WriteLine($"entailed: {contradictoryReport.IsEntailed}");
Console.WriteLine($"consistent: {contradictoryReport.IsOntologyConsistent}");
```

<div class="result" markdown="1">

```
entailed: True
consistent: False
```

</div>

A test checks both.

## What can be asked

| Axioms | How they are proven |
|---|---|
| assertions, class axioms, object property axioms, `HasKey` on object properties | by contradiction |
| `DataPropertyDomain` | by contradiction, from the domains that the ontology knows |
| `DataPropertyRange` | by comparing the integer datatypes, such as `xsd:byte` within `xsd:short`; other ranges only when the reasoner writes them |
| the other data property axioms | from the hierarchy of data properties that the reasoner completes |
| declarations, annotations, datatype definitions, `HasKey` on data properties | only when the ontology states them |

Each question costs one run of the reasoner and of the validator on the whole ontology, then a smaller one for each axiom to prove, which takes in only the individuals that the axiom can reach. Many axioms in one question cost much less than as many questions. To list the members of a class, the reasoner and a query remain the right tools.
