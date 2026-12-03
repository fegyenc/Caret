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

            // font: 1 Helvetica, 2 Helvetica-Bold, 3 Times-Italic (the letters of a formula)
            public Page Text(int font, double size, double x, double y, string text)
            {
                Content.Append(string.Create(CultureInfo.InvariantCulture, $"BT /F{font} {size} Tf {x} {y} Td ({Escape(text)}) Tj ET\n"));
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
                var page = number switch { 1 => FirstPage(), 2 => FormulaPage(), 7 => ReferencesPage(), _ => FillerPage(number) };
                // the running header takes turns; the first page has none
                if (number > 1) page.Text(1, 8, 56, 800, number % 2 == 0 ? Authors : Title);
                page.Text(1, 8, 290, 30, number.ToString(CultureInfo.InvariantCulture));
                pages.Add(page);
            }
            return Write(pages);
        }

        // Two columns of running text; the left one ends in the middle of a sentence above a footnote.
        private static Page FirstPage()
        {
            var p = new Page();
            p.Text(2, 16, 56, 760, Title);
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
            // a footnote whose raised mark all but touches its first word (the "2" is 3.34 points wide at 6 points; 0.3 points apart)
            p.Text(1, 6, Left, 92, "2").Text(1, 8, Left + 3.64, 90, "Second note, its mark touching its text.");
            return p;
        }

        private static Page FillerPage(int number)
        {
            var p = new Page();
            var y = 760.0;
            for (var i = 0; i < 6; i++)
            {
                p.Text(1, Body, Left, y, $"Page {number} goes on about quiet things in line {i + 1} of its text.");
                y -= Step;
            }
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
            var fonts = new[] { "Helvetica", "Helvetica-Bold", "Times-Italic" }
                .Select(name => Add($"<< /Type /Font /Subtype /Type1 /BaseFont /{name} /Encoding /WinAnsiEncoding >>")).ToArray();
            var pageIds = new List<int>();
            foreach (var page in pages)
            {
                var content = Add($"<< /Length {Encoding.ASCII.GetByteCount(page.Content.ToString())} >>\nstream\n{page.Content}endstream");
                pageIds.Add(Add($"<< /Type /Page /Parent {pageTree} 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 {fonts[0]} 0 R /F2 {fonts[1]} 0 R /F3 {fonts[2]} 0 R >> >> /Contents {content} 0 R >>"));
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
