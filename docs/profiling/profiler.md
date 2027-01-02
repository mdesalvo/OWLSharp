---
title: Checking profiles
permalink: /profiling/profiler/
tagline: Check one profile or all 3 and read the violations
lede: The profiler checks the axioms of an ontology against the grammar of a profile and lists, for each axiom that does not fit, what is wrong and what to do about it.
---

> In [Running the reasoner]({{ '/reasoning/reasoner/' | relative_url }}), `ForceRLFixpointConvergence` had no effect on the Vallerosa ontology because the ontology is not in OWL 2 RL. Here the profiler says why and what it takes to get it in.
{: .story}

## The profiler

| Member | What it does |
|---|---|
| `ontology.CheckProfileAsync(profile)` | checks the ontology against one of `OWLEnums.OWLProfiles.EL`, `QL`, `RL` and returns an `OWLProfileReport` |
| `ontology.CheckProfilesAsync()` | checks all 3 and returns a dictionary of reports, keyed by profile |
| `OWLProfileReport.IsCompliant` | `true` when there is no violation |
| `OWLProfileReport.Violations` | the `OWLProfileViolation` list: `Profile`, `RuleName`, `Description` with the offending axiom, `Suggestion` |

The profiler leaves the inferred axioms out: a profile is a property of what was written, so an ontology keeps its profile after the reasoner, although some deductions of the reasoner (every class a subclass of `owl:Thing`, for one) would not fit the grammar. `ToString()` of a violation gives it in one line.

## The 2 RL violations

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Profiler;
using OWLSharp.Reasoner;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

OWLProfileReport rl = await vallerosa.CheckProfileAsync(OWLEnums.OWLProfiles.RL);
foreach (OWLProfileViolation violation in rl.Violations)
{
    Console.WriteLine(violation.RuleName);
    Console.WriteLine($"    {violation.Suggestion}");
}
```

<div class="result" markdown="1">

```
RL.Datatype
    Use one of the datatypes admitted by the RL profile (e.g. xsd:string, xsd:integer, xsd:boolean, xsd:double...)
RL.DataRange
    Remove or rewrite this construct using only Datatype or DataIntersectionOf
```

</div>

The `Description` of each violation says what does not fit and gives the OWL2/XML of the axiom: the range of `vr:alcohol` for the first, the definition of `vr:abv` for the second. OWL 2 RL admits a fixed list of datatypes ([OWL 2 Profiles, 4.2.1](https://www.w3.org/TR/owl2-profiles/#Entities_3)) and `vr:abv`, a datatype of the cooperative, is not in it. Nor does RL admit the facets that define it: a data range can only be a datatype or an intersection of datatypes.

## Into RL

The cooperative can keep `vr:abv` for the [validator]({{ '/validation/' | relative_url }}) and still give the reasoner an RL ontology: a copy without the range and the definition is in the profile; asked to converge, the reasoner runs to the real fixpoint:

```csharp
RDFResource alcoholIRI = new RDFResource("https://vallerosa.example/vocab#alcohol");

// The same ontology without the range of vr:alcohol and the definition of vr:abv
OWLOntology forRules = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");
foreach (OWLDataPropertyRange range in forRules.GetDataPropertyAxiomsOfType<OWLDataPropertyRange>())
    if (range.DataProperty.GetIRI().Equals(alcoholIRI))
        forRules.DataPropertyAxioms.Remove(range);
forRules.DatatypeDefinitionAxioms.Clear();

OWLProfileReport written = await forRules.CheckProfileAsync(OWLEnums.OWLProfiles.RL);
Console.WriteLine($"RL compliant: {written.IsCompliant}");

OWLReasonerOptions untilFixpoint = new OWLReasonerOptions { ForceRLFixpointConvergence = true };
OWLReasonerReport report = await OWLReasoner.Default.ApplyToOntologyAsync(forRules, untilFixpoint);
Console.WriteLine($"iterations: {report.IterationsPerformed}");
Console.WriteLine($"fixpoint: {report.ReachedFixpoint}");

OWLProfileReport reasoned = await forRules.CheckProfileAsync(OWLEnums.OWLProfiles.RL);
Console.WriteLine($"RL compliant after the reasoner: {reasoned.IsCompliant}");
```

<div class="result" markdown="1">

```
RL compliant: True
iterations: 4
fixpoint: True
RL compliant after the reasoner: True
```

</div>

The reasoner no longer needs a cap chosen by hand: on an RL ontology the closure of the rules ends, so it goes on until an iteration finds nothing. The last line is the profiler leaving the inferences out: the reasoned ontology is still the RL ontology that was written.

## All 3 profiles

`CheckProfilesAsync` is the way to see at once where an ontology stands. On the copy:

```csharp
foreach (KeyValuePair<OWLEnums.OWLProfiles, OWLProfileReport> profile in await forRules.CheckProfilesAsync())
    Console.WriteLine($"{profile.Key}: {profile.Value.Violations.Count} violations");
```

<div class="result" markdown="1">

```
EL: 10 violations
QL: 23 violations
RL: 0 violations
```

</div>

2 violations less in each profile than for the whole ontology in [OWL2 profiles]({{ '/profiling/profiles/' | relative_url }}): the range of `vr:alcohol` and the definition of `vr:abv` were outside all 3. EL and QL still refuse the constructs that the ontology uses on purpose.
