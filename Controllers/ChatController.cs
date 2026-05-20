using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using StudentBudgetSystem.Services;

namespace StudentBudgetSystem.Controllers
{
    [Authorize]
    public class ChatController : Controller
    {
        private readonly IChatbotService _chatbot;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ILogger<ChatController> _logger;

        public ChatController(IChatbotService chatbot, UserManager<IdentityUser> userManager, ILogger<ChatController> logger)
        {
            _chatbot = chatbot;
            _userManager = userManager;
            _logger = logger;
        }

        public IActionResult Index()
        {
            ViewData["AssistantDisplayName"] = _chatbot.AssistantDisplayName;
            return View();
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Send([FromBody] ChatRequest request, CancellationToken cancellationToken)
        {
            var message = request?.Message?.Trim();
            if (string.IsNullOrWhiteSpace(message))
                return BadRequest(new { error = "Message is required." });

            var userId = _userManager.GetUserId(User);
            if (userId == null)
                return Unauthorized(new { error = "Please log in again." });

            try
            {
                var reply = await _chatbot.GetReplyAsync(userId, message, cancellationToken);
                return Json(new { reply });
            }
            catch (Exception ex)
            {
                _logger.LogWarning("ChatController.Send EXCEPTION type={Type} message={Message}", ex.GetType().Name, ex.Message);
                return Json(new { reply = $"Error: {ex.Message}" });
            }
        }
    }

    public class ChatRequest
    {
        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;
    }
}
