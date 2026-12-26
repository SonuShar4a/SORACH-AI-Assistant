namespace AiKnowledgeAssistant.Services.VectorSearchService
{
	/// <summary>
	/// Constructs conversation-aware retrieval inputs by contextual concatenation of bounded
	/// recent user questions, without using an LLM to rewrite questions or hardcoded keyword rules.
	/// </summary>
	public static class RetrievalContextBuilder
	{
		/// <summary>
		/// Maximum number of previous user questions included for context.
		/// We choose 2 as a bounded threshold: it provides sufficient thematic context for follow-up
		/// questions (e.g., policy topic) while preventing older conversation shifts from diluting
		/// the 1024-dimensional BGE-M3 embedding or dominating keyword matching.
		/// </summary>
		public const int MaxPriorQuestions = 2;

		/// <summary>
		/// Combines the current user question with recent previous user questions from the same conversation.
		/// </summary>
		/// <param name="currentQuestion">The current question submitted by the user.</param>
		/// <param name="previousUserQuestions">Recent previous user questions in chronological order.</param>
		/// <returns>A contextual retrieval string to be embedded and searched.</returns>
		public static string BuildRetrievalInput(string currentQuestion, IReadOnlyList<string>? previousUserQuestions)
		{
			var normalizedQuestion = currentQuestion?.Trim() ?? string.Empty;

			if (previousUserQuestions == null || previousUserQuestions.Count == 0)
			{
				return normalizedQuestion;
			}

			// Filter out empty entries and ensure the current question is not duplicated.
			var validPrior = previousUserQuestions
				.Where(q => !string.IsNullOrWhiteSpace(q))
				.Select(q => q.Trim())
				.Where(q => !string.Equals(q, normalizedQuestion, StringComparison.OrdinalIgnoreCase))
				.TakeLast(MaxPriorQuestions)
				.ToList();

			if (validPrior.Count == 0)
			{
				return normalizedQuestion;
			}

			var priorContext = string.Join(Environment.NewLine, validPrior);
			return $"{priorContext}{Environment.NewLine}{Environment.NewLine}Current question: {normalizedQuestion}";
		}
	}
}
