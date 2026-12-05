# W3C test suites

Verbatim copies of the official W3C test suites that `OWLSharp.Test.W3C` runs. Do not edit these files: update them by copying a newer snapshot of the source below.

| Folder | Source | Snapshot |
|---|---|---|
| `owl2/approved`, `owl2/extracredit`, `owl2/proposed` | [OWL 2 Test Case Repository](https://www.w3.org/2009/owl-test-cases), archived at [www.w3.org/2009/11/owl-test](https://www.w3.org/2009/11/owl-test/) | 2009-11-18 |

[OWL 2 Conformance](https://www.w3.org/TR/owl2-conformance/) defines the test case format and points to the OWL 2 Test Case Repository. The repository lived as a wiki at `owl.semanticweb.org`, which is now offline: W3C keeps the archive above, which holds the wiki's RDF/XML exports. No later W3C copy exists. The last Wayback Machine capture of the wiki export (2016-07-03) has the same 355 approved test cases, plus 4 cases that never got a status.

Each status folder holds one export per query, all in RDF/XML with the [OWL 2 test ontology](https://www.w3.org/2007/OWL/testOntology) vocabulary:

| File | Test cases |
|---|---|
| `all.rdf` | every test case of that status |
| `type-consistency.rdf`, `type-inconsistency.rdf`, `type-positive-entailment.rdf`, `type-negative-entailment.rdf` | by test type |
| `profile-EL.rdf`, `profile-QL.rdf`, `profile-RL.rdf`, `syntax-dl.rdf` | by profile or species of the premise ontology |
| `semantics-direct.rdf` | applicable under the Direct Semantics |
| `RL-RDF-rules-tests.rdf` | the OWL 2 RL/RDF rules tests (empty in every status) |

The ontologies of a test case are not separate files: they are string literals of its manifest entry (`test:rdfXmlPremiseOntology`, `test:fsConclusionOntology` and so on), in RDF/XML or in the Functional-Style syntax. `test:normativeSyntax` names the one that is authoritative when a case carries both.

| Status | Test cases | Consistency | Inconsistency | Positive entailment | Negative entailment |
|---|---|---|---|---|---|
| Approved | 355 | 237 | 118 | 143 | 9 |
| Extracredit | 19 | 15 | 4 | 10 | 2 |
| Proposed | 86 | 81 | 5 | 53 | 12 |

A test case can have several types: every approved one is also a profile identification test. The repository has no syntax tests.

Left out of the copy: the top-level exports of the archive (the same queries over every status together with 29 cases that have no status), its `Makefile` (a `wget` of the defunct wiki) and the directory listings.

`.gitattributes` keeps every file byte for byte: the ontologies are literals inside the manifests, so line endings are part of the test data.

License: [LICENSE-owl-tests.md](LICENSE-owl-tests.md) (W3C test suite licenses).
