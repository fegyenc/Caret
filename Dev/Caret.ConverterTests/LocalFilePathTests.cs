using System;
using Typedown.WinUI.Utilities;
using Xunit;

namespace Caret.ConverterTests
{
    // Which files a document may name and have read when it opens (Utilities/LocalFilePath.cs): the pictures of a note
    // (MainWindow.EditorView_WebResourceRequested) and the schema of an XML file. Only this computer's drives; a network
    // path, however it is written, is refused before anything looks for the file (looking makes Windows connect and sign in).
    public class LocalFilePathTests
    {
        [Theory]
        [InlineData("file:///C:/Users/me/notes/picture.png", @"C:\Users\me\notes\picture.png")]
        [InlineData("file:///C:/Users/me/My%20notes/picture.png", @"C:\Users\me\My notes\picture.png")]
        [InlineData("file:///Z:/nas/picture.png", @"Z:\nas\picture.png")]   // a mapped drive: the user set it up
        public void A_file_on_a_drive_is_read(string uri, string expected) =>
            Assert.Equal(expected, LocalFilePath.FromFileUri(new Uri(uri)));

        [Theory]
        [InlineData("file://server/share/picture.png")]
        [InlineData("file:////server/share/picture.png")]
        [InlineData("file:///%5Cserver%5Cshare%5Cpicture.png")]      // the form that got through in 2.12 (proven on 2026-11-21)
        [InlineData("file:///%2Fserver/share/picture.png")]          // the same with an encoded slash
        [InlineData("file:///%5C%5Cserver%5Cshare%5Cpicture.png")]
        [InlineData("file:///%2F%2Fserver/share/picture.png")]
        [InlineData("file:///%5C%5C%3F%5CUNC%5Cserver%5Cshare%5Cpicture.png")]   // \\?\UNC\server\share
        [InlineData("file:///%5C%5C.%5CUNC%5Cserver%5Cshare%5Cpicture.png")]     // \\.\UNC\server\share
        public void A_network_path_is_refused(string uri) =>
            Assert.Null(LocalFilePath.FromFileUri(new Uri(uri)));

        [Theory]
        [InlineData(@"\\server\share\picture.png")]
        [InlineData("//server/share/picture.png")]
        [InlineData(@"\\?\UNC\server\share\picture.png")]
        [InlineData(@"\\?\C:\picture.png")]   // a device path: never written by Caret, refused rather than reasoned about
        [InlineData("")]
        [InlineData(null)]
        public void A_path_off_the_drives_is_refused(string path) =>
            Assert.Null(LocalFilePath.OnDrive(path));

        [Fact]
        public void Not_a_file_is_refused()
        {
            Assert.Null(LocalFilePath.FromFileUri(new Uri("https://example.com/picture.png")));
            Assert.Null(LocalFilePath.FromFileUri(null));
        }

        // A link clicked in a note (MainWindow.OpenLink): a drive, or the share the note itself is on; no other network path.
        [Theory]
        [InlineData(@"C:\Users\me\report.pdf", @"C:\Users\me\notes\a.md", @"C:\Users\me\report.pdf")]
        [InlineData(@"C:\Users\me\report.pdf", null, @"C:\Users\me\report.pdf")]                                       // an unsaved note
        [InlineData(@"\\nas\team\docs\report.pdf", @"\\nas\team\notes\a.md", @"\\nas\team\docs\report.pdf")]             // same share as the note
        [InlineData(@"\\NAS\Team\docs\report.pdf", @"\\nas\team\notes\a.md", @"\\NAS\Team\docs\report.pdf")]             // case does not matter
        [InlineData(@"\\nas\other\report.pdf", @"\\nas\team\notes\a.md", null)]                                          // another share
        [InlineData(@"\\nas\team\notes\..\..\..\other\x.xsd", @"\\nas\team\notes", @"\\nas\team\other\x.xsd")]        // .. cannot leave the share
        [InlineData(@"\\nas\team\notes\library.xsd", @"\\nas\team\notes", @"\\nas\team\notes\library.xsd")]           // a folder as the anchor (XmlSchemaCheck)
        [InlineData(@"\\attacker\share\report.pdf", @"\\nas\team\notes\a.md", null)]
        [InlineData(@"\\attacker\share\report.pdf", @"C:\Users\me\notes\a.md", null)]
        [InlineData("//127.0.0.1/C$/x.jpg", @"C:\Users\me\notes\a.md", null)]                                            // Uri.LocalPath of file:///%5C127.0.0.1...
        [InlineData(@"\\nas\team\docs\report.pdf", @"\\?\UNC\nas\team\notes\a.md", null)]                               // a device path is never trusted
        public void A_linked_file_is_opened_only_from_a_drive_or_the_notes_own_share(string path, string note, string expected) =>
            Assert.Equal(expected, LocalFilePath.ForLink(path, note));

