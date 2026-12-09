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

using System.Threading.Tasks;
using OWLSharp.Reasoner;
using RDFSharp.Model;
using RDFSharp.Query;

namespace OWLSharp.Ontology
{
    /// <summary>
    /// OWLOntologyHelper simplifies ontology modeling and querying with a set of facilities
    /// </summary>
    public static class OWLOntologyHelper
    {
        #region Methods
        /// <summary>
        /// Applies the given SPARQL ASK query to the given ontology, contextually executing the given OWL reasoner for inference materialization
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<RDFAskQueryResult> ApplyToOntologyAsync(this RDFAskQuery askQuery, OWLOntology ontology, OWLReasoner reasoner=null)
        {
            #region Guards
            if (askQuery == null)
                throw new OWLException($"Cannot apply SPARQL ASK query to ontology because given '{nameof(askQuery)}' parameter is null");
            if (ontology == null)
                throw new OWLException($"Cannot apply SPARQL ASK query to ontology because given '{nameof(ontology)}' parameter is null");
            #endregion

            //Apply reasoner and integrate inferred axioms
            if (reasoner != null)
                await reasoner.ApplyToOntologyAsync(ontology);

            //Export ontology to graph (with support for inferences and imports)
            RDFGraph graph = await ontology.ToRDFGraphAsync(true,true);

            //Apply query to graph and return results
            return await askQuery.ApplyToGraphAsync(graph);
        }

        /// <summary>
        /// Applies the given SPARQL CONSTRUCT query to the given ontology, contextually executing the given OWL reasoner for inference materialization
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<RDFConstructQueryResult> ApplyToOntologyAsync(this RDFConstructQuery constructQuery, OWLOntology ontology, OWLReasoner reasoner=null)
        {
            #region Guards
            if (constructQuery == null)
                throw new OWLException($"Cannot apply SPARQL CONSTRUCT query to ontology because given '{nameof(constructQuery)}' parameter is null");
            if (ontology == null)
                throw new OWLException($"Cannot apply SPARQL CONSTRUCT query to ontology because given '{nameof(ontology)}' parameter is null");
            #endregion

            //Apply reasoner and integrate inferred axioms
            if (reasoner != null)
                await reasoner.ApplyToOntologyAsync(ontology);

            //Export ontology to graph (with support for inferences and imports)
            RDFGraph graph = await ontology.ToRDFGraphAsync(true,true);

            //Apply query to graph and return results
            return await constructQuery.ApplyToGraphAsync(graph);
        }

        /// <summary>
        /// Applies the given SPARQL DESCRIBE query to the given ontology, contextually executing the given OWL reasoner for inference materialization
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<RDFDescribeQueryResult> ApplyToOntologyAsync(this RDFDescribeQuery describeQuery, OWLOntology ontology, OWLReasoner reasoner=null)
        {
            #region Guards
            if (describeQuery == null)
                throw new OWLException($"Cannot apply SPARQL DESCRIBE query to ontology because given '{nameof(describeQuery)}' parameter is null");
            if (ontology == null)
                throw new OWLException($"Cannot apply SPARQL DESCRIBE query to ontology because given '{nameof(ontology)}' parameter is null");
            #endregion

            //Apply reasoner and integrate inferred axioms
            if (reasoner != null)
                await reasoner.ApplyToOntologyAsync(ontology);

            //Export ontology to graph (with support for inferences and imports)
            RDFGraph graph = await ontology.ToRDFGraphAsync(true,true);

            //Apply query to graph and return results
            return await describeQuery.ApplyToGraphAsync(graph);
        }

        /// <summary>
        /// Applies the given SPARQL SELECT query to the given ontology, contextually executing the given OWL reasoner for inference materialization
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<RDFSelectQueryResult> ApplyToOntologyAsync(this RDFSelectQuery selectQuery, OWLOntology ontology, OWLReasoner reasoner=null)
        {
            #region Guards
            if (selectQuery == null)
                throw new OWLException($"Cannot apply SPARQL SELECT query to ontology because given '{nameof(selectQuery)}' parameter is null");
            if (ontology == null)
                throw new OWLException($"Cannot apply SPARQL SELECT query to ontology because given '{nameof(ontology)}' parameter is null");
            #endregion

            //Apply reasoner and integrate inferred axioms
            if (reasoner != null)
                await reasoner.ApplyToOntologyAsync(ontology);

            //Export ontology to graph (with support for inferences and imports)
            RDFGraph graph = await ontology.ToRDFGraphAsync(true,true);

            //Apply query to graph and return results
            return await selectQuery.ApplyToGraphAsync(graph);
        }
        #endregion
    }
}