using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace KabirAI.Services
{
    /// <summary>
    /// Client for Together AI's chat completions API, specifically for DeepSeek V4 Pro.
    /// Uses the Together AI endpoint and model "deepseek-ai/DeepSeek-V3".
    /// </summary>
    public class DeepSeekApiClient
    {
        private readonly HttpClient _httpClient;
        private const string BaseUrl = "https://api.together.xyz/v1/chat/completions";
        private const string DefaultModel = "deepseek-ai/DeepSeek-V3"; // DeepSeek V4 Pro equivalent on Together AI

        public DeepSeekApiClient(string apiKey)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new ArgumentException("Together AI API key is required.", nameof(apiKey));

            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(15)
            };
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
            _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
        }

        /// <summary>
        /// Sends a question to DeepSeek (via Together AI) and returns the answer.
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
                temperature = 0.2,
                max_tokens = 1024,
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

                var choices = doc.RootElement.GetProperty("choices");
                if (choices.GetArrayLength() == 0)
                    return "No answer from DeepSeek.";

                var answer = choices[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString();

                return answer?.Trim() ?? "No answer from DeepSeek.";
            }
            catch (HttpRequestException ex)
            {
                System.Diagnostics.Debug.WriteLine($"DeepSeek API network error: {ex.Message}");
                return string.Empty;
            }
            catch (TaskCanceledException)
            {
                System.Diagnostics.Debug.WriteLine("DeepSeek API request timed out.");
                return string.Empty;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"DeepSeek API error: {ex.Message}");
                return string.Empty;
            }
        }
    }
}