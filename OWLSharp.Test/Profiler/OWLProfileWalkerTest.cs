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
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Ontology;
using OWLSharp.Profiler;
using RDFSharp.Model;

namespace OWLSharp.Test.Profiler;

[TestClass]
public class OWLProfileWalkerTest
{
    #region Tests
    [TestMethod]
    public void ShouldInvertSubClassPositionToSuperClass()
        => Assert.AreEqual(OWLEnums.OWLClassExpressionPosition.SuperClass, OWLProfileWalker.InvertPosition(OWLEnums.OWLClassExpressionPosition.SubClass));

    [TestMethod]
    public void ShouldInvertSuperClassPositionToSubClass()
        => Assert.AreEqual(OWLEnums.OWLClassExpressionPosition.SubClass, OWLProfileWalker.InvertPosition(OWLEnums.OWLClassExpressionPosition.SuperClass));

    //Corner case that motivated the whole InvertPosition design: RL's equivClassExpression grammar (unlike
    //subClassExpression/superClassExpression) never admits ObjectComplementOf, so it must be a fixed point
    //of the inversion, not cycle back to Sub or Super.
    [TestMethod]
    public void ShouldNotInvertEquivalentClassPosition()
        => Assert.AreEqual(OWLEnums.OWLClassExpressionPosition.EquivalentClass, OWLProfileWalker.InvertPosition(OWLEnums.OWLClassExpressionPosition.EquivalentClass));

    //Applying the inversion twice must be the identity, since Sub and Super are the two poles of a single flip:
    //this catches any future refactor that accidentally turns InvertPosition into a 3-way rotation instead of a 2-way swap.
    [TestMethod]
    public void ShouldBeInvolutoryOnSubClassPosition()
        => Assert.AreEqual(
            OWLEnums.OWLClassExpressionPosition.SubClass,
            OWLProfileWalker.InvertPosition(OWLProfileWalker.InvertPosition(OWLEnums.OWLClassExpressionPosition.SubClass)));


    //Small but realistic "university" TBox, built so that every branch of WalkClassAxioms is exercised at once:
    //  - SubClassOf with two plain atomic classes on both sides (Professor/Person, Student/Person)
    //  - SubClassOf with a composite class expression on the SuperClass side (Professor sub ∃teaches.Course),
    //    the exact shape a real profile predicate will later have to recurse into
    //  - EquivalentClasses mixing an atomic class and a composite one (Person ≡ Professor ∪ Student)
    //  - DisjointClasses with three members (Professor, Student, Course), to check the walker does not
    //    stop at a pairwise reading of disjointness
    private static OWLOntology BuildUniversityOntology(
        out OWLClass person, out OWLClass professor, out OWLClass student, out OWLClass course,
        out OWLSubClassOf professorSubPerson, out OWLSubClassOf studentSubPerson, out OWLSubClassOf professorTeachesCourse,
        out OWLEquivalentClasses personEquivUnion, out OWLDisjointClasses disjointTriple,
        out OWLObjectSomeValuesFrom teachesCourseRestriction, out OWLObjectUnionOf professorOrStudentUnion)
    {
        person = new OWLClass(new RDFResource("http://university.org/Person"));
        professor = new OWLClass(new RDFResource("http://university.org/Professor"));
        student = new OWLClass(new RDFResource("http://university.org/Student"));
        course = new OWLClass(new RDFResource("http://university.org/Course"));
        OWLObjectProperty teaches = new OWLObjectProperty(new RDFResource("http://university.org/teaches"));

        professorSubPerson = new OWLSubClassOf(professor, person);
        studentSubPerson = new OWLSubClassOf(student, person);

        teachesCourseRestriction = new OWLObjectSomeValuesFrom(teaches, course);
        professorTeachesCourse = new OWLSubClassOf(professor, teachesCourseRestriction);

        professorOrStudentUnion = new OWLObjectUnionOf([professor, student]);
        personEquivUnion = new OWLEquivalentClasses([person, professorOrStudentUnion]);

        disjointTriple = new OWLDisjointClasses([professor, student, course]);

        return new OWLOntology
        {
            ClassAxioms = [professorSubPerson, studentSubPerson, professorTeachesCourse, personEquivUnion, disjointTriple]
        };
    }

