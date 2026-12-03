using System.Collections.Generic;
using System.Linq;
using Typedown.WinUI.Services.Conversion;
using static Typedown.WinUI.Services.Conversion.PdfConverter;
using Xunit;

namespace Caret.ConverterTests
{
    // The rules a scientific paper's lines go through (marks, scripts, footnotes, running text), each on a few made-up words:
    // no PDF is converted here. PdfPaperTests checks the same rules end to end on a made-up paper.
    public class PdfLineRulesTests
    {
        private static WordBox Word(string text, double left, double right, double size, double baseline) =>
            new() { Text = text, Left = left, Right = right, Size = size, Baseline = baseline, Bottom = baseline, Top = baseline + size * 0.7 };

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
            // the note's second line, with no mark of its own, is the same on every page too
            Line More(int page) => new() { Page = page, RelY = 0.09, Words = { Word("Appendix", 56, 90, 8, 80), Word("B", 93, 98, 8, 80), Word("too.", 101, 115, 8, 80) } };
            // and the page's footer is as small, a little under the notes: still a repeated footer, not a line of the note
            Line Footer(int page) => new() { Page = page, RelY = 0.065, Words = { Word("Made-up", 56, 90, 8, 65), Word("Journal", 93, 125, 8, 65) } };
            var lines = new List<Line>();
            for (var page = 1; page <= 3; page++) lines.AddRange(new[] { Note(page, page.ToString(), "See", "Appendix", "A."), More(page), Footer(page) });
            var repeated = PdfConverter.RepeatedEdgeText(lines, 3, 10);
            Assert.Equal("made-up journal", Assert.Single(repeated).Item1); // the footer only, not a line of the notes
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
