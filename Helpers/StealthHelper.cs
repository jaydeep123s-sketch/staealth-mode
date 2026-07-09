using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace KabirAI.Helpers
{
    /// <summary>
    /// Applies stealth features to a WPF window to make it:
    /// - Invisible in screen captures (Zoom, Teams, OBS, etc.)
    /// - Click-through (mouse events pass through)
    /// - Hidden from Alt+Tab and taskbar
    /// - Always on top without stealing focus
    /// </summary>
    public static class StealthHelper
    {
        // P/Invoke for screen capture exclusion (Windows 10 2004+)
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint dwAffinity);

        // P/Invoke for extended window styles
        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowLong(IntPtr hwnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int SetWindowLong(IntPtr hwnd, int nIndex, int dwNewLong);

        // Constants
        private const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011; // Exclude from screen capture
        private const int GWL_EXSTYLE = -20;

        // Extended window styles
        private const int WS_EX_TRANSPARENT = 0x00000020;   // Click-through (mouse events pass through)
        private const int WS_EX_LAYERED = 0x00080000;       // Layered window (for transparency)
        private const int WS_EX_TOOLWINDOW = 0x00000080;    // Hide from Alt+Tab
        private const int WS_EX_NOACTIVATE = 0x08000000;    // Prevent focus stealing
        private const int WS_EX_TOPMOST = 0x00000008;       // Always on top

        /// <summary>
        /// Applies all stealth features to a WPF window.
        /// </summary>
        /// <param name="window">The window to make stealthy.</param>
        public static void ApplyStealth(Window window)
        {
            if (window == null) throw new ArgumentNullException(nameof(window));

            IntPtr handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero)
                throw new InvalidOperationException("Window handle is not available.");

            // 1. Exclude from screen capture (the $149/month feature)
            bool affinityResult = SetWindowDisplayAffinity(handle, WDA_EXCLUDEFROMCAPTURE);
            if (!affinityResult)
            {
                System.Diagnostics.Debug.WriteLine("SetWindowDisplayAffinity failed. Make sure you are on Windows 10 2004 or later.");
            }

            // 2. Apply extended window styles
            int exStyle = GetWindowLong(handle, GWL_EXSTYLE);
            if (exStyle == 0)
            {
                System.Diagnostics.Debug.WriteLine("GetWindowLong failed: " + Marshal.GetLastWin32Error());
            }

            exStyle |= WS_EX_TRANSPARENT;      // Click-through
            exStyle |= WS_EX_LAYERED;          // Support transparency
            exStyle |= WS_EX_TOOLWINDOW;       // Hide from Alt+Tab
            exStyle |= WS_EX_NOACTIVATE;       // Don't steal focus
            exStyle |= WS_EX_TOPMOST;          // Always on top

            SetWindowLong(handle, GWL_EXSTYLE, exStyle);

            // 3. Ensure WPF properties match
            window.Topmost = true;
            window.ShowInTaskbar = false;
        }

        /// <summary>
        /// Removes screen capture exclusion (if you temporarily want to allow capture).
        /// </summary>
        public static void RemoveScreenCaptureExclusion(Window window)
        {
            if (window == null) throw new ArgumentNullException(nameof(window));

            IntPtr handle = new WindowInteropHelper(window).Handle;
            if (handle != IntPtr.Zero)
                SetWindowDisplayAffinity(handle, 0); // 0 = default (allow capture)
        }
    }
}