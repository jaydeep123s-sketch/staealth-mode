using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace KabirAI.Helpers
{
    /// <summary>
    /// Registers a global hotkey that works even when the app is not focused.
    /// Uses Windows API RegisterHotKey and WPF's ComponentDispatcher for message pumping.
    /// </summary>
    public class HotkeyManager : IDisposable
    {
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        // Modifier keys
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_WIN = 0x0008;

        private readonly int _hotkeyId;
        private readonly IntPtr _windowHandle;
        private readonly Action _callback;
        private bool _disposed;

        /// <summary>
        /// Creates a global hotkey.
        /// </summary>
        /// <param name="window">Any WPF window to receive the hotkey message.</param>
        /// <param name="key">The key (e.g., Key.H).</param>
        /// <param name="modifiers">Modifier keys (Control, Shift, Alt, Windows).</param>
        /// <param name="callback">Action to execute when hotkey is pressed.</param>
        /// <param name="hotkeyId">Unique ID for this hotkey (default 9000).</param>
        public HotkeyManager(Window window, Key key, ModifierKeys modifiers, Action callback, int hotkeyId = 9000)
        {
            if (window == null) throw new ArgumentNullException(nameof(window));
            if (callback == null) throw new ArgumentNullException(nameof(callback));

            _windowHandle = new WindowInteropHelper(window).Handle;
            _callback = callback;
            _hotkeyId = hotkeyId;

            uint mod = ConvertModifiers(modifiers);
            uint vk = (uint)KeyInterop.VirtualKeyFromKey(key);

            if (!RegisterHotKey(_windowHandle, hotkeyId, mod, vk))
                throw new InvalidOperationException($"Failed to register hotkey {modifiers}+{key}. It may already be registered by another application.");

            // Listen to WPF message loop for WM_HOTKEY
            ComponentDispatcher.ThreadPreprocessMessage += OnThreadPreprocessMessage;
        }

        private void OnThreadPreprocessMessage(ref MSG msg, ref bool handled)
        {
            const int WM_HOTKEY = 0x0312;
            if (msg.message == WM_HOTKEY && (int)msg.wParam == _hotkeyId)
            {
                _callback?.Invoke();
                handled = true; // prevent further processing
            }
        }

        private uint ConvertModifiers(ModifierKeys modifiers)
        {
            uint mod = 0;
            if (modifiers.HasFlag(ModifierKeys.Control)) mod |= MOD_CONTROL;
            if (modifiers.HasFlag(ModifierKeys.Shift)) mod |= MOD_SHIFT;
            if (modifiers.HasFlag(ModifierKeys.Alt)) mod |= MOD_ALT;
            if (modifiers.HasFlag(ModifierKeys.Windows)) mod |= MOD_WIN;
            return mod;
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                ComponentDispatcher.ThreadPreprocessMessage -= OnThreadPreprocessMessage;
                UnregisterHotKey(_windowHandle, _hotkeyId);
                _disposed = true;
            }
        }
    }
}