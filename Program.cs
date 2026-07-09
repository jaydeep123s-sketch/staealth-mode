using System;
using System.Drawing;
using System.Threading;
using System.Windows;
using System.Windows.Forms;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;
using KabirAI.Services;
using KabirAI.Helpers;
using System.Threading.Tasks;

namespace KabirAI
{
    static class Program
    {
        private static Mutex _mutex;
        private static NotifyIcon _trayIcon;
        private static MainWindow _mainWindow;
        private static OverlayWindow _overlayWindow;
        private static AudioCaptureService _audioCapture;
        private static SpeechRecognizerService _speechRecognizer;
        private static OrchestratorService _orchestrator;
        private static HotkeyManager _hotkeyManager;

        [STAThread]
        static void Main()
        {
            // 1. Single instance check
            _mutex = new Mutex(true, "KabirAI_SingleInstance", out bool createdNew);
            if (!createdNew)
            {
                MessageBox.Show("Kabir AI is already running.", "Kabir AI",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // 2. Initialize WPF application
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            var app = new App();
            app.InitializeComponent();

            // 3. Load settings
            SettingsManager.Load();

            // 4. Create windows (hidden initially)
            _mainWindow = new MainWindow();
            _overlayWindow = new OverlayWindow();

            // 5. Setup system tray
            SetupTrayIcon();

            // 6. Initialize services
            InitializeServices();

            // 7. Register global hotkey
            RegisterHotkey();

            // 8. Start application (no window shown, only tray)
            app.Run();
        }

        private static void InitializeServices()
        {
            // Audio capture from system sound (interviewer's voice)
            _audioCapture = new AudioCaptureService();
            
            // Speech recognition using local Whisper model
            string modelPath = System.IO.Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, "ggml-tiny.bin");
            _speechRecognizer = new SpeechRecognizerService(modelPath);

            // AI clients
            var groqClient = new GroqApiClient(SettingsManager.Current.GroqApiKey);
            var deepSeekClient = new DeepSeekApiClient(SettingsManager.Current.DeepSeekApiKey);

            // Orchestrator with display callback
            _orchestrator = new OrchestratorService(groqClient, deepSeekClient, DisplayAnswer);

            // Wire events: audio captured → transcribe → orchestrate
            _audioCapture.AudioDataCaptured += async (s, audioBytes) =>
            {
                try
                {
                    string question = await _speechRecognizer.TranscribeAudioAsync(audioBytes);
                    if (!string.IsNullOrWhiteSpace(question))
                        await _orchestrator.ProcessQuestionAsync(question);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Processing error: {ex.Message}");
                }
            };
        }

        private static void DisplayAnswer(string answer)
        {
            // Update overlay UI on the UI thread
            _overlayWindow.Dispatcher.Invoke(() =>
            {
                _overlayWindow.SetAnswer(answer);
                if (_overlayWindow.Visibility != Visibility.Visible)
                    _overlayWindow.Show();
            });
        }

        private static void RegisterHotkey()
        {
            // Default hotkey: Ctrl+Shift+H
            _hotkeyManager = new HotkeyManager(
                window: _overlayWindow,
                key: System.Windows.Input.Key.H,
                modifiers: System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Shift,
                callback: ToggleOverlay
            );
        }

        private static void ToggleOverlay()
        {
            _overlayWindow.Dispatcher.Invoke(() =>
            {
                if (_overlayWindow.Visibility == Visibility.Visible)
                {
                    _overlayWindow.Hide();
                    _audioCapture?.StopCapture();
                }
                else
                {
                    _overlayWindow.Show();
                    _audioCapture?.StartCapture();
                }
            });
        }

        private static void SetupTrayIcon()
        {
            var contextMenu = new ContextMenuStrip();

            var showOverlayItem = new ToolStripMenuItem("Show Overlay", null, (s, e) => ShowOverlay());
            var hideOverlayItem = new ToolStripMenuItem("Hide Overlay", null, (s, e) => HideOverlay());
            var settingsItem = new ToolStripMenuItem("Settings", null, (s, e) => OpenSettings());
            var exitItem = new ToolStripMenuItem("Exit", null, (s, e) => ExitApplication());

            contextMenu.Items.Add(showOverlayItem);
            contextMenu.Items.Add(hideOverlayItem);
            contextMenu.Items.Add(new ToolStripSeparator());
            contextMenu.Items.Add(settingsItem);
            contextMenu.Items.Add(new ToolStripSeparator());
            contextMenu.Items.Add(exitItem);

            _trayIcon = new NotifyIcon
            {
                Icon = SystemIcons.Application, // Replace with custom icon later
                Text = "Kabir AI - Interview Assistant",
                ContextMenuStrip = contextMenu,
                Visible = true
            };

            _trayIcon.DoubleClick += (s, e) => ToggleOverlay();
        }

        private static void ShowOverlay()
        {
            _overlayWindow.Dispatcher.Invoke(() =>
            {
                _overlayWindow.Show();
                _audioCapture?.StartCapture();
            });
        }

        private static void HideOverlay()
        {
            _overlayWindow.Dispatcher.Invoke(() =>
            {
                _overlayWindow.Hide();
                _audioCapture?.StopCapture();
            });
        }

        private static void OpenSettings()
        {
            _mainWindow.Dispatcher.Invoke(() =>
            {
                _mainWindow.Show();
                _mainWindow.Activate();
            });
        }

        private static void ExitApplication()
        {
            // Clean up resources
            _audioCapture?.StopCapture();
            _audioCapture?.Dispose();
            _speechRecognizer?.Dispose();
            _hotkeyManager?.Dispose();
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _mutex?.ReleaseMutex();
            Application.Current.Shutdown();
        }

        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception ex = e.ExceptionObject as Exception;
            MessageBox.Show($"A critical error occurred:\n{ex?.Message}", "Kabir AI Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}