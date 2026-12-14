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

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLDatatypeDefinitionHelper simplifies datatype definition axiom modeling with a set of facilities
    /// </summary>
    public static class OWLDatatypeDefinitionHelper
    {
        #region Methods
        /// <summary>
        /// Checks if the given ontology has the given datatype definition in its T-BOX
        /// </summary>
        public static bool CheckHasDatatypeDefinition(this OWLOntology ontology, OWLDatatypeDefinition datatypeDefinition)
            => ontology?.DatatypeDefinitionAxioms.Any(ax => string.Equals(ax.GetXML(), datatypeDefinition?.GetXML())) ?? false;

        /// <summary>
        /// Declares the given datatype definition to the T-BOX of the given ontology
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static void DeclareDatatypeDefinition(this OWLOntology ontology, OWLDatatypeDefinition datatypeDefinition)
        {
            #region Guards
            if (datatypeDefinition == null)
                throw new OWLException($"Cannot declare datatype definition because given '{nameof(datatypeDefinition)}' parameter is null");
            #endregion

            //Looking for a copy at each declaration would make populating an ontology quadratic (#171): the uses of the ontology drop the copies in one pass
            ontology?.DatatypeDefinitionAxioms.Add(datatypeDefinition);
        }
        #endregion
    }
}