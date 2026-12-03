using System;
using System.IO;
using Typedown.WinUI.Services.Export;
using Xunit;

namespace Caret.ConverterTests
{
    // The exports that read a note's pictures (Markdown with pictures (.zip), Collect pictures, Word) do not look for a picture on
    // another computer: just looking for \\server\share\x.png makes Windows send that computer the user's sign-in (Utilities/LocalFilePath.cs).
    // The picture is a real file reached through this PC's own admin share (\\127.0.0.1\C$\...), so before the fix it was read over the
    // network; now it is listed as missing (zip, Collect) or skipped (Word), and nothing connects. The same file by its drive path is the control.
    // Where the admin share cannot be read (no file sharing, no admin rights) a missing picture proves nothing, so those tests are skipped.
    public class ExportNetworkPicturesTests : IDisposable
    {
        // a 1x1 PNG
        private static readonly byte[] Png = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

        private readonly string note = TestPaths.NewTempFolder();
        private readonly string elsewhere = TestPaths.NewTempFolder();
        private readonly string picture;

        public ExportNetworkPicturesTests()
        {
            picture = Path.Combine(elsewhere, "p.png");
            File.WriteAllBytes(picture, Png);
        }

        public void Dispose()
        {
            Directory.Delete(note, true);
            Directory.Delete(elsewhere, true);
        }

        // C:\Users\x\p.png -> \\127.0.0.1\C$\Users\x\p.png
        private string Unc => @"\\127.0.0.1\" + picture[0] + "$" + picture.Substring(2);

        // file:///%5C127.0.0.1%5CC$%5C... and file:///%2F127.0.0.1/C$/...: not "UNC" to Uri, but their LocalPath is //127.0.0.1/C$/...
        private string UncFileUri => "file:///" + Unc.Substring(1).Replace(@"\", "%5C");

        private string UncFileUri2 => "file:///%2F" + Unc.Substring(2).Replace('\\', '/');

        // The test's own picture must be readable through the share (the test reads it, not the export): otherwise "missing" would
        // not tell a refused picture from an unreachable one, so the test fails instead of passing for nothing.
        // (its bytes are read, not only its existence checked: Windows grants reading a file's attributes and its data separately)
        private void RequireReadableThroughShare() =>
            Assert.Equal(Png, File.ReadAllBytes(Unc));

        [AdminShareFact]
        public void The_zip_export_lists_a_picture_on_a_network_path_as_missing_and_does_not_pack_it()
        {
            RequireReadableThroughShare();
            var markdown = $"![a]({UncFileUri})\n![b]({UncFileUri2})\n<img src=\"{Unc}\">\n";
            var result = NotePackager.Pack(markdown, note);
            Assert.Empty(result.Pictures);
            Assert.Equal(3, result.Missing.Count);
            Assert.Equal(markdown, result.Markdown);
        }

        [AdminShareFact]
        public void Collect_does_not_copy_a_picture_on_a_network_path()
        {
            RequireReadableThroughShare();
            var result = NotePackager.Collect($"![a]({UncFileUri})\n", note);
            Assert.Equal(0, result.Copied);
            Assert.Single(result.Missing);
            Assert.Empty(Directory.GetFiles(note, "*", SearchOption.AllDirectories));
        }

        [Fact]
        public void The_same_picture_by_its_drive_path_is_still_packed()
        {
            var result = NotePackager.Pack($"![a]({picture.Replace('\\', '/')})\n", note);
            Assert.Single(result.Pictures);
            Assert.Empty(result.Missing);
        }

        [AdminShareFact]
        public void The_Word_export_skips_a_picture_on_a_network_path_and_keeps_the_local_one()
        {
            RequireReadableThroughShare();
            var path = Path.Combine(note, "out.docx");
            var result = WordExporter.ExportToFile($"![net]({UncFileUri})\n\n![net2]({UncFileUri2})\n\n<img src=\"{Unc}\">\n\n![local]({picture.Replace('\\', '/')})\n", path,
                new WordExportOptions { BaseFolder = note });
            Assert.Equal(1, result.Pictures);
        }
    }

    // A test that needs this PC's own admin share (\\127.0.0.1\C$): it is skipped, and says why, when the share cannot be read here. The
    // check looks once, through the share, at the temp folder the tests put their picture in (TestPaths.NewTempFolder: its drive is the
    // share the tests use), a connection to this PC only.
    public sealed class AdminShareFactAttribute : FactAttribute
    {
        private static readonly Lazy<bool> Readable = new(() =>
        {
            try
            {
                var temp = Path.GetFullPath(Path.GetTempPath());
                return temp.Length >= 3 && temp[1] == ':' && Directory.Exists(@"\\127.0.0.1\" + temp[0] + "$" + temp.Substring(2));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return false;
            }
        });

        public AdminShareFactAttribute()
        {
            if (!Readable.Value) Skip = @"This PC's admin share (\\127.0.0.1\C$) cannot be read here, so a refused picture cannot be told from an unreachable one.";
        }
    }
}
