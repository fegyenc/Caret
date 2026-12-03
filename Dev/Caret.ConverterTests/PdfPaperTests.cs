using System;
using System.IO;
using System.Linq;
using Typedown.WinUI.Services.Conversion;
using Xunit;

namespace Caret.ConverterTests
{
    // Scientific papers (PdfPaperSample, a made-up two-column paper): what an arXiv paper lost or mixed up, each in its own test.
    public class PdfPaperTests : IDisposable
    {
        private readonly string work = TestPaths.NewTempFolder();
        private readonly string markdown;

        public PdfPaperTests()
        {
            var path = Path.Combine(work, "paper.pdf");
            File.WriteAllBytes(path, PdfPaperSample.Build());
            markdown = DocumentConverter.Convert(path, new ConversionOptions { ImageDirectory = Path.Combine(work, "images"), ImageLinkPrefix = "images" })
                .Markdown.Replace("\r\n", "\n");
        }

        public void Dispose() => Directory.Delete(work, true);

        [Fact]
        public void An_index_in_a_formula_stays_in_its_sentence_after_an_underscore()
        {
            // it used to fall onto a line of its own: "We ran it with = 0.5" and "LLM" somewhere else
            Assert.Contains("We ran it with T_LLM = 0.5 and found it quiet.", markdown);
        }

        [Fact]
        public void An_exponent_that_is_a_word_of_its_own_is_written_after_a_caret()
        {
            Assert.Contains("The similarity K^xy = 0.88 was high", markdown);
            Assert.DoesNotContain("K xy", markdown);
        }

        [Fact]
        public void A_footnote_at_the_bottom_of_a_column_does_not_break_the_sentence_and_comes_before_the_next_heading()
        {
            Assert.Contains("distorted by habit, mood and the weather", markdown);
            var note = markdown.IndexOf("\n\n\\* Corresponding author of this made-up paper.\n\n", StringComparison.Ordinal);
            Assert.True(note > markdown.IndexOf("careful conclusions.", StringComparison.Ordinal), markdown);
            Assert.True(note < markdown.IndexOf(" 2 Method\n", StringComparison.Ordinal), markdown);
        }

        [Fact]
        public void A_footnote_whose_raised_mark_touches_its_text_is_still_a_footnote()
        {
            // the mark and the first word used to become "2Second", which is not a mark, so the note stayed in the text
            Assert.Contains("\n\n2 Second note, its mark touching its text.\n\n", markdown);
            Assert.DoesNotContain("2Second", markdown);
        }

        [Fact]
        public void Running_headers_that_take_turns_between_odd_and_even_pages_are_left_out()
        {
            // the title is on the first page as the title, and nowhere else
            Assert.Single(markdown.Split('\n'), l => l.Contains(PdfPaperSample.Title, StringComparison.Ordinal));
            Assert.DoesNotContain(PdfPaperSample.Authors, markdown);
        }

        [Fact]
        public void Each_entry_of_a_numbered_reference_list_is_an_item_of_its_own()
        {
            var entries = markdown.Split('\n').Where(l => l.StartsWith("- [", StringComparison.Ordinal)).ToList();
            Assert.Equal(5, entries.Count);
            Assert.StartsWith("- [1] Ann Doe. Quiet things and how to count them. Journal of Made-up Studies", entries[0]);
            Assert.EndsWith("Proceedings of the Made-up Conference, 2021.", entries[1]);
            // a wrapped line whose gap lines up with the next entry's is not the first row of a table that swallows that entry
            Assert.StartsWith("- [4] Eve Loe. Counting in the dark. Made-up Letters, 7:1-9", entries[3]);
            Assert.StartsWith("- [5] Fay Hoe.", entries[4]);
            Assert.DoesNotContain("| [5]", markdown);
        }
    }
}
