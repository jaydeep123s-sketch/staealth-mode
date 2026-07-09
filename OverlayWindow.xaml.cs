using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media.Animation;
using KabirAI.Helpers;

namespace KabirAI
{
    public partial class OverlayWindow : Window
    {
        public OverlayWindow()
        {
            InitializeComponent();
            // Set initial opacity from settings
            Opacity = SettingsManager.Current.OverlayOpacity;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Apply all stealth features (screen capture exclusion, click-through, etc.)
            StealthHelper.ApplyStealth(this);

            // Start with fade-in animation
            var fadeIn = (Storyboard)FindResource("FadeInStoryboard");
            fadeIn.Begin(this);
        }

        /// <summary>
        /// Updates the overlay text with the AI answer.
        /// </summary>
        public void SetAnswer(string answer)
        {
            AnswerTextBlock.Text = answer;
        }

        /// <summary>
        /// Hides the window with a smooth fade-out animation.
        /// </summary>
        public new void Hide()
        {
            var fadeOut = (Storyboard)FindResource("FadeOutStoryboard");
            fadeOut.Begin(this);
        }

        private void FadeOut_Completed(object sender, EventArgs e)
        {
            // Actually hide after animation completes
            base.Hide();
        }

        /// <summary>
        /// Shows the window with a fade-in animation.
        /// </summary>
        public new void Show()
        {
            base.Show();
            var fadeIn = (Storyboard)FindResource("FadeInStoryboard");
            fadeIn.Begin(this);
        }
    }
}