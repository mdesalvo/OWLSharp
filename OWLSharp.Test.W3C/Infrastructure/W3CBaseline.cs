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
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace OWLSharp.Test.W3C;

/// <summary>
/// The checks of a suite that OWLSharp is known to fail, each with the reason.
/// </summary>
/// <remarks>A check is a test case run in one area: the same test case can pass its consistency check and fail its entailment check.</remarks>
internal sealed class W3CBaseline
{
    private readonly Dictionary<string, string> reasonsByCheckKey = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>
    /// Loads a baseline file made of "area test-IRI reason" lines.
    /// </summary>
    internal W3CBaseline(string baselinePath)
    {
        foreach (string line in File.ReadLines(baselinePath).Select(line => line.Trim()).Where(line => line.Length > 0 && !line.StartsWith('#')))
        {
            // Neither the area nor the IRI contains spaces: what follows the second one is the reason
            string[] fields = line.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
            reasonsByCheckKey[CheckKey(fields[0], fields[1])] = fields.Length > 2 ? fields[2] : "known failure";
        }
    }

    /// <summary>
    /// Stops a check before it runs when the baseline lists it with a code that starts with K, the checks that crash the test host.
    /// </summary>
    internal void AssertRunnable(string area, string testId)
    {
        // A stack overflow kills the whole test host and no handler can catch it: such a check is reported without running so that the others still run
        if (reasonsByCheckKey.TryGetValue(CheckKey(area, testId), out string reason) && reason.StartsWith('K'))
            Assert.Inconclusive(reason);
    }

    /// <summary>
    /// Settles a check against the baseline: failureMessage is null when the check passed.
    /// </summary>
    internal void Settle(string area, string testId, string failureMessage)
    {
        bool isKnownFailure = reasonsByCheckKey.TryGetValue(CheckKey(area, testId), out string reason);

        // A listed check that passes means the baseline is out of date: the entry must go so that the gain is locked in
        if (failureMessage == null && isKnownFailure)
            Assert.Fail($"{area} {testId} passes now: remove it from the baseline.");

        // A listed check that fails is the expected state: it is shown as inconclusive and carries its reason
        if (failureMessage != null && isKnownFailure)
            Assert.Inconclusive(reason);

        // An unlisted check that fails is a regression or a gap that nobody has triaged yet
        if (failureMessage != null)
            Assert.Fail(failureMessage);
    }

    /// <summary>
    /// Fails when the baseline lists a check that none of the given ones matches.
    /// </summary>
    internal void AssertNoStaleEntries(IEnumerable<(string Area, string TestId)> checks)
    {
        HashSet<string> checkKeys = new HashSet<string>(checks.Select(check => CheckKey(check.Area, check.TestId)), StringComparer.Ordinal);
        List<string> staleKeys = reasonsByCheckKey.Keys.Where(checkKey => !checkKeys.Contains(checkKey)).ToList();
        Assert.IsEmpty(staleKeys, "Stale baseline entries that match no check: " + string.Join(", ", staleKeys));
    }

    /// <summary>
    /// Names a check in the dictionary as the baseline line does, area first.
    /// </summary>
    private static string CheckKey(string area, string testId) => area + " " + testId;
}
