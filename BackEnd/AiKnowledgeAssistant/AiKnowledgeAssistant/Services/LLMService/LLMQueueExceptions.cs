namespace AiKnowledgeAssistant.Services.LLMService
{
	/// <summary>
	/// Thrown when the LLM service inference queue has reached maximum capacity.
	/// Translates to HTTP 429 Too Many Requests or HTTP 503 Service Unavailable.
	/// </summary>
	public class LLMQueueFullException : Exception
	{
		public LLMQueueFullException(string message) : base(message) { }
	}

	/// <summary>
	/// Thrown when a request waits in the LLM queue longer than the permitted timeout.
	/// Translates to HTTP 504 Gateway Timeout or HTTP 408 Request Timeout.
	/// </summary>
	public class LLMQueueTimeoutException : Exception
	{
		public LLMQueueTimeoutException(string message) : base(message) { }
	}

	/// <summary>
	/// Thrown when an inference request is rejected during application shutdown.
	/// </summary>
	public class LLMServiceUnavailableException : Exception
	{
		public LLMServiceUnavailableException(string message) : base(message) { }
	}
}
