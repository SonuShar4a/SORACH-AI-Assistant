using AiKnowledgeAssistant.Models.Auth;
using AiKnowledgeAssistant.Services.AuthService;
using AiKnowledgeAssistant.Services.EmailService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using static AiKnowledgeAssistant.Models.Auth.AuthResponse;
namespace AiKnowledgeAssistant.Controllers
{
	[ApiController]
	[Route("api/auth")]
	[EnableRateLimiting("auth")]
	public sealed class AuthController : ControllerBase
	{
		private readonly IAuthService _authService;
		private readonly ILogger<AuthController> _logger;
		private readonly PasswordResetQueue _resetQueue;

		public AuthController(
			IAuthService authService,
			ILogger<AuthController> logger,
			PasswordResetQueue resetQueue)
		{
			_authService = authService;
			_logger = logger;
			_resetQueue = resetQueue;
		}

		/// <summary>
		/// Register a new user account.
		/// Returns a JWT token on success.
		/// </summary>
		[HttpPost("register")]
		public async Task<IActionResult> Register(
			[FromBody] RegisterRequest request,
			CancellationToken cancellationToken)
		{
			if (string.IsNullOrWhiteSpace(request.Username) || request.Username.Length < 3)
				return BadRequest(new { message = "Username must be at least 3 characters." });

			if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
				return BadRequest(new { message = "Password must be at least 8 characters." });

			if (string.IsNullOrWhiteSpace(request.Email))
				return BadRequest(new { message = "A valid email address is required." });

			try
			{
				var result = await _authService.RegisterAsync(request, cancellationToken);
				return Ok(result);
			}
			catch (InvalidOperationException ex)
			{
				return Conflict(new { message = ex.Message });
			}
		}

		/// <summary>
		/// Authenticate with username + password.
		/// Returns a JWT token on success.
		/// </summary>
		[HttpPost("login")]
		public async Task<IActionResult> Login(
			[FromBody] LoginRequest request,
			CancellationToken cancellationToken)
		{
			if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
				return BadRequest(new { message = "Username and password are required." });

			try
			{
				var result = await _authService.LoginAsync(request, cancellationToken);
				return Ok(result);
			}
			catch (UnauthorizedAccessException ex)
			{
				_logger.LogWarning("Login failed for {Username}", request.Username);
				return Unauthorized(new { message = ex.Message });
			}
		}
		[AllowAnonymous]
		[HttpPost("forgot-password")]
		public IActionResult ForgotPassword([FromBody] ForgotPasswordRequest request)
		{
			if (!_resetQueue.TryEnqueue(request.Email.Trim()))
			{
				return StatusCode(
					StatusCodes.Status503ServiceUnavailable,
					new
					{
						message =
							"Password reset is temporarily busy. " +
							"Please try again shortly."
					});
			}

			return Ok(new
			{
				message =
					"If an account exists for that email, " +
					"a password reset link will be sent."
			});
		}
		[AllowAnonymous]
		[HttpPost("reset-password")]
		public async Task<IActionResult> ResetPassword(
			[FromBody] ResetPasswordRequest request,
			CancellationToken cancellationToken)
		{
			var success =
				await _authService.ResetPasswordAsync(
					request,
					cancellationToken);

			if (!success)
			{
				return BadRequest(new
				{
					message =
						"Invalid or expired password reset token."
				});
			}

			return Ok(new
			{
				message =
					"Password reset successfully. " +
					"Please sign in with your new password."
			});
		}
	}
}
