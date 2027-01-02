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
using OWLSharp.Entailer;
using OWLSharp.Ontology;
using RDFSharp.Model;

namespace OWLSharp.Test.Entailer;

[TestClass]
public class OWLEntailmentQuestionTest
{
    #region Tests
    [TestMethod]
    public void ShouldCreateQuestionOnOneAxiom()
    {
        OWLSubClassOf axiom = new OWLSubClassOf(new OWLClass(new RDFResource("ex:A")), new OWLClass(new RDFResource("ex:B")));
        OWLEntailmentQuestion question = new OWLEntailmentQuestion(axiom);

        Assert.HasCount(1, question.Axioms);
        Assert.AreSame(axiom, question.Axioms[0]);
    }

    [TestMethod]
    public void ShouldKeepItsOwnAxioms()
    {
        List<OWLAxiom> axioms = [ new OWLDeclaration(new OWLClass(new RDFResource("ex:A"))) ];
        OWLEntailmentQuestion question = new OWLEntailmentQuestion(axioms);
        axioms.Clear();

        Assert.HasCount(1, question.Axioms);
    }

    [TestMethod]
    public void ShouldThrowExceptionOnNullAxioms()
    {
        Assert.ThrowsExactly<OWLException>(() => _ = new OWLEntailmentQuestion(null as OWLAxiom));
        Assert.ThrowsExactly<OWLException>(() => _ = new OWLEntailmentQuestion(null as List<OWLAxiom>));
        Assert.ThrowsExactly<OWLException>(() => _ = new OWLEntailmentQuestion([ null ]));
    }
    #endregion
}