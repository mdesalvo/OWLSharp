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
using RDFSharp.Query;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OWLSharp.Reasoner
{
    internal static class OWLABoxDataValueSpaceEntailment
    {
        #region Types
        /// <summary>
        /// The literals of a data property allowed to a member of a restriction requiring some of them.
        /// </summary>
        internal sealed class MemberLiterals
        {
            //The individual that must have the literals
            internal OWLIndividualExpression MemberIdv { get; set; }

            //The data property that must have them
            internal OWLDataProperty DataProperty { get; set; }

            //How many different values the restriction requires at least
            internal uint RequiredCount { get; set; }

            //The literals respecting every data range of the member and not denied to it, once for each value
            internal List<OWLLiteral> AllowedLiterals { get; set; }
        }
        #endregion

        internal static readonly string rulename = nameof(OWLEnums.OWLReasonerRules.ABoxDataValueSpaceEntailment);

        internal static List<OWLInference> ExecuteRule(OWLOntology ontology, OWLKnowledgeContext knowledgeContext)
        {
            List<OWLInference> inferences = new List<OWLInference>();

            //ClassAssertion(DataSomeValuesFrom(DP,DR),I) ^ [LIT is the only value allowed] -> DataPropertyAssertion(DP,I,LIT)
            //ClassAssertion(DataMinCardinality(N,DP,DR),I) ^ [LIT1..LITN are the only values allowed] -> DataPropertyAssertion(DP,I,LIT1) ^ ... ^ DataPropertyAssertion(DP,I,LITN)
            foreach (MemberLiterals memberLiterals in GetAllowedLiteralsOfMembers(ontology, knowledgeContext))
            {
                //With more values than required nobody knows which ones the individual has, with less of them it is up to the validator
                if (memberLiterals.AllowedLiterals.Count != memberLiterals.RequiredCount)
                    continue;

                //The individual must have all the allowed values
                foreach (OWLLiteral allowedLiteral in memberLiterals.AllowedLiterals)
                {
                    OWLDataPropertyAssertion inference = new OWLDataPropertyAssertion(memberLiterals.DataProperty, allowedLiteral) { IndividualExpression=memberLiterals.MemberIdv, IsInference=true };
                    inference.GetXML();
                    inferences.Add(new OWLInference(rulename, inference));
                }
            }

            return inferences;
        }

        /// <summary>
        /// Gives the literals allowed to each member of the restrictions requiring some of them, when the data ranges tell which ones they are
        /// </summary>
        internal static List<MemberLiterals> GetAllowedLiteralsOfMembers(OWLOntology ontology, OWLKnowledgeContext knowledgeContext)
        {
            List<MemberLiterals> allowedLiteralsOfMembers = new List<MemberLiterals>();

            //Members already met in the current restriction and values already allowed to the current member
            HashSet<long> visitedMemberIDs = new HashSet<long>();
            HashSet<string> allowedValues = new HashSet<string>(StringComparer.Ordinal);

            //Data ranges of each data property and DataAllValuesFrom restrictions of each individual: collected only if some member requires values
            Lazy<ILookup<long, OWLDataRangeExpression>> rangesByProperty = new Lazy<ILookup<long, OWLDataRangeExpression>>(() =>
                ontology.GetDataPropertyAxiomsOfType<OWLDataPropertyRange>()
                        .ToLookup(ax => ax.DataProperty.GetIRI().PatternMemberID, ax => ax.DataRangeExpression));
            Lazy<ILookup<long, OWLDataAllValuesFrom>> allValuesFromsByMember = new Lazy<ILookup<long, OWLDataAllValuesFrom>>(() =>
                knowledgeContext.GetClassExpressionsOfType<OWLDataAllValuesFrom>()
                                .SelectMany(knowledgeContext.GetAssertedMembers, (avf, idv) => (AllValuesFrom: avf, MemberID: idv.GetIRI().PatternMemberID))
                                .ToLookup(member => member.MemberID, member => member.AllValuesFrom));

            //Find the restrictions that require values from their members
            foreach (OWLClassExpression restriction in knowledgeContext.GetClassExpressionsOfType<OWLClassExpression>())
            {
                //Read the property, the data range and the number of the required values
                OWLDataProperty dtProp;
                OWLDataRangeExpression dtRange;
                uint requiredCount;
                switch (restriction)
                {
                    //DataSomeValuesFrom(DP,DR) requires 1 value
                    case OWLDataSomeValuesFrom dtSomeValuesFrom:
                        dtProp = dtSomeValuesFrom.DataProperty;
                        dtRange = dtSomeValuesFrom.DataRangeExpression;
                        requiredCount = 1;
                        break;
                    //DataMinCardinality(N,DP[,DR]) requires N values
                    case OWLDataMinCardinality dtMinCardinality when OWLEntailmentRefutation.GetCardinality(dtMinCardinality.Cardinality) > 0:
                        dtProp = dtMinCardinality.DataProperty;
                        dtRange = dtMinCardinality.DataRangeExpression;
                        requiredCount = OWLEntailmentRefutation.GetCardinality(dtMinCardinality.Cardinality);
                        break;
                    //DataExactCardinality(N,DP[,DR]) requires N values too
                    case OWLDataExactCardinality dtExactCardinality when OWLEntailmentRefutation.GetCardinality(dtExactCardinality.Cardinality) > 0:
                        dtProp = dtExactCardinality.DataProperty;
                        dtRange = dtExactCardinality.DataRangeExpression;
                        requiredCount = OWLEntailmentRefutation.GetCardinality(dtExactCardinality.Cardinality);
                        break;
                    //Any other class expression requires no value, as a cardinality of zero does
                    default:
                        continue;
                }

                //Forget the members of the previous restriction: an individual belonging to both must be checked for each of them
                visitedMemberIDs.Clear();

                //Find the literals allowed to each member of the restriction
                long dtPropID = dtProp.GetIRI().PatternMemberID;
                foreach (OWLIndividualExpression memberIdv in knowledgeContext.GetAssertedMembers(restriction))
                {
                    //Skip a member already met through another of its classes: the validator would repeat its error
                    long memberID = memberIdv.GetIRI().PatternMemberID;
                    if (!visitedMemberIDs.Add(memberID))
                        continue;

                    //Start from the data ranges of the property
                    List<OWLDataRangeExpression> dtRanges = new List<OWLDataRangeExpression>(rangesByProperty.Value[dtPropID]);

                    //Add the data range of the restriction, if it has one
                    if (dtRange != null)
                        dtRanges.Add(dtRange);

                    //Add the data ranges of the DataAllValuesFrom restrictions that the member has on the same property
                    dtRanges.AddRange(
                        from allValuesFrom
                        in allValuesFromsByMember.Value[memberID]
                        where allValuesFrom.DataProperty.GetIRI().PatternMemberID == dtPropID
                        select allValuesFrom.DataRangeExpression);

                    //Get the literals to check: skip the member if its data ranges do not tell them
                    List<OWLLiteral> candidateLiterals = GetCandidateLiteralsOfDataRanges(dtRanges);
                    if (candidateLiterals == null)
                        continue;

                    //Add the data range of all the values but those denied to the member
                    List<OWLLiteral> deniedLiterals = knowledgeContext.GetDeniedLiterals(dtProp, memberIdv);
                    if (deniedLiterals.Count > 0)
                        dtRanges.Add(new OWLDataComplementOf(new OWLDataOneOf(deniedLiterals)));

                    //Forget the values of the previous member: the same value may be allowed to both
                    allowedValues.Clear();

                    //Keep the literals that belong to all the data ranges, counting once those with the same value
                    List<OWLLiteral> allowedLiterals = new List<OWLLiteral>();
                    foreach (OWLLiteral candidateLiteral in candidateLiterals)
                    {
                        if (dtRanges.TrueForAll(dr => ontology.CheckIsLiteralOf(dr, candidateLiteral)) && allowedValues.Add(candidateLiteral.GetValueLiteral().ToString()))
                            allowedLiterals.Add(candidateLiteral);
                    }

                    //Give the member with its allowed literals and with the number of those it requires
                    allowedLiteralsOfMembers.Add(
                        new MemberLiterals
                        {
                            MemberIdv=memberIdv,
                            DataProperty=dtProp,
                            RequiredCount=requiredCount,
                            AllowedLiterals=allowedLiterals
                        });
                }
            }

            return allowedLiteralsOfMembers;
        }

        /// <summary>
        /// Gives the only literals that may belong to all the given data ranges, null when the data ranges do not tell them
        /// </summary>
        private static List<OWLLiteral> GetCandidateLiteralsOfDataRanges(List<OWLDataRangeExpression> dtRanges)
        {
            //An enumeration already lists them
            OWLDataOneOf enumeration = dtRanges.OfType<OWLDataOneOf>().FirstOrDefault();
            if (enumeration != null)
                return enumeration.Literals;

            //Collect the datatypes of the data ranges, including those restricted by facets
            List<OWLDatatypeRestriction> dtRestrictions = dtRanges.OfType<OWLDatatypeRestriction>().ToList();
            List<OWLDatatype> datatypes = dtRanges.OfType<OWLDatatype>().Concat(dtRestrictions.Select(dr => dr.Datatype)).ToList();

            //Find their value spaces (strings, numbers, instants...), leaving out the unknown datatypes
            List<RDFModelEnums.RDFDatatypes> valueSpaces = datatypes.Select(dt => OWLExpressionHelper.GetValueSpaceOfDatatype(dt.GetIRI().ToString().GetEnumFromDatatype()))
                                                                    .Where(vs => vs != RDFModelEnums.RDFDatatypes.RDFS_LITERAL)
                                                                    .Distinct()
                                                                    .ToList();

            //Without value spaces nothing tells which literals to check
            if (valueSpaces.Count == 0)
                return null;

            //Different value spaces have no literal in common: a string is never a number
            if (valueSpaces.Count > 1)
                return new List<OWLLiteral>();

            //Boolean datatypes just bind True/False
            RDFModelEnums.RDFDatatypes valueSpace = valueSpaces[0];
            if (valueSpace == RDFModelEnums.RDFDatatypes.XSD_BOOLEAN)
                return new List<OWLLiteral> { new OWLLiteral(RDFTypedLiteral.True), new OWLLiteral(RDFTypedLiteral.False) };

            //Integer datatypes have bounds of their own, depending on their nature
            List<RDFTypedLiteral> lowerBounds = new List<RDFTypedLiteral>();
            List<RDFTypedLiteral> upperBounds = new List<RDFTypedLiteral>();
            foreach (OWLDatatype datatype in datatypes)
            {
                (decimal Min, decimal Max) interval = OWLEntailmentTranslator.GetIntegerIntervalOf(datatype)
                                                       ?? (decimal.MinValue, decimal.MaxValue);
                if (interval.Min != decimal.MinValue)
                    lowerBounds.Add(new RDFTypedLiteral(interval.Min.ToString(CultureInfo.InvariantCulture), RDFModelEnums.RDFDatatypes.XSD_INTEGER));
                if (interval.Max != decimal.MaxValue)
                    upperBounds.Add(new RDFTypedLiteral(interval.Max.ToString(CultureInfo.InvariantCulture), RDFModelEnums.RDFDatatypes.XSD_INTEGER));
            }

            //Facets bound numbers and instants: a bound of another kind restricts nothing (as in CheckIsLiteralOf)
            foreach (OWLFacetRestriction facet in dtRestrictions.SelectMany(dr => dr.FacetRestrictions ?? Enumerable.Empty<OWLFacetRestriction>()))
                if (facet.Literal.GetLiteral() is RDFTypedLiteral facetedLiteral
                     && (facetedLiteral.HasDecimalDatatype() || facetedLiteral.HasDatetimeDatatype())
                     && OWLExpressionHelper.GetValueSpaceOfDatatype(facetedLiteral.Datatype.TargetDatatype) == valueSpace)
                {
                    if (string.Equals(facet.FacetIRI, RDFVocabulary.XSD.MIN_INCLUSIVE.ToString()) || string.Equals(facet.FacetIRI, RDFVocabulary.XSD.MIN_EXCLUSIVE.ToString()))
                        lowerBounds.Add(facetedLiteral);
                    if (string.Equals(facet.FacetIRI, RDFVocabulary.XSD.MAX_INCLUSIVE.ToString()) || string.Equals(facet.FacetIRI, RDFVocabulary.XSD.MAX_EXCLUSIVE.ToString()))
                        upperBounds.Add(facetedLiteral);
                }

            //Without a bound on each side the literals are infinite
            if (lowerBounds.Count == 0 || upperBounds.Count == 0)
                return null;

            //Only the strictest bounds matter: the highest of the lower ones and the lowest of the upper ones
            RDFTypedLiteral highestLowerBound = lowerBounds.Aggregate((highest, bound) => RDFQueryUtilities.CompareRDFPatternMembers(bound, highest) > 0 ? bound : highest);
            RDFTypedLiteral lowestUpperBound = upperBounds.Aggregate((lowest, bound) => RDFQueryUtilities.CompareRDFPatternMembers(lowest, bound) > 0 ? bound : lowest);

            //When they meet or cross only these two literals are worth checking: nothing else fits in between
            if (RDFQueryUtilities.CompareRDFPatternMembers(highestLowerBound, lowestUpperBound) >= 0)
                return new List<OWLLiteral> { new OWLLiteral(highestLowerBound), new OWLLiteral(lowestUpperBound) };

            //Otherwise other literals may fit in between: they are not searched
            return null;
        }
    }
}