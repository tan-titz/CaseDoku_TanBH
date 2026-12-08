using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    // C22-C26 and the wordings of R07 (added 2026-11-10).
    public class NewClueTests
    {
        internal static CluePart Part(string type, string subject, string target = "", string axis = "", int count = 0, int say = 0) =>
            new CluePart { Type = type, Subject = subject, Target = target, Axis = axis, Count = count, Say = say };

        private static string En(CluePart p, Board b) => ClueText.Build(new ClueData { Parts = new[] { p } }, b, Lang.En, rich: false);
        private static string Vi(CluePart p, Board b) => ClueText.Build(new ClueData { Parts = new[] { p } }, b, Lang.Vi, rich: false);

        [Fact]
        public void NewKindsHold()
        {
            CaseData c = Fixture.Case("nextdoor_medium_06"); // Hall rows 2-3 cols 2-5
            var board = new Board(c);
            var at = new Placement(board);
            at.Set("hank", new Pos(2, 2));
            at.Set("dot", new Pos(3, 4));
            Assert.True(ClueRules.Holds(Part("RowOrder", "hank", "dot", "Above"), board, at, c.VictimId));
            Assert.False(ClueRules.Holds(Part("RowOrder", "hank", "dot", "Below"), board, at, c.VictimId));
            Assert.True(ClueRules.Holds(Part("ColOrder", "dot", "hank", "Right"), board, at, c.VictimId));
            Assert.Null(ClueRules.Holds(Part("ColOrder", "hank", "fizz", "Left"), board, at, c.VictimId)); // Fizz not placed yet
            Assert.True(ClueRules.Holds(Part("WithOneOther", "hank"), board, at, c.VictimId));
            Assert.True(ClueRules.Holds(Part("RoomCount", "", board.RoomOf(new Pos(2, 2)).ToString(), count: 2), board, at, c.VictimId));
            at.Set("fizz", new Pos(3, 5));
            Assert.False(ClueRules.Holds(Part("WithOneOther", "hank"), board, at, c.VictimId)); // three in the Hall now
            Assert.True(ClueRules.Holds(Part("Outdoors", "hank", "Indoors"), board, at, c.VictimId));
        }

        [Fact]
        public void OutdoorsFollowsTheFloor()
        {
            CaseData c = Fixture.Case("nextdoor_easy_08"); // Otto in the Courtyard
            var board = new Board(c);
            var at = new Placement(board, c.Solution);
            Assert.True(ClueRules.Holds(Part("Outdoors", "otto", "Outdoors"), board, at, c.VictimId));
            Assert.False(ClueRules.Holds(Part("Outdoors", "otto", "Indoors"), board, at, c.VictimId));
            Assert.True(ClueRules.Holds(Part("Outdoors", "lou", "Indoors"), board, at, c.VictimId));
        }

        // Each row: a shipped case that the solver can no longer finish without one clue, and a new-kind fact
        // that brings back exactly one answer the solver reaches step by step.
        [Theory]
        [InlineData("nextdoor_easy_02", "c1", "RowOrder", "lou", "gus", "Above", 0)]
        [InlineData("nextdoor_easy_01", "c3", "ColOrder", "fizz", "dot", "Left", 0)]
        [InlineData("nextdoor_easy_01", "c3", "RoomCount", "", "5", "", 1)]
        [InlineData("nextdoor_easy_08", "c2", "Outdoors", "otto", "Outdoors", "", 0)]
        [InlineData("nextdoor_easy_11", "c4", "WithOneOther", "otto", "", "", 0)]
        [InlineData("nextdoor_easy_13", "c5", "WithOneOther", "max", "", "", 0)]
        public void SolverUsesTheNewKinds(string id, string drop, string type, string subject, string target, string axis, int count)
        {
            CaseData c = Fixture.Case(id);
            var clues = new System.Collections.Generic.List<ClueData>(c.Clues);
            clues.RemoveAll(x => x.ClueId == drop);
            Assert.False(Deducer.Solve(new Board(c), clues).Solved);

            clues.Add(new ClueData { ClueId = "new", Parts = new[] { Part(type, subject, target, axis, count) } });
            c.Clues = clues.ToArray();
            var board = new Board(c);
            Assert.Equal(1, SolutionCounter.Count(board, 2, out _));
            DeduceResult r = Deducer.Solve(board, clues);
            Assert.True(r.Solved);
            foreach (PlacementData p in c.Solution)
                if (p.CharacterId != c.VictimId)
                    Assert.Equal(new Pos(p.Row, p.Col), Assert.Single(r.Candidates[p.CharacterId]));
        }

        [Fact]
        public void NewKindsRead()
        {
            var board = new Board(Fixture.Case("nextdoor_medium_06"));
            Assert.Equal("Hank was in a row above Dot.", En(Part("RowOrder", "hank", "dot", "Above"), board));
            Assert.Equal("Hank ở hàng phía dưới Dot.", Vi(Part("RowOrder", "hank", "dot", "Below"), board));
            Assert.Equal("Hank was in a column left of Dot.", En(Part("ColOrder", "hank", "dot", "Left"), board));
            Assert.Equal("Hank ở cột bên phải Dot.", Vi(Part("ColOrder", "hank", "dot", "Right"), board));
            Assert.Equal("Hank was outdoors.", En(Part("Outdoors", "hank", "Outdoors"), board));
            Assert.Equal("Hank ở trong nhà.", Vi(Part("Outdoors", "hank", "Indoors"), board));
            Assert.Equal("Hank was with exactly one other person.", En(Part("WithOneOther", "hank"), board));
            Assert.Equal("Hank ở cùng đúng một người khác.", Vi(Part("WithOneOther", "hank"), board));
        }

        [Fact]
        public void WordingsPickBySayAndWrap()
        {
            var board = new Board(Fixture.Case("nextdoor_medium_06"));
            Assert.Equal("Hank was higher up than Dot.", En(Part("RowOrder", "hank", "dot", "Above", say: 1), board));
            Assert.Equal("Hank was somewhere above Dot.", En(Part("RowOrder", "hank", "dot", "Above", say: 2), board));
            Assert.Equal("Hank was in a row above Dot.", En(Part("RowOrder", "hank", "dot", "Above", say: 3), board)); // wraps
            Assert.Equal("Hank was the only person in the room.", En(Part("Alone", "hank", say: 1), board));
            Assert.Equal("Hank là người duy nhất trong phòng.", Vi(Part("Alone", "hank", say: 1), board));
            Assert.Equal("Hank was in row 2.", En(Part("InRow", "hank", "1", say: 2), board)); // one wording only
            Assert.Equal("Hank and Dot were not in the same room.", En(Part("DifferentRooms", "hank", "dot", say: 1), board));
        }

        [Fact]
        public void ApartReadsAsASentenceAloneAndAPredicateInACompound()
        {
            var board = new Board(Fixture.Case("nextdoor_medium_06"));
            Assert.Equal("Hank and Dot were in different rooms.", En(Part("DifferentRooms", "hank", "dot"), board));
            var clue = new ClueData { Parts = new[] { Part("Alone", "hank"), Part("DifferentRooms", "hank", "dot", say: 1) } };
            Assert.Equal("Hank was alone and was in a different room from Dot.", ClueText.Build(clue, board, Lang.En, rich: false));
            Assert.Equal("Hank ở một mình và ở khác phòng với Dot.", ClueText.Build(clue, board, Lang.Vi, rich: false));
        }

        [Fact]
        public void ARoomHeadCountIsStruckOnlyWhenEveryoneIsPlaced()
        {
            CaseData c = Fixture.Case("nextdoor_medium_17"); // c7: the Laundry had 2 people
            var state = new PuzzleState(c);
            ClueData count = System.Array.Find(c.Clues, x => x.Parts[0].Kind == ClueType.RoomCount);
            Assert.False(state.IsClueDone(count));
            foreach (PlacementData p in c.Solution)
                if (p.CharacterId != c.VictimId) state.Apply(Tool.Place, new Pos(p.Row, p.Col), p.CharacterId);
            Assert.True(state.IsClueDone(count));
        }

        [Fact]
        public void TheVictimAfterAVerbTakesThe()
        {
            var board = new Board(Fixture.Case("nextdoor_medium_06"));
            Assert.Equal("Hank was in a row above the Victim.", En(Part("RowOrder", "hank", "victim", "Above"), board));
            Assert.Equal("Hank ở hàng phía trên Nạn nhân.", Vi(Part("RowOrder", "hank", "victim", "Above"), board));
        }

        [Fact]
        public void RoomCountReadsAsNobodyOrExactlyN()
        {
            CaseData c = Fixture.Case("nextdoor_medium_06");
            var board = new Board(c);
            string hall = board.RoomOf(new Pos(2, 2)).ToString();
            string name = board.Room(int.Parse(hall)).Name.en;
            Assert.Equal($"The {name} was empty.", En(Part("RoomCount", "", hall, say: 1), board));
            Assert.Equal($"There were exactly 2 people in the {name}.", En(Part("RoomCount", "", hall, count: 2, say: 1), board));
            Assert.Equal($"Exactly 1 person was in the {name}.", En(Part("RoomCount", "", hall, count: 1, say: 2), board));
        }

        [Fact]
        public void ValidatorFlagsAWrongAxisOrTarget()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            c.Hints = new[]
            {
                new ClueData { ClueId = "h1", Parts = new[] { Part("RowOrder", "dot", "nana", "Left") } },
                new ClueData { ClueId = "h2", Parts = new[] { Part("ColOrder", "dot", "nobody", "Left") } },
                new ClueData { ClueId = "h3", Parts = new[] { Part("Outdoors", "dot", "Garden") } },
            };
            var errors = CaseValidator.Validate(c);
            Assert.Contains(errors, e => e.StartsWith("h1") && e.Contains("Above or Below"));
            Assert.Contains(errors, e => e.StartsWith("h2") && e.Contains("another person"));
            Assert.Contains(errors, e => e.StartsWith("h3") && e.Contains("Outdoors or Indoors"));
        }
    }
}
