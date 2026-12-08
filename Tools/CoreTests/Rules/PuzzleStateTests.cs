using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    public class PuzzleStateTests
    {
        private static PuzzleState NewGame() => new PuzzleState(Fixture.Case("nextdoor_easy_01"));

        [Fact]
        public void PlacingOnOwnCellTakesThePersonBackAndUndoRestoresThem()
        {
            PuzzleState s = NewGame();
            Assert.Equal(ActionResult.Nothing, s.TakeBack("bram"));
            s.Place("bram", new Pos(3, 0));
            Assert.Equal(ActionResult.Removed, s.Place("bram", new Pos(3, 0)));   // tap their own cell
            Assert.False(s.IsPlaced("bram"));
            s.Undo();
            Assert.Equal("bram", s.PersonAt(new Pos(3, 0)));
        }

        [Fact]
        public void TheVictimStartsOnTheBoardAndCannotBeMoved()
        {
            PuzzleState s = NewGame();
            var body = new Pos(2, 1); // nextdoor_easy_01 solution: Basil the postman
            Assert.Equal("basil", s.PersonAt(body));
            Assert.Equal(0, s.PlayerPlaced);
            Assert.Equal(ActionResult.Nothing, s.Place("basil", new Pos(0, 3)));
            Assert.Equal(ActionResult.Nothing, s.TakeBack("basil"));
            Assert.Equal(ActionResult.Nothing, s.Erase(body));
            Assert.Equal(ActionResult.Occupied, s.Place("dot", body));
            s.Place("dot", new Pos(0, 3));
            s.Undo();
            Assert.Equal("basil", s.PersonAt(body));
            Assert.False(s.CanUndo);
        }

        [Fact]
        public void PlacingOnABlockingObjectIsRefused()
        {
            PuzzleState s = NewGame();
            Assert.Equal(ActionResult.Blocked, s.Place("dot", new Pos(0, 2))); // fridge
            Assert.False(s.IsPlaced("dot"));
        }

        [Fact]
        public void PlacingOnAnOccupiedCellIsRefused()
        {
            PuzzleState s = NewGame();
            s.Place("dot", new Pos(0, 3));
            Assert.Equal(ActionResult.Occupied, s.Place("nana", new Pos(0, 3)));
        }

        [Fact]
        public void AutoMarkFollowsThePersonAndGoesWithThem()
        {
            PuzzleState s = NewGame();
            s.Place("dot", new Pos(0, 3));
            Assert.True(s.HasAutoMark(new Pos(0, 4)));   // same row
            Assert.True(s.HasAutoMark(new Pos(4, 3)));   // same column
            Assert.False(s.HasAutoMark(new Pos(0, 2)));  // fridge: blocked cells are never marked
            s.Erase(new Pos(0, 3));
            Assert.False(s.HasAutoMark(new Pos(0, 4)));
        }

        [Fact]
        public void ErasingABlankCellSaysSoAndChangesNothing()
        {
            PuzzleState s = NewGame();
            var blank = new Pos(4, 4);                                 // not in the victim's row or column
            Assert.True(s.IsBlank(blank));
            Assert.Equal(ActionResult.EmptyCell, s.Erase(blank));
            Assert.False(s.CanUndo);                                   // no undo step for a tap that did nothing

            s.ToggleMark(blank);                                       // the player's X: erased as usual
            Assert.False(s.IsBlank(blank));
            Assert.Equal(ActionResult.Done, s.Erase(blank));
            s.ToggleNote("dot", blank);                                // pencil notes: the same
            Assert.Equal(ActionResult.Done, s.Erase(blank));
            Assert.True(s.IsBlank(blank));

            Assert.Equal(ActionResult.Nothing, s.Erase(new Pos(0, 2))); // fridge: not a blank cell
            Assert.False(s.IsBlank(new Pos(0, 2)));
            s.Place("dot", new Pos(0, 3));
            Assert.False(s.IsBlank(new Pos(0, 4)));                    // auto X from dot's row
            Assert.Equal(ActionResult.Nothing, s.Erase(new Pos(0, 4)));
            Assert.Equal(ActionResult.Nothing, s.Apply(Tool.Eraser, new Pos(2, 1), "dot")); // the victim
        }

        [Fact]
        public void DraggingSomeoneOnTheBoardMovesThemOrSwapsWithAnotherSuspect()
        {
            PuzzleState s = NewGame();
            var a = new Pos(0, 3);
            var b = new Pos(4, 4);
            Assert.Equal(ActionResult.Nothing, s.Move("dot", b));          // not on the board yet
            s.Place("dot", a);
            Assert.Equal(ActionResult.Nothing, s.Move("dot", a));          // dropped where they stand
            Assert.Equal(ActionResult.Done, s.Move("dot", b));             // to a free cell
            Assert.Equal("dot", s.PersonAt(b));
            Assert.Null(s.PersonAt(a));

            s.Place("nana", a);
            Assert.Equal(ActionResult.Swapped, s.Move("dot", a));          // onto nana: they trade cells
            Assert.Equal("dot", s.PersonAt(a));
            Assert.Equal("nana", s.PersonAt(b));
            s.Undo();                                                      // one step back undoes the whole swap
            Assert.Equal("nana", s.PersonAt(a));
            Assert.Equal("dot", s.PersonAt(b));

            Assert.Equal(ActionResult.Occupied, s.Move("dot", new Pos(2, 1))); // the victim never moves
            Assert.Equal(ActionResult.Blocked, s.Move("dot", new Pos(0, 2)));  // fridge
            Assert.Equal(ActionResult.Nothing, s.Move("basil", a));            // nor can the victim be dragged
            Assert.Equal("basil", s.PersonAt(new Pos(2, 1)));
        }

        [Fact]
        public void UndoRestoresTheBoard()
        {
            PuzzleState s = NewGame();
            s.Place("dot", new Pos(0, 3));
            s.ToggleMark(new Pos(4, 4));
            s.Undo();
            Assert.False(s.HasMark(new Pos(4, 4)));
            Assert.True(s.IsPlaced("dot"));
            s.Undo();
            Assert.False(s.IsPlaced("dot"));
            Assert.False(s.CanUndo);
        }

        [Fact]
        public void PencilNotesToggle()
        {
            PuzzleState s = NewGame();
            s.ToggleNote("dot", new Pos(1, 1));
            s.ToggleNote("nana", new Pos(1, 1));
            Assert.Equal(new[] { "dot", "nana" }, s.NotesAt(new Pos(1, 1)));
            s.ToggleNote("dot", new Pos(1, 1));
            Assert.Equal(new[] { "nana" }, s.NotesAt(new Pos(1, 1)));
        }

        [Fact]
        public void NotesOfAPlacedPersonAreHiddenUntilTheyAreTakenBack()
        {
            PuzzleState s = NewGame();
            s.ToggleNote("dot", new Pos(1, 1));
            s.ToggleNote("nana", new Pos(1, 1));
            s.Place("dot", new Pos(0, 3));
            Assert.Equal(new[] { "nana" }, s.OpenNotesAt(new Pos(1, 1)));
            Assert.Equal(new[] { "dot", "nana" }, s.NotesAt(new Pos(1, 1))); // kept underneath
            s.TakeBack("dot");
            Assert.Equal(new[] { "dot", "nana" }, s.OpenNotesAt(new Pos(1, 1)));
        }

        [Fact]
        public void ASavedBoardComesBackAsItWas()
        {
            PuzzleState s = NewGame();
            s.Place("dot", new Pos(0, 3));
            s.ToggleMark(new Pos(4, 4));
            s.ToggleNote("nana", new Pos(1, 1));
            s.ToggleNote("dot", new Pos(1, 1)); // under nobody, hidden while Dot is placed
            s.RevealHint();
            SavedBoard saved = s.ToSaved(42f);
            Assert.Equal("nextdoor_easy_01", saved.CaseId);
            Assert.DoesNotContain(saved.People, p => p.CharacterId == s.VictimId);

            PuzzleState back = NewGame();
            back.Restore(saved);
            Assert.Equal(s.Placement.All.Count, back.Placement.All.Count);
            Assert.Equal("dot", back.PersonAt(new Pos(0, 3)));
            Assert.True(back.HasMark(new Pos(4, 4)));
            Assert.Equal(new[] { "nana", "dot" }, back.NotesAt(new Pos(1, 1)));
            Assert.Equal(1, back.HintsShown);
            Assert.False(back.CanUndo);
            Assert.Equal(42f, saved.Seconds);
        }

        [Fact]
        public void RestoreDropsWhatNoLongerFitsTheCase()
        {
            PuzzleState s = NewGame();
            var saved = new SavedBoard { CaseId = s.Case.CaseId, HintsShown = 99 };
            saved.People.Add(new PlacementData { CharacterId = "nobody", Row = 1, Col = 1 });
            saved.People.Add(new PlacementData { CharacterId = "dot", Row = 0, Col = 2 });   // fridge
            saved.People.Add(new PlacementData { CharacterId = "nana", Row = 9, Col = 9 });  // off the board
            saved.Marks.Add(new PlacementData { CharacterId = "", Row = -1, Col = 0 });
            saved.Notes.Add(new PlacementData { CharacterId = s.VictimId, Row = 1, Col = 1 });
            s.Restore(saved);
            Assert.Equal(0, s.PlayerPlaced);
            Assert.Empty(s.NotesAt(new Pos(1, 1)));
            Assert.Equal(s.HintCount, s.HintsShown);
        }
    }
}
