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
using OWLSharp.Ontology;
using RDFSharp.Model;

namespace OWLSharp.Test.Ontology;

[TestClass]
public class OWLSyntaxHelperTest
{
    #region Tests (Abbreviate)
    [TestMethod]
    public void ShouldAbbreviateWithLongestMatchingPrefix()
    {
        //Both prefixes open the IRI: the longer namespace leaves the shorter local part
        List<OWLPrefix> prefixes = [
            new OWLPrefix(new RDFNamespace("ex", "http://example.org/")),
            new OWLPrefix(new RDFNamespace("exv", "http://example.org/vocab#")) ];

        Assert.AreEqual("exv:Wine", OWLSyntaxHelper.Abbreviate(prefixes, new RDFResource("http://example.org/vocab#Wine")));
    }

    [TestMethod]
    [DataRow("http://example.org/vocab#a/b", "<http://example.org/vocab#a/b>")]
    [DataRow("http://example.org/vocab#ends.", "<http://example.org/vocab#ends.>")]
    [DataRow("http://example.org/vocab#", "<http://example.org/vocab#>")]
    [DataRow("http://example.org/vocab#a.b-c_1", "exv:a.b-c_1")]
    public void ShouldAbbreviateOnlyLegalLocalNames(string iri, string expectedText)
    {
        //An empty local part or one that the lexers could not read back as one name keeps the full form
        List<OWLPrefix> prefixes = [ new OWLPrefix(new RDFNamespace("exv", "http://example.org/vocab#")) ];

        Assert.AreEqual(expectedText, OWLSyntaxHelper.Abbreviate(prefixes, new RDFResource(iri)));
    }

    [TestMethod]
    public void ShouldAbbreviateToFullIRIWithoutMatchingPrefix()
        => Assert.AreEqual("<http://other.org/x#Wine>", OWLSyntaxHelper.Abbreviate([ new OWLPrefix(new RDFNamespace("exv", "http://example.org/vocab#")) ], new RDFResource("http://other.org/x#Wine")));

    [TestMethod]
    public void ShouldAbbreviateKeepingIRIAsWritten()
        //Neither an escape nor a Unicode character is rewritten, so the document reads back into the same IRI
        => Assert.AreEqual("<http://other.org/x#%20ünïcode>", OWLSyntaxHelper.Abbreviate([], new RDFResource("http://other.org/x#%20ünïcode")));

    [TestMethod]
    public void ShouldAbbreviateNullIRIAsEmptyFullIRI()
        => Assert.AreEqual("<>", OWLSyntaxHelper.Abbreviate([], null));
    #endregion

    #region Tests (OWLSyntaxScanner)
    [TestMethod]
    public void ShouldTrackLineAndColumnWhileAdvancing()
    {
        OWLSyntaxScanner scanner = new OWLSyntaxScanner("ab\ncd", "OWL2/Test");
        scanner.AdvanceCharacters(3);

        //The newline starts the second line from its first column
        Assert.AreEqual(2, scanner.CurrentLine);
        Assert.AreEqual(1, scanner.CurrentColumn);
        Assert.AreEqual('c', scanner.CurrentCharacter);
    }

    [TestMethod]
    public void ShouldScanNullDocumentAsEmpty()
        => Assert.IsFalse(new OWLSyntaxScanner(null, "OWL2/Test").HasCharactersLeft);

    [TestMethod]
    public void ShouldGetCharacterAheadOrZeroPastTheEnd()
    {
        OWLSyntaxScanner scanner = new OWLSyntaxScanner("ab", "OWL2/Test");

        Assert.AreEqual('b', scanner.CharacterAhead(1));
        Assert.AreEqual('\0', scanner.CharacterAhead(2));
    }

    [TestMethod]
    public void ShouldSkipWhitespaceAndCommentsOnly()
    {
        OWLSyntaxScanner scanner = new OWLSyntaxScanner(" # comment\nx", "OWL2/Test");

        //A whitespace and a comment are skipped: the first character of a token is not
        Assert.IsTrue(scanner.SkipWhitespaceOrComment());
        Assert.IsTrue(scanner.SkipWhitespaceOrComment());
        Assert.IsTrue(scanner.SkipWhitespaceOrComment());
        Assert.IsFalse(scanner.SkipWhitespaceOrComment());
        Assert.AreEqual('x', scanner.CurrentCharacter);
    }

