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

using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using RDFSharp.Model;

namespace OWLSharp.Test.Ontology;

[TestClass]
public class OWLExpressionHelperTest
{
    #region Tests
    [TestMethod]
    public void ShouldRemoveDuplicates()
    {
        OWLDataOneOf dataOneOf = new OWLDataOneOf([new OWLLiteral(new RDFPlainLiteral("hello","en"))]);
        OWLNamedIndividual namedIdv = new OWLNamedIndividual(new RDFResource("ex:Mark"));

        List<OWLExpression>    expressions =
        [
            new OWLClass(RDFVocabulary.FOAF.PERSON),
            namedIdv,
            new OWLClass(RDFVocabulary.FOAF.AGENT),
            new OWLClass(RDFVocabulary.FOAF.PERSON),
            dataOneOf,
            dataOneOf,
            namedIdv
        ];

        Assert.HasCount(4, OWLExpressionHelper.RemoveDuplicates(expressions));
        Assert.IsEmpty(OWLExpressionHelper.RemoveDuplicates(new List<OWLExpression>()));
        Assert.IsEmpty(OWLExpressionHelper.RemoveDuplicates<OWLExpression>(null));
    }

    [TestMethod]
    [DataRow("5", "byte", "5", "decimal")]
    [DataRow("+05", "integer", "5", "decimal")]
    [DataRow("-5.50", "decimal", "-5.5", "decimal")]
    [DataRow("-0.0", "decimal", "0", "decimal")]
    [DataRow(".5", "decimal", "0.5", "decimal")]
    [DataRow("100", "integer", "100", "decimal")]
    [DataRow("0.0000010", "decimal", "0.000001", "decimal")]
    [DataRow("1234567890123456789012345678", "integer", "1234567890123456789012345678", "decimal")]
    [DataRow("0.1234567890123456789012345678", "decimal", "0.1234567890123456789012345678", "decimal")]
    [DataRow("red", "token", "red", "string")]
    [DataRow("5", "double", "5", "double")]
    [DataRow("true", "boolean", "true", "boolean")]
    [DataRow("1/2", "rational", "0.5", "decimal")]
    [DataRow("-6/4", "rational", "-1.5", "decimal")]
    [DataRow("0/7", "rational", "0", "decimal")]
    [DataRow("1/3", "rational", "0.3333333333333333333333333333", "decimal")]
    [DataRow("2/6", "rational", "0.3333333333333333333333333333", "decimal")]
    public void ShouldGetValueLiteral(string value, string datatype, string expectedValue, string expectedDatatype)
    {
        RDFDatatype Datatype(string name) => RDFDatatypeRegister.GetDatatype($"{(name == "rational" ? RDFVocabulary.OWL.BASE_URI : RDFVocabulary.XSD.BASE_URI)}{name}");

        Assert.IsTrue(new OWLLiteral(new RDFTypedLiteral(value, Datatype(datatype))).GetValueLiteral().Equals(new RDFTypedLiteral(expectedValue, Datatype(expectedDatatype))));
    }

    [TestMethod]
    public void ShouldGetValueLiteralOfPlainLiterals()
    {
        Assert.IsTrue(new OWLLiteral(new RDFPlainLiteral("red")).GetValueLiteral().Equals(new RDFTypedLiteral("red", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(new OWLLiteral(new RDFPlainLiteral("red", "en")).GetValueLiteral().Equals(new RDFPlainLiteral("red", "en")));
    }
    #endregion
}