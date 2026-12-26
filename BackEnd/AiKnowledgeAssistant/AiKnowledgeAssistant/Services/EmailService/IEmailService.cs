namespace AiKnowledgeAssistant.Services.EmailService
{
	public interface IEmailService
	{
		Task SendPasswordResetAsync(
		   string email,
		   string token,
		   CancellationToken ct = default);
	}
}
