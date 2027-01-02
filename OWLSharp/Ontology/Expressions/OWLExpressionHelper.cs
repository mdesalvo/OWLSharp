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

using RDFSharp.Model;
using RDFSharp.Query;
using System.Collections.Generic;
using System.Globalization;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLExpressionHelper simplifies expression modeling with a set of facilities
    /// </summary>
    public static class OWLExpressionHelper
    {
        #region Methods
        /// <summary>
        /// Gets an entity of the given type from the given RDF resource
        /// </summary>
        public static T ToEntity<T>(this RDFResource iri) where T : IOWLEntity
        {
            object entity = null;
            switch (typeof(T).Name)
            {
                case nameof(OWLClass):
                    entity = new OWLClass(iri);
                    break;
                case nameof(OWLDatatype):
                    entity = new OWLDatatype(iri);
                    break;
                case nameof(OWLNamedIndividual):
                    entity = new OWLNamedIndividual(iri);
                    break;
                case nameof(OWLAnnotationProperty):
                    entity = new OWLAnnotationProperty(iri);
                    break;
                case nameof(OWLDataProperty):
                    entity = new OWLDataProperty(iri);
                    break;
                case nameof(OWLObjectProperty):
                    entity = new OWLObjectProperty(iri);
                    break;
            }
            return (T)entity;
        }

        /// <summary>
        /// Removes the duplicate expressions from the given list
        /// </summary>
        internal static List<T> RemoveDuplicates<T>(List<T> expressions) where T : OWLExpression
        {
            #region Guards
            if (expressions == null || expressions.Count == 0)
                return new List<T>();
            #endregion

#if NET8_0_OR_GREATER
            HashSet<long> lookup = new HashSet<long>(expressions.Count);
#else
            HashSet<long> lookup = new HashSet<long>();
#endif
            List<T> deduplicatedExpressions = new List<T>(expressions.Count);
            foreach (T expression in expressions)
            {
                if (lookup.Add(expression.GetIRI().PatternMemberID))
                    deduplicatedExpressions.Add(expression);
            }
            return deduplicatedExpressions;
        }

        /// <summary>
        /// Gets the RDFLiteral standing for the value of the given literal, the same for all the literals denoting that value
        /// </summary>
        internal static RDFLiteral GetValueLiteral(this OWLLiteral literal)
        {
            //A plain literal without language is written short for the xsd:string one (RDF 1.1 Concepts 3.3)
            RDFLiteral writtenLiteral = literal.GetLiteral();
            if (writtenLiteral is RDFPlainLiteral plainLiteral)
                return plainLiteral.HasLanguage() ? writtenLiteral : new RDFTypedLiteral(plainLiteral.Value, RDFModelEnums.RDFDatatypes.XSD_STRING);

            //Datatypes sharing a value space give the same value to different literals: "5"^^xsd:byte and "5.0"^^xsd:decimal are one number
            RDFModelEnums.RDFDatatypes writtenDatatype = ((RDFTypedLiteral)writtenLiteral).Datatype.TargetDatatype;
            RDFModelEnums.RDFDatatypes valueSpace = GetValueSpaceOfDatatype(writtenDatatype);
            switch (valueSpace)
            {
                //A string or an instant is written in the same way under each of its datatypes
                case RDFModelEnums.RDFDatatypes.XSD_STRING:
                case RDFModelEnums.RDFDatatypes.XSD_DATETIME:
                    return new RDFTypedLiteral(writtenLiteral.Value, valueSpace);

                //A price of "14.50" is the same as one of "14.5", but RDFSharp keeps the trailing zeros and compares literals by their text:
                //writing the number without them gives both the same text
                case RDFModelEnums.RDFDatatypes.XSD_DECIMAL when decimal.TryParse(writtenLiteral.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal number):
                    return new RDFTypedLiteral(number.ToString("0.############################", CultureInfo.InvariantCulture), RDFModelEnums.RDFDatatypes.XSD_DECIMAL);

                //A rational is the number its fraction gives: "1/2" and "2/4" are the same as "0.5"
                case RDFModelEnums.RDFDatatypes.XSD_DECIMAL when writtenDatatype == RDFModelEnums.RDFDatatypes.OWL_RATIONAL:
                    return new RDFTypedLiteral(RDFArithmeticEngine.ComputeOWLRationalValue((RDFTypedLiteral)writtenLiteral).ToString("0.############################", CultureInfo.InvariantCulture), RDFModelEnums.RDFDatatypes.XSD_DECIMAL);

                //The other datatypes share their value space with none
                default:
                    return writtenLiteral;
            }
        }

        /// <summary>
        /// Gets the widest datatype of the OWL 2 datatype map written like the given one and sharing its value space (Structural Specification 4)
        /// </summary>
        internal static RDFModelEnums.RDFDatatypes GetValueSpaceOfDatatype(RDFModelEnums.RDFDatatypes datatype)
        {
            switch (datatype)
            {
                //The integer datatypes are subsets of the decimals, which are rational and real numbers; xsd:float and xsd:double are disjoint from them
                case RDFModelEnums.RDFDatatypes.OWL_REAL:
                case RDFModelEnums.RDFDatatypes.OWL_RATIONAL:
                case RDFModelEnums.RDFDatatypes.XSD_DECIMAL:
                case RDFModelEnums.RDFDatatypes.XSD_INTEGER:
                case RDFModelEnums.RDFDatatypes.XSD_LONG:
                case RDFModelEnums.RDFDatatypes.XSD_INT:
                case RDFModelEnums.RDFDatatypes.XSD_SHORT:
                case RDFModelEnums.RDFDatatypes.XSD_BYTE:
                case RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDLONG:
                case RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDINT:
                case RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDSHORT:
                case RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDBYTE:
                case RDFModelEnums.RDFDatatypes.XSD_NONNEGATIVEINTEGER:
                case RDFModelEnums.RDFDatatypes.XSD_POSITIVEINTEGER:
                case RDFModelEnums.RDFDatatypes.XSD_NONPOSITIVEINTEGER:
                case RDFModelEnums.RDFDatatypes.XSD_NEGATIVEINTEGER:
                    return RDFModelEnums.RDFDatatypes.XSD_DECIMAL;

                //The datatypes derived from xsd:string are subsets of the strings, which xsd:anyURI and the binary ones are not
                case RDFModelEnums.RDFDatatypes.XSD_STRING:
                case RDFModelEnums.RDFDatatypes.XSD_NORMALIZEDSTRING:
                case RDFModelEnums.RDFDatatypes.XSD_TOKEN:
                case RDFModelEnums.RDFDatatypes.XSD_LANGUAGE:
                case RDFModelEnums.RDFDatatypes.XSD_NAME:
                case RDFModelEnums.RDFDatatypes.XSD_NCNAME:
                case RDFModelEnums.RDFDatatypes.XSD_NMTOKEN:
                case RDFModelEnums.RDFDatatypes.XSD_ID:
                    return RDFModelEnums.RDFDatatypes.XSD_STRING;

                //A duration without years and months is still a duration
                case RDFModelEnums.RDFDatatypes.XSD_DURATION:
                case RDFModelEnums.RDFDatatypes.XSD_DAYTIMEDURATION:
                    return RDFModelEnums.RDFDatatypes.XSD_DURATION;

                //An instant with its time zone is still an instant
                case RDFModelEnums.RDFDatatypes.XSD_DATETIME:
                case RDFModelEnums.RDFDatatypes.XSD_DATETIMESTAMP:
                    return RDFModelEnums.RDFDatatypes.XSD_DATETIME;

                //Any other datatype has a value space of its own
                default:
                    return datatype;
            }
        }

        /// <summary>
        /// Gives the bounds of the given integer datatype (XSD 1.1 Part 2, 3.4), null for any other data range
        /// </summary>
        /// <remarks>The limits of decimal stand for the missing bounds, being beyond those of every bounded datatype.</remarks>
        internal static (decimal Min, decimal Max)? GetIntegerIntervalOf(OWLDataRangeExpression dataRangeExpression)
        {
            //Only datatypes are searched: a restriction or an enumeration is not an integer datatype
            if (!dataRangeExpression.IsDatatype)
                return null;

            //Each integer datatype tells by itself its interval
            switch (dataRangeExpression.GetIRI().ToString().GetEnumFromDatatype())
            {
                case RDFModelEnums.RDFDatatypes.XSD_INTEGER:
                    return (decimal.MinValue, decimal.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_NONNEGATIVEINTEGER:
                    return (0, decimal.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_POSITIVEINTEGER:
                    return (1, decimal.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_NONPOSITIVEINTEGER:
                    return (decimal.MinValue, 0);
                case RDFModelEnums.RDFDatatypes.XSD_NEGATIVEINTEGER:
                    return (decimal.MinValue, -1);
                case RDFModelEnums.RDFDatatypes.XSD_LONG:
                    return (long.MinValue, long.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_INT:
                    return (int.MinValue, int.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_SHORT:
                    return (short.MinValue, short.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_BYTE:
                    return (sbyte.MinValue, sbyte.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDLONG:
                    return (0, ulong.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDINT:
                    return (0, uint.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDSHORT:
                    return (0, ushort.MaxValue);
                case RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDBYTE:
                    return (0, byte.MaxValue);
                //Any other datatype is not an interval of integers
                default:
                    return null;
            }
        }

        /// <summary>
        /// Gets the number written in a cardinality restriction
        /// </summary>
        internal static uint GetCardinality(string cardinality)
            => uint.Parse(cardinality, CultureInfo.InvariantCulture);
        #endregion
    }
}