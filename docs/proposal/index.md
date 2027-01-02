---
title: Checking proposed axioms
permalink: /proposal/
eyebrow: Proposal
tagline: What would happen if we wrote this too?
lede: A language model, a colleague or a script suggests axioms that the ontology does not have. OWLSharp tells what each of them would bring before any of them comes in, whoever they come from.
---

> The cooperative lets a language model read the leaflets of its wineries and suggest what the ontology is missing. Some suggestions are good, some are known already, some are plain wrong and all of them sound sure of themselves. The ontology has the means to tell them apart.
{: .story}

## Judging a proposal

The model stays on your side: OWLSharp starts from the `List<OWLAxiom>` that you build from its answer. Here are 6 suggestions, 2 about classes and 4 about wines:

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Proposer;
using OWLSharp.Reasoner;
using OWLSharp.Validator;
using RDFSharp.Model;
using RDFSharp.Query;

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");
OWLClass redWine = new RDFResource(vr + "RedWine").ToEntity<OWLClass>();
OWLClass whiteWine = new RDFResource(vr + "WhiteWine").ToEntity<OWLClass>();
OWLClass sweetWine = new RDFResource(vr + "SweetWine").ToEntity<OWLClass>();
OWLClass passito = new RDFResource(vr + "Passito").ToEntity<OWLClass>();
OWLClass palePink = new RDFResource(vr + "PalePink").ToEntity<OWLClass>();
OWLClass roseWine = new RDFResource(vr + "RoseWine").ToEntity<OWLClass>();
OWLObjectProperty comesFrom = new RDFResource(vr + "comesFrom").ToEntity<OWLObjectProperty>();
OWLObjectProperty producedBy = new RDFResource(vr + "producedBy").ToEntity<OWLObjectProperty>();
OWLNamedIndividual rosso = new RDFResource(vrd + "rosso-2021").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual bianco = new RDFResource(vrd + "bianco-2023").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual vinsanto = new RDFResource(vrd + "vinsanto-2015").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual poggioAlto = new RDFResource(vrd + "poggio-alto").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual tuscany = new RDFResource(vrd + "tuscany").ToEntity<OWLNamedIndividual>();

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

// The rosé planned for next year: no bottle of it yet
vallerosa.DeclareEntity(palePink);
vallerosa.DeclareClassAxiom(new OWLSubClassOf(palePink, roseWine));

// Each suggested axiom, with the sentence of the model it was built from
Dictionary<OWLAxiom, string> suggestions = new Dictionary<OWLAxiom, string>
{
    [new OWLSubClassOf(passito, sweetWine)] = "a passito is a sweet wine",
    [new OWLSubClassOf(palePink, redWine)] = "a pale pink is a red wine",
    [new OWLObjectPropertyAssertion(comesFrom, rosso, tuscany)] = "the Rosso comes from Tuscany",
    [new OWLClassAssertion(redWine, bianco)] = "the Bianco is a red wine",
    [new OWLObjectPropertyAssertion(producedBy, poggioAlto, rosso)] = "Poggio Alto is produced by the Rosso",
    [new OWLClassAssertion(whiteWine, vinsanto)] = "the Vin Santo is a white wine"
};
List<OWLAxiom> proposal = suggestions.Keys.ToList();
OWLProposalReport report = await vallerosa.CheckProposalAsync(proposal, OWLReasoner.Default, OWLValidator.Default);

foreach (OWLAxiom axiom in report.AcceptedAxioms)
    Console.WriteLine($"accepted      {suggestions[axiom]}");
foreach (OWLAxiom axiom in report.RedundantAxioms)
    Console.WriteLine($"redundant     {suggestions[axiom]}");
foreach (OWLProposalFinding finding in report.QuestionableAxioms)
    Console.WriteLine($"questionable  {suggestions[finding.Axiom]}");
foreach (OWLProposalFinding finding in report.RejectedAxioms)
    Console.WriteLine($"rejected      {suggestions[finding.Axiom]}");
