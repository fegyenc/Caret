using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Actions;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.DocumentLayoutAnalysis.WordExtractor;

namespace Typedown.WinUI.Services.Conversion
{
    // .pdf → Markdown from the text layer. A PDF has no paragraphs, headings, lists or tables — only
    // positioned glyphs — so structure is rebuilt from layout:
    //   - letters → words by the gap between them (PdfPig's own splitter merges "As large" in justified text),
    //     keeping only the text that runs the way the page does: a margin stamp such as arXiv's vertical
    //     "arXiv:2609.36139v1 [cs.CL]" is not part of the document;
    //   - glyphs that touch ("+78", ".", "0" in three fonts) are one word again, and glyphs a font reports with no
    //     height (maths italics, a decimal point) get one from their size so they stay on their line;
    //   - words → lines by vertical overlap (a bullet glyph or superscript stays on its own line);
    //   - tables drawn with rules (the usual LaTeX and Word tables) are found between the rules and split into
    //     columns by the vertical gaps every row shares; spanning headings label the columns under them;
    //   - two-column pages are read column by column when there is a clear gutter;
    //   - a new paragraph starts at a font-size change, a larger gap, or a list marker;
    //   - headings come from font size relative to the body text (lines that are bold from end to end are minor
    //     headings; a bold phrase that runs into ordinary text stays in its paragraph, in bold);
    //   - rows of cells separated by wide gaps and aligned across lines become a table, rules or not;
    //   - links to web addresses are kept (a link broken over two lines is one link);
    //   - lines in a monospaced font are code: a fenced block with the indentation of the page (and `code` for a monospaced word
    //     inside a sentence); a contents page ("Title ........ 12") becomes a list;
    //   - running headers/footers and page numbers are dropped; "exam-\nple" is rejoined, "narrative-\nchanging"
    //     keeps its hyphen when the document writes the word that way elsewhere.
    // Scanned PDFs have no text layer (there is no OCR) and are reported as such.
    internal static class PdfConverter
    {
        // (internal, with MergeTouching and StartsWithMark, so the tests can give them words as PdfPig may extract them)
        internal sealed class WordBox
        {
            public string Text;
            public double Left, Right, Top, Bottom, Size;
            public bool Bold;
            public bool Mono;
            // The advance of one letter, which in monospaced type is the width of a character.
            public double Advance;
            public string Uri;
            // Where the word's letters of its own size stand (a subscript sits lower, a superscript higher).
            public double Baseline;
            // Set in a maths font or with maths letters (𝑇, 𝐾): a raised letter after it is an exponent or an index, not a footnote mark.
            public bool IsMath;
            // Starts with a raised footnote mark that touched it ("1" then "This"), written "1 This".
            public bool LeadingMark;
            public double Center => (Top + Bottom) / 2;
            public double Height => Math.Max(Top - Bottom, 0.1);
            // Its index and exponent as they were put together (Box, AttachScripts), so that a later pass can go on with them; trusted
            // only while the text is still theirs (MergeTouching adds a comma to it, say).
            public Scripts Scripts;
        }

        internal sealed class Line
        {
            public int Page;
            public List<WordBox> Words = new();
            public double Top => Words.Max(w => w.Top);
            public double Bottom => Words.Min(w => w.Bottom);
            public double Left => Words.Min(w => w.Left);
            public double Size => Median(Words.SelectMany(w => Enumerable.Repeat(w.Size, Math.Max(1, w.Text.Length))));
            public bool Bold => BoldFraction > 0.5;
            // Share of the letters that are bold: a heading is bold from end to end.
            public double BoldFraction
            {
                get
                {
                    var total = Words.Sum(w => w.Text.Length);
                    return total == 0 ? 0 : Words.Sum(w => w.Bold ? w.Text.Length : 0) / (double)total;
                }
            }
            // Share of the letters set in a monospaced font.
            public double MonoFraction
            {
                get
                {
                    var total = Words.Sum(w => w.Text.Length);
                    return total == 0 ? 0 : Words.Sum(w => w.Mono ? w.Text.Length : 0) / (double)total;
                }
            }
            public bool IsEdge;
            public double RelY = -1; // the baseline as a fraction of the page height: a line that repeats at the same place on page after page is a running header or footer
            public string Text => string.Join(" ", Words.Select(w => w.Text));
            // A table found between rules: the Markdown is ready, Words holds one empty box where it sits.
            public string TableMarkdown;
        }

        private sealed class LinkBox
        {
            public double Left, Right, Top, Bottom;
            public string Uri;
        }

        internal sealed class Rule
        {
            public double Left, Right, Y;
        }

