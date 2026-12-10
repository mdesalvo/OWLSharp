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
using System.Linq;
using System.Threading.Tasks;
using RDFSharp.Model;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLObjectPropertyView helps at focusing on the knowledge about a given object property
    /// </summary>
    public sealed class OWLObjectPropertyView
    {
        #region Properties
        /// <summary>
        /// Represents the object property on which this view focuses
        /// </summary>
        public OWLObjectProperty ObjectProperty { get; }

        /// <summary>
        /// Represents the ontology on which this view operates
        /// </summary>
        public OWLOntology Ontology { get; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a view focusing on the given object property and ontology
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public OWLObjectPropertyView(OWLObjectProperty obp, OWLOntology ont)
        {
            ObjectProperty = obp ?? throw new OWLException($"Cannot create object property view because given '{nameof(obp)}' parameter is null");
            Ontology = ont ?? throw new OWLException($"Cannot create object property view because given '{nameof(ont)}' parameter is null");
        }
        #endregion

        #region Methods
        /// <summary>
        /// Enlists the sub properties of this view's object property
        /// </summary>
        public ValueTask<List<OWLObjectPropertyExpression>> SubObjectPropertiesAsync()
            => new ValueTask<List<OWLObjectPropertyExpression>>(Ontology.GetSubObjectPropertiesOf(ObjectProperty));

        /// <summary>
        /// Enlists the super properties of this view's object property
        /// </summary>
        public ValueTask<List<OWLObjectPropertyExpression>> SuperObjectPropertiesAsync()
            => new ValueTask<List<OWLObjectPropertyExpression>>(Ontology.GetSuperObjectPropertiesOf(ObjectProperty));

        /// <summary>
        /// Enlists the equivalent properties of this view's object property
        /// </summary>
        public ValueTask<List<OWLObjectPropertyExpression>> EquivalentObjectPropertiesAsync()
            => new ValueTask<List<OWLObjectPropertyExpression>>(Ontology.GetEquivalentObjectProperties(ObjectProperty));

        /// <summary>
        /// Enlists the disjoint properties of this view's object property
        /// </summary>
        public ValueTask<List<OWLObjectPropertyExpression>> DisjointObjectPropertiesAsync()
            => new ValueTask<List<OWLObjectPropertyExpression>>(Ontology.GetDisjointObjectProperties(ObjectProperty));

        /// <summary>
        /// Enlists the inverse properties of this view's object property
        /// </summary>
        public ValueTask<List<OWLObjectPropertyExpression>> InverseObjectPropertiesAsync()
        {
            //The property may stand on either side of an InverseObjectProperties axiom: the other side is its inverse
            List<OWLInverseObjectProperties> inverseObjProps = Ontology.GetObjectPropertyAxiomsOfType<OWLInverseObjectProperties>();
            return new ValueTask<List<OWLObjectPropertyExpression>>(
                inverseObjProps.Where(ax => ax.LeftObjectPropertyExpression.GetIRI().Equals(ObjectProperty.GetIRI()))
                               .Select(ax => ax.RightObjectPropertyExpression)
                               .Union(inverseObjProps.Where(ax => ax.RightObjectPropertyExpression.GetIRI().Equals(ObjectProperty.GetIRI()))
                                                     .Select(ax => ax.LeftObjectPropertyExpression))
                               .ToList());
        }

        /// <summary>
        /// Enlists the domains of this view's object property
        /// </summary>
        public ValueTask<List<OWLClassExpression>> DomainsAsync()
            => new ValueTask<List<OWLClassExpression>>(Ontology.GetObjectPropertyAxiomsOfType<OWLObjectPropertyDomain>()
                                                               .Where(ax => ax.ObjectPropertyExpression.GetIRI().Equals(ObjectProperty.GetIRI()))
                                                               .Select(ax => ax.ClassExpression)
                                                               .ToList());

        /// <summary>
        /// Enlists the ranges of this view's object property
        /// </summary>
        public ValueTask<List<OWLClassExpression>> RangesAsync()
            => new ValueTask<List<OWLClassExpression>>(Ontology.GetObjectPropertyAxiomsOfType<OWLObjectPropertyRange>()
                                                               .Where(ax => ax.ObjectPropertyExpression.GetIRI().Equals(ObjectProperty.GetIRI()))
                                                               .Select(ax => ax.ClassExpression)
                                                               .ToList());

        /// <summary>
        /// Enlists the object assertions using this view's object property
        /// </summary>
        public ValueTask<List<OWLObjectPropertyAssertion>> ObjectAssertionsAsync()
            => new ValueTask<List<OWLObjectPropertyAssertion>>(OWLAssertionAxiomHelper.SelectObjectAssertionsByOPEX(
                                                                 Ontology.GetAssertionAxiomsOfType<OWLObjectPropertyAssertion>(), ObjectProperty));

        /// <summary>
        /// Enlists the negative object assertions using this view's object property
        /// </summary>
        public ValueTask<List<OWLNegativeObjectPropertyAssertion>> NegativeObjectAssertionsAsync()
            => new ValueTask<List<OWLNegativeObjectPropertyAssertion>>(OWLAssertionAxiomHelper.SelectNegativeObjectAssertionsByOPEX(
                                                                         Ontology.GetAssertionAxiomsOfType<OWLNegativeObjectPropertyAssertion>(), ObjectProperty));

        /// <summary>
        /// Enlists the object annotations of this view's object property
        /// </summary>
        public ValueTask<List<OWLAnnotationAssertion>> ObjectAnnotationsAsync()
            => new ValueTask<List<OWLAnnotationAssertion>>(Ontology.GetAnnotationAxiomsOfType<OWLAnnotationAssertion>()
                                                                   .Where(ann => string.Equals(ann.SubjectIRI, ObjectProperty.GetIRI().ToString(), StringComparison.Ordinal)
                                                                                   && ann.ValueLiteral == null
                                                                                   && !string.IsNullOrEmpty(ann.ValueIRI))
                                                                   .ToList());

        /// <summary>
        /// Enlists the data annotations of this view's object property
        /// </summary>
        public ValueTask<List<OWLAnnotationAssertion>> DataAnnotationsAsync()
            => new ValueTask<List<OWLAnnotationAssertion>>(Ontology.GetAnnotationAxiomsOfType<OWLAnnotationAssertion>()
                                                                   .Where(ann => string.Equals(ann.SubjectIRI, ObjectProperty.GetIRI().ToString(), StringComparison.Ordinal)
                                                                                   && ann.ValueLiteral != null
                                                                                   && string.IsNullOrEmpty(ann.ValueIRI))
                                                                   .ToList());

        /// <summary>
        /// Answers if this view's object property is annotated as a deprecated property
        /// </summary>
        public ValueTask<bool> IsDeprecatedAsync()
            => new ValueTask<bool>(Ontology.GetAnnotationAxiomsOfType<OWLAnnotationAssertion>()
                                           .Any(ann => string.Equals(ann.SubjectIRI, ObjectProperty.GetIRI().ToString(), StringComparison.Ordinal)
                                                         && ann.AnnotationProperty.GetIRI().Equals(RDFVocabulary.OWL.DEPRECATED)
                                                         && ann.ValueLiteral != null
                                                         && ann.ValueLiteral.GetLiteral().Equals(RDFTypedLiteral.True)));

        /// <summary>
        /// Answers if this view's object property is a functional property
        /// </summary>
        public ValueTask<bool> IsFunctionalAsync()
            => new ValueTask<bool>(Ontology.CheckHasFunctionalObjectProperty(ObjectProperty));

        /// <summary>
        /// Answers if this view's object property is an inverse functional property
        /// </summary>
        public ValueTask<bool> IsInverseFunctionalAsync()
            => new ValueTask<bool>(Ontology.CheckHasInverseFunctionalObjectProperty(ObjectProperty));

        /// <summary>
        /// Answers if this view's object property is a symmetric property
        /// </summary>
        public ValueTask<bool> IsSymmetricAsync()
            => new ValueTask<bool>(Ontology.CheckHasSymmetricObjectProperty(ObjectProperty));

        /// <summary>
        /// Answers if this view's object property is an asymmetric property
        /// </summary>
        public ValueTask<bool> IsAsymmetricAsync()
            => new ValueTask<bool>(Ontology.CheckHasAsymmetricObjectProperty(ObjectProperty));

        /// <summary>
        /// Answers if this view's object property is a reflexive property
        /// </summary>
        public ValueTask<bool> IsReflexiveAsync()
            => new ValueTask<bool>(Ontology.CheckHasReflexiveObjectProperty(ObjectProperty));

        /// <summary>
        /// Answers if this view's object property is an irreflexive property
        /// </summary>
        public ValueTask<bool> IsIrreflexiveAsync()
            => new ValueTask<bool>(Ontology.CheckHasIrreflexiveObjectProperty(ObjectProperty));

        /// <summary>
        /// Answers if this view's object property is a transitive property
        /// </summary>
        public ValueTask<bool> IsTransitiveAsync()
            => new ValueTask<bool>(Ontology.CheckHasTransitiveObjectProperty(ObjectProperty));
             #endregion
         }
     }