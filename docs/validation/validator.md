---
title: Running the validator
permalink: /validation/validator/
tagline: Rules, severities and the report, to tell whether the ontology is consistent
lede: The validator applies a set of analysis rules to an ontology and reports each problem it finds as an issue with a severity. An ontology with no issue of severity Error is consistent.
---

> In [Individuals and assertions]({{ '/modeling/assertions/' | relative_url }}) and [ABox rules]({{ '/reasoning/abox-rules/' | relative_url }}) a wine with 2 producers was either a merger of 2 names or a contradiction. The validator is what tells the contradiction.
{: .story}

## The validator

| Member | What it does |
|---|---|
| `OWLValidator.Default` | a validator with all the 31 rules of `OWLEnums.OWLValidatorRules` |
| `new OWLValidator().AddRule(rule)` | a validator with the rules you choose; `AddRule` returns the validator |
| `Rules` | the rules that the validator applies |
| `ApplyToOntologyAsync(ontology)` | applies the rules and returns an `OWLValidatorReport`; the ontology is not changed |

| Report and issue | Says |
|---|---|
| `OWLValidatorReport.Issues` | the `OWLIssue` list |
| `OWLValidatorReport.IsConsistent` | `true` when no issue has severity `Error` |
| `OWLIssue.Severity` | `Error` for a contradiction, `Warning` for a pitfall that is legal but probably wrong |
| `OWLIssue.RuleName`, `Description`, `Suggestion` | the rule that found it, what it found, what to do; `ToString()` gives the 3 in one line |

As with the reasoner, `OWLValidator.Default` is shared by the whole program: a set of your own starts from `new OWLValidator()`. The [Analysis rules]({{ '/validation/analysis-rules/' | relative_url }}) chapter lists the rules.

## The Vallerosa ontology

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using OWLSharp.Validator;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

OWLValidatorReport asWritten = await OWLValidator.Default.ApplyToOntologyAsync(vallerosa);
Console.WriteLine($"consistent: {asWritten.IsConsistent}");
Console.WriteLine($"issues: {asWritten.Issues.Count}");
```

<div class="result" markdown="1">

```
consistent: True
issues: 0
```

</div>

The ontology contradicts itself nowhere: the alcohol of every wine is inside `vr:abv`, no wine has 2 colours, no winery is a wine.

## Validate after reasoning

The validator does not reason. Its rules read the axioms that the ontology holds, so a contradiction that only follows from them stays hidden until the reasoner writes the consequence down. An order record gets the direction of `vr:producedBy` wrong, with the winery as subject:

```csharp
RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");
OWLObjectProperty producedBy = new RDFResource(vr + "producedBy").ToEntity<OWLObjectProperty>();
OWLNamedIndividual poggioAlto = new RDFResource(vrd + "poggio-alto").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual rosso2021 = new RDFResource(vrd + "rosso-2021").ToEntity<OWLNamedIndividual>();
OWLObjectPropertyAssertion wrongDirection = new OWLObjectPropertyAssertion(producedBy, poggioAlto, rosso2021);
vallerosa.DeclareAssertionAxiom(wrongDirection);

OWLValidatorReport before = await OWLValidator.Default.ApplyToOntologyAsync(vallerosa);
Console.WriteLine($"consistent before the reasoner: {before.IsConsistent}");

OWLReasonerOptions fourIterations = new OWLReasonerOptions { MaxAllowedIterations = 4 };
await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa, fourIterations);

OWLValidatorReport after = await OWLValidator.Default.ApplyToOntologyAsync(vallerosa);
Console.WriteLine($"consistent after the reasoner: {after.IsConsistent}");

List<OWLIssue> errors = after.Issues.Where(issue => issue.Severity == OWLEnums.OWLIssueSeverity.Error).ToList();
Console.WriteLine($"errors: {errors.Count}");
foreach (string ruleName in errors.Select(error => error.RuleName).Distinct())
    Console.WriteLine($"    {ruleName}");
```

<div class="result" markdown="1">

```
consistent before the reasoner: True
consistent after the reasoner: False
errors: 7
    DisjointClassesAnalysis
```

</div>

The domain of `vr:producedBy` is `vr:Wine` and its range is `vr:Producer`: the reasoner makes Poggio Alto a wine and the Vallerosa Red a producer. Both were already of the other kind, which is disjoint, so every pair of disjoint classes that each of them now straddles is an error, the pair of top classes and those of their subclasses. Before the reasoner the validator had nothing to compare. The habit follows: reason first, then validate.
