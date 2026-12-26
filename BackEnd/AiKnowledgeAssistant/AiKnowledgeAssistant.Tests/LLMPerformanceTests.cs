using AiKnowledgeAssistant.Services.LLMService;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace AiKnowledgeAssistant.Tests
{
	public class LLMPerformanceTests
	{
		private static IConfiguration CreateConfiguration(string model = "qwen2.5:3b")
		{
			var inMemorySettings = new Dictionary<string, string?>
			{
				{ "Ollama:BaseUrl", "http://localhost:11434" },
				{ "Ollama:Model", model },
				{ "Ollama:Temperature", "0.0" },
				{ "Ollama:TimeoutSeconds", "30" }
			};

			return new ConfigurationBuilder()
				.AddInMemoryCollection(inMemorySettings)
				.Build();
		}

		[Fact]
		public async Task OllamaLLMService_GenerateAnswerAsync_BuildsValidRequest()
		{
			var handler = new MockHttpMessageHandler(async (request) =>
			{
				Assert.Equal(HttpMethod.Post, request.Method);
				Assert.Equal("/api/chat", request.RequestUri?.AbsolutePath);

				var body = await request.Content!.ReadFromJsonAsync<JsonElement>();
				Assert.Equal("qwen2.5:3b", body.GetProperty("model").GetString());

				var responseObj = new
				{
					model = "qwen2.5:3b",
					message = new
					{
						role = "assistant",
						content = "Eligible employees receive ₹40,000 for ergonomic equipment within 30 days."
					},
					done = true
				};

				return new HttpResponseMessage(HttpStatusCode.OK)
				{
					Content = JsonContent.Create(responseObj)
				};
			});

			using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:11434") };
			var config = CreateConfiguration();
			using var service = new OllamaLLMService(httpClient, config, NullLogger<OllamaLLMService>.Instance);

			var context = new[] { "Stipend of ₹40,000 within 30 days." };
			var answer = await service.GenerateAnswerAsync("What is the allowance?", context);

			Assert.Contains("₹40,000", answer);
			var metrics = service.GetConcurrencyMetrics();
			Assert.Equal(1, metrics.TotalRequestsCompleted);
			Assert.Equal(0, metrics.TotalFailures);
		}

		[Fact]
		public async Task OllamaLLMService_RewriteQuestionAsync_ReformulatesQuestion()
		{
			var handler = new MockHttpMessageHandler(async (request) =>
			{
				var responseObj = new
				{
					model = "qwen2.5:3b",
					message = new
					{
						role = "assistant",
						content = "What is the ergonomic allowance limit?"
					},
					done = true
				};

				return new HttpResponseMessage(HttpStatusCode.OK)
				{
					Content = JsonContent.Create(responseObj)
				};
			});

			using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:11434") };
			var config = CreateConfiguration();
			using var service = new OllamaLLMService(httpClient, config, NullLogger<OllamaLLMService>.Instance);

			var rewritten = await service.RewriteQuestionAsync("How much?", "User: What is ergonomic allowance?");
			Assert.Equal("What is the ergonomic allowance limit?", rewritten);
		}

		private sealed class MockHttpMessageHandler : HttpMessageHandler
		{
			private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> _handler;

			public MockHttpMessageHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> handler)
			{
				_handler = handler;
			}

			protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
			{
				return _handler(request);
			}
		}
	}
}
