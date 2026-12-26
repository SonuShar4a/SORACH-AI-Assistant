using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AiKnowledgeAssistant.Models;

namespace AiKnowledgeAssistant.Services.LLMService
{
	/// <summary>
	/// Ollama HTTP REST client implementation of ILLMService.
	/// Communicates with a local or remote Ollama daemon (e.g. http://localhost:11434).
	/// Eliminates in-process native ONNX model locks, thread starvation, and OOM risks.
	/// </summary>
	public sealed class OllamaLLMService : ILLMService, IDisposable
	{
		private static readonly JsonSerializerOptions _jsonOptions = new()
		{
			PropertyNameCaseInsensitive = true
		};
		private readonly HttpClient _httpClient;
		private readonly string _modelName;
		private readonly double _temperature;
		private readonly object _keepAlive;
		private readonly ILogger<OllamaLLMService> _logger;

		// Concurrency & usage metrics
		private long _totalRequestsAdmitted;
		private long _totalRequestsCompleted;
		private long _totalFailures;
		private long _totalInferenceTicks;
		private int _currentActiveRequests;

		public OllamaLLMService(
			HttpClient httpClient,
			IConfiguration configuration,
			ILogger<OllamaLLMService> logger)
		{
			_httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
			_logger = logger ?? throw new ArgumentNullException(nameof(logger));

			var baseUrl = configuration["Ollama:BaseUrl"] ?? "http://localhost:11434";
			if (!baseUrl.EndsWith('/'))
			{
				baseUrl += "/";
			}
			_httpClient.BaseAddress = new Uri(baseUrl);
			_httpClient.Timeout = TimeSpan.FromSeconds(
				int.TryParse(configuration["Ollama:TimeoutSeconds"], out var t) ? t : 120);

			_modelName = configuration["Ollama:Model"] ?? "qwen2.5:3b";
			_temperature = double.TryParse(configuration["Ollama:Temperature"], out var temp) ? temp : 0.0;
			var keepAliveRaw = configuration["Ollama:KeepAlive"]
				?? Environment.GetEnvironmentVariable("OLLAMA_KEEP_ALIVE");
			_keepAlive = int.TryParse(keepAliveRaw, out var keepAliveInt)
				? keepAliveInt
				: (object?)keepAliveRaw ?? -1;
		}

		private static readonly System.Text.RegularExpressions.Regex AmbiguousReferenceRegex =
			new(@"\b(it|its|that|this|they|them|their|these|those|he|she|him|her|his|former|latter|above|same)\b",
				System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

		private static bool NeedsRewriting(string question)
		{
			var words = question.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
			return words.Length < 6 || AmbiguousReferenceRegex.IsMatch(question);
		}

		public async Task<string> RewriteQuestionAsync(
			string question,
			string conversationHistory,
			CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(conversationHistory) || !NeedsRewriting(question))
			{
				return question;
			}

			var systemPrompt =
				"You are a search query reformulation assistant. Given the conversation history and a user's follow-up question, " +
				"rewrite the question into a standalone, concise search query that captures all necessary context. " +
				"Return ONLY the rewritten query text. Do not provide greetings, explanations, or quotes.";

			var userPrompt = $"Conversation History:\n{conversationHistory}\n\nFollow-up question:\n{question}";

			try
			{
				var rewritten = await GenerateDirectAsync(systemPrompt, userPrompt, maxTokens: 48, cancellationToken: cancellationToken);
				return string.IsNullOrWhiteSpace(rewritten) ? question : rewritten.Trim();
			}
			catch (Exception ex)
			{
				_logger.LogWarning(ex, "Failed to rewrite question via Ollama. Falling back to original question.");
				return question;
			}
		}

		public async Task<string> GenerateAnswerAsync(
			string question,
			IReadOnlyList<string> contextChunks,
			CancellationToken cancellationToken = default)
		{
			var systemPrompt =
				"You are an AI Knowledge Assistant.\n" +
				"Answer using only the provided document context. Read the relevant sections carefully and provide a clear, direct, and helpful answer.\n" +
				"CRITICAL: NEVER use outside, prior, or general knowledge. If the provided context does not contain the answer to the question, reply ONLY with: \"The document does not specify.\"\n" +
				"Do not invent facts, dates, numbers, section references, or page numbers.\n" +
				"If the context discusses related procedures, roles, teams, or policies but does not mention the exact requested detail (such as a specific person's name), clearly summarize what the document DOES state (e.g., the responsible role, department, schedule, or procedure) and clarify that an individual person's name is not specified.\n" +
				"Only state \"The document does not specify\" if the context is entirely unrelated to the question.\n" +
				"Verify your answer against the source context before responding, and include the correct page or section when available in the context tags.\n" +
				"When comparing items, schedules, or reviews, extract all distinct entries across sections, distinguish non-interchangeable reviews or audits, and format in markdown as requested.\n" +
				"Avoid repeating repetitive lists or looping numbers. Follow the question's instructions.";

			var contextText = string.Join("\n\n---\n\n", contextChunks);
			var userPrompt = $"Context Information:\n{contextText}\n\nQuestion:\n{question}\n\nAnswer:";

			return await GenerateDirectAsync(systemPrompt, userPrompt, maxTokens: 768, cancellationToken: cancellationToken);
		}

