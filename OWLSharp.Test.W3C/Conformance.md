# OWLSharp conformance to the W3C test suite

Run of December 7, 2026 on branch `main` with `OWLSharp.Test.W3C`, against the approved test cases of the [OWL 2 Test Case Repository](https://www.w3.org/2009/owl-test-cases) of species DL under the Direct Semantics. A check is either passing or listed in the baseline (`Baselines/owl2.txt`) with the code of its cause. See [AtGlance.md](AtGlance.md) for the summary gauges.

| Gauge | Areas | Checks | Pass | Baselined | Pass rate |
| --- | --- | --- | --- | --- | --- |
| Profiler | Profile identification | 266 | 197 | 69 | 74.1% |
| Reasoner | Positive entailment, Negative entailment | 84 | 34 | 50 | 40.5% |
| Validator | Consistency, Inconsistency | 266 | 172 | 94 | 64.7% |
| **All** | | **616** | **403** | **213** | **65.4%** |

A test case of several types is checked once in each of its areas. Codes starting with R are defects of RDFSharp, with L, P and E of OWLSharp, with N enhancements of OWLSharp; S checks are out of the reach of a rule reasoner (no tableau), M and V depend on the manifest, X and T on the runner, K checks are not run.

## Profiler

OWLSharp passes 197 of the 266 checks of the profiler (74.1%).

| Area | Checks | Pass | Baselined |
| --- | --- | --- | --- |
| Profile identification | 266 | 197 | 69 |

| Code | Cause | Checks |
| --- | --- | --- |
| R1 | relative IRIs of RDF/XML, mdesalvo/RDFSharp#467 | 13 |
| R2 | namespace prefix with a dot, mdesalvo/RDFSharp#468 | 4 |
| R3 | rdf:XMLLiteral with several elements, mdesalvo/RDFSharp#469 | 2 |
| R4 | namespace prefix declared through a DTD entity, mdesalvo/RDFSharp#470 | 2 |
| L3 | no owl:Ontology header, by design | 1 |
| P1 | ClassAssertion in the EL and RL profilers, #145 | 35 |
| P2 | HasKey in the RL profiler, #146 | 2 |
| P3 | anonymous individuals in the EL and QL profilers, #162 | 6 |
| M1 | the manifest contradicts the OWL 2 Profiles specification | 3 |
| V1 | a blank owl:oneOf without rdf:type owl:Class, to verify against Mapping Table 13 | 1 |

### Profile identification

| Test | Status | Cause |
| --- | --- | --- |
| WebOnt-I5.5-005 | Baselined | L3 |
| functionality-clash | Baselined | M1 |
| New-Feature-ReflexiveProperty-001 | Baselined | M1 |
| WebOnt-I4.6-004 | Baselined | M1 |
| bnode2somevaluesfrom | Baselined | P1 |
| consistent-integer-filler | Baselined | P1 |
| Datatype-Float-Discrete-001 | Baselined | P1 |
| DisjointClasses-001 | Baselined | P1 |
| DisjointClasses-003 | Baselined | P1 |
| Inconsistent Byte Filler | Baselined | P1 |
| inconsistent-integer-filler | Baselined | P1 |
| New-Feature-BottomDataProperty-001 | Baselined | P1 |
| New-Feature-BottomObjectProperty-001 | Baselined | P1 |
| New-Feature-DataQCR-001 | Baselined | P1 |
| New-Feature-Keys-007 | Baselined | P1 |
| New-Feature-ObjectQCR-001 | Baselined | P1 |
| New-Feature-ObjectQCR-002 | Baselined | P1 |
| New-Feature-Rational-001 | Baselined | P1 |
| New-Feature-Rational-002 | Baselined | P1 |
| New-Feature-Rational-003 | Baselined | P1 |
| New-Feature-SelfRestriction-001 | Baselined | P1 |
| New-Feature-SelfRestriction-002 | Baselined | P1 |
| New-Feature-TopObjectProperty-001 | Baselined | P1 |
| somevaluesfrom2bnode | Baselined | P1 |
| WebOnt-allValuesFrom-001 | Baselined | P1 |
| WebOnt-allValuesFrom-002 | Baselined | P1 |
| WebOnt-disjointWith-001 | Baselined | P1 |
| WebOnt-equivalentClass-001 | Baselined | P1 |
| WebOnt-equivalentProperty-001 | Baselined | P1 |
| WebOnt-equivalentProperty-004 | Baselined | P1 |
| WebOnt-I5.8-010 | Baselined | P1 |
| WebOnt-maxCardinality-001 | Baselined | P1 |
| WebOnt-miscellaneous-102 | Baselined | P1 |
| WebOnt-miscellaneous-103 | Baselined | P1 |
| WebOnt-miscellaneous-302-Direct | Baselined | P1 |
| WebOnt-oneOf-004 | Baselined | P1 |
| WebOnt-Ontology-001 | Baselined | P1 |
| WebOnt-Restriction-001 | Baselined | P1 |
| WebOnt-Restriction-002 | Baselined | P1 |
| New-Feature-Keys-001 | Baselined | P2 |
| New-Feature-Keys-002 | Baselined | P2 |
| WebOnt-AnnotationProperty-002 | Baselined | P3 |
| WebOnt-I5.3-006 | Baselined | P3 |
| WebOnt-I5.3-008 | Baselined | P3 |
| WebOnt-I5.3-010 | Baselined | P3 |
| WebOnt-I5.3-011 | Baselined | P3 |
| WebOnt-miscellaneous-204 | Baselined | P3 |
| WebOnt-description-logic-601 | Baselined | R1 |
| WebOnt-description-logic-603 | Baselined | R1 |
| WebOnt-description-logic-604 | Baselined | R1 |
| WebOnt-description-logic-605 | Baselined | R1 |
| WebOnt-description-logic-616 | Baselined | R1 |
| WebOnt-description-logic-617 | Baselined | R1 |
| WebOnt-description-logic-641 | Baselined | R1 |
| WebOnt-description-logic-643 | Baselined | R1 |
| WebOnt-description-logic-644 | Baselined | R1 |
| WebOnt-description-logic-646 | Baselined | R1 |
| WebOnt-description-logic-661 | Baselined | R1 |
| WebOnt-description-logic-665 | Baselined | R1 |
| WebOnt-description-logic-667 | Baselined | R1 |
| owl2-rl-anonymous-individual | Baselined | R2 |
| owl2-rl-rules-fp-differentFrom | Baselined | R2 |
| owl2-rl-rules-ifp-differentFrom | Baselined | R2 |
| owl2-rl-valid-mincard | Baselined | R2 |
| WebOnt-miscellaneous-202 | Baselined | R3 |
| WebOnt-miscellaneous-203 | Baselined | R3 |
| WebOnt-miscellaneous-001 | Baselined | R4 |
| WebOnt-miscellaneous-002 | Baselined | R4 |
| owl2-rl-valid-oneof | Baselined | V1 |
| chain2trans1 | Pass |  |
| Consistent Datatype restrictions with Different Types | Pass |  |
| Consistent owl:real range with DataOneOf | Pass |  |
| Consistent-but-all-unsat | Pass |  |
| consistent-dataproperty-disjointness | Pass |  |
| Consistent-dateTime | Pass |  |
| Contradicting datatype Restrictions | Pass |  |
| Contradicting-dateTime-restrictions | Pass |  |
| Datatype-DataComplementOf-001 | Pass |  |
| datatype-restriction-min-max-inconsistency | Pass |  |
| Different types in Datatype Restrictions and Complement | Pass |  |
| DisjointClasses-002 | Pass |  |
| FS2RDF-different-individuals-2-ar | Pass |  |
| FS2RDF-different-individuals-3-ar | Pass |  |
| FS2RDF-no-builtin-prefixes-ar | Pass |  |
| FS2RDF-same-individual-2-ar | Pass |  |
| Inconsistent Data Complement with the Restrictions | Pass |  |
| Inconsistent Disjoint Dataproperties | Pass |  |
| inconsistent_datatypes | Pass |  |
| Minus Infinity is not in owl:real | Pass |  |
| New-Feature-AnnotationAnnotations-001 | Pass |  |
| New-Feature-AsymmetricProperty-001 | Pass |  |
| New-Feature-AxiomAnnotations-001 | Pass |  |
| New-Feature-DisjointDataProperties-001 | Pass |  |
| New-Feature-DisjointDataProperties-002 | Pass |  |
| New-Feature-DisjointObjectProperties-001 | Pass |  |
| New-Feature-DisjointObjectProperties-002 | Pass |  |
| New-Feature-DisjointUnion-001 | Pass |  |
| New-Feature-IrreflexiveProperty-001 | Pass |  |
| New-Feature-Keys-003 | Pass |  |
| New-Feature-Keys-004 | Pass |  |
| New-Feature-Keys-005 | Pass |  |
| New-Feature-Keys-006 | Pass |  |
| New-Feature-NegativeDataPropertyAssertion-001 | Pass |  |
| New-Feature-NegativeObjectPropertyAssertion-001 | Pass |  |
| New-Feature-ObjectPropertyChain-001 | Pass |  |
| New-Feature-ObjectPropertyChain-BJP-003 | Pass |  |
| New-Feature-ObjectPropertyChain-BJP-004 | Pass |  |
| one=two | Pass |  |
| owl2-rl-invalid-leftside-allvaluesfrom | Pass |  |
| owl2-rl-invalid-leftside-maxcard | Pass |  |
| owl2-rl-invalid-oneof | Pass |  |
| owl2-rl-invalid-owlreal | Pass |  |
| owl2-rl-invalid-rightside-somevaluesfrom | Pass |  |
| owl2-rl-invalid-rightside-unionof | Pass |  |
| owl2-rl-invalid-unionof | Pass |  |
| owl2-rl-valid-rightside-allvaluesfrom | Pass |  |
| Plus and Minus Zero are Distinct | Pass |  |
| Plus and Minus Zero Integer | Pass |  |
| Qualified-cardinality-boolean | Pass |  |
| string-integer-clash | Pass |  |
| WebOnt-AnnotationProperty-003 | Pass |  |
| WebOnt-AnnotationProperty-004 | Pass |  |
| WebOnt-backwardCompatibleWith-002 | Pass |  |
| WebOnt-cardinality-001 | Pass |  |
| WebOnt-cardinality-002 | Pass |  |
| WebOnt-cardinality-003 | Pass |  |
| WebOnt-cardinality-004 | Pass |  |
| WebOnt-description-logic-001 | Pass |  |
| WebOnt-description-logic-002 | Pass |  |
| WebOnt-description-logic-003 | Pass |  |
| WebOnt-description-logic-004 | Pass |  |
| WebOnt-description-logic-005 | Pass |  |
| WebOnt-description-logic-006 | Pass |  |
| WebOnt-description-logic-007 | Pass |  |
| WebOnt-description-logic-008 | Pass |  |
| WebOnt-description-logic-009 | Pass |  |
| WebOnt-description-logic-010 | Pass |  |
| WebOnt-description-logic-011 | Pass |  |
| WebOnt-description-logic-012 | Pass |  |
| WebOnt-description-logic-013 | Pass |  |
| WebOnt-description-logic-014 | Pass |  |
| WebOnt-description-logic-015 | Pass |  |
| WebOnt-description-logic-016 | Pass |  |
| WebOnt-description-logic-017 | Pass |  |
| WebOnt-description-logic-018 | Pass |  |
| WebOnt-description-logic-019 | Pass |  |
| WebOnt-description-logic-020 | Pass |  |
| WebOnt-description-logic-021 | Pass |  |
| WebOnt-description-logic-022 | Pass |  |
| WebOnt-description-logic-023 | Pass |  |
| WebOnt-description-logic-024 | Pass |  |
| WebOnt-description-logic-025 | Pass |  |
| WebOnt-description-logic-026 | Pass |  |
| WebOnt-description-logic-027 | Pass |  |
| WebOnt-description-logic-028 | Pass |  |
| WebOnt-description-logic-029 | Pass |  |
| WebOnt-description-logic-030 | Pass |  |
| WebOnt-description-logic-031 | Pass |  |
| WebOnt-description-logic-032 | Pass |  |
| WebOnt-description-logic-033 | Pass |  |
| WebOnt-description-logic-034 | Pass |  |
| WebOnt-description-logic-035 | Pass |  |
| WebOnt-description-logic-040 | Pass |  |
| WebOnt-description-logic-101 | Pass |  |
| WebOnt-description-logic-102 | Pass |  |
| WebOnt-description-logic-103 | Pass |  |
| WebOnt-description-logic-104 | Pass |  |
| WebOnt-description-logic-105 | Pass |  |
| WebOnt-description-logic-106 | Pass |  |
| WebOnt-description-logic-107 | Pass |  |
| WebOnt-description-logic-108 | Pass |  |
| WebOnt-description-logic-109 | Pass |  |
| WebOnt-description-logic-110 | Pass |  |
| WebOnt-description-logic-111 | Pass |  |
| WebOnt-description-logic-201 | Pass |  |
| WebOnt-description-logic-205 | Pass |  |
| WebOnt-description-logic-207 | Pass |  |
| WebOnt-description-logic-208 | Pass |  |
| WebOnt-description-logic-209 | Pass |  |
| WebOnt-description-logic-501 | Pass |  |
| WebOnt-description-logic-502 | Pass |  |
| WebOnt-description-logic-503 | Pass |  |
| WebOnt-description-logic-504 | Pass |  |
| WebOnt-description-logic-602 | Pass |  |
| WebOnt-description-logic-606 | Pass |  |
| WebOnt-description-logic-608 | Pass |  |
| WebOnt-description-logic-609 | Pass |  |
| WebOnt-description-logic-610 | Pass |  |
| WebOnt-description-logic-611 | Pass |  |
| WebOnt-description-logic-612 | Pass |  |
| WebOnt-description-logic-613 | Pass |  |
| WebOnt-description-logic-614 | Pass |  |
| WebOnt-description-logic-615 | Pass |  |
| WebOnt-description-logic-623 | Pass |  |
| WebOnt-description-logic-624 | Pass |  |
| WebOnt-description-logic-625 | Pass |  |
| WebOnt-description-logic-626 | Pass |  |
| WebOnt-description-logic-627 | Pass |  |
| WebOnt-description-logic-628 | Pass |  |
| WebOnt-description-logic-629 | Pass |  |
| WebOnt-description-logic-630 | Pass |  |
| WebOnt-description-logic-631 | Pass |  |
| WebOnt-description-logic-632 | Pass |  |
| WebOnt-description-logic-633 | Pass |  |
| WebOnt-description-logic-634 | Pass |  |
| WebOnt-description-logic-642 | Pass |  |
| WebOnt-description-logic-650 | Pass |  |
| WebOnt-description-logic-901 | Pass |  |
| WebOnt-description-logic-902 | Pass |  |
| WebOnt-description-logic-905 | Pass |  |
| WebOnt-description-logic-908 | Pass |  |
| WebOnt-differentFrom-001 | Pass |  |
| WebOnt-disjointWith-003 | Pass |  |
| WebOnt-disjointWith-004 | Pass |  |
| WebOnt-disjointWith-005 | Pass |  |
| WebOnt-disjointWith-006 | Pass |  |
| WebOnt-disjointWith-007 | Pass |  |
| WebOnt-disjointWith-008 | Pass |  |
| WebOnt-disjointWith-009 | Pass |  |
| WebOnt-equivalentClass-002 | Pass |  |
| WebOnt-equivalentClass-003 | Pass |  |
| WebOnt-equivalentClass-004 | Pass |  |
| WebOnt-equivalentClass-005 | Pass |  |
| WebOnt-equivalentClass-006 | Pass |  |
| WebOnt-equivalentClass-008-Direct | Pass |  |
| WebOnt-equivalentClass-009 | Pass |  |
| WebOnt-equivalentProperty-002 | Pass |  |
| WebOnt-equivalentProperty-003 | Pass |  |
| WebOnt-I4.5-001 | Pass |  |
| WebOnt-I4.5-002 | Pass |  |
| WebOnt-I4.6-005-Direct | Pass |  |
| WebOnt-I5.2-001 | Pass |  |
| WebOnt-I5.2-002 | Pass |  |
| WebOnt-I5.2-003 | Pass |  |
| WebOnt-I5.2-004 | Pass |  |
| WebOnt-I5.2-005 | Pass |  |
| WebOnt-I5.2-006 | Pass |  |
| WebOnt-I5.21-002 | Pass |  |
| WebOnt-I5.24-003 | Pass |  |
| WebOnt-I5.24-004 | Pass |  |
| WebOnt-I5.26-001 | Pass |  |
| WebOnt-I5.26-002 | Pass |  |
| WebOnt-I5.26-003 | Pass |  |
| WebOnt-I5.26-004 | Pass |  |
| WebOnt-I5.26-005 | Pass |  |
| WebOnt-I5.26-009 | Pass |  |
| WebOnt-I5.26-010 | Pass |  |
| WebOnt-I5.8-006 | Pass |  |
| WebOnt-I5.8-007 | Pass |  |
| WebOnt-I5.8-008 | Pass |  |
| WebOnt-I5.8-009 | Pass |  |
| WebOnt-I5.8-011 | Pass |  |
| WebOnt-imports-011 | Pass |  |
| WebOnt-miscellaneous-303 | Pass |  |
| WebOnt-Nothing-001 | Pass |  |
| WebOnt-oneOf-001 | Pass |  |
| WebOnt-Restriction-003 | Pass |  |
| WebOnt-Restriction-004 | Pass |  |
| WebOnt-sameAs-001 | Pass |  |
| WebOnt-someValuesFrom-003 | Pass |  |
| WebOnt-SymmetricProperty-002 | Pass |  |
| WebOnt-Thing-003 | Pass |  |
| WebOnt-Thing-004 | Pass |  |
| WebOnt-TransitiveProperty-002 | Pass |  |
| WebOnt-unionOf-003 | Pass |  |
| WebOnt-unionOf-004 | Pass |  |

## Reasoner

OWLSharp passes 34 of the 84 checks of the reasoner (40.5%).

| Area | Checks | Pass | Baselined |
| --- | --- | --- | --- |
| Positive entailment | 75 | 26 | 49 |
| Negative entailment | 9 | 8 | 1 |

| Code | Cause | Checks |
| --- | --- | --- |
| K2 | the reasoner outlasts the timeout and can bring the test host down | 3 |
| R1 | relative IRIs of RDF/XML, mdesalvo/RDFSharp#467 | 9 |
| R2 | namespace prefix with a dot, mdesalvo/RDFSharp#468 | 2 |
| L3 | no owl:Ontology header, by design | 1 |
| N1 | scm-eqp2, #155 | 1 |
| N3 | referenced min cardinalities from counted fillers, #157 | 2 |
| N4 | equivalent forms of transitivity, symmetry, domain and range, #158 | 5 |
| S1 | needs case reasoning, new individuals, cardinality counting, nominals or data value spaces | 11 |
| S2 | a form of conclusion that the reasoner does not materialize | 12 |
| X1 | an anonymous individual of the conclusion is an existential variable | 3 |
| T1 | the check does not finish within the timeout | 1 |

### Positive entailment

| Test | Status | Cause |
| --- | --- | --- |
| WebOnt-description-logic-201 | Baselined | K2 |
| WebOnt-description-logic-208 | Baselined | K2 |
| WebOnt-I5.5-005 | Baselined | L3 |
| WebOnt-equivalentProperty-003 | Baselined | N1 |
| New-Feature-DataQCR-001 | Baselined | N3 |
| New-Feature-ObjectQCR-001 | Baselined | N3 |
| chain2trans1 | Baselined | N4 |
| WebOnt-I5.24-003 | Baselined | N4 |
| WebOnt-I5.24-004 | Baselined | N4 |
| WebOnt-SymmetricProperty-002 | Baselined | N4 |
| WebOnt-TransitiveProperty-002 | Baselined | N4 |
| WebOnt-differentFrom-001 | Baselined | R1 |
| WebOnt-disjointWith-001 | Baselined | R1 |
| WebOnt-equivalentClass-002 | Baselined | R1 |
| WebOnt-equivalentClass-003 | Baselined | R1 |
| WebOnt-equivalentClass-004 | Baselined | R1 |
| WebOnt-equivalentProperty-002 | Baselined | R1 |
| WebOnt-I5.2-004 | Baselined | R1 |
| WebOnt-I5.2-006 | Baselined | R1 |
| WebOnt-I5.8-010 | Baselined | R1 |
| owl2-rl-rules-fp-differentFrom | Baselined | R2 |
| owl2-rl-rules-ifp-differentFrom | Baselined | R2 |
| Consistent-but-all-unsat | Baselined | S1 |
| New-Feature-DisjointUnion-001 | Baselined | S1 |
| Qualified-cardinality-boolean | Baselined | S1 |
| WebOnt-description-logic-661 | Baselined | S1 |
| WebOnt-description-logic-665 | Baselined | S1 |
| WebOnt-description-logic-901 | Baselined | S1 |
| WebOnt-equivalentClass-006 | Baselined | S1 |
| WebOnt-I5.2-002 | Baselined | S1 |
| WebOnt-imports-011 | Baselined | S1 |
| WebOnt-unionOf-003 | Baselined | S1 |
| WebOnt-unionOf-004 | Baselined | S1 |
| bnode2somevaluesfrom | Baselined | S2 |
| New-Feature-SelfRestriction-002 | Baselined | S2 |
| WebOnt-cardinality-001 | Baselined | S2 |
| WebOnt-cardinality-002 | Baselined | S2 |
| WebOnt-cardinality-003 | Baselined | S2 |
| WebOnt-cardinality-004 | Baselined | S2 |
| WebOnt-equivalentProperty-004 | Baselined | S2 |
| WebOnt-I5.21-002 | Baselined | S2 |
| WebOnt-I5.26-009 | Baselined | S2 |
| WebOnt-I5.8-006 | Baselined | S2 |
| WebOnt-I5.8-008 | Baselined | S2 |
| WebOnt-I5.8-009 | Baselined | S2 |
| WebOnt-description-logic-205 | Baselined | T1 |
| somevaluesfrom2bnode | Baselined | X1 |
| WebOnt-AnnotationProperty-002 | Baselined | X1 |
| WebOnt-someValuesFrom-003 | Baselined | X1 |
| DisjointClasses-001 | Pass |  |
| DisjointClasses-003 | Pass |  |
| New-Feature-DisjointDataProperties-002 | Pass |  |
| New-Feature-DisjointObjectProperties-001 | Pass |  |
| New-Feature-DisjointObjectProperties-002 | Pass |  |
| New-Feature-Keys-001 | Pass |  |
| New-Feature-Keys-003 | Pass |  |
| New-Feature-ObjectPropertyChain-001 | Pass |  |
| New-Feature-ObjectPropertyChain-BJP-003 | Pass |  |
| New-Feature-ObjectQCR-002 | Pass |  |
| New-Feature-ReflexiveProperty-001 | Pass |  |
| New-Feature-SelfRestriction-001 | Pass |  |
| WebOnt-allValuesFrom-001 | Pass |  |
| WebOnt-description-logic-207 | Pass |  |
| WebOnt-description-logic-667 | Pass |  |
| WebOnt-equivalentClass-001 | Pass |  |
| WebOnt-equivalentClass-008-Direct | Pass |  |
| WebOnt-equivalentProperty-001 | Pass |  |
| WebOnt-I4.5-001 | Pass |  |
| WebOnt-I4.6-005-Direct | Pass |  |
| WebOnt-I5.26-010 | Pass |  |
| WebOnt-I5.8-011 | Pass |  |
| WebOnt-miscellaneous-302-Direct | Pass |  |
| WebOnt-oneOf-004 | Pass |  |
| WebOnt-Ontology-001 | Pass |  |
| WebOnt-sameAs-001 | Pass |  |

### Negative entailment

| Test | Status | Cause |
| --- | --- | --- |
| WebOnt-description-logic-209 | Baselined | K2 |
| New-Feature-Keys-004 | Pass |  |
| New-Feature-Keys-007 | Pass |  |
| New-Feature-ObjectPropertyChain-BJP-004 | Pass |  |
| WebOnt-allValuesFrom-002 | Pass |  |
| WebOnt-description-logic-902 | Pass |  |
| WebOnt-equivalentClass-005 | Pass |  |
| WebOnt-I4.6-004 | Pass |  |
| WebOnt-I5.8-007 | Pass |  |

## Validator

OWLSharp passes 172 of the 266 checks of the validator (64.7%).

| Area | Checks | Pass | Baselined |
| --- | --- | --- | --- |
| Consistency | 169 | 153 | 16 |
| Inconsistency | 97 | 19 | 78 |

| Code | Cause | Checks |
| --- | --- | --- |
| K1 | the reasoner runs out of memory and brings the test host down | 2 |
| K2 | the reasoner outlasts the timeout and can bring the test host down | 6 |
| R1 | relative IRIs of RDF/XML, mdesalvo/RDFSharp#467 | 1 |
| R2 | namespace prefix with a dot, mdesalvo/RDFSharp#468 | 4 |
| R3 | rdf:XMLLiteral with several elements, mdesalvo/RDFSharp#469 | 2 |
| R4 | namespace prefix declared through a DTD entity, mdesalvo/RDFSharp#470 | 2 |
| L3 | no owl:Ontology header, by design | 1 |
| N2 | top and bottom properties inside asserted class expressions, #156 | 5 |
| S1 | needs case reasoning, new individuals, cardinality counting, nominals or data value spaces | 71 |

### Consistency

| Test | Status | Cause |
| --- | --- | --- |
| WebOnt-description-logic-501 | Baselined | K1 |
| WebOnt-equivalentClass-009 | Baselined | K1 |
| WebOnt-description-logic-201 | Baselined | K2 |
| WebOnt-description-logic-208 | Baselined | K2 |
| WebOnt-description-logic-209 | Baselined | K2 |
| WebOnt-description-logic-661 | Baselined | K2 |
| WebOnt-description-logic-665 | Baselined | K2 |
| WebOnt-description-logic-905 | Baselined | K2 |
| WebOnt-I5.5-005 | Baselined | L3 |
| owl2-rl-anonymous-individual | Baselined | R2 |
| owl2-rl-rules-fp-differentFrom | Baselined | R2 |
| owl2-rl-rules-ifp-differentFrom | Baselined | R2 |
| owl2-rl-valid-mincard | Baselined | R2 |
| WebOnt-miscellaneous-202 | Baselined | R3 |
| WebOnt-miscellaneous-001 | Baselined | R4 |
| WebOnt-miscellaneous-002 | Baselined | R4 |
| bnode2somevaluesfrom | Pass |  |
| chain2trans1 | Pass |  |
| Consistent Datatype restrictions with Different Types | Pass |  |
| Consistent owl:real range with DataOneOf | Pass |  |
| Consistent-but-all-unsat | Pass |  |
| consistent-dataproperty-disjointness | Pass |  |
| Consistent-dateTime | Pass |  |
| consistent-integer-filler | Pass |  |
| Datatype-DataComplementOf-001 | Pass |  |
| DisjointClasses-001 | Pass |  |
| DisjointClasses-003 | Pass |  |
| FS2RDF-different-individuals-2-ar | Pass |  |
| FS2RDF-different-individuals-3-ar | Pass |  |
| FS2RDF-no-builtin-prefixes-ar | Pass |  |
| FS2RDF-same-individual-2-ar | Pass |  |
| New-Feature-AnnotationAnnotations-001 | Pass |  |
| New-Feature-AxiomAnnotations-001 | Pass |  |
| New-Feature-DataQCR-001 | Pass |  |
| New-Feature-DisjointDataProperties-002 | Pass |  |
| New-Feature-DisjointObjectProperties-001 | Pass |  |
| New-Feature-DisjointObjectProperties-002 | Pass |  |
| New-Feature-DisjointUnion-001 | Pass |  |
| New-Feature-Keys-001 | Pass |  |
| New-Feature-Keys-003 | Pass |  |
| New-Feature-Keys-004 | Pass |  |
| New-Feature-Keys-005 | Pass |  |
| New-Feature-Keys-007 | Pass |  |
| New-Feature-ObjectPropertyChain-001 | Pass |  |
| New-Feature-ObjectPropertyChain-BJP-003 | Pass |  |
| New-Feature-ObjectPropertyChain-BJP-004 | Pass |  |
| New-Feature-ObjectQCR-001 | Pass |  |
| New-Feature-ObjectQCR-002 | Pass |  |
| New-Feature-Rational-001 | Pass |  |
| New-Feature-Rational-003 | Pass |  |
| New-Feature-ReflexiveProperty-001 | Pass |  |
| New-Feature-SelfRestriction-001 | Pass |  |
| New-Feature-SelfRestriction-002 | Pass |  |
| owl2-rl-invalid-leftside-allvaluesfrom | Pass |  |
| owl2-rl-invalid-leftside-maxcard | Pass |  |
| owl2-rl-invalid-oneof | Pass |  |
| owl2-rl-invalid-owlreal | Pass |  |
| owl2-rl-invalid-rightside-somevaluesfrom | Pass |  |
| owl2-rl-invalid-rightside-unionof | Pass |  |
| owl2-rl-invalid-unionof | Pass |  |
| owl2-rl-valid-oneof | Pass |  |
| owl2-rl-valid-rightside-allvaluesfrom | Pass |  |
| Plus and Minus Zero Integer | Pass |  |
| Qualified-cardinality-boolean | Pass |  |
| somevaluesfrom2bnode | Pass |  |
| WebOnt-allValuesFrom-001 | Pass |  |
| WebOnt-allValuesFrom-002 | Pass |  |
| WebOnt-AnnotationProperty-002 | Pass |  |
| WebOnt-AnnotationProperty-003 | Pass |  |
| WebOnt-AnnotationProperty-004 | Pass |  |
| WebOnt-backwardCompatibleWith-002 | Pass |  |
| WebOnt-cardinality-001 | Pass |  |
| WebOnt-cardinality-002 | Pass |  |
| WebOnt-cardinality-003 | Pass |  |
| WebOnt-cardinality-004 | Pass |  |
| WebOnt-description-logic-005 | Pass |  |
| WebOnt-description-logic-006 | Pass |  |
| WebOnt-description-logic-009 | Pass |  |
| WebOnt-description-logic-016 | Pass |  |
| WebOnt-description-logic-018 | Pass |  |
| WebOnt-description-logic-020 | Pass |  |
| WebOnt-description-logic-021 | Pass |  |
| WebOnt-description-logic-024 | Pass |  |
| WebOnt-description-logic-025 | Pass |  |
| WebOnt-description-logic-028 | Pass |  |
| WebOnt-description-logic-031 | Pass |  |
| WebOnt-description-logic-034 | Pass |  |
| WebOnt-description-logic-205 | Pass |  |
| WebOnt-description-logic-207 | Pass |  |
| WebOnt-description-logic-503 | Pass |  |
| WebOnt-description-logic-605 | Pass |  |
| WebOnt-description-logic-606 | Pass |  |
| WebOnt-description-logic-609 | Pass |  |
| WebOnt-description-logic-616 | Pass |  |
| WebOnt-description-logic-624 | Pass |  |
| WebOnt-description-logic-625 | Pass |  |
| WebOnt-description-logic-628 | Pass |  |
| WebOnt-description-logic-631 | Pass |  |
| WebOnt-description-logic-634 | Pass |  |
| WebOnt-description-logic-667 | Pass |  |
| WebOnt-description-logic-901 | Pass |  |
| WebOnt-description-logic-902 | Pass |  |
| WebOnt-description-logic-908 | Pass |  |
| WebOnt-differentFrom-001 | Pass |  |
| WebOnt-disjointWith-001 | Pass |  |
| WebOnt-disjointWith-003 | Pass |  |
| WebOnt-disjointWith-004 | Pass |  |
| WebOnt-disjointWith-005 | Pass |  |
| WebOnt-disjointWith-006 | Pass |  |
| WebOnt-disjointWith-007 | Pass |  |
| WebOnt-disjointWith-008 | Pass |  |
| WebOnt-disjointWith-009 | Pass |  |
| WebOnt-equivalentClass-001 | Pass |  |
| WebOnt-equivalentClass-002 | Pass |  |
| WebOnt-equivalentClass-003 | Pass |  |
| WebOnt-equivalentClass-004 | Pass |  |
| WebOnt-equivalentClass-005 | Pass |  |
| WebOnt-equivalentClass-006 | Pass |  |
| WebOnt-equivalentClass-008-Direct | Pass |  |
| WebOnt-equivalentProperty-001 | Pass |  |
| WebOnt-equivalentProperty-002 | Pass |  |
| WebOnt-equivalentProperty-003 | Pass |  |
| WebOnt-equivalentProperty-004 | Pass |  |
| WebOnt-I4.5-001 | Pass |  |
| WebOnt-I4.6-004 | Pass |  |
| WebOnt-I4.6-005-Direct | Pass |  |
| WebOnt-I5.2-001 | Pass |  |
| WebOnt-I5.2-002 | Pass |  |
| WebOnt-I5.2-003 | Pass |  |
| WebOnt-I5.2-004 | Pass |  |
| WebOnt-I5.2-005 | Pass |  |
| WebOnt-I5.2-006 | Pass |  |
| WebOnt-I5.21-002 | Pass |  |
| WebOnt-I5.24-003 | Pass |  |
| WebOnt-I5.24-004 | Pass |  |
| WebOnt-I5.26-001 | Pass |  |
| WebOnt-I5.26-002 | Pass |  |
| WebOnt-I5.26-003 | Pass |  |
| WebOnt-I5.26-004 | Pass |  |
| WebOnt-I5.26-005 | Pass |  |
| WebOnt-I5.26-009 | Pass |  |
| WebOnt-I5.26-010 | Pass |  |
| WebOnt-I5.3-006 | Pass |  |
| WebOnt-I5.3-008 | Pass |  |
| WebOnt-I5.3-010 | Pass |  |
| WebOnt-I5.3-011 | Pass |  |
| WebOnt-I5.8-006 | Pass |  |
| WebOnt-I5.8-007 | Pass |  |
| WebOnt-I5.8-008 | Pass |  |
| WebOnt-I5.8-009 | Pass |  |
| WebOnt-I5.8-010 | Pass |  |
| WebOnt-I5.8-011 | Pass |  |
| WebOnt-imports-011 | Pass |  |
| WebOnt-miscellaneous-102 | Pass |  |
| WebOnt-miscellaneous-103 | Pass |  |
| WebOnt-miscellaneous-302-Direct | Pass |  |
| WebOnt-miscellaneous-303 | Pass |  |
| WebOnt-oneOf-001 | Pass |  |
| WebOnt-oneOf-004 | Pass |  |
| WebOnt-Ontology-001 | Pass |  |
| WebOnt-Restriction-003 | Pass |  |
| WebOnt-Restriction-004 | Pass |  |
| WebOnt-sameAs-001 | Pass |  |
| WebOnt-someValuesFrom-003 | Pass |  |
| WebOnt-SymmetricProperty-002 | Pass |  |
| WebOnt-Thing-004 | Pass |  |
| WebOnt-TransitiveProperty-002 | Pass |  |
| WebOnt-unionOf-003 | Pass |  |
| WebOnt-unionOf-004 | Pass |  |

### Inconsistency

| Test | Status | Cause |
| --- | --- | --- |
| New-Feature-BottomDataProperty-001 | Baselined | N2 |
| New-Feature-BottomObjectProperty-001 | Baselined | N2 |
| New-Feature-TopObjectProperty-001 | Baselined | N2 |
| WebOnt-Restriction-001 | Baselined | N2 |
| WebOnt-Restriction-002 | Baselined | N2 |
| WebOnt-maxCardinality-001 | Baselined | R1 |
| WebOnt-miscellaneous-203 | Baselined | R3 |
| Contradicting datatype Restrictions | Baselined | S1 |
| Contradicting-dateTime-restrictions | Baselined | S1 |
| Datatype-Float-Discrete-001 | Baselined | S1 |
| datatype-restriction-min-max-inconsistency | Baselined | S1 |
| Different types in Datatype Restrictions and Complement | Baselined | S1 |
| Inconsistent Byte Filler | Baselined | S1 |
| Inconsistent Data Complement with the Restrictions | Baselined | S1 |
| Inconsistent Disjoint Dataproperties | Baselined | S1 |
| inconsistent_datatypes | Baselined | S1 |
| Minus Infinity is not in owl:real | Baselined | S1 |
| New-Feature-Rational-002 | Baselined | S1 |
| one=two | Baselined | S1 |
| WebOnt-description-logic-001 | Baselined | S1 |
| WebOnt-description-logic-003 | Baselined | S1 |
| WebOnt-description-logic-004 | Baselined | S1 |
| WebOnt-description-logic-007 | Baselined | S1 |
| WebOnt-description-logic-008 | Baselined | S1 |
| WebOnt-description-logic-010 | Baselined | S1 |
| WebOnt-description-logic-011 | Baselined | S1 |
| WebOnt-description-logic-012 | Baselined | S1 |
| WebOnt-description-logic-013 | Baselined | S1 |
| WebOnt-description-logic-014 | Baselined | S1 |
| WebOnt-description-logic-015 | Baselined | S1 |
| WebOnt-description-logic-017 | Baselined | S1 |
| WebOnt-description-logic-019 | Baselined | S1 |
| WebOnt-description-logic-022 | Baselined | S1 |
| WebOnt-description-logic-023 | Baselined | S1 |
| WebOnt-description-logic-026 | Baselined | S1 |
| WebOnt-description-logic-027 | Baselined | S1 |
| WebOnt-description-logic-029 | Baselined | S1 |
| WebOnt-description-logic-030 | Baselined | S1 |
| WebOnt-description-logic-032 | Baselined | S1 |
| WebOnt-description-logic-033 | Baselined | S1 |
| WebOnt-description-logic-035 | Baselined | S1 |
| WebOnt-description-logic-040 | Baselined | S1 |
| WebOnt-description-logic-102 | Baselined | S1 |
| WebOnt-description-logic-105 | Baselined | S1 |
| WebOnt-description-logic-106 | Baselined | S1 |
| WebOnt-description-logic-107 | Baselined | S1 |
| WebOnt-description-logic-108 | Baselined | S1 |
| WebOnt-description-logic-109 | Baselined | S1 |
| WebOnt-description-logic-110 | Baselined | S1 |
| WebOnt-description-logic-111 | Baselined | S1 |
| WebOnt-description-logic-502 | Baselined | S1 |
| WebOnt-description-logic-504 | Baselined | S1 |
| WebOnt-description-logic-601 | Baselined | S1 |
| WebOnt-description-logic-602 | Baselined | S1 |
| WebOnt-description-logic-603 | Baselined | S1 |
| WebOnt-description-logic-604 | Baselined | S1 |
| WebOnt-description-logic-608 | Baselined | S1 |
| WebOnt-description-logic-610 | Baselined | S1 |
| WebOnt-description-logic-611 | Baselined | S1 |
| WebOnt-description-logic-612 | Baselined | S1 |
| WebOnt-description-logic-613 | Baselined | S1 |
| WebOnt-description-logic-614 | Baselined | S1 |
| WebOnt-description-logic-615 | Baselined | S1 |
| WebOnt-description-logic-617 | Baselined | S1 |
| WebOnt-description-logic-623 | Baselined | S1 |
| WebOnt-description-logic-626 | Baselined | S1 |
| WebOnt-description-logic-627 | Baselined | S1 |
| WebOnt-description-logic-629 | Baselined | S1 |
| WebOnt-description-logic-630 | Baselined | S1 |
| WebOnt-description-logic-632 | Baselined | S1 |
| WebOnt-description-logic-633 | Baselined | S1 |
| WebOnt-description-logic-641 | Baselined | S1 |
| WebOnt-description-logic-642 | Baselined | S1 |
| WebOnt-description-logic-643 | Baselined | S1 |
| WebOnt-description-logic-644 | Baselined | S1 |
| WebOnt-description-logic-646 | Baselined | S1 |
| WebOnt-description-logic-650 | Baselined | S1 |
| WebOnt-Thing-003 | Baselined | S1 |
| DisjointClasses-002 | Pass |  |
| functionality-clash | Pass |  |
| inconsistent-integer-filler | Pass |  |
| New-Feature-AsymmetricProperty-001 | Pass |  |
| New-Feature-DisjointDataProperties-001 | Pass |  |
| New-Feature-IrreflexiveProperty-001 | Pass |  |
| New-Feature-Keys-002 | Pass |  |
| New-Feature-Keys-006 | Pass |  |
| New-Feature-NegativeDataPropertyAssertion-001 | Pass |  |
| New-Feature-NegativeObjectPropertyAssertion-001 | Pass |  |
| Plus and Minus Zero are Distinct | Pass |  |
| string-integer-clash | Pass |  |
| WebOnt-description-logic-002 | Pass |  |
| WebOnt-description-logic-101 | Pass |  |
| WebOnt-description-logic-103 | Pass |  |
| WebOnt-description-logic-104 | Pass |  |
| WebOnt-I4.5-002 | Pass |  |
| WebOnt-miscellaneous-204 | Pass |  |
| WebOnt-Nothing-001 | Pass |  |
