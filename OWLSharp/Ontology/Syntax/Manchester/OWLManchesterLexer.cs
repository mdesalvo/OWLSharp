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
using System.Text;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLManchesterLexer turns an OWL2/Manchester document into the flat sequence of tokens
    /// consumed by OWLManchesterParser (https://www.w3.org/TR/owl2-manchester-syntax/)
    /// </summary>
    internal static class OWLManchesterLexer
    {
        #region Methods
        /// <summary>
        /// Tokenizes the given OWL2/Manchester document (the resulting sequence always ends with an EndOfDocument token)
        /// </summary>
        /// <exception cref="OWLException"></exception>
        internal static List<OWLManchesterToken> Tokenize(string manDocument)
        {
            List<OWLManchesterToken> tokens = new List<OWLManchesterToken>();
            OWLSyntaxScanner scanner = new OWLSyntaxScanner(manDocument, "OWL2/Manchester");

            while (scanner.HasCharactersLeft)
            {
                //Whitespaces and comments separate tokens without being part of any
                if (scanner.SkipWhitespaceOrComment())
                    continue;

                //Every token reports the position of its first character
                scanner.MarkTokenStart();
                char currentCharacter = scanner.CurrentCharacter;

                //A character opening none of the cases below is read by the checks that follow the switch
                switch (currentCharacter)
                {
                    //Punctuation of lists, nested expressions, enumerations and facet restrictions
                    case ',': EmitToken(OWLManchesterTokenType.Comma, ","); scanner.AdvanceCharacters(); continue;
                    case '(': EmitToken(OWLManchesterTokenType.OpenParenthesis, "("); scanner.AdvanceCharacters(); continue;
                    case ')': EmitToken(OWLManchesterTokenType.CloseParenthesis, ")"); scanner.AdvanceCharacters(); continue;
                    case '{': EmitToken(OWLManchesterTokenType.OpenBrace, "{"); scanner.AdvanceCharacters(); continue;
                    case '}': EmitToken(OWLManchesterTokenType.CloseBrace, "}"); scanner.AdvanceCharacters(); continue;
                    case '[': EmitToken(OWLManchesterTokenType.OpenBracket, "["); scanner.AdvanceCharacters(); continue;
                    case ']': EmitToken(OWLManchesterTokenType.CloseBracket, "]"); scanner.AdvanceCharacters(); continue;

                    //Rule arrow "->" separating the body from the head of a SWRL rule; a lone "-" is left
                    //to the numeric literal handling below, so that negative numbers keep working
                    case '-':
                        if (scanner.CharacterAhead(1) == '>')
                        {
                            EmitToken(OWLManchesterTokenType.Arrow, "->");
                            scanner.AdvanceCharacters(2);
                            continue;
                        }
                        break;

                    //SWRL variable "?name" (the token value carries the name without the question mark)
                    case '?':
                        scanner.AdvanceCharacters();
                        string variableName = scanner.ReadNameCharacters();

                        //A variable without a name cannot be bound by any atom of the rule
                        if (variableName.Length == 0)
                            throw scanner.BuildTokenizationError("empty variable name");
                        EmitToken(OWLManchesterTokenType.Variable, variableName);
                        continue;

                    //Full IRI or, when no '>' closes it, facet comparator "<=" or "<"
                    case '<':
                        if (scanner.TryReadFullIRI(out string fullIRI))
                            EmitToken(OWLManchesterTokenType.FullIRI, fullIRI);
                        else if (scanner.CharacterAhead(1) == '=')
                        {
                            EmitToken(OWLManchesterTokenType.LessOrEqual, "<=");
                            scanner.AdvanceCharacters(2);
                        }
                        else
                        {
                            EmitToken(OWLManchesterTokenType.LessThan, "<");
                            scanner.AdvanceCharacters();
                        }
                        continue;

                    //Facet comparator ">=" or ">"
                    case '>':
                        if (scanner.CharacterAhead(1) == '=')
                        {
                            EmitToken(OWLManchesterTokenType.GreaterOrEqual, ">=");
                            scanner.AdvanceCharacters(2);
                        }
                        else
                        {
                            EmitToken(OWLManchesterTokenType.GreaterThan, ">");
                            scanner.AdvanceCharacters();
                        }
                        continue;

                    //Quoted string
                    case '"':
                        EmitToken(OWLManchesterTokenType.QuotedString, scanner.ReadQuotedString());
                        continue;

                    //Datatype suffix separator: a single '^' means nothing
                    case '^':
                        if (scanner.CharacterAhead(1) != '^')
                            throw scanner.BuildTokenizationError("unexpected character '^'");
                        EmitToken(OWLManchesterTokenType.DoubleCaret, "^^");
                        scanner.AdvanceCharacters(2);
                        continue;

                    //Language tag
                    case '@':
                        EmitToken(OWLManchesterTokenType.LanguageTag, scanner.ReadLanguageTag());
                        continue;
                }

                //Anonymous individual ("_:idv1")
                if (currentCharacter == '_' && scanner.CharacterAhead(1) == ':')
                {
                    EmitToken(OWLManchesterTokenType.NodeID, scanner.ReadNodeID());
                    continue;
                }

                //Numeric literal (integer, decimal, float), with an optional sign right before its digits
                if (char.IsDigit(currentCharacter) || ((currentCharacter == '+' || currentCharacter == '-') && char.IsDigit(scanner.CharacterAhead(1))))
                {
                    EmitToken(ReadNumber(out string number), number);
                    continue;
                }

                //Word: a bare name ("some", "Functional"), a prefixed name ("pz:Pizza", ":Pizza") or a section keyword
                //("Class:", "SubClassOf:"), the colon alone being the keyword that declares the empty prefix
                if (currentCharacter == ':' || OWLSyntaxScanner.CanStartName(currentCharacter))
                {
                    string word = scanner.ReadWordOrPrefixedName();
                    EmitToken(word.EndsWith(":", StringComparison.Ordinal) ? OWLManchesterTokenType.SectionKeyword
                                : word.IndexOf(':') >= 0 ? OWLManchesterTokenType.PrefixedName
                                    : OWLManchesterTokenType.Name, word);
                    continue;
                }

                //No token of the grammar starts with this character
                throw scanner.BuildTokenizationError($"unexpected character '{currentCharacter}'");
            }

            //The parser stops on the end of the document instead of checking the length of the sequence
            scanner.MarkTokenStart();
            EmitToken(OWLManchesterTokenType.EndOfDocument, string.Empty);
            return tokens;

            #region Utilities
            //Appends a token to the result sequence, anchored at the start of the token being read
            void EmitToken(OWLManchesterTokenType tokenType, string tokenValue)
                => tokens.Add(new OWLManchesterToken { Type = tokenType, Value = tokenValue, Line = scanner.TokenStartLine, Column = scanner.TokenStartColumn });

            //Reads a numeric literal from its sign or first digit, telling from its shape whether it is an integer, a decimal or a float
            OWLManchesterTokenType ReadNumber(out string number)
            {
                //The sign belongs to the number it precedes
                StringBuilder numberText = new StringBuilder();
                if (scanner.CurrentCharacter == '+' || scanner.CurrentCharacter == '-')
                {
                    numberText.Append(scanner.CurrentCharacter);
                    scanner.AdvanceCharacters();
                }
                numberText.Append(scanner.ReadDigits());

                //A dot followed by digits makes a decimal: a dot without them ends the number
                bool hasFraction = scanner.CharacterAhead(0) == '.' && char.IsDigit(scanner.CharacterAhead(1));
                if (hasFraction)
                {
                    scanner.AdvanceCharacters();
                    numberText.Append('.').Append(scanner.ReadDigits());
                }

                //An exponent, with its optional sign, makes a float
                bool hasExponent = scanner.CharacterAhead(0) == 'e' || scanner.CharacterAhead(0) == 'E';
                if (hasExponent)
                {
                    numberText.Append(scanner.CurrentCharacter);
                    scanner.AdvanceCharacters();
                    if (scanner.CharacterAhead(0) == '+' || scanner.CharacterAhead(0) == '-')
                    {
                        numberText.Append(scanner.CurrentCharacter);
                        scanner.AdvanceCharacters();
                    }
                    numberText.Append(scanner.ReadDigits());
                }

                //The 'f' suffix makes a float too, without being part of its lexical form
                bool hasFloatSuffix = scanner.CharacterAhead(0) == 'f' || scanner.CharacterAhead(0) == 'F';
                if (hasFloatSuffix)
                    scanner.AdvanceCharacters();

                //The shape of the number decides its datatype
                number = numberText.ToString();
                return hasExponent || hasFloatSuffix ? OWLManchesterTokenType.FloatNumber
                        : hasFraction ? OWLManchesterTokenType.DecimalNumber
                            : OWLManchesterTokenType.IntegerNumber;
            }
            #endregion
        }
        #endregion
    }

    #region ManchesterToken
    /// <summary>
    /// OWLManchesterTokenType enumerates the kinds of token emitted by the Manchester lexer
    /// </summary>
    internal enum OWLManchesterTokenType
    {
        /* IRI enclosed in angular brackets (value carries the IRI without brackets) */
        FullIRI = 1,
        /* Prefixed name, e.g: "pz:Pizza" (value carries the whole "prefix:local" form) */
        PrefixedName = 2,
        /* Anonymous individual, e.g: "_:idv1" (value carries the local part without "_:") */
        NodeID = 3,
        /* Word ending with ':' followed by a non-name character, e.g: "Class:", "SubClassOf:" */
        SectionKeyword = 4,
        /* Bare word, e.g: "some", "and", "Functional", "o" (interpreted contextually by the parser) */
        Name = 5,
        /* Quoted string (value carries the unescaped content without quotes) */
        QuotedString = 6,
        IntegerNumber = 7,
        DecimalNumber = 8,
        FloatNumber = 9,
        /* Language tag, e.g: "@it" (value carries the tag without '@') */
        LanguageTag = 10,
        /* Datatype suffix separator "^^" */
        DoubleCaret = 11,
        Comma = 12,
        OpenParenthesis = 13,
        CloseParenthesis = 14,
        OpenBrace = 15,
        CloseBrace = 16,
        OpenBracket = 17,
        CloseBracket = 18,
        /* Facet comparators */
        LessOrEqual = 19,
        GreaterOrEqual = 20,
        LessThan = 21,
        GreaterThan = 22,
        /* SWRL variable, e.g: "?x" (value carries the name without '?') */
        Variable = 23,
        /* SWRL rule arrow "->" */
        Arrow = 24,
        EndOfDocument = 25
    }

    /// <summary>
    /// OWLManchesterToken is a lexical unit of an OWL2/Manchester document, carrying its position for error reporting
    /// </summary>
    internal sealed class OWLManchesterToken : OWLSyntaxToken<OWLManchesterTokenType> { }
    #endregion
}