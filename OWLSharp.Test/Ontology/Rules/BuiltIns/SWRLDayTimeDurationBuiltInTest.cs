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
public class SWRLDayTimeDurationBuiltInTest
{
    #region Tests
    [TestMethod]
    public void ShouldCreateDayTimeDurationBuiltIn()
    {
        SWRLBuiltIn builtin = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")),
            new SWRLVariableArgument(new RDFVariable("?Q")),
            new SWRLVariableArgument(new RDFVariable("?U")));

        Assert.IsNotNull(builtin);
        Assert.IsNotNull(builtin.IRI);
        Assert.IsTrue(string.Equals("http://www.w3.org/2003/11/swrlb#dayTimeDuration", builtin.IRI));
        Assert.IsNotNull(builtin.Arguments);
        Assert.HasCount(5, builtin.Arguments);
        Assert.IsTrue(builtin.Arguments[0] is SWRLVariableArgument vlarg
                      && vlarg.GetVariable().Equals(new RDFVariable("?X")));
        Assert.IsTrue(builtin.Arguments[1] is SWRLVariableArgument rlarg
                      && rlarg.GetVariable().Equals(new RDFVariable("?Y")));
        Assert.IsTrue(builtin.Arguments[2] is SWRLVariableArgument rlarg2
                      && rlarg2.GetVariable().Equals(new RDFVariable("?Z")));
        Assert.IsTrue(builtin.Arguments[3] is SWRLVariableArgument rlarg3
                      && rlarg3.GetVariable().Equals(new RDFVariable("?Q")));
        Assert.IsTrue(builtin.Arguments[4] is SWRLVariableArgument rlarg4
                      && rlarg4.GetVariable().Equals(new RDFVariable("?U")));
        Assert.IsTrue(string.Equals("swrlb:dayTimeDuration(?X,?Y,?Z,?Q,?U)", builtin.ToString()));
        Assert.ThrowsExactly<SWRLException>(() => _ = SWRLBuiltIn.DayTimeDuration(null, new SWRLVariableArgument(new RDFVariable("?Y"))));
        Assert.ThrowsExactly<SWRLException>(() => _ = SWRLBuiltIn.DayTimeDuration(new SWRLVariableArgument(new RDFVariable("?X")), null));
    }

    [TestMethod]
    public void ShouldSerializeDayTimeDurationBuiltIn()
    {
        SWRLBuiltIn builtin = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")),
            new SWRLVariableArgument(new RDFVariable("?Q")),
            new SWRLVariableArgument(new RDFVariable("?U")));

        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#dayTimeDuration\"><Variable IRI=\"urn:swrl:var#X\" /><Variable IRI=\"urn:swrl:var#Y\" /><Variable IRI=\"urn:swrl:var#Z\" /><Variable IRI=\"urn:swrl:var#Q\" /><Variable IRI=\"urn:swrl:var#U\" /></BuiltInAtom>", OWLSerializer.SerializeObject(builtin)));
    }

    [TestMethod]
    public void ShouldDeserializeDayTimeDurationBuiltIn()
    {
        SWRLBuiltIn builtin = OWLSerializer.DeserializeObject<SWRLBuiltIn>(
            """<BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#dayTimeDuration"><Variable IRI="urn:swrl:var#X" /><Variable IRI="urn:swrl:var#Y" /><Variable IRI="urn:swrl:var#Z" /><Variable IRI="urn:swrl:var#Q" /><Variable IRI="urn:swrl:var#U" /></BuiltInAtom>""");

        Assert.IsNotNull(builtin);
        Assert.IsNotNull(builtin.IRI);
        Assert.IsTrue(string.Equals("http://www.w3.org/2003/11/swrlb#dayTimeDuration", builtin.IRI));
        Assert.IsNotNull(builtin.Arguments);
        Assert.HasCount(5, builtin.Arguments);
        Assert.IsTrue(builtin.Arguments[0] is SWRLVariableArgument vlarg
                      && vlarg.GetVariable().Equals(new RDFVariable("?X")));
        Assert.IsTrue(builtin.Arguments[1] is SWRLVariableArgument rlarg
                      && rlarg.GetVariable().Equals(new RDFVariable("?Y")));
        Assert.IsTrue(builtin.Arguments[2] is SWRLVariableArgument rlarg2
                      && rlarg2.GetVariable().Equals(new RDFVariable("?Z")));
        Assert.IsTrue(builtin.Arguments[3] is SWRLVariableArgument rlarg3
                      && rlarg3.GetVariable().Equals(new RDFVariable("?Q")));
        Assert.IsTrue(builtin.Arguments[4] is SWRLVariableArgument rlarg4
                      && rlarg4.GetVariable().Equals(new RDFVariable("?U")));
        Assert.IsTrue(string.Equals("swrlb:dayTimeDuration(?X,?Y,?Z,?Q,?U)", builtin.ToString()));
        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#dayTimeDuration\"><Variable IRI=\"urn:swrl:var#X\" /><Variable IRI=\"urn:swrl:var#Y\" /><Variable IRI=\"urn:swrl:var#Z\" /><Variable IRI=\"urn:swrl:var#Q\" /><Variable IRI=\"urn:swrl:var#U\" /></BuiltInAtom>", OWLSerializer.SerializeObject(builtin)));

        //Test string handling for empty builtIns

        SWRLBuiltIn emptyBuiltin = OWLSerializer.DeserializeObject<SWRLBuiltIn>(
            """<BuiltInAtom IRI="http://www.w3.org/2003/11/swrlb#dayTimeDuration"></BuiltInAtom>""");

        Assert.IsTrue(string.Equals(string.Empty, emptyBuiltin.ToString()));
        Assert.IsTrue(string.Equals("<BuiltInAtom IRI=\"http://www.w3.org/2003/11/swrlb#dayTimeDuration\" />", OWLSerializer.SerializeObject(emptyBuiltin)));
    }

    [TestMethod]
    public void ShouldEvaluateDayTimeDurationBuiltIn()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddColumn("?Z");
        antecedentResults.AddColumn("?Q");
        antecedentResults.AddColumn("?U");
        antecedentResults.AddTextRow([
            "P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration",
            "1^^http://www.w3.org/2001/XMLSchema#int",
            "7^^http://www.w3.org/2001/XMLSchema#int",
            "6^^http://www.w3.org/2001/XMLSchema#int",
            "12^^http://www.w3.org/2001/XMLSchema#int"
        ]);
        antecedentResults.AddTextRow([
            "P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration",
            "1^^http://www.w3.org/2001/XMLSchema#int",
            "7^^http://www.w3.org/2001/XMLSchema#int",
            "8^^http://www.w3.org/2001/XMLSchema#int",
            "12^^http://www.w3.org/2001/XMLSchema#int"
        ]);

        SWRLBuiltIn builtin = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")),
            new SWRLVariableArgument(new RDFVariable("?Q")),
            new SWRLVariableArgument(new RDFVariable("?U")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(5, builtinResults.Columns);
        Assert.HasCount(1, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), "P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Y"]?.ToString() ?? string.Empty), "1^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Z"]?.ToString() ?? string.Empty), "7^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Q"]?.ToString() ?? string.Empty), "6^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?U"]?.ToString() ?? string.Empty), "12^^http://www.w3.org/2001/XMLSchema#int"));

        //Test with unexisting variables

        SWRLBuiltIn builtin2 = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?F")),  //unexisting
            new SWRLVariableArgument(new RDFVariable("?Z")),
            new SWRLVariableArgument(new RDFVariable("?Q")),
            new SWRLVariableArgument(new RDFVariable("?U")));
        RDFTable builtinResults2 = builtin2.EvaluateOnAntecedent(antecedentResults);
        Assert.IsNotNull(builtinResults2);
        Assert.HasCount(5, builtinResults2.Columns);
        Assert.HasCount(0, builtinResults2.Rows);

        SWRLBuiltIn builtin3 = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?F")),  //unexisting
            new SWRLVariableArgument(new RDFVariable("?Q")),
            new SWRLVariableArgument(new RDFVariable("?U")));
        RDFTable builtinResults3 = builtin3.EvaluateOnAntecedent(antecedentResults);
        Assert.IsNotNull(builtinResults3);
        Assert.HasCount(5, builtinResults3.Columns);
        Assert.HasCount(0, builtinResults3.Rows);

        SWRLBuiltIn builtin4 = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")),
            new SWRLVariableArgument(new RDFVariable("?F")),  //unexisting
            new SWRLVariableArgument(new RDFVariable("?U")));
        RDFTable builtinResults4 = builtin4.EvaluateOnAntecedent(antecedentResults);
        Assert.IsNotNull(builtinResults4);
        Assert.HasCount(5, builtinResults4.Columns);
        Assert.HasCount(0, builtinResults4.Rows);

        SWRLBuiltIn builtin5 = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")),
            new SWRLVariableArgument(new RDFVariable("?Q")),
            new SWRLVariableArgument(new RDFVariable("?F"))); //unexisting
        RDFTable builtinResults5 = builtin5.EvaluateOnAntecedent(antecedentResults);
        Assert.IsNotNull(builtinResults5);
        Assert.HasCount(5, builtinResults5.Columns);
        Assert.HasCount(0, builtinResults5.Rows);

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
            IRI = "http://www.w3.org/2003/11/swrlb#dayTimeDuration",
            Arguments = [
                new SWRLVariableArgument(new RDFVariable("?V"))
            ]
        }.EvaluateOnAntecedent(antecedentResults));
    }

    [TestMethod]
    public void ShouldEvaluateDayTimeDurationBuiltInWithLeftLiteral()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddColumn("?Z");
        antecedentResults.AddColumn("?Q");
        antecedentResults.AddColumn("?U");
        antecedentResults.AddTextRow([
            "1^^http://www.w3.org/2001/XMLSchema#int",
            "7^^http://www.w3.org/2001/XMLSchema#int",
            "6^^http://www.w3.org/2001/XMLSchema#int",
            "12^^http://www.w3.org/2001/XMLSchema#int"
        ]);
        antecedentResults.AddTextRow([
            "1^^http://www.w3.org/2001/XMLSchema#int",
            "7^^http://www.w3.org/2001/XMLSchema#int",
            "9^^http://www.w3.org/2001/XMLSchema#int",
            "12^^http://www.w3.org/2001/XMLSchema#int"
        ]);

        SWRLBuiltIn builtin = SWRLBuiltIn.DayTimeDuration(
            new SWRLLiteralArgument(new RDFTypedLiteral("P1DT7H6M12S", RDFModelEnums.RDFDatatypes.XSD_DURATION)),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")),
            new SWRLVariableArgument(new RDFVariable("?Q")),
            new SWRLVariableArgument(new RDFVariable("?U")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(4, builtinResults.Columns);
        Assert.HasCount(1, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Y"]?.ToString() ?? string.Empty), "1^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Z"]?.ToString() ?? string.Empty), "7^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Q"]?.ToString() ?? string.Empty), "6^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?U"]?.ToString() ?? string.Empty), "12^^http://www.w3.org/2001/XMLSchema#int"));
    }

    [TestMethod]
    public void ShouldEvaluateDayTimeDurationBuiltInWithRightDayLiteral()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Z");
        antecedentResults.AddColumn("?Q");
        antecedentResults.AddColumn("?U");
        antecedentResults.AddTextRow([
            "P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration",
            "7^^http://www.w3.org/2001/XMLSchema#int",
            "6^^http://www.w3.org/2001/XMLSchema#int",
            "12^^http://www.w3.org/2001/XMLSchema#int"
        ]);
        antecedentResults.AddTextRow([
            "P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration",
            "7^^http://www.w3.org/2001/XMLSchema#int",
            "9^^http://www.w3.org/2001/XMLSchema#int",
            "12^^http://www.w3.org/2001/XMLSchema#int"
        ]);

        SWRLBuiltIn builtin = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLLiteralArgument(RDFTypedLiteral.One),
            new SWRLVariableArgument(new RDFVariable("?Z")),
            new SWRLVariableArgument(new RDFVariable("?Q")),
            new SWRLVariableArgument(new RDFVariable("?U")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(4, builtinResults.Columns);
        Assert.HasCount(1, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), "P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Z"]?.ToString() ?? string.Empty), "7^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Q"]?.ToString() ?? string.Empty), "6^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?U"]?.ToString() ?? string.Empty), "12^^http://www.w3.org/2001/XMLSchema#int"));
    }

    [TestMethod]
    public void ShouldEvaluateDayTimeBuiltInWithRightHourLiteral()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddColumn("?Q");
        antecedentResults.AddColumn("?U");
        antecedentResults.AddTextRow([
            "P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration",
            "1^^http://www.w3.org/2001/XMLSchema#int",
            "6^^http://www.w3.org/2001/XMLSchema#int",
            "12^^http://www.w3.org/2001/XMLSchema#int"
        ]);
        antecedentResults.AddTextRow([
            "P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration",
            "1^^http://www.w3.org/2001/XMLSchema#int",
            "9^^http://www.w3.org/2001/XMLSchema#int",
            "12^^http://www.w3.org/2001/XMLSchema#int"
        ]);

        SWRLBuiltIn builtin = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLLiteralArgument(new RDFTypedLiteral("7", RDFModelEnums.RDFDatatypes.XSD_INTEGER)),
            new SWRLVariableArgument(new RDFVariable("?Q")),
            new SWRLVariableArgument(new RDFVariable("?U")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(4, builtinResults.Columns);
        Assert.HasCount(1, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), "P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Y"]?.ToString() ?? string.Empty), "1^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Q"]?.ToString() ?? string.Empty), "6^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?U"]?.ToString() ?? string.Empty), "12^^http://www.w3.org/2001/XMLSchema#int"));
    }

    [TestMethod]
    public void ShouldEvaluateDayTimeBuiltInWithRightMinuteLiteral()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddColumn("?Z");
        antecedentResults.AddColumn("?U");
        antecedentResults.AddTextRow([
            "P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration",
            "1^^http://www.w3.org/2001/XMLSchema#int",
            "7^^http://www.w3.org/2001/XMLSchema#int",
            "12^^http://www.w3.org/2001/XMLSchema#int"
        ]);
        antecedentResults.AddTextRow([
            "P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration",
            "1^^http://www.w3.org/2001/XMLSchema#int",
            "9^^http://www.w3.org/2001/XMLSchema#int",
            "12^^http://www.w3.org/2001/XMLSchema#int"
        ]);

        SWRLBuiltIn builtin = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")),
            new SWRLLiteralArgument(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INTEGER)),
            new SWRLVariableArgument(new RDFVariable("?U")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(4, builtinResults.Columns);
        Assert.HasCount(1, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), "P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Y"]?.ToString() ?? string.Empty), "1^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Z"]?.ToString() ?? string.Empty), "7^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?U"]?.ToString() ?? string.Empty), "12^^http://www.w3.org/2001/XMLSchema#int"));
    }

    [TestMethod]
    public void ShouldEvaluateDayTimeBuiltInWithRightSecondLiteral()
    {
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddColumn("?Z");
        antecedentResults.AddColumn("?Q");
        antecedentResults.AddTextRow([
            "P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration",
            "1^^http://www.w3.org/2001/XMLSchema#int",
            "7^^http://www.w3.org/2001/XMLSchema#int",
            "6^^http://www.w3.org/2001/XMLSchema#int"
        ]);
        antecedentResults.AddTextRow([
            "P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration",
            "1^^http://www.w3.org/2001/XMLSchema#int",
            "9^^http://www.w3.org/2001/XMLSchema#int",
            "6^^http://www.w3.org/2001/XMLSchema#int"
        ]);

        SWRLBuiltIn builtin = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")),
            new SWRLVariableArgument(new RDFVariable("?Q")),
            new SWRLLiteralArgument(new RDFTypedLiteral("12", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(4, builtinResults.Columns);
        Assert.HasCount(1, builtinResults.Rows);
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?X"]?.ToString() ?? string.Empty), "P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Y"]?.ToString() ?? string.Empty), "1^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Z"]?.ToString() ?? string.Empty), "7^^http://www.w3.org/2001/XMLSchema#int"));
        Assert.IsTrue(string.Equals((builtinResults.Rows[0]["?Q"]?.ToString() ?? string.Empty), "6^^http://www.w3.org/2001/XMLSchema#int"));
    }

    [TestMethod]
    public void ShouldEvaluateDayTimeDurationBuiltInWithUnexistingVariableDroppingEveryRow()
    {
        //An unbound variable never satisfies a built-in: the same row is kept by the complete built-in and dropped once one variable has no column
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddColumn("?Z");
        antecedentResults.AddColumn("?Q");
        antecedentResults.AddColumn("?U");
        antecedentResults.AddTextRow(["P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration", "1^^http://www.w3.org/2001/XMLSchema#int", "7^^http://www.w3.org/2001/XMLSchema#int", "6^^http://www.w3.org/2001/XMLSchema#int", "12^^http://www.w3.org/2001/XMLSchema#int"]);

        SWRLBuiltIn completeBuiltin = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")),
            new SWRLVariableArgument(new RDFVariable("?Q")),
            new SWRLVariableArgument(new RDFVariable("?U")));
        RDFTable completeResults = completeBuiltin.EvaluateOnAntecedent(antecedentResults);
        Assert.HasCount(5, completeResults.Columns);
        Assert.HasCount(1, completeResults.Rows);
        Assert.AreEqual("P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration", completeResults.Rows[0][0]?.ToString());
        Assert.AreEqual("1^^http://www.w3.org/2001/XMLSchema#int", completeResults.Rows[0][1]?.ToString());
        Assert.AreEqual("7^^http://www.w3.org/2001/XMLSchema#int", completeResults.Rows[0][2]?.ToString());
        Assert.AreEqual("6^^http://www.w3.org/2001/XMLSchema#int", completeResults.Rows[0][3]?.ToString());
        Assert.AreEqual("12^^http://www.w3.org/2001/XMLSchema#int", completeResults.Rows[0][4]?.ToString());

        SWRLBuiltIn builtin1 = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?F")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")),
            new SWRLVariableArgument(new RDFVariable("?Q")),
            new SWRLVariableArgument(new RDFVariable("?U")));
        RDFTable builtinResults1 = builtin1.EvaluateOnAntecedent(antecedentResults);
        Assert.HasCount(5, builtinResults1.Columns);
        Assert.IsEmpty(builtinResults1.Rows);

        SWRLBuiltIn builtin2 = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?F")),
            new SWRLVariableArgument(new RDFVariable("?Z")),
            new SWRLVariableArgument(new RDFVariable("?Q")),
            new SWRLVariableArgument(new RDFVariable("?U")));
        RDFTable builtinResults2 = builtin2.EvaluateOnAntecedent(antecedentResults);
        Assert.HasCount(5, builtinResults2.Columns);
        Assert.IsEmpty(builtinResults2.Rows);

        SWRLBuiltIn builtin3 = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?F")),
            new SWRLVariableArgument(new RDFVariable("?Q")),
            new SWRLVariableArgument(new RDFVariable("?U")));
        RDFTable builtinResults3 = builtin3.EvaluateOnAntecedent(antecedentResults);
        Assert.HasCount(5, builtinResults3.Columns);
        Assert.IsEmpty(builtinResults3.Rows);

        SWRLBuiltIn builtin4 = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")),
            new SWRLVariableArgument(new RDFVariable("?F")),
            new SWRLVariableArgument(new RDFVariable("?U")));
        RDFTable builtinResults4 = builtin4.EvaluateOnAntecedent(antecedentResults);
        Assert.HasCount(5, builtinResults4.Columns);
        Assert.IsEmpty(builtinResults4.Rows);

        SWRLBuiltIn builtin5 = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")),
            new SWRLVariableArgument(new RDFVariable("?Q")),
            new SWRLVariableArgument(new RDFVariable("?F")));
        RDFTable builtinResults5 = builtin5.EvaluateOnAntecedent(antecedentResults);
        Assert.HasCount(5, builtinResults5.Columns);
        Assert.IsEmpty(builtinResults5.Rows);
    }

    [TestMethod]
    public void ShouldEvaluateDayTimeDurationBuiltInWithNullCellDroppingTheRow()
    {
        //A null cell is an unbound variable: the row holding it is dropped while the complete row is kept
        RDFTable antecedentResults = new RDFTable();
        antecedentResults.AddColumn("?X");
        antecedentResults.AddColumn("?Y");
        antecedentResults.AddColumn("?Z");
        antecedentResults.AddColumn("?Q");
        antecedentResults.AddColumn("?U");
        antecedentResults.AddTextRow(["P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration", "1^^http://www.w3.org/2001/XMLSchema#int", "7^^http://www.w3.org/2001/XMLSchema#int", "6^^http://www.w3.org/2001/XMLSchema#int", "12^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow([null, "1^^http://www.w3.org/2001/XMLSchema#int", "7^^http://www.w3.org/2001/XMLSchema#int", "6^^http://www.w3.org/2001/XMLSchema#int", "12^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration", null, "7^^http://www.w3.org/2001/XMLSchema#int", "6^^http://www.w3.org/2001/XMLSchema#int", "12^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration", "1^^http://www.w3.org/2001/XMLSchema#int", null, "6^^http://www.w3.org/2001/XMLSchema#int", "12^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration", "1^^http://www.w3.org/2001/XMLSchema#int", "7^^http://www.w3.org/2001/XMLSchema#int", null, "12^^http://www.w3.org/2001/XMLSchema#int"]);
        antecedentResults.AddTextRow(["P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration", "1^^http://www.w3.org/2001/XMLSchema#int", "7^^http://www.w3.org/2001/XMLSchema#int", "6^^http://www.w3.org/2001/XMLSchema#int", null]);

        SWRLBuiltIn builtin = SWRLBuiltIn.DayTimeDuration(
            new SWRLVariableArgument(new RDFVariable("?X")),
            new SWRLVariableArgument(new RDFVariable("?Y")),
            new SWRLVariableArgument(new RDFVariable("?Z")),
            new SWRLVariableArgument(new RDFVariable("?Q")),
            new SWRLVariableArgument(new RDFVariable("?U")));

        RDFTable builtinResults = builtin.EvaluateOnAntecedent(antecedentResults);

        Assert.IsNotNull(builtinResults);
        Assert.HasCount(5, builtinResults.Columns);
        Assert.HasCount(1, builtinResults.Rows);
        Assert.AreEqual("P1DT7H6M12S^^http://www.w3.org/2001/XMLSchema#duration", builtinResults.Rows[0][0]?.ToString());
        Assert.AreEqual("1^^http://www.w3.org/2001/XMLSchema#int", builtinResults.Rows[0][1]?.ToString());
        Assert.AreEqual("7^^http://www.w3.org/2001/XMLSchema#int", builtinResults.Rows[0][2]?.ToString());
        Assert.AreEqual("6^^http://www.w3.org/2001/XMLSchema#int", builtinResults.Rows[0][3]?.ToString());
        Assert.AreEqual("12^^http://www.w3.org/2001/XMLSchema#int", builtinResults.Rows[0][4]?.ToString());
    }
    #endregion
}

