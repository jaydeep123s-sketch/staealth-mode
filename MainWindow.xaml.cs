using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Diagnostics;
using Microsoft.Win32;

namespace KabirAI
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            LoadSettings();

            OpacitySlider.ValueChanged += (s, e) => UpdateOpacityText();
        }

        private void LoadSettings()
        {
            var settings = SettingsManager.Current;
            GroqApiKeyBox.Password = settings.GroqApiKey ?? "";
            DeepSeekApiKeyBox.Password = settings.DeepSeekApiKey ?? "";
            OpacitySlider.Value = settings.OverlayOpacity;
            HotkeyTextBox.Text = settings.GlobalHotkey ?? "Ctrl+Shift+H";
            UpdateOpacityText();

            // Load startup registry key
            using (var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run"))
            {
                // Registry logic here (if needed)
            }
        }

        private void UpdateOpacityText()
        {
            // Example logic for updating opacity text
            OpacityValueText.Text = $"{OpacitySlider.Value:F0}%";
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            var settings = SettingsManager.Current;
            settings.GroqApiKey = GroqApiKeyBox.Password;
            settings.DeepSeekApiKey = DeepSeekApiKeyBox.Password;
            settings.OverlayOpacity = OpacitySlider.Value;
            settings.GlobalHotkey = HotkeyTextBox.Text;
            settings.Save();
            MessageBox.Show("Settings saved!");
        }
    }
}