using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using CaseDoku.LevelGen;
using Xunit;

namespace CaseDoku.Tests
{
    // The Level Editor's CHECK panel (LE01, LE03).
    public class CaseReportTests
    {
        [Fact]
        public void DroppingCluesShowsTwoSolutions()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            c.Clues = c.Clues.Take(2).ToArray(); // the victim clue and one more: many boards fit
            CaseReport r = CaseDoku.LevelGen.CaseReport.For(c);
            Assert.False(r.Ready);
            Assert.Equal(2, r.Solutions.Count);
            Assert.StartsWith("Not ready", r.Verdict);
        }

        [Fact]
        public void UnplacedPeopleAreCountedFirst()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            c.Solution = c.Solution.Take(2).ToArray();
            CaseReport r = CaseDoku.LevelGen.CaseReport.For(c);
            Assert.Equal(3, r.Unplaced);
            Assert.Contains("3 left", r.Verdict);
        }
    }
}
