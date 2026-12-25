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
using System.Collections.Generic;
using System.Linq;

namespace OWLSharp.Test.Ontology;

[TestClass]
public class OWLClassAxiomHelperTest
{
    #region Tests
    [TestMethod]
    public void ShouldGetClassAxioms()
    {
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.AGENT)),
                new OWLEquivalentClasses([ new OWLClass(RDFVocabulary.FOAF.AGENT), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION) ]),
                new OWLDisjointClasses([ new OWLClass(RDFVocabulary.FOAF.AGENT), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION), new OWLClass(RDFVocabulary.FOAF.PERSON) ]),
                new OWLDisjointUnion(new OWLClass(RDFVocabulary.FOAF.AGENT), [ new OWLClass(RDFVocabulary.FOAF.PERSON), new OWLClass(RDFVocabulary.FOAF.ORGANIZATION) ])
            ]
        };

        List<OWLSubClassOf> subClassOf = ontology.GetClassAxiomsOfType<OWLSubClassOf>();
        Assert.HasCount(1, subClassOf);

        List<OWLEquivalentClasses> equivalentClasses = ontology.GetClassAxiomsOfType<OWLEquivalentClasses>();
        Assert.HasCount(1, equivalentClasses);

        List<OWLDisjointClasses> disjointClasses = ontology.GetClassAxiomsOfType<OWLDisjointClasses>();
        Assert.HasCount(1, disjointClasses);

        List<OWLDisjointUnion> disjointUnion = ontology.GetClassAxiomsOfType<OWLDisjointUnion>();
        Assert.HasCount(1, disjointUnion);

        Assert.IsEmpty((null as OWLOntology).GetClassAxiomsOfType<OWLSubClassOf>());
    }

    [TestMethod]
    public async Task ShouldDeclareClassAxiomAsync()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareClassAxiom(new OWLSubClassOf(
            new OWLClass(RDFVocabulary.FOAF.PERSON),
            new OWLClass(RDFVocabulary.FOAF.AGENT)));

        Assert.HasCount(1, ontology.ClassAxioms);
        Assert.IsTrue(ontology.CheckHasClassAxiom(new OWLSubClassOf(
            new OWLClass(RDFVocabulary.FOAF.PERSON),
            new OWLClass(RDFVocabulary.FOAF.AGENT))));
        Assert.ThrowsExactly<OWLException>(() => ontology.DeclareClassAxiom<OWLClassAxiom>(null));

        ontology.DeclareClassAxiom(new OWLSubClassOf(
            new OWLClass(RDFVocabulary.FOAF.PERSON),
            new OWLClass(RDFVocabulary.FOAF.AGENT))); //kept as a copy until the ontology is next used
        Assert.HasCount(2, ontology.ClassAxioms);
        await ontology.DeduplicateAsync();
        Assert.HasCount(1, ontology.ClassAxioms);
    }

    [TestMethod]
    public void ShouldGetSubClassesOf()
    {
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls1"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls3")), new OWLClass(new RDFResource("ex:Cls2"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls3")))
            ]
        };

        List<OWLClassExpression> subClassesOfCls1 = ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls1")));
        Assert.HasCount(3, subClassesOfCls1);
        Assert.IsTrue(ontology.CheckIsSubClassOf(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls1"))));
        Assert.IsTrue(ontology.CheckIsSubClassOf(new OWLClass(new RDFResource("ex:Cls3")), new OWLClass(new RDFResource("ex:Cls1"))));
        Assert.IsTrue(ontology.CheckIsSubClassOf(new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls1"))));

        List<OWLClassExpression> subClassesOfCls2 = ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls2")));
        Assert.HasCount(2, subClassesOfCls2);
        Assert.IsTrue(ontology.CheckIsSubClassOf(new OWLClass(new RDFResource("ex:Cls3")), new OWLClass(new RDFResource("ex:Cls2"))));
        Assert.IsTrue(ontology.CheckIsSubClassOf(new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls2"))));

        List<OWLClassExpression> subClassesOfCls3 = ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls3")));
        Assert.HasCount(1, subClassesOfCls3);
        Assert.IsTrue(ontology.CheckIsSubClassOf(new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls3"))));

        List<OWLClassExpression> subClassesOfCls4 = ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls4")));
        Assert.IsEmpty(subClassesOfCls4);

        Assert.IsEmpty(ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls5"))));
        Assert.IsEmpty(ontology.GetSubClassesOf(null));
        Assert.IsFalse(ontology.CheckIsSubClassOf(null, new OWLClass(new RDFResource("ex:Cls2"))));
        Assert.IsFalse(ontology.CheckIsSubClassOf(new OWLClass(new RDFResource("ex:Cls2")), null));
        Assert.IsFalse((null as OWLOntology).CheckIsSubClassOf(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls1"))));
        Assert.IsEmpty((null as OWLOntology).GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls1"))));
    }

    [TestMethod]
    public void ShouldGetSubClassesOfWithEquivalentClassesDiscovery()
    {
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls1"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls3")), new OWLClass(new RDFResource("ex:Cls2"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls3"))),
                new OWLEquivalentClasses([new OWLClass(new RDFResource("ex:Cls3")), new OWLClass(new RDFResource("ex:Cls5"))]),
                new OWLEquivalentClasses([new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls6"))])
            ]
        };

        List<OWLClassExpression> subClassesOfCls1 = ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls1")));
        Assert.HasCount(5, subClassesOfCls1);

        List<OWLClassExpression> subClassesOfCls2 = ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls2")));
        Assert.HasCount(4, subClassesOfCls2);

        List<OWLClassExpression> subClassesOfCls3 = ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls3")));
        Assert.HasCount(2, subClassesOfCls3);

        List<OWLClassExpression> subClassesOfCls4 = ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls4")));
        Assert.IsEmpty(subClassesOfCls4);

        List<OWLClassExpression> subClassesOfCls5 = ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls5")));
        Assert.HasCount(2, subClassesOfCls5);

        Assert.IsEmpty(ontology.GetSubClassesOf(null));
        Assert.IsEmpty((null as OWLOntology).GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls1"))));
    }

    [TestMethod]
    public void ShouldGetSubClassesOfWithEquivalentObjectUnionOfDiscovery()
    {
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls1"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls3")), new OWLClass(new RDFResource("ex:Cls2"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls3"))),
                new OWLEquivalentClasses([new OWLClass(new RDFResource("ex:Cls1")),
                    new OWLObjectUnionOf([new OWLClass(new RDFResource("ex:Cls5")), new OWLClass(new RDFResource("ex:Cls6"))]) ])
            ]
        };

        List<OWLClassExpression> subClassesOfCls1 = ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls1")));
        Assert.HasCount(5, subClassesOfCls1);
        Assert.IsTrue(ontology.CheckIsSubClassOf(new OWLClass(new RDFResource("ex:Cls5")), new OWLClass(new RDFResource("ex:Cls1"))));
        Assert.IsTrue(ontology.CheckIsSubClassOf(new OWLClass(new RDFResource("ex:Cls6")), new OWLClass(new RDFResource("ex:Cls1"))));

        List<OWLClassExpression> subClassesOfCls2 = ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls2")));
        Assert.HasCount(2, subClassesOfCls2);

        List<OWLClassExpression> subClassesOfCls3 = ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls3")));
        Assert.HasCount(1, subClassesOfCls3);

        List<OWLClassExpression> subClassesOfCls4 = ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls4")));
        Assert.IsEmpty(subClassesOfCls4);

        Assert.IsEmpty(ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls5"))));
        Assert.IsEmpty(ontology.GetSubClassesOf(null));
        Assert.IsEmpty((null as OWLOntology).GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls1"))));
    }

    [TestMethod]
    public void ShouldGetSubClassesOfWithDisjointUnionOfDiscovery()
    {
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls1"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls3")), new OWLClass(new RDFResource("ex:Cls2"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls3"))),
                new OWLDisjointUnion(new OWLClass(new RDFResource("ex:Cls1")),
                    [ new OWLClass(new RDFResource("ex:Cls5")), new OWLClass(new RDFResource("ex:Cls6")) ])
            ]
        };

        List<OWLClassExpression> subClassesOfCls1 = ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls1")));
        Assert.HasCount(5, subClassesOfCls1);
        Assert.IsTrue(ontology.CheckIsSubClassOf(new OWLClass(new RDFResource("ex:Cls5")), new OWLClass(new RDFResource("ex:Cls1"))));
        Assert.IsTrue(ontology.CheckIsSubClassOf(new OWLClass(new RDFResource("ex:Cls6")), new OWLClass(new RDFResource("ex:Cls1"))));

        List<OWLClassExpression> subClassesOfCls2 = ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls2")));
        Assert.HasCount(2, subClassesOfCls2);

        List<OWLClassExpression> subClassesOfCls3 = ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls3")));
        Assert.HasCount(1, subClassesOfCls3);

        List<OWLClassExpression> subClassesOfCls4 = ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls4")));
        Assert.IsEmpty(subClassesOfCls4);

        Assert.IsEmpty(ontology.GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls5"))));
        Assert.IsEmpty(ontology.GetSubClassesOf(null));
        Assert.IsEmpty((null as OWLOntology).GetSubClassesOf(new OWLClass(new RDFResource("ex:Cls1"))));
    }

    [TestMethod]
    public void ShouldGetSuperClassesOf()
    {
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls1"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls3")), new OWLClass(new RDFResource("ex:Cls2"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls3")))
            ]
        };

        List<OWLClassExpression> superClassesOfCls1 = ontology.GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls1")));
        Assert.IsEmpty(superClassesOfCls1);

        List<OWLClassExpression> superClassesOfCls2 = ontology.GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls2")));
        Assert.HasCount(1, superClassesOfCls2);
        Assert.IsTrue(ontology.CheckIsSuperClassOf(new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls2"))));

        List<OWLClassExpression> superClassesOfCls3 = ontology.GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls3")));
        Assert.HasCount(2, superClassesOfCls3);
        Assert.IsTrue(ontology.CheckIsSuperClassOf(new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls3"))));
        Assert.IsTrue(ontology.CheckIsSuperClassOf(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls3"))));

        List<OWLClassExpression> superClassesOfCls4 = ontology.GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls4")));
        Assert.HasCount(3, superClassesOfCls4);
        Assert.IsTrue(ontology.CheckIsSuperClassOf(new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls4"))));
        Assert.IsTrue(ontology.CheckIsSuperClassOf(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls4"))));
        Assert.IsTrue(ontology.CheckIsSuperClassOf(new OWLClass(new RDFResource("ex:Cls3")), new OWLClass(new RDFResource("ex:Cls4"))));

        Assert.IsEmpty(ontology.GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls5"))));
        Assert.IsEmpty(ontology.GetSuperClassesOf(null));
        Assert.IsFalse(ontology.CheckIsSuperClassOf(null, new OWLClass(new RDFResource("ex:Cls2"))));
        Assert.IsFalse(ontology.CheckIsSuperClassOf(new OWLClass(new RDFResource("ex:Cls2")), null));
        Assert.IsFalse((null as OWLOntology).CheckIsSuperClassOf(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls1"))));
        Assert.IsEmpty((null as OWLOntology).GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls1"))));
    }

    [TestMethod]
    public void ShouldGetSuperClassesOfWithEquivalentClassesDiscovery()
    {
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls1"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls3")), new OWLClass(new RDFResource("ex:Cls2"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls3"))),
                new OWLEquivalentClasses([new OWLClass(new RDFResource("ex:Cls3")), new OWLClass(new RDFResource("ex:Cls5"))]),
                new OWLEquivalentClasses([new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls6"))])
            ]
        };

        List<OWLClassExpression> superClassesOfCls1 = ontology.GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls1")));
        Assert.IsEmpty(superClassesOfCls1);

        List<OWLClassExpression> superClassesOfCls2 = ontology.GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls2")));
        Assert.HasCount(1, superClassesOfCls2);

        List<OWLClassExpression> superClassesOfCls3 = ontology.GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls3")));
        Assert.HasCount(2, superClassesOfCls3);

        List<OWLClassExpression> superClassesOfCls4 = ontology.GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls4")));
        Assert.HasCount(4, superClassesOfCls4);

        List<OWLClassExpression> superClassesOfCls5 = ontology.GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls5")));
        Assert.HasCount(2, superClassesOfCls5);

        Assert.IsEmpty(ontology.GetSuperClassesOf(null));
        Assert.IsEmpty((null as OWLOntology).GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls1"))));
    }

    [TestMethod]
    public void ShouldGetSuperClassesOfWithDisjointUnionOfDiscovery()
    {
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls1"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls3")), new OWLClass(new RDFResource("ex:Cls2"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls3"))),
                new OWLDisjointUnion(new OWLClass(new RDFResource("ex:Cls4")),
                    [ new OWLClass(new RDFResource("ex:Cls5")), new OWLClass(new RDFResource("ex:Cls6")) ])
            ]
        };

        List<OWLClassExpression> superClassesOfCls1 = ontology.GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls1")));
        Assert.IsEmpty(superClassesOfCls1);

        List<OWLClassExpression> superClassesOfCls2 = ontology.GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls2")));
        Assert.HasCount(1, superClassesOfCls2);

        List<OWLClassExpression> superClassesOfCls3 = ontology.GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls3")));
        Assert.HasCount(2, superClassesOfCls3);

        List<OWLClassExpression> superClassesOfCls4 = ontology.GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls4")));
        Assert.HasCount(3, superClassesOfCls4);

        List<OWLClassExpression> superClassesOfCls5 = ontology.GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls5")));
        Assert.HasCount(1, superClassesOfCls5);
        Assert.IsTrue(ontology.CheckIsSuperClassOf(new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls5"))));
        Assert.IsEmpty(ontology.GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls7"))));
        Assert.IsEmpty(ontology.GetSuperClassesOf(null));
        Assert.IsEmpty((null as OWLOntology).GetSuperClassesOf(new OWLClass(new RDFResource("ex:Cls1"))));
    }

    [TestMethod]
    public void ShouldGetEquivalentClassesThroughStructurallyEqualAnonymousExpressions()
    {
        //Two classes made equivalent to two distinct copies of the same restriction, as a reader builds them from two blank nodes
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:Cls1")), new OWLObjectExactCardinality(new OWLObjectProperty(new RDFResource("ex:p")), 1) ]),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:Cls2")), new OWLObjectExactCardinality(new OWLObjectProperty(new RDFResource("ex:p")), 1) ])
            ]
        };

        //The copies are one class expression, so the two classes meet through it and the restriction counts once
        List<OWLClassExpression> equivalentClassesOfCls1 = ontology.GetEquivalentClasses(new OWLClass(new RDFResource("ex:Cls1")));
        Assert.HasCount(2, equivalentClassesOfCls1);
        Assert.IsTrue(equivalentClassesOfCls1.Any(cex => cex is OWLObjectExactCardinality));
        Assert.IsTrue(ontology.CheckAreEquivalentClasses(new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls2"))));
        Assert.IsTrue(ontology.CheckAreEquivalentClasses(new OWLClass(new RDFResource("ex:Cls2")), new OWLObjectExactCardinality(new OWLObjectProperty(new RDFResource("ex:p")), 1)));
        Assert.IsFalse(ontology.CheckAreEquivalentClasses(new OWLClass(new RDFResource("ex:Cls2")), new OWLObjectExactCardinality(new OWLObjectProperty(new RDFResource("ex:p")), 2)));
    }

    [TestMethod]
    public void ShouldGetEquivalentClasses()
    {
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls3")) ]),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls4")) ]),
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls5")) ])
            ]
        };

        List<OWLClassExpression> equivalentClassesOfCls1 = ontology.GetEquivalentClasses(new OWLClass(new RDFResource("ex:Cls1")));
        Assert.HasCount(4, equivalentClassesOfCls1);
        Assert.IsTrue(ontology.CheckAreEquivalentClasses(new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls2"))));
        Assert.IsTrue(ontology.CheckAreEquivalentClasses(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls1"))));
        Assert.IsTrue(ontology.CheckAreEquivalentClasses(new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls4"))));
        Assert.IsTrue(ontology.CheckAreEquivalentClasses(new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls1"))));
        Assert.IsTrue(ontology.CheckAreEquivalentClasses(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls4"))));
        Assert.IsTrue(ontology.CheckAreEquivalentClasses(new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls2"))));
        Assert.IsTrue(ontology.CheckAreEquivalentClasses(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls5"))));
        Assert.IsTrue(ontology.CheckAreEquivalentClasses(new OWLClass(new RDFResource("ex:Cls5")), new OWLClass(new RDFResource("ex:Cls2"))));
        Assert.IsTrue(ontology.CheckAreEquivalentClasses(new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls5"))));
        Assert.IsTrue(ontology.CheckAreEquivalentClasses(new OWLClass(new RDFResource("ex:Cls5")), new OWLClass(new RDFResource("ex:Cls4"))));
        Assert.IsTrue(ontology.CheckAreEquivalentClasses(new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls5"))));
        Assert.IsTrue(ontology.CheckAreEquivalentClasses(new OWLClass(new RDFResource("ex:Cls5")), new OWLClass(new RDFResource("ex:Cls1"))));

        List<OWLClassExpression> equivalentClassesOfCls2 = ontology.GetEquivalentClasses(new OWLClass(new RDFResource("ex:Cls2")));
        Assert.HasCount(4, equivalentClassesOfCls2);

        List<OWLClassExpression> equivalentClassesOfCls3 = ontology.GetEquivalentClasses(new OWLClass(new RDFResource("ex:Cls3")));
        Assert.HasCount(4, equivalentClassesOfCls3);

        List<OWLClassExpression> equivalentClassesOfCls4 = ontology.GetEquivalentClasses(new OWLClass(new RDFResource("ex:Cls4")));
        Assert.HasCount(4, equivalentClassesOfCls4);

        Assert.IsEmpty(ontology.GetEquivalentClasses(new OWLClass(new RDFResource("ex:Cls6"))));
        Assert.IsEmpty(ontology.GetEquivalentClasses(null));
        Assert.IsFalse(ontology.CheckAreEquivalentClasses(null, new OWLClass(new RDFResource("ex:Cls1"))));
        Assert.IsFalse(ontology.CheckAreEquivalentClasses(new OWLClass(new RDFResource("ex:Cls1")), null));
        Assert.IsFalse((null as OWLOntology).CheckAreEquivalentClasses(new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls2"))));
        Assert.IsEmpty((null as OWLOntology).GetEquivalentClasses(new OWLClass(new RDFResource("ex:Cls1"))));
    }

    [TestMethod]
    public void ShouldGetDisjointClassesFromDisjointUnion()
    {
        OWLClass wine = new OWLClass(new RDFResource("ex:Wine"));
        OWLClass stillWine = new OWLClass(new RDFResource("ex:StillWine"));
        OWLClass sparklingWine = new OWLClass(new RDFResource("ex:SparklingWine"));
        OWLClass redStillWine = new OWLClass(new RDFResource("ex:RedStillWine"));
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLDisjointUnion(wine, [ stillWine, sparklingWine ]),
                new OWLEquivalentClasses([ redStillWine, stillWine ])
            ]
        };

        //The parts of the union are pairwise disjoint (while the union is not disjoint with its parts)
        Assert.IsTrue(ontology.CheckAreDisjointClasses(stillWine, sparklingWine));
        Assert.IsTrue(ontology.CheckAreDisjointClasses(sparklingWine, stillWine));
        Assert.IsFalse(ontology.CheckAreDisjointClasses(wine, stillWine));
        Assert.IsFalse(ontology.CheckAreDisjointClasses(stillWine, wine));

        //A class equivalent to a part is disjoint with the other part
        Assert.IsTrue(ontology.CheckAreDisjointClasses(redStillWine, sparklingWine));
    }

    [TestMethod]
    public void ShouldGetDisjointClasses()
    {
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLDisjointClasses([ new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls3")) ]),
                new OWLDisjointClasses([ new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls4")) ]),
                new OWLDisjointClasses([ new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls5")) ])
            ]
        };

        List<OWLClassExpression> disjointClassesOfCls1 = ontology.GetDisjointClasses(new OWLClass(new RDFResource("ex:Cls1")));
        Assert.HasCount(3, disjointClassesOfCls1);
        Assert.IsTrue(ontology.CheckAreDisjointClasses(new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls2"))));
        Assert.IsTrue(ontology.CheckAreDisjointClasses(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls1"))));
        Assert.IsTrue(ontology.CheckAreDisjointClasses(new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls3"))));
        Assert.IsTrue(ontology.CheckAreDisjointClasses(new OWLClass(new RDFResource("ex:Cls3")), new OWLClass(new RDFResource("ex:Cls1"))));
        Assert.IsTrue(ontology.CheckAreDisjointClasses(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls3"))));
        Assert.IsTrue(ontology.CheckAreDisjointClasses(new OWLClass(new RDFResource("ex:Cls3")), new OWLClass(new RDFResource("ex:Cls2"))));
        Assert.IsTrue(ontology.CheckAreDisjointClasses(new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls4"))));
        Assert.IsTrue(ontology.CheckAreDisjointClasses(new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls1"))));
        Assert.IsTrue(ontology.CheckAreDisjointClasses(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls5"))));
        Assert.IsTrue(ontology.CheckAreDisjointClasses(new OWLClass(new RDFResource("ex:Cls5")), new OWLClass(new RDFResource("ex:Cls2"))));

        List<OWLClassExpression> disjointClassesOfCls2 = ontology.GetDisjointClasses(new OWLClass(new RDFResource("ex:Cls2")));
        Assert.HasCount(3, disjointClassesOfCls2);

        List<OWLClassExpression> disjointClassesOfCls3 = ontology.GetDisjointClasses(new OWLClass(new RDFResource("ex:Cls3")));
        Assert.HasCount(2, disjointClassesOfCls3);

        List<OWLClassExpression> disjointOfCls4 = ontology.GetDisjointClasses(new OWLClass(new RDFResource("ex:Cls4")));
        Assert.HasCount(1, disjointOfCls4);

        Assert.IsEmpty(ontology.GetDisjointClasses(new OWLClass(new RDFResource("ex:Cls6"))));
        Assert.IsEmpty(ontology.GetDisjointClasses(null));
        Assert.IsFalse(ontology.CheckAreDisjointClasses(null, new OWLClass(new RDFResource("ex:Cls1"))));
        Assert.IsFalse(ontology.CheckAreDisjointClasses(new OWLClass(new RDFResource("ex:Cls1")), null));
        Assert.IsFalse((null as OWLOntology).CheckAreDisjointClasses(new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls2"))));
        Assert.IsEmpty((null as OWLOntology).GetDisjointClasses(new OWLClass(new RDFResource("ex:Cls1"))));
    }

    [TestMethod]
    public void ShouldGetDisjointClassesWithEquivalentClassesDiscovery()
    {
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLEquivalentClasses([ new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls2"))]),
                new OWLDisjointClasses([ new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls3")) ]),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls4")), new OWLClass(new RDFResource("ex:Cls1")))
            ]
        };

        List<OWLClassExpression> disjointClassesOfCls1 = ontology.GetDisjointClasses(new OWLClass(new RDFResource("ex:Cls1")));
        Assert.HasCount(1, disjointClassesOfCls1);

        List<OWLClassExpression> disjointClassesOfCls2 = ontology.GetDisjointClasses(new OWLClass(new RDFResource("ex:Cls2")));
        Assert.HasCount(1, disjointClassesOfCls2);

        List<OWLClassExpression> disjointClassesOfCls3 = ontology.GetDisjointClasses(new OWLClass(new RDFResource("ex:Cls3")));
        Assert.HasCount(1, disjointClassesOfCls3);

        List<OWLClassExpression> disjointOfCls4 = ontology.GetDisjointClasses(new OWLClass(new RDFResource("ex:Cls4")));
        Assert.HasCount(1, disjointOfCls4);
    }

    [TestMethod]
    public void ShouldGetDisjointClassesWithSubClassOfDiscovery()
    {
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls2")), new OWLClass(new RDFResource("ex:Cls1"))),
                new OWLSubClassOf(new OWLClass(new RDFResource("ex:Cls3")), new OWLClass(new RDFResource("ex:Cls2"))),
                new OWLDisjointClasses([ new OWLClass(new RDFResource("ex:Cls1")), new OWLClass(new RDFResource("ex:Cls4")) ])
            ]
        };

        List<OWLClassExpression> disjointClassesOfCls1 = ontology.GetDisjointClasses(new OWLClass(new RDFResource("ex:Cls1")));
        Assert.HasCount(1, disjointClassesOfCls1);

        List<OWLClassExpression> disjointClassesOfCls2 = ontology.GetDisjointClasses(new OWLClass(new RDFResource("ex:Cls2")));
        Assert.HasCount(1, disjointClassesOfCls2);

        List<OWLClassExpression> disjointClassesOfCls3 = ontology.GetDisjointClasses(new OWLClass(new RDFResource("ex:Cls3")));
        Assert.HasCount(1, disjointClassesOfCls3);

        List<OWLClassExpression> disjointOfCls4 = ontology.GetDisjointClasses(new OWLClass(new RDFResource("ex:Cls4")));
        Assert.HasCount(1, disjointOfCls4);
    }

    [TestMethod]
    public void ShouldRelateClassesThroughCopiesOfAnonymousExpression()
    {
        //Each call writes a new copy of the same restriction, as reading it from more axioms of a file does
        OWLObjectMaxCardinality Restriction() => new OWLObjectMaxCardinality(new OWLObjectProperty(new RDFResource("ex:op")), 1);
        OWLClass sub = new OWLClass(new RDFResource("ex:Sub")), super = new OWLClass(new RDFResource("ex:Super")), other = new OWLClass(new RDFResource("ex:Other"));
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [
                new OWLSubClassOf(sub, Restriction()),
                new OWLSubClassOf(Restriction(), super),
                new OWLDisjointClasses([ Restriction(), other ])
            ]
        };

        Assert.IsTrue(ontology.CheckIsSubClassOf(sub, super));
        Assert.IsTrue(ontology.CheckIsSuperClassOf(super, sub));
        Assert.IsTrue(ontology.GetSuperClassesOf(Restriction()).Any(cls => cls.GetIRI().Equals(super.GetIRI())));
        Assert.IsTrue(ontology.GetSubClassesOf(Restriction()).Any(cls => cls.GetIRI().Equals(sub.GetIRI())));
        Assert.IsTrue(ontology.CheckAreDisjointClasses(sub, other));
        Assert.IsTrue(ontology.CheckAreDisjointClasses(Restriction(), other));
    }
    #endregion
}

[TestClass]
public class OWLClassHierarchyTest
{
    #region Utilities
    private static OWLClass Class(string name) => new OWLClass(new RDFResource($"ex:{name}"));

    //The classes of an answer by their short names, in the order they are given
    private static string NamesOf(List<OWLClassExpression> clsExprs) => string.Join(" ", clsExprs.Select(clsExpr => clsExpr.GetIRI().ToString().Replace("ex:", string.Empty)));
    #endregion

    #region Tests
    [TestMethod]
    public void ShouldGiveSubAndSuperClasses()
    {
        OWLClassHierarchy classHierarchy = new OWLClassHierarchy(new OWLOntology
        {
            ClassAxioms = [
                new OWLSubClassOf(Class("B"), Class("A")),
                new OWLSubClassOf(Class("D"), Class("A")),
                new OWLSubClassOf(Class("C"), Class("B")),
                new OWLEquivalentClasses([ Class("C"), Class("E") ]),
                new OWLDisjointUnion(Class("A"), [ Class("F"), Class("G") ])
            ]
        });

        //The direct subclasses first, then those of each of them, their equivalents and the parts of the union
        Assert.AreEqual("B D C E F G", NamesOf(classHierarchy.GetSubClassesOf(Class("A"))));
        Assert.AreEqual("B A", NamesOf(classHierarchy.GetSuperClassesOf(Class("E"))));
        Assert.AreEqual("A", NamesOf(classHierarchy.GetSuperClassesOf(Class("F"))));
        Assert.IsEmpty(classHierarchy.GetSuperClassesOf(Class("A")));
        Assert.IsEmpty(classHierarchy.GetSubClassesOf(Class("Unknown")));
    }

    [TestMethod]
    public void ShouldGiveSubClassesThroughEquivalentUnion()
    {
        OWLClassHierarchy classHierarchy = new OWLClassHierarchy(new OWLOntology
        {
            ClassAxioms = [ new OWLEquivalentClasses([ Class("A"), new OWLObjectUnionOf([ Class("B"), Class("C") ]) ]) ]
        });

        Assert.AreEqual("B C", NamesOf(classHierarchy.GetSubClassesOf(Class("A"))));
    }

    [TestMethod]
    public void ShouldGiveEquivalentClassesEachOnceWithoutTheGivenOne()
    {
        //Each call writes a new copy of the same restriction, as reading it from more axioms of a file does
        OWLObjectSomeValuesFrom Restriction() => new OWLObjectSomeValuesFrom(new OWLObjectProperty(new RDFResource("ex:op")), Class("Z"));
        OWLClassHierarchy classHierarchy = new OWLClassHierarchy(new OWLOntology
        {
            ClassAxioms = [
                new OWLEquivalentClasses([ Class("A"), Class("A") ]),
                new OWLEquivalentClasses([ Class("A"), Restriction() ]),
                new OWLEquivalentClasses([ Restriction(), Class("B") ]),
                new OWLEquivalentClasses([ Class("B"), Restriction() ])
            ]
        });

        List<OWLClassExpression> equivalentClasses = classHierarchy.GetEquivalentClasses(Class("A"));
        Assert.HasCount(2, equivalentClasses);
        Assert.IsInstanceOfType<OWLObjectSomeValuesFrom>(equivalentClasses[0]);
        Assert.AreEqual("B", NamesOf([ equivalentClasses[1] ]));
        Assert.AreEqual("A B", NamesOf(classHierarchy.GetEquivalentClasses(Restriction())));
    }

    [TestMethod]
    public void ShouldGiveDisjointClassesThroughSuperAndEquivalentClasses()
    {
        OWLClassHierarchy classHierarchy = new OWLClassHierarchy(new OWLOntology
        {
            ClassAxioms = [
                new OWLSubClassOf(Class("B"), Class("A")),
                new OWLEquivalentClasses([ Class("B"), Class("C") ]),
                new OWLDisjointClasses([ Class("A"), Class("D"), Class("E") ]),
                new OWLDisjointUnion(Class("U"), [ Class("C"), Class("F") ])
            ]
        });

        Assert.AreEqual("F D E", NamesOf(classHierarchy.GetDisjointClasses(Class("B"))));
        Assert.AreEqual("D E", NamesOf(classHierarchy.GetDisjointClasses(Class("A"))));
        Assert.IsEmpty(classHierarchy.GetDisjointClasses(Class("U")));
    }

    [TestMethod]
    public void ShouldVisitCyclicAndDeepHierarchies()
    {
        //A class inclusion cycle makes each class a subclass of itself
        OWLClassHierarchy cyclicHierarchy = new OWLClassHierarchy(new OWLOntology
        {
            ClassAxioms = [ new OWLSubClassOf(Class("A"), Class("B")), new OWLSubClassOf(Class("B"), Class("A")) ]
        });
        Assert.AreEqual("B A", NamesOf(cyclicHierarchy.GetSubClassesOf(Class("A"))));

        //One class under the other: a visit by nested calls would exhaust the stack
        OWLClassHierarchy deepHierarchy = new OWLClassHierarchy(new OWLOntology
        {
            ClassAxioms = [.. Enumerable.Range(1, 50000).Select(depth => new OWLSubClassOf(Class($"C{depth}"), Class($"C{depth - 1}"))) ]
        });
        Assert.HasCount(50000, deepHierarchy.GetSubClassesOf(Class("C0")));
        Assert.HasCount(50000, deepHierarchy.GetSuperClassesOf(Class("C50000")));
    }
    #endregion
}