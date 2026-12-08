using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    // The Level Editor saves with CaseWriter; the command-line tools with System.Text.Json. Both must write the same bytes.
    public class CaseWriterTests
    {
        internal static readonly JsonSerializerOptions ToolOptions = new JsonSerializerOptions
        {
            IncludeFields = true,
            WriteIndented = true,
            IndentSize = 1,
            IgnoreReadOnlyProperties = true,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        [Fact]
        public void OddTextAndEmptyListsMatchToo()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            c.Teaser = new LocText("A \"quoted\" line\\ with\ttab\nand \u0001 é ồ <b>&</b>", "");
            c.Hints = new ClueData[0];
            c.Clues[0].TextOverride = new LocText();
            Assert.Equal(JsonSerializer.Serialize(c, ToolOptions) + "\n", CaseWriter.Write(c));
        }

        [Fact]
        public void ReadThenWriteKeepsACurrentFileByteForByte()
        {
            string path = Fixture.Path("nextdoor_hard_08"); // written after Say was added
            string text = File.ReadAllText(path);
            CaseData c = JsonSerializer.Deserialize<CaseData>(text, new JsonSerializerOptions { IncludeFields = true });
            Assert.Equal(text.Replace("\r\n", "\n"), CaseWriter.Write(c, "\n"));
        }
    }
}
