---
title: Working with inferences
permalink: /reasoning/inferences/
tagline: Read the inferences, keep them in the ontology or leave them out of the file
lede: After the reasoner, the ontology holds two kinds of axioms, the ones that were written and the ones that were deduced. Each deduced axiom carries a flag, which decides what the files, the graphs and the tools do with it.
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

## One run, two kinds of axioms

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

List<OWLAxiom> Axioms(OWLOntology ontology)
    => ontology.DeclarationAxioms.Cast<OWLAxiom>().Concat(ontology.ClassAxioms).Concat(ontology.ObjectPropertyAxioms)
               .Concat(ontology.DataPropertyAxioms).Concat(ontology.DatatypeDefinitionAxioms).Concat(ontology.KeyAxioms)
               .Concat(ontology.AssertionAxioms).Concat(ontology.AnnotationAxioms).ToList();

Console.WriteLine($"{Axioms(vallerosa).Count} axioms written");
OWLReasonerReport report = await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa, new OWLReasonerOptions { MaxAllowedIterations = 4 });
Console.WriteLine($"{Axioms(vallerosa).Count} axioms, {Axioms(vallerosa).Count(axiom => axiom.IsInference)} of them inferred, {report.Inferences.Count} in the report");

OWLReasonerReport again = await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa, new OWLReasonerOptions { MaxAllowedIterations = 4 });
Console.WriteLine($"a second run finds {again.Inferences.Count}");
```

<div class="result" markdown="1">

```
268 axioms written
667 axioms, 399 of them inferred, 399 in the report
a second run finds 0
```

</div>

The axioms with `IsInference` are exactly those of the report: since the reasoner merges every inference of the run, also when the Fact phase stops at its cap, the report and the ontology agree. A second run finds nothing new because the reasoner leaves out every deduction that the ontology already holds.

## Inferences in the files

The flag lives in memory. A file has no place for it: OWL2/XML, like every syntax of OWL2, writes an axiom without saying where it came from. An ontology saved with its inferences and read back has the same axioms, all of them asserted:

```csharp
await vallerosa.ToFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-reasoned.owx");
OWLOntology reread = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-reasoned.owx");
Console.WriteLine($"with inferences: {Axioms(reread).Count} axioms read back, {Axioms(reread).Count(axiom => axiom.IsInference)} inferred");

await vallerosa.ToFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-asserted.owx", includeInferences: false);
OWLOntology asserted = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-asserted.owx");
Console.WriteLine($"without inferences: {Axioms(asserted).Count} axioms read back");

Console.WriteLine($"graph: {(await vallerosa.ToRDFGraphAsync()).TriplesCount} triples with inferences, {(await vallerosa.ToRDFGraphAsync(false)).TriplesCount} without");
```

<div class="result" markdown="1">

```
with inferences: 667 axioms read back, 0 inferred
without inferences: 268 axioms read back
graph: 835 triples with inferences, 364 without
```

</div>

Two habits follow. The file that people edit is written with `includeInferences: false`, so that it keeps only what someone decided; the reasoner runs again after each load. A file with the inferences is a product for whoever wants the answers without running a reasoner, such as a SPARQL endpoint or a shop that reads schema.org: it is rebuilt from the asserted file, never edited.

## Taking the inferences out

Since the reasoner never removes an axiom, an inference outlives the facts it came from. If the catalog corrects a fact, the deductions made from the old fact are still in the ontology until someone takes them out. The flag makes that one line per axiom list:

```csharp
vallerosa.ClassAxioms.RemoveAll(axiom => axiom.IsInference);
vallerosa.ObjectPropertyAxioms.RemoveAll(axiom => axiom.IsInference);
vallerosa.DataPropertyAxioms.RemoveAll(axiom => axiom.IsInference);
vallerosa.AssertionAxioms.RemoveAll(axiom => axiom.IsInference);
vallerosa.AnnotationAxioms.RemoveAll(axiom => axiom.IsInference);
Console.WriteLine($"{Axioms(vallerosa).Count} axioms after taking the inferences out");
```

<div class="result" markdown="1">

```
268 axioms after taking the inferences out
```

</div>

The ontology is back to what was written, ready for the correction and for a new run of the reasoner.