```

<div class="result" markdown="1">

```
accepted      a passito is a sweet wine
accepted      the Vin Santo is a white wine
redundant     the Rosso comes from Tuscany
questionable  a pale pink is a red wine
rejected      the Bianco is a red wine
rejected      Poggio Alto is produced by the Rosso
```

</div>

Every axiom of the proposal goes in one place of the report:

| Property of the report | Holds |
|---|---|
| `AcceptedAxioms` | the axioms that bring no issue |
| `RedundantAxioms` | those that already follow from the ontology, as the [entailment checker]({{ '/entailment/' | relative_url }}) proves |
| `QuestionableAxioms` | those that bring only warnings, each with its `Issues`: the ones to show to a person |
| `RejectedAxioms` | those that bring at least one error, each with its `Issues` |
| `JointIssues` | what the accepted axioms bring only when they come in all together |
| `IsOntologyConsistent` | `false` when the ontology contradicts itself already: no axiom is judged then and the other properties stay empty |

The pale pink shows why a warning deserves a look. The ontology knows it as a rosé: a class that is red and rosé at once contradicts nothing, it just can never have a member. OWL2 allows it, whoever suggested it hardly meant it. The winery produced by its own wine is the direction mistake of [Running the validator]({{ '/validation/validator/' | relative_url }}): nothing written contradicts it, the contradiction comes out because the reasoner runs before the validator.

An issue names the rule that found it, so a rejection can go back to the model as a reason to think again:

```csharp
OWLProposalFinding firstRejection = report.RejectedAxioms[0];
Console.WriteLine($"{suggestions[firstRejection.Axiom]}: {firstRejection.Issues[0].RuleName}");
```

<div class="result" markdown="1">

```
the Bianco is a red wine: DisjointClassesAnalysis
```

</div>

## Accepted is not true

An accepted axiom is one that the ontology cannot object to. The ontology says that the 3 colours exclude each other and never says what a sweet wine looks like, so it has nothing against a white Vin Santo and would have nothing against a red one either. The more an ontology states with disjoint classes, domains, ranges and functional properties, the more a wrong suggestion runs into. Where it states nothing, the last word belongs to a person.

An IRI that the model made up is not an error: OWL2 takes it as a new entity. Check the names against the declared entities before you build the axioms.

## Nothing comes in by itself

`CheckProposalAsync` works on copies: unless you ask otherwise, the ontology keeps its axioms and gains no inference. Each axiom is judged against the ontology as it is, not against the axioms accepted before it. The order does not matter and a wrong suggestion that nobody can object to does not turn down the right ones that come after it.

2 suggestions can then be fine one by one and impossible together. Ask about the 2 colours of the Vin Santo in one proposal:

```csharp
OWLClassAssertion whiteVinsanto = new OWLClassAssertion(whiteWine, vinsanto);
OWLClassAssertion redVinsanto = new OWLClassAssertion(redWine, vinsanto);
List<OWLAxiom> bothColours = new List<OWLAxiom> { whiteVinsanto, redVinsanto };

OWLProposalReport coloursReport = await vallerosa.CheckProposalAsync(bothColours, OWLReasoner.Default, OWLValidator.Default);
Console.WriteLine($"accepted: {coloursReport.AcceptedAxioms.Count}");
Console.WriteLine($"fine together: {coloursReport.JointIssues.Count == 0}");
```

<div class="result" markdown="1">

```
accepted: 2
fine together: False
```

</div>

When `JointIssues` is empty, all of the accepted axioms can be declared. When it is not, somebody has to choose: declare the one you trust and check the others again, this time against an ontology that knows it.

```csharp
vallerosa.DeclareAssertionAxiom(whiteVinsanto);
List<OWLAxiom> otherColour = new List<OWLAxiom> { redVinsanto };

OWLProposalReport otherColourReport = await vallerosa.CheckProposalAsync(otherColour, OWLReasoner.Default, OWLValidator.Default);
Console.WriteLine($"rejected now: {otherColourReport.RejectedAxioms.Count}");
```

<div class="result" markdown="1">

```
rejected now: 1
```

</div>

## Letting the accepted ones in

With `acceptValidAxioms` at `true` the accepted axioms are declared for you, each where its type belongs. All the others stay out, the questionable ones included. No inference comes in either:

```csharp
OWLOntology enriched = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");
OWLSubClassOf sweetPassito = new OWLSubClassOf(passito, sweetWine);
OWLClassAssertion redBianco = new OWLClassAssertion(redWine, bianco);
List<OWLAxiom> rightAndWrong = new List<OWLAxiom> { sweetPassito, redBianco };

await enriched.CheckProposalAsync(rightAndWrong, OWLReasoner.Default, OWLValidator.Default, acceptValidAxioms: true);
Console.WriteLine($"sweet passito is in: {enriched.CheckHasClassAxiom(sweetPassito)}");
Console.WriteLine($"red Bianco is in: {enriched.CheckHasAssertionAxiom(redBianco)}");

