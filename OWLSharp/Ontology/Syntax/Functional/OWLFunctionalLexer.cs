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

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLFunctionalLexer turns an OWL2/Functional-Style document into the flat sequence of tokens
    /// consumed by OWLFunctionalParser (https://www.w3.org/TR/owl2-syntax/#Functional-Style_Syntax).
    /// Compared to OWLManchesterLexer, this lexer is noticeably simpler: the Functional-Style grammar
    /// has no "section keyword" concept (Manchester's "Class:", "SubClassOf:", ...) because every
    /// construct - entity, expression, axiom, or document element - is a self-delimiting
    /// "Keyword( arg1 arg2 ... )" token; keywords are therefore just bare words, resolved contextually
    /// by the parser exactly like any other identifier, and punctuation is limited to parentheses plus
    /// the single '=' separator used by the prefixDeclaration production.
    /// </summary>
    internal static class OWLFunctionalLexer
    {
        #region Methods
        /// <summary>
        /// Tokenizes the given OWL2/Functional-Style document (the resulting sequence always ends with an EndOfDocument token)
        /// </summary>
        /// <exception cref="OWLException"></exception>
        internal static List<OWLFunctionalToken> Tokenize(string funDocument)
        {
            List<OWLFunctionalToken> tokens = new List<OWLFunctionalToken>();
            OWLSyntaxScanner scanner = new OWLSyntaxScanner(funDocument, "OWL2/Functional");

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
                    //Punctuation: the Functional-Style grammar only ever nests via parentheses
                    case '(': EmitToken(OWLFunctionalTokenType.OpenParenthesis, "("); scanner.AdvanceCharacters(); continue;
                    case ')': EmitToken(OWLFunctionalTokenType.CloseParenthesis, ")"); scanner.AdvanceCharacters(); continue;

                    //Separator between prefixName and fullIRI in the prefixDeclaration production
                    //(the only place '=' appears in the whole grammar: 'Prefix' '(' prefixName '=' fullIRI ')')
                    case '=': EmitToken(OWLFunctionalTokenType.Equals, "="); scanner.AdvanceCharacters(); continue;

                    //Full IRI, enclosed in angle brackets (fullIRI production): a '<' has no other meaning in this grammar
                    case '<':
                        if (!scanner.TryReadFullIRI(out string fullIRI))
                            throw scanner.BuildTokenizationError("unterminated full IRI");
                        EmitToken(OWLFunctionalTokenType.FullIRI, fullIRI);
                        continue;

                    //Quoted string (lexicalForm/quotedString production)
                    case '"':
                        EmitToken(OWLFunctionalTokenType.QuotedString, scanner.ReadQuotedString());
                        continue;

                    //Datatype suffix separator (typedLiteral production: lexicalForm '^^' Datatype): a single '^' means nothing
                    case '^':
                        if (scanner.CharacterAhead(1) != '^')
                            throw scanner.BuildTokenizationError("unexpected character '^'");
                        EmitToken(OWLFunctionalTokenType.DoubleCaret, "^^");
                        scanner.AdvanceCharacters(2);
                        continue;

                    //Language tag (languageTag production)
                    case '@':
                        EmitToken(OWLFunctionalTokenType.LanguageTag, scanner.ReadLanguageTag());
                        continue;
                }

                //Anonymous individual (AnonymousIndividual := nodeID production, e.g: "_:idv1")
                if (currentCharacter == '_' && scanner.CharacterAhead(1) == ':')
                {
                    EmitToken(OWLFunctionalTokenType.NodeID, scanner.ReadNodeID());
                    continue;
                }

                //Non-negative integer (nonNegativeInteger production: used exclusively as the cardinality
                //argument of Object/DataMin/Max/ExactCardinality - every other numeric value in the grammar
                //is a quoted, datatype-tagged Literal, e.g: "5"^^xsd:integer, never a bare digit sequence)
                if (char.IsDigit(currentCharacter))
                {
                    EmitToken(OWLFunctionalTokenType.NonNegativeInteger, scanner.ReadDigits());
                    continue;
                }

                //Word: a bare keyword or name ("SubClassOf", "Prefix"), a prefixed name ("a:Person", ":Person") or a prefix
                //followed by its colon ("owl:", ":"), which is legal only as the prefixName argument of a prefixDeclaration
                if (currentCharacter == ':' || OWLSyntaxScanner.CanStartName(currentCharacter))
                {
                    string word = scanner.ReadWordOrPrefixedName();
                    EmitToken(word.EndsWith(":", StringComparison.Ordinal) ? OWLFunctionalTokenType.PrefixNamespace
                                : word.IndexOf(':') >= 0 ? OWLFunctionalTokenType.PrefixedName
                                    : OWLFunctionalTokenType.Name, word);
                    continue;
                }

                //No token of the grammar starts with this character
                throw scanner.BuildTokenizationError($"unexpected character '{currentCharacter}'");
            }

            //The parser stops on the end of the document instead of checking the length of the sequence
            scanner.MarkTokenStart();
            EmitToken(OWLFunctionalTokenType.EndOfDocument, string.Empty);
            return tokens;

            #region Utilities
            //Appends a token to the result sequence, anchored at the start of the token being read
            void EmitToken(OWLFunctionalTokenType tokenType, string tokenValue)
                => tokens.Add(new OWLFunctionalToken { Type = tokenType, Value = tokenValue, Line = scanner.TokenStartLine, Column = scanner.TokenStartColumn });
            #endregion
        }
        #endregion
    }

    #region FunctionalToken
    /// <summary>
    /// OWLFunctionalTokenType enumerates the kinds of token emitted by the Functional-Style lexer
    /// </summary>
    internal enum OWLFunctionalTokenType
    {
        /* IRI enclosed in angular brackets (value carries the IRI without brackets) */
        FullIRI = 1,
        /* Prefixed name, e.g: "a:Person" or ":Person" (value carries the whole "prefix:local" form) */
        PrefixedName = 2,
        /* Bare namespace prefix used only as the first argument of a prefixDeclaration, e.g: "owl:" or ":" */
        PrefixNamespace = 3,
        /* Anonymous individual, e.g: "_:idv1" (value carries the local part without "_:") */
        NodeID = 4,
        /* Bare word, e.g: "SubClassOf", "Prefix", "Ontology", "ObjectPropertyChain" (interpreted contextually by the parser) */
        Name = 5,
        /* Quoted string (value carries the unescaped content without quotes) */
        QuotedString = 6,
        /* Cardinality argument of a cardinality restriction (nonNegativeInteger production) */
        NonNegativeInteger = 7,
        /* Language tag, e.g: "@it" (value carries the tag without '@') */
        LanguageTag = 8,
        /* Datatype suffix separator "^^" */
        DoubleCaret = 9,
        OpenParenthesis = 10,
        CloseParenthesis = 11,
        /* Separator between prefixName and fullIRI in a prefixDeclaration */
        Equals = 12,
        EndOfDocument = 13
    }

    /// <summary>
    /// OWLFunctionalToken is a lexical unit of an OWL2/Functional-Style document, carrying its position for error reporting
    /// </summary>
    internal sealed class OWLFunctionalToken : OWLSyntaxToken<OWLFunctionalTokenType> { }
    #endregion
}