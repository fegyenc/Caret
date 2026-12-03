using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Typedown.WinUI.Services.Conversion;
using static Typedown.WinUI.Services.Conversion.PdfConverter;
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
        public void A_raised_mark_extracted_as_a_word_of_its_own_and_touching_the_note_still_marks_a_footnote()
        {
            // PdfPig can give the mark and the note's first word as two words; joined plainly they were "1This", not a mark
            WordBox Word(string text, double left, double right, double size, double baseline) =>
                new() { Text = text, Left = left, Right = right, Size = size, Baseline = baseline, Bottom = baseline, Top = baseline + size * 0.7 };
            var words = PdfConverter.MergeTouching(new List<WordBox>
            {
                Word("1", 56, 59.3, 6, 92), Word("This", 59.4, 74, 8, 90), Word("is", 76, 82, 8, 90), Word("a", 84, 88, 8, 90), Word("note.", 90, 108, 8, 90),
            });
            Assert.Equal("1 This", words[0].Text);
            Assert.True(words[0].LeadingMark);
            var note = new Line { Page = 1, Words = words, RelY = 0.11 };
            Assert.True(PdfConverter.StartsWithMark(note));

            // and the note leaves the flow: a sentence above it on its page, the text going on at the top of the next page
            var above = new Line { Page = 1, RelY = 0.3, Words = { Word("The", 56, 75, 10, 240), Word("sentence", 78, 118, 10, 240), Word("goes", 121, 145, 10, 240) } };
            var after = new Line { Page = 2, RelY = 0.9, Words = { Word("on", 56, 68, 10, 700), Word("here.", 71, 95, 10, 700) } };
            var lines = new List<Line> { above, note, after };
            var notes = PdfConverter.TakeFootnotes(lines, 10);
            Assert.Single(notes);
            Assert.Same(note, Assert.Single(notes[0].Lines));
            Assert.Equal(new[] { above, after }, lines);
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
            Assert.Equal(3, entries.Count);
            Assert.StartsWith("- [1] Ann Doe. Quiet things and how to count them. Journal of Made-up Studies", entries[0]);
            Assert.EndsWith("Proceedings of the Made-up Conference, 2021.", entries[1]);
        }
    }
}
