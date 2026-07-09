using System;
using System.Threading;
using System.Threading.Tasks;
using KabirAI.Services;

namespace KabirAI.Services
{
    /// <summary>
    /// Coordinates between Groq and DeepSeek (via Together AI) to get the fastest and best answer.
    /// Displays the answer using a callback (usually to OverlayWindow).
    /// </summary>
    public class OrchestratorService
    {
        private readonly GroqApiClient _groqClient;
        private readonly DeepSeekApiClient _deepSeekClient;
        private readonly Action<string> _displayCallback;
        private readonly int _timeoutSeconds = 15; // max wait for any AI

        public OrchestratorService(GroqApiClient groqClient, DeepSeekApiClient deepSeekClient, Action<string> displayCallback)
        {
            _groqClient = groqClient ?? throw new ArgumentNullException(nameof(groqClient));
            _deepSeekClient = deepSeekClient ?? throw new ArgumentNullException(nameof(deepSeekClient));
            _displayCallback = displayCallback ?? throw new ArgumentNullException(nameof(displayCallback));
        }

        /// <summary>
        /// Processes the interview question: sends to both AIs, displays the fastest answer.
        /// </summary>
        public async Task ProcessQuestionAsync(string question)
        {
            if (string.IsNullOrWhiteSpace(question)) return;

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(_timeoutSeconds));

            // Start both tasks
            var groqTask = GetAnswerWithFallback(_groqClient, question, cts.Token);
            var deepSeekTask = GetAnswerWithFallback(_deepSeekClient, question, cts.Token);

            try
            {
                // Wait for the first successful answer
                var completedTask = await Task.WhenAny(groqTask, deepSeekTask);
                string answer = await completedTask;

                // Display the answer
                if (!string.IsNullOrWhiteSpace(answer))
                {
                    _displayCallback(answer);
                }
                else
                {
                    // If first completed task returned empty, wait for the other one (if not already completed)
                    var remainingTask = (completedTask == groqTask) ? deepSeekTask : groqTask;
                    if (!remainingTask.IsCompleted)
                    {
                        answer = await remainingTask;
                        if (!string.IsNullOrWhiteSpace(answer))
                            _displayCallback(answer);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Timeout – try to get any partial result
                System.Diagnostics.Debug.WriteLine("AI request timed out.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Orchestrator error: {ex.Message}");
            }
        }

        /// <summary>
        /// Gets answer from a specific AI client, with error handling returning empty string on failure.
        /// </summary>
        private async Task<string> GetAnswerWithFallback(dynamic client, string question, CancellationToken token)
        {
            try
            {
                // Since both clients have GetAnswerAsync, we can call directly
                // Using reflection or dynamic – better to use a common interface, but for simplicity we'll do:
                if (client is GroqApiClient groq)
                    return await groq.GetAnswerAsync(question).WaitAsync(token);
                else if (client is DeepSeekApiClient deepSeek)
                    return await deepSeek.GetAnswerAsync(question).WaitAsync(token);
                else
                    return string.Empty;
            }
            catch
            {
                return string.Empty; // fail silently
            }
        }

        /// <summary>
        /// Alternative method that returns the fastest answer without displaying it.
        /// Useful for testing or if you want to handle display elsewhere.
        /// </summary>
        public async Task<string> GetAnswerAsync(string question)
        {
            if (string.IsNullOrWhiteSpace(question)) return string.Empty;

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(_timeoutSeconds));
            var groqTask = GetAnswerWithFallback(_groqClient, question, cts.Token);
            var deepSeekTask = GetAnswerWithFallback(_deepSeekClient, question, cts.Token);

            var completedTask = await Task.WhenAny(groqTask, deepSeekTask);
            string answer = await completedTask;

            if (!string.IsNullOrWhiteSpace(answer))
                return answer;

            var remainingTask = (completedTask == groqTask) ? deepSeekTask : groqTask;
            return await remainingTask;
        }
    }
}