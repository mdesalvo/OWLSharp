---
title: ABox rules
permalink: /reasoning/abox-rules/
tagline: The rules that propagate facts from individual to individual
lede: The 26 ABox rules deduce facts about individuals from the axioms and from other facts. They run after the TBox rules, in iterations, together with the SWRL rules of the ontology.
---

> In the [Individuals and assertions]({{ '/modeling/assertions/' | relative_url }}) chapter, the cooperative feared that a wine recorded with 2 producers would make the 2 names one winery, because `vr:producedBy` is functional. This chapter shows the reasoner doing it.
{: .story}

## The rules

Each rule reads facts and axioms and adds the facts they imply: class assertions, property assertions, same and different individuals. The columns read as in [TBox rules]({{ '/reasoning/tbox-rules/' | relative_url }}): the rule in Functional-Style notation, premises on the left of the arrow, `[referenced]` for an expression that the ontology uses somewhere, then its counterpart in the [OWL 2 RL/RDF rule set](https://www.w3.org/TR/owl2-profiles/#Reasoning_in_OWL_2_RL_and_RDF_Graphs_using_Rules).

| Rule | Deduces | OWL 2 RL |
|---|---|---|
| `ABoxClassAssertionEntailment` | `ClassAssertion(C1,I) ^ SubClassOf(C1,C2) -> ClassAssertion(C2,I)`<br>`ClassAssertion(C1,I) ^ EquivalentClasses(C1,C2) -> ClassAssertion(C2,I)`<br>`ClassAssertion(ObjectIntersectionOf(C1..CN),I) -> ClassAssertion(C1,I) ^ ... ^ ClassAssertion(CN,I)` | cax-sco, cax-eqc1, cax-eqc2, cls-int2 |
| `ABoxDataPropertyDomainEntailment` | `DataPropertyDomain(DP,C) ^ DataPropertyAssertion(DP, I, LIT) -> ClassAssertion(C,I)` | prp-dom |
| `ABoxDataValueSpaceEntailment` | `DataSomeValuesFrom(DP,DR) [class assertion] ^ [LIT is the only value that DR, the ranges of DP and the DataAllValuesFrom(DP,...) of I have in common] -> DataPropertyAssertion(DP,I,LIT)`<br>`DataMinCardinality(N,DP[,DR]) [class assertion] ^ [LIT1..LITN are the only values that DR, the ranges of DP and the DataAllValuesFrom(DP,...) of I have in common] -> DataPropertyAssertion(DP,I,LIT1) ^ ... ^ DataPropertyAssertion(DP,I,LITN)`<br>`DataExactCardinality(N,DP[,DR]) is handled as DataMinCardinality(N,DP[,DR])`<br>`The values denied to I are never counted: those of NegativeDataPropertyAssertion(DP,I,LIT) and those of DataPropertyAssertion(DP2,I,LIT) with DisjointDataProperties(DP,DP2)` | OWLSharp extension |
| `ABoxDifferentIndividualsEntailment` | `AllDifferent(I1,I2,...IN) -> DifferentIndividuals(I1,I2) ^ DifferentIndividuals(I1,IN) ^ ...` | OWLSharp extension |
| `ABoxEquivalentDataPropertiesEntailment` | `EquivalentDataProperties(P1,P2) ^ DataPropertyAssertion(P1,I,LIT) -> DataPropertyAssertion(P2,I,LIT)` | prp-eqp1, prp-eqp2 |
| `ABoxEquivalentObjectPropertiesEntailment` | `EquivalentObjectProperties(P1,P2) ^ ObjectPropertyAssertion(P1,I1,I2) -> ObjectPropertyAssertion(P2,I1,I2)` | prp-eqp1, prp-eqp2 |
| `ABoxFunctionalObjectPropertyEntailment` | `FunctionalObjectProperty(OP) ^ ObjectPropertyAssertion(OP,IDVX,IDV1) ^ ObjectPropertyAssertion(OP,IDVX,IDV2) -> SameIndividual(IDV1,IDV2)` | prp-fp |
| `ABoxHasKeyEntailment` | `HasKey(C,OP) ^ ClassAssertion(C,I1) ^ ObjectPropertyAssertion(OP,I1,IX) ^ ClassAssertion(C,I2) ^ ObjectPropertyAssertion(OP,I2,IX) -> SameIndividual(I1,I2)`<br>`HasKey(C,DP) ^ ClassAssertion(C,I1) ^ DataPropertyAssertion(DP,I1,LIT)  ^ ClassAssertion(C,I2) ^ DataPropertyAssertion(DP,I2,LIT)  -> SameIndividual(I1,I2)` | prp-key |
| `ABoxHasSelfEntailment` | `SubClassOf(C,ObjectHasSelf(OP)) ^ ClassAssertion(C,I) -> ObjectPropertyAssertion(OP,I,I)`<br>`ObjectPropertyAssertion(OP,I,I) ^ [ObjectHasSelf(OP) referenced] -> ClassAssertion(ObjectHasSelf(OP),I)` | OWLSharp extension |
| `ABoxHasValueEntailment` | `SubClassOf(C,ObjectHasValue(OP,I2)) ^ ClassAssertion(C,I1) -> ObjectPropertyAssertion(OP,I1,I2)`<br>`SubClassOf(C,DataHasValue(DP,LIT)) ^ ClassAssertion(C,I) -> DataPropertyAssertion(DP,I,LIT)`<br>`ObjectPropertyAssertion(OP,I1,V) ^ ObjectHasValue(OP,V) [referenced] -> ClassAssertion(ObjectHasValue(OP,V),I1)`<br>`ObjectPropertyAssertion(OP,V,I1) ^ ObjectHasValue(ObjectInverseOf(OP),V) [referenced] -> ClassAssertion(ObjectHasValue(ObjectInverseOf(OP),V),I1)`<br>`DataPropertyAssertion(DP,I,LIT) ^ DataHasValue(DP,LIT) [referenced] -> ClassAssertion(DataHasValue(DP,LIT),I)` | cls-hv1, cls-hv2 |
| `ABoxInverseFunctionalObjectPropertyEntailment` | `InverseFunctionalObjectProperty(OP) ^ ObjectPropertyAssertion(OP,IDV1,IDVX) ^ ObjectPropertyAssertion(OP,IDV2,IDVX) -> SameIndividual(IDV1,IDV2)` | prp-ifp |
| `ABoxInverseObjectPropertiesEntailment` | `InverseObjectProperties(OP,IOP) ^ ObjectPropertyAssertion(OP,IDV1,IDV2) -> ObjectPropertyAssertion(IOP,IDV2,IDV1)`<br>`InverseObjectProperties(OP,IOP) ^ EquivalentObjectProperties(IOP,IOP2)  -> InverseObjectProperties(OP,IOP2)`<br>`InverseObjectProperties(OP,IOP) ^ ObjectPropertyDomain(OP,C) -> ObjectPropertyRange(IOP,C)`<br>`InverseObjectProperties(OP,IOP) ^ ObjectPropertyRange(OP,C)  -> ObjectPropertyDomain(IOP,C)` | prp-inv1, prp-inv2 (assertion propagation) |
| `ABoxMinCardinalityEntailment` | `ObjectMinCardinality(N,OP[,C]) [referenced] ^ [N individuals of C, pairwise DifferentIndividuals, are fillers of OP for I] -> ClassAssertion(ObjectMinCardinality(N,OP[,C]),I)`<br>`DataMinCardinality(N,DP[,DR]) [referenced] ^ [N distinct values of DR are fillers of DP for I] -> ClassAssertion(DataMinCardinality(N,DP[,DR]),I)` | OWLSharp extension |
| `ABoxObjectAllValuesFromEntailment` | `ObjectAllValuesFrom(OP,C) [class assertion] ^ ObjectPropertyAssertion(OP,I1,I2) -> ClassAssertion(C,I2)` | cls-avf |
| `ABoxObjectMaxCardinalityEntailment` | `SubClassOf(D,ObjectMaxCardinality(1,OP)) ^ ClassAssertion(D,I) ^ ObjectPropertyAssertion(OP,I,I1) ^ ObjectPropertyAssertion(OP,I,I2) -> SameIndividual(I1,I2)`<br>`SubClassOf(D,ObjectMaxCardinality(1,OP,C)) ^ ClassAssertion(D,I) ^ ObjectPropertyAssertion(OP,I,I1) ^ ClassAssertion(C,I1) ^ ObjectPropertyAssertion(OP,I,I2) ^ ClassAssertion(C,I2) -> SameIndividual(I1,I2)`<br>`SubClassOf(D,ObjectExactCardinality(1,OP[,C])) is handled as SubClassOf(D,ObjectMaxCardinality(1,OP[,C]))` | cls-maxc2, cls-maxqc3, cls-maxqc4 (a qualifying owl:Thing excludes no filler, so it falls back to cls-maxc2) |
| `ABoxObjectOneOfEntailment` | `ObjectOneOf(C,(I1..IN)) [referenced] -> ClassAssertion(C,I1) ^ ... ^ ClassAssertion(C,IN)` | cls-oo |
| `ABoxObjectPropertyChainEntailment` | `ObjectPropertyChain(PC,(OP1..OPN)) ^ SubObjectPropertyOf(PC,OP) -> ObjectPropertyAssertion(OP,OP1,OPN)` | prp-spo2 |
| `ABoxObjectPropertyDomainEntailment` | `ObjectPropertyDomain(OP,C) ^ ObjectPropertyAssertion(OP,I1,I2) -> ClassAssertion(C,I1)` | prp-dom |
| `ABoxObjectPropertyRangeEntailment` | `ObjectPropertyRange(OP,C) ^ ObjectPropertyAssertion(OP,I1,I2) -> ClassAssertion(C,I2)` | prp-rng |
| `ABoxObjectSomeValuesFromEntailment` | `ObjectSomeValuesFrom(OP,C) ^ ObjectPropertyAssertion(OP,I1,I2) ^ ClassAssertion(C,I2) -> ClassAssertion(ObjectSomeValuesFrom(OP,C),I1)`<br>`ObjectSomeValuesFrom(OP,owl:Thing) ^ ObjectPropertyAssertion(OP,I1,I2) -> ClassAssertion(ObjectSomeValuesFrom(OP,owl:Thing),I1)` | cls-svf1, cls-svf2 |
| `ABoxReflexiveObjectPropertyEntailment` | `ReflexiveObjectProperty(OP) ^ [I individual of the ontology] -> ObjectPropertyAssertion(OP,I,I)` | OWLSharp extension |
| `ABoxSameIndividualEntailment` | `SameIndividual(I1,I2) ^ SameIndividual(I2,I3) -> SameIndividual(I1,I3)`<br>`SameIndividual(I1,I2) ^ ObjectPropertyAssertion(OP,I1,I3) -> ObjectPropertyAssertion(OP,I2,I3)`<br>`SameIndividual(I1,I2) ^ ObjectPropertyAssertion(OP,I2,I3) -> ObjectPropertyAssertion(OP,I1,I3)`<br>`SameIndividual(I1,I2) ^ ObjectPropertyAssertion(OP,I3,I1) -> ObjectPropertyAssertion(OP,I3,I2)`<br>`SameIndividual(I1,I2) ^ ObjectPropertyAssertion(OP,I3,I2) -> ObjectPropertyAssertion(OP,I3,I1)`<br>`SameIndividual(I1,I2) ^ DataPropertyAssertion(DP,I1,LIT) -> DataPropertyAssertion(DP,I2,LIT)`<br>`SameIndividual(I1,I2) ^ DataPropertyAssertion(DP,I2,LIT) -> DataPropertyAssertion(DP,I1,LIT)`<br>`SameIndividual(I1,I2) ^ ClassAssertion(C,I1) -> ClassAssertion(C,I2)`<br>`SameIndividual(I1,I2) ^ ClassAssertion(C,I2) -> ClassAssertion(C,I1)` | eq-sym, eq-trans, eq-rep-s, eq-rep-o |
| `ABoxSubDataPropertyOfEntailment` | `SubDataPropertyOf(P1,P2) ^ DataPropertyAssertion(P1,I,LIT) -> DataPropertyAssertion(P2,I,LIT)` | prp-spo1 |
| `ABoxSubObjectPropertyOfEntailment` | `SubObjectPropertyOf(P1,P2) ^ ObjectPropertyAssertion(P1,I1,I2) -> ObjectPropertyAssertion(P2,I1,I2)` | prp-spo1 |
| `ABoxSymmetricObjectPropertyEntailment` | `SymmetricObjectProperty(OP) ^ ObjectPropertyAssertion(OP,IDV1,IDV2) -> ObjectPropertyAssertion(OP,IDV2,IDV1)` | prp-symp |
| `ABoxTransitiveObjectPropertyEntailment` | `TransitiveObjectProperty(OP) ^ ObjectPropertyAssertion(OP,IDV1,IDV2) ^ ObjectPropertyAssertion(OP,IDV2,IDV3) -> ObjectPropertyAssertion(OP,IDV1,IDV3)` | prp-trp |

Each iteration runs every ABox rule on the ontology as the previous iteration left it, which is why a fact deduced from deduced facts needs more than one iteration ([Running the reasoner]({{ '/reasoning/reasoner/' | relative_url }})). The [SWRL rules]({{ '/reasoning/swrl-rules/' | relative_url }}) of the ontology run in the same iterations, so a rule of your own can use what these rules deduce and the other way round.

## 2 names, one winery

The order system of the cooperative writes Fattoria Poggio Alto as `vrd:fattoria-poggio-alto` and records that it produced the Vallerosa Red, which the catalog already gives to `vrd:poggio-alto`:

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa.owx");

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

OWLObjectProperty producedBy = new RDFResource(vr + "producedBy").ToEntity<OWLObjectProperty>();
OWLNamedIndividual rosso2021 = new RDFResource(vrd + "rosso-2021").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual orderName = new RDFResource(vrd + "fattoria-poggio-alto").ToEntity<OWLNamedIndividual>();

vallerosa.DeclareEntity(orderName);
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(producedBy, rosso2021, orderName));