        // The editor views take only Caret's own page (Utilities/EditorOrigin.cs, Services/EditorPageGuard.cs).
        [Theory]
        [InlineData("https://typedown.editor.local/index.html", true)]
        [InlineData("https://typedown.editor.local/index.html#teleprompter", true)]
        [InlineData("https://TYPEDOWN.editor.local/", true)]
        [InlineData("https://example.net/form?", false)]                       // where a form in a note sent the editor (2026-12-02)
        [InlineData("http://typedown.editor.local/index.html", false)]
        [InlineData("https://typedown.editor.local:8443/index.html", false)]
        [InlineData("https://typedown.editor.local.example.net/", false)]
        [InlineData("https://user@typedown.editor.local/", false)]
        [InlineData("file:///C:/index.html", false)]
        [InlineData("about:blank", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void Only_carets_own_page_is_the_editor_page(string uri, bool own) =>
            Assert.Equal(own, EditorOrigin.IsOwnPage(uri));

        [Fact]
        public void A_frame_may_also_be_the_previews_own_document()
        {
            Assert.True(EditorOrigin.IsOwnFrame("about:srcdoc"));
            Assert.True(EditorOrigin.IsOwnFrame("about:blank"));
            Assert.False(EditorOrigin.IsOwnFrame("https://example.net/"));
        }

        // Local pictures come from Caret's https address since 2.13 (MainWindow.Pictures.cs, Muya utils localPictureUrl):
        // the page turns file:///C:/x.png into https://caret-picture.local/C:/x.png; the host reads it back, drives only.
        [Theory]
        [InlineData("https://caret-picture.local/C:/Users/me/notes/picture.png", @"C:\Users\me\notes\picture.png")]
        [InlineData("https://caret-picture.local/C:/Users/me/My%20notes/picture.png?msec=1795293078462", @"C:\Users\me\My notes\picture.png")]
        [InlineData("https://CARET-PICTURE.local/Z:/nas/picture.png", @"Z:\nas\picture.png")]
        [InlineData("https://caret-picture.local/C:/Users/me/%C3%A1rv%C3%ADz.png", @"C:\Users\me\árvíz.png")]
        public void A_local_picture_address_gives_its_file(string url, string expected) =>
            Assert.Equal(expected, LocalFilePath.FromPictureUrl(new Uri(url)));

        [Theory]
        [InlineData("https://caret-picture.local/%2F%2Fserver/share/picture.png")]       // //server/share
        [InlineData("https://caret-picture.local/%5C%5Cserver%5Cshare%5Cpicture.png")]   // \\server\share
        [InlineData("https://caret-picture.local//server/share/picture.png")]
        [InlineData("https://caret-picture.local/%5C%5C%3F%5CUNC%5Cserver%5Cshare%5Cx.png")]
        [InlineData("http://caret-picture.local/C:/picture.png")]                         // not https
        [InlineData("https://caret-picture.local:8443/C:/picture.png")]
        [InlineData("https://caret-picture.local.example.net/C:/picture.png")]
        [InlineData("https://example.com/C:/picture.png")]
        public void Anything_else_is_not_a_local_picture(string url)
        {
            var path = LocalFilePath.FromPictureUrl(new Uri(url));
            // never a network or device path; a single leading slash may become this drive's root, which is still local
            Assert.True(path == null || (path.Length >= 3 && path[1] == ':' && path[2] == '\\'), path);
            if (url.Contains("example") || url.StartsWith("http:") || url.Contains(":8443")) Assert.Null(path);
        }
    }
}
