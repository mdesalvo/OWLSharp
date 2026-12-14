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
    /// OWLHasKeyHelper simplifies HasKey axiom modeling with a set of facilities
    /// </summary>
    public static class OWLHasKeyHelper
    {
        #region Methods
        /// <summary>
        /// Checks if the given ontology has the given HasKey axiom in its T-BOX
        /// </summary>
        public static bool CheckHasKey(this OWLOntology ontology, OWLHasKey hasKey)
            => ontology?.KeyAxioms.Any(ax => string.Equals(ax.GetXML(), hasKey?.GetXML())) ?? false;

        /// <summary>
        /// Declares the given HasKey axiom to the T-BOX of the given ontology
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static void DeclareHasKey(this OWLOntology ontology, OWLHasKey hasKey)
        {
            #region Guards
            if (hasKey == null)
                throw new OWLException($"Cannot declare has key because given '{nameof(hasKey)}' parameter is null");
            #endregion

            //Looking for a copy at each declaration would make populating an ontology quadratic (#171): the uses of the ontology drop the copies in one pass
            ontology?.KeyAxioms.Add(hasKey);
        }
        #endregion
    }
}