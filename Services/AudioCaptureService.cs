using System;
using System.IO;
using NAudio.Wave;
using System.Threading.Tasks;

namespace KabirAI.Services
{
    /// <summary>
    /// Captures system audio (what you hear from speakers/headphones) using WASAPI Loopback.
    /// Perfect for capturing interviewer's voice in Zoom/Teams/Meet without background noise.
    /// </summary>
    public class AudioCaptureService : IDisposable
    {
        private WasapiLoopbackCapture _loopbackCapture;
        private MemoryStream _audioStream;
        private WaveFileWriter _waveWriter;
        private bool _isCapturing;

        /// <summary>
        /// Event raised when audio capture is stopped and audio data is ready (WAV byte array).
        /// </summary>
        public event EventHandler<byte[]> AudioDataCaptured;

        public AudioCaptureService()
        {
            // Initialize loopback capture with default system audio device
            _loopbackCapture = new WasapiLoopbackCapture();
            _loopbackCapture.DataAvailable += OnDataAvailable;
            _loopbackCapture.RecordingStopped += OnRecordingStopped;
        }

        private void OnDataAvailable(object sender, WaveInEventArgs e)
        {
            if (_waveWriter != null && e.BytesRecorded > 0)
            {
                _waveWriter.Write(e.Buffer, 0, e.BytesRecorded);
            }
        }

        private void OnRecordingStopped(object sender, StoppedEventArgs e)
        {
            // Finalize wave writer
            _waveWriter?.Dispose();
            _waveWriter = null;

            if (_audioStream != null)
            {
                byte[] audioBytes = _audioStream.ToArray();
                _audioStream.Dispose();
                _audioStream = null;

                // Fire event with complete audio data
                AudioDataCaptured?.Invoke(this, audioBytes);
            }

            _isCapturing = false;
        }

        /// <summary>
        /// Starts capturing system audio.
        /// </summary>
        public void StartCapture()
        {
            if (_isCapturing) return;

            _audioStream = new MemoryStream();
            _waveWriter = new WaveFileWriter(_audioStream, _loopbackCapture.WaveFormat);

            _loopbackCapture.StartRecording();
            _isCapturing = true;
        }

        /// <summary>
        /// Stops capturing and triggers AudioDataCaptured event.
        /// </summary>
        public void StopCapture()
        {
            if (!_isCapturing) return;
            _loopbackCapture.StopRecording();
        }

        public bool IsCapturing => _isCapturing;

        public void Dispose()
        {
            if (_loopbackCapture != null)
            {
                _loopbackCapture.DataAvailable -= OnDataAvailable;
                _loopbackCapture.RecordingStopped -= OnRecordingStopped;
                _loopbackCapture.Dispose();
                _loopbackCapture = null;
            }

            _waveWriter?.Dispose();
            _audioStream?.Dispose();
        }
    }
}