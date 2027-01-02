/*
  Copyright 2014-2026 Marco De Salvo
  Licensed under the Apache License, Version 2.0 (the "License");
  you may not use this file except in compliance with the License.
  You may obtain a copy of the License at
    http://www.apache.org/licenses/LICENSE-2.0
  Unless required by applicable law or agreed to in writing, software
  distributed under the License is distributed on an "AS IS" BASIS,
  WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
  See the License for the specific language governing permissions and
  limitations under the License.
*/

using OWLSharp.Entailer;
using OWLSharp.Ontology;
using RDFSharp.Model;
using System.Collections.Generic;
using System.Linq;

namespace OWLSharp.Validator
{
    /// <summary>
    /// <para>OWLSharp extension: no direct W3C RL/RDF correspondent for owl:top/bottomObjectProperty and owl:top/bottomDataProperty root/bottom-position checks (analogous in spirit to cls-thing/cls-nothing1, but the property-level axiomatic triples are not part of the given RL/RDF table).
    /// T1/T2/B1/B2 (mispositioning of top/bottom properties within SubObjectPropertyOf/SubDataPropertyOf axioms) are a stylistic pitfall -- Warning, mirroring OWLThingNothingAnalysis' T1/N1.
    /// B3/B4 (an actual property assertion using owl:bottomObjectProperty/owl:bottomDataProperty as predicate) are a genuine contradiction, since the bottom property is defined to always be empty -- Error, mirroring OWLThingNothingAnalysis' N2.
    /// B5/B6/T3 (individuals of a restriction that needs a value of a bottom property or a filler in owl:Nothing, or that denies owl:topObjectProperty) are contradictions for the same reason -- Error</para>
    /// </summary>
    internal static class OWLTopBottomAnalysis
    {
        internal static readonly string rulename = nameof(OWLEnums.OWLValidatorRules.TopBottomAnalysis);
        internal const string rulesuggT1 = "There should not be any direct or indirect SubObjectPropertyOf axioms having reserved owl:topObjectProperty property in position of subproperty: this object property should be the root object property!";
        internal const string rulesuggT2 = "There should not be any direct or indirect SubDataPropertyOf axioms having reserved owl:topDataProperty property in position of subproperty: this data property should be the root data property!";
        internal const string rulesuggB1 = "There should not be any direct or indirect SubObjectPropertyOf axioms having reserved owl:bottomObjectProperty property in position of superproperty: this object property should be the bottom object property!";
        internal const string rulesuggB2 = "There should not be any direct or indirect SubDataPropertyOf axioms having reserved owl:bottomDataProperty property in position of superproperty: this data property should be the bottom data property!";
        internal const string rulesuggB3 = "There should not be any individuals stating object assertions with owl:bottomObjectProperty!";
        internal const string rulesuggB4 = "There should not be any individuals stating data assertions with owl:bottomDataProperty!";
        internal const string rulesuggB5 = "There should not be any individuals belonging to restrictions that require a value of owl:bottomObjectProperty or owl:bottomDataProperty: these properties relate nothing by design!";
        internal const string rulesuggB6 = "There should not be any individuals belonging to restrictions that require a filler in owl:Nothing: this class cannot contain individuals by design!";
        internal const string rulesuggT3 = "There should not be any individuals belonging to the complement of ObjectSomeValuesFrom(owl:topObjectProperty,owl:Thing): this property relates every pair of individuals by design!";