    [TestMethod]
    public void ShouldWalkAllClassExpressionSlotsOfRealisticOntology()
    {
        OWLOntology ontology = BuildUniversityOntology(
            out _, out OWLClass professor, out OWLClass student, out _,
            out OWLSubClassOf professorSubPerson, out OWLSubClassOf studentSubPerson, out OWLSubClassOf professorTeachesCourse,
            out OWLEquivalentClasses personEquivUnion, out OWLDisjointClasses disjointTriple,
            out OWLObjectSomeValuesFrom teachesCourseRestriction, out OWLObjectUnionOf professorOrStudentUnion);

        List<(OWLClassAxiom Axiom, OWLClassExpression ClassExpression, OWLEnums.OWLClassExpressionPosition Position)> slots =
            OWLProfileWalker.WalkClassAxioms(ontology).ToList();

        //3 SubClassOf axioms * 2 slots + 1 EquivalentClasses * 2 members + 1 DisjointClasses * 3 members = 11
        Assert.HasCount(11, slots);

        //Every SubClassOf axiom must contribute exactly one SubClass-tagged and one SuperClass-tagged slot,
        //referencing back to the very same axiom instance (not a copy), so a later profile predicate can
        //attach a violation to the correct axiom.
        foreach (OWLSubClassOf subClassOf in new[] { professorSubPerson, studentSubPerson, professorTeachesCourse })
        {
            Assert.IsTrue(slots.Any(s => ReferenceEquals(s.Axiom, subClassOf) && ReferenceEquals(s.ClassExpression, subClassOf.SubClassExpression)
                                          && s.Position == OWLEnums.OWLClassExpressionPosition.SubClass));
            Assert.IsTrue(slots.Any(s => ReferenceEquals(s.Axiom, subClassOf) && ReferenceEquals(s.ClassExpression, subClassOf.SuperClassExpression)
                                          && s.Position == OWLEnums.OWLClassExpressionPosition.SuperClass));
        }

        //The composite filler of the existential restriction (∃teaches.Course) must surface tagged SuperClass,
        //exactly like a plain atomic class would: the walker must not special-case composite expressions,
        //recursion into them is entirely the profile predicate's job, not the walker's.
        Assert.IsTrue(slots.Any(s => ReferenceEquals(s.ClassExpression, teachesCourseRestriction) && s.Position == OWLEnums.OWLClassExpressionPosition.SuperClass));

        //EquivalentClasses members use the dedicated EquivalentClass position, never SubClass/SuperClass,
        //for both the atomic member (Person) and the composite one (Professor ∪ Student).
        Assert.IsTrue(slots.Any(s => ReferenceEquals(s.Axiom, personEquivUnion) && s.ClassExpression.GetIRI().Equals(new RDFResource("http://university.org/Person"))
                                      && s.Position == OWLEnums.OWLClassExpressionPosition.EquivalentClass));
        Assert.IsTrue(slots.Any(s => ReferenceEquals(s.Axiom, personEquivUnion) && ReferenceEquals(s.ClassExpression, professorOrStudentUnion)
                                      && s.Position == OWLEnums.OWLClassExpressionPosition.EquivalentClass));

        //All three DisjointClasses members are tagged SubClass (there is no dedicated "disjoint" position
        //in the spec grammar) and none of them leaks into SuperClass or EquivalentClass.
        List<(OWLClassAxiom Axiom, OWLClassExpression ClassExpression, OWLEnums.OWLClassExpressionPosition Position)> disjointSlots =
            slots.Where(s => ReferenceEquals(s.Axiom, disjointTriple)).ToList();
        Assert.HasCount(3, disjointSlots);
        Assert.IsTrue(disjointSlots.TrueForAll(s => s.Position == OWLEnums.OWLClassExpressionPosition.SubClass));
        Assert.IsTrue(disjointSlots.Any(s => ReferenceEquals(s.ClassExpression, professor)));
        Assert.IsTrue(disjointSlots.Any(s => ReferenceEquals(s.ClassExpression, student)));
    }

    [TestMethod]
    public void ShouldReturnNoSlotsOnOntologyWithoutClassAxioms()
    {
        OWLOntology ontology = new OWLOntology();

        List<(OWLClassAxiom Axiom, OWLClassExpression ClassExpression, OWLEnums.OWLClassExpressionPosition Position)> slots =
            OWLProfileWalker.WalkClassAxioms(ontology).ToList();

        Assert.IsEmpty(slots);
    }

    //Corner case: an ontology whose ClassAxioms list mixes an unrelated axiom kind (DisjointUnion, which is
    //excluded from every OWL2 profile's grammar and is therefore NOT walked here at all - it is an
    //axiom-type-level exclusion, to be enforced by each profile's own axiom-type check, not by this walker).
    [TestMethod]
    public void ShouldIgnoreClassAxiomTypesOutsideItsScope()
    {
        OWLClass vehicle = new OWLClass(new RDFResource("http://example.org/Vehicle"));
        OWLClass car = new OWLClass(new RDFResource("http://example.org/Car"));
        OWLClass truck = new OWLClass(new RDFResource("http://example.org/Truck"));
        OWLOntology ontology = new OWLOntology
        {
            ClassAxioms = [new OWLDisjointUnion(vehicle, [car, truck])]
        };

        List<(OWLClassAxiom Axiom, OWLClassExpression ClassExpression, OWLEnums.OWLClassExpressionPosition Position)> slots =
            OWLProfileWalker.WalkClassAxioms(ontology).ToList();

        Assert.IsEmpty(slots);
    }


