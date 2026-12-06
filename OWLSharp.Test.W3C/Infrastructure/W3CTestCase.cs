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

namespace OWLSharp.Test.W3C;

/// <summary>
/// One test case of the OWL 2 Test Case Repository, with its annotations and the ontologies that the manifest carries for it.
/// </summary>
/// <remarks>Types, Species, Profiles, DeniedProfiles, Semantics and NormativeSyntaxes hold local names of the test ontology (ConsistencyTest, DL, RL, DIRECT, RDFXML...).</remarks>
public sealed record W3CTestCase(string Id, string Identifier, string Status,
                                 IReadOnlySet<string> Types, IReadOnlySet<string> Species, IReadOnlySet<string> Profiles, IReadOnlySet<string> DeniedProfiles,
                                 IReadOnlySet<string> Semantics, IReadOnlySet<string> NormativeSyntaxes,
                                 IReadOnlyList<W3COntologyDocument> Premises, IReadOnlyList<W3COntologyDocument> Conclusions,
                                 IReadOnlyList<W3COntologyDocument> NonConclusions, IReadOnlyList<W3COntologyDocument> Imports)
{
    /// <summary>
    /// Label that the test runner shows: the identifier that the repository gives the test case, which is what the W3C reports cite.
    /// </summary>
    public string DisplayName => Identifier;
}
