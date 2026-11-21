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
    }
}
