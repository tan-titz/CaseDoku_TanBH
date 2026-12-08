using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    public class CollectionTests
    {
        [Fact]
        public void SolvingUnlocksTheMurdererOnce()
        {
            var store = new ProgressStore(new MemorySaveStore());
            var collection = new CollectionService(store);
            CaseData c = Fixture.Case("nextdoor_easy_01");
            string murderer = CollectionService.MurdererOf(c);
            Assert.NotNull(murderer);
            Assert.NotEqual(c.VictimId, murderer);

            Assert.Equal(murderer, collection.Unlock(c));
            Assert.Null(collection.Unlock(c));         // already in the collection
            Assert.Equal(1, collection.Count);
            Assert.Equal("nextdoor", collection.Get(murderer).Story);
            Assert.Equal(19, collection.Total);         // every character but the victim
            Assert.Equal(1, collection.Number("bram"));
        }

        [Fact]
        public void CasesSolvedEarlierAreCaughtUpSilently()
        {
            var store = new ProgressStore(new MemorySaveStore());
            var collection = new CollectionService(store);
            collection.Catch(new[] { Fixture.Case("nextdoor_easy_01"), Fixture.Case("nextdoor_easy_02") });
            Assert.True(collection.Count >= 1);
            Assert.True(collection.Has(CollectionService.MurdererOf(Fixture.Case("nextdoor_easy_02"))));
        }
    }
}
