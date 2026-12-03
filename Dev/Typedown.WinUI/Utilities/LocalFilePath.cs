using System;
using System.IO;

namespace Typedown.WinUI.Utilities
{
    // A path that a document names (a picture in a note, the schema of an XML file) is read without asking only when it is on one
    // of this computer's drives. A network path (\\server\share) is refused: just looking for the file there makes Windows connect
    // to that computer and send it the user's sign-in, so a note could report where it was opened and leak a password hash.
    // Uri.IsUnc is not enough: file:///%5Cserver%5Cshare and file:///%2Fserver/share are not "UNC" to Uri, but their LocalPath
    // (//server/share) is a network path to Windows. So the decoded path is checked, as Windows will read it.
    // A mapped network drive (Z:) is still accepted: the user set it up, and it can only point where the user chose.
    public static class LocalFilePath
    {
        // The local path of a file: URI, or null when it is not a file on this computer's drives.
        public static string FromFileUri(Uri uri) => uri != null && uri.IsAbsoluteUri && uri.IsFile ? OnDrive(uri.LocalPath) : null;

        // The picture behind Caret's own https address for local pictures (https://caret-picture.local/C:/notes/x.png, made by the
        // editor page from file:///C:/notes/x.png: Muya utils localPictureUrl), or null when it is not one or not on a drive.
        // The query (?msec= that the page adds to reload a picture) is not part of the path.
        public const string PictureHost = "caret-picture.local";

        public static string FromPictureUrl(Uri uri)
        {
            if (uri == null || !uri.IsAbsoluteUri || uri.Scheme != Uri.UriSchemeHttps
                || !string.Equals(uri.Host, PictureHost, StringComparison.OrdinalIgnoreCase) || !uri.IsDefaultPort) return null;
            var path = Uri.UnescapeDataString(uri.AbsolutePath);
            if (path.StartsWith('/')) path = path.Substring(1);   // "/C:/notes/x.png" -> "C:/notes/x.png"
            return OnDrive(path);
        }

        // A file that a link in a note points to: on this computer's drives, or on the same network share as the note itself
        // (notes kept on a NAS link to each other; the user opened that share already). Any other network path is refused,
        // like a picture's, before anything looks for the file. Null when refused.
        public static string ForLink(string path, string notePath)
        {
            var local = OnDrive(path);
            if (local != null || string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(notePath)) return local;
            try
            {
                var full = Path.GetFullPath(path);
                var share = Path.GetPathRoot(Path.GetFullPath(notePath));   // \\server\share
                if (string.IsNullOrEmpty(share) || !share.StartsWith(@"\\", StringComparison.Ordinal)
                    || share.StartsWith(@"\\?\", StringComparison.Ordinal) || share.StartsWith(@"\\.\", StringComparison.Ordinal)) return null;
                return string.Equals(Path.GetPathRoot(full), share, StringComparison.OrdinalIgnoreCase) ? full : null;
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return null;
            }
        }

        // The full path when it is on a drive letter (C:\...), or null: a network path, a device path (\\?\, \\.\) or not a path.
        // Path.GetFullPath works on the text only, it does not touch the disk or the network.
        public static string OnDrive(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            try
            {
                var full = Path.GetFullPath(path);
                return full.Length >= 3 && char.IsAsciiLetter(full[0]) && full[1] == ':' && full[2] == '\\' ? full : null;
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return null;
            }
        }
    }
}
