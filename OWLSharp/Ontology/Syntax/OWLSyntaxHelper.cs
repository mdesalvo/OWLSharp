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

using RDFSharp.Model;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLSyntaxHelper gathers what the OWL2/Functional-Style and OWL2/Manchester syntaxes write in the same way
    /// </summary>
    internal static class OWLSyntaxHelper
    {
        #region Properties
        /// <summary>
        /// Regex telling whether the local part of an IRI can be written after a prefix and read back by both lexers
        /// </summary>
        /// <remarks>It recognises a conservative subset of PN_LOCAL: an IRI it refuses is written in full, which is always legal.</remarks>
        internal static readonly Regex LocalNameRegex = new Regex(@"^[a-zA-Z0-9_]([a-zA-Z0-9_\-.]*[a-zA-Z0-9_\-])?$", RegexOptions.Compiled);
        #endregion

        #region Methods
        /// <summary>
        /// Writes the given IRI as a prefixed name when one of the given prefixes can abbreviate it, otherwise in full as &lt;iri&gt;
        /// </summary>
        internal static string Abbreviate(List<OWLPrefix> prefixes, RDFResource iri)
        {
            //The IRI is written exactly as it was created, so the document reads back into the same IRI:
            //an escape such as %20 or a Unicode character stays as it is
            string iriString = iri?.ToString() ?? string.Empty;

            //The prefix with the longest namespace opening the IRI is the most specific one: it leaves the shortest local part
            OWLPrefix bestPrefix = null;
            foreach (OWLPrefix prefix in prefixes)
            {
                //Only a prefix whose namespace opens the IRI can abbreviate it: the scan runs for every rendered IRI,
                //so the test stays inline instead of building a filtered sequence each time
                if (iriString.StartsWith(prefix.IRI, StringComparison.Ordinal)
                     && (bestPrefix == null || prefix.IRI.Length > bestPrefix.IRI.Length))
                    bestPrefix = prefix;
            }

            //The local part must be one that the lexers read back as the same name, otherwise the IRI is written in full
            if (bestPrefix != null)
            {
                string localName = iriString.Substring(bestPrefix.IRI.Length);
                if (localName.Length > 0 && LocalNameRegex.IsMatch(localName))
                    return $"{bestPrefix.Name}:{localName}";
            }

            //The full form is always legal, whatever characters the IRI holds
            return $"<{iriString}>";
        }
        #endregion
    }

    #region SyntaxScanner
    /// <summary>
    /// OWLSyntaxScanner walks the characters of an OWL2/Functional-Style or OWL2/Manchester document on behalf of its lexer
    /// </summary>
    internal sealed class OWLSyntaxScanner
    {
        #region Fields
        /// <summary>
        /// The document being scanned
        /// </summary>
        private readonly string document;

        /// <summary>
        /// The name of the syntax of the document, which opens every error message (e.g: OWL2/Functional)
        /// </summary>
        private readonly string syntaxName;

        /// <summary>
        /// The position of the current character in the document
        /// </summary>
        private int currentPosition;
        #endregion

        #region Properties
        /// <summary>
        /// Tells whether characters are left to scan
        /// </summary>
        internal bool HasCharactersLeft => currentPosition < document.Length;

        /// <summary>
        /// The current character
        /// </summary>
        internal char CurrentCharacter => document[currentPosition];

        /// <summary>
        /// The 1-based line of the current character
        /// </summary>
        internal int CurrentLine { get; private set; } = 1;

        /// <summary>
        /// The 1-based column of the current character
        /// </summary>
        internal int CurrentColumn { get; private set; } = 1;

        /// <summary>
        /// The 1-based line where the token being read starts
        /// </summary>
        internal int TokenStartLine { get; private set; }

        /// <summary>
        /// The 1-based column where the token being read starts
        /// </summary>
        internal int TokenStartColumn { get; private set; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a scanner on the given document, written in the syntax of the given name
        /// </summary>
        internal OWLSyntaxScanner(string document, string syntaxName)
        {
            //A missing document is scanned as an empty one: its lexer then gives just the end of the document
            this.document = document ?? string.Empty;

            //The syntax name tells the user which lexer refused the document
            this.syntaxName = syntaxName;
        }
        #endregion

        #region Methods
        /// <summary>
        /// Marks the current position as the start of the next token, the one that the token and its errors report
        /// </summary>
        internal void MarkTokenStart()
        {
            //A token reports where its first character is, even after the scanner has moved past it
            TokenStartLine = CurrentLine;
            TokenStartColumn = CurrentColumn;
        }

        /// <summary>
        /// Gets the character at the given distance from the current one ('\0' past the end of the document)
        /// </summary>
        internal char CharacterAhead(int offset)
            => currentPosition + offset < document.Length ? document[currentPosition + offset] : '\0';

        /// <summary>
        /// Advances by the given number of characters, keeping line and column for error reporting
        /// </summary>
        internal void AdvanceCharacters(int characterCount=1)
        {
            for (int i = 0; i < characterCount; i++)
            {
                //A newline starts the next line from its first column: any other character moves one column on
                if (document[currentPosition] == '\n')
                {
                    CurrentLine++;
                    CurrentColumn = 1;
                }
                else
                    CurrentColumn++;
                currentPosition++;
            }
        }

        /// <summary>
        /// Skips a whitespace or a comment running to the end of the line, telling whether it found one
        /// </summary>
        internal bool SkipWhitespaceOrComment()
        {
            //Both grammars are driven by delimiters, never by indentation: a whitespace carries no meaning
            if (char.IsWhiteSpace(CurrentCharacter))
            {
                AdvanceCharacters();
                return true;
            }

            //A comment is not in the normative grammars but hand-written documents use it: it lasts to the end of the line
            if (CurrentCharacter == '#')
            {
                while (HasCharactersLeft && CurrentCharacter != '\n')
                    AdvanceCharacters();
                return true;
            }

            //Anything else belongs to a token
            return false;
        }

        /// <summary>
        /// Tells whether the given character can start a bare word, a prefix or a local name
        /// </summary>
        internal static bool CanStartName(char c)
            => char.IsLetterOrDigit(c) || c == '_';

        /// <summary>
        /// Tells whether the given character can continue a bare word, a prefix or a local name
        /// </summary>
        /// <remarks>After the first character a name may also hold '-' and '.', as OWLSyntaxHelper.LocalNameRegex assumes.</remarks>
        internal static bool CanContinueName(char c)
            => char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '.';

        /// <summary>
        /// Reads a name from the current character on (empty if the current character cannot be part of one)
        /// </summary>
        internal string ReadNameCharacters()
        {
            //The name runs up to the first character that cannot continue it, which the lexer reads next
            StringBuilder nameCharacters = new StringBuilder();
            while (HasCharactersLeft && CanContinueName(CurrentCharacter))
            {
                nameCharacters.Append(CurrentCharacter);
                AdvanceCharacters();
            }
            return nameCharacters.ToString();
        }

        /// <summary>
        /// Reads a run of decimal digits from the current character on (empty if the current character is not a digit)
        /// </summary>
        internal string ReadDigits()
        {
            //The digits are the integer part, the fraction or the exponent of a number: a sign or a dot is read by the lexer
            StringBuilder digits = new StringBuilder();
            while (HasCharactersLeft && char.IsDigit(CurrentCharacter))
            {
                digits.Append(CurrentCharacter);
                AdvanceCharacters();
            }
            return digits.ToString();
        }

        /// <summary>
        /// Reads a word: a bare name ("Class"), a prefixed name ("a:Person", ":Person") or a prefix followed by a colon ("owl:", ":")
        /// </summary>
        /// <remarks>Each lexer tells the three apart from the colon: a prefix ends with it, a prefixed name holds it inside.</remarks>
        internal string ReadWordOrPrefixedName()
        {
            //A word opened by the colon has an empty prefix
            string wordOrPrefix = ReadNameCharacters();
            if (HasCharactersLeft && CurrentCharacter == ':')
            {
                AdvanceCharacters();

                //A name right after the colon makes a prefixed name: without one the word is the prefix alone,
                //which is the prefixName of a declaration in Functional-Style and a section keyword in Manchester
                return CanStartName(CharacterAhead(0)) ? $"{wordOrPrefix}:{ReadNameCharacters()}" : $"{wordOrPrefix}:";
            }
            return wordOrPrefix;
        }

        /// <summary>
        /// Reads a full IRI enclosed in angle brackets, telling whether the current '&lt;' opens one
        /// </summary>
        internal bool TryReadFullIRI(out string iri)
        {
            //An IRI closes at the first '>' and holds no whitespace, quote or further '<': without that '>' it is not an IRI
            int scan = currentPosition + 1;
            while (scan < document.Length && document[scan] != '>' && document[scan] != '<' && document[scan] != '"' && !char.IsWhiteSpace(document[scan]))
                scan++;
            if (scan >= document.Length || document[scan] != '>')
            {
                iri = null;
                return false;
            }

            //The IRI is given without its brackets, which are consumed with it
            iri = document.Substring(currentPosition + 1, scan - currentPosition - 1);
            AdvanceCharacters(scan - currentPosition + 1);
            return true;
        }

        /// <summary>
        /// Reads a quoted string from its opening quote, giving its content with the \" and \\ escapes resolved
        /// </summary>
        /// <exception cref="OWLException"></exception>
        internal string ReadQuotedString()
        {
            //The opening quote is not part of the content
            StringBuilder content = new StringBuilder();
            AdvanceCharacters();
            while (HasCharactersLeft)
            {
                //An escaped quote or backslash stands for the character itself
                if (CurrentCharacter == '\\' && (CharacterAhead(1) == '"' || CharacterAhead(1) == '\\'))
                {
                    content.Append(CharacterAhead(1));
                    AdvanceCharacters(2);
                }
                //The first unescaped quote closes the string
                else if (CurrentCharacter == '"')
                {
                    AdvanceCharacters();
                    return content.ToString();
                }
                //Every other character is content, newlines included
                else
                {
                    content.Append(CurrentCharacter);
                    AdvanceCharacters();
                }
            }

            //The document ended before the closing quote
            throw BuildTokenizationError("unterminated string literal");
        }

        /// <summary>
        /// Reads a language tag from its '@', giving the tag without it
        /// </summary>
        /// <exception cref="OWLException"></exception>
        internal string ReadLanguageTag()
        {
            //Letters, digits and hyphens are the subset of BCP 47 that real language tags use: the '@' is not part of the tag
            StringBuilder languageTag = new StringBuilder();
            AdvanceCharacters();
            while (HasCharactersLeft && (char.IsLetterOrDigit(CurrentCharacter) || CurrentCharacter == '-'))
            {
                languageTag.Append(CurrentCharacter);
                AdvanceCharacters();
            }

            //An '@' without a tag cannot qualify a literal
            return languageTag.Length > 0 ? languageTag.ToString() : throw BuildTokenizationError("empty language tag");
        }

        /// <summary>
        /// Reads an anonymous individual from its "_:", giving its node ID without them
        /// </summary>
        /// <exception cref="OWLException"></exception>
        internal string ReadNodeID()
        {
            //The "_:" marks the node ID without being part of it
            AdvanceCharacters(2);
            string nodeID = ReadNameCharacters();

            //A "_:" without a name denotes no individual
            return nodeID.Length > 0 ? nodeID : throw BuildTokenizationError("empty anonymous individual");
        }

        /// <summary>
        /// Builds the error on the token being read, naming the syntax of the document and the position of the token
        /// </summary>
        internal OWLException BuildTokenizationError(string reason)
            => new OWLException($"Cannot tokenize {syntaxName} document: {reason} at line {TokenStartLine}, column {TokenStartColumn}");
        #endregion
    }
    #endregion

    #region SyntaxToken
    /// <summary>
    /// OWLSyntaxToken is a lexical unit of an OWL2/Functional-Style or OWL2/Manchester document, carrying its position for error reporting
    /// </summary>
    internal abstract class OWLSyntaxToken<TType> where TType : struct, Enum
    {
        #region Properties
        /// <summary>
        /// Kind of this token
        /// </summary>
        internal TType Type { get; set; }

        /// <summary>
        /// Textual payload of this token (its meaning depends on <see cref="Type"/>: see the members of the token type)
        /// </summary>
        internal string Value { get; set; }

        /// <summary>
        /// 1-based line where this token starts in the source document
        /// </summary>
        internal int Line { get; set; }

        /// <summary>
        /// 1-based column where this token starts in the source document
        /// </summary>
        internal int Column { get; set; }
        #endregion

        #region Methods
        /// <summary>
        /// Builds a diagnostic representation of this token, used in parser error messages
        /// </summary>
        public override string ToString()
            => $"'{Value}' ({Type}) at line {Line}, column {Column}";
        #endregion
    }
    #endregion
}