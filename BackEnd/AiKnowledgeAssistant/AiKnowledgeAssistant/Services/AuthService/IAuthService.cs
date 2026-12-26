using AiKnowledgeAssistant.Models.Auth;
using static AiKnowledgeAssistant.Models.Auth.AuthResponse;

namespace AiKnowledgeAssistant.Services.AuthService
{
	public interface IAuthService
	{
		Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
		Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);


		Task ForgotPasswordAsync(
			ForgotPasswordRequest request,
			CancellationToken ct = default);

		Task<bool> ResetPasswordAsync(
			ResetPasswordRequest request,
			CancellationToken ct = default);
	}
}
