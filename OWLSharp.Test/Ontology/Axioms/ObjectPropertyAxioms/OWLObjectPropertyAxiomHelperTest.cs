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
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using RDFSharp.Model;

namespace OWLSharp.Test.Ontology;

[TestClass]
public class OWLObjectPropertyAxiomHelperTest
{
    #region Tests
    [TestMethod]
    public void ShouldGetObjectPropertyAxioms()
    {
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(new OWLObjectPropertyChain([ new OWLObjectProperty(new RDFResource("ex:hasFather")), new OWLObjectProperty(new RDFResource("ex:hasBrother")) ]), new OWLObjectProperty(new RDFResource("ex:hasUncle"))),
                new OWLTransitiveObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLSymmetricObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLReflexiveObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLObjectPropertyRange(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLClass(RDFVocabulary.FOAF.PERSON)),
                new OWLObjectPropertyDomain(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLClass(RDFVocabulary.FOAF.PERSON)),
                new OWLIrreflexiveObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLInverseObjectProperties(new OWLObjectProperty(new RDFResource("ex:hasWife")), new OWLObjectProperty(new RDFResource("ex:isWifeOf"))),
                new OWLInverseFunctionalObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLFunctionalObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLEquivalentObjectProperties([ new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLObjectProperty(RDFVocabulary.FOAF.MEMBER) ]),
                new OWLDisjointObjectProperties([ new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS), new OWLObjectProperty(RDFVocabulary.FOAF.MEMBER), new OWLObjectProperty(RDFVocabulary.FOAF.ACCOUNT) ]),
                new OWLAsymmetricObjectProperty(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS))
            ]
        };

        List<OWLSubObjectPropertyOf> subObjectPropertyOf = ontology.GetObjectPropertyAxiomsOfType<OWLSubObjectPropertyOf>();
        Assert.HasCount(1, subObjectPropertyOf);

        List<OWLTransitiveObjectProperty> transitiveObjectProperty = ontology.GetObjectPropertyAxiomsOfType<OWLTransitiveObjectProperty>();
        Assert.HasCount(1, transitiveObjectProperty);

        List<OWLSymmetricObjectProperty> symmetricObjectProperty = ontology.GetObjectPropertyAxiomsOfType<OWLSymmetricObjectProperty>();
        Assert.HasCount(1, symmetricObjectProperty);

        List<OWLReflexiveObjectProperty> reflexiveObjectProperty = ontology.GetObjectPropertyAxiomsOfType<OWLReflexiveObjectProperty>();
        Assert.HasCount(1, reflexiveObjectProperty);

        List<OWLObjectPropertyRange> objectPropertyRange = ontology.GetObjectPropertyAxiomsOfType<OWLObjectPropertyRange>();
        Assert.HasCount(1, objectPropertyRange);

        List<OWLObjectPropertyDomain> objectPropertyDomain = ontology.GetObjectPropertyAxiomsOfType<OWLObjectPropertyDomain>();
        Assert.HasCount(1, objectPropertyDomain);

        List<OWLIrreflexiveObjectProperty> irreflexiveObjectProperty = ontology.GetObjectPropertyAxiomsOfType<OWLIrreflexiveObjectProperty>();
        Assert.HasCount(1, irreflexiveObjectProperty);

        List<OWLInverseObjectProperties> inverseObjectProperty = ontology.GetObjectPropertyAxiomsOfType<OWLInverseObjectProperties>();
        Assert.HasCount(1, inverseObjectProperty);

        List<OWLInverseFunctionalObjectProperty> inverseFunctionalObjectProperty = ontology.GetObjectPropertyAxiomsOfType<OWLInverseFunctionalObjectProperty>();
        Assert.HasCount(1, inverseFunctionalObjectProperty);

        List<OWLFunctionalObjectProperty> functionalObjectProperty = ontology.GetObjectPropertyAxiomsOfType<OWLFunctionalObjectProperty>();
        Assert.HasCount(1, functionalObjectProperty);

        List<OWLEquivalentObjectProperties> equivalentObjectProperty = ontology.GetObjectPropertyAxiomsOfType<OWLEquivalentObjectProperties>();
        Assert.HasCount(1, equivalentObjectProperty);

        List<OWLDisjointObjectProperties> disjointObjectProperty = ontology.GetObjectPropertyAxiomsOfType<OWLDisjointObjectProperties>();
        Assert.HasCount(1, disjointObjectProperty);

        List<OWLAsymmetricObjectProperty> asymmetricObjectProperty = ontology.GetObjectPropertyAxiomsOfType<OWLAsymmetricObjectProperty>();
        Assert.HasCount(1, asymmetricObjectProperty);

        Assert.IsEmpty((null as OWLOntology).GetObjectPropertyAxiomsOfType<OWLSubObjectPropertyOf>());
    }

    [TestMethod]
    public async Task ShouldDeclareObjectPropertyAxiomAsync()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareObjectPropertyAxiom(new OWLSubObjectPropertyOf(
            new OWLObjectProperty(RDFVocabulary.FOAF.SHA1),
            new OWLObjectInverseOf(new OWLObjectProperty(RDFVocabulary.FOAF.TITLE))));

        Assert.HasCount(1, ontology.ObjectPropertyAxioms);
        Assert.IsTrue(ontology.CheckHasObjectPropertyAxiom(new OWLSubObjectPropertyOf(
            new OWLObjectProperty(RDFVocabulary.FOAF.SHA1),
            new OWLObjectInverseOf(new OWLObjectProperty(RDFVocabulary.FOAF.TITLE)))));
        Assert.ThrowsExactly<OWLException>(() => ontology.DeclareObjectPropertyAxiom<OWLObjectPropertyAxiom>(null));

        ontology.DeclareObjectPropertyAxiom(new OWLSubObjectPropertyOf(
            new OWLObjectProperty(RDFVocabulary.FOAF.SHA1),
            new OWLObjectInverseOf(new OWLObjectProperty(RDFVocabulary.FOAF.TITLE)))); //kept as a copy until the ontology is next used
        Assert.HasCount(2, ontology.ObjectPropertyAxioms);
        await ontology.DeduplicateAsync();
        Assert.HasCount(1, ontology.ObjectPropertyAxioms);
    }

    [TestMethod]
    public void ShouldGetSubObjectPropertiesOf()
    {
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp1"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp3")), new OWLObjectProperty(new RDFResource("ex:Obp2"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp4")), new OWLObjectProperty(new RDFResource("ex:Obp3")))
            ]
        };

        List<OWLObjectPropertyExpression> subObjectPropertiesOfObp1 = ontology.GetSubObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp1")));
        Assert.HasCount(3, subObjectPropertiesOfObp1);
        Assert.IsTrue(ontology.CheckIsSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp1"))));
        Assert.IsTrue(ontology.CheckIsSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp3")), new OWLObjectProperty(new RDFResource("ex:Obp1"))));
        Assert.IsTrue(ontology.CheckIsSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp4")), new OWLObjectProperty(new RDFResource("ex:Obp1"))));

        List<OWLObjectPropertyExpression> subObjectPropertiesOfObp2 = ontology.GetSubObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp2")));
        Assert.HasCount(2, subObjectPropertiesOfObp2);
        Assert.IsTrue(ontology.CheckIsSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp3")), new OWLObjectProperty(new RDFResource("ex:Obp2"))));
        Assert.IsTrue(ontology.CheckIsSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp4")), new OWLObjectProperty(new RDFResource("ex:Obp2"))));

        List<OWLObjectPropertyExpression> subObjectPropertiesOfObp3 = ontology.GetSubObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp3")));
        Assert.HasCount(1, subObjectPropertiesOfObp3);
        Assert.IsTrue(ontology.CheckIsSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp4")), new OWLObjectProperty(new RDFResource("ex:Obp3"))));

        List<OWLObjectPropertyExpression> subObjectPropertiesOfObp4 = ontology.GetSubObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp4")));
        Assert.IsEmpty(subObjectPropertiesOfObp4);

        Assert.IsEmpty(ontology.GetSubObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp5"))));
        Assert.IsEmpty(ontology.GetSubObjectPropertiesOf(null));
        Assert.IsFalse(ontology.CheckIsSubObjectPropertyOf(null, new OWLObjectProperty(new RDFResource("ex:Obp2"))));
        Assert.IsFalse(ontology.CheckIsSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp2")), null));
        Assert.IsFalse((null as OWLOntology).CheckIsSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp1"))));
        Assert.IsEmpty((null as OWLOntology).GetSubObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp1"))));
    }

    [TestMethod]
    public void ShouldGetSubObjectPropertiesOfWithEquivalentObjectPropertiesDiscovery()
    {
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp1"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp3")), new OWLObjectProperty(new RDFResource("ex:Obp2"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp4")), new OWLObjectProperty(new RDFResource("ex:Obp3"))),
                new OWLEquivalentObjectProperties([new OWLObjectProperty(new RDFResource("ex:Obp3")), new OWLObjectProperty(new RDFResource("ex:Obp5"))]),
                new OWLEquivalentObjectProperties([new OWLObjectProperty(new RDFResource("ex:Obp4")), new OWLObjectProperty(new RDFResource("ex:Obp6"))])
            ]
        };

        List<OWLObjectPropertyExpression> subObjectPropertiesOfObp1 = ontology.GetSubObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp1")));
        Assert.HasCount(5, subObjectPropertiesOfObp1);

        List<OWLObjectPropertyExpression> subObjectPropertiesOfObp2 = ontology.GetSubObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp2")));
        Assert.HasCount(4, subObjectPropertiesOfObp2);

        List<OWLObjectPropertyExpression> subObjectPropertiesOfObp3 = ontology.GetSubObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp3")));
        Assert.HasCount(2, subObjectPropertiesOfObp3);

        List<OWLObjectPropertyExpression> subObjectPropertiesOfObp4 = ontology.GetSubObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp4")));
        Assert.IsEmpty(subObjectPropertiesOfObp4);

        List<OWLObjectPropertyExpression> subObjectPropertiesOfObp5 = ontology.GetSubObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp5")));
        Assert.HasCount(2, subObjectPropertiesOfObp5);

        Assert.IsEmpty(ontology.GetSubObjectPropertiesOf(null));
        Assert.IsEmpty((null as OWLOntology).GetSubObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp1"))));
    }

    [TestMethod]
    public void ShouldGetSuperObjectPropertiesOf()
    {
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp1"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp3")), new OWLObjectProperty(new RDFResource("ex:Obp2"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp4")), new OWLObjectProperty(new RDFResource("ex:Obp3")))
            ]
        };

        List<OWLObjectPropertyExpression> superObjectPropertiesOfObp1 = ontology.GetSuperObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp1")));
        Assert.IsEmpty(superObjectPropertiesOfObp1);

        List<OWLObjectPropertyExpression> superObjectPropertiesOfObp2 = ontology.GetSuperObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp2")));
        Assert.HasCount(1, superObjectPropertiesOfObp2);
        Assert.IsTrue(ontology.CheckIsSuperObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp2"))));

        List<OWLObjectPropertyExpression> superObjectPropertiesOfObp3 = ontology.GetSuperObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp3")));
        Assert.HasCount(2, superObjectPropertiesOfObp3);
        Assert.IsTrue(ontology.CheckIsSuperObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp3"))));
        Assert.IsTrue(ontology.CheckIsSuperObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp3"))));

        List<OWLObjectPropertyExpression> superObjectPropertiesOfObp4 = ontology.GetSuperObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp4")));
        Assert.HasCount(3, superObjectPropertiesOfObp4);
        Assert.IsTrue(ontology.CheckIsSuperObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp4"))));
        Assert.IsTrue(ontology.CheckIsSuperObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp4"))));
        Assert.IsTrue(ontology.CheckIsSuperObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp3")), new OWLObjectProperty(new RDFResource("ex:Obp4"))));

        Assert.IsEmpty(ontology.GetSuperObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp5"))));
        Assert.IsEmpty(ontology.GetSuperObjectPropertiesOf(null));
        Assert.IsFalse(ontology.CheckIsSuperObjectPropertyOf(null, new OWLObjectProperty(new RDFResource("ex:Obp2"))));
        Assert.IsFalse(ontology.CheckIsSuperObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp2")), null));
        Assert.IsFalse((null as OWLOntology).CheckIsSuperObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp1"))));
        Assert.IsEmpty((null as OWLOntology).GetSuperObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp1"))));
    }

    [TestMethod]
    public void ShouldGetSuperObjectPropertiesOfIgnoringPropertyChains()
    {
        //A chain axiom sits next to a plain one: only the plain one speaks of the super properties of a single property
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(
                    new OWLObjectPropertyChain([ new OWLObjectProperty(new RDFResource("ex:hasFather")), new OWLObjectProperty(new RDFResource("ex:hasBrother")) ]),
                    new OWLObjectProperty(new RDFResource("ex:hasUncle"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:hasFather")), new OWLObjectProperty(new RDFResource("ex:hasParent")))
            ]
        };

        //The father is a parent, while the chain does not make the father an uncle
        List<OWLObjectPropertyExpression> superObjectPropertiesOfHasFather = ontology.GetSuperObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:hasFather")));
        Assert.HasCount(1, superObjectPropertiesOfHasFather);
        Assert.IsTrue(ontology.CheckIsSuperObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:hasParent")), new OWLObjectProperty(new RDFResource("ex:hasFather"))));
        Assert.IsFalse(ontology.CheckIsSuperObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:hasUncle")), new OWLObjectProperty(new RDFResource("ex:hasFather"))));
    }

    [TestMethod]
    public void ShouldGetSuperAndSubObjectPropertiesOfThroughAxiomsOnInverses()
    {
        //SubObjectPropertyOf(inv(broader) inv(broaderTransitive)) states SubObjectPropertyOf(broader broaderTransitive),
        //while SubObjectPropertyOf(inv(broader) narrows) states SubObjectPropertyOf(broader inv(narrows))
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(
                    new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:broader"))),
                    new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:broaderTransitive")))),
                new OWLSubObjectPropertyOf(
                    new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:broader"))),
                    new OWLObjectProperty(new RDFResource("ex:narrows")))
            ]
        };

        //The named property sees the first axiom as a plain super property and the second as the inverse of one
        List<OWLObjectPropertyExpression> superObjectPropertiesOfBroader = ontology.GetSuperObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:broader")));
        Assert.HasCount(2, superObjectPropertiesOfBroader);
        Assert.IsTrue(superObjectPropertiesOfBroader.Any(opex => opex is OWLObjectProperty { IRI: "ex:broaderTransitive" }));
        Assert.IsTrue(superObjectPropertiesOfBroader.Any(opex => opex is OWLObjectInverseOf { ObjectProperty.IRI: "ex:narrows" }));
        Assert.IsTrue(ontology.CheckIsSuperObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:broaderTransitive")), new OWLObjectProperty(new RDFResource("ex:broader"))));

        //The same axiom read from the other end: broader is a sub property of broaderTransitive
        List<OWLObjectPropertyExpression> subObjectPropertiesOfBroaderTransitive = ontology.GetSubObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:broaderTransitive")));
        Assert.HasCount(1, subObjectPropertiesOfBroaderTransitive);
        Assert.IsTrue(subObjectPropertiesOfBroaderTransitive.Single() is OWLObjectProperty { IRI: "ex:broader" });
    }

    [TestMethod]
    public void ShouldGetSuperObjectPropertiesOfWithEquivalentObjectPropertiesDiscovery()
    {
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp1"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp3")), new OWLObjectProperty(new RDFResource("ex:Obp2"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:Obp4")), new OWLObjectProperty(new RDFResource("ex:Obp3"))),
                new OWLEquivalentObjectProperties([new OWLObjectProperty(new RDFResource("ex:Obp3")), new OWLObjectProperty(new RDFResource("ex:Obp5"))]),
                new OWLEquivalentObjectProperties([new OWLObjectProperty(new RDFResource("ex:Obp4")), new OWLObjectProperty(new RDFResource("ex:Obp6"))])
            ]
        };

        List<OWLObjectPropertyExpression> superObjectPropertiesOfObp1 = ontology.GetSuperObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp1")));
        Assert.IsEmpty(superObjectPropertiesOfObp1);

        List<OWLObjectPropertyExpression> superObjectPropertiesOfObp2 = ontology.GetSuperObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp2")));
        Assert.HasCount(1, superObjectPropertiesOfObp2);

        List<OWLObjectPropertyExpression> superObjectPropertiesOfObp3 = ontology.GetSuperObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp3")));
        Assert.HasCount(2, superObjectPropertiesOfObp3);

        List<OWLObjectPropertyExpression> superObjectPropertiesOfObp4 = ontology.GetSuperObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp4")));
        Assert.HasCount(4, superObjectPropertiesOfObp4);

        List<OWLObjectPropertyExpression> subObjectPropertiesOfObp5 = ontology.GetSubObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp5")));
        Assert.HasCount(2, subObjectPropertiesOfObp5);

        Assert.IsEmpty(ontology.GetSuperObjectPropertiesOf(null));
        Assert.IsEmpty((null as OWLOntology).GetSuperObjectPropertiesOf(new OWLObjectProperty(new RDFResource("ex:Obp1"))));
    }

    [TestMethod]
    public void ShouldGetEquivalentObjectProperties()
    {
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLEquivalentObjectProperties([ new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp3")) ]),
                new OWLEquivalentObjectProperties([ new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp4")) ]),
                new OWLEquivalentObjectProperties([ new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp5")) ])
            ]
        };

        List<OWLObjectPropertyExpression> equivalentObjectPropertiesOfObp1 = ontology.GetEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp1")));
        Assert.HasCount(4, equivalentObjectPropertiesOfObp1);
        Assert.IsTrue(ontology.CheckAreEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp2"))));
        Assert.IsTrue(ontology.CheckAreEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp1"))));
        Assert.IsTrue(ontology.CheckAreEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp4"))));
        Assert.IsTrue(ontology.CheckAreEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp4")), new OWLObjectProperty(new RDFResource("ex:Obp1"))));
        Assert.IsTrue(ontology.CheckAreEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp4"))));
        Assert.IsTrue(ontology.CheckAreEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp4")), new OWLObjectProperty(new RDFResource("ex:Obp2"))));
        Assert.IsTrue(ontology.CheckAreEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp5"))));
        Assert.IsTrue(ontology.CheckAreEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp5")), new OWLObjectProperty(new RDFResource("ex:Obp2"))));
        Assert.IsTrue(ontology.CheckAreEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp4")), new OWLObjectProperty(new RDFResource("ex:Obp5"))));
        Assert.IsTrue(ontology.CheckAreEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp5")), new OWLObjectProperty(new RDFResource("ex:Obp4"))));
        Assert.IsTrue(ontology.CheckAreEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp5"))));
        Assert.IsTrue(ontology.CheckAreEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp5")), new OWLObjectProperty(new RDFResource("ex:Obp1"))));

        List<OWLObjectPropertyExpression> equivalentObjectPropertiesOfObp2 = ontology.GetEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp2")));
        Assert.HasCount(4, equivalentObjectPropertiesOfObp2);

        List<OWLObjectPropertyExpression> equivalentObjectPropertiesOfObp3 = ontology.GetEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp3")));
        Assert.HasCount(4, equivalentObjectPropertiesOfObp3);

        List<OWLObjectPropertyExpression> equivalentObjectPropertiesOfObp4 = ontology.GetEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp4")));
        Assert.HasCount(4, equivalentObjectPropertiesOfObp4);

        Assert.IsEmpty(ontology.GetEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp6"))));
        Assert.IsEmpty(ontology.GetEquivalentObjectProperties(null));
        Assert.IsFalse(ontology.CheckAreEquivalentObjectProperties(null, new OWLObjectProperty(new RDFResource("ex:Obp1"))));
        Assert.IsFalse(ontology.CheckAreEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp1")), null));
        Assert.IsFalse((null as OWLOntology).CheckAreEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp2"))));
        Assert.IsEmpty((null as OWLOntology).GetEquivalentObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp1"))));
    }

    [TestMethod]
    public void ShouldGetDisjointObjectProperties()
    {
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLDisjointObjectProperties([ new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp3")) ]),
                new OWLDisjointObjectProperties([ new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp4")) ]),
                new OWLDisjointObjectProperties([ new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp5")) ])
            ]
        };

        List<OWLObjectPropertyExpression> disjointObjectPropertiesOfObp1 = ontology.GetDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp1")));
        Assert.HasCount(3, disjointObjectPropertiesOfObp1);
        Assert.IsTrue(ontology.CheckAreDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp2"))));
        Assert.IsTrue(ontology.CheckAreDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp1"))));
        Assert.IsTrue(ontology.CheckAreDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp3"))));
        Assert.IsTrue(ontology.CheckAreDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp3")), new OWLObjectProperty(new RDFResource("ex:Obp1"))));
        Assert.IsTrue(ontology.CheckAreDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp3"))));
        Assert.IsTrue(ontology.CheckAreDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp3")), new OWLObjectProperty(new RDFResource("ex:Obp2"))));
        Assert.IsTrue(ontology.CheckAreDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp4"))));
        Assert.IsTrue(ontology.CheckAreDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp4")), new OWLObjectProperty(new RDFResource("ex:Obp1"))));
        Assert.IsTrue(ontology.CheckAreDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp2")), new OWLObjectProperty(new RDFResource("ex:Obp5"))));
        Assert.IsTrue(ontology.CheckAreDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp5")), new OWLObjectProperty(new RDFResource("ex:Obp2"))));

        List<OWLObjectPropertyExpression> disjointObjectPropertiesOfObp2 = ontology.GetDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp2")));
        Assert.HasCount(3, disjointObjectPropertiesOfObp2);

        List<OWLObjectPropertyExpression> disjointObjectPropertiesOfObp3 = ontology.GetDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp3")));
        Assert.HasCount(2, disjointObjectPropertiesOfObp3);

        List<OWLObjectPropertyExpression> disjointOfObp4 = ontology.GetDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp4")));
        Assert.HasCount(1, disjointOfObp4);

        Assert.IsEmpty(ontology.GetDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp6"))));
        Assert.IsEmpty(ontology.GetDisjointObjectProperties(null));
        Assert.IsFalse(ontology.CheckAreDisjointObjectProperties(null, new OWLObjectProperty(new RDFResource("ex:Obp1"))));
        Assert.IsFalse(ontology.CheckAreDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp1")), null));
        Assert.IsFalse((null as OWLOntology).CheckAreDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp2"))));
        Assert.IsEmpty((null as OWLOntology).GetDisjointObjectProperties(new OWLObjectProperty(new RDFResource("ex:Obp1"))));
    }

    [TestMethod]
    public void ShouldCheckHasFunctionalObjectProperty()
    {
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLFunctionalObjectProperty(new OWLObjectProperty(new RDFResource("ex:FuncObp"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:FuncObp")), new OWLObjectProperty(new RDFResource("ex:Obp2"))),
                new OWLDisjointObjectProperties([ new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp4")) ])
            ]
        };

        Assert.IsTrue(ontology.CheckHasFunctionalObjectProperty(new OWLObjectProperty(new RDFResource("ex:FuncObp"))));
        Assert.IsFalse(ontology.CheckHasFunctionalObjectProperty(new OWLObjectProperty(new RDFResource("ex:Obp2"))));
        Assert.IsFalse(ontology.CheckHasFunctionalObjectProperty(null));
        Assert.IsFalse((null as OWLOntology).CheckHasFunctionalObjectProperty(new OWLObjectProperty(new RDFResource("ex:FuncObp"))));
    }

    [TestMethod]
    public void ShouldCheckHasInverseFunctionalObjectProperty()
    {
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLInverseFunctionalObjectProperty(new OWLObjectProperty(new RDFResource("ex:InvFuncObp"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:InvFuncObp")), new OWLObjectProperty(new RDFResource("ex:Obp2"))),
                new OWLDisjointObjectProperties([ new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp4")) ])
            ]
        };

        Assert.IsTrue(ontology.CheckHasInverseFunctionalObjectProperty(new OWLObjectProperty(new RDFResource("ex:InvFuncObp"))));
        Assert.IsFalse(ontology.CheckHasInverseFunctionalObjectProperty(new OWLObjectProperty(new RDFResource("ex:Obp2"))));
        Assert.IsFalse(ontology.CheckHasInverseFunctionalObjectProperty(null));
        Assert.IsFalse((null as OWLOntology).CheckHasInverseFunctionalObjectProperty(new OWLObjectProperty(new RDFResource("ex:InvFuncObp"))));
    }

    [TestMethod]
    public void ShouldCheckHasSymmetricObjectProperty()
    {
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLSymmetricObjectProperty(new OWLObjectProperty(new RDFResource("ex:SymObp"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:SymObp")), new OWLObjectProperty(new RDFResource("ex:Obp2"))),
                new OWLDisjointObjectProperties([ new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp4")) ])
            ]
        };

        Assert.IsTrue(ontology.CheckHasSymmetricObjectProperty(new OWLObjectProperty(new RDFResource("ex:SymObp"))));
        Assert.IsFalse(ontology.CheckHasSymmetricObjectProperty(new OWLObjectProperty(new RDFResource("ex:Obp2"))));
        Assert.IsFalse(ontology.CheckHasSymmetricObjectProperty(null));
        Assert.IsFalse((null as OWLOntology).CheckHasSymmetricObjectProperty(new OWLObjectProperty(new RDFResource("ex:SymObp"))));
    }

    [TestMethod]
    public void ShouldCheckHasAsymmetricObjectProperty()
    {
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLAsymmetricObjectProperty(new OWLObjectProperty(new RDFResource("ex:AsymObp"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:AsymObp")), new OWLObjectProperty(new RDFResource("ex:Obp2"))),
                new OWLDisjointObjectProperties([ new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp4")) ])
            ]
        };

        Assert.IsTrue(ontology.CheckHasAsymmetricObjectProperty(new OWLObjectProperty(new RDFResource("ex:AsymObp"))));
        Assert.IsFalse(ontology.CheckHasAsymmetricObjectProperty(new OWLObjectProperty(new RDFResource("ex:Obp2"))));
        Assert.IsFalse(ontology.CheckHasAsymmetricObjectProperty(null));
        Assert.IsFalse((null as OWLOntology).CheckHasAsymmetricObjectProperty(new OWLObjectProperty(new RDFResource("ex:AsymObp"))));
    }

    [TestMethod]
    public void ShouldCheckHasReflexiveObjectProperty()
    {
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLReflexiveObjectProperty(new OWLObjectProperty(new RDFResource("ex:ReflObp"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:ReflObp")), new OWLObjectProperty(new RDFResource("ex:Obp2"))),
                new OWLDisjointObjectProperties([ new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp4")) ])
            ]
        };

        Assert.IsTrue(ontology.CheckHasReflexiveObjectProperty(new OWLObjectProperty(new RDFResource("ex:ReflObp"))));
        Assert.IsFalse(ontology.CheckHasReflexiveObjectProperty(new OWLObjectProperty(new RDFResource("ex:Obp2"))));
        Assert.IsFalse(ontology.CheckHasReflexiveObjectProperty(null));
        Assert.IsFalse((null as OWLOntology).CheckHasReflexiveObjectProperty(new OWLObjectProperty(new RDFResource("ex:ReflObp"))));
    }

    [TestMethod]
    public void ShouldCheckHasIrreflexiveObjectProperty()
    {
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLIrreflexiveObjectProperty(new OWLObjectProperty(new RDFResource("ex:IrreflObp"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:IrreflObp")), new OWLObjectProperty(new RDFResource("ex:Obp2"))),
                new OWLDisjointObjectProperties([ new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp4")) ])
            ]
        };

        Assert.IsTrue(ontology.CheckHasIrreflexiveObjectProperty(new OWLObjectProperty(new RDFResource("ex:IrreflObp"))));
        Assert.IsFalse(ontology.CheckHasIrreflexiveObjectProperty(new OWLObjectProperty(new RDFResource("ex:Obp2"))));
        Assert.IsFalse(ontology.CheckHasIrreflexiveObjectProperty(null));
        Assert.IsFalse((null as OWLOntology).CheckHasIrreflexiveObjectProperty(new OWLObjectProperty(new RDFResource("ex:IrreflObp"))));
    }

    [TestMethod]
    public void ShouldCheckHasTransitiveObjectProperty()
    {
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLTransitiveObjectProperty(new OWLObjectProperty(new RDFResource("ex:TransObp"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:TransObp")), new OWLObjectProperty(new RDFResource("ex:Obp2"))),
                new OWLDisjointObjectProperties([ new OWLObjectProperty(new RDFResource("ex:Obp1")), new OWLObjectProperty(new RDFResource("ex:Obp4")) ])
            ]
        };

        Assert.IsTrue(ontology.CheckHasTransitiveObjectProperty(new OWLObjectProperty(new RDFResource("ex:TransObp"))));
        Assert.IsFalse(ontology.CheckHasTransitiveObjectProperty(new OWLObjectProperty(new RDFResource("ex:Obp2"))));
        Assert.IsFalse(ontology.CheckHasTransitiveObjectProperty(null));
        Assert.IsFalse((null as OWLOntology).CheckHasTransitiveObjectProperty(new OWLObjectProperty(new RDFResource("ex:TransObp"))));
    }

    [TestMethod]
    public void ShouldCheckIsNonSimpleObjectProperty()
    {
        //Non-simple: transitive, or having a transitive or chain-defined subproperty (OWL2 DL, section 11.1)
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [
                new OWLTransitiveObjectProperty(new OWLObjectProperty(new RDFResource("ex:TransObp"))),
                new OWLTransitiveObjectProperty(new OWLObjectProperty(new RDFResource("ex:SubTransObp"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:SubTransObp")), new OWLObjectProperty(new RDFResource("ex:SuperTransObp"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:SimpleObp")), new OWLObjectProperty(new RDFResource("ex:TransObp"))),
                new OWLSubObjectPropertyOf(
                    new OWLObjectPropertyChain([ new OWLObjectProperty(new RDFResource("ex:hasFather")), new OWLObjectProperty(new RDFResource("ex:hasBrother")) ]),
                    new OWLObjectProperty(new RDFResource("ex:hasUncle"))),
                new OWLSubObjectPropertyOf(new OWLObjectProperty(new RDFResource("ex:hasUncle")), new OWLObjectProperty(new RDFResource("ex:hasRelative")))
            ]
        };

        //Transitive property
        Assert.IsTrue(ontology.CheckIsNonSimpleObjectProperty(new OWLObjectProperty(new RDFResource("ex:TransObp"))));
        //Superproperty of a transitive property
        Assert.IsTrue(ontology.CheckIsNonSimpleObjectProperty(new OWLObjectProperty(new RDFResource("ex:SuperTransObp"))));
        //Subproperty of a transitive property stays simple (e.g. hasMother under hasAncestor)
        Assert.IsFalse(ontology.CheckIsNonSimpleObjectProperty(new OWLObjectProperty(new RDFResource("ex:SimpleObp"))));
        //Superproperty of a chain
        Assert.IsTrue(ontology.CheckIsNonSimpleObjectProperty(new OWLObjectProperty(new RDFResource("ex:hasUncle"))));
        //Indirect superproperty of a chain
        Assert.IsTrue(ontology.CheckIsNonSimpleObjectProperty(new OWLObjectProperty(new RDFResource("ex:hasRelative"))));
        //Property taking part in a chain only as an element stays simple
        Assert.IsFalse(ontology.CheckIsNonSimpleObjectProperty(new OWLObjectProperty(new RDFResource("ex:hasFather"))));
        //Inverse of a transitive property
        Assert.IsTrue(ontology.CheckIsNonSimpleObjectProperty(new OWLObjectInverseOf(new OWLObjectProperty(new RDFResource("ex:TransObp")))));
        //Property without axioms
        Assert.IsFalse(ontology.CheckIsNonSimpleObjectProperty(new OWLObjectProperty(new RDFResource("ex:Unknown"))));
        //Null ontology or property
        Assert.IsFalse(ontology.CheckIsNonSimpleObjectProperty(null));
        Assert.IsFalse((null as OWLOntology).CheckIsNonSimpleObjectProperty(new OWLObjectProperty(new RDFResource("ex:TransObp"))));
    }
    #endregion
}