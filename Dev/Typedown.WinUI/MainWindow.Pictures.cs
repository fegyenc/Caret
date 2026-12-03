using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;
using Typedown.WinUI.Models;
using Typedown.WinUI.Utilities;

namespace Typedown.WinUI
{
    // The pictures of the editor view: every picture, style sheet, font or video the page asks for over http or https passes
    // through EditorView_WebResourceRequested.
    // - A picture on this computer comes from Caret's own https address (https://caret-picture.local/C:/..., made by the page
    //   from file:///: Muya utils localPictureUrl) and is served from disk, from this computer's drives only (LocalFilePath).
    //   Before 2.13 the page asked for file:/// itself, which Chromium allows in an https page only with web security off.
    // - Anything from the internet follows Settings > Pictures from the internet: "ask" (the default) blocks it and opens a
    //   bar over the note that offers to load it for this note, "always" lets it through, "never" blocks it without asking.
    //   Loading a picture from a website tells that website that the note was opened (and from where): a note someone sends
    //   could otherwise report when it is read. Blocking here, at the request, covers every way a note can name one
    //   (Markdown, its HTML, srcset, CSS, the split preview), not just Muya's pictures.
    public sealed partial class MainWindow
    {
        private static readonly CoreWebView2WebResourceContext[] RemoteContexts =
        {
            CoreWebView2WebResourceContext.Image, CoreWebView2WebResourceContext.Media,
            CoreWebView2WebResourceContext.Stylesheet, CoreWebView2WebResourceContext.Font,
        };

        private static readonly Dictionary<string, string> ImageMimeTypes = new()
        {
            [".png"] = "image/png",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".jfif"] = "image/jpeg",
            [".gif"] = "image/gif",
            [".svg"] = "image/svg+xml",
            [".webp"] = "image/webp",
            [".bmp"] = "image/bmp",
            [".ico"] = "image/x-icon",
            [".avif"] = "image/avif",
        };

        // The notes whose pictures from the internet the user chose to load (the bar's Load pictures), for this session:
        // a tab and the file it shows, so another note opened in the same tab asks again.
        private readonly HashSet<(object Tab, string Path)> internetPicturesAllowed = new();
        private (object Tab, string Path)? internetPicturesBlockedFor;
        // Notes whose bar the user closed: their pictures stay blocked without asking again (the split preview asks for them
        // at every change, which would open the bar again and again).
        private readonly HashSet<(object Tab, string Path)> internetPicturesDismissed = new();

        private (object Tab, string Path) CurrentPictureNote() => (activeDoc, file?.FilePath ?? "");

        private void RegisterPictureRequests()
        {
            var core = EditorView.CoreWebView2;
            foreach (var context in RemoteContexts)
            {
                core.AddWebResourceRequestedFilter("http://*", context);
                core.AddWebResourceRequestedFilter("https://*", context);
            }
            core.WebResourceRequested += EditorView_WebResourceRequested;
            // another note in the view: the bar was about the one before
            eventCenter.GetObservable<EditorEventArgs>("FileLoaded").Subscribe(_ => InternetPicturesNoteChanged());
        }

        // Another note is shown (a file loaded, another tab): a bar about the one before is closed.
        private void InternetPicturesNoteChanged()
        {
            if (internetPicturesBlockedFor != CurrentPictureNote()) InternetPicturesInfoBar.IsOpen = false;
        }

        // Another document in this tab (New, Open, a review that replaces it): what was decided for the old one does not carry
        // over, which matters for an untitled note, whose key is the tab and an empty path.
        private void ForgetInternetPictures(object tab)
        {
            internetPicturesAllowed.RemoveWhere(k => ReferenceEquals(k.Tab, tab));
            internetPicturesDismissed.RemoveWhere(k => ReferenceEquals(k.Tab, tab));
            if (internetPicturesBlockedFor is { } blocked && ReferenceEquals(blocked.Tab, tab))
            {
                internetPicturesBlockedFor = null;
                InternetPicturesInfoBar.IsOpen = false;
            }
        }

