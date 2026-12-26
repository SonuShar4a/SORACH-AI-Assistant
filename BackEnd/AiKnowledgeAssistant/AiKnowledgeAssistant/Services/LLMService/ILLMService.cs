namespace AiKnowledgeAssistant.Services.LLMService
{
	public interface ILLMService
	{
		Task<string> RewriteQuestionAsync(
			string question,
			string conversationHistory,
			CancellationToken cancellationToken = default);

		Task<string> GenerateAnswerAsync(
			string question,
			IReadOnlyList<string> contextChunks,
			CancellationToken cancellationToken = default);

		IAsyncEnumerable<string> GenerateAnswerStreamAsync(
			string question,
			IReadOnlyList<string> contextChunks,
			CancellationToken cancellationToken = default);

		Task<string> GenerateDirectAsync(
			string systemPrompt,
			string userPrompt,
			int? maxTokens = null,
			CancellationToken cancellationToken = default);

		IAsyncEnumerable<string> GenerateDirectStreamAsync(
			string systemPrompt,
			string userPrompt,
			int? maxTokens = null,
			CancellationToken cancellationToken = default);

		LLMConcurrencyMetrics GetConcurrencyMetrics();
	}
}
