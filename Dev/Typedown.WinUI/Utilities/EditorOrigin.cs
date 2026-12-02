using System;

namespace Typedown.WinUI.Utilities
{
    // Caret's editor views (the editor, the teleprompter) show only Caret's own page, served from this virtual host
    // (SetVirtualHostNameToFolderMapping). Anything else in them came from a document: a form in a note's HTML sent the
    // editor to an outside site with one click (proven 2026-12-02), and that page could then message Caret as if it were
    // the editor. So the views stay on this page and take messages only from it (Services/EditorPageGuard.cs).
    public static class EditorOrigin
    {
        public const string Host = "typedown.editor.local";

        // Caret's own page: https, this host, the default port. Any path or #part (index.html#teleprompter).
        public static bool IsOwnPage(string uri) =>
            Uri.TryCreate(uri, UriKind.Absolute, out var parsed)
            && parsed.Scheme == Uri.UriSchemeHttps
            && string.Equals(parsed.Host, Host, StringComparison.OrdinalIgnoreCase)
            && parsed.IsDefaultPort
            && string.IsNullOrEmpty(parsed.UserInfo);

        // A frame inside the page may also be one the page writes itself: the split preview is an iframe with srcdoc.
        public static bool IsOwnFrame(string uri) =>
            IsOwnPage(uri) || string.Equals(uri, "about:srcdoc", StringComparison.Ordinal) || string.Equals(uri, "about:blank", StringComparison.Ordinal);
    }
}
