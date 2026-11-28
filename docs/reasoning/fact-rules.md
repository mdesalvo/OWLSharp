---
title: Fact rules
permalink: /reasoning/fact-rules/
tagline: The rules that propagate facts from individual to individual
lede: The 24 Fact rules deduce facts about individuals from the axioms and from other facts. They run after the Schema rules, in iterations, together with the SWRL rules of the ontology.
---

> In the [Individuals and assertions]({{ '/modeling/assertions/' | relative_url }}) chapter, the cooperative feared that a wine recorded with two producers would make the two names one winery, because `vr:producedBy` is functional. This chapter shows the reasoner doing it.
{: .story}

## The rules

Each rule reads facts and axioms and adds the facts they imply: class assertions, property assertions, same and different individuals. The columns read as in [Schema rules]({{ '/reasoning/schema-rules/' | relative_url }}): the rule in Functional-Style notation, premises on the left of the arrow, `[referenced]` for an expression that the ontology uses somewhere, then its counterpart in the [OWL 2 RL/RDF rule set](https://www.w3.org/TR/owl2-profiles/#Reasoning_in_OWL_2_RL_and_RDF_Graphs_using_Rules).

| Rule | Deduces | OWL 2 RL |
|---|---|---|
| `FactClassAssertionEntailment` | `ClassAssertion(C1,I) ^ SubClassOf(C1,C2) -> ClassAssertion(C2,I)`<br>`ClassAssertion(C1,I) ^ EquivalentClasses(C1,C2) -> ClassAssertion(C2,I)` | cax-sco, cax-eqc1, cax-eqc2 |
| `FactDataPropertyDomainEntailment` | `DataPropertyDomain(DP,C) ^ DataPropertyAssertion(DP, I, LIT) -> ClassAssertion(C,I)` | prp-dom |
| `FactDifferentIndividualsEntailment` | `AllDifferent(I1,I2,...IN) -> DifferentIndividuals(I1,I2) ^ DifferentIndividuals(I1,IN) ^ ...` | OWLSharp extension |
| `FactEquivalentDataPropertiesEntailment` | `EquivalentDataProperties(P1,P2) ^ DataPropertyAssertion(P1,I,LIT) -> DataPropertyAssertion(P2,I,LIT)` | prp-eqp1, prp-eqp2 |
| `FactEquivalentObjectPropertiesEntailment` | `EquivalentObjectProperties(P1,P2) ^ ObjectPropertyAssertion(P1,I1,I2) -> ObjectPropertyAssertion(P2,I1,I2)` | prp-eqp1, prp-eqp2 |
| `FactFunctionalObjectPropertyEntailment` | `FunctionalObjectProperty(OP) ^ ObjectPropertyAssertion(OP,IDVX,IDV1) ^ ObjectPropertyAssertion(OP,IDVX,IDV2) -> SameIndividual(IDV1,IDV2)` | prp-fp |
| `FactHasKeyEntailment` | `HasKey(C,OP) ^ ClassAssertion(C,I1) ^ ObjectPropertyAssertion(OP,I1,IX) ^ ClassAssertion(C,I2) ^ ObjectPropertyAssertion(OP,I2,IX) -> SameIndividual(I1,I2)`<br>`HasKey(C,DP) ^ ClassAssertion(C,I1) ^ DataPropertyAssertion(DP,I1,LIT)  ^ ClassAssertion(C,I2) ^ DataPropertyAssertion(DP,I2,LIT)  -> SameIndividual(I1,I2)` | prp-key |
| `FactHasSelfEntailment` | `SubClassOf(C,ObjectHasSelf(OP)) ^ ClassAssertion(C,I) -> ObjectPropertyAssertion(OP,I,I)`<br>`ObjectPropertyAssertion(OP,I,I) ^ [ObjectHasSelf(OP) referenced] -> ClassAssertion(ObjectHasSelf(OP),I)` | OWLSharp extension |
| `FactHasValueEntailment` | `SubClassOf(C,ObjectHasValue(OP,I2)) ^ ClassAssertion(C,I1) -> ObjectPropertyAssertion(OP,I1,I2)`<br>`SubClassOf(C,DataHasValue(DP,LIT)) ^ ClassAssertion(C,I) -> DataPropertyAssertion(DP,I,LIT)`<br>`ObjectPropertyAssertion(OP,I1,V) ^ ObjectHasValue(OP,V) [referenced] -> ClassAssertion(ObjectHasValue(OP,V),I1)`<br>`ObjectPropertyAssertion(OP,V,I1) ^ ObjectHasValue(ObjectInverseOf(OP),V) [referenced] -> ClassAssertion(ObjectHasValue(ObjectInverseOf(OP),V),I1)`<br>`DataPropertyAssertion(DP,I,LIT) ^ DataHasValue(DP,LIT) [referenced] -> ClassAssertion(DataHasValue(DP,LIT),I)` | cls-hv1, cls-hv2 |
| `FactInverseFunctionalObjectPropertyEntailment` | `InverseFunctionalObjectProperty(OP) ^ ObjectPropertyAssertion(OP,IDV1,IDVX) ^ ObjectPropertyAssertion(OP,IDV2,IDVX) -> SameIndividual(IDV1,IDV2)` | prp-ifp |
| `FactInverseObjectPropertiesEntailment` | `InverseObjectProperties(OP,IOP) ^ ObjectPropertyAssertion(OP,IDV1,IDV2) -> ObjectPropertyAssertion(IOP,IDV2,IDV1)`<br>`InverseObjectProperties(OP,IOP) ^ EquivalentObjectProperties(IOP,IOP2)  -> InverseObjectProperties(OP,IOP2)`<br>`InverseObjectProperties(OP,IOP) ^ ObjectPropertyDomain(OP,C) -> ObjectPropertyRange(IOP,C)`<br>`InverseObjectProperties(OP,IOP) ^ ObjectPropertyRange(OP,C)  -> ObjectPropertyDomain(IOP,C)` | prp-inv1, prp-inv2 (assertion propagation) |
| `FactObjectAllValuesFromEntailment` | `ObjectAllValuesFrom(OP,C) [class assertion] ^ ObjectPropertyAssertion(OP,I1,I2) -> ClassAssertion(C,I2)` | cls-avf |
| `FactObjectMaxCardinalityEntailment` | `SubClassOf(D,ObjectMaxCardinality(1,OP)) ^ ClassAssertion(D,I) ^ ObjectPropertyAssertion(OP,I,I1) ^ ObjectPropertyAssertion(OP,I,I2) -> SameIndividual(I1,I2)`<br>`SubClassOf(D,ObjectMaxCardinality(1,OP,C)) ^ ClassAssertion(D,I) ^ ObjectPropertyAssertion(OP,I,I1) ^ ClassAssertion(C,I1) ^ ObjectPropertyAssertion(OP,I,I2) ^ ClassAssertion(C,I2) -> SameIndividual(I1,I2)`<br>`SubClassOf(D,ObjectExactCardinality(1,OP[,C])) is handled as SubClassOf(D,ObjectMaxCardinality(1,OP[,C]))` | cls-maxc2, cls-maxqc3, cls-maxqc4 (a qualifying owl:Thing excludes no filler, so it falls back to cls-maxc2) |
| `FactObjectOneOfEntailment` | `ObjectOneOf(C,(I1..IN)) [referenced] -> ClassAssertion(C,I1) ^ ... ^ ClassAssertion(C,IN)` | cls-oo |
| `FactObjectPropertyChainEntailment` | `ObjectPropertyChain(PC,(OP1..OPN)) ^ SubObjectPropertyOf(PC,OP) -> ObjectPropertyAssertion(OP,OP1,OPN)` | prp-spo2 |
| `FactObjectPropertyDomainEntailment` | `ObjectPropertyDomain(OP,C) ^ ObjectPropertyAssertion(OP,I1,I2) -> ClassAssertion(C,I1)` | prp-dom |
| `FactObjectPropertyRangeEntailment` | `ObjectPropertyRange(OP,C) ^ ObjectPropertyAssertion(OP,I1,I2) -> ClassAssertion(C,I2)` | prp-rng |
| `FactObjectSomeValuesFromEntailment` | `ObjectSomeValuesFrom(OP,C) ^ ObjectPropertyAssertion(OP,I1,I2) ^ ClassAssertion(C,I2) -> ClassAssertion(ObjectSomeValuesFrom(OP,C),I1)`<br>`ObjectSomeValuesFrom(OP,owl:Thing) ^ ObjectPropertyAssertion(OP,I1,I2) -> ClassAssertion(ObjectSomeValuesFrom(OP,owl:Thing),I1)` | cls-svf1, cls-svf2 |
| `FactReflexiveObjectPropertyEntailment` | `ReflexiveObjectProperty(OP) ^ ObjectPropertyAssertion(OP,IDV1,IDV2) -> ObjectPropertyAssertion(OP,IDV1,IDV1)` | OWLSharp extension |
| `FactSameIndividualEntailment` | `SameIndividual(I1,I2) ^ SameIndividual(I2,I3) -> SameIndividual(I1,I3)`<br>`SameIndividual(I1,I2) ^ ObjectPropertyAssertion(OP,I1,I3) -> ObjectPropertyAssertion(OP,I2,I3)`<br>`SameIndividual(I1,I2) ^ ObjectPropertyAssertion(OP,I2,I3) -> ObjectPropertyAssertion(OP,I1,I3)`<br>`SameIndividual(I1,I2) ^ ObjectPropertyAssertion(OP,I3,I1) -> ObjectPropertyAssertion(OP,I3,I2)`<br>`SameIndividual(I1,I2) ^ ObjectPropertyAssertion(OP,I3,I2) -> ObjectPropertyAssertion(OP,I3,I1)`<br>`SameIndividual(I1,I2) ^ DataPropertyAssertion(DP,I1,LIT) -> DataPropertyAssertion(DP,I2,LIT)`<br>`SameIndividual(I1,I2) ^ DataPropertyAssertion(DP,I2,LIT) -> DataPropertyAssertion(DP,I1,LIT)`<br>`SameIndividual(I1,I2) ^ ClassAssertion(C,I1) -> ClassAssertion(C,I2)`<br>`SameIndividual(I1,I2) ^ ClassAssertion(C,I2) -> ClassAssertion(C,I1)` | eq-sym, eq-trans, eq-rep-s, eq-rep-o |
| `FactSubDataPropertyOfEntailment` | `SubDataPropertyOf(P1,P2) ^ DataPropertyAssertion(P1,I,LIT) -> DataPropertyAssertion(P2,I,LIT)` | prp-spo1 |
| `FactSubObjectPropertyOfEntailment` | `SubObjectPropertyOf(P1,P2) ^ ObjectPropertyAssertion(P1,I1,I2) -> ObjectPropertyAssertion(P2,I1,I2)` | prp-spo1 |
| `FactSymmetricObjectPropertyEntailment` | `SymmetricObjectProperty(OP) ^ ObjectPropertyAssertion(OP,IDV1,IDV2) -> ObjectPropertyAssertion(OP,IDV2,IDV1)` | prp-symp |
| `FactTransitiveObjectPropertyEntailment` | `TransitiveObjectProperty(OP) ^ ObjectPropertyAssertion(OP,IDV1,IDV2) ^ ObjectPropertyAssertion(OP,IDV2,IDV3) -> ObjectPropertyAssertion(OP,IDV1,IDV3)` | prp-trp |

Each iteration runs every Fact rule on the ontology as the previous iteration left it, which is why a fact deduced from deduced facts needs more than one iteration ([Running the reasoner]({{ '/reasoning/reasoner/' | relative_url }})). The [SWRL rules]({{ '/reasoning/swrl-rules/' | relative_url }}) of the ontology run in the same iterations, so a rule of your own can use what these rules deduce and the other way round.

## Two names, one winery

The order system of the cooperative writes Fattoria Poggio Alto as `vrd:fattoria-poggio-alto` and records that it produced the Vallerosa Red, which the catalog already gives to `vrd:poggio-alto`:

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");
string Short(RDFResource iri) => iri.ToString().Replace(vr.ToString(), "vr:").Replace(vrd.ToString(), "vrd:");

OWLObjectProperty producedBy = new OWLObjectProperty(new RDFResource(vr + "producedBy"));
OWLNamedIndividual rosso2021 = new OWLNamedIndividual(new RDFResource(vrd + "rosso-2021"));
OWLNamedIndividual orderName = new OWLNamedIndividual(new RDFResource(vrd + "fattoria-poggio-alto"));

vallerosa.DeclareEntity(orderName);
vallerosa.AssertionAxioms.Add(new OWLObjectPropertyAssertion(producedBy, rosso2021, orderName));

OWLReasonerReport report = await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa, new OWLReasonerOptions { MaxAllowedIterations = 4 });

