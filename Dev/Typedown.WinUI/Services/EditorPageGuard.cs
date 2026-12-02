using System;
using Microsoft.Web.WebView2.Core;
using Typedown.WinUI.Utilities;

namespace Typedown.WinUI.Services
{
    // Keeps an editor view on Caret's own page (Utilities/EditorOrigin.cs): a navigation elsewhere is stopped (a form or
    // a link in a note's HTML), a frame cannot load an outside page, and no new window opens. A new window the user asked
    // for (a link that opens in a new window) goes to Caret's own link handling instead, which sends web addresses to the
    // browser and checks local files. Messages are taken only from the page itself: see FromOwnPage.
    public static class EditorPageGuard
    {
        public static void Attach(CoreWebView2 core, Action<string> log, Action<string> openLink)
        {
            core.NavigationStarting += (s, args) =>
            {
                if (EditorOrigin.IsOwnPage(args.Uri)) return;
                args.Cancel = true;
                log?.Invoke($"Editor page: stopped a navigation to {args.Uri}");
            };
            core.FrameNavigationStarting += (s, args) =>
            {
                if (EditorOrigin.IsOwnFrame(args.Uri)) return;
                args.Cancel = true;
                log?.Invoke($"Editor page: stopped a frame navigation to {args.Uri}");
            };
            core.NewWindowRequested += (s, args) =>
            {
                args.Handled = true;   // no window: window.open answers null
                if (args.IsUserInitiated && openLink != null) openLink(args.Uri);
                else log?.Invoke($"Editor page: no new window for {args.Uri}");
            };
        }

        // A message from the editor view's own page, not from an outside page or a frame that got into it.
        public static bool FromOwnPage(CoreWebView2WebMessageReceivedEventArgs args) => EditorOrigin.IsOwnPage(args.Source);
    }
}
