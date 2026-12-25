/*
   Copyright 2014-2026 Marco De Salvo

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

     http://www.apache.org/licenses/LICENSE-2.0

   UnGreater required by applicable law or agreed to in writing, software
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
public class SWRLGreaterThanOrEqualBuiltInTest
{
    #region Tests
    [TestMethod]
    public void ShouldCreateGreaterThanOrEqualBuiltIn()
    {
        SWRLBuiltIn builtin = SWRLBuiltIn.GreaterThanOrEqual(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")));

        Assert.IsNotNull(builtin);
        Assert.IsNotNull(builtin.IRI);
        Assert.IsTrue(string.Equals("http://www.w3.org/2003/11/swrlb#greaterThanOrEqual", builtin.IRI));
        Assert.IsNotNull(builtin.Arguments);
        Assert.HasCount(2, builtin.Arguments);
        Assert.IsTrue(builtin.Arguments[0] is SWRLVariableArgument vlarg
                      && vlarg.GetVariable().Equals(new RDFVariable("?X")));
        Assert.IsTrue(builtin.Arguments[1] is SWRLVariableArgument rlarg
                      && rlarg.GetVariable().Equals(new RDFVariable("?Y")));
        Assert.IsTrue(string.Equals("swrlb:greaterThanOrEqual(?X,?Y)", builtin.ToString()));
        Assert.ThrowsExactly<SWRLException>(() => _ = SWRLBuiltIn.GreaterThanOrEqual(null, new SWRLVariableArgument(new RDFVariable("?Y"))));
        Assert.ThrowsExactly<SWRLException>(() => _ = SWRLBuiltIn.GreaterThanOrEqual(new SWRLVariableArgument(new RDFVariable("?X")), null));
    }

    [TestMethod]
    public void ShouldSerializeGreaterThanOrEqualBuiltIn()
    {
        SWRLBuiltIn builtin = SWRLBuiltIn.GreaterThanOrEqual(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")));

        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#greaterThanOrEqual\"><Variable IRI=\"urn:swrl:var#X\" /><Variable IRI=\"urn:swrl:var#Y\" /></BuiltInAtom>", OWLSerializer.SerializeObject(builtin)));
    }

    [TestMethod]
    public void ShouldDeserializeGreaterThanOrEqualBuiltIn()
    {
        SWRLBuiltIn builtin = OWLSerializer.DeserializeObject<SWRLBuiltIn>(
            """<BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#greaterThanOrEqual"><Variable IRI="urn:swrl:var#X" /><Variable IRI="urn:swrl:var#Y" /></BuiltInAtom>""");

        Assert.IsNotNull(builtin);
        Assert.IsNotNull(builtin.IRI);
        Assert.IsTrue(string.Equals("http://www.w3.org/2003/11/swrlb#greaterThanOrEqual", builtin.IRI));
        Assert.IsNotNull(builtin.Arguments);
        Assert.HasCount(2, builtin.Arguments);
        Assert.IsTrue(builtin.Arguments[0] is SWRLVariableArgument vlarg
                      && vlarg.GetVariable().Equals(new RDFVariable("?X")));
        Assert.IsTrue(builtin.Arguments[1] is SWRLVariableArgument rlarg
                      && rlarg.GetVariable().Equals(new RDFVariable("?Y")));
        Assert.IsTrue(string.Equals("swrlb:greaterThanOrEqual(?X,?Y)", builtin.ToString()));
        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#greaterThanOrEqual\"><Variable IRI=\"urn:swrl:var#X\" /><Variable IRI=\"urn:swrl:var#Y\" /></BuiltInAtom>", OWLSerializer.SerializeObject(builtin)));

        //Test string handling for empty builtIns

        SWRLBuiltIn emptyBuiltin = OWLSerializer.DeserializeObject<SWRLBuiltIn>(
            """<BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#greaterThanOrEqual"></BuiltInAtom>""");

        Assert.IsTrue(string.Equals(string.Empty, emptyBuiltin.ToString()));
        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#greaterThanOrEqual\" />", OWLSerializer.SerializeObject(emptyBuiltin)));
    }

    [TestMethod]
    public void ShouldDeserializeGreaterThanOrEqualBuiltInWithLeftNumber()
    {
        SWRLBuiltIn builtin = OWLSerializer.DeserializeObject<SWRLBuiltIn>(
            """<BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#greaterThanOrEqual"><Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#integer">5</Literal><Variable IRI="urn:swrl:var#Y" /></BuiltInAtom>""");

        Assert.IsNotNull(builtin);
        Assert.IsNotNull(builtin.IRI);
        Assert.IsTrue(string.Equals("http://www.w3.org/2003/11/swrlb#greaterThanOrEqual", builtin.IRI));
        Assert.IsNotNull(builtin.Arguments);
        Assert.HasCount(2, builtin.Arguments);
        Assert.IsTrue(builtin.Arguments[0] is SWRLLiteralArgument tlarg
                      && tlarg.GetLiteral().Equals(new RDFTypedLiteral("5", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        Assert.IsTrue(builtin.Arguments[1] is SWRLVariableArgument rlarg
                      && rlarg.GetVariable().Equals(new RDFVariable("?Y")));
        Assert.IsTrue(string.Equals("swrlb:greaterThanOrEqual(\"5\"^^xsd:integer,?Y)", builtin.ToString()));
        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#greaterThanOrEqual\"><Literal datatypeIRI=\"http://www.w3.org/2001/XMLSchema#integer\">5</Literal><Variable IRI=\"urn:swrl:var#Y\" /></BuiltInAtom>", OWLSerializer.SerializeObject(builtin)));
    }

    [TestMethod]
    public void ShouldDeserializeGreaterThanOrEqualBuiltInWithRightNumber()
    {
        SWRLBuiltIn builtin = OWLSerializer.DeserializeObject<SWRLBuiltIn>(
            """<BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#greaterThanOrEqual"><Variable IRI="urn:swrl:var#X" /><Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#integer">5</Literal></BuiltInAtom>""");

        Assert.IsNotNull(builtin);
        Assert.IsNotNull(builtin.IRI);
        Assert.IsTrue(string.Equals("http://www.w3.org/2003/11/swrlb#greaterThanOrEqual", builtin.IRI));
        Assert.IsNotNull(builtin.Arguments);
        Assert.HasCount(2, builtin.Arguments);
        Assert.IsTrue(builtin.Arguments[0] is SWRLVariableArgument vlarg
                      && vlarg.GetVariable().Equals(new RDFVariable("?X")));
        Assert.IsTrue(builtin.Arguments[1] is SWRLLiteralArgument trarg
                      && trarg.GetLiteral().Equals(new RDFTypedLiteral("5", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        Assert.IsTrue(string.Equals("swrlb:greaterThanOrEqual(?X,\"5\"^^xsd:integer)", builtin.ToString()));
        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#greaterThanOrEqual\"><Variable IRI=\"urn:swrl:var#X\" /><Literal datatypeIRI=\"http://www.w3.org/2001/XMLSchema#integer\">5</Literal></BuiltInAtom>", OWLSerializer.SerializeObject(builtin)));
    }

    [TestMethod]
    public void ShouldEvaluateGreaterThanOrEqualBuiltIn()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", "1^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["-2^^http://www.w3.org/2001/XMLSchema#int", "-1^^http://www.w3.org/2001/XMLSchema#int"
        ]);
        antecedentResults.AddTextRow([null, "-2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", null]);
        antecedentResults.AddTextRow([null, null]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", "hello^^http://www.w3.org/2001/XMLSchema#string"
        ]);
        antecedentResults.AddTextRow(["hello^^http://www.w3.org/2001/XMLSchema#string", "2^^http://www.w3.org/2001/XMLSchema#int"
        ]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", "hello"]);
        antecedentResults.AddTextRow(["hello", "hello"]);
        antecedentResults.AddTextRow(["hello", "hello@EN-US"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int", "hello@EN"]);
        antecedentResults.AddTextRow(["hello@EN", "-2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["http://example.org/idv2", "http://example.org/idv1"]);

        SWRLBuiltIn builtin = SWRLBuiltIn.GreaterThanOrEqual(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(2, builtinResults.Columns);
        Assert.HasCount(3, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), "2^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Y"]?.ToString() ?? string.Empty), "1^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?X"]?.ToString() ?? string.Empty), "hello"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?Y"]?.ToString() ?? string.Empty), "hello"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[2]["?X"]?.ToString() ?? string.Empty), "http://example.org/idv2"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[2]["?Y"]?.ToString() ?? string.Empty), "http://example.org/idv1"));

        //Test with unexisting variables

        SWRLBuiltIn builtin2 = SWRLBuiltIn.GreaterThanOrEqual(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Z"))); //unexisting
        RDFTable builtinResults2 = builtin2.EvaluateOnAntecedent(antecedentResults);
        Assert.IsNotNull(builtinResults2);
        Assert.HasCount(2, builtinResults2.Columns);
        Assert.HasCount(0, builtinResults2.Rows);

        SWRLBuiltIn builtin3 = SWRLBuiltIn.GreaterThanOrEqual(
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
            IRI = "http://www.w3.org/2003/11/swrlb#greaterThanOrEqual",
            Arguments = [
                new SWRLVariableArgument(new RDFVariable("?V"))
            ]
        }.EvaluateOnAntecedent(antecedentResults));
    }

    [TestMethod]
    public void ShouldEvaluateGreaterThanOrEqualBuiltInWithLeftResource()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow(["-2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["7^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#float"]);
        antecedentResults.AddTextRow([null]);
        antecedentResults.AddTextRow(["hello^^http://www.w3.org/2001/XMLSchema#string"]);
        antecedentResults.AddTextRow(["hello"]);
        antecedentResults.AddTextRow(["hello@EN"]);
        antecedentResults.AddTextRow(["http://example.org/test2"]);

        SWRLBuiltIn builtin = new SWRLBuiltIn
        {
            IRI = "http://www.w3.org/2003/11/swrlb#greaterThanOrEqual",
            Arguments = [
                new SWRLIndividualArgument(new RDFResource("http://example.org/test2")),
                new SWRLVariableArgument(new RDFVariable("?Y"))
            ]
        };

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(1, builtinResults.Columns);
        Assert.HasCount(4, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Y"]?.ToString() ?? string.Empty), "hello^^http://www.w3.org/2001/XMLSchema#string"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?Y"]?.ToString() ?? string.Empty), "hello"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[2]["?Y"]?.ToString() ?? string.Empty), "hello@EN"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[3]["?Y"]?.ToString() ?? string.Empty), "http://example.org/test2"));
    }

    [TestMethod]
    public void ShouldEvaluateGreaterThanOrEqualBuiltInWithLeftLiteral()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow(["-2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["7^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#float"]);
        antecedentResults.AddTextRow([null]);
        antecedentResults.AddTextRow(["hello^^http://www.w3.org/2001/XMLSchema#string"]);
        antecedentResults.AddTextRow(["hello"]);
        antecedentResults.AddTextRow(["hello@EN"]);

        SWRLBuiltIn builtin = new SWRLBuiltIn
        {
            IRI = "http://www.w3.org/2003/11/swrlb#greaterThanOrEqual",
            Arguments = [
                new SWRLLiteralArgument(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)),
                new SWRLVariableArgument(new RDFVariable("?Y"))
            ]
        };

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(1, builtinResults.Columns);
        Assert.HasCount(3, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Y"]?.ToString() ?? string.Empty), "-2^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?Y"]?.ToString() ?? string.Empty), "2^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[2]["?Y"]?.ToString() ?? string.Empty), "2^^http://www.w3.org/2001/XMLSchema#float"));
    }

    [TestMethod]
    public void ShouldEvaluateGreaterThanOrEqualBuiltInWithRightResource()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddTextRow(["-2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["7^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#float"]);
        antecedentResults.AddTextRow([null]);
        antecedentResults.AddTextRow(["hello^^http://www.w3.org/2001/XMLSchema#string"]);
        antecedentResults.AddTextRow(["hello"]);
        antecedentResults.AddTextRow(["hello@EN"]);
        antecedentResults.AddTextRow(["http://example.org/test3"]);

        SWRLBuiltIn builtin = new SWRLBuiltIn
        {
            IRI = "http://www.w3.org/2003/11/swrlb#greaterThanOrEqual",
            Arguments = [
                new SWRLVariableArgument(new RDFVariable("?X")),
                new SWRLIndividualArgument(new RDFResource("http://example.org/test2"))
            ]
        };

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(1, builtinResults.Columns);
        Assert.HasCount(1, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), "http://example.org/test3"));
    }

    [TestMethod]
    public void ShouldEvaluateGreaterThanOrEqualBuiltInWithRightLiteral()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddTextRow(["-2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["7^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["2^^http://www.w3.org/2001/XMLSchema#float"]);
        antecedentResults.AddTextRow([null]);
        antecedentResults.AddTextRow(["hello^^http://www.w3.org/2001/XMLSchema#string"]);
        antecedentResults.AddTextRow(["hello"]);
        antecedentResults.AddTextRow(["hello@EN"]);

        SWRLBuiltIn builtin = new SWRLBuiltIn
        {
            IRI = "http://www.w3.org/2003/11/swrlb#greaterThanOrEqual",
            Arguments = [
                new SWRLVariableArgument(new RDFVariable("?X")),
                new SWRLLiteralArgument(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER))
            ]
        };

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(1, builtinResults.Columns);
        Assert.HasCount(3, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), "2^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[1]["?X"]?.ToString() ?? string.Empty), "7^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[2]["?X"]?.ToString() ?? string.Empty), "2^^http://www.w3.org/2001/XMLSchema#float"));
    }

    [TestMethod]
    public void ShouldEvaluateGreaterThanOrEqualBuiltInWithUnexistingVariableDroppingEveryRow()
    {
        //An unbound variable never satisfies a built-in: the same row is kept by the complete built-in and dropped once one variable has no column
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow(["3^^http://www.w3.org/2001/XMLSchema#int", "3^^http://www.w3.org/2001/XMLSchema#int"]);

        SWRLBuiltIn completeBuiltin = SWRLBuiltIn.GreaterThanOrEqual(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")));
        RDFTable completeResults = completeBuiltin.EvaluateOnAntecedent(antecedentResults);
        Assert.HasCount(2, completeResults.Columns);
        Assert.HasCount(1, completeResults.Rows);
        Assert.AreEqual("3^^http://www.w3.org/2001/XMLSchema#int", completeResults.Rows[0][0]?.ToString());
        Assert.AreEqual("3^^http://www.w3.org/2001/XMLSchema#int", completeResults.Rows[0][1]?.ToString());

        SWRLBuiltIn builtin1 = SWRLBuiltIn.GreaterThanOrEqual(
            new SWRLVariableArgument(new RDFVariable("?F")),
            new SWRLVariableArgument(new RDFVariable("?Y")));
        RDFTable builtinResults1 = builtin1.EvaluateOnAntecedent(antecedentResults);
        Assert.HasCount(2, builtinResults1.Columns);
        Assert.IsEmpty(builtinResults1.Rows);

        SWRLBuiltIn builtin2 = SWRLBuiltIn.GreaterThanOrEqual(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?F")));
        RDFTable builtinResults2 = builtin2.EvaluateOnAntecedent(antecedentResults);
        Assert.HasCount(2, builtinResults2.Columns);
        Assert.IsEmpty(builtinResults2.Rows);
    }

    [TestMethod]
    public void ShouldEvaluateGreaterThanOrEqualBuiltInWithNullCellDroppingTheRow()
    {
        //A null cell is an unbound variable: the row holding it is dropped while the complete row is kept
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddTextRow(["3^^http://www.w3.org/2001/XMLSchema#int", "3^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow([null, "3^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["3^^http://www.w3.org/2001/XMLSchema#int", null]);

        SWRLBuiltIn builtin = SWRLBuiltIn.GreaterThanOrEqual(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(2, builtinResults.Columns);
        Assert.HasCount(1, builtinResults.Rows);
        Assert.AreEqual("3^^http://www.w3.org/2001/XMLSchema#int", builtinResults.Rows[0][0]?.ToString());
        Assert.AreEqual("3^^http://www.w3.org/2001/XMLSchema#int", builtinResults.Rows[0][1]?.ToString());
    }
    #endregion
}