foreach (OWLInference inference in report.Inferences.Where(inference => inference.Axiom is OWLSameIndividual))
    Console.WriteLine($"{string.Join(" = ", ((OWLSameIndividual)inference.Axiom).IndividualExpressions.Select(individual => Short(individual.GetIRI())))} by {inference.RuleName}");
```

<div class="result" markdown="1">

```
vrd:poggio-alto = vrd:fattoria-poggio-alto by FactFunctionalObjectPropertyEntailment
http://dbpedia.org/resource/Sangiovese = vrd:sangiovese by FactSameIndividualEntailment
http://dbpedia.org/resource/Canaiolo = vrd:canaiolo by FactSameIndividualEntailment
http://dbpedia.org/resource/Trebbiano = vrd:trebbiano by FactSameIndividualEntailment
http://dbpedia.org/resource/Malvasia = vrd:malvasia by FactSameIndividualEntailment
http://dbpedia.org/resource/Vermentino = vrd:vermentino by FactSameIndividualEntailment
vrd:fattoria-poggio-alto = vrd:poggio-alto by FactSameIndividualEntailment
```

</div>

A wine has one producer, so two producers of the same wine are the same winery: `FactFunctionalObjectPropertyEntailment` writes it down. `FactSameIndividualEntailment` writes every sameness in the other direction too (the DBpedia names of the grapes included) and gives each name the facts of the other. What the order system's name now knows:

```csharp
foreach (string fact in vallerosa.GetAssertionAxiomsOfType<OWLObjectPropertyAssertion>()
    .Where(assertion => assertion.SourceIndividualExpression.GetIRI().Equals(orderName.GetIRI()))
    .Select(assertion => $"{Short(assertion.ObjectPropertyExpression.GetIRI())} {Short(assertion.TargetIndividualExpression.GetIRI())}")
    .OrderBy(fact => fact))
    Console.WriteLine(fact);
```

<div class="result" markdown="1">

```
vr:locatedIn vrd:poggio
vr:memberOf vrd:vallerosa
vr:produces vrd:riserva-2019
vr:produces vrd:rosso-2021
```

</div>

Nobody told the order system that its winery is a member of the cooperative, sits on the Hilltop or makes the Reserve. That is the risk the [Individuals and assertions]({{ '/modeling/assertions/' | relative_url }}) chapter guarded against with `DifferentIndividuals`: when the three wineries are declared different, the same two producers are a contradiction instead, which the [validator]({{ '/validation/' | relative_url }}) reports.
