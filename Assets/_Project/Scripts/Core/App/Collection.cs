using System;
using System.Collections.Generic;

namespace CaseDoku.Core
{
    // One card in the suspect collection: who, and the story whose case unlocked it ("daily" for a Daily).
    [Serializable]
    public class CollectedSuspect
    {
        public string Id;
        public string Story;
    }

    // Suspect collection (tab Nội dung N34; S16, S22): solving a case unlocks the card of its murderer, once.
    // Every character but the victims has a card, numbered in Catalog.CharacterList order.
    public sealed class CollectionService
    {
        private readonly ProgressStore _store;

        public CollectionService(ProgressStore store) { _store = store; }

        private List<CollectedSuspect> Cards => _store.Data.Collection;

        public int Count => Cards.Count;

        public IEnumerable<CharacterInfo> All
        {
            get
            {
                foreach (CharacterInfo c in Catalog.CharacterList)
                    if (!c.VictimOnly) yield return c;
            }
        }

        public int Total
        {
            get
            {
                int n = 0;
                foreach (CharacterInfo _ in All) n++;
                return n;
            }
        }

        // Card number, 1-based, as printed on the card ("NO. 0007").
        public int Number(string id)
        {
            int n = 0;
            foreach (CharacterInfo c in All)
            {
                n++;
                if (c.Id == id) return n;
            }
            return 0;
        }

        public CollectedSuspect Get(string id) => Cards.Find(c => c.Id == id);
        public bool Has(string id) => Get(id) != null;

        // The most recent card, or null.
        public CollectedSuspect Latest => Cards.Count > 0 ? Cards[Cards.Count - 1] : null;

        public static string MurdererOf(CaseData c)
        {
            var board = new Board(c);
            return SubmitChecker.FindMurderer(board, new Placement(board, c.Solution), c.VictimId);
        }

        // Unlocks the murderer of a solved case; returns their id when the card is new, otherwise null.
        public string Unlock(CaseData c)
        {
            string id = Add(c);
            if (id != null) _store.Save();
            return id;
        }

        // Cards for cases solved before the collection existed (story cases only: Daily ids are not kept). No popups.
        public void Catch(IEnumerable<CaseData> solved)
        {
            bool any = false;
            foreach (CaseData c in solved) any |= Add(c) != null;
            if (any) _store.Save();
        }

        private string Add(CaseData c)
        {
            string id = MurdererOf(c);
            if (id == null || id == c.VictimId || Has(id) || !Catalog.Characters.ContainsKey(id)) return null;
            Cards.Add(new CollectedSuspect { Id = id, Story = c.StoryId });
            return id;
        }
    }
}