    //A small realistic "library" TBox exercising all three axiom types WalkPropertyDomainRangeClassExpressions
    //covers at once: ObjectPropertyDomain, ObjectPropertyRange and DataPropertyDomain — each carrying a plain
    //atomic class, which is enough to verify the walker surfaces the right (axiom, classExpression) pair per
    //axiom without needing composite expressions here (those are exercised by the profilers' own recursive checks).
    private static OWLOntology BuildLibraryOntology(
        out OWLClass book, out OWLClass author, out OWLClass isbnHolder,
        out OWLObjectPropertyDomain writtenByDomain, out OWLObjectPropertyRange writtenByRange,
        out OWLDataPropertyDomain hasIsbnDomain, out OWLDataPropertyRange hasIsbnRange)
    {
        book = new OWLClass(new RDFResource("http://library.org/Book"));
        author = new OWLClass(new RDFResource("http://library.org/Author"));
        isbnHolder = new OWLClass(new RDFResource("http://library.org/IsbnHolder"));
        OWLObjectProperty writtenBy = new OWLObjectProperty(new RDFResource("http://library.org/writtenBy"));
        OWLDataProperty hasIsbn = new OWLDataProperty(new RDFResource("http://library.org/hasIsbn"));

        writtenByDomain = new OWLObjectPropertyDomain(writtenBy, book);
        writtenByRange = new OWLObjectPropertyRange(writtenBy, author);
        hasIsbnDomain = new OWLDataPropertyDomain(hasIsbn, isbnHolder);
        hasIsbnRange = new OWLDataPropertyRange(hasIsbn, new OWLDatatype(RDFVocabulary.XSD.STRING));

        return new OWLOntology
        {
            ObjectPropertyAxioms = [writtenByDomain, writtenByRange],
            DataPropertyAxioms = [hasIsbnDomain, hasIsbnRange]
        };
    }

    [TestMethod]
    public void ShouldWalkClassExpressionsFromDomainRangeAxioms()
    {
        OWLOntology ontology = BuildLibraryOntology(
            out OWLClass book, out OWLClass author, out OWLClass isbnHolder,
            out OWLObjectPropertyDomain writtenByDomain, out OWLObjectPropertyRange writtenByRange,
            out OWLDataPropertyDomain hasIsbnDomain, out _);

        List<(OWLAxiom Axiom, OWLClassExpression ClassExpression)> slots =
            OWLProfileWalker.WalkPropertyDomainRangeClassExpressions(ontology).ToList();

        //ObjectPropertyDomain + ObjectPropertyRange + DataPropertyDomain = 3 slots (DataPropertyRange is
        //deliberately NOT walked here: it carries a data range, not a class expression — see the other test below).
        Assert.HasCount(3, slots);
        Assert.IsTrue(slots.Any(s => ReferenceEquals(s.Axiom, writtenByDomain) && ReferenceEquals(s.ClassExpression, book)));
        Assert.IsTrue(slots.Any(s => ReferenceEquals(s.Axiom, writtenByRange) && ReferenceEquals(s.ClassExpression, author)));
        Assert.IsTrue(slots.Any(s => ReferenceEquals(s.Axiom, hasIsbnDomain) && ReferenceEquals(s.ClassExpression, isbnHolder)));
    }

    [TestMethod]
    public void ShouldWalkDataRangesFromDataPropertyRangeAxiomsOnly()
    {
        OWLOntology ontology = BuildLibraryOntology(
            out _, out _, out _,
            out _, out _, out _, out OWLDataPropertyRange hasIsbnRange);

        List<(OWLAxiom Axiom, OWLDataRangeExpression DataRangeExpression)> slots =
            OWLProfileWalker.WalkPropertyRangeDataRanges(ontology).ToList();

        //Only DataPropertyRange carries a data range directly; ObjectPropertyDomain/Range and DataPropertyDomain
        //(present in this same ontology) must NOT leak into this walk — it is a strictly separate expression family.
        Assert.HasCount(1, slots);
        Assert.IsTrue(ReferenceEquals(slots[0].Axiom, hasIsbnRange));
        Assert.IsTrue(ReferenceEquals(slots[0].DataRangeExpression, hasIsbnRange.DataRangeExpression));
    }