        // A reference list's heading, and an entry of it ("[12] Author..."; "[3]" alone in the text is a citation, not an entry).
        private static readonly Regex ReferencesHeading = new(@"^(\d+(\.\d+)*\.?\s+)?(References|Bibliography|Literature|Works cited|Referencias|Bibliografía|Références|Bibliographie|Referências|Bibliografia|Literatura|Literatur)\s*$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex ReferenceEntry = new(@"^\[\d{1,4}\]\s*\S", RegexOptions.Compiled);

        private static readonly Regex NumberedMarker = new(@"^\(?\d{1,3}[.)]$", RegexOptions.Compiled);
        private static readonly Regex ContentsEntry = new(@"^(.*?\S)\s*(?:\.\s*){3,}\s*(\d{1,4}|[ivxlcdm]{1,6})$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // Words in the document, for the hyphen at the end of a line: written with a hyphen elsewhere ("narrative-changing")
        // or as one word ("example")?
        private sealed class Vocabulary
        {
            public readonly Dictionary<string, int> Words = new();
            public readonly HashSet<string> Hyphenated = new();

            public void Add(string text)
            {
                foreach (var token in Regex.Split(text.ToLowerInvariant(), @"[^\p{L}\p{M}'’-]+"))
                {
                    var t = token.Trim('-', '\'', '’');
                    if (t.Length < 2) continue;
                    if (t.Contains('-')) Hyphenated.Add(t);
                    else Words[t] = Words.GetValueOrDefault(t) + 1;
                }
            }
        }

        public static string Convert(Stream stream, ConversionContext context)
        {
            using var pdf = PdfDocument.Open(stream);
            var lines = new List<Line>();
            var vocabulary = new Vocabulary();
            // Only the pages asked for (the box of the Convert page); all of them when it is empty
            var range = PdfPageRange.Parse(context.Options.PdfPages);
            if (range == null)
            {
                context.Warnings.Add(ConversionWarning.PdfPagesNotValid);
                return "";
            }
            var pagesRead = 0;
            // (by page number: a page that was not asked for is not loaded, so a large PDF is not read whole for one page)
            for (var number = 1; number <= pdf.NumberOfPages; number++)
            {
                if (!range.Contains(number)) continue;
                var page = pdf.GetPage(number);
                pagesRead++;
                var pageLines = ReadPage(page);
                foreach (var line in pageLines)
                    foreach (var word in line.Words) vocabulary.Add(word.Text);
                lines.AddRange(pageLines);
            }
            if (pagesRead == 0)
            {
                context.Warnings.Add(ConversionWarning.PdfPagesOutOfRange);
                return "";
            }
            if (lines.Count == 0 || lines.All(l => l.TableMarkdown == null && l.Words.All(w => w.Text.Length == 0)))
            {
                context.Warnings.Add(ConversionWarning.PdfHasNoText);
                return "";
            }

            var bodySize = Mode(lines.Where(l => !l.IsEdge).SelectMany(l => l.Words).SelectMany(w => Enumerable.Repeat(Math.Round(w.Size, 1), w.Text.Length)));
            // A document typed entirely in a monospaced font is text, not code.
            var allLetters = lines.Where(l => l.TableMarkdown == null).Sum(l => l.Words.Sum(w => w.Text.Length));
            var monospacedDocument = allLetters > 0 && lines.Where(l => l.TableMarkdown == null).Sum(l => l.Words.Sum(w => w.Mono ? w.Text.Length : 0)) > allLetters * 0.6;
            // (of a part of the document, the pages that were read: a footer is repeated when it is on half of them)
            var pageCount = range.IsAll ? lines.Max(l => l.Page) : pagesRead;
            var notes = FootnoteLines(lines, bodySize);
            var repeated = RepeatedEdgeText(lines, pageCount, bodySize, notes);
            lines = lines.Where(l => !((!notes.Contains(l) && IsRepeated(l, repeated, bodySize)) || (l.IsEdge && Regex.IsMatch(l.Text, @"^(page\s*)?\d+(\s*(/|of|sur|de)\s*\d+)?$", RegexOptions.IgnoreCase)))).ToList();

            // Footnotes come out of the flow of the text: at the bottom of a column they would land in the middle of a sentence that
            // goes on in the next column ("satisficing, ∗ Corresponding authors. acquiescence"). Each is written before the next heading.
            var footnotes = TakeFootnotes(lines, bodySize);

            // The front matter of a paper: the lines of its first page before the abstract (or the introduction), where the authors are.
            // (only on the paper's own first page: a range of later pages has no front matter)
            var frontMatterEnd = lines.Count == 0 || lines[0].Page != 1 ? 0 : lines.FindIndex(l => l.Page != 1 || FrontMatterEnd.IsMatch(l.Text));
            if (frontMatterEnd < 0) frontMatterEnd = lines.Count;
            // (the title, never an author's line even when set only a little larger than the names: the first lines of the front matter in
            // its largest type, when that is larger than the text, each one block of words without an e-mail, set right under each other.
            // A gap ends it: names in the same size further down, or side by side in columns, are the authors'; so is a line with an e-mail
            // right under it, a name however close it stands)
            var titleSize = lines.Take(frontMatterEnd).Where(l => l.TableMarkdown == null).Select(l => l.Size).DefaultIfEmpty(0).Max();
            var titleLines = new HashSet<Line>();
            if (titleSize > bodySize * 1.1)
                for (var t = lines.FindIndex(0, frontMatterEnd, l => l.TableMarkdown == null && l.Size >= titleSize - 0.25);
                     t >= 0 && t < frontMatterEnd && lines[t].TableMarkdown == null && lines[t].Size >= titleSize - 0.25 && Cells(lines[t]).Count == 1 && !lines[t].Text.Contains('@')
                     && !(t + 1 < lines.Count && lines[t + 1].TableMarkdown == null && lines[t + 1].Text.Contains('@')); t++)
                {
                    titleLines.Add(lines[t]);
                    if (t + 1 < frontMatterEnd && lines[t].Bottom - lines[t + 1].Top > lines[t].Size * 0.6) break;
                }
            bool IsTitle(Line l) => titleLines.Contains(l);

            var lineStep = Median(lines.Zip(lines.Skip(1), (a, b) => (a, b))
                .Where(p => p.a.TableMarkdown == null && p.b.TableMarkdown == null && p.a.Page == p.b.Page && Math.Abs(p.a.Size - bodySize) < 0.6 && Math.Abs(p.b.Size - bodySize) < 0.6 && p.a.Bottom > p.b.Bottom)
                .Select(p => p.a.Bottom - p.b.Bottom).Where(d => d > 0 && d < bodySize * 3).DefaultIfEmpty(bodySize * 1.2));

            // Heading levels by rank of font size: the largest heading size is "#", the next "##"...
            // (so a document title and its section headings don't both become "#").
            var headingSizes = lines.Where(l => l.TableMarkdown == null && l.Size / bodySize >= 1.12).Select(l => Math.Round(l.Size * 2) / 2)
                .Distinct().OrderByDescending(s => s).ToList();
            int HeadingRank(double size) => Math.Clamp(headingSizes.IndexOf(Math.Round(size * 2) / 2) + 1, 1, 3);

            var blocks = new List<string>();
            // the page of each block (a figure's placeholder joins only a caption, or another placeholder, of its own page)
            var blockPages = new List<int>();
            var currentPage = 0;
            var paragraphPage = 0;
            void Pages(int page) { while (blockPages.Count < blocks.Count) blockPages.Add(page); }
            var paragraph = new StringBuilder();
            string paragraphKind = null; // "p", "h" (by size), "h3" (bold line), "li"
            double paragraphSize = 0;
            Line previous = null;
            string openLink = null; // the web address whose text carried on from the line before
            double? listBase = null; // the left edge of the bullet list being read (nesting is measured from it, not from the page)
            var inReferences = false; // under a "References" heading: each "[12] Author..." is an entry of its own
            var afterEquation = false; // the line before was a numbered formula, which is a paragraph of its own

            void Flush()
            {
                if (paragraph.Length == 0) { paragraphKind = null; return; }
                // List items keep their leading indentation (nesting).
                var text = paragraphKind == "li" ? paragraph.ToString().TrimEnd() : paragraph.ToString().Trim();
                // A long run of sentences set a little larger or in bold (a notice at the top of a paper) is text, not a heading.
                if ((paragraphKind == "h" || paragraphKind == "h3") && text.Length > 120 && text.EndsWith('.')) paragraphKind = "p";
                if (paragraphKind is "h" or "h3" or "hc") inReferences = ReferencesHeading.IsMatch(text);
                Pages(currentPage);
                blocks.Add(paragraphKind switch
                {
                    "h" => new string('#', HeadingRank(paragraphSize)) + " " + Plain(text),
                    "h3" => new string('#', NumberedLevel(text)) + " " + Plain(text),
                    "hc" => new string('#', NumberedLevel(text)) + " " + Plain(text),
                    "li" => text, // already formatted
                    _ => MarkdownText.EscapeBlockStart(text),
                });
                Pages(paragraphPage);
                paragraph.Clear();
                paragraphKind = null;
            }

            // The footnotes that stood before line `upTo`, each as a paragraph of its own.
            var footnoteNext = 0;
            void WriteFootnotes(int upTo)
            {
                for (; footnoteNext < footnotes.Count && footnotes[footnoteNext].Before <= upTo; footnoteNext++)
                {
                    var note = new StringBuilder();
                    string noteLink = null;
                    foreach (var noteLine in footnotes[footnoteNext].Lines)
                    {
                        var text = Markup(noteLine.Words, ref noteLink, runIn: false);
                        if (note.Length == 0) note.Append(text);
                        else JoinLine(note, text, vocabulary);
                    }
                    Pages(currentPage);
                    blocks.Add(MarkdownText.EscapeBlockStart(note.ToString().Trim()));
                    Pages(footnotes[footnoteNext].Lines[0].Page);
                }
            }

            for (var i = 0; i < lines.Count; i++)
            {
                Pages(currentPage); // (what the line before added is on its page)
                var line = lines[i];
                currentPage = line.Page;

                // A table found between rules.
                if (line.TableMarkdown != null)
                {
                    Flush();
                    blocks.Add(line.TableMarkdown);
                    previous = null;
                    openLink = null;
                    continue;
                }

                // A contents line ("Title ........ 12").
                var contents = ContentsEntry.Match(line.Text);
                if (contents.Success && line.Words.Count > 2)
                {
                    Flush();
                    openLink = null;
                    blocks.Add("- " + Plain(contents.Groups[1].Value) + " … " + contents.Groups[2].Value);
                    previous = line;
                    continue;
                }

                // The authors of a paper, set in columns on its first page before the abstract (AuthorCards); their names may be a little
                // larger than the text, the title much larger.
                if (i < frontMatterEnd && line.Size < bodySize * 1.4 && line.Words.Count < 12 && !IsTitle(line))
                {
                    var end = i;
                    bool Joins(Line a, Line b) => b.TableMarkdown == null && b.Page == a.Page && b.Bottom < a.Bottom && a.Bottom - b.Top < lineStep * 2.5
                        && b.Size < bodySize * 1.4 && b.Words.Count < 12 && !IsTitle(b);
                    while (end + 1 < frontMatterEnd && Joins(lines[end], lines[end + 1])) end++;
                    var run = lines.GetRange(i, end - i + 1);
                    var cards = run.Count >= 2 && run.Any(l => l.Text.Contains('@')) ? AuthorCards(run) : null;
                    if (cards != null)
                    {
                        Flush();
                        openLink = null;
                        foreach (var card in cards) blocks.Add("- " + card); // (already Markdown, with its links)
                        i = end;
                        previous = null;
                        continue;
                    }
                }

                // Code: lines in a monospaced font, with the indentation they have on the page.
                if (!monospacedDocument && !line.IsEdge && line.MonoFraction >= 0.8)
                {
                    var end = i;
                    // The code goes on through the next line if that is monospaced too, even across a page or column break.
                    while (end + 1 < lines.Count && lines[end + 1].TableMarkdown == null && lines[end + 1].MonoFraction >= 0.4
                        && (lines[end + 1].Page != lines[end].Page || lines[end + 1].Bottom >= lines[end].Bottom || lines[end].Bottom - lines[end + 1].Top < lineStep * 3)) end++;
                    Flush();
                    openLink = null;
                    blocks.Add(MarkdownText.CodeBlock(CodeText(lines.GetRange(i, end - i + 1))));
                    i = end;
                    previous = null;
                    continue;
                }

                // An entry of a reference list ("[1]", a gap, the authors) is not the first cell of a table. (The References heading may
                // still be the paragraph being read: it is known only once written.)
                var headingPending = paragraphKind is "h" or "h3" or "hc" && paragraph.Length > 0;
                var underReferences = headingPending ? ReferencesHeading.IsMatch(paragraph.ToString().Trim()) : inReferences;
                var referenceEntry = underReferences && ReferenceEntry.IsMatch(line.Text);

                // A table without rules: two or more consecutive lines split into the same number of aligned cells.
                var consumed = 0;
                // (nor is a wrapped line of an entry whose gap lines up with the next entry: the table stops before an entry)
                var tableRows = referenceEntry ? null : TryTable(lines, i, out consumed, underReferences ? l => ReferenceEntry.IsMatch(l.Text) : null);
                if (tableRows != null)
                {
                    Flush();
                    if (AreTextColumns(tableRows, lines.GetRange(i, consumed)))
                    {
                        // Not a table: two columns of running text (a reference list) that were not cut apart. Each is read down.
                        for (var column = 0; column < tableRows[0].Count; column++)
                        {
                            var text = new StringBuilder();
                            foreach (var row in tableRows)
                            {
                                if (text.Length == 0) text.Append(Plain(row[column].Text));
                                else JoinLine(text, Plain(row[column].Text), vocabulary);
                            }
                            blocks.Add(MarkdownText.EscapeBlockStart(text.ToString().Trim()));
                        }
                    }
                    else
                        blocks.Add(MarkdownText.Table(tableRows.Select(r => (IReadOnlyList<string>)r.Select(c => MarkdownText.EscapeInline(c.Text)).ToList()).ToList()));
                    i += consumed - 1;
                    previous = null;
                    openLink = null;
                    continue;
                }

                var ratio = line.Size / bodySize;
                var kind = ratio >= 1.12 ? "h" : "p";
                // A bold line is a heading unless it is the start of a longer bold phrase that goes on below (it ends in a hyphen,
                // or the next line is at the normal spacing and starts in bold too).
                var next = i + 1 < lines.Count ? lines[i + 1] : null;
                // (A numbered line with a bold paragraph opening below it is a heading, unless that next line is the next list item.)
                var nextIsMarker = next != null && (NumberedMarker.IsMatch(next.Words[0].Text) || IsBulletMarker(next.Words[0]));
                var goesOn = line.Text.EndsWith('-') || (next != null && next.TableMarkdown == null && next.Page == line.Page && !(HeadingNumber.IsMatch(line.Text) && !nextIsMarker)
                    && next.Words[0].Bold && line.Bottom - next.Top < lineStep * 1.35 && next.Bottom < line.Bottom);
                if (kind == "p" && line.BoldFraction >= 0.9 && line.Text.Length < 90 && !line.Text.EndsWith('.') && !IsBulletMarker(line.Words[0]) && !goesOn
                    && (previous == null || !previous.Bold || previous.Page != line.Page || SubsectionNumber.IsMatch(line.Text)))
                    kind = "h3";

                // A heading set in capitals or small capitals at the size of the text ("1 INTRODUCTION"): short, alone on its lines.
                if (kind == "p" && IsCapitalsHeading(line, previous, lineStep, next)) kind = "hc";
                // an entry of a reference list is never a heading, even set in bold ("[1] Smith, Example paper")
                if (referenceEntry) kind = "p";

                var first = line.Words[0];
                var isBullet = IsBulletMarker(first) && line.Words.Count > 1;
                var isNumbered = NumberedMarker.IsMatch(first.Text) && line.Words.Count > 1 && kind == "p";
                var isReference = referenceEntry && kind == "p";
                var isEquation = kind == "p" && IsNumberedEquation(line.Words);
                // A flow break: a new page, or a jump back up to the top of the next column.
                var flowBreak = previous != null && (previous.Page != line.Page || line.Bottom > previous.Bottom);
                var gap = previous != null && !flowBreak ? previous.Bottom - line.Bottom : double.MaxValue;
                // A body paragraph that runs over a page or column break: the last line had no closing
                // punctuation and this one starts in lower case.
                var continuesOverPage = flowBreak && kind == "p" && (paragraphKind == "p" || paragraphKind == "li")
                    && !Regex.IsMatch(paragraph.ToString().TrimEnd(), @"[.!?:;»""”)]$") && char.IsLower(line.Text[0]);
                var newParagraph = previous == null || paragraphKind == null
                    || isBullet || isNumbered || isReference || isEquation || afterEquation || (kind == "p" && SubsectionNumber.IsMatch(line.Text))
                    || kind != (paragraphKind == "li" ? "p" : paragraphKind)
                    || Math.Abs(line.Size - previous.Size) > bodySize * 0.12
                    || (gap > lineStep * Math.Max(1, line.Size / bodySize) * 1.45 && !continuesOverPage);

                if (newParagraph)
                {
                    var continuesList = paragraphKind == "li";
                    Flush();
                    if (kind != "p") WriteFootnotes(i);
                    paragraphPage = line.Page;
                    openLink = null;
                    if (isBullet || isNumbered)
                    {
                        if (isBullet && (!continuesList || listBase == null || first.Left < listBase - 4)) listBase = first.Left;
                        if (!isBullet) listBase = null; // the first bullet after an ordered item starts its own list
                        var level = isBullet ? (int)Math.Clamp(Math.Round((first.Left - listBase.Value) / 18.0), 0, 3) : 0;
                        var marker = isBullet ? "-" : Regex.Match(first.Text, @"\d+").Value + (first.Text.EndsWith(')') ? ")" : ".");
                        paragraph.Append(new string(' ', 2 * level)).Append(marker).Append(' ').Append(Markup(line.Words.Skip(1).ToList(), ref openLink, runIn: false));
                        paragraphKind = "li";
                    }
                    else if (isReference)
                    {
                        listBase = null;
                        paragraph.Append("- ").Append(Markup(line.Words, ref openLink, runIn: false));
                        paragraphKind = "li";
                    }
                    else if (kind == "p")
                    {
                        paragraph.Append(Markup(line.Words, ref openLink, runIn: true));
                        paragraphKind = kind;
                        paragraphSize = line.Size;
                    }
                    else
                    {
                        paragraph.Append(line.Text); // headings are escaped as a whole when flushed
                        paragraphKind = kind;
                        paragraphSize = line.Size;
                    }
                }
                else
                {
                    var text = paragraphKind == "li" || paragraphKind == "p" ? Markup(line.Words, ref openLink, runIn: false) : line.Text;
                    JoinLine(paragraph, text, vocabulary);
                }
                afterEquation = isEquation;
                previous = line;
            }
            Flush();
            WriteFootnotes(int.MaxValue);
            Pages(currentPage);
            JoinFigureCaptions(blocks, blockPages);

            var sb = new StringBuilder();
            for (var i = 0; i < blocks.Count; i++)
            {
                if (i > 0) sb.Append(IsListItem(blocks[i - 1]) && IsListItem(blocks[i]) ? "\n" : "\n\n");
                sb.Append(blocks[i]);
            }
            return sb.ToString();
        }

        // The text of lines of code: each word where the page has it, in the width of one character (monospaced type), so
        // the indentation and the alignment inside a line survive. The indentation is measured from the left edge of the
        // code on its page or column.
        private static string CodeText(List<Line> codeLines)
        {
            var advances = codeLines.SelectMany(l => l.Words).Where(w => w.Mono && w.Advance > 0.5).Select(w => w.Advance).ToList();
            var charWidth = advances.Count > 0 ? Median(advances) : codeLines[0].Size * 0.6;
            // Where the code starts again at the top of the next page or column, a new left edge.
            var margins = new double[codeLines.Count];
            for (var start = 0; start < codeLines.Count;)
            {
                var end = start;
                while (end + 1 < codeLines.Count && codeLines[end + 1].Page == codeLines[end].Page && codeLines[end + 1].Bottom < codeLines[end].Bottom) end++;
                var margin = codeLines.Skip(start).Take(end - start + 1).Min(l => l.Left);
                for (var k = start; k <= end; k++) margins[k] = margin;
                start = end + 1;
            }
            var sb = new StringBuilder();
            for (var n = 0; n < codeLines.Count; n++)
            {
                var line = codeLines[n];
                // A blank line where the page has a gap of more than a line.
                if (n > 0 && codeLines[n - 1].Page == line.Page && codeLines[n - 1].Bottom - line.Top > codeLines[n - 1].Size * 1.2 && codeLines[n - 1].Bottom > line.Bottom) sb.Append('\n');
                var text = new StringBuilder();
                var column = 0;
                foreach (var word in line.Words)
                {
                    var target = (int)Math.Round((word.Left - margins[n]) / charWidth);
                    if (text.Length > 0) target = Math.Max(target, column + 1);
                    text.Append(' ', Math.Max(0, target - column)).Append(word.Text);
                    column = target + word.Text.Length;
                }
                sb.Append(text.ToString().TrimEnd());
                if (n + 1 < codeLines.Count) sb.Append('\n');
            }
            return sb.ToString();
        }

        // A bold or capitals heading's level from its number: "1 Introduction" is ##, "3.1 Encoder" ###, "3.2.1 Setup" ####;
        // one without a number ("Abstract", "References") is ##.
        private static int NumberedLevel(string text)
        {
            var number = Regex.Match(text, @"^(\d+(?:\.\d+)*)\.?\s+\p{L}");
            if (!number.Success) return 2;
            return Math.Clamp(number.Groups[1].Value.Split('.').Length + 1, 2, 4);
        }

        // "1 Introduction", "3.1 Encoder": a numbered heading ends with its line even when a paragraph opens in bold right below.
        private static readonly Regex HeadingNumber = new(@"^\d+(\.\d+)*\.?\s+\p{Lu}", RegexOptions.Compiled);

        private static bool IsCapitalsHeading(Line line, Line previous, double lineStep, Line next)
        {
            var text = line.Text;
            var letters = text.Count(char.IsLetter);
            if (letters < 4 || text.Length > 80 || text.EndsWith('.') || text.EndsWith(':') || text.EndsWith(',') || IsBulletMarker(line.Words[0])) return false;
            if (text.Count(char.IsUpper) < letters * 0.9) return false;
            if (line.Words.Count > 10 || line.Words.Any(w => w.Mono)) return false;
            var spaceBefore = previous == null || previous.Page != line.Page || previous.Bottom < line.Bottom || previous.Bottom - line.Bottom > lineStep * 1.25;
            var spaceAfter = next == null || next.TableMarkdown != null || next.Page != line.Page || line.Bottom - next.Bottom > lineStep * 1.15;
            return spaceBefore && spaceAfter;
        }

        // "3.1 Encoder", "6.2.1 Setup": a subsection right under its section's heading is a heading too, not a second line of it.
        private static readonly Regex SubsectionNumber = new(@"^\d+(\.\d+)+\.?\s+\p{Lu}", RegexOptions.Compiled);

        private static bool IsListItem(string block) => Regex.IsMatch(block, @"^\s*(- |\d+[.)] )");

        // Adds the next line to the paragraph. A hyphen at the end of the paragraph so far is the end of a word cut
        // across lines: "exam-" + "ple" is "example", but "narrative-" + "changing" is one hyphenated word when the
        // document writes it that way elsewhere, and "long-" + "horizon" keeps its hyphen when both halves are words
        // of their own.
        private static void JoinLine(StringBuilder paragraph, string text, Vocabulary vocabulary)
        {
            if (text.Length > 0 && paragraph.Length > 1 && paragraph[^1] == '-' && char.IsLetter(paragraph[^2]) && char.IsLetter(text[0]))
            {
                var before = LastWord(paragraph.ToString(0, paragraph.Length - 1)).ToLowerInvariant();
                var match = Regex.Match(text, @"^[\p{L}\p{M}'’-]+");
                var after = match.Value.Trim('-', '\'', '’').ToLowerInvariant();
                if (char.IsUpper(text[0]) || KeepsHyphen(before, after, vocabulary))
                {
                    paragraph.Append(text); // "narrative-changing": the hyphen stays, no space
                    return;
                }
                paragraph.Length--; // "exam-ple"
                paragraph.Append(text);
                return;
            }
            paragraph.Append(' ').Append(text);
        }

        private static bool KeepsHyphen(string before, string after, Vocabulary vocabulary)
        {
            if (before.Length == 0 || after.Length == 0) return false;
            if (vocabulary.Hyphenated.Contains(before + "-" + after)) return true;
            if (vocabulary.Words.ContainsKey(before + after)) return false;
            // Neither form appears whole elsewhere: two words of their own make a compound.
            return before.Length >= 3 && after.Length >= 3 && vocabulary.Words.GetValueOrDefault(before) >= 2 && vocabulary.Words.GetValueOrDefault(after) >= 2;
        }

        private static string LastWord(string text)
        {
            var match = Regex.Match(text, @"[\p{L}\p{M}'’-]+$");
            return match.Success ? match.Value.Trim('-', '\'', '’') : "";
        }

        // The words of one line as Markdown: links kept, and a bold phrase at the start of a paragraph that runs into
        // ordinary text kept as bold (a "run-in heading").
        private static string Markup(IReadOnlyList<WordBox> words, ref string openLink, bool runIn)
        {
            var boldPrefix = 0;
            if (runIn)
            {
                while (boldPrefix < words.Count && words[boldPrefix].Bold) boldPrefix++;
                if (boldPrefix == words.Count || boldPrefix == 0 || !char.IsLetterOrDigit(words[0].Text[0])) boldPrefix = 0;
            }
            var sb = new StringBuilder();
            for (var i = 0; i < words.Count;)
            {
                var uri = words[i].Uri;
                if (uri == null && words[i].Mono && !(boldPrefix > 0 && i == 0))
                {
                    openLink = null;
                    var code = new List<string>();
                    while (i < words.Count && words[i].Mono && words[i].Uri == null) code.Add(words[i++].Text);
                    if (sb.Length > 0 && sb[^1] != ' ') sb.Append(' ');
                    sb.Append(MarkdownText.CodeSpan(string.Join(" ", code)));
                    continue;
                }
                if (uri == null)
                {
                    openLink = null;
                    if (boldPrefix > 0 && i == 0)
                    {
                        sb.Append("**").Append(Plain(string.Join(" ", words.Take(boldPrefix).Select(w => w.Text)))).Append("** ");
                        i = boldPrefix;
                        continue;
                    }
                    if (sb.Length > 0 && sb[^1] != ' ') sb.Append(' ');
                    sb.Append(Plain(words[i].Text));
                    i++;
                    continue;
                }
                var run = new List<WordBox>();
                if (i > 0 && openLink == uri) openLink = null; // only a run at the start of a line carries on from the line before
                while (i < words.Count && words[i].Uri == uri) run.Add(words[i++]);
                if (sb.Length > 0 && sb[^1] != ' ') sb.Append(' ');
                sb.Append(LinkMarkup(run, uri, ref openLink));
            }
            return sb.ToString().TrimEnd();
        }

        // A web address in the text is written as the address (a link that wrapped onto the next line carries on
        // from the line before and is written once); any other link text is a Markdown link.
        private static string LinkMarkup(List<WordBox> run, string uri, ref string openLink)
        {
            var text = string.Join("", run.Select(w => w.Text));
            var looksLikeAddress = Regex.IsMatch(text, @"^(https?://|www\.|ftp://|mailto:)", RegexOptions.IgnoreCase) || (openLink == uri);
            if (!looksLikeAddress)
            {
                openLink = null;
                // The full stop, comma or bracket the link rectangle happens to cover belongs to the sentence.
                var label = string.Join(" ", run.Select(w => w.Text));
                var before = Regex.Match(label, @"^[(\[“""‘']+").Value;
                var after = Regex.Match(label.Substring(before.Length), @"[.,;:!?)\]”""’']+$").Value;
                var core = label.Substring(before.Length, label.Length - before.Length - after.Length);
                if (core.Length == 0) return Plain(label);
                return Plain(before) + "[" + Plain(core) + "](" + EscapeUri(uri) + ")" + Plain(after);
            }
            // Punctuation after the address ("…system-card,") belongs to the sentence, not to the link.
            var suffix = Regex.Match(text, @"[.,;:!?)\]]+$").Value;
            if (uri.EndsWith(suffix, StringComparison.Ordinal) && suffix.Length > 0) suffix = "";
            if (openLink == uri) return Plain(suffix);
            openLink = uri;
            return "<" + EscapeUri(uri, parentheses: false) + ">" + Plain(suffix);
        }

        // What would end or break the Markdown around an address (a space, a bracket, a control character) is written as %XX.
        private static string EscapeUri(string uri, bool parentheses = true) =>
            Regex.Replace(uri, parentheses ? @"[\s<>()\\\x00-\x1F]" : @"[\s<>\\\x00-\x1F]",
                m => string.Concat(Encoding.UTF8.GetBytes(m.Value).Select(b => "%" + b.ToString("X2"))));

        private static string Plain(string text) => MarkdownText.EscapeInline(Regex.Replace(text, @"\s+", " ").Trim());

        // --- A page ---

        private static List<Line> ReadPage(Page page)
        {
            var words = ReadWords(page);
            if (words.Count == 0) return new List<Line>();
            AttachLinks(page, words);

            // Tables drawn with rules first: their words leave the text, and a line that holds the finished table
            // takes their place.
            var tableLines = new List<Line>();
            foreach (var table in FindRuledTables(page, words))
            {
                foreach (var word in table.Words) words.Remove(word);
                tableLines.Add(table.Line);
            }
            // Then figures: the words of a drawn one (axis labels, a legend, the boxes of a diagram) leave the text too, and a placeholder
            // that the caption is joined to takes their place. Words over a picture stay: a picture holds no text of the PDF's, so what is
            // written over it was put there to be read (a title on a photograph).
            foreach (var (left, bottom, right, top, picture) in FindFigures(page, words, tableLines))
            {
                var box = new WordBox { Text = "", Left = left, Right = right, Top = top, Bottom = bottom, Size = 0 };
                if (!picture)
                {
                    var (gone, kept) = FigureWords(words, left, bottom, right, top);
                    if (gone == null) continue; // a panel of text in a decorated box
                    foreach (var word in gone) words.Remove(word);
                    // (the placeholder covers the figure's own words, and starts under a title kept above them)
                    if (gone.Count > 0)
                    {
                        var (goneTop, goneBottom) = (gone.Max(w => w.Top), gone.Min(w => w.Bottom));
                        var above = kept.Where(l => l.Bottom > (goneTop + goneBottom) / 2).Select(l => l.Bottom - 0.5).DefaultIfEmpty(goneTop).Min();
                        box = new WordBox { Text = "", Left = gone.Min(w => w.Left), Right = gone.Max(w => w.Right), Top = Math.Max(Math.Min(goneTop, above), goneBottom), Bottom = goneBottom, Size = 0 };
                    }
                }
                tableLines.Add(new Line { TableMarkdown = FigureMark, Words = { box } });
            }
            return PageLines(words, tableLines, page.Number, page.Width, page.Height).ToList();
        }

        // Letters → words. Only the text that runs the way most of the page does (a margin stamp is rotated), and a word
        // splits wherever the gap between two letters is as wide as a space: PdfPig's own extractor merged "As large"
        // when the justified space was only slightly over its limit.
        private static List<WordBox> ReadWords(Page page)
        {
            var letters = page.Letters.Where(l => !string.IsNullOrWhiteSpace(l.Value)).ToList();
            if (letters.Count == 0) return new List<WordBox>();
            var orientation = letters.GroupBy(l => l.TextOrientation).OrderByDescending(g => g.Count()).First().Key;
            var kept = page.Letters.Where(l => l.TextOrientation == orientation).ToList();
            var result = new List<WordBox>();
            foreach (var word in NearestNeighbourWordExtractor.Instance.GetWords(kept))
            {
                if (string.IsNullOrWhiteSpace(word.Text) || word.Letters.Count == 0) continue;
                foreach (var part in SplitAtSpaces(word.Letters)) result.Add(part);
            }
            return result;
        }

        private static IEnumerable<WordBox> SplitAtSpaces(IReadOnlyList<Letter> letters)
        {
            var ordered = letters.Where(l => !string.IsNullOrWhiteSpace(l.Value)).OrderBy(l => l.StartBaseLine.X).ToList();
            if (ordered.Count == 0) yield break;
            var group = new List<Letter> { ordered[0] };
            for (var i = 1; i < ordered.Count; i++)
            {
                var previous = ordered[i - 1];
                var size = Math.Max(Math.Max(previous.PointSize, ordered[i].PointSize), 1);
                // Measured from where one letter's advance ends to where the next begins (not between the drawn shapes,
                // which leave room around a narrow "1"); a justified space can be as small as 0.2 em.
                if (ordered[i].StartBaseLine.X - previous.EndBaseLine.X > size * 0.12)
                {
                    yield return Box(group);
                    group = new List<Letter>();
                }
                group.Add(ordered[i]);
            }
            yield return Box(group);
        }

        private static WordBox Box(List<Letter> letters)
        {
            // Letters smaller than the word's own and set lower or higher are an index or an exponent (𝑇 with "LLM" below it): they
            // are written after "_" or "^" (T_LLM, K^xy), and the word keeps the size and place of its own letters, so it stays on
            // its line. A raised footnote mark is written as it is (ScriptText).
            var largest = letters.Max(l => l.PointSize);
            var own = largest > 0 ? letters.Where(l => l.PointSize >= largest * 0.85).ToList() : letters;
            var baseline = Median(own.Select(l => l.StartBaseLine.Y));
            // (maths is decided by the word's own letters: a raised maths-font ∗ after "authors" is still a footnote mark)
            var math = own.Any(IsMathLetter);
            var size = Median(own.Select(l => l.PointSize));
            if (size <= 0) size = 10;
            var runs = new List<(int Script, string Text, double Baseline)>();
            foreach (var letter in letters)
            {
                var offset = letter.StartBaseLine.Y - baseline;
                var script = largest > 0 && letter.PointSize < largest * 0.85 && Math.Abs(offset) > largest * 0.12 && Math.Abs(offset) < largest * 0.6 ? Math.Sign(offset) : 0;
                if (runs.Count > 0 && runs[^1].Script == script) runs[^1] = (script, runs[^1].Text + letter.Value, letter.StartBaseLine.Y);
                else runs.Add((script, letter.Value, letter.StartBaseLine.Y));
            }
            var text = new StringBuilder();
            // A raised footnote mark touching the first word of its note ("1" then "This"): kept apart ("1 This") and remembered, so
            // the note is still known by its mark (StartsWithMark).
            var leadingMark = runs.Count > 1 && runs[0].Script > 0 && Regex.IsMatch(runs[0].Text, @"^[\d∗*†‡§¶]+$");
            for (var i = 0; i < runs.Count; i++)
                text.Append(i == 0 ? runs[i].Text + (leadingMark ? " " : "") : ScriptText(runs[i].Script, runs[i].Text, math, i < runs.Count - 1, text.ToString()));
            var bottom = own.Min(l => l.GlyphRectangle.Bottom);
            var top = own.Max(l => l.GlyphRectangle.Top);
            // Some fonts (maths italics, a decimal point) report a glyph with no height: size it from the type size, on the
            // baseline, so it overlaps the line it stands in.
            if (top - bottom < size * 0.3) top = bottom + size * 0.72;
            var wordText = StripSignVariants(MathLetters(Unligature(text.ToString().Trim())));
            return new WordBox
            {
                Text = wordText,
                Scripts = BoxScripts(runs, math, wordText),
                Left = letters.Min(l => l.GlyphRectangle.Left),
                Right = letters.Max(l => l.GlyphRectangle.Right),
                Top = top,
                Bottom = bottom,
                Size = size,
                Baseline = baseline,
                IsMath = math,
                LeadingMark = leadingMark,
                Bold = letters.Count(l => IsBoldFont(l.FontName)) * 2 > letters.Count,
                Mono = letters.Count(l => IsMonoFont(l.FontName)) * 2 > letters.Count,
                Advance = Median(letters.Select(l => l.EndBaseLine.X - l.StartBaseLine.X)),
            };
        }

        // The scripts of a word whose letters are its own then an index, an exponent or both (p^x, F_s^y), kept for AttachScripts, which
        // may find more pieces of them set as words of their own; null for anything else, or when the parts do not make the word's text.
        private static Scripts BoxScripts(List<(int Script, string Text, double Baseline)> runs, bool math, string wordText)
        {
            if (runs.Count is < 2 or > 3 || runs[0].Script != 0 || runs.Skip(1).Any(r => r.Script == 0) || (runs.Count == 3 && runs[1].Script == runs[2].Script))
                return null;
            static string Clean(string s) => StripSignVariants(MathLetters(Unligature(s)));
            var scripts = new Scripts { Base = Clean(runs[0].Text), IndexFirst = runs[1].Script < 0, LastDir = runs[^1].Script };
            var before = runs[0].Text;
            for (var i = 1; i < runs.Count; i++)
            {
                var run = new ScriptRun { Raw = Clean(runs[i].Text), Baseline = runs[i].Baseline };
                run.Text = ScriptText(runs[i].Script, run.Raw, math, i < runs.Count - 1, before);
                before += run.Text;
                scripts.SetRun(runs[i].Script, run);
            }
            return scripts.Text == wordText ? scripts : null;
        }

        // An index (script -1) or an exponent (+1) as linear text: "_s", "^xy", in braces when more of the word follows ("x_{ij}k").
        // A raised footnote mark (digits or ∗ † ‡ § ¶: "denoted r.4", "authors∗") stays as it is; anything else raised (letters, ⊥, ′,
        // °, −) is an exponent, and so are raised digits after a maths letter or a short whole number (10^6, which "106" would misread;
        // after a decimal, a version or a year, "2.1" then 19, or a name with a number, "Model2" then 1, they are a mark).
        private static string ScriptText(int script, string text, bool math, bool more, string before)
        {
            var markText = Regex.IsMatch(text, @"^[\d∗*†‡§¶,]+$");
            var powerOfNumber = Regex.IsMatch(before, @"(^|[^\p{L}\d.,_])\d{1,3}$") && Regex.IsMatch(text, @"^[\d.,]+$");
            var mark = markText && ((!math && !powerOfNumber) || Regex.IsMatch(before, @"[.,;:!?)\]”""’]$"));
            var marker = script < 0 ? "_" : script > 0 && !mark ? "^" : "";
            if (marker.Length == 0) return text;
            return marker + (more && text.Length > 1 ? "{" + text + "}" : text);
        }

        private static readonly Regex MathFont = new(@"Math|CMMI|CMSY|CMEX|MSBM|MSAM|txmi|txsy|txex|rtxmi|STIX", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static bool IsMathLetter(Letter letter) =>
            MathFont.IsMatch(letter.FontName ?? "") || (letter.Value.Length == 1 && LetterlikeMath.Contains(letter.Value[0]))
            || (letter.Value.Length == 2 && char.IsSurrogatePair(letter.Value[0], letter.Value[1])
                && char.ConvertToUtf32(letter.Value[0], letter.Value[1]) is >= 0x1D400 and <= 0x1D7FF);

        // The letters of the maths alphabets that Unicode had already (U+2102 to U+2134) and so left out of U+1D400 on: ℝ, ℕ, ℤ, ℎ...
        private const string LetterlikeMath = "ℂℊℋℌℍℎℐℑℒℓℕℙℚℛℜℝℤℨℬℭℯℰℱℳℴ";

        // The maths alphabet (𝑇, 𝐾, 𝜌, ℝ: italic, bold, script, double-struck letters of U+1D400 to U+1D7FF and the ones before it) as
        // ordinary letters, which read and search as the same letter: T, K, ρ, R.
        private static string MathLetters(string text)
        {
            if (!text.Any(c => char.IsSurrogate(c) || LetterlikeMath.Contains(c))) return text;
            var sb = new StringBuilder(text.Length);
            for (var i = 0; i < text.Length; i++)
            {
                if (i + 1 < text.Length && char.IsSurrogatePair(text[i], text[i + 1]) && char.ConvertToUtf32(text[i], text[i + 1]) is >= 0x1D400 and <= 0x1D7FF)
                {
                    sb.Append(text.Substring(i, 2).Normalize(NormalizationForm.FormKC));
                    i++;
                    continue;
                }
                sb.Append(LetterlikeMath.Contains(text[i]) ? text[i].ToString().Normalize(NormalizationForm.FormKC) : text[i].ToString());
            }
            return sb.ToString();
        }

        // Links to web addresses (and e-mail): the words they cover carry the address. Links inside the document
        // (a citation jumping to the reference list) are not kept.
        private static void AttachLinks(Page page, List<WordBox> words)
        {
            List<LinkBox> links;
            try
            {
                links = page.GetAnnotations()
                    .Where(a => a.Action is UriAction { Uri: { Length: > 0 } u } && Regex.IsMatch(u, @"^(https?|ftp)://|^mailto:", RegexOptions.IgnoreCase))
                    .Select(a => new LinkBox
                    {
                        Left = a.Rectangle.Left,
                        Right = a.Rectangle.Right,
                        Top = a.Rectangle.Top,
                        Bottom = a.Rectangle.Bottom,
                        Uri = ((UriAction)a.Action).Uri,
                    }).ToList();
            }
            catch
            {
                return; // damaged annotations: the text is still worth having
            }
            if (links.Count == 0) return;
            foreach (var word in words)
            {
                var cx = (word.Left + word.Right) / 2;
                var cy = word.Center;
                var link = links.FirstOrDefault(l => cx >= l.Left && cx <= l.Right && cy >= Math.Min(l.Bottom, l.Top) && cy <= Math.Max(l.Bottom, l.Top));
                if (link != null) word.Uri = link.Uri;
            }
        }

        // Words of one page → lines in reading order. The page is cut into blocks wherever there is empty space (the
        // classic "XY cut"): a full-width gap between a title, the columns of text, a figure and its caption; a vertical gap
        // between columns when both sides are running text. Each block is read top to bottom, blocks in order, so a page
        // with columns above a diagram, or three columns of different lengths, is read the way a person reads it.
        private static IEnumerable<Line> PageLines(List<WordBox> words, List<Line> tableLines, int pageNumber, double width, double height)
        {
            // A finished table takes part as a box the size of the table, so the blocks around it are cut correctly.
            var tables = new Dictionary<WordBox, Line>();
            foreach (var table in tableLines)
            {
                table.Page = pageNumber;
                tables[table.Words[0]] = table;
            }
            // The strips at the top and bottom of the page (running header, footer, page number) are lines of their own: cut into
            // columns they would come out in pieces that differ from page to page, and no longer be recognised as repeated.
            bool InEdge(WordBox w) => w.Center > height * 0.93 || w.Center < height * 0.07;
            var edgeWords = words.Where(InEdge).ToList();
            var bodyWords = words.Where(w => !InEdge(w)).ToList();
            var all = new List<WordBox>(bodyWords);
            all.AddRange(tables.Keys);
            var bodySize = Mode(bodyWords.SelectMany(w => Enumerable.Repeat(Math.Round(w.Size, 1), w.Text.Length)));
            if (bodySize <= 0) bodySize = 10;
            var blocks = new List<List<WordBox>>();
            Cut(all, blocks, bodySize, 0);

            var ordered = new List<Line>();
            var edgeLines = GroupLines(edgeWords, pageNumber);
            foreach (var line in edgeLines) { line.IsEdge = true; line.RelY = line.Bottom / height; }
            ordered.AddRange(edgeLines.Where(l => l.Top > height * 0.5));
            foreach (var block in blocks)
            {
                var lines = BlockLines(block.Where(w => !tables.ContainsKey(w)).ToList(), pageNumber, width, height);
                var blockTables = block.Where(w => tables.ContainsKey(w)).Select(w => tables[w]).ToList();
                if (blockTables.Count == 0) { ordered.AddRange(lines); continue; }
                // Tables sit among the block's lines where they are on the page. A figure never stands between lines that run beside or
                // across it (a chart to the right of a slide's title and text, decorations behind a contents list): a figure beside the
                // text comes after the block's text, one across lines comes after the lowest of them.
                bool Across(Line t, Line l) => l.Top > t.Bottom && l.Bottom < t.Top;
                bool Beside(Line t) => t.TableMarkdown == FigureMark && lines.Any(l => Across(t, l))
                    && !lines.Any(l => Across(t, l) && l.Left < t.Words[0].Right && l.Words.Max(w => w.Right) > t.Words[0].Left);
                double Place(Line l) => l.TableMarkdown != FigureMark || !lines.Any(x => Across(l, x)) ? l.Top : lines.Where(x => Across(l, x)).Min(x => x.Bottom) - 0.01;
                var merged = lines.Concat(blockTables.Where(t => !Beside(t))).OrderByDescending(Place).ToList();
                merged.AddRange(blockTables.Where(Beside));
                ordered.AddRange(merged);
            }
            ordered.AddRange(edgeLines.Where(l => l.Top <= height * 0.5));
            return ordered;
        }

        // Cuts a set of words into blocks: by a vertical gap when the two sides are columns of text, else by a large
        // horizontal gap; what cannot be cut further is a block.
        private static void Cut(List<WordBox> words, List<List<WordBox>> blocks, double bodySize, int depth)
        {
            if (words.Count < 12 || depth > 10)
            {
                blocks.Add(words);
                return;
            }
            var x = FindVerticalCut(words, bodySize);
            if (x != null)
            {
                Cut(words.Where(w => (w.Left + w.Right) / 2 < x.Value).ToList(), blocks, bodySize, depth + 1);
                Cut(words.Where(w => (w.Left + w.Right) / 2 >= x.Value).ToList(), blocks, bodySize, depth + 1);
                return;
            }
            var y = FindHorizontalCut(words, bodySize);
            if (y != null)
            {
                Cut(words.Where(w => w.Center >= y.Value).ToList(), blocks, bodySize, depth + 1);
                Cut(words.Where(w => w.Center < y.Value).ToList(), blocks, bodySize, depth + 1);
                return;
            }
            blocks.Add(words);
        }

        // The widest empty vertical strip, if the text on both sides is made of lines of words (columns), not cells.
        private static double? FindVerticalCut(List<WordBox> words, double bodySize)
        {
            // Columns can be close together (a journal's are often 6 points apart); a strip that stays empty down a whole block
            // of running text is not a coincidence of word gaps.
            var minGap = Math.Max(4.0, bodySize * 0.4);
            var gaps = EmptyStrips(words.Select(w => (w.Left, w.Right)), minGap);
            foreach (var (a, b) in gaps.OrderByDescending(g => g.B - g.A))
            {
                var x = (a + b) / 2;
                var left = words.Where(w => (w.Left + w.Right) / 2 < x).ToList();
                var right = words.Where(w => (w.Left + w.Right) / 2 >= x).ToList();
                if (left.Count < 6 || right.Count < 6) continue;
                if (IsRunningText(left) && IsRunningText(right)) return x;
            }
            return null;
        }

        // A large empty horizontal strip: between a title and the text, a text and a figure, a figure and its caption.
        private static double? FindHorizontalCut(List<WordBox> words, double bodySize)
        {
            var minGap = Math.Max(8.0, bodySize * 1.1);
            var gaps = EmptyStrips(words.Where(w => w.Text.Length > 0 || w.Size == 0).Select(w => (w.Bottom, w.Top)), minGap);
            var best = gaps.OrderByDescending(g => g.B - g.A).Select(g => ((double, double)?)g).FirstOrDefault();
            if (best == null) return null;
            var y = (best.Value.Item1 + best.Value.Item2) / 2;
            return words.Count(w => w.Center >= y) >= 3 && words.Count(w => w.Center < y) >= 3 ? y : null;
        }

        // The gaps (at least minGap wide) between the intervals, which are merged where they overlap.
        private static List<(double A, double B)> EmptyStrips(IEnumerable<(double From, double To)> intervals, double minGap)
        {
            var sorted = intervals.Select(i => (From: Math.Min(i.From, i.To), To: Math.Max(i.From, i.To))).OrderBy(i => i.From).ToList();
            var gaps = new List<(double, double)>();
            if (sorted.Count == 0) return gaps;
            var end = sorted[0].To;
            foreach (var interval in sorted.Skip(1))
            {
                if (interval.From - end >= minGap) gaps.Add((end, interval.From));
                end = Math.Max(end, interval.To);
            }
            return gaps;
        }

        // Lines of several words each, as in prose; a table's cells are short.
        private static bool IsRunningText(List<WordBox> words)
        {
            var lines = GroupLines(words.Select(Clone).ToList(), 0);
            if (lines.Count < 3) return false;
            var perLine = lines.Select(l => l.Words.Count).OrderBy(c => c).ToList();
            // Words, not figures: a column of amounts ("119 502 170 299") has several "words" per line too.
            var wordLike = words.Count(w => w.Text.Count(char.IsLetter) >= Math.Max(2, w.Text.Length / 2));
            return perLine[perLine.Count / 2] >= 4 && wordLike >= words.Count * 0.7;
        }

        // The lines of one block, with the page's old handling of a title across two columns kept for blocks that hold both.
        private static List<Line> BlockLines(List<WordBox> words, int pageNumber, double width, double height)
        {
            if (words.Count == 0) return new List<Line>();
            var left = words.Min(w => w.Left);
            var gutter = FindGutter(words, left, words.Max(w => w.Right) - left);
            var all = JoinEquations(GroupLines(words, pageNumber));
            foreach (var line in all)
            {
                line.IsEdge = line.Top > height * 0.93 || line.Bottom < height * 0.07;
                line.RelY = line.Bottom / height;
            }
            if (gutter == null)
                return all;

            var g = gutter.Value;
            var ordered = new List<Line>();
            var leftLines = new List<Line>();
            var rightLines = new List<Line>();
            void FlushColumns()
            {
                ordered.AddRange(leftLines);
                ordered.AddRange(rightLines);
                leftLines.Clear();
                rightLines.Clear();
            }
            foreach (var line in all)
            {
                if (line.Words.Any(w => w.Left < g && w.Right > g))
                {
                    FlushColumns();
                    ordered.Add(line);
                    continue;
                }
                var l = line.Words.Where(w => w.Right <= g).ToList();
                var r = line.Words.Where(w => w.Left >= g).ToList();
                if (l.Count > 0) leftLines.Add(new Line { Page = pageNumber, Words = l, IsEdge = line.IsEdge, RelY = line.RelY });
                if (r.Count > 0) rightLines.Add(new Line { Page = pageNumber, Words = r, IsEdge = line.IsEdge, RelY = line.RelY });
            }
            FlushColumns();
            return ordered;
        }

        private static List<Line> GroupLines(List<WordBox> words, int pageNumber)
        {
            // Each line is matched against its "core" word — the largest one so far — rather than the
            // first: a small superscript (a footnote number) would otherwise anchor the line and push
            // short words like "non" onto a line of their own.
            var lines = new List<(WordBox Core, Line Line)>();
            foreach (var word in words.OrderByDescending(w => w.Size).ThenByDescending(w => w.Center))
            {
                var index = lines.FindIndex(x =>
                {
                    var overlap = Math.Min(x.Core.Top, word.Top) - Math.Max(x.Core.Bottom, word.Bottom);
                    return overlap >= 0.5 * Math.Min(x.Core.Height, word.Height);
                });
                // A smaller word (an exponent, an index, a footnote mark) whose middle is inside a line belongs to it, even when the
                // line's core is a tall glyph that it overlaps too little ("=" in a maths font reaches above the letters). It must stand
                // next to a word of that line: a small label far to the right at the same height is not part of it.
                if (index < 0 && word.Text.Length > 0)
                    index = lines.Select((x, i) => (x, i))
                        .Where(p => word.Size < p.x.Core.Size * 0.85 && word.Center >= p.x.Line.Bottom - p.x.Core.Size * 0.25 && word.Center <= p.x.Line.Top + p.x.Core.Size * 0.25
                            && p.x.Line.Words.Any(w => Math.Max(w.Left - word.Right, word.Left - w.Right) < p.x.Core.Size * 1.5))
                        .OrderBy(p => Math.Abs((p.x.Line.Top + p.x.Line.Bottom) / 2 - word.Center)).Select(p => p.i).DefaultIfEmpty(-1).First();
                if (index >= 0) lines[index].Line.Words.Add(word);
                else lines.Add((word, new Line { Page = pageNumber, Words = { word } }));
            }
            foreach (var (_, line) in lines)
            {
                line.Words.Sort((a, b) => a.Left.CompareTo(b.Left));
                line.Words = MergeTouching(AttachScripts(line.Words));
            }
            return lines.Select(x => x.Line).OrderByDescending(l => l.Top).ToList();
        }

        // A smaller word set lower or higher than its line, right after a word, is that word's index or exponent ("K" then a
        // raised "xy"): it is written onto the word (K^xy, p_s), so it does not stand apart in the sentence.
        internal static List<WordBox> AttachScripts(List<WordBox> sorted)
        {
            if (sorted.Count < 2) return sorted;
            // (the size of the line's largest words: on a short line "K" and a raised "xy", the smaller letters are the more; not a ∑,
            // which can be set larger than the letters)
            var lineSize = sorted.Where(w => w.Text.Length > 0 && !IsBigSign(w)).Select(w => w.Size).DefaultIfEmpty(0).Max();
            if (lineSize <= 0) return sorted;
            var own = sorted.Where(w => w.Size >= lineSize * 0.85 && w.Size <= lineSize && w.Text.Length > 0 && !IsBigSign(w)).ToList();
            if (own.Count == 0) return sorted;
            var baseline = Median(own.Select(w => w.Baseline));
            var result = new List<WordBox>();
            // what was attached to a word: pieces of one script set as separate words ("x" and "y" raised after "K") are one script, and
            // the index and the exponent are kept apart, so that a piece of one between pieces of the other leaves it whole (sim_s^xy);
            // they are kept on the word (WordBox.Scripts), so that a later pass, or what Box put together, goes on with them
            var attached = new HashSet<WordBox>(); // (the words this pass attached to)
            static Scripts Kept(WordBox w) => w.Scripts != null && w.Scripts.Text == w.Text ? w.Scripts : null;
            for (var i = 0; i < sorted.Count; i++)
            {
                var word = sorted[i];
                var last = result.Count > 0 ? result[^1] : null;
                var offset = word.Baseline - baseline;
                var gap = last == null ? double.MaxValue : word.Left - last.Right;
                // (within half a line: further down is the next line of a table cell, set a little smaller, not an index; and smaller than
                // the word it follows: two small words side by side in a table heading are words)
                // (a script goes on only with short pieces, "x" then "y"; small words after a script are a phrase in small type, words of
                // their own)
                var prior = last != null && attached.Contains(last) ? Kept(last) : null;
                if (prior != null && prior.LastDir == Math.Sign(offset) && (word.Text.Length > 3 || (prior.Run(prior.LastDir)?.Raw?.Length ?? 0) > 3)) { result.Add(word); continue; }
                // (an index set under the exponent the word already has, or an exponent over its index, starts left of where that script
                // ends: it is stacked on the same word, sim with xy over s; read from the word's text, so that it also holds when the
                // script was attached by an earlier pass. So is a piece of the script the word keeps on its side, at its height, behind an
                // index of the other side that grew wider than it: y after sim_{stu}^x)
                var kept = last != null ? Kept(last) : null;
                var stacked = last != null && gap <= -lineSize * 0.3 && word.Left >= last.Left && word.Right <= last.Right + lineSize * 0.3
                    && ((offset < 0 ? TrailingExponent : TrailingIndex).IsMatch(last.Text)
                        || (kept?.Run(Math.Sign(offset)) is { Raw: not null } side && Math.Abs(side.Baseline - word.Baseline) < lineSize * 0.1));
                // (and raised or lowered from the word it follows too, by its own size: small letters on that word's baseline are not its script)
                if (last != null && word.Text.Length > 0 && last.Text.Length > 0 && word.Size < lineSize * 0.85 && word.Size < last.Size * 0.85 && Math.Abs(offset) > lineSize * 0.12
                    && Math.Abs(offset) < lineSize * 0.6 && Math.Sign(word.Baseline - last.Baseline) == Math.Sign(offset) && Math.Abs(word.Baseline - last.Baseline) > last.Size * 0.12
                    && ((gap < lineSize * 0.3 && gap > -lineSize * 0.3) || stacked) && last.Uri == word.Uri)
                {
                    var math = last.IsMath; // (by the word it follows, not by the raised sign)
                    var next = i + 1 < sorted.Count ? sorted[i + 1] : null;
                    var more = next != null && next.Left - word.Right < lineSize * 0.05;
                    var dir = Math.Sign(offset);
                    var scripts = kept;
                    if (scripts == null)
                    {
                        scripts = new Scripts { Base = last.Text };
                        // (an exponent written into the text with nothing kept of it, the index now stacked under it: it stays as written)
                        var earlier = (dir < 0 ? TrailingExponent : TrailingIndex).Match(last.Text);
                        if (stacked && earlier.Success)
                        {
                            scripts.Base = last.Text[..earlier.Index];
                            scripts.SetRun(-dir, new ScriptRun { Text = earlier.Value });
                        }
                        last.Scripts = scripts;
                    }
                    attached.Add(last);
                    var run = scripts.Run(dir);
                    if (run != null && (run.Raw == null || Math.Abs(run.Baseline - word.Baseline) >= lineSize * 0.1))
                    {
                        // a script set at another height than the run of its side: a script of the whole, K^x^y
                        scripts.Base = scripts.Text;
                        scripts.SetRun(1, null);
                        scripts.SetRun(-1, null);
                        scripts.IndexFirst = false;
                        run = null;
                    }
                    if (run == null)
                    {
                        run = new ScriptRun { Raw = "" };
                        scripts.SetRun(dir, run);
                        // (an index is written first when it comes first, or stacked under the exponent, as it is read: sim_s^xy; one that
                        // follows the exponent stays after it)
                        if (dir < 0) scripts.IndexFirst = scripts.Run(1) == null || word.Left < last.Right;
                        else if (scripts.Index != null) scripts.IndexFirst = true;
                    }
                    run.Raw += word.Text; // the same raised (or lowered) run goes on: K^xy, not K^x^y
                    run.Baseline = word.Baseline;
                    run.Text = ScriptText(dir, run.Raw, math, more, scripts.Base);
                    scripts.LastDir = dir;
                    last.Text = scripts.Text;
                    last.Right = Math.Max(last.Right, word.Right);
                    last.IsMath = math;
                    continue;
                }
                result.Add(word);
            }
            return result;
        }

        // The scripts attached to a word: its text without them, its index and its exponent (each the pieces it was made of, the height
        // of its last piece and how it is written), which comes first, and the side a piece was attached to last.
        internal sealed class ScriptRun
        {
            public string Raw; // null: written by an earlier pass, kept as it is
            public double Baseline;
            public string Text;
        }

        internal sealed class Scripts
        {
            public string Base;
            public ScriptRun Index, Exponent;
            public bool IndexFirst;
            public int LastDir;
            public ScriptRun Run(int dir) => dir < 0 ? Index : Exponent;
            public Scripts Copy() => new()
            {
                Base = Base, IndexFirst = IndexFirst, LastDir = LastDir,
                Index = Index == null ? null : new ScriptRun { Raw = Index.Raw, Baseline = Index.Baseline, Text = Index.Text },
                Exponent = Exponent == null ? null : new ScriptRun { Raw = Exponent.Raw, Baseline = Exponent.Baseline, Text = Exponent.Text },
            };
            public void SetRun(int dir, ScriptRun run) { if (dir < 0) Index = run; else Exponent = run; }
            public string Text => Base + (IndexFirst ? Index?.Text + Exponent?.Text : Exponent?.Text + Index?.Text);
        }

        // The exponent, or the index, at the end of a word with scripts: "^xy" in "sim^xy", "^{2}" in "w^{2}", "_s" in "p_s".
        private static readonly Regex TrailingExponent = new(@"\^(\{[^{}]*\}|[^\s{}^_]+)$", RegexOptions.Compiled);
        private static readonly Regex TrailingIndex = new(@"_(\{[^{}]*\}|[^\s{}^_]+)$", RegexOptions.Compiled);

        // --- Display formulas ---

        private static readonly Regex EquationNumber = new(@"^\(\d{1,3}[a-z]?\)$", RegexOptions.Compiled);
        private const string BigOperators = "∑∏∐∫∬∭∮⋃⋂⨁⨂⨀";

        private static readonly HashSet<string> LimitWords = new() { "sup", "inf", "max", "min", "lim", "argmax", "argmin", "limsup", "liminf" };

        // ∑, ∏, ∫...: a sign that makes a line a formula
        // Without the variation selectors that some fonts put after a maths sign ("∑︁"); after other characters (♥︎) they stay.
        internal static string StripSignVariants(string text) => Regex.Replace(text, "(?<=\\p{Sm})[\uFE00-\uFE0F]", "");

        // A numbered formula: its number at the end ("(3)"), and maths letters or a relation (a line of prose can end in "(2)" too).
        internal static bool IsNumberedEquation(List<WordBox> words)
        {
            var ws = words.Where(w => w.Text.Length > 0).ToList();
            return ws.Count > 0 && EquationNumber.IsMatch(ws[^1].Text) && ws.Any(w => w.IsMath || Regex.IsMatch(w.Text, "^[=<>≤≥≈∝∈≡±×·]$"));
        }

        private static bool IsBigSign(WordBox w) => w.Text.Length > 0 && BigOperators.Contains(w.Text[0]);

        // ...and, inside a formula, the words that take limits under them too (sup, max, min, lim)
        private static bool IsBigOperator(WordBox w) => IsBigSign(w) || (w.Text.Length > 0 && !w.Mono && LimitWords.Contains(w.Text));

        // Where a line's own letters stand: its words of the line's size, not a raised numerator or a tall ∑.
        private static double LineBaseline(Line line)
        {
            var size = line.Words.Where(w => w.Text.Length > 0).Select(w => w.Size).DefaultIfEmpty(0).Max();
            var own = line.Words.Where(w => w.Text.Length > 0 && !IsBigSign(w) && w.Size >= size * 0.85).ToList();
            return Median((own.Count > 0 ? own : line.Words).Select(w => w.Baseline));
        }

        // A formula set on lines of its own: the parts set above and below its line (the limits of a sum, the numerator and the
        // denominator of a fraction) are read as lines of their own and come out as loose pieces ("1 ∑", "N_s c ∈ C_s"). A line with
        // a big operator or an equation number takes the short lines of signs and maths letters just above and below it, and is
        // written on one line: what is over or under ∑ is its limits (∑_{c ∈ C_s}, ∑_{i=1}^{5}), a part above with a part right under
        // it is a fraction (1/N_s), the rest stands where it is.
        internal static List<Line> JoinEquations(List<Line> lines)
        {
            for (var i = 0; i < lines.Count; i++)
            {
                var main = lines[i];
                var mainWords = main.Words.Where(w => w.Text.Length > 0).ToList();
                if (mainWords.Count == 0 || mainWords.Count > 24) continue;
                var numbered = IsNumberedEquation(mainWords);
                if (!numbered && !mainWords.Any(IsBigSign)) continue;
                var size = mainWords.Max(w => w.Size);
                // (the size of the formula's letters, without a tall sum sign)
                var letterSize = mainWords.Where(w => !IsBigSign(w)).Select(w => w.Size).DefaultIfEmpty(size).Max();
                var baseline = LineBaseline(main);
                var body = mainWords.Where(w => !EquationNumber.IsMatch(w.Text)).ToList();
                if (body.Count == 0) continue;
                var (left, right) = (body.Min(w => w.Left) - size * 2, body.Max(w => w.Right) + size * 2);
                var operators = mainWords.Where(IsBigOperator).ToList();
                // (a part line is maths letters, signs and small type, or a few very short tokens: "N", "i=1"; prose has longer words)
                bool IsPart(Line n) =>
                    n.TableMarkdown == null && n.Words.Count is > 0 and <= 8 && Math.Abs(LineBaseline(n) - baseline) <= size * 1.6
                    && n.Words.Min(w => w.Left) >= left && n.Words.Max(w => w.Right) <= right
                    && !IsNumberedEquation(n.Words) // (the next numbered formula is a formula of its own)
                    // (not the last line of a sentence: a part that ends in a full stop is the limit of a big operator, each word set small
                    // right under or over it, where a limit is attached below; small type alone is no proof when the formula's letters are large)
                    && (!Regex.IsMatch(n.Text, @"(?<!\.\.)[.!?]$") || n.Words.All(w => w.Size < letterSize * 0.85 && Math.Abs(w.Baseline - baseline) > size * 0.25
                        && operators.Any(op => (w.Left + w.Right) / 2 >= op.Left - 2 && (w.Left + w.Right) / 2 <= op.Right + 2)))
                    && (n.Words.Count(w => w.IsMath || !w.Text.Any(char.IsLetter) || w.Size < size * 0.85) * 2 >= n.Words.Count
                        || (n.Words.Count <= 3 && n.Words.All(w => w.Text.Length <= 4)));
                List<Line> Parts()
                {
                    var found = new List<Line>();
                    for (var j = i - 1; j >= 0 && j >= i - 2 && IsPart(lines[j]); j--) found.Add(lines[j]);
                    for (var j = i + 1; j < lines.Count && j <= i + 2 && IsPart(lines[j]); j++) found.Add(lines[j]);
                    return found;
                }
                var parts = Parts();
                // (a part on the formula's own line brings its operator into it, a sup the line did not take, which joins it below: a limit
                // that ends in a full stop, told from prose by the operator over it, is then looked for again; an operator of a line that
                // is no part never joins, so it never takes a limit)
                var joining = parts.SelectMany(p => p.Words).Where(w => IsBigOperator(w) && Math.Abs(w.Baseline - baseline) <= size * 0.25).ToList();
                if (joining.Count > 0)
                {
                    operators.AddRange(joining);
                    parts = Parts();
                }
                if (parts.Count == 0) continue;

                // The index or exponent of a letter in a numerator or a denominator, set between the fraction's lines, was taken by the
                // formula's line (the index s of p^x over the bar): it goes back to the part whose word it stands over, on its side of the
                // line, and is attached there, p_s^x.
                var changed = new HashSet<Line>();
                foreach (var w in mainWords.Where(w => w.Size < letterSize * 0.85 && !IsBigSign(w) && Math.Abs(w.Baseline - baseline) > size * 0.12).ToList())
                {
                    var centre = (w.Left + w.Right) / 2;
                    var part = parts.Where(p => Math.Abs(LineBaseline(p) - baseline) > size * 0.25 && Math.Sign(LineBaseline(p) - baseline) == Math.Sign(w.Baseline - baseline)
                            && p.Words.Any(pw => pw.Text.Length > 0 && centre >= pw.Left - 1 && centre <= pw.Right + 1))
                        .OrderBy(p => Math.Abs(LineBaseline(p) - w.Baseline)).FirstOrDefault();
                    if (part == null) continue;
                    part.Words.Add(w);
                    mainWords.Remove(w);
                    changed.Add(part);
                }
                foreach (var part in changed) part.Words = AttachScripts(part.Words.OrderBy(w => w.Left).ToList());

                // (a word of a part line that stands on the formula's own line, such as "=" beside a fraction, is on that line)
                bool High(WordBox w) => w.Baseline > baseline + size * 0.25;
                bool Low(WordBox w) => w.Baseline < baseline - size * 0.25;
                var row = new List<WordBox>(mainWords);
                // Pieces of the formula's own line that its line did not take (a "sup" beside text of the other column at the same height,
                // with the indexes under it, made a part line of their own) join it before the limits and fractions are read, so a sup
                // gets its limit below. The small pieces of such a part line close to the line join too when they are the index or
                // exponent of a word (an index stacked under an exponent: sim_s^xy); the others stay limits and fraction parts.
                var onLine = parts.SelectMany(p => p.Words).Where(w => w.Text.Length > 0 && !High(w) && !Low(w)).ToList();
                var scripts = parts.Where(p => Math.Abs(LineBaseline(p) - baseline) <= size * 0.25).SelectMany(p => p.Words)
                    .Where(w => w.Text.Length > 0 && (High(w) || Low(w)) && w.Size < letterSize * 0.85 && Math.Abs(w.Baseline - baseline) < size * 0.45).ToList();
                if (onLine.Count + scripts.Count > 0)
                {
                    var joined = AttachScripts(row.Concat(onLine).Concat(scripts).OrderBy(w => w.Left).ToList());
                    row = joined.Where(w => !scripts.Contains(w)).ToList(); // (a piece that attached to no word stays a part)
                    var taken = onLine.Concat(scripts.Where(w => !joined.Contains(w))).ToHashSet();
                    foreach (var part in parts) part.Words.RemoveAll(taken.Contains);
                }
                var loose = parts.SelectMany(p => p.Words).Where(w => w.Text.Length > 0).ToList();
                // a big operator set on a line of its own (taller than the line) belongs to the formula's line
                foreach (var op in loose.Where(IsBigSign).ToList()) { row.Add(op); loose.Remove(op); }
                foreach (var op in row.Where(IsBigOperator).ToList())
                {
                    bool Over(WordBox w) => (w.Left + w.Right) / 2 >= op.Left - 2 && (w.Left + w.Right) / 2 <= op.Right + 2 && w.Size < size * 0.9;
                    var under = loose.Where(w => Over(w) && Low(w)).OrderBy(w => w.Left).ToList();
                    var over = loose.Where(w => Over(w) && High(w)).OrderBy(w => w.Left).ToList();
                    if (under.Count > 0) op.Text += "_{" + string.Join(" ", under.Select(w => w.Text)) + "}";
                    if (over.Count > 0) op.Text += "^{" + string.Join(" ", over.Select(w => w.Text)) + "}";
                    foreach (var w in under.Concat(over)) loose.Remove(w);
                }
                // fractions: the words above the line, in groups side by side, each over the words below it
                var aboveGroups = new List<List<WordBox>>();
                foreach (var w in loose.Where(High).OrderBy(w => w.Left))
                {
                    if (aboveGroups.Count > 0 && w.Left - aboveGroups[^1].Max(x => x.Right) < size * 0.6) aboveGroups[^1].Add(w);
                    else aboveGroups.Add(new List<WordBox> { w });
                }
                // (a word below belongs to one numerator: of those it reaches under, the one whose middle is nearest its own)
                double Middle(List<WordBox> ws) => (ws.Min(x => x.Left) + ws.Max(x => x.Right)) / 2;
                var owner = loose.Where(Low).ToDictionary(w => w, w => aboveGroups
                    .Where(g => w.Right > g.Min(x => x.Left) - 3 && w.Left < g.Max(x => x.Right) + 3)
                    .OrderBy(g => Math.Abs(Middle(g) - (w.Left + w.Right) / 2)).FirstOrDefault());
                foreach (var numerator in aboveGroups)
                {
                    var l = numerator.Min(w => w.Left);
                    var denominator = loose.Where(w => Low(w) && owner.TryGetValue(w, out var o) && o == numerator).OrderBy(w => w.Left).ToList();
                    if (denominator.Count == 0) continue;
                    // small parts stacked right after a word are its exponent and index (‖w‖ with 2 over 2), not a fraction
                    var stackedOn = row.Where(w => w.Right <= l + 1 && l - w.Right < size * 0.4).OrderByDescending(w => w.Right).FirstOrDefault();
                    if (stackedOn != null && numerator.Concat(denominator).All(w => w.Size < size * 0.85))
                    {
                        stackedOn.Text += "_{" + string.Join(" ", denominator.Select(w => w.Text)) + "}^{" + string.Join(" ", numerator.Select(w => w.Text)) + "}";
                        foreach (var w in numerator.Concat(denominator)) loose.Remove(w);
                        continue;
                    }
                    string Part(List<WordBox> ws)
                    {
                        var text = string.Join(" ", ws.Select(w => w.Text));
                        return ws.Count > 1 || Regex.IsMatch(text, @"[+\-−=±·×]") ? "(" + text + ")" : text;
                    }
                    var all = numerator.Concat(denominator).ToList();
                    row.Add(new WordBox
                    {
                        Text = Part(numerator) + "/" + Part(denominator),
                        Left = all.Min(w => w.Left), Right = all.Max(w => w.Right), Top = main.Top, Bottom = main.Bottom,
                        Size = size, Baseline = baseline, IsMath = true,
                    });
                    foreach (var w in all) loose.Remove(w);
                }
                row.AddRange(loose);
                main.Words = row.OrderBy(w => w.Left).ToList();
                foreach (var part in parts) lines.Remove(part);
                i = lines.IndexOf(main);
            }
            return lines;
        }

        // Pieces that touch with no space between them are one word: a number set in three fonts ("+78" "." "0"),
        // a word and the comma after it, a figure and its footnote mark.
        internal static List<WordBox> MergeTouching(List<WordBox> sorted)
        {
            var merged = new List<WordBox>();
            foreach (var word in sorted)
            {
                var last = merged.Count > 0 ? merged[^1] : null;
                var gap = last == null ? double.MaxValue : word.Left - last.Right;
                // Only a short piece (a decimal point, a comma, a sign, a footnote mark) joins its neighbour: two whole words that
                // merely sit close (tight type, a narrow headline) are still two words.
                if (last != null && gap <= Math.Max(last.Size, word.Size) * 0.05 && gap >= -Math.Max(last.Size, word.Size) * 0.4 && last.Uri == word.Uri
                    && (word.Text.Length <= 2 || last.Text.Length <= 2) && !(IsBulletMarker(last) && last.Text.Length == 1))
                {
                    var lastLength = last.Text.Length;
                    // a raised footnote mark at the start of a line touching the note's first word ("1" then "This"): kept apart and
                    // remembered, as Box does when they are one word
                    var leadingMark = merged.Count == 1 && Regex.IsMatch(last.Text, @"^[\d∗*†‡§¶]+$") && last.Size < word.Size * 0.85
                        && last.Baseline > word.Baseline + word.Size * 0.12;
                    if (leadingMark)
                    {
                        last.LeadingMark = true;
                        last.Baseline = word.Baseline;
                        last.Text += " ";
                    }
                    last.Text += word.Text;
                    last.Right = Math.Max(last.Right, word.Right);
                    last.Top = Math.Max(last.Top, word.Top);
                    last.Bottom = Math.Min(last.Bottom, word.Bottom);
                    last.Bold = (last.Bold ? lastLength : 0) + (word.Bold ? word.Text.Length : 0) > (lastLength + word.Text.Length) / 2.0;
                    last.Size = Math.Max(last.Size, word.Size);
                    last.Mono = last.Mono && word.Mono;
                    continue;
                }
                merged.Add(word);
            }
            return merged;
        }

        // A vertical strip in the middle of a block that almost no word crosses, with plenty of text
        // on both sides (a title across the top is the exception that lines are kept in place for).
        private static double? FindGutter(List<WordBox> words, double regionLeft, double width)
        {
            if (words.Count < 40) return null;
            double? best = null;
            var bestCrossing = int.MaxValue;
            for (var x = regionLeft + width * 0.35; x <= regionLeft + width * 0.65; x += 2)
            {
                var crossing = words.Count(w => w.Left < x && w.Right > x);
                if (crossing < bestCrossing) { bestCrossing = crossing; best = x; }
            }
            if (best == null || bestCrossing > words.Count * 0.03) return null;
            var g = best.Value;
            var leftCount = words.Count(w => w.Right <= g);
            var rightCount = words.Count(w => w.Left >= g);
            if (leftCount < words.Count * 0.25 || rightCount < words.Count * 0.25) return null;
            // A real gutter is empty for a while on both sides, not just a lucky line between words.
            var nearGutter = words.Count(w => w.Right > g - 6 && w.Left < g + 6);
            return nearGutter <= words.Count * 0.03 ? g : null;
        }

        // --- Tables drawn with rules ---

        internal sealed class RuledTable
        {
            public Line Line;
            public List<WordBox> Words;
        }

        // The horizontal rules of the page; the text between rules that holds columns is a table. A booktabs table has a
        // rule above and below the heading and one under the last row (and short rules under spanning headings).
        private static IEnumerable<RuledTable> FindRuledTables(Page page, List<WordBox> words)
        {
            var rules = new List<Rule>();
            try
            {
                if (page.Paths.Count > 4000) return Array.Empty<RuledTable>(); // a chart or a map, not a table
                foreach (var path in page.Paths)
                {
                    var box = path.GetBoundingRectangle();
                    if (box == null || box.Value.Height > 1.6 || box.Value.Width < 18) continue;
                    rules.Add(new Rule { Left = box.Value.Left, Right = box.Value.Right, Y = (box.Value.Top + box.Value.Bottom) / 2 });
                }
            }
            catch
            {
                return Array.Empty<RuledTable>();
            }
            rules = JoinRules(rules);
            var wide = rules.Where(r => r.Right - r.Left >= page.Width * 0.25).OrderByDescending(r => r.Y).ToList();
            if (wide.Count < 2) return Array.Empty<RuledTable>();

            var found = new List<RuledTable>();
            var used = new HashSet<Rule>();
            var i = 0;
            while (i < wide.Count - 1)
            {
                // The rules that line up with this one, one below the other, make up a candidate.
                var chain = new List<Rule> { wide[i] };
                for (var j = i + 1; j < wide.Count; j++)
                {
                    if (Math.Abs(wide[j].Left - wide[i].Left) <= 6 && Math.Abs(wide[j].Right - wide[i].Right) <= 6 && chain[^1].Y - wide[j].Y <= page.Height)
                        chain.Add(wide[j]);
                }
                // From a rule down to the farthest rule below it such that everything between holds columns: a booktabs table (top
                // rule, heading, rule, rows, rule) or a table with a rule under every row. Then on from there.
                // Running text between two rules (a paragraph above a table, a caption between two tables) is not part of a table,
                // and no table reaches across it.
                var prose = Enumerable.Range(0, chain.Count - 1).Select(m => HoldsProse(BetweenRules(words, chain[m].Y, chain[m + 1].Y, chain[m].Left, chain[m].Right))).ToArray();
                var k = 0;
                while (k + 1 < chain.Count)
                {
                    if (prose[k])
                    {
                        k++;
                        continue;
                    }
                    RuledTable table = null;
                    var end = -1;
                    var reach = k + 1;
                    while (reach < chain.Count - 1 && !prose[reach]) reach++;
                    for (var j = Math.Min(reach, k + 80); j > k && table == null; j--)
                    {
                        var between = BetweenRules(words, chain[k].Y, chain[j].Y, chain[k].Left, chain[k].Right);
                        if (!LooksTabular(between, j - k)) continue;
                        table = BuildRuledTable(words, rules, chain[k], chain[j]);
                        if (table != null) end = j;
                    }
                    if (table != null)
                    {
                        found.Add(table);
                        k = end;
                    }
                    else k++;
                }
                // Continue with the next rule that no chain has used yet (a table beside this one has rules of its own).
                foreach (var r in chain) used.Add(r);
                i = wide.FindIndex(i + 1, r => !used.Contains(r));
                if (i < 0) break;
            }
            // A word belongs to one table only.
            var taken = new HashSet<WordBox>();
            return found.Where(t => t.Words.All(w => taken.Add(w))).ToList();
        }

        // --- Figures ---

        // The placeholder of a figure; its caption is joined to it ("[Figure 2: Comparison of ...]", JoinFigureCaptions).
        private const string FigureMark = "[Figure]";
        private static readonly Regex FigureCaption = new(@"^(Figure|Fig\.|Abbildung|Figura|Rysunek|Ilustración)\s*\d+[a-z]?\s*[:.]", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // A figure (a chart, a diagram, a photograph): an embedded picture, or a cluster of drawn shapes that are more than straight
        // rules (bars, curves, boxes, arrows), at least six of them, each within 16 points of another (the bars of a chart); then it
        // takes in the rules that touch it (its axes), so the numbers beside an axis are near it. Not a figure: shapes that mostly lie under words (shaded table rows, a highlighted box), a frame around running
        // text, or what overlaps a table found by its rules.
        private static List<(double Left, double Bottom, double Right, double Top, bool Picture)> FindFigures(Page page, List<WordBox> words, List<Line> tables)
        {
            var result = new List<(double, double, double, double, bool)>();
            var shapes = new List<(double L, double B, double R, double T, bool Picture)>();
            var rules = new List<(double L, double B, double R, double T)>();
            try
            {
                foreach (var image in page.GetImages())
                {
                    // (a picture as large as half the page is a background)
                    var b = image.Bounds;
                    if (b.Width >= 40 && b.Height >= 30 && b.Width * b.Height <= page.Width * page.Height * 0.5) shapes.Add((b.Left, b.Bottom, b.Right, b.Top, true));
                }
                if (page.Paths.Count <= 20000)
                    foreach (var path in page.Paths)
                    {
                        var box = path.GetBoundingRectangle();
                        if (box == null) continue;
                        var r = box.Value;
                        // a straight rule is a table's, a separator or an axis; a shape as large as half the page is a background or a frame
                        if (r.Height < 1.6 || r.Width < 1.6)
                        {
                            if (r.Width < page.Width * 0.6 && r.Height < page.Height * 0.6) rules.Add((r.Left, r.Bottom, r.Right, r.Top));
                            continue;
                        }
                        if (r.Width * r.Height > page.Width * page.Height * 0.5) continue;
                        shapes.Add((r.Left, r.Bottom, r.Right, r.Top, false));
                    }
            }
            catch
            {
                return result; // damaged drawing instructions: the text is still worth having
            }
            if (shapes.Count == 0) return result;

            // shapes within 16 points of each other make one region
            var regions = new List<(double L, double B, double R, double T, int Count, bool Picture)>();
            foreach (var s in shapes)
            {
                var region = (s.L, s.B, s.R, s.T, Count: 1, s.Picture);
                for (var i = regions.Count - 1; i >= 0; i--)
                {
                    var o = regions[i];
                    if (o.Picture != region.Picture) continue;
                    if (o.L - 16 > region.R || region.L - 16 > o.R || o.B - 16 > region.T || region.B - 16 > o.T) continue;
                    region = (Math.Min(o.L, region.L), Math.Min(o.B, region.B), Math.Max(o.R, region.R), Math.Max(o.T, region.T), o.Count + region.Count, o.Picture || region.Picture);
                    regions.RemoveAt(i);
                }
                regions.Add(region);
            }
            // (a region that grew may now touch one made before it)
            for (var merged = true; merged;)
            {
                merged = false;
                for (var i = 0; i < regions.Count && !merged; i++)
                    for (var j = i + 1; j < regions.Count && !merged; j++)
                    {
                        var (a, b) = (regions[i], regions[j]);
                        if (a.Picture != b.Picture) continue;
                        if (a.L - 16 > b.R || b.L - 16 > a.R || a.B - 16 > b.T || b.B - 16 > a.T) continue;
                        regions[i] = (Math.Min(a.L, b.L), Math.Min(a.B, b.B), Math.Max(a.R, b.R), Math.Max(a.T, b.T), a.Count + b.Count, a.Picture || b.Picture);
                        regions.RemoveAt(j);
                        merged = true;
                    }
            }

            foreach (var found in regions)
            {
                var g = found;
                if (!g.Picture && (g.Count < 6 || g.R - g.L < 60 || g.T - g.B < 40)) continue;
                // the axes: rules that touch the figure, and the rules that touch those
                for (var grew = !g.Picture; grew;)
                {
                    grew = false;
                    foreach (var (l, b, r, t) in rules)
                    {
                        if (l >= g.L && r <= g.R && b >= g.B && t <= g.T) continue;
                        if (l - 1.5 > g.R || g.L - 1.5 > r || b - 1.5 > g.T || g.B - 1.5 > t) continue;
                        g = (Math.Min(g.L, l), Math.Min(g.B, b), Math.Max(g.R, r), Math.Max(g.T, t), g.Count, g.Picture);
                        grew = true;
                    }
                }
                if (tables.Any(t => t.Words[0].Left < g.R && t.Words[0].Right > g.L && t.Words[0].Bottom < g.T && t.Words[0].Top > g.B)) continue;
                var inside = words.Where(w => (w.Left + w.Right) / 2 >= g.L && (w.Left + w.Right) / 2 <= g.R && w.Center >= g.B && w.Center <= g.T).ToList();
                // a frame or a shaded box around a paragraph is not a figure, nor is a picture with text written over it (a background)
                if (inside.Count >= 30 && IsRunningText(inside)) continue;
                if (g.Picture && inside.Count > 0) continue;
                if (!g.Picture)
                {
                    var own = shapes.Where(s => !s.Picture && s.L >= g.L && s.R <= g.R && s.B >= g.B && s.T <= g.T).ToList();
                    var underWords = own.Count(s => inside.Any(w => (w.Left + w.Right) / 2 >= s.L && (w.Left + w.Right) / 2 <= s.R && w.Center >= s.B && w.Center <= s.T));
                    if (underWords * 2 > own.Count) continue;
                }
                result.Add((g.L, g.B, g.R, g.T, g.Picture));
            }
            return result;
        }

        // The words of a drawn figure that leave the text: its labels, numbers and short phrases. A line set larger than its labels
        // (a slide's title that decorations around a chart reach up to) or a sentence (seven words or more, nearly all words) stays.
        // Gone is null when most of the words stay: that is a panel of text (a pull quote) in a decorated box, not a figure.
        internal static (List<WordBox> Gone, List<Line> Kept) FigureWords(List<WordBox> words, double left, double bottom, double right, double top)
        {
            var bodySize = Mode(words.SelectMany(w => Enumerable.Repeat(Math.Round(w.Size, 1), w.Text.Length)));
            // A chart's numbers and labels stand just outside what is drawn (left of the axis, under the bars): small words and numbers up to
            // 16 points away belong to it.
            bool Near(WordBox w, double margin) => (w.Left + w.Right) / 2 >= left - margin && (w.Left + w.Right) / 2 <= right + margin && w.Center >= bottom - margin && w.Center <= top + margin;
            var inside = words.Where(w => Near(w, 2) || (Near(w, 16) && (w.Size < bodySize * 0.95 || Regex.IsMatch(w.Text, @"^[\d.,%−–+-]+$")))).ToList();
            if (inside.Count == 0) return (inside, new List<Line>());
            // "Larger" is measured against the figure's own small type, its labels (on a slide the title may be the commonest size)
            var sizes = inside.SelectMany(w => Enumerable.Repeat(w.Size, Math.Max(1, w.Text.Length))).OrderBy(x => x).ToList();
            var labelSize = Math.Min(bodySize, sizes[sizes.Count / 5]);
            // (grouped on copies: grouping joins pieces of words, which must happen once, when the page's lines are made)
            var kept = GroupLines(inside.Select(Clone).ToList(), 0)
                .Where(l => l.Size >= labelSize * 1.12 || CaptionStart.IsMatch(l.Text) || FigureCaption.IsMatch(l.Text)
                    // a short sentence ("The model did not converge."): a capital, words, a full stop; labels ("North region") have none
                    || (l.Words.Count >= 3 && Regex.IsMatch(l.Text, @"^\p{Lu}[^.!?]*\p{Ll}[.!?]$") && l.Words.Count(w => w.Text.Count(char.IsLetter) >= Math.Max(1, w.Text.Length / 2)) >= l.Words.Count * 0.7)
                    || (l.Words.Count >= 7 && l.Words.Count(w => w.Text.Count(char.IsLetter) >= Math.Max(2, w.Text.Length / 2)) >= l.Words.Count * 0.7))
                .ToList();
            var gone = inside.Where(w => !kept.Any(l => (w.Left + w.Right) / 2 >= l.Left - 1 && (w.Left + w.Right) / 2 <= l.Words.Max(x => x.Right) + 1
                && w.Center >= l.Bottom - 1 && w.Center <= l.Top + 1)).ToList();
            return (gone.Count * 2 < inside.Count ? null : gone, kept);
        }

        // A figure's placeholder and its caption, the paragraph just under it (or just above it), become one: "[Figure 1: ...]". Figures
        // side by side (parts A and B) are one placeholder; one without a caption stays "[Figure]".
        // Placeholders that follow each other are one figure, which may go on over pages (one chart drawn over four pages under one
        // caption). A caption joins it on its own page only (`pages` holds the page of each block): under its last placeholder, or
        // above its first.
        internal static void JoinFigureCaptions(List<string> blocks, List<int> pages)
        {
            void Remove(int at, int count) { blocks.RemoveRange(at, count); pages.RemoveRange(at, count); }
            for (var i = 0; i < blocks.Count; i++)
            {
                if (blocks[i] != FigureMark) continue;
                var end = i;
                while (end + 1 < blocks.Count && blocks[end + 1] == FigureMark) end++;
                if (end + 1 < blocks.Count && pages[end + 1] == pages[end] && FigureCaption.IsMatch(blocks[end + 1]))
                {
                    blocks[i] = "[" + blocks[end + 1] + "]";
                    pages[i] = pages[end];
                    Remove(i + 1, end + 1 - i);
                }
                else if (i > 0 && pages[i - 1] == pages[i] && FigureCaption.IsMatch(blocks[i - 1]))
                {
                    blocks[i - 1] = "[" + blocks[i - 1] + "]";
                    Remove(i, end + 1 - i);
                    i--;
                }
                else Remove(i + 1, end - i);
            }
        }

        // Rules drawn as one segment per column, side by side on the same line, are one rule.
        private static List<Rule> JoinRules(List<Rule> rules)
        {
            var joined = new List<Rule>();
            foreach (var rule in rules.OrderBy(r => Math.Round(r.Y / 1.5)).ThenBy(r => r.Left))
            {
                var last = joined.Count > 0 ? joined[^1] : null;
                if (last != null && Math.Abs(last.Y - rule.Y) <= 1.5 && rule.Left - last.Right <= 3)
                    last.Right = Math.Max(last.Right, rule.Right);
                else
                    joined.Add(new Rule { Left = rule.Left, Right = rule.Right, Y = rule.Y });
            }
            return joined;
        }

        private static List<WordBox> BetweenRules(List<WordBox> words, double top, double bottom, double left, double right) =>
            words.Where(w => w.Center < top && w.Center > bottom && w.Left >= left - 3 && w.Right <= right + 3).ToList();

        // Lines whose words fall into separate groups (gaps wider than a space) – columns – rather than running prose.
        private static bool LooksTabular(List<WordBox> inside, int intervals = 1)
        {
            if (inside.Count < 4) return false;
            var rows = GroupLines(inside.Select(Clone).ToList(), 0);
            if (rows.Count < 1) return false;
            var tabular = rows.Count(r => r.Words.Count >= 3 && CellCount(r) >= 3);
            // A table with a rule under every row has label-only rows between the rows that hold figures.
            return tabular >= Math.Max(1, rows.Count * (intervals >= 3 ? 0.3 : 0.6));
        }

        // A line of several words with no gap wider than a space: a sentence, not table cells.
        // A caption ("Table 2: ...") between two tables is prose too, even when its first word is left of the rules.
        private static readonly Regex CaptionStart = new(@"^((Table|Figure|Fig\.?|Tableau|Tabla|Tabelle|Abbildung)\s*\d+[:.]|\d+:)\s*\p{Lu}", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static bool HoldsProse(List<WordBox> inside)
        {
            if (inside.Count < 4) return false;
            var lines = GroupLines(inside.Select(Clone).ToList(), 0);
            return lines.Any(l => l.Words.Count >= 4 && CaptionStart.IsMatch(l.Text))
                || (inside.Count >= 7 && lines.Any(l => l.Words.Count >= 7 && CellCount(l) <= 1));
        }

        private static WordBox Clone(WordBox w) => new() { Text = w.Text, Left = w.Left, Right = w.Right, Top = w.Top, Bottom = w.Bottom, Size = w.Size, Bold = w.Bold, Mono = w.Mono, Advance = w.Advance, Uri = w.Uri, Baseline = w.Baseline, IsMath = w.IsMath, LeadingMark = w.LeadingMark, Scripts = w.Scripts?.Copy() };

        private static int CellCount(Line line)
        {
            var limit = Math.Max(3.5, line.Size * 0.5);
            var cells = 1;
            for (var i = 1; i < line.Words.Count; i++)
                if (line.Words[i].Left - line.Words[i - 1].Right > limit) cells++;
            return cells;
        }

        // Rules between groups of rows (the sections of a results table, the lines of a booktabs table) are not a rule under every
        // row: that needs the bands between rules to be single rows, not several lines each (a superscript or a wrapped cell
        // does not make a second row).
        private static bool BandsAreRows(List<WordBox> words, Rule top, Rule bottom, List<Rule> fullInner)
        {
            var edges = new List<double> { top.Y };
            edges.AddRange(fullInner.Select(r => r.Y).OrderByDescending(y => y));
            edges.Add(bottom.Y);
            var bands = 0;
            var tall = 0;
            for (var i = 0; i + 1 < edges.Count; i++)
            {
                var band = BetweenRules(words, edges[i], edges[i + 1], top.Left, top.Right);
                if (band.Count == 0) continue;
                var size = Median(band.Select(w => w.Size));
                var bandLines = GroupLines(band.Where(w => w.Size >= size * 0.85).Select(Clone).ToList(), 0);
                var lines = bandLines.Count;
                // Several lines that each hold two cells or more are several rows; a cell wrapped over lines leaves most of them with one.
                var lineCells = bandLines.Count(l => CellCount(l) >= 2);
                bands++;
                if (lines >= 3 && lineCells >= lines * 0.6) tall++;
            }
            return bands > 0 && tall * 3 < bands;
        }

        internal static RuledTable BuildRuledTable(List<WordBox> words, List<Rule> rules, Rule top, Rule bottom)
        {
            var inside = BetweenRules(words, top.Y + 0.5, bottom.Y - 0.5, top.Left, top.Right);
            if (inside.Count < 4) return null;
            var rows = GroupLines(inside.Select(Clone).ToList(), 0).OrderByDescending(l => l.Top).ToList();
            var size = Median(inside.Select(w => w.Size));
            // Rules inside the table (not its own top and bottom): the one under the heading, short ones under spanning headings.
            var inner = rules.Where(r => r.Y < top.Y - 0.5 && r.Y > bottom.Y + 0.5 && r.Left >= top.Left - 3 && r.Right <= top.Right + 3).OrderByDescending(r => r.Y).ToList();
            var fullInner = inner.Where(r => r.Right - r.Left >= (top.Right - top.Left) * 0.85).ToList();
            // (the first rule with words above it: a table can start with two rules, its top and one just under it)
            var headingEnd = fullInner.Where(r => inside.Any(w => w.Center >= r.Y)).Select(r => (double?)r.Y).FirstOrDefault();
            var shortRules = inner.Where(r => r.Right - r.Left < (top.Right - top.Left) * 0.85).ToList();
            // A rule under every row: each row is the band between two rules.
            if (fullInner.Count >= 3 && BandsAreRows(words, top, bottom, fullInner)) return BuildSeparatedTable(words, top, bottom, inner);

            // The columns come from the rows of data, whose gaps are wide: a heading is often wider than its numbers
            // (and a footnote mark such as "†" can sit in the narrow gap between two headings).
            var dataRows = headingEnd == null ? rows : rows.Where(r => r.Top < headingEnd.Value).ToList();
            if (dataRows.Count < 2) dataRows = rows;
            // A row that is one phrase ("Published", "Top Leaderboard Systems") labels a group of rows and says nothing about columns.
            List<Line> WithCells(List<Line> r)
            {
                var many = r.Where(x => CellCount(x) >= 2).ToList();
                return many.Count >= 3 ? many : r;
            }
            var columns = FindColumns(WithCells(dataRows), top.Left, top.Right, size);
            if (columns.Count < 1) return null; // boundaries between columns: one fewer than columns
            // A label centred on its group of rows ("Conceal Negative Results") sits between the rows and blurs them, so once the
            // first column is known, the others are found again from the rows of everything to its right.
            if (columns.Count >= 2)
            {
                var edge = columns[0];
                var rightOfLabels = (headingEnd == null ? inside : inside.Where(w => w.Center < headingEnd.Value).ToList())
                    .Where(w => (w.Left + w.Right) / 2 > edge).Select(Clone).ToList();
                var valueRowsOnly = GroupLines(rightOfLabels, 0).OrderByDescending(l => l.Top).ToList();
                if (valueRowsOnly.Count >= 3)
                {
                    var refined = FindColumns(WithCells(valueRowsOnly), edge, top.Right, size);
                    if (refined.Count >= 1)
                    {
                        columns = new List<double> { edge };
                        columns.AddRange(refined);
                    }
                }
            }

            int ColumnOf(double x)
            {
                var c = 0;
                while (c < columns.Count && x > columns[c]) c++;
                return c;
            }
            var count = columns.Count + 1;
            // Where each column's data sits: a heading is centred over its numbers and can be wider than them, so a heading
            // word goes to the column whose data is nearest, not to whichever side of a boundary it falls on.
            var dataLeft = Enumerable.Repeat(double.MaxValue, count).ToArray();
            var dataRight = Enumerable.Repeat(double.MinValue, count).ToArray();
            foreach (var row in WithCells(dataRows))
                foreach (var word in row.Words)
                {
                    var c = ColumnOf((word.Left + word.Right) / 2);
                    dataLeft[c] = Math.Min(dataLeft[c], word.Left);
                    dataRight[c] = Math.Max(dataRight[c], word.Right);
                }
            int NearestColumn(WordBox word)
            {
                var centre = (word.Left + word.Right) / 2;
                var best = ColumnOf(centre);
                var bestDistance = double.MaxValue;
                for (var c = 0; c < count; c++)
                {
                    if (dataLeft[c] > dataRight[c]) continue;
                    var distance = Math.Abs(centre - (dataLeft[c] + dataRight[c]) / 2);
                    if (centre >= dataLeft[c] && centre <= dataRight[c]) distance = 0;
                    if (distance < bestDistance) { bestDistance = distance; best = c; }
                }
                return best;
            }

            var header = new List<string[]>();
            var spans = new List<(int From, int To, string Label)>();
            var body = new List<string[]>();

            // The heading: the words above the rule under it.
            var headingWords = headingEnd == null ? new List<WordBox>() : inside.Where(w => w.Center >= headingEnd.Value).ToList();
            var bodyWords = headingEnd == null ? inside : inside.Where(w => w.Center < headingEnd.Value).ToList();
            var headingRows = GroupLines(headingWords.Select(Clone).ToList(), 0).OrderByDescending(l => l.Top).ToList();
            for (var hr = 0; hr < headingRows.Count; hr++)
            {
                var row = headingRows[hr];
                var cells = new string[count];
                var parts = Enumerable.Range(0, count).Select(_ => new List<string>()).ToList();
                // A heading over a group of columns without a rule under it ("ρ (%)" centred over "SSR" and "Lik."): a label in an
                // upper row that stands at the middle of two to four neighbouring columns, each with a label of its own in the next row.
                var phrases = Phrases(row.Words, row.Size);
                // A heading over several columns has a short rule right under it that says which ones.
                var under = shortRules.Where(r => r.Y < row.Bottom + 0.5 && r.Y > row.Bottom - row.Size * 2.5).OrderBy(r => r.Left).ToList();
                if (hr + 1 < headingRows.Count && under.Count == 0)
                {
                    var below = Phrases(headingRows[hr + 1].Words, headingRows[hr + 1].Size).Select(NearestColumn).ToHashSet();
                    var centres = Enumerable.Range(0, count).Select(c => dataLeft[c] <= dataRight[c] ? (dataLeft[c] + dataRight[c]) / 2 : double.NaN).ToArray();
                    var narrow = phrases;
                    phrases = Phrases(row.Words, row.Size * 2.5); // (words a space apart are one label: "ρ" and "(%)")
                    var rest = new List<WordBox>();
                    foreach (var phrase in phrases)
                    {
                        // (but two labels that each stand over a column of their own are two labels, however close)
                        var pieces = narrow.Where(n => (n.Left + n.Right) / 2 >= phrase.Left && (n.Left + n.Right) / 2 <= phrase.Right).ToList();
                        // (each centred over its own column, as a column's label is; "E[PI_s] ± std" over two columns is one label)
                        double Spacing(int c) => Enumerable.Range(0, count).Where(o => o != c && !double.IsNaN(centres[o])).Select(o => Math.Abs(centres[o] - centres[c])).DefaultIfEmpty(double.MaxValue).Min();
                        var over = pieces.Select(n => Enumerable.Range(0, count).Where(c => !double.IsNaN(centres[c])
                            && Math.Abs((n.Left + n.Right) / 2 - centres[c]) < Spacing(c) * 0.25).DefaultIfEmpty(-1).First()).ToList();
                        if (pieces.Count > 1 && over.All(c => c >= 0) && over.Distinct().Count() > 1) { rest.AddRange(pieces); continue; }
                        var centre = (phrase.Left + phrase.Right) / 2;
                        (int From, int To)? best = null;
                        var bestMiss = double.MaxValue;
                        for (var from = 0; from < count; from++)
                            for (var to = from + 1; to < count && to <= from + 3; to++)
                            {
                                if (Enumerable.Range(from, to - from + 1).Any(c => double.IsNaN(centres[c]) || !below.Contains(c))) continue;
                                var spacing = (centres[to] - centres[from]) / (to - from);
                                var miss = Math.Abs(centre - (centres[from] + centres[to]) / 2);
                                // at the middle of the group, and not simply over one of its columns
                                if (miss > spacing * 0.25 || Enumerable.Range(from, to - from + 1).Any(c => Math.Abs(centre - centres[c]) < spacing * 0.3)) continue;
                                // (the narrowest group that fits: four columns around two are centred on the same point)
                                var score = miss + spacing * 0.1 * (to - from);
                                if (score < bestMiss) { bestMiss = score; best = (from, to); }
                            }
                        if (best != null) spans.Add((best.Value.From, best.Value.To, phrase.Text));
                        else rest.Add(phrase);
                    }
                    phrases = rest;
                }
                foreach (var phrase in phrases) parts[NearestColumn(phrase)].Add(phrase.Text);
                for (var c = 0; c < count; c++) cells[c] = string.Join(" ", parts[c]);
                if (under.Count > 0)
                {
                    var rest = new List<WordBox>(row.Words);
                    foreach (var rule in under)
                    {
                        var labelWords = row.Words.Where(w => (w.Left + w.Right) / 2 >= rule.Left - 2 && (w.Left + w.Right) / 2 <= rule.Right + 2).ToList();
                        if (labelWords.Count == 0) continue;
                        foreach (var w in labelWords) rest.Remove(w);
                        var covered = Enumerable.Range(0, count).Where(c => dataLeft[c] <= dataRight[c] && (dataLeft[c] + dataRight[c]) / 2 >= rule.Left - 2 && (dataLeft[c] + dataRight[c]) / 2 <= rule.Right + 2).ToList();
                        if (covered.Count == 0) covered.Add(ColumnOf((rule.Left + rule.Right) / 2));
                        spans.Add((covered.Min(), covered.Max(), string.Join(" ", labelWords.Select(w => w.Text))));
                    }
                    if (rest.Count == 0) continue;
                    parts = Enumerable.Range(0, count).Select(_ => new List<string>()).ToList();
                    foreach (var phrase in Phrases(rest, row.Size)) parts[NearestColumn(phrase)].Add(phrase.Text);
                    for (var c = 0; c < count; c++) cells[c] = string.Join(" ", parts[c]);
                }
                header.Add(cells);
            }

            // The rows. A label in the first column that is centred on its group of rows ("Conceal Negative Results" beside
            // four models) sits between the rows, not on them, so the rows are made from the other columns and the label goes
            // to the first row of its group.
            var labelColumnWords = bodyWords.Where(w => ColumnOf((w.Left + w.Right) / 2) == 0).ToList();
            var valueRows = GroupLines(bodyWords.Where(w => ColumnOf((w.Left + w.Right) / 2) != 0).Select(Clone).ToList(), 0).OrderByDescending(l => l.Top).ToList();
            var fragments = GroupLines(labelColumnWords.Select(Clone).ToList(), 0).OrderByDescending(l => l.Top).ToList();
            // Rows are compared by their baselines (the middle of a row moves with its tallest letters).
            double Centre(Line l) => Median(l.Words.Select(w => w.Bottom));
            var pitch = valueRows.Count > 1 ? Median(valueRows.Zip(valueRows.Skip(1), (x, y) => Centre(x) - Centre(y)).Where(d => d > 0)) : 0;
            var centred = fragments.Count > 0 && valueRows.Count >= 3 && pitch > 0
                && fragments.Count(f => valueRows.Min(r => Math.Abs(Centre(r) - Centre(f))) <= pitch * 0.3) < fragments.Count * 0.7;
            if (centred)
            {
                // Groups of rows: where the step from one row to the next is larger than usual.
                var firstOfGroup = new List<int> { 0 };
                for (var r = 1; r < valueRows.Count; r++)
                    if (Centre(valueRows[r - 1]) - Centre(valueRows[r]) > pitch * 1.12) firstOfGroup.Add(r);
                // Labels: neighbouring fragments are one label.
                var labels = new List<(double Centre, string Text)>();
                var run = new List<Line>();
                void EndLabel()
                {
                    if (run.Count == 0) return;
                    labels.Add((run.Average(Centre), string.Join(" ", run.Select(l => l.Text))));
                    run.Clear();
                }
                foreach (var fragment in fragments)
                {
                    if (run.Count > 0 && Centre(run[^1]) - Centre(fragment) > pitch * 1.5) EndLabel();
                    run.Add(fragment);
                }
                EndLabel();
                var labelOfRow = new string[valueRows.Count];
                foreach (var (centre, text) in labels)
                {
                    var nearest = Enumerable.Range(0, valueRows.Count).OrderBy(r => Math.Abs(Centre(valueRows[r]) - centre)).First();
                    var group = firstOfGroup.Where(g => g <= nearest).Max();
                    labelOfRow[group] = (labelOfRow[group] + " " + text).Trim();
                }
                // Every row of a group carries its label, so a row read on its own still says what it belongs to.
                string groupLabel = "";
                for (var r = 0; r < valueRows.Count; r++)
                {
                    if (labelOfRow[r] != null) groupLabel = labelOfRow[r];
                    var cells = new string[count];
                    var parts = Enumerable.Range(0, count).Select(_ => new List<string>()).ToList();
                    foreach (var word in valueRows[r].Words) parts[ColumnOf((word.Left + word.Right) / 2)].Add(word.Text);
                    for (var c = 0; c < count; c++) cells[c] = string.Join(" ", parts[c]);
                    cells[0] = groupLabel;
                    body.Add(cells);
                }
            }
            else
            {
                var bodyLines = new List<Line>();
                foreach (var row in GroupLines(bodyWords.Select(Clone).ToList(), 0).OrderByDescending(l => l.Top))
                {
                    var cells = new string[count];
                    var parts = Enumerable.Range(0, count).Select(_ => new List<string>()).ToList();
                    foreach (var word in row.Words) parts[ColumnOf((word.Left + word.Right) / 2)].Add(word.Text);
                    for (var c = 0; c < count; c++) cells[c] = string.Join(" ", parts[c]);
                    // A phrase set across several columns labels the rows below it: one cell, not pieces.
                    if (row.Words.Count >= 3 && CellCount(row) == 1 && ColumnOf((row.Words[0].Left + row.Words[0].Right) / 2) != ColumnOf((row.Words[^1].Left + row.Words[^1].Right) / 2))
                    {
                        for (var c = 0; c < count; c++) cells[c] = "";
                        cells[0] = string.Join(" ", row.Words.Select(w => w.Text));
                    }
                    if (body.Count > 0 && cells[0].Length == 0 && cells.Any(c => c.Length > 0) && bodyLines[^1].Bottom - row.Top < row.Size * 0.6)
                    {
                        // A cell that wraps onto a second line.
                        var previous = body[^1];
                        for (var c = 0; c < count; c++)
                            if (cells[c].Length > 0) previous[c] = (previous[c] + " " + cells[c]).Trim();
                        bodyLines[^1] = row;
                    }
                    else
                    {
                        body.Add(cells);
                        bodyLines.Add(row);
                    }
                }
            }
            if (body.Count == 0) return null;

            // One heading row: the lines of the heading joined column by column, each under its spanning label.
            var headingCells = new string[count];
            for (var c = 0; c < count; c++)
            {
                var label = string.Join(" ", spans.Where(s => c >= s.From && c <= s.To).Select(s => s.Label));
                var own = string.Join(" ", header.Select(h => h[c]).Where(t => t.Length > 0));
                headingCells[c] = (label + " " + own).Trim();
            }
            if (header.Count == 0 && spans.Count == 0)
            {
                headingCells = body[0];
                body.RemoveAt(0);
            }
            var rowsOut = new List<IReadOnlyList<string>> { headingCells.Select(MarkdownText.EscapeInline).ToList() };
            rowsOut.AddRange(body.Select(r => (IReadOnlyList<string>)r.Select(MarkdownText.EscapeInline).ToList()));
            var markdown = MarkdownText.Table(rowsOut);

            var line = new Line
            {
                TableMarkdown = markdown,
                Words = { new WordBox { Text = "", Left = top.Left, Right = top.Right, Top = top.Y, Bottom = bottom.Y, Size = 0 } },
            };
            return new RuledTable { Line = line, Words = words.Where(w => inside.Any(i => i.Text == w.Text && Math.Abs(i.Left - w.Left) < 0.01 && Math.Abs(i.Bottom - w.Bottom) < 0.01)).ToList() };
        }

        // A table with a rule under every row: each row is the words between two rules (so a figure set a little higher than
        // its label, or a cell that wraps, still lands in its row), and the line above the first rule is the heading.
        private static RuledTable BuildSeparatedTable(List<WordBox> words, Rule top, Rule bottom, List<Rule> inner)
        {
            // Every rule inside the table separates rows, including the short ones under a heading that spans columns.
            var edges = new List<double> { top.Y };
            // (A short rule is a piece of underlined text, such as a best score, not a border.)
            var tableWidth = top.Right - top.Left;
            foreach (var y in inner.Where(r => r.Right - r.Left >= Math.Max(40, tableWidth * 0.2)).Select(r => r.Y).OrderByDescending(y => y))
                if (edges[^1] - y > 1.5) edges.Add(y);
            if (edges[^1] - bottom.Y > 1.5) edges.Add(bottom.Y); else edges[^1] = bottom.Y;
            var pitch = Median(edges.Zip(edges.Skip(1), (a, b) => a - b));
            var bands = new List<List<WordBox>>();
            var rulesUnder = new List<double>(); // the y of the rule under each band
            var heading = BetweenRules(words, top.Y + pitch, top.Y + 0.5, top.Left, top.Right);
            // What stands above the first rule is the table's heading only if it is made of cells, not a sentence of the text
            // before the table.
            if (heading.Count > 0 && !GroupLines(heading.Select(Clone).ToList(), 0).Any(l => CellCount(l) >= 2)) heading = new List<WordBox>();
            if (heading.Count > 0)
            {
                bands.Add(heading);
                rulesUnder.Add(top.Y);
            }
            for (var i = 0; i + 1 < edges.Count; i++)
            {
                var band = BetweenRules(words, edges[i] - 0.3, edges[i + 1] + 0.3, top.Left, top.Right);
                if (band.Count == 0) continue;
                bands.Add(band);
                rulesUnder.Add(edges[i + 1]);
            }
            if (bands.Count < 3) return null;
            var rows = bands.Select(b => new Line { Words = b.Select(Clone).OrderBy(w => w.Left).ToList() }).ToList();
            var size = Median(bands.SelectMany(b => b).Select(w => w.Size));
            var columns = FindColumns(rows, top.Left, top.Right, size);
            if (columns.Count < 1) return null;
            int ColumnOf(double x)
            {
                var c = 0;
                while (c < columns.Count && x > columns[c]) c++;
                return c;
            }
            var count = columns.Count + 1;
            // Per row: each phrase (a heading over two columns stays in one piece) with the column its middle falls in.
            var bandPhrases = rows.Select(row => GroupLines(row.Words, 0).OrderByDescending(l => l.Top)
                .SelectMany(visual => Phrases(visual.Words, visual.Size).Select(phrase => (Phrase: phrase, Words: visual.Words.Where(w => w.Left >= phrase.Left - 0.01 && w.Right <= phrase.Right + 0.01).ToList())).ToList())
                .ToList()).ToList();
            string[] CellsOf(int band, IEnumerable<(WordBox Phrase, List<WordBox> Words)> only = null)
            {
                var cellWords = Enumerable.Range(0, count).Select(_ => new List<WordBox>()).ToList();
                foreach (var (phrase, wordsOf) in only ?? bandPhrases[band]) cellWords[ColumnOf((phrase.Left + phrase.Right) / 2)].AddRange(wordsOf);
                // A cell that wraps reads line by line.
                return cellWords.Select(c => string.Join(" ", GroupLines(c, 0).OrderByDescending(l => l.Top).Select(l => l.Text))).ToArray();
            }
            var table = Enumerable.Range(0, bands.Count).Select(band => CellsOf(band)).ToList();

            // A heading in two stages ("Attack success rate" over "Attempts | Scenarios"): the label goes over every column it spans,
            // and joins the second line of the heading.
            if (bands.Count >= 3 && table[0].Count(c => c.Length > 0) < table[1].Count(c => c.Length > 0) && !table[1].Any(c => c.Any(char.IsDigit)))
            {
                var dataLeft = Enumerable.Repeat(double.MaxValue, count).ToArray();
                var dataRight = Enumerable.Repeat(double.MinValue, count).ToArray();
                for (var band = 2; band < bandPhrases.Count; band++)
                    foreach (var (phrase, _) in bandPhrases[band])
                    {
                        var c = ColumnOf((phrase.Left + phrase.Right) / 2);
                        dataLeft[c] = Math.Min(dataLeft[c], phrase.Left);
                        dataRight[c] = Math.Max(dataRight[c], phrase.Right);
                    }
                var labels = new string[count];
                foreach (var (phrase, wordsOf) in bandPhrases[0])
                {
                    var covered = Enumerable.Range(0, count).Where(c => dataLeft[c] <= dataRight[c] && (dataLeft[c] + dataRight[c]) / 2 >= phrase.Left - 2 && (dataLeft[c] + dataRight[c]) / 2 <= phrase.Right + 2).ToList();
                    if (covered.Count < 2) covered = new List<int> { ColumnOf((phrase.Left + phrase.Right) / 2) };
                    foreach (var c in covered) labels[c] = ((labels[c] ?? "") + " " + phrase.Text).Trim();
                }
                var heading2 = new string[count];
                for (var c = 0; c < count; c++) heading2[c] = ((labels[c] ?? "") + " " + table[1][c]).Trim();
                table[1] = heading2;
                table.RemoveAt(0);
                rulesUnder.RemoveAt(0);
            }

            // A cell that spans two rows (a rule that stops short of its column, as a model's name beside two settings): its text is
            // whole, and each of the rows it spans says it.
            for (var b = 1; b + 1 < table.Count; b++)
            {
                for (var c = 0; c < count; c++)
                {
                    var middle = c == 0 ? (top.Left + columns[0]) / 2 : c == count - 1 ? (columns[^1] + top.Right) / 2 : (columns[c - 1] + columns[c]) / 2;
                    var covered = inner.Concat(new[] { top, bottom }).Any(r => Math.Abs(r.Y - rulesUnder[b]) <= 1.5 && r.Right - r.Left >= 20 && middle >= r.Left - 2 && middle <= r.Right + 2);
                    if (covered || (table[b][c].Length == 0 && table[b + 1][c].Length == 0)) continue;
                    var text = (table[b][c] + " " + table[b + 1][c]).Trim();
                    table[b][c] = text;
                    table[b + 1][c] = text;
                }
            }
            var rowsOut = table.Select(r => (IReadOnlyList<string>)r.Select(MarkdownText.EscapeInline).ToList()).ToList();
            var line = new Line
            {
                TableMarkdown = MarkdownText.Table(rowsOut),
                Words = { new WordBox { Text = "", Left = top.Left, Right = top.Right, Top = heading.Count > 0 ? top.Y + pitch : top.Y, Bottom = bottom.Y, Size = 0 } },
            };
            return new RuledTable { Line = line, Words = bands.SelectMany(b => b).Distinct().ToList() };
        }

        // The words of a heading that belong together (their gaps are those of a space, not of a column), as one box: a heading
        // such as "Gemini 3.1 Pro" goes to one column as a whole.
        private static List<WordBox> Phrases(IEnumerable<WordBox> words, double size)
        {
            var phrases = new List<WordBox>();
            foreach (var word in words.OrderBy(w => w.Left))
            {
                var last = phrases.Count > 0 ? phrases[^1] : null;
                if (last != null && word.Left - last.Right <= Math.Max(size * 0.4, 2.0))
                {
                    last.Text += " " + word.Text;
                    last.Right = Math.Max(last.Right, word.Right);
                }
                else phrases.Add(Clone(word));
            }
            return phrases;
        }

        // The vertical gaps that (nearly) every row leaves empty: the boundaries between columns, at the middle of each gap.
        private static List<double> FindColumns(List<Line> rows, double left, double right, double size)
        {
            var minGap = Math.Max(3.0, size * 0.4);
            var enough = Math.Max(1, (int)Math.Ceiling(rows.Count * 0.8));
            var votes = new List<int>();
            var start = left;
            var steps = (int)((right - left) / 0.5) + 1;
            for (var s = 0; s < steps; s++) votes.Add(0);
            foreach (var row in rows)
            {
                var gaps = new List<(double A, double B)>();
                var edge = left;
                foreach (var word in row.Words.OrderBy(w => w.Left))
                {
                    if (word.Left - edge >= minGap) gaps.Add((edge, word.Left));
                    edge = Math.Max(edge, word.Right);
                }
                if (right - edge >= minGap) gaps.Add((edge, right));
                foreach (var (a, b) in gaps)
                    for (var s = (int)Math.Max(0, Math.Ceiling((a - start) / 0.5)); s < steps && start + s * 0.5 <= b; s++) votes[s]++;
            }
            // Only gaps with text on both sides count: not the margins of the table.
            var firstText = rows.Min(r => r.Words.Min(w => w.Left));
            var lastText = rows.Max(r => r.Words.Max(w => w.Right));
            var boundaries = new List<double>();
            var runStart = -1;
            for (var s = 0; s <= steps; s++)
            {
                var ok = s < steps && votes[s] >= enough;
                if (ok && runStart < 0) runStart = s;
                if (!ok && runStart >= 0)
                {
                    // Within a stretch that nearly every row leaves free, the real gap is where the most rows do (a heading
                    // wider than its numbers reaches into the stretch, but only that one row does).
                    var most = Enumerable.Range(runStart, s - runStart).Max(k => votes[k]);
                    var bestStart = -1;
                    var bestLength = 0;
                    var currentStart = -1;
                    for (var k = runStart; k <= s; k++)
                    {
                        var top = k < s && votes[k] == most;
                        if (top && currentStart < 0) currentStart = k;
                        if (!top && currentStart >= 0)
                        {
                            if (k - currentStart > bestLength) { bestStart = currentStart; bestLength = k - currentStart; }
                            currentStart = -1;
                        }
                    }
                    var a = start + bestStart * 0.5;
                    var b = start + (bestStart + bestLength - 1) * 0.5;
                    if (bestStart >= 0 && b - a >= minGap * 0.8 && a > firstText + 1 && b < lastText - 1) boundaries.Add((a + b) / 2);
                    runStart = -1;
                }
            }
            return boundaries;
        }

        // --- Tables without rules ---

        // Rows of cells of aligned lines, or null when there are fewer than two rows.
        // A line that `stopAt` accepts ends the table before it.
        private static List<List<(double Left, string Text)>> TryTable(List<Line> lines, int start, out int consumed, Func<Line, bool> stopAt = null)
        {
            consumed = 0;
            var rows = new List<List<(double Left, string Text)>>();
            for (var i = start; i < lines.Count; i++)
            {
                if (lines[i].TableMarkdown != null) break;
                if (rows.Count > 0 && stopAt != null && stopAt(lines[i])) break;
                if (rows.Count > 0 && lines[i].Page != lines[i - 1].Page) break;
                var cells = Cells(lines[i]);
                if (cells.Count < 2) break;
                if (rows.Count > 0 && (cells.Count != rows[0].Count || !Aligned(cells, rows[0]))) break;
                rows.Add(cells);
            }
            if (rows.Count < 2) return null;
            consumed = rows.Count;
            return rows;
        }

        // Several lines whose cells are all sentences' worth of words, in every column: columns of text, not a table (a table's
        // cells are short, or at least one of its columns is a label).
        private static bool AreTextColumns(List<List<(double Left, string Text)>> rows, List<Line> sourceLines = null)
        {
            if (rows.Count < 2) return false;
            for (var column = 0; column < rows[0].Count; column++)
                if (rows.Average(r => r[column].Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length) < 5) return false;
            // Two lines are text columns only when the text of each column (but the last) fills its width on at least one of them,
            // up to the gutter: lines of a column run to its edge, while the cells of a table, even long ones, usually stop short of
            // the next cell (two sentences with room to spare beside them are a table of two rows).
            if (rows.Count == 2 && sourceLines != null && sourceLines.Count == 2)
                for (var column = 0; column + 1 < rows[0].Count; column++)
                {
                    var fills = false;
                    for (var r = 0; r < 2 && !fills; r++)
                    {
                        var left = rows[r][column].Left;
                        var next = rows[r][column + 1].Left;
                        var right = sourceLines[r].Words.Where(w => w.Left >= left - 0.5 && w.Left < next - 0.5).Select(w => w.Right).DefaultIfEmpty(left).Max();
                        fills = (right - left) >= 0.8 * (next - left);
                    }
                    if (!fills) return false;
                }
            return true;
        }

        // A line split into cells where the space between words is much wider than a normal space.
        // --- The authors on a paper's first page ---

        private static readonly Regex FrontMatterEnd = new(@"^(\d+\.?\s+)?(Abstract|Keywords|Introduction|Resumen|Introducción|Résumé|Introduction|Resumo|Introdução|Streszczenie|Wstęp)\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // An author block set in columns (each author's name, e-mail and affiliation stacked under each other, two or three authors side
        // by side, as ACM and IEEE papers do): read line by line it mixes the authors ("### Name Name Name", then their e-mails, then
        // their affiliations, or small tables). The cells of the lines are grouped into columns by their centres; in each column an
        // author starts at a bold cell (the name), or, when nothing is bold, at the cell right above an e-mail; each author becomes one
        // item: "Name, e-mail, affiliation", in Markdown. Null when the lines are not such a block (no e-mail stacked under a name).
        internal static List<string> AuthorCards(List<Line> run)
        {
            var cells = new List<(double Left, double Right, double Top, bool Bold, string Text, string Markdown)>();
            foreach (var line in run)
            {
                var gapLimit = Math.Max(10, line.Size * 1.8);
                var current = new List<WordBox> { line.Words[0] };
                void Add() => cells.Add((current.Min(w => w.Left), current.Max(w => w.Right), line.Top,
                    current.Sum(w => w.Bold ? w.Text.Length : 0) * 2 > current.Sum(w => w.Text.Length), string.Join(" ", current.Select(w => w.Text)), CardMarkdown(current)));
                for (var i = 1; i < line.Words.Count; i++)
                {
                    if (line.Words[i].Left - line.Words[i - 1].Right > gapLimit) { Add(); current = new List<WordBox>(); }
                    current.Add(line.Words[i]);
                }
                Add();
            }
            if (!cells.Any(c => c.Text.Contains('@'))) return null;
            // columns: cells whose centres are within 30 points of each other
            var columns = new List<List<(double Left, double Right, double Top, bool Bold, string Text, string Markdown)>>();
            foreach (var cell in cells.OrderBy(c => (c.Left + c.Right) / 2))
            {
                var centre = (cell.Left + cell.Right) / 2;
                var column = columns.FirstOrDefault(col => Math.Abs(col.Average(c => (c.Left + c.Right) / 2) - centre) < 30);
                if (column == null) columns.Add(column = new());
                column.Add(cell);
            }
            var cards = new List<(double Top, double Left, List<(string Text, string Markdown)> Parts)>();
            foreach (var column in columns)
            {
                var stack = column.OrderByDescending(c => c.Top).ToList();
                var anyBold = stack.Any(c => c.Bold);
                // (one e-mail in the column: one author, whatever the order of name, affiliation and e-mail)
                var oneAuthor = stack.Count(c => c.Text.Contains('@')) <= 1;
                List<(string Text, string Markdown)> card = null;
                for (var k = 0; k < stack.Count; k++)
                {
                    var starts = anyBold ? stack[k].Bold && (k == 0 || !stack[k - 1].Bold)
                        : oneAuthor ? k == 0 : k + 1 < stack.Count && stack[k + 1].Text.Contains('@') && !stack[k].Text.Contains('@');
                    if (card == null || starts)
                    {
                        card = new List<(string Text, string Markdown)>();
                        cards.Add((stack[k].Top, stack[k].Left, card));
                    }
                    card.Add((stack[k].Text, stack[k].Markdown));
                }
            }
            // every author has a name and at least an e-mail or an affiliation, and the e-mails are under names, not beside them
            if (cards.Count == 0 || cards.Any(c => c.Parts.Count < 2) || !cards.Any(c => c.Parts.Skip(1).Any(p => p.Text.Contains('@')))) return null;
            return cards.OrderByDescending(c => Math.Round(c.Top)).ThenBy(c => c.Left).Select(c => string.Join(", ", c.Parts.Select(p => p.Markdown))).ToList();
        }

        // A part of an author's card as Markdown: its words escaped, the ones that carry a link (an affiliation's web page) as the link.
        private static string CardMarkdown(List<WordBox> words)
        {
            var parts = new List<string>();
            string link = null;
            for (var i = 0; i < words.Count;)
            {
                var uri = words[i].Uri;
                if (uri == null) { link = null; parts.Add(Plain(words[i++].Text)); continue; }
                var run = new List<WordBox>();
                while (i < words.Count && words[i].Uri == uri) run.Add(words[i++]);
                parts.Add(LinkMarkup(run, uri, ref link));
            }
            return string.Join(" ", parts);
        }

        private static List<(double Left, string Text)> Cells(Line line)
        {
            var cells = new List<(double Left, string Text)>();
            var gapLimit = Math.Max(10, line.Size * 1.8);
            var current = new List<WordBox> { line.Words[0] };
            for (var i = 1; i < line.Words.Count; i++)
            {
                if (line.Words[i].Left - line.Words[i - 1].Right > gapLimit)
                {
                    cells.Add((current[0].Left, string.Join(" ", current.Select(w => w.Text))));
                    current = new List<WordBox>();
                }
                current.Add(line.Words[i]);
            }
            cells.Add((current[0].Left, string.Join(" ", current.Select(w => w.Text))));
            return cells;
        }

        private static bool Aligned(List<(double Left, string Text)> a, List<(double Left, string Text)> b) =>
            a.Zip(b, (x, y) => Math.Abs(x.Left - y.Left) < 25).All(ok => ok);

        private static bool IsBulletMarker(WordBox word)
        {
            if (word.Text.Length != 1) return false;
            var c = word.Text[0];
            return "•●○◦▪▫■□‣⁃–-·*".Contains(c) || (c >= '' && c <= '') || (c == 'o' && word.Size <= 14 && word.Right - word.Left < word.Size);
        }

        // "ﬁ", "ﬂ"... (one glyph for two letters) as the letters they are: searchable, and the same as the word typed out.
        private static string Unligature(string text)
        {
            if (text.All(c => c < 'ﬀ' || c > 'ﬆ')) return text;
            return text.Replace("ﬀ", "ff").Replace("ﬁ", "fi").Replace("ﬂ", "fl").Replace("ﬃ", "ffi").Replace("ﬄ", "ffl").Replace("ﬅ", "st").Replace("ﬆ", "st");
        }

        private static bool IsMonoFont(string name) =>
            name != null && Regex.IsMatch(name, @"mono|courier|consolas|menlo|monaco|typewriter|inconsolata|cmtt|lucidaconsole|sourcecode|cousine|\bcode\b", RegexOptions.IgnoreCase);

        // "Bold", "Black", "Heavy", "Demi" and the Computer Modern / Nimbus names of a bold face (CMBX10, NimbusRomNo9L-Medi, Foo-Bd).
        private static bool IsBoldFont(string name) =>
            name != null && Regex.IsMatch(name, @"bold|black|heavy|demi|cmbx|cmssbx|[-,]medi$|[-,]bd(it)?$", RegexOptions.IgnoreCase);

        private static string Normalize(string text) => Regex.Replace(text, @"\d+", "#").Trim().ToLowerInvariant();

        // Text that stands at the same place on half the pages or more (a running header or footer, wherever the margin puts
        // it) as (text, place in 0.5 % of the page height). A footer's page number changes from page to page, so numbers are
        // blanked, except in a bold or larger line: "1. Overview", "2. Overview" at the same height on three pages are three
        // headings, not one running header.
        private static string RepeatKey(Line line, double bodySize)
        {
            var text = line.Text.Trim();
            // Only text in the outer part of the page can be a header or footer whose number changes from page to page: in the middle
            // of a page "Net income 10", "Net income 20", "Net income 30" at the same height are three different lines.
            var outer = line.IsEdge || line.RelY < 0.15 || line.RelY > 0.85;
            // A header that ends in its page number ("Annual Report - 12", "Draft | page 3") is the same header on every page;
            // other numbers in it are left alone.
            if (outer) text = TrailingPageNumber.Replace(text, "");
            return !outer || line.BoldFraction >= 0.5 || line.Size > bodySize * 1.1 ? text.ToLowerInvariant() : Normalize(text);
        }

        private static readonly Regex TrailingPageNumber = new(@"\s+(?:[—–|-]|page|p\.|pág\.?|seite)\s*\d+(?:\s*(?:/|of|de|sur)\s*\d+)?\s*$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        internal static HashSet<(string, int)> RepeatedEdgeText(List<Line> lines, int pageCount, double bodySize, HashSet<Line> notes = null)
        {
            notes ??= FootnoteLines(lines, bodySize);
            // (footnotes are not running text, even alike after their numbers are put aside: "1 See Appendix A." on three pages, and
            // neither are the lines of a note under its first, which has the mark)
            var repeated = new HashSet<(string, int)>();
            if (pageCount < 3) return repeated;
            var needed = Math.Max(3, (pageCount + 1) / 2);
            // A paper's headers take turns: the authors on even pages, the title on odd pages, and none on the first, so each is on a
            // little under half of the pages (13 of 28, 3 of 8). In the top and bottom strips of the page, where headers and footers are,
            // 40 % of the pages after the first is enough; in the middle of the page a repeated line still needs half of them.
            var neededAtEdge = Math.Max(3, (int)Math.Ceiling((pageCount - 1) * 0.4));
            var pages = new Dictionary<(string, int), HashSet<int>>();
            foreach (var l in lines.Where(l => l.TableMarkdown == null && l.RelY >= 0 && l.Text.Length >= 3 && !notes.Contains(l)))
            {
                var key = (RepeatKey(l, bodySize), (int)Math.Round(l.RelY * 200));
                if (!pages.TryGetValue(key, out var set)) pages[key] = set = new HashSet<int>();
                set.Add(l.Page);
            }
            // The same text a little higher or lower on some pages is still the same footer: count the pages of the places next to each.
            foreach (var (key, _) in pages)
            {
                var near = new HashSet<int>();
                for (var d = -1; d <= 1; d++)
                    if (pages.TryGetValue((key.Item1, key.Item2 + d), out var set)) near.UnionWith(set);
                var atEdge = key.Item2 < 30 || key.Item2 > 170; // RelY under 0.15 or over 0.85
                if (near.Count >= (atEdge ? neededAtEdge : needed)) repeated.Add(key);
            }
            return repeated;
        }

        // A footnote: smaller lines at the bottom of a column, under the text, starting with a mark (∗, †, a raised number) and followed
        // by a jump to the next column or page. They are taken out of `lines`; each comes back with the index of the line it stood before.
        private static readonly Regex FootnoteSymbol = new(@"^[∗*†‡§¶]", RegexOptions.Compiled);

        internal static List<(int Before, List<Line> Lines)> TakeFootnotes(List<Line> lines, double bodySize)
        {
            var result = new List<(int Before, List<Line> Lines)>();
            var kept = new List<Line>();
            for (var k = 0; k < lines.Count; k++)
            {
                var line = lines[k];
                if (k > 0 && IsFootnoteStart(lines[k - 1], line, bodySize))
                {
                    var end = k;
                    while (end + 1 < lines.Count && IsFootnoteMore(lines[end], lines[end + 1], bodySize)) end++;
                    // the bottom of the column: what follows is on the next page, or back up at the top of the next column (past a short
                    // footer under the notes, "Draft for review", which stays where it is)
                    var next = end + 1;
                    while (next < lines.Count && next - end <= 2 && IsFooterUnder(lines[end], lines[next])) next++;
                    var after = next < lines.Count ? lines[next] : null;
                    if (after == null || after.Page != lines[end].Page || after.Bottom > lines[end].Bottom)
                    {
                        // two notes one under the other are two paragraphs
                        foreach (var noteLine in lines.GetRange(k, end - k + 1))
                        {
                            if (result.Count == 0 || result[^1].Before != kept.Count || StartsWithMark(noteLine)) result.Add((kept.Count, new List<Line>()));
                            result[^1].Lines.Add(noteLine);
                        }
                        k = end;
                        continue;
                    }
                }
                kept.Add(line);
            }
            if (result.Count > 0)
            {
                lines.Clear();
                lines.AddRange(kept);
            }
            return result;
        }

        // A short line in the bottom strip of the page, under the notes: the page's footer.
        private static bool IsFooterUnder(Line note, Line line) =>
            line.TableMarkdown == null && line.Page == note.Page && line.Bottom < note.Bottom && line.RelY >= 0 && line.RelY < 0.1 && line.Words.Count <= 12;

        // A small line at the bottom of a page that starts with a note's mark.
        private static bool IsFootnoteLike(Line line, double bodySize) =>
            line.RelY >= 0 && line.RelY <= 0.35 && line.Size <= bodySize * 0.9 && StartsWithMark(line);

        // The lines of the notes at the bottom of the pages: each one that starts with a mark and the lines that go on right under it,
        // at the note's own line spacing (a small footer a little further down is the page's, and may still be a repeated one).
        private static HashSet<Line> FootnoteLines(List<Line> lines, double bodySize)
        {
            var notes = new HashSet<Line>();
            for (var k = 0; k < lines.Count; k++)
            {
                if (lines[k].TableMarkdown != null || !IsFootnoteLike(lines[k], bodySize)) continue;
                notes.Add(lines[k]);
                while (k + 1 < lines.Count && IsFootnoteMore(lines[k], lines[k + 1], bodySize) && lines[k].Bottom - lines[k + 1].Top < lines[k + 1].Size * 0.9)
                    notes.Add(lines[++k]);
            }
            return notes;
        }

        private static bool IsFootnoteStart(Line before, Line line, double bodySize) =>
            line.TableMarkdown == null && before.TableMarkdown == null && line.RelY >= 0 && line.RelY <= 0.35 && line.Words.Count > 0
            && line.Size <= bodySize * 0.9 && before.Page == line.Page && before.Size >= bodySize * 0.95 && before.Bottom > line.Top
            && !CaptionStart.IsMatch(line.Text) && StartsWithMark(line);

        // A note's mark: ∗, †, ‡, §, ¶, or a number set smaller than the note's text or above its baseline.
        internal static bool StartsWithMark(Line line)
        {
            if (line.TableMarkdown != null || line.Words.Count == 0) return false;
            var first = line.Words[0];
            // (a mark joined to the note's first word is one word that holds both: "1 Hi." is a whole note)
            if (first.LeadingMark) return true;
            if (line.Words.Count < 2) return false;
            if (FootnoteSymbol.IsMatch(first.Text)) return true;
            var rest = line.Words.Skip(1).ToList();
            return Regex.IsMatch(first.Text, @"^\d{1,2}$")
                && (first.Size < Median(rest.Select(w => w.Size)) * 0.9 || first.Baseline > Median(rest.Select(w => w.Baseline)) + line.Size * 0.12);
        }

        // The next line of the notes: right under the last one, or a note of its own (a mark) a little further down.
        private static bool IsFootnoteMore(Line last, Line line, double bodySize) =>
            line.TableMarkdown == null && line.Page == last.Page && line.Size <= bodySize * 0.9 && line.Bottom < last.Bottom
            && (last.Bottom - line.Top < bodySize * 1.5 || (StartsWithMark(line) && last.Bottom - line.Top < bodySize * 4)) && !CaptionStart.IsMatch(line.Text);

        private static bool IsRepeated(Line line, HashSet<(string, int)> repeated, double bodySize)
        {
            if (repeated.Count == 0 || line.TableMarkdown != null || line.RelY < 0) return false;
            var text = RepeatKey(line, bodySize);
            var place = (int)Math.Round(line.RelY * 200);
            return repeated.Contains((text, place)) || repeated.Contains((text, place - 1)) || repeated.Contains((text, place + 1));
        }

        private static double Median(IEnumerable<double> values)
        {
            var list = values.OrderBy(v => v).ToList();
            return list.Count == 0 ? 0 : list[list.Count / 2];
        }

        private static double Mode(IEnumerable<double> values)
        {
            var groups = values.GroupBy(v => v).OrderByDescending(g => g.Count()).ToList();
            return groups.Count == 0 ? 10 : groups[0].Key;
        }
    }
}
