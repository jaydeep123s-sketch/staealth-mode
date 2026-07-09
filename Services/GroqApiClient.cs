using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace KabirAI.Services
{
    /// <summary>
    /// Client for Groq's chat completions API.
    /// Uses LLaMA 3.3 70B model by default for fast, accurate interview answers.
    /// </summary>
    public class GroqApiClient
    {
        private readonly HttpClient _httpClient;
        private const string BaseUrl = "https://api.groq.com/openai/v1/chat/completions";
        private const string DefaultModel = "llama-3.3-70b-versatile"; // Fast and powerful

        public GroqApiClient(string apiKey)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new ArgumentException("Groq API key is required.", nameof(apiKey));

            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(15)
            };
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
            _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
        }

        /// <summary>
        /// Sends a question to Groq and returns the answer.
        /// </summary>
        public async Task<string> GetAnswerAsync(string question)
        {
            if (string.IsNullOrWhiteSpace(question))
                return string.Empty;

            var requestBody = new
            {
                model = DefaultModel,
                messages = new[]
                {
                    new { role = "system", content = "You are Kabir AI, a professional interview assistant. Provide concise, accurate, and helpful answers. Keep responses brief and to the point. If the question is technical, include code snippets if helpful. Answer in the same language as the question." },
                    new { role = "user", content = question }
                },
                temperature = 0.2,   // Low temperature for factual, deterministic answers
                max_tokens = 1024,   // Enough for a paragraph or code snippet
                stream = false
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync(BaseUrl, content);
                response.EnsureSuccessStatusCode();

                var responseJson = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(responseJson);

                // Extract answer from response
                var choices = doc.RootElement.GetProperty("choices");
                if (choices.GetArrayLength() == 0)
                    return "No answer from Groq.";

                var answer = choices[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString();

                return answer?.Trim() ?? "No answer from Groq.";
            }
            catch (HttpRequestException ex)
            {
                System.Diagnostics.Debug.WriteLine($"Groq API network error: {ex.Message}");
                return string.Empty; // fail silently, orchestrator will fallback
            }
            catch (TaskCanceledException)
            {
                System.Diagnostics.Debug.WriteLine("Groq API request timed out.");
                return string.Empty;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Groq API error: {ex.Message}");
                return string.Empty;
            }
        }
    }
}