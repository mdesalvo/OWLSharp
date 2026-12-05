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

namespace OWLSharp.Test.W3C;

/// <summary>
/// An ontology of a test case, as the text that the manifest carries in the syntax it names.
/// </summary>
/// <remarks>Syntax is the local name of the manifest property that holds the text: RDFXML or FUNCTIONAL.</remarks>
public sealed record W3COntologyDocument(string Syntax, string Text);
