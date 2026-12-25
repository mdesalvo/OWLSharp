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

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using RDFSharp.Model;
using RDFSharp.Query;

namespace OWLSharp.Test.Ontology;

[TestClass]
public class SWRLSubstringBeforeBuiltInTest
{
    #region Tests
    [TestMethod]
    public void ShouldCreateSubstringBeforeBuiltIn()
    {
        SWRLBuiltIn builtin = SWRLBuiltIn.SubstringBefore(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")));

        Assert.IsNotNull(builtin);
        Assert.IsNotNull(builtin.IRI);
        Assert.IsTrue(string.Equals("http://www.w3.org/2003/11/swrlb#substringBefore", builtin.IRI));
        Assert.IsNotNull(builtin.Arguments);
        Assert.HasCount(3, builtin.Arguments);
        Assert.IsTrue(builtin.Arguments[0] is SWRLVariableArgument vlarg
                      && vlarg.GetVariable().Equals(new RDFVariable("?X")));
        Assert.IsTrue(builtin.Arguments[1] is SWRLVariableArgument rlarg
                      && rlarg.GetVariable().Equals(new RDFVariable("?Y")));
        Assert.IsTrue(builtin.Arguments[2] is SWRLVariableArgument rlarg2
                      && rlarg2.GetVariable().Equals(new RDFVariable("?Z")));
        Assert.IsTrue(string.Equals("swrlb:substringBefore(?X,?Y,?Z)", builtin.ToString()));
        Assert.ThrowsExactly<SWRLException>(() => _ = SWRLBuiltIn.SubstringBefore(null, new SWRLVariableArgument(new RDFVariable("?Y"))));
        Assert.ThrowsExactly<SWRLException>(() => _ = SWRLBuiltIn.SubstringBefore(new SWRLVariableArgument(new RDFVariable("?X")), null));
    }

    [TestMethod]
    public void ShouldSerializeSubstringBeforeBuiltIn()
    {
        SWRLBuiltIn builtin = SWRLBuiltIn.SubstringBefore(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")));

        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#substringBefore\"><Variable IRI=\"urn:swrl:var#X\" /><Variable IRI=\"urn:swrl:var#Y\" /><Variable IRI=\"urn:swrl:var#Z\" /></BuiltInAtom>", OWLSerializer.SerializeObject(builtin)));
    }

    [TestMethod]
    public void ShouldDeserializeSubstringBeforeBuiltIn()
    {
        SWRLBuiltIn builtin = OWLSerializer.DeserializeObject<SWRLBuiltIn>(
            """<BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#substringBefore"><Variable IRI="urn:swrl:var#X" /><Variable IRI="urn:swrl:var#Y" /><Variable IRI="urn:swrl:var#Z" /></BuiltInAtom>""");

        Assert.IsNotNull(builtin);
        Assert.IsNotNull(builtin.IRI);
        Assert.IsTrue(string.Equals("http://www.w3.org/2003/11/swrlb#substringBefore", builtin.IRI));
        Assert.IsNotNull(builtin.Arguments);
        Assert.HasCount(3, builtin.Arguments);
        Assert.IsTrue(builtin.Arguments[0] is SWRLVariableArgument vlarg
                      && vlarg.GetVariable().Equals(new RDFVariable("?X")));
        Assert.IsTrue(builtin.Arguments[1] is SWRLVariableArgument rlarg
                      && rlarg.GetVariable().Equals(new RDFVariable("?Y")));
        Assert.IsTrue(builtin.Arguments[2] is SWRLVariableArgument rlarg2
                      && rlarg2.GetVariable().Equals(new RDFVariable("?Z")));
        Assert.IsTrue(string.Equals("swrlb:substringBefore(?X,?Y,?Z)", builtin.ToString()));
        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#substringBefore\"><Variable IRI=\"urn:swrl:var#X\" /><Variable IRI=\"urn:swrl:var#Y\" /><Variable IRI=\"urn:swrl:var#Z\" /></BuiltInAtom>", OWLSerializer.SerializeObject(builtin)));

        //Test string handling for empty builtIns

        SWRLBuiltIn emptyBuiltin = OWLSerializer.DeserializeObject<SWRLBuiltIn>(
            """<BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#substringBefore"></BuiltInAtom>""");

        Assert.IsTrue(string.Equals(string.Empty, emptyBuiltin.ToString()));
        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#substringBefore\" />", OWLSerializer.SerializeObject(emptyBuiltin)));
    }

    [TestMethod]
    public void ShouldEvaluateSubstringBeforeBuiltIn()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddColumn("?Z");
        antecedentResults.AddTextRow(["t", "tattoo", "attoo"]);
        antecedentResults.AddTextRow(["http://example.org/", "http://example.org/test", "test"]);

        SWRLBuiltIn builtin = SWRLBuiltIn.SubstringBefore(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(3, builtinResults.Columns);
        Assert.HasCount(2, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), "t"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Y"]?.ToString() ?? string.Empty), "tattoo"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Z"]?.ToString() ?? string.Empty), "attoo"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?X"]?.ToString() ?? string.Empty), "http://example.org/"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?Y"]?.ToString() ?? string.Empty), "http://example.org/test"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?Z"]?.ToString() ?? string.Empty), "test"));

        //Test with unexisting variables

        SWRLBuiltIn builtin2 = SWRLBuiltIn.SubstringBefore(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?F"))); //unexisting
        RDFTable builtinResults2 = builtin2.EvaluateOnAntecedent(antecedentResults);
        Assert.IsNotNull(builtinResults2);
        Assert.HasCount(3, builtinResults2.Columns);
        Assert.HasCount(0, builtinResults2.Rows);

        SWRLBuiltIn builtin3 = SWRLBuiltIn.SubstringBefore(
            new SWRLVariableArgument(new RDFVariable("?F")),  //unexisting
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")));
        RDFTable builtinResults3 = builtin3.EvaluateOnAntecedent(antecedentResults);
        Assert.IsNotNull(builtinResults3);
        Assert.HasCount(4, builtinResults3.Columns);
        Assert.HasCount(2, builtinResults3.Rows);
        Assert.IsTrue(string.Equals((builtinResults3.Rows[0][0]?.ToString() ?? string.Empty), "t"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[0][1]?.ToString() ?? string.Empty), "tattoo"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[0][2]?.ToString() ?? string.Empty), "attoo"));
        //The separator never occurs in the source: as in XPath fn:substring-before the result is the zero-length string
        Assert.IsTrue(string.Equals((builtinResults3.Rows[0][3]?.ToString() ?? string.Empty), ""));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[1][0]?.ToString() ?? string.Empty), "http://example.org/"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[1][1]?.ToString() ?? string.Empty), "http://example.org/test"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[1][2]?.ToString() ?? string.Empty), "test"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[1][3]?.ToString() ?? string.Empty), ""));

        //Test exception on unknown builtIn
        Assert.ThrowsExactly<SWRLException>(() => _ = new SWRLBuiltIn
        {
            IRI = "http://www.w3.org/2003/11/swrlb#example",
            Arguments = [
                new SWRLVariableArgument(new RDFVariable("?X")),
                new SWRLVariableArgument(new RDFVariable("?Y"))
            ]
        }.EvaluateOnAntecedent(antecedentResults));

        //Test exception on bad-formed builtIn
        Assert.ThrowsExactly<SWRLException>(() => _ = new SWRLBuiltIn
        {
            IRI = "http://www.w3.org/2003/11/swrlb#substringBefore",
            Arguments = [
                new SWRLVariableArgument(new RDFVariable("?V"))
            ]
        }.EvaluateOnAntecedent(antecedentResults));
    }

    [TestMethod]
    public void ShouldEvaluateSubstringBeforeBuiltInWithRightArgumentSTR()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Z");
        antecedentResults.AddTextRow(["t", "attoo"]);
        antecedentResults.AddTextRow(["", "tat"]);

        SWRLBuiltIn builtin = SWRLBuiltIn.SubstringBefore(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLLiteralArgument(new RDFPlainLiteral("tattoo")),
            new SWRLVariableArgument(new RDFVariable("?Z")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(2, builtinResults.Columns);
        Assert.HasCount(2, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), "t"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Z"]?.ToString() ?? string.Empty), "attoo"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?X"]?.ToString() ?? string.Empty), ""));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?Z"]?.ToString() ?? string.Empty), "tat"));
    }

    [TestMethod]
    public void ShouldEvaluateSubstringBeforeBuiltInWithRightArgumentEmptySTR()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Z");
        antecedentResults.AddTextRow(["", "attoo"]);
        antecedentResults.AddTextRow(["tattoo", "tat"]);

        SWRLBuiltIn builtin = SWRLBuiltIn.SubstringBefore(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLLiteralArgument(RDFPlainLiteral.Empty),
            new SWRLVariableArgument(new RDFVariable("?Z")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(2, builtinResults.Columns);
        Assert.HasCount(1, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), ""));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Z"]?.ToString() ?? string.Empty), "attoo"));
    }

    [TestMethod]
    public void ShouldEvaluateSubstringBeforeBuiltInWithRightArgumentSEP()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow(["t", "tattoo"]);
        antecedentResults.AddTextRow(["http://example.org", "http://tattoo.org/test"]);

        SWRLBuiltIn builtin = SWRLBuiltIn.SubstringBefore(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLLiteralArgument(new RDFTypedLiteral("attoo", RDFModelEnums.RDFDatatypes.XSD_STRING)));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(2, builtinResults.Columns);
        Assert.HasCount(1, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), "t"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Y"]?.ToString() ?? string.Empty), "tattoo"));
    }

    [TestMethod]
    public void ShouldEvaluateSubstringBeforeBuiltInWithRightArgumentEmptySEP()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow(["", "tattoo"]);
        antecedentResults.AddTextRow(["http://example.org", "http://tattoo.org/test"]);

        SWRLBuiltIn builtin = SWRLBuiltIn.SubstringBefore(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLLiteralArgument(new RDFTypedLiteral("", RDFModelEnums.RDFDatatypes.XSD_STRING)));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(2, builtinResults.Columns);
        Assert.HasCount(1, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), ""));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Y"]?.ToString() ?? string.Empty), "tattoo"));
    }

    [TestMethod]
    public void ShouldEvaluateSubstringBeforeBuiltInWithSeparatorNotOccurring()
    {
        //A separator that does not occur in the source leaves nothing before it, as in XPath fn:substring-before
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow(["Vallerosa"]);
        antecedentResults.AddTextRow(["Valle Rosa"]);

        SWRLBuiltIn builtin = SWRLBuiltIn.SubstringBefore(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLLiteralArgument(new RDFPlainLiteral(" ")));

        //The first variable is bound to the text before the first space: empty when the source has no space
        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.HasCount(2, builtinResults.Columns);
        Assert.HasCount(2, builtinResults.Rows);
        Assert.AreEqual("", builtinResults.Rows[0]["?X"]?.ToString());
        Assert.AreEqual("Valle", builtinResults.Rows[1]["?X"]?.ToString());
    }

    [TestMethod]
    public void ShouldEvaluateSubstringBeforeBuiltInBindingFirstArgument()
    {
        //The first variable has no column: the built-in adds it and fills it with the computed value of the rows it can compute
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddColumn("?Z");
        antecedentResults.AddTextRow(["abracadabra", "bra"]);
        antecedentResults.AddTextRow(["hello@EN", "ll"]);
        antecedentResults.AddTextRow(["hello^^http://www.w3.org/2001/XMLSchema#string", "lo"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", "x"]);
        antecedentResults.AddTextRow([null, "bra"]);
        antecedentResults.AddTextRow(["abracadabra", null]);

        SWRLBuiltIn builtin = SWRLBuiltIn.SubstringBefore(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        string[][] expectedRows = [
            ["abracadabra", "bra", "a"],
            ["hello@EN", "ll", "he"],
            ["hello^^http://www.w3.org/2001/XMLSchema#string", "lo", "hel"]
        ];
        Assert.IsNotNull(builtinResults);
        Assert.HasCount(3, builtinResults.Columns);
        Assert.AreEqual("?X", builtinResults.Columns[2].Name);
        Assert.HasCount(3, builtinResults.Rows);
        for (int i = 0; i < expectedRows.Length; i++)
            for (int j = 0; j < expectedRows[i].Length; j++)
                Assert.AreEqual(expectedRows[i][j], builtinResults.Rows[i][j]?.ToString());
        //The incoming table keeps its own columns
        Assert.HasCount(2, antecedentResults.Columns);
    }

    [TestMethod]
    public void ShouldEvaluateSubstringBeforeBuiltInInPredicateMode()
    {
        //The first variable is bound: a row is kept only when its first cell holds the computed value
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddColumn("?Z");
        antecedentResults.AddTextRow(["a", "abracadabra", "bra"]);
        antecedentResults.AddTextRow(["zzz", "abracadabra", "bra"]);
        antecedentResults.AddTextRow(["a@EN", "abracadabra", "bra"]);
        antecedentResults.AddTextRow(["a^^http://www.w3.org/2001/XMLSchema#string", "abracadabra", "bra"]);
        antecedentResults.AddTextRow(["he", "hello@EN", "ll"]);
        antecedentResults.AddTextRow(["zzz", "hello@EN", "ll"]);
        antecedentResults.AddTextRow(["hel", "hello^^http://www.w3.org/2001/XMLSchema#string", "lo"]);
        antecedentResults.AddTextRow(["zzz", "hello^^http://www.w3.org/2001/XMLSchema#string", "lo"]);
        antecedentResults.AddTextRow([null, "abracadabra", "bra"]);

        SWRLBuiltIn builtin = SWRLBuiltIn.SubstringBefore(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        string[][] expectedRows = [
            ["a", "abracadabra", "bra"],
            ["a^^http://www.w3.org/2001/XMLSchema#string", "abracadabra", "bra"],
            ["he", "hello@EN", "ll"],
            ["hel", "hello^^http://www.w3.org/2001/XMLSchema#string", "lo"]
        ];
        Assert.IsNotNull(builtinResults);
        Assert.HasCount(3, builtinResults.Columns);
        Assert.HasCount(4, builtinResults.Rows);
        for (int i = 0; i < expectedRows.Length; i++)
            for (int j = 0; j < expectedRows[i].Length; j++)
                Assert.AreEqual(expectedRows[i][j], builtinResults.Rows[i][j]?.ToString());
    }

    [TestMethod]
    public void ShouldEvaluateSubstringBeforeBuiltInWithUnexistingNonFirstArgument()
    {
        //A non-first variable with no column is unbound: no row can satisfy the built-in whether the first variable is bound or not
        RDFTable bindingResults = new RDFTable();
        bindingResults.AddColumn("?Y");
        bindingResults.AddColumn("?Z");
        bindingResults.AddTextRow(["abracadabra", "bra"]);
        RDFTable predicateResults = new RDFTable();
        predicateResults.AddColumn("?X");
        predicateResults.AddColumn("?Y");
        predicateResults.AddColumn("?Z");
        predicateResults.AddTextRow(["a", "abracadabra", "bra"]);

        SWRLBuiltIn builtin1 = SWRLBuiltIn.SubstringBefore(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?F")),
            new SWRLVariableArgument(new RDFVariable("?Z")));
        RDFTable bindingTable1 = builtin1.EvaluateOnAntecedent(bindingResults);
        Assert.HasCount(3, bindingTable1.Columns);
        Assert.IsEmpty(bindingTable1.Rows);
        RDFTable predicateTable1 = builtin1.EvaluateOnAntecedent(predicateResults);
        Assert.HasCount(3, predicateTable1.Columns);
        Assert.IsEmpty(predicateTable1.Rows);

        SWRLBuiltIn builtin2 = SWRLBuiltIn.SubstringBefore(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?F")));
        RDFTable bindingTable2 = builtin2.EvaluateOnAntecedent(bindingResults);
        Assert.HasCount(3, bindingTable2.Columns);
        Assert.IsEmpty(bindingTable2.Rows);
        RDFTable predicateTable2 = builtin2.EvaluateOnAntecedent(predicateResults);
        Assert.HasCount(3, predicateTable2.Columns);
        Assert.IsEmpty(predicateTable2.Rows);
    }
    #endregion
}

