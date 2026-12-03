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
        public void Authors_set_side_by_side_are_one_item_each_with_their_e_mail_and_affiliation()
        {
            // it used to be "### Ann Doe Bob Roe Cy Poe", then a line of the three e-mails, then one of the three affiliations
            Assert.Contains("- Ann Doe, ann@example.org, Quiet Institute\n- Bob Roe, bob@example.org, Made-up University\n- Cy Poe, cy@example.org, Quiet Institute", markdown);
        }

        [Fact]
        public void A_title_set_a_little_larger_than_the_text_is_not_part_of_its_author()
        {
            var path = Path.Combine(work, "note.pdf");
            File.WriteAllBytes(path, PdfPaperSample.BuildSmallTitle());
            var note = DocumentConverter.Convert(path, new ConversionOptions { ImageDirectory = Path.Combine(work, "images-note"), ImageLinkPrefix = "images" })
                .Markdown.Replace("\r\n", "\n");
            Assert.Contains("- Ann Doe, ann@example.org", note);
            Assert.DoesNotContain("- Quiet Things", note);
            Assert.Contains("Quiet Things", note);
        }

        [Fact]
        public void Author_names_in_the_title_s_size_are_still_authors()
        {
            var path = Path.Combine(work, "names.pdf");
            File.WriteAllBytes(path, PdfPaperSample.BuildSameSizeNames());
            var note = DocumentConverter.Convert(path, new ConversionOptions { ImageDirectory = Path.Combine(work, "images-names"), ImageLinkPrefix = "images" })
                .Markdown.Replace("\r\n", "\n");
            Assert.Contains("- Ann Doe, ann@example.org\n- Bob Roe, bob@example.org", note);
            Assert.DoesNotContain("- Quiet Things", note);
        }

        [Fact]
        public void One_author_s_name_in_the_title_s_size_right_under_it_is_still_the_author()
        {
            var path = Path.Combine(work, "name-under-title.pdf");
            File.WriteAllBytes(path, PdfPaperSample.BuildNameUnderTitle());
            var note = DocumentConverter.Convert(path, new ConversionOptions { ImageDirectory = Path.Combine(work, "images-name"), ImageLinkPrefix = "images" })
                .Markdown.Replace("\r\n", "\n");
            Assert.Contains("- Ann Doe, ann@example.org", note);
            Assert.DoesNotContain("- Quiet Things", note);
        }

        [Fact]
        public void A_later_page_read_on_its_own_has_no_authors()
        {
            // page 3 has a line with an e-mail under it; read alone, it is still not the paper's first page
            var page3 = DocumentConverter.Convert(Path.Combine(work, "paper.pdf"), new ConversionOptions { PdfPages = "3", ImageDirectory = Path.Combine(work, "images3"), ImageLinkPrefix = "images" })
                .Markdown.Replace("\r\n", "\n");
            Assert.Contains("help@example.org", page3);
            Assert.DoesNotContain("- Support", page3);
            Assert.DoesNotContain("- Page 3", page3);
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
    }
}
