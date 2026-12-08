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
    // What ships: every case file, the string table and the stories file, read from Assets/_Project/Data.
    // These fail when the data is wrong; the other tests use the frozen copies in Fixtures and test the code.
    public class ShippedDataTests
    {
        [Theory]
        [MemberData(nameof(GameData.CaseIds), MemberType = typeof(GameData))]
        public void ShippedCasesAreValidWithOneSolution(string id)
        {
            Assert.Empty(CaseValidator.Validate(GameData.Case(id)));
        }

        [Theory]
        [MemberData(nameof(GameData.CaseIds), MemberType = typeof(GameData))]
        public void ShippedCasesAreReady(string id)
        {
            CaseReport r = CaseDoku.LevelGen.CaseReport.For(GameData.Case(id));
            Assert.True(r.Ready, r.Verdict);
            Assert.Single(r.Solutions);
            Assert.All(r.Lines, l => Assert.NotEqual(CheckLevel.Error, l.Level));
        }

        [Theory]
        [MemberData(nameof(GameData.CaseIds), MemberType = typeof(GameData))]
        public void CaseWriterMatchesSystemTextJson(string id)
        {
            CaseData c = GameData.Case(id);
            Assert.Equal(JsonSerializer.Serialize(c, CaseWriterTests.ToolOptions) + "\n", CaseWriter.Write(c));
        }

        [Theory]
        [MemberData(nameof(GameData.CaseIds), MemberType = typeof(GameData))]
        public void SolverSolvesEveryShippedCaseWithoutGuessing(string id)
        {
            CaseData c = GameData.Case(id);
            var board = new Board(c);
            DeduceResult r = Deducer.Solve(board, c.Clues);
            Assert.True(r.Solved);
            foreach (PlacementData p in c.Solution)
                if (p.CharacterId != c.VictimId)
                    Assert.Equal(new Pos(p.Row, p.Col), Assert.Single(r.Candidates[p.CharacterId]));
        }

        [Theory]
        [MemberData(nameof(GameData.CaseIds), MemberType = typeof(GameData))]
        public void PlannerGivesEveryoneButTheMurdererOneFact(string id)
        {
            CaseData c = GameData.Case(id);
            var hints = HintPlanner.Plan(c);
            foreach (SuspectData s in c.Suspects)
            {
                int about = hints.FindAll(h => h.Parts[0].Subject == s.CharacterId).Count;
                Assert.Equal(s.IsVictim || s.CharacterId == c.MurdererId ? 0 : 1, about);
            }
            c.Hints = hints.ToArray();
            Assert.Empty(CaseValidator.Validate(c)); // every fact true, murderer never named
        }

        // Any true new-kind fact added to a shipped case keeps the solver on the one answer (it never crosses out
        // the right cell).
        [Theory]
        [MemberData(nameof(GameData.CaseIds), MemberType = typeof(GameData))]
        public void TrueNewFactsNeverMisleadTheSolver(string id)
        {
            CaseData c = GameData.Case(id);
            var board = new Board(c);
            var sol = new Placement(board, c.Solution);
            var facts = new System.Collections.Generic.List<CluePart>();
            foreach (SuspectData x in c.Suspects)
            {
                if (x.IsVictim) continue;
                sol.TryGet(x.CharacterId, out Pos px);
                foreach (SuspectData y in c.Suspects)
                {
                    if (y == x) continue;
                    sol.TryGet(y.CharacterId, out Pos py);
                    facts.Add(NewClueTests.Part("RowOrder", x.CharacterId, y.CharacterId, px.Row < py.Row ? "Above" : "Below"));
                    facts.Add(NewClueTests.Part("ColOrder", x.CharacterId, y.CharacterId, px.Col < py.Col ? "Left" : "Right"));
                }
                facts.Add(NewClueTests.Part("Outdoors", x.CharacterId, board.IsOutdoors(px) ? "Outdoors" : "Indoors"));
                if (sol.CountInRoom(board.RoomOf(px)) == 2) facts.Add(NewClueTests.Part("WithOneOther", x.CharacterId));
            }
            foreach (RoomData room in board.Rooms)
                facts.Add(NewClueTests.Part("RoomCount", "", room.RoomId.ToString(), count: sol.CountInRoom(room.RoomId)));

            foreach (CluePart fact in facts)
            {
                var clues = new System.Collections.Generic.List<ClueData>(c.Clues) { new ClueData { ClueId = "new", Parts = new[] { fact } } };
                Assert.True(Deducer.Solve(board, clues).Solved, $"{fact.Type} {fact.Subject} {fact.Target} {fact.Axis}");
            }
        }

        [Fact]
        public void ShippedTableHasEveryRow()
        {
            var t = Strings.Parse(GameData.Text("Strings.csv"));
            foreach (var kv in t)
            {
                Assert.False(string.IsNullOrEmpty(kv.Value.en), kv.Key + " has no EN");
                Assert.False(string.IsNullOrEmpty(kv.Value.vi), kv.Key + " has no VI");
            }
        }

        [Fact]
        public void ShippedStoriesFileParses()
        {
            var list = JsonSerializer.Deserialize<StoryList>(GameData.Text("Stories.json"), new JsonSerializerOptions { IncludeFields = true });
            Assert.Equal("nextdoor", list.Stories[0].StoryId);
            Assert.All(list.Stories, s => Assert.False(string.IsNullOrEmpty(s.Name.vi)));
        }

        // Following the first case's guide step by step solves it: every chip is picked before its cell, every cell
        // the hand points at is free (no person, no X) and is that person's answer, and the last step submits a right
        // board. Every bubble has its words in the shipped table.
        [Fact]
        public void FirstCaseGuideSolvesTheCase()
        {
            CaseData c = GameData.Case(Guide.FirstCaseId);
            Guide guide = Guide.For(c);
            Assert.NotNull(guide);
            var state = new PuzzleState(c) { AutoMark = true };
            var answer = new System.Collections.Generic.Dictionary<string, Pos>();
            foreach (PlacementData s in c.Solution) answer[s.CharacterId] = new Pos(s.Row, s.Col);

            var table = Strings.Parse(GameData.Text("Strings.csv"));

            string selected = null;
            bool submitted = false;
            while (!guide.Done)
            {
                GuideStep step = guide.Current;
                Assert.True(table.ContainsKey(step.TextKey), step.TextKey + " missing");
                switch (step.Action)
                {
                    case GuideAction.Chip:
                        Assert.Contains(c.Suspects, s => s.CharacterId == step.Character && !s.IsVictim);
                        Assert.True(guide.ExpectsChip(step.Character));
                        Assert.False(state.IsPlaced(step.Character));
                        selected = step.Character;
                        break;
                    case GuideAction.Cell:
                        Assert.Equal(selected, step.Character);
                        Assert.True(guide.ExpectsCell(step.Cell, selected));
                        Assert.Null(state.PersonAt(step.Cell));
                        Assert.False(state.HasAutoMark(step.Cell));
                        Assert.Equal(answer[selected], step.Cell);
                        Assert.Equal(ActionResult.Done, state.Apply(Tool.Place, step.Cell, selected));
                        break;
                    case GuideAction.Submit:
                        Assert.True(state.AllPlaced);
                        Assert.Empty(state.Submit());
                        submitted = true;
                        break;
                    default:
                        if (step.Focus == GuideFocus.Clue)
                            Assert.Contains(c.Clues, clue => System.Linq.Enumerable.Contains(clue.Characters(c.VictimId), step.Character));
                        break;
                }
                guide.Advance();
            }
            Assert.True(submitted);
            Assert.Null(Guide.For(GameData.Case("nextdoor_easy_02")));
        }

        [Fact]
        public void EveryPurchaseNoticeHasItsStrings()
        {
            var table = Strings.Parse(GameData.Text("Strings.csv"));
            foreach (PurchaseOutcome outcome in Enum.GetValues(typeof(PurchaseOutcome)))
                foreach (PurchaseFailure reason in Enum.GetValues(typeof(PurchaseFailure)))
                {
                    var keys = PurchaseNotice.For(new PurchaseResult { Outcome = outcome, Reason = reason });
                    if (keys == null) continue;
                    Assert.True(table.ContainsKey(keys.Value.title), keys.Value.title);
                    Assert.True(table.ContainsKey(keys.Value.body), keys.Value.body);
                }
        }
    }
}