        // Synchronous and fast (a local file is opened, nothing waits), so no deferral is needed.
        private void EditorView_WebResourceRequested(CoreWebView2 sender, CoreWebView2WebResourceRequestedEventArgs args)
        {
            try
            {
                if (!Uri.TryCreate(args.Request.Uri, UriKind.Absolute, out var uri)) return;
                if (string.Equals(uri.Host, LocalFilePath.PictureHost, StringComparison.OrdinalIgnoreCase))
                {
                    ServeLocalPicture(sender, uri, args);
                    return;
                }
                if (string.Equals(uri.Host, EditorOrigin.Host, StringComparison.OrdinalIgnoreCase)) return;   // Caret's own page
                if (InternetPicturesAllowed()) return;
                args.Response = sender.Environment.CreateWebResourceResponse(null, 403, "Blocked", "Cache-Control: no-store");
                Log($"Pictures: blocked one from {uri.Host} ({settings.InternetPictures})");   // the host only: not the note's address
                if (settings.InternetPictures != "never" && !InternetPicturesInfoBar.IsOpen && !internetPicturesDismissed.Contains(CurrentPictureNote()))
                {
                    internetPicturesBlockedFor = CurrentPictureNote();
                    InternetPicturesInfoBar.IsOpen = true;
                }
            }
            catch (Exception ex)
            {
                Log($"WebResourceRequested EXCEPTION: {ex}");
            }
        }

        private bool InternetPicturesAllowed() => settings.InternetPictures switch
        {
            "always" => true,
            "never" => false,
            _ => internetPicturesAllowed.Contains(CurrentPictureNote()),
        };

        // Only a picture on this computer's drives: a network path (https://caret-picture.local/%5Cserver%5Cshare...) would
        // make Windows connect to that computer and send it the user's sign-in. Refused or missing: the picture shows as failed.
        private void ServeLocalPicture(CoreWebView2 core, Uri uri, CoreWebView2WebResourceRequestedEventArgs args)
        {
            var localPath = LocalFilePath.FromPictureUrl(uri);
            if (localPath == null)
            {
                Log($"Pictures: refused, not on this computer: {uri.AbsolutePath}");
                args.Response = core.Environment.CreateWebResourceResponse(null, 403, "Blocked", "Cache-Control: no-store");
                return;
            }
            if (!File.Exists(localPath))
            {
                Log($"Pictures: not found, {localPath}");
                args.Response = core.Environment.CreateWebResourceResponse(null, 404, "Not Found", "Cache-Control: no-store");
                return;
            }
            var contentType = ImageMimeTypes.TryGetValue(Path.GetExtension(localPath).ToLowerInvariant(), out var mime) ? mime : "application/octet-stream";
            var stream = File.OpenRead(localPath);
            args.Response = core.Environment.CreateWebResourceResponse(stream.AsRandomAccessStream(), 200, "OK", $"Content-Type: {contentType}\nCache-Control: no-store");
        }

        // The bar's Load pictures: this note's pictures from the internet, until Caret closes.
        private void InternetPicturesLoad_Click(object sender, RoutedEventArgs e)
        {
            internetPicturesAllowed.Add(CurrentPictureNote());
            InternetPicturesInfoBar.IsOpen = false;
            PostMessage("ReloadPictures", null);
        }

        // The bar's close button: this note's pictures stay blocked, and the bar does not come back for it until Caret closes.
        private void InternetPicturesBar_CloseButtonClick(InfoBar sender, object args) => internetPicturesDismissed.Add(CurrentPictureNote());

        // The bar's Always load: the setting, for every note from now on.
        private void InternetPicturesAlways_Click(object sender, RoutedEventArgs e)
        {
            settings.InternetPictures = "always";
            SyncInternetPicturesBox();
            InternetPicturesInfoBar.IsOpen = false;
            PostMessage("ReloadPictures", null);
        }

        private void SyncInternetPicturesBox()
        {
            var was = suppressSettingsEvents;
            suppressSettingsEvents = true;
            InternetPicturesComboBox.SelectedIndex = settings.InternetPictures switch { "always" => 1, "never" => 2, _ => 0 };
            suppressSettingsEvents = was;
        }

        private void InternetPicturesComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (suppressSettingsEvents) return;
            var choice = (InternetPicturesComboBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "ask";
            if (choice == settings.InternetPictures) return;
            settings.InternetPictures = choice;
            if (choice != "ask") InternetPicturesInfoBar.IsOpen = false;
            if (choice == "always") PostMessage("ReloadPictures", null);
        }
    }
}
