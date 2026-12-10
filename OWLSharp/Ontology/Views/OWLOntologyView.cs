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

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLOntologyView helps at focusing on the knowledge about a given ontology
    /// </summary>
    public sealed class OWLOntologyView
    {
        #region Properties
        /// <summary>
        /// Represents the ontology on which this view operates
        /// </summary>
        public OWLOntology Ontology { get; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a view focusing on the given ontology
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLOntologyView(OWLOntology ont)
            => Ontology = ont ?? throw new OWLException($"Cannot create ontology view because given '{nameof(ont)}' parameter is null");
        #endregion

        #region Methods (Ontology)
        /// <summary>
        /// Counts the annotations of this view's ontology
        /// </summary>
        public ValueTask<int> AnnotationsCountAsync()
            => new ValueTask<int>(Ontology.Annotations.Count);

        /// <summary>
        /// Counts the import directives of this view's ontology
        /// </summary>
        public ValueTask<int> ImportsCountAsync()
            => new ValueTask<int>(Ontology.Imports.Count);

        /// <summary>
        /// Counts the prefix directives of this view's ontology
        /// </summary>
        public ValueTask<int> PrefixesCountAsync()
            => new ValueTask<int>(Ontology.Prefixes.Count);
           #endregion

        #region Methods (Entities)
        /// <summary>
        /// Counts the declared classes of this view's ontology
        /// </summary>
        public ValueTask<int> ClassCountAsync()
            => new ValueTask<int>(Ontology.GetDeclarationAxiomsOfType<OWLClass>().Count);

        /// <summary>
        /// Counts the declared annotation properties of this view's ontology
        /// </summary>
        public ValueTask<int> AnnotationPropertyCountAsync()
            => new ValueTask<int>(Ontology.GetDeclarationAxiomsOfType<OWLAnnotationProperty>().Count);

        /// <summary>
        /// Counts the declared data properties of this view's ontology
        /// </summary>
        public ValueTask<int> DataPropertyCountAsync()
            => new ValueTask<int>(Ontology.GetDeclarationAxiomsOfType<OWLDataProperty>().Count);

        /// <summary>
        /// Counts the declared object properties of this view's ontology
        /// </summary>
        public ValueTask<int> ObjectPropertyCountAsync()
            => new ValueTask<int>(Ontology.GetDeclarationAxiomsOfType<OWLObjectProperty>().Count);

        /// <summary>
        /// Counts the declared datatypes of this view's ontology
        /// </summary>
        public ValueTask<int> DatatypeCountAsync()
            => new ValueTask<int>(Ontology.GetDeclarationAxiomsOfType<OWLDatatype>().Count);

        /// <summary>
        /// Counts the declared named individuals of this view's ontology
        /// </summary>
        public ValueTask<int> NamedIndividualCountAsync()
            => new ValueTask<int>(Ontology.GetDeclarationAxiomsOfType<OWLNamedIndividual>().Count);
           #endregion

        #region Methods (Axioms)
        /// <summary>
        /// Counts the OWLAnnotationAssertion axioms of this view's ontology
        /// </summary>
        public ValueTask<int> AnnotationAssertionCountAsync()
            => new ValueTask<int>(Ontology.GetAnnotationAxiomsOfType<OWLAnnotationAssertion>().Count);

        /// <summary>
        /// Counts the OWLAnnotationPropertyDomain axioms of this view's ontology
        /// </summary>
        public ValueTask<int> AnnotationPropertyDomainCountAsync()
            => new ValueTask<int>(Ontology.GetAnnotationAxiomsOfType<OWLAnnotationPropertyDomain>().Count);

        /// <summary>
        /// Counts the OWLAnnotationPropertyRange axioms of this view's ontology
        /// </summary>
        public ValueTask<int> AnnotationPropertyRangeCountAsync()
            => new ValueTask<int>(Ontology.GetAnnotationAxiomsOfType<OWLAnnotationPropertyRange>().Count);

        /// <summary>
        /// Counts the OWLSubAnnotationPropertyOf axioms of this view's ontology
        /// </summary>
        public ValueTask<int> SubAnnotationPropertyOfCountAsync()
            => new ValueTask<int>(Ontology.GetAnnotationAxiomsOfType<OWLSubAnnotationPropertyOf>().Count);

        /// <summary>
        /// Counts the OWLClassAssertion axioms of this view's ontology
        /// </summary>
        public ValueTask<int> ClassAssertionCountAsync()
            => new ValueTask<int>(Ontology.GetAssertionAxiomsOfType<OWLClassAssertion>().Count);

        /// <summary>
        /// Counts the OWLDataPropertyAssertion axioms of this view's ontology
        /// </summary>
        public ValueTask<int> DataPropertyAssertionCountAsync()
            => new ValueTask<int>(Ontology.GetAssertionAxiomsOfType<OWLDataPropertyAssertion>().Count);

        /// <summary>
        /// Counts the OWLDifferentIndividuals axioms of this view's ontology
        /// </summary>
        public ValueTask<int> DifferentIndividualsCountAsync()
            => new ValueTask<int>(Ontology.GetAssertionAxiomsOfType<OWLDifferentIndividuals>().Count);

        /// <summary>
        /// Counts the OWLNegativeDataPropertyAssertion axioms of this view's ontology
        /// </summary>
        public ValueTask<int> NegativeDataPropertyAssertionCountAsync()
            => new ValueTask<int>(Ontology.GetAssertionAxiomsOfType<OWLNegativeDataPropertyAssertion>().Count);

        /// <summary>
        /// Counts the OWLNegativeObjectPropertyAssertion axioms of this view's ontology
        /// </summary>
        public ValueTask<int> NegativeObjectPropertyAssertionCountAsync()
            => new ValueTask<int>(Ontology.GetAssertionAxiomsOfType<OWLNegativeObjectPropertyAssertion>().Count);

        /// <summary>
        /// Counts the OWLObjectPropertyAssertion axioms of this view's ontology
        /// </summary>
        public ValueTask<int> ObjectPropertyAssertionCountAsync()
            => new ValueTask<int>(Ontology.GetAssertionAxiomsOfType<OWLObjectPropertyAssertion>().Count);

        /// <summary>
        /// Counts the OWLSameIndividual axioms of this view's ontology
        /// </summary>
        public ValueTask<int> SameIndividualCountAsync()
            => new ValueTask<int>(Ontology.GetAssertionAxiomsOfType<OWLSameIndividual>().Count);

        /// <summary>
        /// Counts the OWLDisjointClasses axioms of this view's ontology
        /// </summary>
        public ValueTask<int> DisjointClassesCountAsync()
            => new ValueTask<int>(Ontology.GetClassAxiomsOfType<OWLDisjointClasses>().Count);

        /// <summary>
        /// Counts the OWLDisjointUnion axioms of this view's ontology
        /// </summary>
        public ValueTask<int> DisjointUnionCountAsync()
            => new ValueTask<int>(Ontology.GetClassAxiomsOfType<OWLDisjointUnion>().Count);

        /// <summary>
        /// Counts the OWLEquivalentClasses axioms of this view's ontology
        /// </summary>
        public ValueTask<int> EquivalentClassesCountAsync()
            => new ValueTask<int>(Ontology.GetClassAxiomsOfType<OWLEquivalentClasses>().Count);

        /// <summary>
        /// Counts the OWLSubClassOf axioms of this view's ontology
        /// </summary>
        public ValueTask<int> SubClassOfCountAsync()
            => new ValueTask<int>(Ontology.GetClassAxiomsOfType<OWLSubClassOf>().Count);

        /// <summary>
        /// Counts the OWLDataPropertyDomain axioms of this view's ontology
        /// </summary>
        public ValueTask<int> DataPropertyDomainCountAsync()
            => new ValueTask<int>(Ontology.GetDataPropertyAxiomsOfType<OWLDataPropertyDomain>().Count);

        /// <summary>
        /// Counts the OWLDataPropertyRange axioms of this view's ontology
        /// </summary>
        public ValueTask<int> DataPropertyRangeCountAsync()
            => new ValueTask<int>(Ontology.GetDataPropertyAxiomsOfType<OWLDataPropertyRange>().Count);

        /// <summary>
        /// Counts the OWLDisjointDataProperties axioms of this view's ontology
        /// </summary>
        public ValueTask<int> DisjointDataPropertiesCountAsync()
            => new ValueTask<int>(Ontology.GetDataPropertyAxiomsOfType<OWLDisjointDataProperties>().Count);

        /// <summary>
        /// Counts the OWLEquivalentDataProperties axioms of this view's ontology
        /// </summary>
        public ValueTask<int> EquivalentDataPropertiesCountAsync()
            => new ValueTask<int>(Ontology.GetDataPropertyAxiomsOfType<OWLEquivalentDataProperties>().Count);

        /// <summary>
        /// Counts the OWLFunctionalDataProperty axioms of this view's ontology
        /// </summary>
        public ValueTask<int> FunctionalDataPropertyCountAsync()
            => new ValueTask<int>(Ontology.GetDataPropertyAxiomsOfType<OWLFunctionalDataProperty>().Count);

        /// <summary>
        /// Counts the OWLSubDataPropertyOf axioms of this view's ontology
        /// </summary>
        public ValueTask<int> SubDataPropertyOfCountAsync()
            => new ValueTask<int>(Ontology.GetDataPropertyAxiomsOfType<OWLSubDataPropertyOf>().Count);

        /// <summary>
        /// Counts the OWLDatatypeDefinition axioms of this view's ontology
        /// </summary>
        public ValueTask<int> DatatypeDefinitionCountAsync()
            => new ValueTask<int>(Ontology.DatatypeDefinitionAxioms.Count);

        /// <summary>
        /// Counts the OWLDeclaration axioms of this view's ontology
        /// </summary>
        public ValueTask<int> DeclarationCountAsync()
            => new ValueTask<int>(Ontology.DeclarationAxioms.Count);

        /// <summary>
        /// Counts the OWLHasKey axioms of this view's ontology
        /// </summary>
        public ValueTask<int> KeyCountAsync()
            => new ValueTask<int>(Ontology.KeyAxioms.Count);

        /// <summary>
        /// Counts the OWLAsymmetricObjectProperty axioms of this view's ontology
        /// </summary>
        public ValueTask<int> AsymmetricObjectPropertyCountAsync()
            => new ValueTask<int>(Ontology.GetObjectPropertyAxiomsOfType<OWLAsymmetricObjectProperty>().Count);

        /// <summary>
        /// Counts the OWLDisjointObjectProperties axioms of this view's ontology
        /// </summary>
        public ValueTask<int> DisjointObjectPropertiesCountAsync()
            => new ValueTask<int>(Ontology.GetObjectPropertyAxiomsOfType<OWLDisjointObjectProperties>().Count);

        /// <summary>
        /// Counts the OWLEquivalentObjectProperties axioms of this view's ontology
        /// </summary>
        public ValueTask<int> EquivalentObjectPropertiesCountAsync()
            => new ValueTask<int>(Ontology.GetObjectPropertyAxiomsOfType<OWLEquivalentObjectProperties>().Count);

        /// <summary>
        /// Counts the OWLFunctionalObjectProperty axioms of this view's ontology
        /// </summary>
        public ValueTask<int> FunctionalObjectPropertyCountAsync()
            => new ValueTask<int>(Ontology.GetObjectPropertyAxiomsOfType<OWLFunctionalObjectProperty>().Count);

        /// <summary>
        /// Counts the OWLInverseFunctionalObjectProperty axioms of this view's ontology
        /// </summary>
        public ValueTask<int> InverseFunctionalObjectPropertyCountAsync()
            => new ValueTask<int>(Ontology.GetObjectPropertyAxiomsOfType<OWLInverseFunctionalObjectProperty>().Count);

        /// <summary>
        /// Counts the OWLInverseObjectProperties axioms of this view's ontology
        /// </summary>
        public ValueTask<int> InverseObjectPropertiesCountAsync()
            => new ValueTask<int>(Ontology.GetObjectPropertyAxiomsOfType<OWLInverseObjectProperties>().Count);

        /// <summary>
        /// Counts the OWLIrreflexiveObjectProperty axioms of this view's ontology
        /// </summary>
        public ValueTask<int> IrreflexiveObjectPropertyCountAsync()
            => new ValueTask<int>(Ontology.GetObjectPropertyAxiomsOfType<OWLIrreflexiveObjectProperty>().Count);

        /// <summary>
        /// Counts the OWLObjectPropertyDomain axioms of this view's ontology
        /// </summary>
        public ValueTask<int> ObjectPropertyDomainCountAsync()
            => new ValueTask<int>(Ontology.GetObjectPropertyAxiomsOfType<OWLObjectPropertyDomain>().Count);

        /// <summary>
        /// Counts the OWLObjectPropertyRange axioms of this view's ontology
        /// </summary>
        public ValueTask<int> ObjectPropertyRangeCountAsync()
            => new ValueTask<int>(Ontology.GetObjectPropertyAxiomsOfType<OWLObjectPropertyRange>().Count);

        /// <summary>
        /// Counts the OWLReflexiveObjectProperty axioms of this view's ontology
        /// </summary>
        public ValueTask<int> ReflexiveObjectPropertyCountAsync()
            => new ValueTask<int>(Ontology.GetObjectPropertyAxiomsOfType<OWLReflexiveObjectProperty>().Count);

        /// <summary>
        /// Counts the OWLSubObjectPropertyOf axioms of this view's ontology
        /// </summary>
        public ValueTask<int> SubObjectPropertyOfCountAsync()
            => new ValueTask<int>(Ontology.GetObjectPropertyAxiomsOfType<OWLSubObjectPropertyOf>().Count);

        /// <summary>
        /// Counts the OWLSymmetricObjectProperty axioms of this view's ontology
        /// </summary>
        public ValueTask<int> SymmetricObjectPropertyCountAsync()
            => new ValueTask<int>(Ontology.GetObjectPropertyAxiomsOfType<OWLSymmetricObjectProperty>().Count);

        /// <summary>
        /// Counts the OWLTransitiveObjectProperty axioms of this view's ontology
        /// </summary>
        public ValueTask<int> TransitiveObjectPropertyCountAsync()
            => new ValueTask<int>(Ontology.GetObjectPropertyAxiomsOfType<OWLTransitiveObjectProperty>().Count);
           #endregion
       }
   }