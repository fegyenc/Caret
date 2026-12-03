using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Caret.ConverterTests
{
    // A hand-written seven-page paper in two columns, with what made scientific papers convert badly: an index and an exponent in a
    // formula (T with "LLM" set smaller below it, K with "xy" above it), a footnote at the bottom of the left column under a
    // sentence that goes on at the top of the right column, running headers that take turns (the authors on even pages, the title on
    // odd ones, none on the first) and a numbered reference list. Everything in it is made up.
    internal static class PdfPaperSample
    {
        private sealed class Page
        {
            public readonly StringBuilder Content = new();

            // font: 1 Helvetica, 2 Helvetica-Bold, 3 Times-Italic (the letters of a formula), 4 Symbol (Sign)
            public Page Text(int font, double size, double x, double y, string text)
            {
                Content.Append(string.Create(CultureInfo.InvariantCulture, $"BT /F{font} {size} Tf {x} {y} Td ({Escape(text)}) Tj ET\n"));
                return this;
            }

            // A grey rectangle (a bar of a chart, a shaded row).
            // A character of the Symbol font by its code (229 is the sum sign).
            public Page Sign(double size, double x, double y, int code)
            {
                Content.Append(string.Create(CultureInfo.InvariantCulture, $"BT /F4 {size} Tf {x} {y} Td (\\{System.Convert.ToString(code, 8)}) Tj ET\n"));
                return this;
            }

            public Page Box(double x, double y, double width, double height)
            {
                Content.Append(string.Create(CultureInfo.InvariantCulture, $"0.7 g {x} {y} {width} {height} re f 0 g\n"));
                return this;
            }

            public Page Line(double x1, double y1, double x2, double y2)
            {
                Content.Append(string.Create(CultureInfo.InvariantCulture, $"0.5 w {x1} {y1} m {x2} {y2} l S\n"));
                return this;
            }
        }

        private static string Escape(string text) => text.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

        public const string Title = "A Made-up Study of Quiet Things";
        public const string Authors = "Doe, Roe and Poe";

        private const double Left = 56, Right = 316, Body = 10, Step = 12;

        public static byte[] Build()
        {
            var pages = new List<Page>();
            for (var number = 1; number <= 7; number++)
            {
                var page = number switch { 1 => FirstPage(), 2 => FormulaPage(), 4 => ChartPage(), 5 => ShadedRowsPage(), 6 => GroupedTablePage(), 7 => ReferencesPage(), _ => FillerPage(number) };
                // the running header takes turns; the first page has none
                if (number > 1) page.Text(1, 8, 56, 800, number % 2 == 0 ? Authors : Title);
                page.Text(1, 8, 290, 30, number.ToString(CultureInfo.InvariantCulture));
                pages.Add(page);
            }
            return Write(pages);
        }

        // A one-page note whose title and author names are set in the same size, a little larger than the text: a gap between them.
        public static byte[] BuildSameSizeNames()
        {
            var p = new Page();
            p.Text(1, 12, 150, 770, "Quiet Things");
            p.Text(1, 12, 100, 740, "Ann Doe").Text(1, 12, 260, 740, "Bob Roe");
            p.Text(1, Body, 84, 726, "ann@example.org").Text(1, Body, 244, 726, "bob@example.org");
            Abstract(p, 694);
            return Write(new List<Page> { p });
        }

        // A one-page note whose one author's name is set in the title's size, right under it, over the author's e-mail.
        public static byte[] BuildNameUnderTitle()
        {
            var p = new Page();
            p.Text(1, 12, 150, 770, "Quiet Things");
            p.Text(1, 12, 163, 755, "Ann Doe");
            p.Text(1, Body, 146, 742, "ann@example.org");
            Abstract(p, 710);
            return Write(new List<Page> { p });
        }

        private static void Abstract(Page p, double top)
        {
            p.Text(2, 12, Left, top, "Abstract");
            // (lines of different words: the same words on every line would line their spaces up into a gutter down the page)
            var y = top - 16;
            foreach (var line in new[]
            {
                "We count quiet things where nobody else looks for them,",
                "in rooms, in gardens and in the hour before the morning,",
                "and find that they are many more than anyone expected.",
                "The counts change little from one season to the next one,",
                "though a long winter seems to make them a little fewer.",
                "Patience, more than any tool, is what the counting needs.",
            })
            {
                p.Text(1, Body, Left, y, line);
                y -= Step;
            }
        }

        // A one-page note whose title is set only a little larger than its text and not in bold, centred over its one author.
        public static byte[] BuildSmallTitle()
        {
            var p = new Page();
            p.Text(1, 13, 150, 760, "Quiet Things");
            p.Text(1, Body, 170, 744, "Ann Doe");
            p.Text(1, Body, 152, 732, "ann@example.org");
            p.Text(2, 12, Left, 700, "Abstract");
            var y = 684.0;
            for (var i = 0; i < 6; i++)
            {
                p.Text(1, Body, Left, y, $"This short note counts quiet things in line {i + 1} of its abstract.");
                y -= Step;
            }
            return Write(new List<Page> { p });
        }

        // Two columns of running text; the left one ends in the middle of a sentence above a footnote.
        private static Page FirstPage()
        {
            var p = new Page();
            p.Text(2, 16, 56, 772, Title);
            // three authors side by side, each with the name (bold), the e-mail and the affiliation under each other
            foreach (var (name, mail, place, x) in new[]
            {
                ("Ann Doe", "ann@example.org", "Quiet Institute", 80.0),
                ("Bob Roe", "bob@example.org", "Made-up University", 165.0),
                ("Cy Poe", "cy@example.org", "Quiet Institute", 252.0),
            })
            {
                p.Text(2, 11, x, 754, name).Text(1, 8, x - 8, 743, mail).Text(1, 8, x - 8, 733, place);
            }
            p.Text(2, 12, Left, 720, "1 Introduction");
            var left = new[]
            {
                "Quiet things are studied here with care and some",
                "patience, because they rarely announce themselves and",
                "their measurements tend to drift over the seasons in",
                "ways that nobody has fully described before now and",
                "the panels that report them are often distorted by",
            };
            var y = 700.0;
            foreach (var line in left) { p.Text(1, Body, Left, y, line); y -= Step; }
            // the footnote at the bottom of the left column, its mark raised and smaller
            p.Text(1, 6, Left, 92, "*");
            p.Text(1, 8, Left + 5, 90, "Corresponding author of this made-up paper.");
            var right = new[]
            {
                "habit, mood and the weather, among other factors that",
                "a careful reader will recognise from earlier surveys of",
                "the same quiet things in other places and other years",
                "which reported the same drift with the same patience",
                "and reached the same modest and careful conclusions.",
            };
            y = 700;
            foreach (var line in right) { p.Text(1, Body, Right, y, line); y -= Step; }
            return p;
        }

        // An index and an exponent in a formula, inside running text.
        private static Page FormulaPage()
        {
            var p = new Page();
            p.Text(2, 12, Left, 790, "2 Method");
            p.Text(1, Body, Left, 772, "The method is described in this section in full.");
            p.Text(2, 12, Left, 760, "3 Formulas");
            // "We ran it with T_LLM = 0.5 and found" : T in the maths italic, "LLM" smaller and lower
            p.Text(1, Body, Left, 740, "We ran it with");
            p.Text(3, Body, 130, 740, "T");
            p.Text(1, 7, 136, 738, "LLM");
            p.Text(1, Body, 156, 740, "= 0.5 and found it quiet.");
            // "the similarity K^xy = 0.88 was high" : "xy" smaller and higher, a word of its own
            p.Text(1, Body, Left, 728, "The similarity");
            p.Text(3, Body, 128, 728, "K");
            p.Text(3, 7, 136, 732, "xy");
            p.Text(1, Body, 148, 728, "= 0.88 was high for all of them.");
            // A display formula on lines of its own: s = 1/N with a sum from i=1 to n of y_i, numbered (1).
            p.Text(1, Body, Left, 708, "The mean is the following sum of quiet things:");
            p.Text(3, Body, 120, 680, "s").Text(1, Body, 130, 680, "=");
            p.Text(1, Body, 146, 687, "1").Text(3, Body, 144, 673, "N");
            p.Sign(Body, 158, 678, 229);
            p.Text(1, 7, 158, 666, "i=1").Text(1, 7, 162, 693, "n");
            p.Text(3, Body, 174, 680, "y").Text(1, 7, 179, 678, "i");
            p.Text(1, Body, 300, 680, "(1)");
            p.Text(1, Body, Left, 650, "After the formula the text goes on as usual.");
            // a footnote whose raised mark all but touches its first word (the "2" is 3.34 points wide at 6 points; 0.3 points apart)
            p.Text(1, 6, Left, 92, "2").Text(1, 8, Left + 3.64, 90, "Second note, its mark touching its text.");
            return p;
        }

        // A bar chart drawn with shapes: eight bars, two axes, numbers on the side, a letter under each bar, and its caption.
        public const string ChartCaption = "Figure 1: Made-up bars of quiet things.";

        private static Page ChartPage()
        {
            var p = new Page();
            p.Text(1, Body, Left, 760, "The chart below counts quiet things in eight places.");
            p.Line(80, 500, 80, 700).Line(80, 500, 400, 500);
            for (var i = 0; i < 8; i++)
            {
                p.Box(95 + i * 38, 500, 24, 30 + i * 20);
                p.Text(1, 7, 103 + i * 38, 488, ((char)('A' + i)).ToString());
            }
            // the numbers on the side end a few points left of the axis, as a chart program sets them
            foreach (var (value, y) in new[] { ("0", 500), ("50", 600), ("100", 700) }) p.Text(1, 7, 76 - value.Length * 3.9, y - 2, value);
            p.Text(1, 9, Left, 470, ChartCaption);
            p.Text(1, Body, Left, 440, "After the chart the text goes on about the quiet things.");
            return p;
        }

        // Rows of text on grey bands: the bands lie under words, so they are shading, not a figure.
        private static Page ShadedRowsPage()
        {
            var p = new Page();
            for (var i = 0; i < 6; i++)
            {
                p.Box(Left - 4, 756 - i * 18, 300, 16);
                p.Text(1, Body, Left, 760 - i * 18, $"Shaded row {i + 1} says something quiet.");
            }
            return p;
        }

        // A table between rules whose heading has two rows: "Group A" centred over its columns x and y, "Group B" over its own,
        // with no short rule under them (as a paper's booktabs table without \cmidrule). It starts with two rules, as some do.
        private static Page GroupedTablePage()
        {
            var p = new Page();
            p.Text(1, 9, Left, 790, "Table 1: Made-up counts in two groups.");
            p.Line(Left, 782, 340, 782).Line(Left, 779, 340, 779);
            p.Text(1, 9, 169, 768, "Group A").Text(1, 9, 269, 768, "Group B");
            foreach (var (text, x) in new[] { ("Name", 60.0), ("x", 158.0), ("y", 208.0), ("x", 258.0), ("y", 308.0) }) p.Text(1, 9, x, 754, text);
            p.Line(Left, 749, 340, 749);
            var y = 738.0;
            foreach (var (name, values) in new[] { ("North", "1 2 3 4"), ("South", "5 6 7 8"), ("East", "9 10 11 12") })
            {
                p.Text(1, 9, 60, y, name);
                var cells = values.Split(' ');
                for (var c = 0; c < 4; c++) p.Text(1, 9, 158 + c * 50, y, cells[c]);
                y -= 12;
            }
            p.Line(Left, y + 6, 340, y + 6);
            return p;
        }

        private static Page FillerPage(int number)
        {
            var p = new Page();
            var lines = new[]
            {
                "goes on about quiet things and how they are counted,",
                "then about the seasons, which change them a little,",
                "and about the patience it takes to notice any of it.",
            };
            var y = 760.0;
            foreach (var line in lines)
            {
                p.Text(1, Body, Left, y, $"Page {number} {line}");
                y -= Step;
            }
            // a line and an e-mail under it, as a later page of a report may have: not an author
            p.Text(1, Body, Left, y - Step, "Support");
            p.Text(1, Body, Left, y - Step * 2, "help@example.org");
            return p;
        }

        private static Page ReferencesPage()
        {
            var p = new Page();
            p.Text(2, 12, Left, 760, "References");
            var lines = new[]
            {
                "[1] Ann Doe. Quiet things and how to count them. Journal of",
                "Made-up Studies, 12(3):45-67, 2020.",
                "[2] Bob Roe and Cy Poe. The drift of quiet things over the",
                "seasons. In Proceedings of the Made-up Conference, 2021.",
                "[3] Dee Moe. Patience. Made-up Press, 2022.",
            };
            var y = 740.0;
            foreach (var line in lines)
            {
                // continuation lines are indented, as in a reference list
                p.Text(1, 9, line.StartsWith("[", System.StringComparison.Ordinal) ? Left : Left + 12, y, line);
                y -= 11;
            }
            // a wrapped line with a gap in it that lines up with the gap of the next entry: two rows of a table to the eye
            p.Text(1, 9, Left, y, "[4] Eve Loe. Counting in the dark. Made-up Letters,");
            y -= 11;
            p.Text(1, 9, Left + 12, y, "7:1-9,");
            p.Text(1, 9, Left + 90, y, "2023.");
            y -= 11;
            p.Text(1, 9, Left, y, "[5] Fay Hoe.");
            p.Text(1, 9, Left + 90, y, "A Quiet Year. Made-up Press, 2024.");
            return p;
        }

        private static byte[] Write(List<Page> pages)
        {
            var objects = new List<string>();
            int Add(string body)
            {
                objects.Add(body);
                return objects.Count;
            }
            var catalog = Add("");
            var pageTree = Add("");
            var fonts = new[] { "Helvetica", "Helvetica-Bold", "Times-Italic", "Symbol" }
                .Select(name => Add($"<< /Type /Font /Subtype /Type1 /BaseFont /{name}{(name == "Symbol" ? "" : " /Encoding /WinAnsiEncoding")} >>")).ToArray();
            var pageIds = new List<int>();
            foreach (var page in pages)
            {
                var content = Add($"<< /Length {Encoding.ASCII.GetByteCount(page.Content.ToString())} >>\nstream\n{page.Content}endstream");
                pageIds.Add(Add($"<< /Type /Page /Parent {pageTree} 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 {fonts[0]} 0 R /F2 {fonts[1]} 0 R /F3 {fonts[2]} 0 R /F4 {fonts[3]} 0 R >> >> /Contents {content} 0 R >>"));
            }
            objects[catalog - 1] = $"<< /Type /Catalog /Pages {pageTree} 0 R >>";
            objects[pageTree - 1] = $"<< /Type /Pages /Kids [{string.Join(" ", pageIds.Select(i => $"{i} 0 R"))}] /Count {pageIds.Count} >>";

            var pdf = new StringBuilder("%PDF-1.4\n");
            var offsets = new List<int>();
            for (var i = 0; i < objects.Count; i++)
            {
                offsets.Add(pdf.Length);
                pdf.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
            }
            var xref = pdf.Length;
            pdf.Append($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
            foreach (var offset in offsets) pdf.Append($"{offset:D10} 00000 n \n");
            pdf.Append($"trailer\n<< /Size {objects.Count + 1} /Root {catalog} 0 R >>\nstartxref\n{xref}\n%%EOF\n");
            return Encoding.ASCII.GetBytes(pdf.ToString());
        }
    }
}
