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

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using RDFSharp.Model;

namespace OWLSharp.Test.Ontology;

[TestClass]
public class OWLDeclarationHelperTest
{
    #region Tests
    [TestMethod]
    public void ShouldGetDeclarationAxioms()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.AGENT)),
                new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.PERSON)),
                new OWLDeclaration(new OWLClass(RDFVocabulary.FOAF.ORGANIZATION)),
                new OWLDeclaration(new OWLDatatype(RDFVocabulary.XSD.INTEGER)),
                new OWLDeclaration(new OWLDatatype(RDFVocabulary.XSD.STRING)),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS)),
                new OWLDeclaration(new OWLDataProperty(RDFVocabulary.FOAF.AGE)),
                new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.DC.CREATOR)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Mark")))
            ]
        };

        List<OWLDeclaration> classDeclarations = ontology.GetDeclarationAxiomsOfType<OWLClass>();
        Assert.HasCount(3, classDeclarations);
        List<OWLClass> declaredClasses = ontology.GetDeclaredEntitiesOfType<OWLClass>();
        Assert.HasCount(3, declaredClasses);
        Assert.IsTrue(ontology.CheckHasEntity(new OWLClass(RDFVocabulary.FOAF.AGENT)));
        Assert.IsFalse(ontology.CheckHasEntity(new OWLClass(RDFVocabulary.FOAF.DOCUMENT)));
        Assert.IsFalse(ontology.CheckHasEntity<OWLClass>(null));
        Assert.IsFalse((null as OWLOntology).CheckHasEntity(new OWLClass(RDFVocabulary.FOAF.AGENT)));

        List<OWLDeclaration> datatypeDeclarations = ontology.GetDeclarationAxiomsOfType<OWLDatatype>();
        Assert.HasCount(2, datatypeDeclarations);
        List<OWLDatatype> declaredDatatypes = ontology.GetDeclaredEntitiesOfType<OWLDatatype>();
        Assert.HasCount(2, declaredDatatypes);

        List<OWLDeclaration> objectPropertyDeclarations = ontology.GetDeclarationAxiomsOfType<OWLObjectProperty>();
        Assert.HasCount(1, objectPropertyDeclarations);
        List<OWLObjectProperty> declaredObjectProperties = ontology.GetDeclaredEntitiesOfType<OWLObjectProperty>();
        Assert.HasCount(1, declaredObjectProperties);

        List<OWLDeclaration> dataPropertyDeclarations = ontology.GetDeclarationAxiomsOfType<OWLDataProperty>();
        Assert.HasCount(1, dataPropertyDeclarations);
        List<OWLDataProperty> declaredDataProperties = ontology.GetDeclaredEntitiesOfType<OWLDataProperty>();
        Assert.HasCount(1, declaredDataProperties);

        List<OWLDeclaration> annotationPropertyDeclarations = ontology.GetDeclarationAxiomsOfType<OWLAnnotationProperty>();
        Assert.HasCount(1, annotationPropertyDeclarations);
        List<OWLAnnotationProperty> declaredAnnotationProperties = ontology.GetDeclaredEntitiesOfType<OWLAnnotationProperty>();
        Assert.HasCount(1, declaredAnnotationProperties);

        List<OWLDeclaration> individualDeclarations = ontology.GetDeclarationAxiomsOfType<OWLNamedIndividual>();
        Assert.HasCount(1, individualDeclarations);
        List<OWLNamedIndividual> declaredIndividuals = ontology.GetDeclaredEntitiesOfType<OWLNamedIndividual>();
        Assert.HasCount(1, declaredIndividuals);

        Assert.IsEmpty((null as OWLOntology).GetDeclarationAxiomsOfType<OWLClass>());
        Assert.IsEmpty((null as OWLOntology).GetDeclaredEntitiesOfType<OWLClass>());
    }

    [TestMethod]
    public async Task ShouldDeclareEntitiesAsync()
    {
        OWLOntology ontology = new OWLOntology(new Uri("ex:ont"));
        ontology.DeclareEntity(new OWLClass(RDFVocabulary.FOAF.PERSON));
        ontology.DeclareEntity(new OWLClass(RDFVocabulary.FOAF.PERSON)); //kept as a copy until the ontology is next used
        ontology.DeclareEntity(new OWLDatatype(RDFVocabulary.FOAF.IMG));
        ontology.DeclareEntity(new OWLObjectProperty(RDFVocabulary.FOAF.KNOWS));
        ontology.DeclareEntity(new OWLDataProperty(RDFVocabulary.FOAF.AGE));
        ontology.DeclareEntity(new OWLAnnotationProperty(RDFVocabulary.FOAF.MAKER));
        ontology.DeclareEntity(new OWLNamedIndividual(RDFVocabulary.FOAF.SHA1));
        (null as OWLOntology).DeclareEntity(new OWLClass(RDFVocabulary.FOAF.AGENT)); //will be discarded, since null ontology

        Assert.HasCount(2, ontology.GetDeclarationAxiomsOfType<OWLClass>());
        await ontology.DeduplicateAsync();
        Assert.HasCount(1, ontology.GetDeclarationAxiomsOfType<OWLClass>());
        Assert.HasCount(1, ontology.GetDeclarationAxiomsOfType<OWLDatatype>());
        Assert.HasCount(1, ontology.GetDeclarationAxiomsOfType<OWLObjectProperty>());
        Assert.HasCount(1, ontology.GetDeclarationAxiomsOfType<OWLDataProperty>());
        Assert.HasCount(1, ontology.GetDeclarationAxiomsOfType<OWLAnnotationProperty>());
        Assert.HasCount(1, ontology.GetDeclarationAxiomsOfType<OWLNamedIndividual>());
        Assert.ThrowsExactly<OWLException>(() => new OWLOntology().DeclareEntity<OWLClass>(null));
    }
    #endregion
}