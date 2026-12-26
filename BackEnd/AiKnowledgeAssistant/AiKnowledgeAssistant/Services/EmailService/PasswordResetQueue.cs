using AiKnowledgeAssistant.Services.AuthService;
using System.Threading.Channels;
using static AiKnowledgeAssistant.Models.Auth.AuthResponse;

namespace AiKnowledgeAssistant.Services.EmailService
{
	public sealed class PasswordResetQueue : BackgroundService
	{
		private readonly IServiceScopeFactory _scopeFactory;
		private readonly ILogger<PasswordResetQueue> _logger;

		private readonly Channel<string> _queue =
			Channel.CreateBounded<string>(
				new BoundedChannelOptions(100)
				{
					SingleReader = true,
					SingleWriter = false,
					FullMode = BoundedChannelFullMode.Wait
				});

		public PasswordResetQueue(
			IServiceScopeFactory scopeFactory,
			ILogger<PasswordResetQueue> logger)
		{
			_scopeFactory = scopeFactory;
			_logger = logger;
		}

		public bool TryEnqueue(string email)
		{
			return _queue.Writer.TryWrite(email);
		}

		protected override async Task ExecuteAsync(
			CancellationToken stoppingToken)
		{
			await foreach (
				var email in
				_queue.Reader.ReadAllAsync(stoppingToken))
			{
				try
				{
					await using var scope =
						_scopeFactory.CreateAsyncScope();

					var authService =
						scope.ServiceProvider
							.GetRequiredService<IAuthService>();

					await authService.ForgotPasswordAsync(
						new ForgotPasswordRequest
						{
							Email = email
						},
						stoppingToken);
				}
				catch (OperationCanceledException)
					when (stoppingToken.IsCancellationRequested)
				{
					break;
				}
				catch (Exception ex)
				{
					_logger.LogError(
						"Password reset job failed ({ErrorType}). " +
						"Check SMTP and database configuration.",
						ex.GetType().Name);
				}
			}
		}
	}
}