await enriched.CheckProposalAsync(bothColours, OWLReasoner.Default, OWLValidator.Default, acceptValidAxioms: true);
Console.WriteLine($"white Vin Santo is in: {enriched.CheckHasAssertionAxiom(whiteVinsanto)}");
Console.WriteLine($"red Vin Santo is in: {enriched.CheckHasAssertionAxiom(redVinsanto)}");
```

<div class="result" markdown="1">

```
sweet passito is in: True
red Bianco is in: False
white Vin Santo is in: False
red Vin Santo is in: False
```

</div>

The 2 colours are accepted one by one and impossible together, so neither comes in: when `JointIssues` is not empty the ontology stays as it was and the choice is yours.

## The rules of the ontology take part

The [SWRL rules]({{ '/reasoning/swrl-rules/' | relative_url }}) of the ontology fire during the check. The sommelier has one: what goes with grilled steak is a red wine. A model that suggests the Bianco for the steak triggers it:

```csharp
OWLObjectProperty pairsWith = new RDFResource(vr + "pairsWith").ToEntity<OWLObjectProperty>();
OWLNamedIndividual grilledSteak = new RDFResource(vrd + "grilled-steak").ToEntity<OWLNamedIndividual>();
SWRLVariableArgument wineVariable = new SWRLVariableArgument(new RDFVariable("?wine"));
SWRLIndividualArgument steakArgument = new SWRLIndividualArgument(grilledSteak.GetIRI());

// pairsWith(?wine, grilled-steak) -> RedWine(?wine)
vallerosa.DeclareRule(new SWRLRule(
    new RDFPlainLiteral("SteakWine"),
    new RDFPlainLiteral("What pairs with grilled steak is a red wine"),
    new SWRLAntecedent { Atoms = { new SWRLObjectPropertyAtom(pairsWith, wineVariable, steakArgument) } },
    new SWRLConsequent { Atoms = { new SWRLClassAtom(redWine, wineVariable) } }));

List<OWLAxiom> pairings = new List<OWLAxiom>
{
    new OWLObjectPropertyAssertion(pairsWith, rosso, grilledSteak),
    new OWLObjectPropertyAssertion(pairsWith, bianco, grilledSteak)
};
OWLProposalReport pairingsReport = await vallerosa.CheckProposalAsync(pairings, OWLReasoner.Default, OWLValidator.Default);
Console.WriteLine($"accepted: {pairingsReport.AcceptedAxioms.Count}");
Console.WriteLine($"rejected: {pairingsReport.RejectedAxioms.Count}");
```

<div class="result" markdown="1">

```
accepted: 1
rejected: 1
```

</div>

The proposal itself holds axioms only: a rule is not an axiom, so it cannot be proposed.

## How deep to look

```csharp
OWLReasoner lightReasoner = new OWLReasoner()
    .AddRule(OWLEnums.OWLReasonerRules.TBoxSubClassOfEntailment)
    .AddRule(OWLEnums.OWLReasonerRules.ABoxClassAssertionEntailment);
OWLValidator lightValidator = new OWLValidator()
    .AddRule(OWLEnums.OWLValidatorRules.DisjointClassesAnalysis);

OWLProposalReport lightReport = await vallerosa.CheckProposalAsync(proposal, lightReasoner, lightValidator);
foreach (OWLProposalFinding finding in lightReport.RejectedAxioms)
    Console.WriteLine($"rejected      {suggestions[finding.Axiom]}");
```

<div class="result" markdown="1">

```
rejected      the Bianco is a red wine
```

</div>

The reasoner and the validator are yours to choose, with no default behind your back: `OWLReasoner.Default` and `OWLValidator.Default` are there when you want every rule. Fewer rules find fewer contradictions, so they accept more: this light check knows nothing of domains and lets the winery produced by a wine through. The `reasonerOptions` parameter takes the options of the [reasoner]({{ '/reasoning/reasoner/' | relative_url }}). Without it the reasoner runs until it finds nothing new, unless the ontology has SWRL rules, which keep the default cap of 3 iterations.

What follows from the ontology is worked out once, then the whole proposal is tried in one go: when it brings no issue the check ends there. Otherwise the axioms to blame are searched for by halves. One proposal of many axioms costs much less than as many proposals.