        internal static List<OWLIssue> ExecuteRule(OWLOntology ontology, OWLKnowledgeContext knowledgeContext)
        {
            List<OWLIssue> issues = new List<OWLIssue>();

            //T1/T2/B1/B2: mispositioning the reserved top/bottom property within a SubObjectPropertyOf/SubDataPropertyOf hierarchy is a modeling
            //smell (it forces the involved property to collapse to top/bottom, which is legal OWL2 but almost certainly not what was intended),
            //not a strict logical contradiction by itself -- so these are reported as Warning, exactly like OWLThingNothingAnalysis' T1/N1
            //(owl:Thing/owl:Nothing mispositioning) which is the direct structural analogue of this check at the class level
            if (ontology.GetSuperObjectPropertiesOf(RDFVocabulary.OWL.TOP_OBJECT_PROPERTY.ToEntity<OWLObjectProperty>()).Count > 0)
                issues.Add(new OWLIssue(
                    OWLEnums.OWLIssueSeverity.Warning,
                    rulename,
                    "Detected object property axioms causing reserved owl:topObjectProperty property to not be the root object property of the ontology",
                    rulesuggT1));

            if (ontology.GetSuperDataPropertiesOf(RDFVocabulary.OWL.TOP_DATA_PROPERTY.ToEntity<OWLDataProperty>()).Count > 0)
                issues.Add(new OWLIssue(
                    OWLEnums.OWLIssueSeverity.Warning,
                    rulename,
                    "Detected data property axioms causing reserved owl:topDataProperty property to not be the root data property of the ontology",
                    rulesuggT2));

            if (ontology.GetSubObjectPropertiesOf(RDFVocabulary.OWL.BOTTOM_OBJECT_PROPERTY.ToEntity<OWLObjectProperty>()).Count > 0)
                issues.Add(new OWLIssue(
                    OWLEnums.OWLIssueSeverity.Warning,
                    rulename,
                    "Detected object property axioms causing reserved owl:bottomObjectProperty property to not be the bottom object property of the ontology",
                    rulesuggB1));

            if (ontology.GetSubDataPropertiesOf(RDFVocabulary.OWL.BOTTOM_DATA_PROPERTY.ToEntity<OWLDataProperty>()).Count > 0)
                issues.Add(new OWLIssue(
                    OWLEnums.OWLIssueSeverity.Warning,
                    rulename,
                    "Detected data property axioms causing reserved owl:bottomDataProperty property to not be the bottom data property of the ontology",
                    rulesuggB2));

            //B3/B4: an actual assertion using the reserved bottom property as predicate IS a genuine contradiction (not just a modeling smell),
            //because owl:bottomObjectProperty/owl:bottomDataProperty are defined to always be empty -- so any instance stating otherwise is
            //logically false, exactly like OWLThingNothingAnalysis' N2 (individuals asserted to belong to owl:Nothing), which is also Error
            issues.AddRange(from opAsn
                            in knowledgeContext.ObjectPropertyAssertions
                            where opAsn.ObjectPropertyExpression.GetIRI().Equals(RDFVocabulary.OWL.BOTTOM_OBJECT_PROPERTY)
                            select new OWLIssue(
                                OWLEnums.OWLIssueSeverity.Error,
                                rulename,
                                "Detected object property assertion having owl:bottomObjectProperty as predicate: this is not allowed",
                                rulesuggB3));
            issues.AddRange(from dpAsn
                            in knowledgeContext.DataPropertyAssertions
                            where dpAsn.DataProperty.GetIRI().Equals(RDFVocabulary.OWL.BOTTOM_DATA_PROPERTY)
                            select new OWLIssue(
                                OWLEnums.OWLIssueSeverity.Error,
                                rulename,
                                "Detected data property assertion having owl:bottomDataProperty as predicate: this is not allowed",
                                rulesuggB4));

            //B5/B6: a restriction requiring such a value is legal as long as it has no members, while a single one makes the ontology inconsistent
            foreach (OWLClassExpression restriction in knowledgeContext.GetClassExpressionsOfType<OWLClassExpression>())
            {
                //Read the property and the class of the required value
                OWLExpression requiredProp;
                OWLClassExpression requiredClsExpr = null;
                switch (restriction)
                {
                    //ObjectSomeValuesFrom(OP,C) requires 1 filler
                    case OWLObjectSomeValuesFrom objSomeValuesFrom:
                        requiredProp = objSomeValuesFrom.ObjectPropertyExpression;
                        requiredClsExpr = objSomeValuesFrom.ClassExpression;
                        break;
                    //ObjectMinCardinality(N,OP[,C]) requires N fillers
                    case OWLObjectMinCardinality objMinCardinality when OWLEntailmentRefutation.GetCardinality(objMinCardinality.Cardinality) > 0:
                        requiredProp = objMinCardinality.ObjectPropertyExpression;
                        requiredClsExpr = objMinCardinality.ClassExpression;
                        break;
                    //ObjectExactCardinality(N,OP[,C]) requires N fillers too
                    case OWLObjectExactCardinality objExactCardinality when OWLEntailmentRefutation.GetCardinality(objExactCardinality.Cardinality) > 0:
                        requiredProp = objExactCardinality.ObjectPropertyExpression;
                        requiredClsExpr = objExactCardinality.ClassExpression;
                        break;
                    //DataSomeValuesFrom(DP,DR) requires 1 literal
                    case OWLDataSomeValuesFrom dtSomeValuesFrom:
                        requiredProp = dtSomeValuesFrom.DataProperty;
                        break;
                    //DataMinCardinality(N,DP[,DR]) requires N literals
                    case OWLDataMinCardinality dtMinCardinality when OWLEntailmentRefutation.GetCardinality(dtMinCardinality.Cardinality) > 0:
                        requiredProp = dtMinCardinality.DataProperty;
                        break;
                    //DataExactCardinality(N,DP[,DR]) requires N literals too
                    case OWLDataExactCardinality dtExactCardinality when OWLEntailmentRefutation.GetCardinality(dtExactCardinality.Cardinality) > 0:
                        requiredProp = dtExactCardinality.DataProperty;
                        break;
                    //Any other class expression requires no value, as a cardinality of zero does (a value named by the expression is asserted by the reasoner, then B3/B4 meet it)
                    default:
                        continue;
                }

                //The inverse of owl:bottomObjectProperty relates nothing as well
                RDFResource requiredPropIRI = requiredProp is OWLObjectInverseOf objInverseOf ? objInverseOf.ObjectProperty.GetIRI() : requiredProp.GetIRI();
                bool requiresBottomProperty = requiredPropIRI.Equals(RDFVocabulary.OWL.BOTTOM_OBJECT_PROPERTY) || requiredPropIRI.Equals(RDFVocabulary.OWL.BOTTOM_DATA_PROPERTY);
                if (requiresBottomProperty && knowledgeContext.GetAssertedMembers(restriction).Any())
                    issues.Add(new OWLIssue(
                        OWLEnums.OWLIssueSeverity.Error,
                        rulename,
                        $"Detected individuals belonging to restriction requiring a value of a bottom property: '{restriction.GetXML()}'",
                        rulesuggB5));

                //An unqualified cardinality takes its fillers from owl:Thing
                bool requiresNothingFiller = requiredClsExpr != null && requiredClsExpr.GetIRI().Equals(RDFVocabulary.OWL.NOTHING);
                if (requiresNothingFiller && knowledgeContext.GetAssertedMembers(restriction).Any())
                    issues.Add(new OWLIssue(
                        OWLEnums.OWLIssueSeverity.Error,
                        rulename,
                        $"Detected individuals belonging to restriction requiring a filler in owl:Nothing: '{restriction.GetXML()}'",
                        rulesuggB6));
            }

            //T3: owl:topObjectProperty relates every individual at least to itself, so nobody is out of the restriction asking for any of its fillers
            issues.AddRange(from complementOf
                            in knowledgeContext.GetClassExpressionsOfType<OWLObjectComplementOf>()
                            where complementOf.ClassExpression is OWLObjectSomeValuesFrom objSomeValuesFrom
                                   && objSomeValuesFrom.ObjectPropertyExpression.GetIRI().Equals(RDFVocabulary.OWL.TOP_OBJECT_PROPERTY)
                                   && objSomeValuesFrom.ClassExpression.GetIRI().Equals(RDFVocabulary.OWL.THING)
                            where knowledgeContext.GetAssertedMembers(complementOf).Any()
                            select new OWLIssue(
                                OWLEnums.OWLIssueSeverity.Error,
                                rulename,
                                $"Detected individuals belonging to complement denying owl:topObjectProperty: '{complementOf.GetXML()}'",
                                rulesuggT3));

            return issues;
        }
    }
}