OWLReasonerOptions fourIterations = new OWLReasonerOptions { MaxAllowedIterations = 4 };
OWLReasonerReport report = await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa, fourIterations);

foreach (OWLInference inference in report.Inferences)
    if (inference.Axiom is OWLSameIndividual sameIndividual)
    {
        Console.WriteLine(inference.RuleName);
        foreach (OWLIndividualExpression individual in sameIndividual.IndividualExpressions)
            Console.WriteLine($"    {individual.GetIRI()}");
    }
```

<div class="result" markdown="1">

```
ABoxFunctionalObjectPropertyEntailment
    https://vallerosa.example/id/poggio-alto
    https://vallerosa.example/id/fattoria-poggio-alto
ABoxSameIndividualEntailment
    http://dbpedia.org/resource/Sangiovese
    https://vallerosa.example/id/sangiovese
ABoxSameIndividualEntailment
    http://dbpedia.org/resource/Canaiolo
    https://vallerosa.example/id/canaiolo
ABoxSameIndividualEntailment
    http://dbpedia.org/resource/Trebbiano
    https://vallerosa.example/id/trebbiano
ABoxSameIndividualEntailment
    http://dbpedia.org/resource/Malvasia
    https://vallerosa.example/id/malvasia
ABoxSameIndividualEntailment
    http://dbpedia.org/resource/Vermentino
    https://vallerosa.example/id/vermentino
