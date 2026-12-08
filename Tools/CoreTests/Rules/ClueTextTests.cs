using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    public class ClueTextTests
    {
        [Fact]
        public void CompoundClueDropsTheRepeatedSubject()
        {
            CaseData c = Fixture.Case("nextdoor_medium_11");
            var board = new Board(c);
            ClueData clue = Array.Find(c.Clues, x => x.ClueId == "c3");
            Assert.Equal("Lou was in the same column as a fridge and was in the Kitchen.",
                ClueText.Build(clue, board, Lang.En, rich: false));
        }

        [Fact]
        public void VictimClueInVietnamese()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            Assert.Equal("Basil ở riêng với một người.",
                ClueText.Build(c.Clues[0], new Board(c), Lang.Vi, rich: false));
        }

        // Cases that still use the shared victim say "the Victim"; a named victim needs no article.
        [Fact]
        public void SharedVictimKeepsTheArticle()
        {
            CaseData c = Fixture.Case("nextdoor_easy_11");
            ClueData clue = c.Clues.First(x => x.Parts[0].Kind == ClueType.VictimAlone);
            Assert.StartsWith("The Victim ", ClueText.Build(clue, new Board(c), Lang.En, rich: false));
            CaseData named = Fixture.Case("nextdoor_easy_02");
            ClueData own = named.Clues.First(x => x.Parts[0].Kind == ClueType.VictimAlone);
            Assert.Contains("Tilly", ClueText.Build(own, new Board(named), Lang.En, rich: false));
        }

        // A victim-only character can only be the victim, and the victim must be one.
        [Fact]
        public void VictimsAndSuspectsDoNotMix()
        {
            CaseData c = Fixture.Case("nextdoor_easy_02");
            c.Suspects[1].CharacterId = "ned";
            Assert.Contains(CaseValidator.Validate(c), e => e.Contains("can only be a victim"));
            CaseData d = Fixture.Case("nextdoor_easy_02");
            d.Suspects[0].CharacterId = "bram";
            Assert.Contains(CaseValidator.Validate(d), e => e.Contains("is a suspect, not a victim"));
        }
    }
}
