using System;
using System.Drawing;
using System.Windows.Forms;

namespace NoBorders
{
    internal sealed partial class MainForm
    {
        private const int PopupOffscreen      = -32000;
        private const int PopupFallbackMs     = 1500;
        private const int PopupMinHeight      = 60;
        private const int PopupScreenMargin   = 40;

        private static Rectangle PopupWorkingArea() =>
            Screen.PrimaryScreen?.WorkingArea ?? Screen.AllScreens[0].WorkingArea;

        private static Point CenterOnScreen(Rectangle area, Size size) =>
            new Point(area.X + (area.Width - size.Width) / 2, area.Y + (area.Height - size.Height) / 2);

        private static bool IsPopupPlaced(Form popup) => popup.Location.X != PopupOffscreen;

        private void ShowPopupFitToContent(Form popup, int radius, Func<Rectangle, Size, Point> place, Action show)
        {
            popup.Location = new Point(PopupOffscreen, PopupOffscreen);
            ApplyPopupRegion(popup, radius);
            show();

            var fallback = new System.Windows.Forms.Timer { Interval = PopupFallbackMs };
            fallback.Tick += (s, e) =>
            {
                fallback.Stop();
                fallback.Dispose();
                if (popup.IsDisposed || IsPopupPlaced(popup)) return;
                popup.Location = place(PopupWorkingArea(), popup.Size);
            };
            fallback.Start();
        }

        private void FitPopupHeight(Form popup, int measuredHeight, int radius, Func<Rectangle, Size, Point> place)
        {
            if (popup.IsDisposed) return;
            if (popup.InvokeRequired)
            {
                popup.BeginInvoke(new MethodInvoker(() => FitPopupHeight(popup, measuredHeight, radius, place)));
                return;
            }

            var area   = PopupWorkingArea();
            int height = Math.Clamp(measuredHeight, PopupMinHeight, Math.Max(PopupMinHeight, area.Height - PopupScreenMargin));
            popup.Size = new Size(popup.Width, height);
            ApplyPopupRegion(popup, radius);
            popup.Location = place(area, popup.Size);
        }

        private static void ApplyPopupRegion(Form popup, int radius)
        {
            var old = popup.Region;
            using (var path = RoundedRect(new Rectangle(0, 0, popup.Width, popup.Height), radius))
                popup.Region = new Region(path);
            old?.Dispose();
        }
    }
}