		public async IAsyncEnumerable<string> GenerateAnswerStreamAsync(
			string question,
			IReadOnlyList<string> contextChunks,
			[EnumeratorCancellation] CancellationToken cancellationToken = default)
		{
			var systemPrompt =
				"You are an AI Knowledge Assistant.\n" +
				"Answer using only the provided document context. Read the relevant sections carefully and provide a clear, direct, and helpful answer.\n" +
				"CRITICAL: NEVER use outside, prior, or general knowledge. If the provided context does not contain the answer to the question, reply ONLY with: \"The document does not specify.\"\n" +
				"Do not invent facts, dates, numbers, section references, or page numbers.\n" +
				"If the context discusses related procedures, roles, teams, or policies but does not mention the exact requested detail (such as a specific person's name), clearly summarize what the document DOES state (e.g., the responsible role, department, schedule, or procedure) and clarify that an individual person's name is not specified.\n" +
				"Only state \"The document does not specify\" if the context is entirely unrelated to the question.\n" +
				"Verify your answer against the source context before responding, and include the correct page or section when available in the context tags.\n" +
				"When comparing items, schedules, or reviews, extract all distinct entries across sections, distinguish non-interchangeable reviews or audits, and format in markdown as requested.\n" +
				"Avoid repeating repetitive lists or looping numbers. Follow the question's instructions.";

			var contextText = string.Join("\n\n---\n\n", contextChunks);
			var userPrompt = $"Context Information:\n{contextText}\n\nQuestion:\n{question}\n\nAnswer:";

			await foreach (var token in GenerateDirectStreamAsync(systemPrompt, userPrompt, maxTokens: 768, cancellationToken: cancellationToken))
			{
				yield return token;
			}
		}

		public async Task<string> GenerateDirectAsync(
			string systemPrompt,
			string userPrompt,
			int? maxTokens = null,
			CancellationToken cancellationToken = default)
		{
			var sb = new StringBuilder();
			await foreach (var token in GenerateDirectStreamAsync(systemPrompt, userPrompt, maxTokens, cancellationToken))
			{
				sb.Append(token);
			}
			return sb.ToString();
		}

		public async IAsyncEnumerable<string> GenerateDirectStreamAsync(
			string systemPrompt,
			string userPrompt,
			int? maxTokens = null,
			[EnumeratorCancellation] CancellationToken cancellationToken = default)
		{
			Interlocked.Increment(ref _totalRequestsAdmitted);
			Interlocked.Increment(ref _currentActiveRequests);
			var sw = Stopwatch.StartNew();

			HttpResponseMessage? response = null;
			Stream? stream = null;
			StreamReader? reader = null;

			try
			{
				var requestPayload = new OllamaChatRequest
				{
					Model = _modelName,
					Stream = true,
					KeepAlive = _keepAlive,
					Messages = new List<OllamaChatMessage>
					{
						new() { Role = "system", Content = systemPrompt },
						new() { Role = "user", Content = userPrompt }
					},
					Options = new OllamaOptions
					{
						Temperature = _temperature,
						NumPredict = maxTokens ?? 512
					}
				};

				var request = new HttpRequestMessage(HttpMethod.Post, "api/chat")
				{
					Content = JsonContent.Create(requestPayload)
				};

				response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
				response.EnsureSuccessStatusCode();

				stream = await response.Content.ReadAsStreamAsync(cancellationToken);
				reader = new StreamReader(stream);

				while (await reader.ReadLineAsync(cancellationToken) is { } line)
				{
					if (string.IsNullOrWhiteSpace(line)) continue;

					OllamaStreamChatChunk? chunk = null;
					try
					{
						chunk = JsonSerializer.Deserialize<OllamaStreamChatChunk>(line, _jsonOptions);
					}
					catch
					{
						// Ignore unparsable chunks
					}

					if (chunk?.Message?.Content != null && chunk.Message.Content.Length > 0)
					{
						yield return chunk.Message.Content;
					}

					if (chunk?.Done == true)
					{
						break;
					}
				}

				Interlocked.Increment(ref _totalRequestsCompleted);
			}
			finally
			{
				sw.Stop();
				Interlocked.Add(ref _totalInferenceTicks, sw.ElapsedTicks);
				Interlocked.Decrement(ref _currentActiveRequests);

				reader?.Dispose();
				stream?.Dispose();
				response?.Dispose();
			}
		}

		public LLMConcurrencyMetrics GetConcurrencyMetrics()
		{
			var completed = Interlocked.Read(ref _totalRequestsCompleted);
			var totalTicks = Interlocked.Read(ref _totalInferenceTicks);
			var avgMs = completed > 0 ? (totalTicks / (double)Stopwatch.Frequency) * 1000.0 / completed : 0.0;

			return new LLMConcurrencyMetrics
			{
				CurrentQueueDepth = _currentActiveRequests,
				IsInferenceActive = _currentActiveRequests > 0,
				TotalRequestsAdmitted = Interlocked.Read(ref _totalRequestsAdmitted),
				TotalRequestsCompleted = completed,
				TotalRequestsRejectedQueueFull = 0,
				TotalRequestsRejectedQueueTimeout = 0,
				TotalRequestsCancelled = 0,
				TotalFailures = Interlocked.Read(ref _totalFailures),
				AverageQueueWaitMs = 0.0,
				AverageInferenceMs = avgMs
			};
		}

		public void Dispose()
		{
			// HttpClient managed by IHttpClientFactory or caller
		}
	}
}
