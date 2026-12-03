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
        public void Authors_set_side_by_side_are_one_item_each_with_their_e_mail_and_affiliation()
        {
            // it used to be "### Ann Doe Bob Roe Cy Poe", then a line of the three e-mails, then one of the three affiliations
            Assert.Contains("- Ann Doe, ann@example.org, Quiet Institute\n- Bob Roe, bob@example.org, Made-up University\n- Cy Poe, cy@example.org, Quiet Institute", markdown);
        }

        [Fact]
        public void A_display_formula_is_one_line_with_its_fraction_and_the_limits_of_its_sum()
        {
            // it used to come out as "s = y i (1)" between loose lines "1", "n", "N" and "i=1"
            Assert.Contains("The mean is the following sum of quiet things:\n\ns = 1/N ∑\\_{i=1}^{n} y_i (1)\n\nAfter the formula", markdown);
        }

        [Fact]
        public void A_drawn_chart_becomes_one_placeholder_with_its_caption_and_its_labels_leave_the_text()
        {
            // it used to come out as loose numbers and letters ("100", "50", "0 A B C D E F G H") before its caption
            Assert.Contains("The chart below counts quiet things in eight places.\n\n[" + PdfPaperSample.ChartCaption + "]\n\nAfter the chart", markdown);
            Assert.DoesNotContain("A B C D", markdown);
            Assert.DoesNotContain("\n100\n", markdown);
        }

        [Fact]
        public void A_heading_over_two_columns_without_a_rule_under_it_is_written_over_each_of_them()
        {
            // it used to be the first table row ("Name | x | y ...") under a heading of pieces, or "Group A" over one column only
            Assert.Contains("| Name | Group A x | Group A y | Group B x | Group B y |\n| --- | --- | --- | --- | --- |\n| North | 1 | 2 | 3 | 4 |", markdown);
        }

        [Fact]
        public void Rows_of_text_on_shaded_bands_stay_text()
        {
            for (var row = 1; row <= 6; row++) Assert.Contains($"Shaded row {row} says something quiet.", markdown);
            Assert.Single(markdown.Split('\n'), l => l.StartsWith("[Figure", StringComparison.Ordinal));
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

        private static WordBox Word(string text, double left, double right, double size, double baseline) =>
            new() { Text = text, Left = left, Right = right, Size = size, Baseline = baseline, Bottom = baseline, Top = baseline + size * 0.7 };

        [Fact]
        public void Small_letters_on_the_baseline_of_the_word_before_them_are_not_its_script()
        {
            // the line's baseline is that of its first words; "Kc" and the small "xy" after it both sit a little higher
            var words = PdfConverter.AttachScripts(new List<WordBox>
            {
                Word("a", 56, 62, 10, 100), Word("b", 66, 72, 10, 100), Word("Kc", 76, 90, 10, 103), Word("xy", 92, 100, 7, 103),
            });
            Assert.Equal(new[] { "a", "b", "Kc", "xy" }, words.Select(w => w.Text));
            // a raised "xy" after "K" on the line's baseline is still its exponent
            words = PdfConverter.AttachScripts(new List<WordBox> { Word("a", 56, 62, 10, 100), Word("K", 66, 73, 10, 100), Word("xy", 74, 82, 7, 103.5) });
            Assert.Equal(new[] { "a", "K^xy" }, words.Select(w => w.Text));
        }

        [Fact]
        public void Footnotes_alike_but_for_their_numbers_are_not_a_repeated_footer()
        {
            Line Note(int page, string mark, params string[] text) => new()
            {
                Page = page, RelY = 0.1,
                Words = new[] { Word(mark, 56, 60, 6, 92) }.Concat(text.Select((t, n) => Word(t, 62 + n * 30, 90 + n * 30, 8, 90))).ToList(),
            };
            Line Footer(int page) => new() { Page = page, RelY = 0.03, Words = { Word("Made-up", 56, 90, 8, 30), Word("Journal", 93, 125, 8, 30) } };
            var lines = new List<Line>();
            for (var page = 1; page <= 3; page++) lines.AddRange(new[] { Note(page, page.ToString(), "See", "Appendix", "A."), Footer(page) });
            var repeated = PdfConverter.RepeatedEdgeText(lines, 3, 10);
            Assert.Single(repeated); // the footer only
        }

        [Fact]
        public void A_footer_under_a_footnote_does_not_keep_the_note_in_the_text()
        {
            var above = new Line { Page = 1, RelY = 0.3, Words = { Word("The", 56, 75, 10, 240), Word("sentence", 78, 118, 10, 240), Word("goes", 121, 145, 10, 240) } };
            var note = new Line { Page = 1, RelY = 0.11, Words = { Word("*", 56, 60, 8, 90), Word("A", 62, 68, 8, 90), Word("note.", 70, 90, 8, 90) } };
            var footer = new Line { Page = 1, RelY = 0.03, Words = { Word("Draft", 56, 80, 10, 30), Word("for", 83, 95, 10, 30), Word("review", 98, 130, 10, 30) } };
            var after = new Line { Page = 2, RelY = 0.9, Words = { Word("on", 56, 68, 10, 700), Word("here.", 71, 95, 10, 700) } };
            var lines = new List<Line> { above, note, footer, after };
            var notes = PdfConverter.TakeFootnotes(lines, 10);
            Assert.Same(note, Assert.Single(Assert.Single(notes).Lines));
            Assert.Equal(new[] { above, footer, after }, lines);
        }

        [Fact]
        public void A_whole_note_in_one_word_with_its_mark_is_still_a_footnote()
        {
            var words = PdfConverter.MergeTouching(new List<WordBox> { Word("1", 56, 59.3, 6, 92), Word("Hi.", 59.4, 70, 8, 90) });
            var note = new Line { Page = 1, RelY = 0.11, Words = words };
            Assert.Equal("1 Hi.", Assert.Single(words).Text);
            var above = new Line { Page = 1, RelY = 0.3, Words = { Word("The", 56, 75, 10, 240), Word("sentence", 78, 118, 10, 240), Word("goes", 121, 145, 10, 240) } };
            var after = new Line { Page = 2, RelY = 0.9, Words = { Word("on", 56, 68, 10, 700), Word("here.", 71, 95, 10, 700) } };
            var lines = new List<Line> { above, note, after };
            Assert.Single(PdfConverter.TakeFootnotes(lines, 10));
            Assert.Equal(new[] { above, after }, lines);
        }
    }
}
