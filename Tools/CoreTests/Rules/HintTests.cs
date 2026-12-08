using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    public class HintTests
    {
        [Fact]
        public void SolverReportsAContradiction()
        {
            CaseData c = Fixture.Case("nextdoor_medium_06");
            var clues = new System.Collections.Generic.List<ClueData>(c.Clues)
            {
                new ClueData { ClueId = "x", Parts = new[] { new CluePart { Type = "InRoom", Subject = "hank", Target = "5" } } }
            };
            Assert.False(Deducer.Solve(new Board(c), clues).Solved); // Hank cannot be in the Bedroom and the Lounge
        }

        [Fact]
        public void HintMayNotRepeatAClue()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01"); // clue c5: Nana was with Dot
            c.Hints = new[] { new ClueData { ClueId = "h1", Parts = new[] { new CluePart { Type = "WithPerson", Subject = "dot", Target = "nana" } } } };
            Assert.Contains(CaseValidator.Validate(c), e => e.Contains("repeats a clue"));
        }

        [Fact]
        public void RowAndColumnCountFromOne()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            var board = new Board(c);
            var row = new ClueData { Parts = new[] { new CluePart { Type = "InRow", Subject = "dot", Target = "1" } } };
            var col = new ClueData { Parts = new[] { new CluePart { Type = "InCol", Subject = "dot", Target = "4" } } };
            Assert.Equal("Dot was in row 2.", ClueText.Build(row, board, Lang.En, rich: false));
            Assert.Equal("Dot ở cột 5.", ClueText.Build(col, board, Lang.Vi, rich: false));
        }

        [Fact]
        public void RoomCornerIsTheRoomsCornerNotTheBoards()
        {
            var board = new Board(Fixture.Case("nextdoor_medium_06")); // Bedroom rows 0-1 cols 0-3, Hall rows 2-3 cols 2-5
            Assert.True(board.IsRoomCorner(new Pos(0, 0)));
            Assert.True(board.IsRoomCorner(new Pos(1, 3)));  // walls below and to the right
            Assert.True(board.IsRoomCorner(new Pos(2, 2)));  // Hall corner in the middle of the board
            Assert.False(board.IsRoomCorner(new Pos(0, 1))); // along the top edge only
            Assert.False(board.IsRoomCorner(new Pos(3, 3)));
        }

        [Fact]
        public void HardClueKindsHold()
        {
            CaseData c = Fixture.Case("nextdoor_medium_06");
            var board = new Board(c);
            var at = new Placement(board);
            CluePart Part(string type) => new CluePart { Type = type, Subject = "hank", Target = "" };
            at.Set("hank", new Pos(3, 4)); // Hall, nothing beside, not a corner
            Assert.True(ClueRules.Holds(Part("NoObjectBeside"), board, at, c.VictimId));
            Assert.True(ClueRules.Holds(Part("NotRoomCorner"), board, at, c.VictimId));
            at.Set("hank", new Pos(3, 3)); // beside the lamp at (2,3)
            Assert.False(ClueRules.Holds(Part("NoObjectBeside"), board, at, c.VictimId));
            at.Set("hank", new Pos(0, 1)); // beside the bed
            Assert.False(ClueRules.Holds(Part("RoomCorner"), board, at, c.VictimId));
        }

        [Fact]
        public void ThreePartClueReadsWithCommas()
        {
            CaseData c = Fixture.Case("nextdoor_medium_06");
            var board = new Board(c);
            var clue = new ClueData { Parts = new[]
            {
                new CluePart { Type = "NotBesideObject", Subject = "hank", Target = "fan" },
                new CluePart { Type = "Alone", Subject = "hank", Target = "" },
                new CluePart { Type = "NotRoomCorner", Subject = "hank", Target = "" },
            } };
            Assert.Equal("Hank was not beside any fan, was alone and was not in a corner of the room.", ClueText.Build(clue, board, Lang.En, rich: false));
            Assert.Equal("Hank không đứng cạnh quạt nào, ở một mình và không ở góc phòng.", ClueText.Build(clue, board, Lang.Vi, rich: false));
        }

        [Fact]
        public void HintsRevealInOrderAndUndoKeepsThem()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            var state = new PuzzleState(c);
            state.Apply(Tool.Place, new Pos(0, 0), "dot");
            Assert.Same(c.Hints[0], state.RevealHint());
            state.Undo();
            Assert.Equal(1, state.HintsShown);
            while (state.HasMoreHints) state.RevealHint();
            Assert.Null(state.RevealHint());
            Assert.Equal(c.Hints.Length, state.HintsShown);
        }

        [Fact]
        public void WalletSpendsAndAddsHints()
        {
            var save = new MemorySaveStore();
            var app = new AppServices(save, new SystemClock(), new OfflineAdService(), new OfflineStoreService(),
                new CaseLibrary(Array.Empty<StoryData>(), Array.Empty<CaseData>()));
            int changed = 0;
            app.Wallet.Changed += () => changed++;
            for (int i = 0; i < 3; i++) Assert.True(app.Wallet.TrySpendHint());
            Assert.False(app.Wallet.TrySpendHint());
            app.Wallet.AddHints(1);
            Assert.Equal(1, app.Wallet.Hints);
            Assert.Equal(4, changed);
            Assert.Equal(1, save.Saved.Hints);
        }
    }
}
