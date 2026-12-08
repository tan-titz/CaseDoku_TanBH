using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    public class StringsTests
    {
        private const string Csv = "key,en,vi\n# comment\na,Hello,Xin chào\nb,\"One, two\",\"Một, hai\"\nc,\"Say \"\"hi\"\"\",Chào\nf,Case {0},Vụ {0}\n";

        [Fact]
        public void ParsesQuotedFieldsAndSkipsComments()
        {
            var t = Strings.Parse(Csv);
            Assert.Equal(4, t.Count);
            Assert.Equal("One, two", t["b"].en);
            Assert.Equal("Say \"hi\"", t["c"].en);
        }

        [Fact]
        public void FollowsTheCurrentLanguage()
        {
            Strings.Load(Csv);
            try
            {
                Assert.Equal("Hello", Strings.Get("a"));
                Locale.Current = Lang.Vi;
                Assert.Equal("Xin chào", Strings.Get("a"));
                Assert.Equal("Vụ 3", Strings.Format("f", 3));
                Assert.Equal("[missing]", Strings.Get("missing"));
            }
            finally { Locale.Current = Lang.En; }
        }

        [Fact]
        public void AllTextJoinsOneLanguage()
        {
            Strings.Load(Csv);
            string vi = Strings.AllText(Lang.Vi);
            Assert.Contains("Xin chào", vi);
            Assert.DoesNotContain("Hello", vi);
        }
    }
}
