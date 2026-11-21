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
