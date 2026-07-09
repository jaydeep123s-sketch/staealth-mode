using System;
using System.IO;
using System.Text.Json;

namespace KabirAI
{
    /// <summary>
    /// Data model for all user settings.
    /// </summary>
    public class SettingsData
    {
        public string GroqApiKey { get; set; } = "";
        public string DeepSeekApiKey { get; set; } = ""; // Together AI key
        public double OverlayOpacity { get; set; } = 0.85;
        public string GlobalHotkey { get; set; } = "Ctrl+Shift+H";
        public string OverlayPositionX { get; set; } = "Right";  // Left, Center, Right
        public string OverlayPositionY { get; set; } = "Bottom"; // Top, Center, Bottom
        public bool LaunchOnStartup { get; set; } = false;
    }

    /// <summary>
    /// Manages loading and saving of user settings to a JSON file.
    /// </summary>
    public static class SettingsManager
    {
        private static readonly string SettingsFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "KabirAI",
            "settings.json"
        );

        private static SettingsData _current;
        public static SettingsData Current
        {
            get
            {
                if (_current == null)
                    Load();
                return _current;
            }
        }

        /// <summary>
        /// Loads settings from disk, or creates default if not present.
        /// </summary>
        public static void Load()
        {
            try
            {
                if (File.Exists(SettingsFilePath))
                {
                    string json = File.ReadAllText(SettingsFilePath);
                    _current = JsonSerializer.Deserialize<SettingsData>(json) ?? new SettingsData();
                }
                else
                {
                    _current = new SettingsData();
                    Save(); // create default file
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Settings load failed: {ex.Message}");
                _current = new SettingsData();
            }
        }

        /// <summary>
        /// Saves current settings to disk.
        /// </summary>
        public static void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(SettingsFilePath);
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(Current, options);
                File.WriteAllText(SettingsFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Settings save failed: {ex.Message}");
            }
        }
    }
}