using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Whisper.net;
using Whisper.net.Ggml;

namespace KabirAI.Services
{
    /// <summary>
    /// Transcribes speech to text using a local Whisper model (GGML format).
    /// Model file is loaded once and reused for all transcriptions.
    /// </summary>
    public class SpeechRecognizerService : IDisposable
    {
        private readonly WhisperFactory _whisperFactory;
        private WhisperProcessor _processor;

        public event EventHandler<string> TextRecognized;

        public SpeechRecognizerService(string modelPath = "ggml-tiny.bin")
        {
            if (!File.Exists(modelPath))
                throw new FileNotFoundException($"Whisper model not found at: {modelPath}. Please download ggml-tiny.bin and place it in the application folder.");

            _whisperFactory = WhisperFactory.FromPath(modelPath);
            InitializeProcessor();
        }

        private void InitializeProcessor()
        {
            _processor = _whisperFactory.CreateBuilder()
                .WithLanguage("auto")       // auto-detect language (handles English, Hindi, etc.)
                .WithTranslate(false)       // we want transcription, not translation
                .WithNoContext(true)        // no previous context needed for short clips
                .WithThreads(4)             // use multiple threads for speed
                .Build();
        }

        /// <summary>
        /// Transcribes a WAV audio byte array to text asynchronously.
        /// </summary>
        /// <param name="wavAudioBytes">Audio data in WAV format (16kHz mono recommended).</param>
        /// <returns>Transcribed text, or empty string if nothing recognized.</returns>
        public async Task<string> TranscribeAudioAsync(byte[] wavAudioBytes)
        {
            if (wavAudioBytes == null || wavAudioBytes.Length == 0)
                return string.Empty;

            using var memStream = new MemoryStream(wavAudioBytes);
            var resultBuilder = new StringBuilder();

            try
            {
                await foreach (var segment in _processor.ProcessAsync(memStream))
                {
                    if (!string.IsNullOrWhiteSpace(segment.Text))
                        resultBuilder.Append(segment.Text + " ");
                }

                string finalText = resultBuilder.ToString().Trim();

                if (!string.IsNullOrEmpty(finalText))
                    TextRecognized?.Invoke(this, finalText);

                return finalText;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Whisper transcription error: {ex.Message}");
                return string.Empty; // fail silently, don't crash the app
            }
        }

        public void Dispose()
        {
            _processor?.Dispose();
            _whisperFactory?.Dispose();
        }
    }
}