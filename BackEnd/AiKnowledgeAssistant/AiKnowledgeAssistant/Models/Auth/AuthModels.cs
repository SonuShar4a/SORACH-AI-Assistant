
using System.ComponentModel.DataAnnotations;
namespace AiKnowledgeAssistant.Models.Auth
{
	/// <summary>Request body for POST /api/auth/register</summary>
	public sealed class RegisterRequest
	{
		public string Username { get; set; } = string.Empty;
		public string Email { get; set; } = string.Empty;
		public string Password { get; set; } = string.Empty;
		public string? DisplayName { get; set; }
	}

	/// <summary>Request body for POST /api/auth/login</summary>
	public sealed class LoginRequest
	{
		public string Username { get; set; } = string.Empty;
		public string Password { get; set; } = string.Empty;
	}

	/// <summary>Response body for both register and login.</summary>
	public sealed class AuthResponse
	{
		public string Token { get; set; } = string.Empty;
		public DateTime ExpiresAt { get; set; }
		public string Username { get; set; } = string.Empty;
		public string? DisplayName { get; set; }

		public AuthResponse() { }

		public AuthResponse(string token, DateTime expiresAt, string username, string? displayName)
		{
			Token = token;
			ExpiresAt = expiresAt;
			Username = username;
			DisplayName = displayName;
		}

		public sealed class ForgotPasswordRequest
		{
			[Required]
			[EmailAddress]
			[StringLength(254)]
			public string Email { get; set; } = string.Empty;
		}

		public sealed class ResetPasswordRequest
		{
			[Required]
			[EmailAddress]
			[StringLength(254)]
			public string Email { get; set; } = string.Empty;

			[Required]
			[RegularExpression(
				@"\A[0-9]{6}\z",
				ErrorMessage = "OTP must contain exactly 6 digits.")]
			public string Token { get; set; } = string.Empty;

			[Required]
			[StringLength(128, MinimumLength = 8)]
			public string NewPassword { get; set; } = string.Empty;
		}
	}
}