ABoxSameIndividualEntailment
    https://vallerosa.example/id/fattoria-poggio-alto
    https://vallerosa.example/id/poggio-alto
```

</div>

A wine has one producer, so 2 producers of the same wine are the same winery: `ABoxFunctionalObjectPropertyEntailment` writes it down. `ABoxSameIndividualEntailment` writes every sameness in the other direction too (the DBpedia names of the grapes included) and gives each name the facts of the other. What the order system's name now knows:

```csharp
OWLNamedIndividualView orderNameView = new OWLNamedIndividualView(orderName, vallerosa);
foreach (OWLObjectPropertyAssertion link in await orderNameView.ObjectAssertionsAsync())
{
    Console.WriteLine(link.ObjectPropertyExpression.GetIRI());
    Console.WriteLine($"    {link.TargetIndividualExpression.GetIRI()}");
}
```

<div class="result" markdown="1">

```
https://vallerosa.example/vocab#produces
    https://vallerosa.example/id/rosso-2021
https://vallerosa.example/vocab#memberOf
    https://vallerosa.example/id/vallerosa
https://vallerosa.example/vocab#locatedIn
    https://vallerosa.example/id/poggio
https://vallerosa.example/vocab#produces
    https://vallerosa.example/id/riserva-2019
```

</div>

Nobody told the order system that its winery is a member of the cooperative, sits on the Hilltop or makes the Reserve. That is the risk the [Individuals and assertions]({{ '/modeling/assertions/' | relative_url }}) chapter guarded against with `DifferentIndividuals`: when the 3 wineries are declared different, the same 2 producers are a contradiction instead, which the [validator]({{ '/validation/' | relative_url }}) reports.
