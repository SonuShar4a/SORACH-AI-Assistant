namespace AiKnowledgeAssistant.Services.LLMService
{
	/// <summary>
	/// Snapshot of concurrency and inference performance counters.
	/// </summary>
	public sealed class LLMConcurrencyMetrics
	{
		public int CurrentQueueDepth { get; init; }
		public bool IsInferenceActive { get; init; }
		public long TotalRequestsAdmitted { get; init; }
		public long TotalRequestsCompleted { get; init; }
		public long TotalRequestsRejectedQueueFull { get; init; }
		public long TotalRequestsRejectedQueueTimeout { get; init; }
		public long TotalRequestsCancelled { get; init; }
		public long TotalFailures { get; init; }
		public double AverageQueueWaitMs { get; init; }
		public double AverageInferenceMs { get; init; }
	}
}
