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
public class SWRLNormalizeSpaceBuiltInTest
{
    #region Tests
    [TestMethod]
    public void ShouldCreateNormalizeSpaceBuiltIn()
    {
        SWRLBuiltIn builtin = SWRLBuiltIn.NormalizeSpace(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")));

        Assert.IsNotNull(builtin);
        Assert.IsNotNull(builtin.IRI);
        Assert.IsTrue(string.Equals("http://www.w3.org/2003/11/swrlb#normalizeSpace", builtin.IRI));
        Assert.IsNotNull(builtin.Arguments);
        Assert.HasCount(2, builtin.Arguments);
        Assert.IsTrue(builtin.Arguments[0] is SWRLVariableArgument vlarg
                      && vlarg.GetVariable().Equals(new RDFVariable("?X")));
        Assert.IsTrue(builtin.Arguments[1] is SWRLVariableArgument rlarg
                      && rlarg.GetVariable().Equals(new RDFVariable("?Y")));
        Assert.IsTrue(string.Equals("swrlb:normalizeSpace(?X,?Y)", builtin.ToString()));
        Assert.ThrowsExactly<SWRLException>(() => _ = SWRLBuiltIn.NormalizeSpace(null, new SWRLVariableArgument(new RDFVariable("?Y"))));
        Assert.ThrowsExactly<SWRLException>(() => _ = SWRLBuiltIn.NormalizeSpace(new SWRLVariableArgument(new RDFVariable("?X")), null));
    }

    [TestMethod]
    public void ShouldSerializeNormalizeSpaceBuiltIn()
    {
        SWRLBuiltIn builtin = SWRLBuiltIn.NormalizeSpace(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")));

        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#normalizeSpace\"><Variable IRI=\"urn:swrl:var#X\" /><Variable IRI=\"urn:swrl:var#Y\" /></BuiltInAtom>", OWLSerializer.SerializeObject(builtin)));
    }

    [TestMethod]
    public void ShouldDeserializeNormalizeSpaceBuiltIn()
    {
        SWRLBuiltIn builtin = OWLSerializer.DeserializeObject<SWRLBuiltIn>(
            """<BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#normalizeSpace"><Variable IRI="urn:swrl:var#X" /><Variable IRI="urn:swrl:var#Y" /></BuiltInAtom>""");

        Assert.IsNotNull(builtin);
        Assert.IsNotNull(builtin.IRI);
        Assert.IsTrue(string.Equals("http://www.w3.org/2003/11/swrlb#normalizeSpace", builtin.IRI));
        Assert.IsNotNull(builtin.Arguments);
        Assert.HasCount(2, builtin.Arguments);
        Assert.IsTrue(builtin.Arguments[0] is SWRLVariableArgument vlarg
                      && vlarg.GetVariable().Equals(new RDFVariable("?X")));
        Assert.IsTrue(builtin.Arguments[1] is SWRLVariableArgument rlarg
                      && rlarg.GetVariable().Equals(new RDFVariable("?Y")));
        Assert.IsTrue(string.Equals("swrlb:normalizeSpace(?X,?Y)", builtin.ToString()));
        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#normalizeSpace\"><Variable IRI=\"urn:swrl:var#X\" /><Variable IRI=\"urn:swrl:var#Y\" /></BuiltInAtom>", OWLSerializer.SerializeObject(builtin)));

        //Test string handling for empty builtIns

        SWRLBuiltIn emptyBuiltin = OWLSerializer.DeserializeObject<SWRLBuiltIn>(
            """<BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#normalizeSpace"></BuiltInAtom>""");

        Assert.IsTrue(string.Equals(string.Empty, emptyBuiltin.ToString()));
        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#normalizeSpace\" />", OWLSerializer.SerializeObject(emptyBuiltin)));
    }

    [TestMethod]
    public void ShouldDeserializeNormalizeSpaceBuiltInWithLeftNumber()
    {
        SWRLBuiltIn builtin = OWLSerializer.DeserializeObject<SWRLBuiltIn>(
            """<BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#normalizeSpace"><Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#integer">5</Literal><Variable IRI="urn:swrl:var#Y" /></BuiltInAtom>""");

        Assert.IsNotNull(builtin);
        Assert.IsNotNull(builtin.IRI);
        Assert.IsTrue(string.Equals("http://www.w3.org/2003/11/swrlb#normalizeSpace", builtin.IRI));
        Assert.IsNotNull(builtin.Arguments);
        Assert.HasCount(2, builtin.Arguments);
        Assert.IsTrue(builtin.Arguments[0] is SWRLLiteralArgument tlarg
                      && tlarg.GetLiteral().Equals(new RDFTypedLiteral("5", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        Assert.IsTrue(builtin.Arguments[1] is SWRLVariableArgument rlarg
                      && rlarg.GetVariable().Equals(new RDFVariable("?Y")));
        Assert.IsTrue(string.Equals("swrlb:normalizeSpace(\"5\"^^xsd:integer,?Y)", builtin.ToString()));
        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#normalizeSpace\"><Literal datatypeIRI=\"http://www.w3.org/2001/XMLSchema#integer\">5</Literal><Variable IRI=\"urn:swrl:var#Y\" /></BuiltInAtom>", OWLSerializer.SerializeObject(builtin)));
    }

    [TestMethod]
    public void ShouldDeserializeNormalizeSpaceBuiltInWithRightNumber()
    {
        SWRLBuiltIn builtin = OWLSerializer.DeserializeObject<SWRLBuiltIn>(
            """<BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#normalizeSpace"><Variable IRI="urn:swrl:var#X" /><Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#integer">5</Literal></BuiltInAtom>""");

        Assert.IsNotNull(builtin);
        Assert.IsNotNull(builtin.IRI);
        Assert.IsTrue(string.Equals("http://www.w3.org/2003/11/swrlb#normalizeSpace", builtin.IRI));
        Assert.IsNotNull(builtin.Arguments);
        Assert.HasCount(2, builtin.Arguments);
        Assert.IsTrue(builtin.Arguments[0] is SWRLVariableArgument vlarg
                      && vlarg.GetVariable().Equals(new RDFVariable("?X")));
        Assert.IsTrue(builtin.Arguments[1] is SWRLLiteralArgument trarg
                      && trarg.GetLiteral().Equals(new RDFTypedLiteral("5", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        Assert.IsTrue(string.Equals("swrlb:normalizeSpace(?X,\"5\"^^xsd:integer)", builtin.ToString()));
        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#normalizeSpace\"><Variable IRI=\"urn:swrl:var#X\" /><Literal datatypeIRI=\"http://www.w3.org/2001/XMLSchema#integer\">5</Literal></BuiltInAtom>", OWLSerializer.SerializeObject(builtin)));
    }

    [TestMethod]
    public void ShouldEvaluateNormalizeSpaceBuiltIn()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow(["hel lo", " hel   lo "]);
        antecedentResults.AddTextRow(["hello@EN-US", "EN-US"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", "2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow([null, "-2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", null]);
        antecedentResults.AddTextRow([null, null]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", "hello^^http://www.w3.org/2001/XMLSchema#string"
        ]);
        antecedentResults.AddTextRow(["hello^^http://www.w3.org/2001/XMLSchema#string", "2^^http://www.w3.org/2001/XMLSchema#int"
        ]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", "hello"]);
        antecedentResults.AddTextRow(["hello", "-2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", "hello@EN"]);
        antecedentResults.AddTextRow(["hello@EN", "-2^^http://www.w3.org/2001/XMLSchema#int"]);

        SWRLBuiltIn builtin = SWRLBuiltIn.NormalizeSpace(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(2, builtinResults.Columns);
        Assert.HasCount(1, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), "hel lo"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Y"]?.ToString() ?? string.Empty), " hel   lo "));

        //Test with unexisting variables

        SWRLBuiltIn builtin2 = SWRLBuiltIn.NormalizeSpace(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Z"))); //unexisting
        RDFTable builtinResults2 = builtin2.EvaluateOnAntecedent(antecedentResults);
        Assert.IsNotNull(builtinResults2);
        Assert.HasCount(2, builtinResults2.Columns);
        Assert.HasCount(0, builtinResults2.Rows);

        SWRLBuiltIn builtin3 = SWRLBuiltIn.NormalizeSpace(
            new SWRLVariableArgument(new RDFVariable("?Z")),  //unexisting
            new SWRLVariableArgument(new RDFVariable("?Y")));
        RDFTable builtinResults3 = builtin3.EvaluateOnAntecedent(antecedentResults);
        Assert.IsNotNull(builtinResults3);
        Assert.HasCount(3, builtinResults3.Columns);
        Assert.HasCount(5, builtinResults3.Rows);
        Assert.IsTrue(string.Equals((builtinResults3.Rows[0][0]?.ToString() ?? string.Empty), "hel lo"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[0][1]?.ToString() ?? string.Empty), " hel   lo "));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[0][2]?.ToString() ?? string.Empty), "hel lo"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[1][0]?.ToString() ?? string.Empty), "hello@EN-US"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[1][1]?.ToString() ?? string.Empty), "EN-US"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[1][2]?.ToString() ?? string.Empty), "EN-US"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[2][0]?.ToString() ?? string.Empty), "2^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[2][1]?.ToString() ?? string.Empty), "hello^^http://www.w3.org/2001/XMLSchema#string"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[2][2]?.ToString() ?? string.Empty), "hello"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[3][0]?.ToString() ?? string.Empty), "2^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[3][1]?.ToString() ?? string.Empty), "hello"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[3][2]?.ToString() ?? string.Empty), "hello"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[4][0]?.ToString() ?? string.Empty), "2^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[4][1]?.ToString() ?? string.Empty), "hello@EN"));
        Assert.IsTrue(string.Equals((builtinResults3.Rows[4][2]?.ToString() ?? string.Empty), "hello"));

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
            IRI = "http://www.w3.org/2003/11/swrlb#normalizeSpace",
            Arguments = [
                new SWRLVariableArgument(new RDFVariable("?V"))
            ]
        }.EvaluateOnAntecedent(antecedentResults));
    }

    [TestMethod]
    public void ShouldEvaluateNormalizeSpaceBuiltInWithLeftString()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow([" hel    lo  "]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["7^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#float"]);
        antecedentResults.AddTextRow([null]);
        antecedentResults.AddTextRow([" hel  lo ^^http://www.w3.org/2001/XMLSchema#string"]);
        antecedentResults.AddTextRow([" hel    lo "]);
        antecedentResults.AddTextRow(["heLlo"]);
        antecedentResults.AddTextRow(["     hel lo @EN"]);

        SWRLBuiltIn builtin = new SWRLBuiltIn
        {
            IRI = "http://www.w3.org/2003/11/swrlb#normalizeSpace",
            Arguments = [
                new SWRLLiteralArgument(new RDFTypedLiteral("hel lo", RDFModelEnums.RDFDatatypes.XSD_STRING)),
                new SWRLVariableArgument(new RDFVariable("?Y"))
            ]
        };

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(1, builtinResults.Columns);
        Assert.HasCount(4, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Y"]?.ToString() ?? string.Empty), " hel    lo  "));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?Y"]?.ToString() ?? string.Empty), " hel  lo ^^http://www.w3.org/2001/XMLSchema#string"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[2]["?Y"]?.ToString() ?? string.Empty), " hel    lo "));
        Assert.IsTrue(string.Equals((builtinResults.Rows[3]["?Y"]?.ToString() ?? string.Empty), "     hel lo @EN"));
    }

    [TestMethod]
    public void ShouldEvaluateNormalizeSpaceBuiltInWithRightString()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["7^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#float"]);
        antecedentResults.AddTextRow([null]);
        antecedentResults.AddTextRow(["h e l lo^^http://www.w3.org/2001/XMLSchema#string"]);
        antecedentResults.AddTextRow(["h e l lo"]);
        antecedentResults.AddTextRow([" h e L lo "]);
        antecedentResults.AddTextRow([" h e l lo @EN"]);
        antecedentResults.AddTextRow(["http://example.org/hello"]);

        SWRLBuiltIn builtin = new SWRLBuiltIn
        {
            IRI = "http://www.w3.org/2003/11/swrlb#normalizeSpace",
            Arguments = [
                new SWRLVariableArgument(new RDFVariable("?X")),
                new SWRLLiteralArgument(new RDFPlainLiteral("       h e l    lo  "))
            ]
        };

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(1, builtinResults.Columns);
        Assert.HasCount(2, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), "h e l lo^^http://www.w3.org/2001/XMLSchema#string"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?X"]?.ToString() ?? string.Empty), "h e l lo"));
    }

    [TestMethod]
    public void ShouldEvaluateNormalizeSpaceBuiltInWithIndividualArguments()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?dummy");
        antecedentResults.AddTextRow(["dummy"]);

        //An IRI has no whitespace runs to collapse, so normalizing it is a no-op: it equals itself
        SWRLBuiltIn builtin = SWRLBuiltIn.NormalizeSpace(
            new SWRLIndividualArgument(new RDFResource("http://example.org/hello")),
            new SWRLIndividualArgument(new RDFResource("http://example.org/hello")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(1, builtinResults.Rows);
    }

    [TestMethod]
    public void ShouldEvaluateNormalizeSpaceBuiltInBindingFirstArgument()
    {
        //The first variable has no column: the built-in adds it and fills it with the computed value of the rows it can compute
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow(["a   b"]);
        antecedentResults.AddTextRow(["a b"]);
        antecedentResults.AddTextRow(["hello@EN"]);
        antecedentResults.AddTextRow(["x   y^^http://www.w3.org/2001/XMLSchema#string"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow([null]);

        SWRLBuiltIn builtin = SWRLBuiltIn.NormalizeSpace(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        string[][] expectedRows = [
            ["a   b", "a b"],
            ["a b", "a b"],
            ["hello@EN", "hello"],
            ["x   y^^http://www.w3.org/2001/XMLSchema#string", "x y"]
        ];
        Assert.IsNotNull(builtinResults);
        Assert.HasCount(2, builtinResults.Columns);
        Assert.AreEqual("?X", builtinResults.Columns[1].Name);
        Assert.HasCount(4, builtinResults.Rows);
        for (int i = 0; i < expectedRows.Length; i++)
            for (int j = 0; j < expectedRows[i].Length; j++)
                Assert.AreEqual(expectedRows[i][j], builtinResults.Rows[i][j]?.ToString());
        //The incoming table keeps its own columns
        Assert.HasCount(1, antecedentResults.Columns);
    }

    [TestMethod]
    public void ShouldEvaluateNormalizeSpaceBuiltInInPredicateMode()
    {
        //The first variable is bound: a row is kept only when its first cell holds the computed value
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow(["a b", "a   b"]);
        antecedentResults.AddTextRow(["zzz", "a   b"]);
        antecedentResults.AddTextRow(["a b@EN", "a   b"]);
        antecedentResults.AddTextRow(["a b^^http://www.w3.org/2001/XMLSchema#string", "a   b"]);
        antecedentResults.AddTextRow(["a b", "a b"]);
        antecedentResults.AddTextRow(["zzz", "a b"]);
        antecedentResults.AddTextRow(["hello", "hello@EN"]);
        antecedentResults.AddTextRow(["zzz", "hello@EN"]);
        antecedentResults.AddTextRow(["x y", "x   y^^http://www.w3.org/2001/XMLSchema#string"]);
        antecedentResults.AddTextRow(["zzz", "x   y^^http://www.w3.org/2001/XMLSchema#string"]);
        antecedentResults.AddTextRow([null, "a   b"]);

        SWRLBuiltIn builtin = SWRLBuiltIn.NormalizeSpace(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        string[][] expectedRows = [
            ["a b", "a   b"],
            ["a b^^http://www.w3.org/2001/XMLSchema#string", "a   b"],
            ["a b", "a b"],
            ["hello", "hello@EN"],
            ["x y", "x   y^^http://www.w3.org/2001/XMLSchema#string"]
        ];
        Assert.IsNotNull(builtinResults);
        Assert.HasCount(2, builtinResults.Columns);
        Assert.HasCount(5, builtinResults.Rows);
        for (int i = 0; i < expectedRows.Length; i++)
            for (int j = 0; j < expectedRows[i].Length; j++)
                Assert.AreEqual(expectedRows[i][j], builtinResults.Rows[i][j]?.ToString());
    }

    [TestMethod]
    public void ShouldEvaluateNormalizeSpaceBuiltInWithUnexistingNonFirstArgument()
    {
        //A non-first variable with no column is unbound: no row can satisfy the built-in whether the first variable is bound or not
        RDFTable bindingResults = new RDFTable();
        bindingResults.AddColumn("?Y");
        bindingResults.AddTextRow(["a   b"]);
        RDFTable predicateResults = new RDFTable();
        predicateResults.AddColumn("?X");
        predicateResults.AddColumn("?Y");
        predicateResults.AddTextRow(["a b", "a   b"]);

        SWRLBuiltIn builtin1 = SWRLBuiltIn.NormalizeSpace(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?F")));
        RDFTable bindingTable1 = builtin1.EvaluateOnAntecedent(bindingResults);
        Assert.HasCount(2, bindingTable1.Columns);
        Assert.IsEmpty(bindingTable1.Rows);
        RDFTable predicateTable1 = builtin1.EvaluateOnAntecedent(predicateResults);
        Assert.HasCount(2, predicateTable1.Columns);
        Assert.IsEmpty(predicateTable1.Rows);
    }

    [TestMethod]
    public void ShouldEvaluateNormalizeSpaceBuiltInFollowingXPathWhitespace()
    {
        //Only the four characters of the XML production S are whitespace: U+00A0 stays where it is
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow(["  cherry\tand  violet  "]);
        antecedentResults.AddTextRow(["a\nb"]);
        antecedentResults.AddTextRow(["a\r\n\tb"]);
        antecedentResults.AddTextRow(["a\u00A0b"]);
        antecedentResults.AddTextRow([" \u00A0a\u00A0 "]);
        antecedentResults.AddTextRow([" \t\r\n "]);

        SWRLBuiltIn builtin = SWRLBuiltIn.NormalizeSpace(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        string[] expectedValues = [ "cherry and violet", "a b", "a b", "a\u00A0b", "\u00A0a\u00A0", "" ];
        Assert.IsNotNull(builtinResults);
        Assert.HasCount(expectedValues.Length, builtinResults.Rows);
        for (int i = 0; i < expectedValues.Length; i++)
            Assert.AreEqual(expectedValues[i], builtinResults.Rows[i]["?X"]?.ToString());
    }
    #endregion
}

