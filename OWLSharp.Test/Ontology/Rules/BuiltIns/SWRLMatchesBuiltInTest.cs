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
public class SWRLMatchesBuiltInTest
{
    #region Tests
    [TestMethod]
    public void ShouldCreateMatchesBuiltIn()
    {
        SWRLBuiltIn builtin = SWRLBuiltIn.Matches(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")));

        Assert.IsNotNull(builtin);
        Assert.IsNotNull(builtin.IRI);
        Assert.IsTrue(string.Equals("http://www.w3.org/2003/11/swrlb#matches", builtin.IRI));
        Assert.IsNotNull(builtin.Arguments);
        Assert.HasCount(2, builtin.Arguments);
        Assert.IsTrue(builtin.Arguments[0] is SWRLVariableArgument vlarg
                      && vlarg.GetVariable().Equals(new RDFVariable("?X")));
        Assert.IsTrue(builtin.Arguments[1] is SWRLVariableArgument rlarg
                      && rlarg.GetVariable().Equals(new RDFVariable("?Y")));
        Assert.IsTrue(string.Equals("swrlb:matches(?X,?Y)", builtin.ToString()));
        Assert.ThrowsExactly<SWRLException>(() => _ = SWRLBuiltIn.Matches(null, new SWRLVariableArgument(new RDFVariable("?Y"))));
        Assert.ThrowsExactly<SWRLException>(() => _ = SWRLBuiltIn.Matches(new SWRLVariableArgument(new RDFVariable("?X")), null));
    }

    [TestMethod]
    public void ShouldCreateMatchesBuiltInWithFlags()
    {
        SWRLBuiltIn builtin = SWRLBuiltIn.Matches(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")));

        Assert.IsNotNull(builtin);
        Assert.IsNotNull(builtin.IRI);
        Assert.IsTrue(string.Equals("http://www.w3.org/2003/11/swrlb#matches", builtin.IRI));
        Assert.IsNotNull(builtin.Arguments);
        Assert.HasCount(3, builtin.Arguments);
        Assert.IsTrue(builtin.Arguments[0] is SWRLVariableArgument vlarg
                      && vlarg.GetVariable().Equals(new RDFVariable("?X")));
        Assert.IsTrue(builtin.Arguments[1] is SWRLVariableArgument rlarg
                      && rlarg.GetVariable().Equals(new RDFVariable("?Y")));
        Assert.IsTrue(builtin.Arguments[2] is SWRLVariableArgument rlarg2
                      && rlarg2.GetVariable().Equals(new RDFVariable("?Z")));
        Assert.IsTrue(string.Equals("swrlb:matches(?X,?Y,?Z)", builtin.ToString()));
    }

    [TestMethod]
    public void ShouldSerializeMatchesBuiltIn()
    {
        SWRLBuiltIn builtin = SWRLBuiltIn.Matches(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")));

        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#matches\"><Variable IRI=\"urn:swrl:var#X\" /><Variable IRI=\"urn:swrl:var#Y\" /></BuiltInAtom>", OWLSerializer.SerializeObject(builtin)));
    }

    [TestMethod]
    public void ShouldSerializeMatchesBuiltInWithFlags()
    {
        SWRLBuiltIn builtin = SWRLBuiltIn.Matches(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLLiteralArgument(new RDFPlainLiteral("ismx")));

        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#matches\"><Variable IRI=\"urn:swrl:var#X\" /><Variable IRI=\"urn:swrl:var#Y\" /><Literal>ismx</Literal></BuiltInAtom>", OWLSerializer.SerializeObject(builtin)));
    }

    [TestMethod]
    public void ShouldDeserializeMatchesBuiltIn()
    {
        SWRLBuiltIn builtin = OWLSerializer.DeserializeObject<SWRLBuiltIn>(
            """<BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#matches"><Variable IRI="urn:swrl:var#X" /><Variable IRI="urn:swrl:var#Y" /></BuiltInAtom>""");

        Assert.IsNotNull(builtin);
        Assert.IsNotNull(builtin.IRI);
        Assert.IsTrue(string.Equals("http://www.w3.org/2003/11/swrlb#matches", builtin.IRI));
        Assert.IsNotNull(builtin.Arguments);
        Assert.HasCount(2, builtin.Arguments);
        Assert.IsTrue(builtin.Arguments[0] is SWRLVariableArgument vlarg
                      && vlarg.GetVariable().Equals(new RDFVariable("?X")));
        Assert.IsTrue(builtin.Arguments[1] is SWRLVariableArgument rlarg
                      && rlarg.GetVariable().Equals(new RDFVariable("?Y")));
        Assert.IsTrue(string.Equals("swrlb:matches(?X,?Y)", builtin.ToString()));
        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#matches\"><Variable IRI=\"urn:swrl:var#X\" /><Variable IRI=\"urn:swrl:var#Y\" /></BuiltInAtom>", OWLSerializer.SerializeObject(builtin)));

        //Test string handling for empty builtIns

        SWRLBuiltIn emptyBuiltin = OWLSerializer.DeserializeObject<SWRLBuiltIn>(
            """<BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#matches"></BuiltInAtom>""");

        Assert.IsTrue(string.Equals(string.Empty, emptyBuiltin.ToString()));
        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#matches\" />", OWLSerializer.SerializeObject(emptyBuiltin)));
    }

    [TestMethod]
    public void ShouldDeserializeMatchesBuiltInWithFlags()
    {
        SWRLBuiltIn builtin = OWLSerializer.DeserializeObject<SWRLBuiltIn>(
            """<BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#matches"><Variable IRI="urn:swrl:var#X" /><Variable IRI="urn:swrl:var#Y" /><Literal>ismx</Literal></BuiltInAtom>""");

        Assert.IsNotNull(builtin);
        Assert.IsNotNull(builtin.IRI);
        Assert.IsTrue(string.Equals("http://www.w3.org/2003/11/swrlb#matches", builtin.IRI));
        Assert.IsNotNull(builtin.Arguments);
        Assert.HasCount(3, builtin.Arguments);
        Assert.IsTrue(builtin.Arguments[0] is SWRLVariableArgument vlarg
                      && vlarg.GetVariable().Equals(new RDFVariable("?X")));
        Assert.IsTrue(builtin.Arguments[1] is SWRLVariableArgument rlarg
                      && rlarg.GetVariable().Equals(new RDFVariable("?Y")));
        Assert.IsTrue(builtin.Arguments[2] is SWRLLiteralArgument rlarg2
                      && rlarg2.GetLiteral().Equals(new RDFPlainLiteral("ismx")));
        Assert.IsTrue(string.Equals("swrlb:matches(?X,?Y,\"ismx\")", builtin.ToString()));
        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#matches\"><Variable IRI=\"urn:swrl:var#X\" /><Variable IRI=\"urn:swrl:var#Y\" /><Literal>ismx</Literal></BuiltInAtom>", OWLSerializer.SerializeObject(builtin)));
    }

    [TestMethod]
    public void ShouldEvaluateMatchesBuiltIn()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow(["hello", "ello$"]);
        antecedentResults.AddTextRow(["hello", "eLLo$"]);
        antecedentResults.AddTextRow(["hello@EN-US", "EN-US$"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", "2"]);
        antecedentResults.AddTextRow([null, "^hello"]);
        antecedentResults.AddTextRow(["hello", null]);
        antecedentResults.AddTextRow([null, null]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", "hello^^http://www.w3.org/2001/XMLSchema#string"
        ]);
        antecedentResults.AddTextRow(["hello^^http://www.w3.org/2001/XMLSchema#string", "2^^http://www.w3.org/2001/XMLSchema#int"
        ]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", "hello"]);
        antecedentResults.AddTextRow(["hello", "-2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", "hello@EN"]);
        antecedentResults.AddTextRow(["hello@EN", "-2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["http://example.org/test/", "^http"]);

        SWRLBuiltIn builtin = SWRLBuiltIn.Matches(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(2, builtinResults.Columns);
        Assert.HasCount(2, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), "hello"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Y"]?.ToString() ?? string.Empty), "ello$"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?X"]?.ToString() ?? string.Empty), "http://example.org/test/"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?Y"]?.ToString() ?? string.Empty), "^http"));

        //Test with unexisting variables

        SWRLBuiltIn builtin2 = SWRLBuiltIn.Matches(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Z"))); //unexisting
        RDFTable builtinResults2 = builtin2.EvaluateOnAntecedent(antecedentResults);
        Assert.IsNotNull(builtinResults2);
        Assert.HasCount(2, builtinResults2.Columns);
        Assert.HasCount(0, builtinResults2.Rows);

        SWRLBuiltIn builtin3 = SWRLBuiltIn.Matches(
            new SWRLVariableArgument(new RDFVariable("?Z")),  //unexisting
            new SWRLVariableArgument(new RDFVariable("?Y")));
        RDFTable builtinResults3 = builtin3.EvaluateOnAntecedent(antecedentResults);
        Assert.IsNotNull(builtinResults3);
        Assert.HasCount(2, builtinResults3.Columns);
        Assert.HasCount(0, builtinResults3.Rows);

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
            IRI = "http://www.w3.org/2003/11/swrlb#matches",
            Arguments = [
                new SWRLVariableArgument(new RDFVariable("?V"))
            ]
        }.EvaluateOnAntecedent(antecedentResults));
    }

    [TestMethod]
    public void ShouldEvaluateMatchesBuiltInWithLiteralLeftArgument()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow(["ello$"]);
        antecedentResults.AddTextRow(["eLLo$"]);
        antecedentResults.AddTextRow(["EN-US$"]);
        antecedentResults.AddTextRow(["2"]);
        antecedentResults.AddTextRow(["^hello"]);
        antecedentResults.AddTextRow([null]);
        antecedentResults.AddTextRow(["hello^^http://www.w3.org/2001/XMLSchema#string"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["^hello$"]);

        SWRLBuiltIn builtin = SWRLBuiltIn.Matches(
            new SWRLLiteralArgument(new RDFPlainLiteral("hello")),
            new SWRLVariableArgument(new RDFVariable("?Y")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(1, builtinResults.Columns);
        Assert.HasCount(4, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Y"]?.ToString() ?? string.Empty), "ello$"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?Y"]?.ToString() ?? string.Empty), "^hello"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[2]["?Y"]?.ToString() ?? string.Empty), "hello^^http://www.w3.org/2001/XMLSchema#string"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[3]["?Y"]?.ToString() ?? string.Empty), "^hello$"));
    }

    [TestMethod]
    public void ShouldEvaluateMatchesBuiltInWithLiteralRightArgument()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddTextRow(["hello"]);
        antecedentResults.AddTextRow(["eLLo$"]);
        antecedentResults.AddTextRow(["2"]);
        antecedentResults.AddTextRow(["lo"]);
        antecedentResults.AddTextRow([null]);
        antecedentResults.AddTextRow(["hello^^http://www.w3.org/2001/XMLSchema#string"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int"]);

        SWRLBuiltIn builtin = SWRLBuiltIn.Matches(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLLiteralArgument(new RDFPlainLiteral("ello$")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(1, builtinResults.Columns);
        Assert.HasCount(2, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), "hello"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?X"]?.ToString() ?? string.Empty), "hello^^http://www.w3.org/2001/XMLSchema#string"));
    }

    [TestMethod]
    public void ShouldEvaluateMatchesBuiltInWithFlags()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow(["hello", "eLLo$"]);
        antecedentResults.AddTextRow(["hello@EN-US", "EN-US$"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", "2"]);
        antecedentResults.AddTextRow([null, "^hello"]);
        antecedentResults.AddTextRow(["hello", null]);
        antecedentResults.AddTextRow([null, null]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", "hello^^http://www.w3.org/2001/XMLSchema#string"
        ]);
        antecedentResults.AddTextRow(["hello^^http://www.w3.org/2001/XMLSchema#string", "2^^http://www.w3.org/2001/XMLSchema#int"
        ]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", "hello"]);
        antecedentResults.AddTextRow(["hello", "-2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", "hello@EN"]);
        antecedentResults.AddTextRow(["hello@EN", "-2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["HTtp://example.org/test/", "^http"]);

        SWRLBuiltIn builtin = SWRLBuiltIn.Matches(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLLiteralArgument(new RDFPlainLiteral("ismx")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(2, builtinResults.Columns);
        Assert.HasCount(2, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), "hello"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Y"]?.ToString() ?? string.Empty), "eLLo$"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?X"]?.ToString() ?? string.Empty), "HTtp://example.org/test/"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?Y"]?.ToString() ?? string.Empty), "^http"));
    }

    [TestMethod]
    public void ShouldEvaluateMatchesBuiltInWithUnexistingVariableDroppingEveryRow()
    {
        //An unbound variable never satisfies a built-in: the same row is kept by the complete built-in and dropped once one variable has no column
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow(["hello", "^h"]);

        SWRLBuiltIn completeBuiltin = SWRLBuiltIn.Matches(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")));
        RDFTable completeResults = completeBuiltin.EvaluateOnAntecedent(antecedentResults);
        Assert.HasCount(2, completeResults.Columns);
        Assert.HasCount(1, completeResults.Rows);
        Assert.AreEqual("hello", completeResults.Rows[0][0]?.ToString());
        Assert.AreEqual("^h", completeResults.Rows[0][1]?.ToString());

        SWRLBuiltIn builtin1 = SWRLBuiltIn.Matches(
            new SWRLVariableArgument(new RDFVariable("?F")),
            new SWRLVariableArgument(new RDFVariable("?Y")));
        RDFTable builtinResults1 = builtin1.EvaluateOnAntecedent(antecedentResults);
        Assert.HasCount(2, builtinResults1.Columns);
        Assert.IsEmpty(builtinResults1.Rows);

        SWRLBuiltIn builtin2 = SWRLBuiltIn.Matches(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?F")));
        RDFTable builtinResults2 = builtin2.EvaluateOnAntecedent(antecedentResults);
        Assert.HasCount(2, builtinResults2.Columns);
        Assert.IsEmpty(builtinResults2.Rows);
    }

    [TestMethod]
    public void ShouldEvaluateMatchesBuiltInWithNullCellDroppingTheRow()
    {
        //A null cell is an unbound variable: the row holding it is dropped while the complete row is kept
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow(["hello", "^h"]);
        antecedentResults.AddTextRow([null, "^h"]);
        antecedentResults.AddTextRow(["hello", null]);

        SWRLBuiltIn builtin = SWRLBuiltIn.Matches(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(2, builtinResults.Columns);
        Assert.HasCount(1, builtinResults.Rows);
        Assert.AreEqual("hello", builtinResults.Rows[0][0]?.ToString());
        Assert.AreEqual("^h", builtinResults.Rows[0][1]?.ToString());
    }
    #endregion
}

