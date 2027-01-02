---
title: Working with inferences
permalink: /reasoning/inferences/
tagline: Read the inferences, keep them in the ontology or leave them out of the file
lede: After the reasoner, the ontology holds 2 kinds of axioms, the ones that were written and the ones that were deduced. Each deduced axiom carries a flag, which decides what the files, the graphs and the tools do with it.
---

> The [Ontologies and formats]({{ '/modeling/ontologies/' | relative_url }}) chapter promised to show when the `includeInferences` argument of the writers matters; [Views]({{ '/modeling/views/' | relative_url }}) promised to tell an inferred axiom from an asserted one. Both answers are here.
{: .story}

## Where the inferences are

| Place | What it holds |
|---|---|
| `OWLReasonerReport.Inferences` | the axioms deduced by one run, each with the `RuleName` that found it |
| the axiom lists of the ontology | the same axioms, merged in by the reasoner, with `IsInference` set to `true` |
| `ToFileAsync`, `ToStreamAsync`, `ToRDFGraphAsync` | write the inferences unless their `includeInferences` argument is `false` |
| helpers, views, SPARQL on the ontology, the [validator]({{ '/validation/' | relative_url }}) | see the inferences like any other axiom |
| the [profiler]({{ '/profiling/' | relative_url }}) | leaves them out: a profile is a property of what was written |

The reasoner only adds: it never takes an axiom out of the ontology, its own inferences included.

## One run, 2 kinds of axioms

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

Console.WriteLine($"assertions written: {vallerosa.AssertionAxioms.Count}");

OWLReasonerOptions fourIterations = new OWLReasonerOptions { MaxAllowedIterations = 4 };
OWLReasonerReport report = await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa, fourIterations);
Console.WriteLine($"assertions after the reasoner: {vallerosa.AssertionAxioms.Count}");
Console.WriteLine($"inferred among them: {vallerosa.AssertionAxioms.Count(assertion => assertion.IsInference)}");
Console.WriteLine($"inferences of every kind: {report.Inferences.Count}");

OWLReasonerReport secondReport = await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa, fourIterations);
Console.WriteLine($"inferences of a second run: {secondReport.Inferences.Count}");
```

<div class="result" markdown="1">

```
assertions written: 77
assertions after the reasoner: 190
inferred among them: 113
inferences of every kind: 400
inferences of a second run: 0
```

</div>

The inferences that are not assertions are axioms about classes and properties, in the other lists of the ontology. All together, the axioms with `IsInference` are exactly those of the report: since the reasoner merges every inference of the run, also when the ABox phase stops at its cap, the report and the ontology agree. A second run finds nothing new because the reasoner leaves out every deduction that the ontology already holds.

## Inferences in the files

The flag lives in memory. A file has no place for it: OWL2/XML, like every syntax of OWL2, writes an axiom without saying where it came from. An ontology saved with its inferences and read back has the same axioms, all of them asserted:

```csharp
await vallerosa.ToFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-reasoned.owx");
OWLOntology reread = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-reasoned.owx");
Console.WriteLine($"assertions with the inferences: {reread.AssertionAxioms.Count}");
Console.WriteLine($"inferred among them: {reread.AssertionAxioms.Count(assertion => assertion.IsInference)}");

await vallerosa.ToFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-asserted.owx", includeInferences: false);
OWLOntology asserted = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-asserted.owx");
Console.WriteLine($"assertions without the inferences: {asserted.AssertionAxioms.Count}");

RDFGraph fullGraph = await vallerosa.ToRDFGraphAsync();
RDFGraph assertedGraph = await vallerosa.ToRDFGraphAsync(includeInferences: false);
Console.WriteLine($"triples with the inferences: {fullGraph.TriplesCount}");
Console.WriteLine($"triples without the inferences: {assertedGraph.TriplesCount}");
```

<div class="result" markdown="1">

```
assertions with the inferences: 190
inferred among them: 0
assertions without the inferences: 77
triples with the inferences: 836
triples without the inferences: 364
```

</div>

2 habits follow. The file that people edit is written with `includeInferences: false`, so that it keeps only what someone decided; the reasoner runs again after each load. A file with the inferences is a product for whoever wants the answers without running a reasoner, such as a SPARQL endpoint or a shop that reads schema.org: it is rebuilt from the asserted file, never edited.

## Taking the inferences out

Since the reasoner never removes an axiom, an inference outlives the facts it came from. If the catalog corrects a fact, the deductions made from the old fact are still in the ontology until someone takes them out. The flag makes that one line per axiom list:

```csharp
vallerosa.ClassAxioms.RemoveAll(axiom => axiom.IsInference);
vallerosa.ObjectPropertyAxioms.RemoveAll(axiom => axiom.IsInference);
vallerosa.DataPropertyAxioms.RemoveAll(axiom => axiom.IsInference);
vallerosa.AssertionAxioms.RemoveAll(axiom => axiom.IsInference);
vallerosa.AnnotationAxioms.RemoveAll(axiom => axiom.IsInference);
Console.WriteLine($"assertions left: {vallerosa.AssertionAxioms.Count}");
```

<div class="result" markdown="1">

```
assertions left: 77
```

</div>

The ontology is back to what was written, ready for the correction and for a new run of the reasoner.

## What is not among the inferences

An axiom that the reasoner did not write may still follow from the ontology. The colours are disjoint, so a red wine is not a white one, yet no rule writes what each wine is not. To know whether one axiom follows, searching the inferences is not enough: [Asking the ontology]({{ '/entailment/' | relative_url }}) is the chapter for that question.
