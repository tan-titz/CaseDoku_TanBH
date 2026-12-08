using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    public class RulesTests
    {
        [Fact]
        public void SolutionPassesSubmitAndNamesTheMurderer()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            var board = new Board(c);
            var solution = new Placement(board, c.Solution);
            Assert.Empty(SubmitChecker.Check(board, solution));
            Assert.Equal("bram", SubmitChecker.FindMurderer(board, solution, c.VictimId));
        }

        [Fact]
        public void TwoPeopleInOneRowBreaksTheRowRule()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            var board = new Board(c);
            var p = new Placement(board, c.Solution);
            p.Set("dot", new Pos(1, 3)); // same row as Nana
            Assert.Contains(SubmitChecker.Check(board, p), v => v.Kind == RuleKind.OneInEachRow);
        }
    }
}
