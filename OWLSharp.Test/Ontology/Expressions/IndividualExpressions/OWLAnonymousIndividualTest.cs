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
using System;

namespace OWLSharp.Test.Ontology;

[TestClass]
public class OWLAnonymousIndividualTest
{
    #region Tests
    [TestMethod]
    public void ShouldCreateAnonymousIndividual()
    {
        OWLAnonymousIndividual anonIdv = new OWLAnonymousIndividual();

        Assert.IsNotNull(anonIdv);
        Assert.IsTrue(anonIdv.NodeID.StartsWith("ANON", StringComparison.OrdinalIgnoreCase));
        Assert.IsTrue(Guid.TryParse(anonIdv.NodeID[4..], out Guid _));
    }

    [TestMethod]
    public void ShouldCreateAnonymousIndividualWithNCName()
    {
        OWLAnonymousIndividual anonIdv = new OWLAnonymousIndividual("AnonIdv");

        Assert.IsNotNull(anonIdv);
        Assert.IsTrue(string.Equals(anonIdv.NodeID, "AnonIdv"));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingAnonymousIndividualBecauseNullUri()
        => Assert.ThrowsExactly<OWLException>(() => _ = new OWLAnonymousIndividual(null));

    [TestMethod]
    public void ShouldCreateAnonymousIndividualWithPrefixBecauseStartingWithDigit()
    {
        OWLAnonymousIndividual anonIdv = new OWLAnonymousIndividual("5affe0c1");

        Assert.AreEqual("ANON5affe0c1", anonIdv.NodeID);
        Assert.IsTrue(anonIdv.GetIRI().Equals(new RDFResource("bnode:ANON5affe0c1")));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingAnonymousIndividualBecauseInvalidNCName()
        => Assert.ThrowsExactly<OWLException>(() => _ = new OWLAnonymousIndividual("ex:org/AnonIdv"));

    [TestMethod]
    public void ShouldSerializeAnonymousIndividual()
    {
        OWLAnonymousIndividual anonIdv = new OWLAnonymousIndividual("AnonIdv");
        string serializedXML = OWLSerializer.SerializeObject(anonIdv);

        Assert.IsTrue(string.Equals(serializedXML,
            """<AnonymousIndividual nodeID="AnonIdv" />"""));
    }

    [TestMethod]
    public void ShouldDeserializeAnonymousIndividual()
    {
        OWLAnonymousIndividual anonIdv = OWLSerializer.DeserializeObject<OWLAnonymousIndividual>(
            """<AnonymousIndividual nodeID="AnonIdv" />""");

        Assert.IsNotNull(anonIdv);
        Assert.IsTrue(string.Equals(anonIdv.NodeID, "AnonIdv"));
    }

    [TestMethod]
    public void ShouldConvertAnonymousIndividualToGraph()
    {
        OWLAnonymousIndividual anonIdv = new OWLAnonymousIndividual("AnonIdv");
        RDFGraph graph = anonIdv.ToRDFGraph();

        Assert.IsNotNull(graph);
        Assert.AreEqual(0, graph.TriplesCount);
    }

    [TestMethod]
    public void ShouldConvertAnonymousIndividualToResource()
    {
        OWLAnonymousIndividual anonIdv = new OWLAnonymousIndividual("AnonIdv");
        RDFResource representative = anonIdv.GetIRI();

        Assert.IsNotNull(representative);
        Assert.IsTrue(representative.Equals(new RDFResource($"bnode:{anonIdv.NodeID}")));
    }
    #endregion

    #region Tests (Manchester)
    [TestMethod]
    public void ShouldSerializeToManchester()
    {
        OWLAnonymousIndividual anonIdv = new OWLAnonymousIndividual("AnonIdv");
        OWLManchesterContext manchesterContext = new OWLManchesterContext([]);

        Assert.AreEqual("_:AnonIdv", anonIdv.ToManchesterString(manchesterContext));
    }
    #endregion

    #region Tests (Functional)
    [TestMethod]
    public void ShouldSerializeToFunctional()
    {
        OWLAnonymousIndividual anonIdv = new OWLAnonymousIndividual("AnonIdv");
        OWLFunctionalContext functionalContext = new OWLFunctionalContext([]);

        Assert.AreEqual("_:AnonIdv", anonIdv.ToFunctionalString(functionalContext));
    }
    #endregion
}