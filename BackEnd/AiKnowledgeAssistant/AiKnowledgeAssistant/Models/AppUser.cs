using Microsoft.AspNetCore.Identity;

namespace AiKnowledgeAssistant.Models
{
	/// <summary>
	/// Application user entity backed by ASP.NET Core Identity.
	/// Extend with custom profile fields here as needed.
	/// </summary>
	public sealed class AppUser : IdentityUser
	{
		public string? DisplayName { get; set; }

		public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
		public string? PasswordResetTokenHash { get; set; }

		public DateTime? PasswordResetTokenExpiresAt { get; set; }
		public int PasswordResetAttempts { get; set; }
	}
}
