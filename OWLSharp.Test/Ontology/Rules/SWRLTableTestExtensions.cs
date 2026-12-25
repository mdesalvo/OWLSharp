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

using System.Linq;
using RDFSharp.Query;

namespace OWLSharp.Test.Ontology;

/// <summary>
/// Writes the binding tables of the SWRL tests in the textual notation of RDF terms
/// </summary>
internal static class SWRLTableTestExtensions
{
    /// <summary>
    /// Adds a row binding the columns, in order, to the terms written by the given texts
    /// </summary>
    internal static void AddTextRow(this RDFTable table, params string[] cells)
        //A missing text leaves its variable unbound
        => table.AddRow(cells.Select(cell => cell == null ? null : RDFQueryUtilities.ParseRDFPatternMember(cell)).ToArray());
}