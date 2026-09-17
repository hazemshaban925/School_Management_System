using Microsoft.AspNetCore.Mvc;
using SchoolMvc.ViewModels;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace SchoolMvc.Controllers
{
    public class AiToolsController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public AiToolsController(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult AnnouncementDrafter()
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                TempData["ErrorMessage"] = "Access denied. Only administrators can use the AI Assistant.";
                return RedirectToAction("Index", "Home");
            }

            var model = new AnnouncementDrafterViewModel();
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> AnnouncementDrafter(AnnouncementDrafterViewModel model)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                TempData["ErrorMessage"] = "Access denied.";
                return RedirectToAction("Index", "Home");
            }

            if (string.IsNullOrWhiteSpace(model.KeyPoints))
            {
                ModelState.AddModelError("KeyPoints", "Please enter key points.");
                return View(model);
            }

            string prompt = $"Rewrite these key points into a clear, professional school announcement in {model.Language}. Make it sound official and ready for parents/students:\n{model.KeyPoints}";

            try
            {
                model.GeneratedAnnouncement = await CallGroqApiAsync(prompt);
                model.IsSuccess = true;
                TempData["SuccessMessage"] = "Announcement generated successfully via AI!";
            }
            catch (Exception)
            {
                model.GeneratedAnnouncement = "Error generating announcement. Please check your API configuration.";
                model.IsSuccess = false;
            }

            return View(model);
        }

        private async Task<string> CallGroqApiAsync(string prompt)
        {
            var apiKey = _configuration["GroqSettings:ApiKey"];
            if (string.IsNullOrEmpty(apiKey)) return "Groq API key is not configured in appsettings.json.";

            var client = _httpClientFactory.CreateClient();

            var requestBody = new
            {
                model = "openai/gpt-oss-120b", // Updated active model name
                messages = new[]
                {
                    new
                    {
                        role = "user",
                        content = prompt
                    }
                }
            };

            string url = "https://api.groq.com/openai/v1/chat/completions";

            var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            request.Content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

            var response = await client.SendAsync(request);
            var jsonString = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return $"API Error ({(int)response.StatusCode}): {jsonString}";
            }

            using var doc = JsonDocument.Parse(jsonString);
            var root = doc.RootElement;

            try
            {
                var text = root.GetProperty("choices")[0]
                               .GetProperty("message")
                               .GetProperty("content")
                               .GetString();
                return text ?? string.Empty;
            }
            catch
            {
                return "Failed to parse response from AI.";
            }
        }
    }
}