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
    // The Level Editor's Suggest: true facts about a person, and a clue set for a hand-drawn board.
    public class SuggestTests
    {
        [Theory]
        [InlineData("nextdoor_easy_01")]
        [InlineData("nextdoor_medium_04")]
        [InlineData("nextdoor_hard_08")]
        public void EveryFactIsTrue(string id)
        {
            CaseData c = Fixture.Case(id);
            var board = new Board(c);
            var at = new Placement(board, c.Solution);
            foreach (SuspectData s in c.Suspects)
            {
                var facts = CaseDoku.LevelGen.Generator.Facts(board, at, s.CharacterId);
                Assert.NotEmpty(facts);
                foreach (CluePart f in facts)
                    Assert.True(ClueRules.Holds(f, board, at, c.VictimId) == true, $"{s.CharacterId}: {f.Type} {f.Target} {f.Axis}");
            }
        }

        [Theory]
        [InlineData("nextdoor_easy_02")]
        [InlineData("nextdoor_medium_12")]
        [InlineData("nextdoor_hard_12")]
        public void WriteCluesGivesAValidCaseForTheDrawnBoard(string id)
        {
            CaseData c = Fixture.Case(id);
            c.Clues = new ClueData[0];
            c.Hints = new ClueData[0];
            var r = CaseDoku.LevelGen.Generator.WriteClues(c, new Random(7));
            Assert.NotNull(r);
            Assert.Equal(c.Teaser.en, r.Case.Teaser.en);
            Assert.Same(c.Solution, r.Case.Solution);
            Assert.Empty(CaseValidator.Validate(r.Case));
        }
    }
}
