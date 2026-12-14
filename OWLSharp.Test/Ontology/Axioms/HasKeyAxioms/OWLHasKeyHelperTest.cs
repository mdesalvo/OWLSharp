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

using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using RDFSharp.Model;

namespace OWLSharp.Test.Ontology;

[TestClass]
public class OWLHasKeyHelperTest
{
    #region Tests
    [TestMethod]
    public async Task ShouldDeclareHasKeyAsync()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareHasKey(new OWLHasKey(
            new OWLClass(RDFVocabulary.FOAF.AGENT),
            [new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)]));
        ontology.DeclareHasKey(new OWLHasKey(
            new OWLClass(RDFVocabulary.FOAF.AGENT),
            [new OWLDataProperty(RDFVocabulary.FOAF.AGE)]));

        Assert.HasCount(2, ontology.KeyAxioms);
        Assert.IsTrue(ontology.CheckHasKey(new OWLHasKey(
            new OWLClass(RDFVocabulary.FOAF.AGENT),
            [new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)])));
        Assert.IsTrue(ontology.CheckHasKey(new OWLHasKey(
            new OWLClass(RDFVocabulary.FOAF.AGENT),
            [new OWLDataProperty(RDFVocabulary.FOAF.AGE)])));
        Assert.ThrowsExactly<OWLException>(() => ontology.DeclareHasKey(null));

        ontology.DeclareHasKey(new OWLHasKey(
            new OWLClass(RDFVocabulary.FOAF.AGENT),
            [new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)])); //kept as a copy until the ontology is next used
        ontology.DeclareHasKey(new OWLHasKey(
            new OWLClass(RDFVocabulary.FOAF.AGENT),
            [new OWLDataProperty(RDFVocabulary.FOAF.AGE)])); //kept as a copy until the ontology is next used
        Assert.HasCount(4, ontology.KeyAxioms);
        await ontology.DeduplicateAsync();
        Assert.HasCount(2, ontology.KeyAxioms);
    }
    #endregion
}