# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

OWLSharp is a .NET library built atop [RDFSharp](https://github.com/mdesalvo/RDFSharp) for OWL2 ontology **modeling** (OWL2/XML), **reasoning** (44 RDFS/OWL2 entailment rules + SWRL rules) and **validation** (31 analysis rules for pitfalls/inconsistencies). Extensions for LinkedData ontologies live in the separate `OWLSharp.Extensions` repo.

## Commands

```bash
# Build (targets netstandard2.0 + net8.0 + net10.0 for OWLSharp, net10.0 for tests)
dotnet build -c Release

# Run full test suite (MSTest)
dotnet test -c Release

# Run a single test class
dotnet test --filter "FullyQualifiedName~OWLABoxHasSelfEntailmentTest"

# Run a single test method
dotnet test --filter "FullyQualifiedName~OWLABoxHasSelfEntailmentTest.ShouldEntailHasSelf"

# With coverage (as done in CI)
dotnet test -c Release --collect:"XPlat Code Coverage"
```

CI (`.github/workflows/linux.yml`, `windows.yml`) builds+tests on push to `main` on both Ubuntu and Windows, using .NET 10, then uploads coverage to Codecov.

Releases go out from a version tag: pushing `vX.Y.Z` triggers `.github/workflows/nuget-publish.yml`, which checks the tag against `<Version>` in `OWLSharp/OWLSharp.csproj`, builds, runs the full suite and pushes `.nupkg` + `.snupkg` to nuget.org via Trusted Publishing (no API key stored in the repository). Bump `<Version>` in both csproj before tagging.

## Architecture

### Rule dispatch pattern (Reasoner & Validator)

Both `OWLReasoner` (`Reasoner/OWLReasoner.cs`) and `OWLValidator` (`Validator/OWLValidator.cs`) work the same way and adding a rule to either touches **three places**:

1. An enum value in `OWLEnums.OWLReasonerRules` / `OWLEnums.OWLValidatorRules` (`OWLEnums.cs`), with the rule's logic documented in XML-doc as an `Antecedent -> Consequent` style comment, plus a `<para>W3C OWL2 RL/RDF: ...</para>` classification tag (or `OWLSharp extension` if there's no normative correspondent) and, for Reasoner rules, a `<para>Tier: TBox|ABox</para>` tag. **This enum XML-doc is the single source of truth for the classification** — rule classes themselves no longer duplicate it in their own doc-comments, to avoid the two copies drifting apart.
2. A rule class in `Reasoner/RuleSet/TBox/` or `Reasoner/RuleSet/ABox/` (matching the enum value's `TBox*`/`ABox*` prefix) / `Validator/RuleSet/`: an `internal static class` with a `rulename` constant (`nameof(...)` of the enum value) and a static `ExecuteRule(OWLOntology ontology, OWLKnowledgeContext knowledgeContext)` method returning `List<OWLInference>` / `List<OWLIssue>`. Namespace stays flat (`OWLSharp.Reasoner` / `OWLSharp.Validator`) regardless of the subfolder.
3. A `case` in the `Parallel.ForEach(owl2Rules, ...)` switch inside the shared `OWLReasoner.ExecuteRulesAsync` / a `case` inside `OWLValidator.ApplyToOntologyAsync` that calls it with `knowledgeContext.ForRule()` and stores the result in the registry dictionary keyed by rule name.

**Knowledge context**: `OWLKnowledgeContext` (`Ontology/OWLKnowledgeContext.cs`, internal) keeps what the rules learn about the ontology so that each fact is worked out once: T-Box views (equivalent classes, subclasses, superclasses and disjoint classes per structural key), all visits of one `OWLClassHierarchy` (in `OWLClassAxiomHelper.cs`, the class axioms gathered by the classes they relate, #185), every class or property that the T-Box declares or just names (`GetTBoxEntitiesOfType<T>()`: a rule never looks for its entities among the declarations, which OWL 2 does not require, #195), class assertions with intersections opened into their operands (cls-int2), also indexed by class, object property assertions oriented on their named property (inverse ones turned on copies) and data property assertions indexed by property, equality classes, the `DifferentIndividuals` axioms naming each individual (fillers count apart only when known to be different, `CheckContainsDifferentIndividuals`), all individuals, the classes each individual is asserted not to belong to, the literals denied to each individual for a data property (`GetDeniedLiterals`, from negative assertions and disjoint properties), every class expression the ontology names (nested ones included, so that a restriction written only inside another expression still gets its members), plus the nodes of `GetIndividualsOf`. `GetIndividualsOf` answers expressions depending on each other (strongly connected components of the T-Box, found by Tarjan) as a group, evaluated again until no member is added: the answer is the least fixpoint, independent of the order of the visit. The reasoner builds one per `ApplyToOntologyAsync` and calls `Refresh` after each merge (T-Box views survive unless T-Box axioms came in); the validator builds one on the frozen ontology. Each rule gets `ForRule()`: the shared knowledge with nodes of its own. A rule reads assertions and restrictions through it (`GetClassMembers`, `GetAssertedMembers`, `GetObjectAssertions`, `GetDataAssertions`, `GetClassExpressionsOfType`, ...) instead of scanning `ontology.GetAssertionAxiomsOfType<T>()` and the T-Box through its views (`GetTBoxView`, `GetSuperClassesView`, `GetDisjointClassesView`, `GetDisjointDataPropertiesView`): `ontology.GetSuperClassesOf` and its siblings read every class axiom again at each call; tests call `ExecuteRule(ontology, new OWLKnowledgeContext(ontology))`.

**Reasoner rules are classified into two tiers**, discerned at runtime directly from the enum value's own name (`rule.ToString().StartsWith("TBox"/"ABox")` — no separate list to keep in sync with the enum):
- **TBox tier**: T-Box -> T-Box rules, no individuals involved (e.g. `TBoxSubClassOfEntailment`).
- **ABox tier**: assertion/individual-level propagation rules (e.g. `ABoxClassAssertionEntailment`), plus SWRL rules (`ontology.Rules`, executed alongside ABox-tier rules via `SWRLRule.ApplyToOntologyAsync`).

`OWLReasoner.ApplyToOntologyAsync` runs these as two sequential phases: the **TBox phase** runs once, looping internally to a real (uncapped) fixpoint — no Reasoner rule derives a T-Box axiom from an A-Box fact, so this tier is acyclic with respect to the ABox tier and never needs revisiting once closed; the **ABox phase** then runs against the ontology whose T-Box is now closed under the existing iterative/capped loop (`OWLReasonerOptions.EnableIterativeReasoning`, `MaxAllowedIterations`, default 3, unless `OWLReasonerOptions.ForceRLFixpointConvergence` is opted into and the ontology is verified OWL2-RL-compliant, in which case the cap is relaxed to run to genuine convergence). Both phases deduplicate produced inferences against axioms already asserted in the ontology (per-axiom-type `HashSet<string>` of `GetXML()`).

`ApplyToOntologyAsync` returns `Task<OWLReasonerReport>` (`Inferences`, `IterationsPerformed`/`ReachedFixpoint` scoped to the ABox phase, `TBoxClosureRounds`) for the Reasoner and `Task<OWLValidatorReport>` (`Issues`, `IsConsistent` — true iff no `Error`-severity issue) for the Validator — mirroring the `OWLProfileReport` pattern already used by the Profiler (`Profiler/OWLProfiler.cs`).

### Entailment checker

`Ontology/Entailment/` answers whether the axioms of an `OWLEntailmentQuestion` follow from an ontology. `OWLEntailmentChecker` sits above reasoner and validator, which it receives in its constructor together with the question; `ApplyToOntologyAsync` works on copies and returns an `OWLEntailmentReport`. It proves by refutation: `OWLEntailmentTranslator` turns each axiom into goals and each goal into `OWLEntailmentRefutation`s, negations made of assertions on named or fresh individuals; a goal holds when every refutation makes the validator find a contradiction. The question is first looked up in the reasoned copy (the closure).

- **Soundness first**: what cannot be proven is reported in `UnprovenAxioms`, never guessed. Structural errors of the validator (OWL 2 DL simple roles, chains) are not contradictions: a new one must join `structuralErrorSuggestions`. SWRL rules and keys never fire on fresh individuals. Data properties have no arbitrary literal, so their axioms are answered from the closure.
- **Cost**: the T-Box views are shared by all refutations through `OWLKnowledgeContext.ForOntology`; each refutation takes from the closure only the assertions its individuals can reach.

### Proposal check

`Ontology/Proposal/` tells what the axioms proposed for an ontology (by an LLM of the caller, typically) would bring into it: `ontology.CheckProposalAsync(axioms, reasoner, validator, options, acceptValidAxioms)` returns an `OWLProposalReport` that puts each axiom in one of accepted, redundant (entailed already, through `OWLEntailmentChecker.ApplyToClosureAsync`), questionable (warnings only) or rejected (errors).

- **Nothing is incorporated while judging**: each axiom is judged against the ontology as it is, never against the axioms accepted before it, so the verdict does not depend on the order. What the accepted ones contradict among themselves goes in `JointIssues`. Only at the end, with `acceptValidAxioms` and no joint issue, the accepted axioms are declared to the ontology through `DeclareAxiom` (`OWLAxiomHelper`), the same dispatch by type with which the reasoner merges its inferences.
- **Cost**: one closure serves every attempt, assertions alone keep its T-Box and its views (`OWLKnowledgeContext.ForOntology`); the axioms are tried all together first, then by halves.

### SWRL engine

`Ontology/Rules/` implements SWRL: `SWRLAntecedent`/`SWRLConsequent` combine `SWRLAtom`s (`Atoms/`) and evaluate `SWRLBuiltIn`s (`BuiltIns/`, one file per built-in, e.g. `swrlb:greaterThan`, `swrlb:substring`). Antecedent evaluation builds and combines binding tables by calling directly into Mirella (RDFSharp's query engine) internals: `RDFTable`/`RDFTableRow`/`RDFTableColumn`.

Those RDFSharp types are `internal`: RDFSharp's `InternalsVisibleTo` grant (`RDFSharp/Properties/AssemblyInfo.cs` in the RDFSharp repo) opens them to both `OWLSharp` and `OWLSharp.Test`, so production SWRL code and its tests use `RDFTable*` directly. A change to their members in RDFSharp can break OWLSharp at build time.

### Ontology model & serialization

`OWLOntology` (`Ontology/OWLOntology.cs`) holds the T-BOX/A-BOX/R-BOX as typed axiom lists (`DeclarationAxioms`, `ClassAxioms`, `ObjectPropertyAxioms`, `DataPropertyAxioms`, `AssertionAxioms`, `AnnotationAxioms`, `Rules`, ...). Axiom subtypes are wired via `[XmlElement(typeof(...), ElementName="...")]` attributes directly on these list properties — the model classes are serialized as OWL2/XML through `System.Xml.Serialization`, driven by `OWLSerializer.cs` (internal). Reading an RDF graph into an ontology (the OWL2-to-RDF mapping, run backwards) is the job of `OWLOntologyLoader.cs` (internal, `LoadAsync`), behind the public `OWLOntology.FromRDFGraphAsync`; its tests are in `OWLOntologyLoaderTest`. Query-style access to axioms/expressions goes through extension-style static helpers (`OWLClassAxiomHelper`, `OWLAssertionAxiomHelper`, ...), e.g. `ontology.GetClassAxiomsOfType<T>()`, `ontology.GetAssertionAxiomsOfType<T>()`; SPARQL queries on an ontology through `OWLOntologyHelper`, imports through `OWLImportHelper`.

**Copies of axioms** (#171): `Declare*` add without looking for a copy, since a check per call made populating an ontology quadratic. Copies are dropped in one pass by `DeduplicateAsync(this OWLOntology)` (`Ontology/Axioms/OWLAxiomDeduplicator.cs`), public and called first by every read (`FromStreamAsync`, `OWLOntologyLoader.LoadAsync`), by `ImportAsync`, by reasoner, validator and profiler and by `ToRDFGraphAsync` and `ToStreamAsync`. Copies are axioms with the same OWL2/XML (`GetXML()`, cached); of a set of copies the asserted one stays, else the imported one, else the first inferred one; each aspect of knowledge is compacted in place and left untouched when clean. Copies written differently (operands of a set in another order, full or abbreviated IRIs) are a known limit.

**Literals are compared by value**: `GetValueLiteral(this OWLLiteral)` (`OWLExpressionHelper`, internal) gives the literal standing for all those denoting the same value (`"red"` and `"red"^^xsd:string`, `"5"^^xsd:byte` and `"5.0"^^xsd:decimal`), following the value spaces of the OWL 2 datatype map (`GetValueSpaceOfDatatype`). Rules and analyses compare through it, never through `GetLiteral()`, which keeps the literal as written.

`Ontology/Expressions/` mirrors the OWL2 class/property/individual/literal/data-range expression hierarchy (e.g. `ObjectHasSelf`, `ObjectHasValue`, restrictions); rule/analysis code pattern-matches on these expression types.

### W3C conformance suite

`OWLSharp.Test.W3C` runs the approved test cases of the OWL 2 Test Case Repository (verbatim copy in `Suites/owl2`, see `Suites/README.md`) against OWLSharp: one test method per area (profile, consistency, inconsistency, positive and negative entailment), limited to the cases of species DL under the Direct Semantics. The entailment areas go through `OWLEntailmentChecker`. `Baselines/owl2.txt` lists the known failures as `<area> <test IRI> <code> <reason>`: a listed check that fails is inconclusive, one that passes fails the run. Codes starting with `K` mark checks that are not run at all, because they overflow the stack or never finish and either would bring the test host down. CI runs only `OWLSharp.Test`: run the W3C suite with `dotnet test OWLSharp.Test.W3C -c Release`. After a fix, rerun only the test cases it concerns by naming their identifiers in `W3C_CASES`: `dotnet test OWLSharp.Test.W3C -c Release -e W3C_CASES="New-Feature-DisjointObjectProperties-001 WebOnt-disjointWith-001"`.

### Test project layout

`OWLSharp.Test` mirrors `OWLSharp`'s folder structure 1:1, including the Reasoner's `TBox`/`ABox` subfolders (e.g. `Reasoner/RuleSet/ABox/OWLABoxHasSelfEntailmentTest.cs` tests `Reasoner/RuleSet/ABox/OWLABoxHasSelfEntailment.cs`). It targets `net10.0` only (vs. the library's `netstandard2.0`/`net8.0`/`net10.0`) and depends on the `InternalsVisibleTo` grant from `OWLSharp/Properties/AssemblyInfo.cs` to reach internal rule/helper classes directly.
