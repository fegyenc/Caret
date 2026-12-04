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

        // --- Display formulas ---

        private static WordBox M(WordBox w)
        {
            w.IsMath = true;
            return w;
        }

        private static Line Row(params WordBox[] words) => new() { Page = 1, Words = words.ToList() };

        [Fact]
        public void A_second_numbered_formula_right_under_the_first_is_a_formula_of_its_own()
        {
            var lines = PdfConverter.JoinEquations(new List<Line>
            {
                Row(M(Word("x", 100, 106, 10, 100)), Word("=", 110, 116, 10, 100), Word("1", 120, 126, 10, 100), Word("(1)", 130, 142, 10, 100)),
                Row(M(Word("y", 100, 106, 10, 86)), Word("=", 110, 116, 10, 86), Word("2", 120, 126, 10, 86), Word("(2)", 130, 142, 10, 86)),
            });
            Assert.Equal(new[] { "x = 1 (1)", "y = 2 (2)" }, lines.Select(l => l.Text));
        }

        [Fact]
        public void A_line_of_prose_that_ends_a_sentence_under_a_formula_stays_prose()
        {
            var lines = PdfConverter.JoinEquations(new List<Line>
            {
                Row(M(Word("s", 80, 86, 10, 100)), Word("=", 90, 96, 10, 100), Word("∑", 100, 112, 14, 97), M(Word("y", 116, 122, 10, 100)), Word("(1)", 300, 312, 10, 100)),
                Row(Word("as", 60, 70, 10, 86), M(Word("x", 73, 79, 10, 86)), Word("→", 82, 92, 10, 86), Word("0.", 95, 103, 10, 86)),
            });
            Assert.Equal(2, lines.Count);
            Assert.Equal("as x → 0.", lines[1].Text);

            // nor when the formula's letters are larger than the text, so that the prose is small beside them
            lines = PdfConverter.JoinEquations(new List<Line>
            {
                Row(M(Word("s", 80, 87, 12, 100)), Word("=", 90, 97, 12, 100), Word("∑", 100, 114, 16, 97), M(Word("y", 118, 125, 12, 100)), Word("(1)", 300, 314, 12, 100)),
                Row(Word("as", 60, 70, 10, 86), M(Word("x", 73, 79, 10, 86)), Word("→", 82, 92, 10, 86), Word("0.", 95, 103, 10, 86)),
            });
            Assert.Equal(2, lines.Count);
            Assert.Equal("as x → 0.", lines[1].Text);

            // nor when it is moved under the sum: a limit stands under the sign itself, not four words across it
            lines = PdfConverter.JoinEquations(new List<Line>
            {
                Row(M(Word("s", 80, 87, 12, 100)), Word("=", 90, 97, 12, 100), Word("∑", 100, 114, 16, 97), M(Word("y", 118, 125, 12, 100)), Word("(1)", 300, 314, 12, 100)),
                Row(Word("as", 80, 90, 10, 86), M(Word("x", 93, 99, 10, 86)), Word("→", 102, 112, 10, 86), Word("0.", 115, 123, 10, 86)),
            });
            Assert.Equal(2, lines.Count);

            // while a real limit that ends in a full stop, small and right under the sign, is the sum's
            lines = PdfConverter.JoinEquations(new List<Line>
            {
                Row(M(Word("s", 80, 86, 10, 100)), Word("=", 90, 96, 10, 100), Word("∑", 100, 112, 14, 97), M(Word("y", 116, 122, 10, 100)), Word("(1)", 300, 312, 10, 100)),
                Row(M(Word("i∈I.", 99, 113, 7, 88))),
            });
            Assert.Contains("∑_{i∈I.}", Assert.Single(lines).Text);
        }

        [Fact]
        public void An_index_stacked_under_an_exponent_is_the_same_word_s_and_written_first()
        {
            // "sim" with "xy" raised and "s" lowered under it: the index starts where the exponent starts, left of where it ends
            var words = PdfConverter.AttachScripts(new List<WordBox>
            {
                Word("KS", 100, 114, 9, 576.5), M(Word("sim", 117, 129.6, 9, 576.5)), M(Word("xy", 129.5, 137.3, 6.6, 581.2)), M(Word("s", 129.5, 132.1, 6.6, 574.7)),
                Word("=", 141, 146, 9, 576.5),
            });
            Assert.Equal(new[] { "KS", "sim_s^{xy}", "=" }, words.Select(w => w.Text));
        }

        [Fact]
        public void An_exponent_in_pieces_around_a_stacked_index_stays_one_exponent()
        {
            // the pieces extracted one by one: raised x, lowered s under it, raised y; the exponent stays one run around the index
            var words = PdfConverter.AttachScripts(new List<WordBox>
            {
                Word("KS", 100, 114, 9, 576.5), M(Word("sim", 117, 129.6, 9, 576.5)), M(Word("x", 129.5, 133, 6.6, 581.2)), M(Word("s", 130, 132.6, 6.6, 574.7)),
                M(Word("y", 133.1, 135.7, 6.6, 581.2)), Word("=", 141, 146, 9, 576.5),
            });
            Assert.Equal(new[] { "KS", "sim_s^xy", "=" }, words.Select(w => w.Text));
        }

        [Fact]
        public void A_stacked_index_that_goes_on_past_the_exponent_stays_one_index_before_it()
        {
            var words = PdfConverter.AttachScripts(new List<WordBox>
            {
                Word("KS", 100, 114, 9, 576.5), M(Word("sim", 117, 129.6, 9, 576.5)), M(Word("x", 129.5, 133, 6.6, 581.2)), M(Word("s", 130, 132.6, 6.6, 574.7)),
                M(Word("t", 133.1, 135.7, 6.6, 574.7)), Word("=", 141, 146, 9, 576.5),
            });
            Assert.Equal(new[] { "KS", "sim_st^x", "=" }, words.Select(w => w.Text));
        }

        [Fact]
        public void An_exponent_goes_on_behind_an_index_that_grew_wider_than_it()
        {
            // x raised, s stacked under it, "tu" going on with the index past the x, then y at the exponent's height under "tu"'s span
            var words = PdfConverter.AttachScripts(new List<WordBox>
            {
                Word("KS", 100, 114, 9, 100), M(Word("sim", 117, 129.6, 9, 100)), M(Word("x", 129.5, 133, 6.6, 104.7)), M(Word("s", 130, 132.6, 6.6, 98.2)),
                M(Word("tu", 133.1, 138.3, 6.6, 98.2)), M(Word("y", 133.2, 135.8, 6.6, 104.7)), Word("=", 141, 146, 9, 100),
            });
            Assert.Equal(new[] { "KS", "sim_{stu}^xy", "=" }, words.Select(w => w.Text));
        }

        [Fact]
        public void An_exponent_stacked_over_an_index_written_by_an_earlier_pass_goes_after_it()
        {
            var words = PdfConverter.AttachScripts(new List<WordBox> { Word("a", 100, 106, 9, 576.5), M(Word("p_s", 117, 126, 9, 576.5)), M(Word("x", 121.5, 124.5, 6.6, 581.2)) });
            Assert.Equal(new[] { "a", "p_s^x" }, words.Select(w => w.Text));
        }

        [Fact]
        public void A_sup_on_a_line_of_its_own_beside_its_formula_gets_its_limit_and_keeps_the_pieces_it_does_not_own()
        {
            // text of the other column at the same height left "sup" and an index of "F" out of the formula's line, on a line of their own
            var lines = PdfConverter.JoinEquations(new List<Line>
            {
                Row(Word("KS", 100, 114, 9, 576.5), Word("=", 141, 146, 9, 576.5), Word("1", 149, 152, 9, 576.5), Word("−", 155, 160, 9, 576.5),
                    M(Word("|F^x", 186, 196, 9, 576.5)), Word("(r)|.", 198, 214, 9, 576.5), Word("(3)", 285, 294, 9, 576.5)),
                Row(Word("sup", 167, 179, 9, 576.5), M(Word("s", 191.8, 194.4, 6.6, 574.2))),
                Row(M(Word("r=1,...,5", 162, 183.3, 6.6, 568.8))),
            });
            var formula = Assert.Single(lines).Text;
            Assert.Contains("sup_{r=1,...,5} |F_s^x", formula);

            // a limit and a fraction's parts on such a line stay a limit and a fraction: "w,b" under "min", 2 over 2
            lines = PdfConverter.JoinEquations(new List<Line>
            {
                Row(Word("=", 213.8, 219.4, 10.9, 502.5), Word("min", 240.2, 258.1, 10.9, 502.5), Word("−", 295.4, 301, 10.9, 502.5),
                    M(Word("b1", 348.8, 359.3, 10.9, 502.5)), Word("(1)", 519.8, 532.7, 10.9, 502.5)),
                Row(Word("arg", 223.1, 237.9, 10.9, 502.5), M(Word("w,b", 242.9, 255.3, 7.3, 495.3)), M(Word("y", 264.8, 270, 10.9, 502.5)),
                    Word("2", 365.3, 369, 8, 508.7), Word("2", 365.3, 369, 8, 498.3)),
            });
            formula = Assert.Single(lines).Text;
            Assert.Contains("arg min_{w,b} y", formula);
            Assert.Contains("b1 2/2", formula);
        }

        [Fact]
        public void A_limit_that_ends_in_a_full_stop_under_a_sup_on_a_line_of_its_own_is_the_sup_s()
        {
            var lines = PdfConverter.JoinEquations(new List<Line>
            {
                Row(M(Word("s", 80, 86, 10, 100)), Word("=", 90, 96, 10, 100), M(Word("y", 140, 146, 10, 100)), Word("(1)", 300, 312, 10, 100)),
                Row(Word("sup", 120, 132, 10, 100)),
                Row(M(Word("r∈R.", 120, 132, 7, 92))),
            });
            Assert.Contains("sup_{r∈R.} y", Assert.Single(lines).Text);

            // but a sup in a line of prose beside the formula (too many words to be a part of it) takes no limit: the line under it stays
            lines = PdfConverter.JoinEquations(new List<Line>
            {
                Row(new[] { Word("sup", 120, 132, 10, 100) }.Concat(Enumerable.Range(0, 8).Select(k => Word("word", 150 + k * 18, 166 + k * 18, 10, 100))).ToArray()),
                Row(M(Word("s", 80, 86, 10, 100)), Word("=", 90, 96, 10, 100), M(Word("y", 140, 146, 10, 100)), Word("(1)", 300, 312, 10, 100)),
                Row(M(Word("r∈R.", 120, 132, 7, 92))),
            });
            Assert.Equal(3, lines.Count);
            Assert.Equal("r∈R.", lines[2].Text);
        }

        [Fact]
        public void A_word_whose_exponent_was_put_together_before_goes_on_with_it_around_a_stacked_index()
        {
            // "p^x" made by Box from its letters, the exponent at 104.7; an index s stacked under it, then y at the exponent's height
            var p = M(Word("p^x", 117, 125, 9, 100));
            p.Scripts = new Scripts { Base = "p", Exponent = new ScriptRun { Raw = "x", Baseline = 104.7, Text = "^x" }, LastDir = 1 };
            var words = PdfConverter.AttachScripts(new List<WordBox>
            {
                Word("a", 100, 106, 9, 100), p, M(Word("s", 122, 124.6, 6.6, 98.2)), M(Word("y", 125.1, 127.7, 6.6, 104.7)), Word("=", 133, 138, 9, 100),
            });
            Assert.Equal(new[] { "a", "p_s^xy", "=" }, words.Select(w => w.Text));
        }

        [Fact]
        public void The_indexes_and_exponents_between_a_fraction_s_lines_go_back_to_its_letters()
        {
            // the index s of each p in the numerator and the exponent y of the second p under the bar sit between the lines, near
            // enough to the formula's own line that it took them
            var lines = PdfConverter.JoinEquations(new List<Line>
            {
                Row(M(Word("p^x", 172.7, 181.6, 9, 420.7)), Word("·", 185.4, 186.4, 9, 420.7), M(Word("p^y", 189, 198.6, 9, 420.7))),
                Row(M(Word("C_s^xy", 144.9, 158.6, 9, 414.4)), Word("=", 162.5, 167.1, 9, 414.4), M(Word("s", 178.1, 180.7, 6.6, 418.5)),
                    M(Word("y", 194.3, 197.9, 6.6, 412.1)), M(Word("s", 194.5, 197.1, 6.6, 419)), Word("(4)", 285.5, 294.2, 9, 414.4)),
                Row(M(Word("|p_s^x", 171.9, 182.3, 9, 407.4)), M(Word("||p_s", 184.4, 196.4, 9, 407.4)), Word("|", 199.7, 200.2, 9, 407.4)),
            });
            Assert.Equal("C_s^xy = (p_s^x · p_s^y)/(|p_s^x ||p_s^y |) (4)", Assert.Single(lines).Text);
        }

        [Fact]
        public void Each_part_under_two_fractions_side_by_side_goes_with_the_part_above_it()
        {
            // the second denominator reaches a little under the first numerator: it still belongs to the second
            var lines = PdfConverter.JoinEquations(new List<Line>
            {
                Row(Word("1", 100, 104, 7, 106), Word("2", 111, 115, 7, 106)),
                Row(M(Word("s", 80, 86, 10, 100)), Word("=", 88, 94, 10, 100), M(Word("z", 125, 131, 10, 100)), Word("(1)", 300, 312, 10, 100)),
                Row(M(Word("p", 99, 104, 7, 93)), M(Word("qr", 106, 120, 7, 93))),
            });
            var formula = Assert.Single(lines).Text;
            Assert.Contains("1/p", formula);
            Assert.Contains("2/qr", formula);
        }

        [Fact]
        public void A_formula_numbered_and_with_a_relation_is_numbered_in_any_font()
        {
            // set in an ordinary font: no maths letters, the "=" says it is a formula
            Assert.True(PdfConverter.IsNumberedEquation(new List<WordBox> { Word("x", 100, 106, 10, 100), Word("=", 110, 116, 10, 100), Word("2", 120, 126, 10, 100), Word("(1)", 300, 312, 10, 100) }));
            Assert.False(PdfConverter.IsNumberedEquation(new List<WordBox> { Word("as", 100, 110, 10, 100), Word("in", 113, 120, 10, 100), Word("(2)", 123, 135, 10, 100) }));
        }

        [Fact]
        public void Variation_selectors_go_after_a_maths_sign_only()
        {
            Assert.Equal("∑", PdfConverter.StripSignVariants("∑︁"));
            Assert.Equal("♥︎", PdfConverter.StripSignVariants("♥︎"));
        }

        // --- Figures ---

        [Fact]
        public void A_figure_s_caption_joins_a_placeholder_of_its_own_page_only()
        {
            // page 2 ends with a figure without a caption; page 3 starts with the caption of the figure under it
            var blocks = new List<string> { "[Figure]", "Figure 3: Quiet things by season.", "[Figure]" };
            var pages = new List<int> { 2, 3, 3 };
            PdfConverter.JoinFigureCaptions(blocks, pages);
            Assert.Equal(new[] { "[Figure]", "[Figure 3: Quiet things by season.]" }, blocks);
            Assert.Equal(new[] { 2, 3 }, pages);
        }

        [Fact]
        public void A_figure_that_goes_on_over_a_page_is_one_placeholder_with_its_caption_above_or_under_it()
        {
            // the caption above the figure on page 2, the figure going on at the top of page 3
            var blocks = new List<string> { "Figure 2: Chart.", "[Figure]", "[Figure]", "After it." };
            var pages = new List<int> { 2, 2, 3, 3 };
            PdfConverter.JoinFigureCaptions(blocks, pages);
            Assert.Equal(new[] { "[Figure 2: Chart.]", "After it." }, blocks);
            // the caption under the figure's last part, on the last of its pages
            blocks = new List<string> { "Before it.", "[Figure]", "[Figure]", "[Figure]", "Figure 3: A long chart." };
            pages = new List<int> { 4, 4, 5, 6, 6 };
            PdfConverter.JoinFigureCaptions(blocks, pages);
            Assert.Equal(new[] { "Before it.", "[Figure 3: A long chart.]" }, blocks);
            Assert.Equal(new[] { 4, 6 }, pages);
        }

        [Fact]
        public void A_short_sentence_and_a_lettered_caption_inside_a_chart_stay()
        {
            var words = new List<WordBox>();
            void Text(double left, double baseline, double size, params string[] ws)
            {
                foreach (var w in ws)
                {
                    words.Add(Word(w, left, left + w.Length * size * 0.5, size, baseline));
                    left += w.Length * size * 0.5 + size * 0.3;
                }
            }
            // the page's text, around the chart, sets the size of the body
            Text(56, 420, 10, "The", "page", "goes", "on", "about", "quiet", "things", "and", "how", "they", "are", "counted", "in", "every", "season", "of", "the", "year.");
            // the chart (100..300 by 100..250): its numbers, its labels, a sentence and its caption, all small
            foreach (var (n, y) in new[] { ("0", 120.0), ("25", 140.0), ("50", 160.0), ("75", 180.0), ("100", 240.0) }) Text(102, y, 7, n);
            Text(150, 104, 7, "North", "region", "A", "B", "C", "D");
            Text(150, 200, 7, "The", "model", "did", "not", "converge.");
            Text(150, 230, 7, "Fig.", "2a:", "Trial", "results.");
            var (gone, _) = PdfConverter.FigureWords(words, 100, 100, 300, 250);
            Assert.NotNull(gone);
            Assert.Contains(gone, w => w.Text == "North");
            Assert.DoesNotContain(gone, w => w.Text is "converge." or "model" or "2a:" or "results.");
        }

        // --- Tables ---

        [Fact]
        public void Two_close_column_headings_each_over_its_own_column_are_not_one_heading_over_both()
        {
            var words = new List<WordBox>
            {
                // upper heading row: "Early count" over the first column, "Late count" over the second, 6 points apart
                Word("Early", 102, 125, 10, 285), Word("count", 128, 158, 10, 285), Word("Late", 164, 190, 10, 285), Word("count", 193, 236, 10, 285),
                Word("Name", 60, 80, 10, 274), Word("mean", 120, 140, 10, 274), Word("mean", 190, 210, 10, 274),
                Word("North", 60, 85, 10, 255), Word("1.5", 122, 138, 10, 255), Word("2.5", 192, 208, 10, 255),
                Word("South", 60, 85, 10, 240), Word("3.5", 122, 138, 10, 240), Word("4.5", 192, 208, 10, 240),
            };
            var top = new Rule { Left = 56, Right = 340, Y = 300 };
            var bottom = new Rule { Left = 56, Right = 340, Y = 232 };
            var rules = new List<Rule> { top, new Rule { Left = 56, Right = 340, Y = 268 }, bottom };
            var table = PdfConverter.BuildRuledTable(words, rules, top, bottom);
            Assert.NotNull(table);
            Assert.StartsWith("| Name | Early count mean | Late count mean |", table.Line.TableMarkdown);
        }

        // --- Authors ---

        [Fact]
        public void Authors_with_the_affiliation_before_the_e_mail_and_no_bold_name_are_one_item_each()
        {
            var run = new List<Line>
            {
                Row(Word("Ann", 80, 96, 10, 700), Word("Doe", 98, 116, 10, 700), Word("Bob", 250, 266, 10, 700), Word("Roe", 268, 286, 10, 700)),
                Row(Word("Quiet", 74, 98, 9, 688), Word("Institute", 100, 124, 9, 688), Word("Made-up", 236, 270, 9, 688), Word("University", 272, 302, 9, 688)),
                Row(Word("ann@example.org", 70, 128, 9, 676), Word("bob@example.org", 240, 298, 9, 676)),
            };
            Assert.Equal(new[] { "Ann Doe, Quiet Institute, ann@example.org", "Bob Roe, Made-up University, bob@example.org" }, PdfConverter.AuthorCards(run));
        }

        [Fact]
        public void An_author_s_affiliation_keeps_its_link()
        {
            WordBox Linked(WordBox w)
            {
                w.Uri = "https://quiet.example.org/";
                return w;
            }
            var run = new List<Line>
            {
                Row(Word("Ann", 80, 96, 10, 700), Word("Doe", 98, 116, 10, 700)),
                Row(Linked(Word("Quiet", 74, 98, 9, 688)), Linked(Word("Institute", 100, 124, 9, 688))),
                Row(Word("ann@example.org", 70, 128, 9, 676)),
            };
            Assert.Equal(new[] { "Ann Doe, [Quiet Institute](https://quiet.example.org/), ann@example.org" }, PdfConverter.AuthorCards(run));

            // the same address twice in one cell, a plain word between them: both are written
            WordBox Address(WordBox w)
            {
                w.Uri = "https://www.a.io/";
                return w;
            }
            run = new List<Line>
            {
                Row(Word("Ann", 80, 96, 10, 700), Word("Doe", 98, 116, 10, 700)),
                Row(Address(Word("www.a.io", 70, 100, 9, 688)), Word("and", 102, 114, 9, 688), Address(Word("www.a.io", 116, 146, 9, 688))),
                Row(Word("ann@example.org", 70, 128, 9, 676)),
            };
            Assert.Equal(new[] { "Ann Doe, <https://www.a.io/> and <https://www.a.io/>, ann@example.org" }, PdfConverter.AuthorCards(run));
        }
    }
}