    [TestMethod]
    public void ShouldReadNameCharactersAndDigits()
    {
        OWLSyntaxScanner scanner = new OWLSyntaxScanner("a.b-c_1)42x", "OWL2/Test");

        Assert.AreEqual("a.b-c_1", scanner.ReadNameCharacters());
        Assert.AreEqual(string.Empty, scanner.ReadNameCharacters());
        scanner.AdvanceCharacters();
        Assert.AreEqual("42", scanner.ReadDigits());
        Assert.AreEqual(string.Empty, scanner.ReadDigits());
    }

    [TestMethod]
    [DataRow("Class", "Class")]
    [DataRow("a:Person rest", "a:Person")]
    [DataRow(":Person", ":Person")]
    [DataRow("owl:=", "owl:")]
    [DataRow(":=", ":")]
    public void ShouldReadWordOrPrefixedName(string document, string expectedWord)
        => Assert.AreEqual(expectedWord, new OWLSyntaxScanner(document, "OWL2/Test").ReadWordOrPrefixedName());

    [TestMethod]
    public void ShouldReadFullIRI()
    {
        OWLSyntaxScanner scanner = new OWLSyntaxScanner("<http://example.org/x#a> rest", "OWL2/Test");

        Assert.IsTrue(scanner.TryReadFullIRI(out string iri));
        Assert.AreEqual("http://example.org/x#a", iri);
        Assert.AreEqual(' ', scanner.CurrentCharacter);
    }

    [TestMethod]
    [DataRow("<http://example.org/x#a")]
    [DataRow("<= 5")]
    [DataRow("<http://example.org/x a>")]
    public void ShouldNotReadFullIRIWithoutClosingBracket(string document)
    {
        OWLSyntaxScanner scanner = new OWLSyntaxScanner(document, "OWL2/Test");

        //A '<' that opens no IRI is left where it is, for a lexer that reads it as a comparator
        Assert.IsFalse(scanner.TryReadFullIRI(out string iri));
        Assert.IsNull(iri);
        Assert.AreEqual('<', scanner.CurrentCharacter);
    }

    [TestMethod]
    public void ShouldReadQuotedStringResolvingEscapes()
        => Assert.AreEqual("say \"hi\" \\ now", new OWLSyntaxScanner("\"say \\\"hi\\\" \\\\ now\" rest", "OWL2/Test").ReadQuotedString());

    [TestMethod]
    public void ShouldThrowExceptionOnReadingUnterminatedQuotedString()
    {
        OWLSyntaxScanner scanner = new OWLSyntaxScanner("x \"open", "OWL2/Test");
        scanner.AdvanceCharacters(2);
        scanner.MarkTokenStart();

        //The error names the syntax and the start of the token
        OWLException exception = Assert.ThrowsExactly<OWLException>(() => scanner.ReadQuotedString());
        Assert.AreEqual("Cannot tokenize OWL2/Test document: unterminated string literal at line 1, column 3", exception.Message);
    }

    [TestMethod]
    public void ShouldReadLanguageTag()
        => Assert.AreEqual("en-US", new OWLSyntaxScanner("@en-US )", "OWL2/Test").ReadLanguageTag());

    [TestMethod]
    public void ShouldThrowExceptionOnReadingEmptyLanguageTag()
        => Assert.ThrowsExactly<OWLException>(() => new OWLSyntaxScanner("@ ", "OWL2/Test").ReadLanguageTag());

    [TestMethod]
    public void ShouldReadNodeID()
        => Assert.AreEqual("idv1", new OWLSyntaxScanner("_:idv1 )", "OWL2/Test").ReadNodeID());

    [TestMethod]
    public void ShouldThrowExceptionOnReadingEmptyNodeID()
        => Assert.ThrowsExactly<OWLException>(() => new OWLSyntaxScanner("_: ", "OWL2/Test").ReadNodeID());
    #endregion

    #region Tests (OWLSyntaxToken)
    [TestMethod]
    public void ShouldDescribeTokenWithItsPosition()
    {
        OWLFunctionalToken token = new OWLFunctionalToken { Type = OWLFunctionalTokenType.Name, Value = "Class", Line = 2, Column = 5 };

        Assert.AreEqual("'Class' (Name) at line 2, column 5", token.ToString());
    }
    #endregion
}