    [TestMethod]
    public void ShouldReturnNoSlotsOnOntologyWithoutPropertyDomainRangeAxioms()
    {
        OWLOntology ontology = new OWLOntology();

        Assert.IsEmpty(OWLProfileWalker.WalkPropertyDomainRangeClassExpressions(ontology).ToList());
        Assert.IsEmpty(OWLProfileWalker.WalkPropertyRangeDataRanges(ontology).ToList());
    }

    //Corner case: an ontology whose property axioms are all of a kind this walker does NOT cover (e.g.
    //FunctionalObjectProperty, which carries no domain/range class expression at all) must yield zero slots,
    //not throw or silently misinterpret the axiom.
    [TestMethod]
    public void ShouldIgnorePropertyAxiomTypesOutsideItsScope()
    {
        OWLObjectProperty knows = new OWLObjectProperty(new RDFResource("http://library.org/knows"));
        OWLOntology ontology = new OWLOntology
        {
            ObjectPropertyAxioms = [new OWLFunctionalObjectProperty(knows)]
        };

        Assert.IsEmpty(OWLProfileWalker.WalkPropertyDomainRangeClassExpressions(ontology).ToList());
    }

    //The expressions still to open wait on a stack, so a nesting far deeper than any real ontology cannot overflow the call stack
    [TestMethod]
    public void ShouldWalkDeeplyNestedExpressionsWithoutOverflowing()
    {
        OWLAnonymousIndividual individual = new OWLAnonymousIndividual("x");
        OWLClassExpression nested = new OWLObjectOneOf([individual]);
        for (int depth = 0; depth < 100_000; depth++)
            nested = new OWLObjectComplementOf(nested);
        OWLClassAssertion classAssertion = new OWLClassAssertion(nested, new OWLNamedIndividual(new RDFResource("ex:a")));

        List<(OWLAxiom Axiom, List<OWLExpression> Expressions)> walk = OWLProfileWalker.WalkAxiomExpressions(new OWLOntology { AssertionAxioms = [classAssertion] })
            .Select(axiomExpressions => (axiomExpressions.Axiom, axiomExpressions.Expressions.ToList())).ToList();

        Assert.HasCount(1, walk);
        Assert.AreSame(classAssertion, walk[0].Axiom);
        //Every complement, the enumeration, its anonymous individual and the individual of the assertion
        Assert.HasCount(100_000 + 3, walk[0].Expressions);
        Assert.Contains(individual, walk[0].Expressions);
    }

    //The annotations of an axiom are not entered: their boolean literal stays out, while the literals of the axiom are gathered
    [TestMethod]
    public void ShouldWalkExpressionsOutsideAnnotations()
    {
        OWLLiteral one = new OWLLiteral(new RDFTypedLiteral("1", RDFModelEnums.RDFDatatypes.XSD_INTEGER));
        OWLLiteral yes = new OWLLiteral(new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN));
        OWLSubClassOf subClassOf = new OWLSubClassOf(new OWLClass(new RDFResource("ex:A")),
            new OWLDataSomeValuesFrom(new OWLDataProperty(new RDFResource("ex:age")), new OWLDataOneOf([one])));
        subClassOf.Annotations.Add(new OWLAnnotation(new OWLAnnotationProperty(RDFVocabulary.RDFS.COMMENT), yes));

        List<OWLExpression> expressions = OWLProfileWalker.WalkAxiomExpressions(new OWLOntology { ClassAxioms = [subClassOf] }).Single().Expressions.ToList();

        Assert.Contains(one, expressions);
        Assert.DoesNotContain(yes, expressions);
    }

    //A property built from a qualified name is reached even inside an inverse: the model gives its full IRI
    [TestMethod]
    public void ShouldWalkPropertiesBuiltFromQualifiedNames()
    {
        OWLObjectProperty bottom = new OWLObjectProperty(new System.Xml.XmlQualifiedName("bottomObjectProperty", RDFVocabulary.OWL.BASE_URI));
        OWLSubObjectPropertyOf subObjectPropertyOf = new OWLSubObjectPropertyOf(new OWLObjectInverseOf(bottom), new OWLObjectProperty(new RDFResource("ex:p")));

        List<OWLExpression> expressions = OWLProfileWalker.WalkAxiomExpressions(new OWLOntology { ObjectPropertyAxioms = [subObjectPropertyOf] }).Single().Expressions.ToList();

        Assert.Contains(bottom, expressions);
        Assert.AreEqual(RDFVocabulary.OWL.BOTTOM_OBJECT_PROPERTY, bottom.GetIRI());
    }
    #endregion
}
