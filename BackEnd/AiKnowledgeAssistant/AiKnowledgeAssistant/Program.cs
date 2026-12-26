using AiKnowledgeAssistant.DbContext;
using AiKnowledgeAssistant.Models;
using AiKnowledgeAssistant.Services.AuthService;
using AiKnowledgeAssistant.Services.ChunkingService;
using AiKnowledgeAssistant.Services.DocumentProcessingService;
using AiKnowledgeAssistant.Services.DocumentService;
using AiKnowledgeAssistant.Services.EmailService;
using AiKnowledgeAssistant.Services.EmbeddingService;
using AiKnowledgeAssistant.Services.LLMService;
using AiKnowledgeAssistant.Services.PdfTextExtractor;
using AiKnowledgeAssistant.Services.VectorSearchService;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RagKit;
using RagKit.Onnx;
using Serilog;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

// ============================================================
// SERILOG – configure early so startup errors are captured too
// ============================================================
Log.Logger = new LoggerConfiguration()
	.MinimumLevel.Information()
	.WriteTo.Console(outputTemplate:
		"[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}")
	.WriteTo.File("logs/app-.log",
		rollingInterval: RollingInterval.Day,
		retainedFileCountLimit: 14,
		outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}")
	.CreateBootstrapLogger();

try
{
	var builder = WebApplication.CreateBuilder(args);

	// Use Serilog for the entire application lifetime
	builder.Host.UseSerilog((ctx, services, cfg) =>
	{
		cfg.ReadFrom.Configuration(ctx.Configuration)
		   .ReadFrom.Services(services)
		   .WriteTo.Console(outputTemplate:
			   "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}")
		   .WriteTo.File("logs/app-.log",
			   rollingInterval: RollingInterval.Day,
			   retainedFileCountLimit: 14);
	});

	// ============================================================
	// MVC / JSON
	// ============================================================
	builder.Services.AddControllers()
		.AddJsonOptions(options =>
		{
			options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
			options.JsonSerializerOptions.Converters.Add(new NullableUtcDateTimeJsonConverter());
		});

	builder.Services.AddEndpointsApiExplorer();
	builder.Services.AddSwaggerGen(c =>
	{
		c.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo { Title = "AI Knowledge Assistant API", Version = "v1" });
		c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.OpenApiSecurityScheme
		{
			In = Microsoft.OpenApi.ParameterLocation.Header,
			Description = "Enter: Bearer {token}",
			Name = "Authorization",
			Type = Microsoft.OpenApi.SecuritySchemeType.ApiKey,
			BearerFormat = "JWT",
			Scheme = "Bearer"
		});
		c.AddSecurityRequirement(_ => new Microsoft.OpenApi.OpenApiSecurityRequirement
		{
			{
				new Microsoft.OpenApi.OpenApiSecuritySchemeReference("Bearer"),
				new List<string>()
			}
		});
	});

	// ============================================================
	// DATABASE – SQL Server (connection string from env or config)
	// ============================================================
	builder.Services.AddDbContext<AppDbContext>(options =>
	{
		var connectionString =
			builder.Configuration.GetConnectionString("DefaultConnection")
			?? throw new InvalidOperationException(
				"No 'DefaultConnection' connection string found. " +
				"Set it via appsettings.json or the CONNECTIONSTRINGS__DEFAULTCONNECTION environment variable.");

		options.UseSqlServer(connectionString);
	});

	// ============================================================
	// PASSWORD HASHER (replaces full ASP.NET Core Identity)
	// ============================================================
	builder.Services.AddSingleton<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();

	// ============================================================
	// JWT BEARER AUTHENTICATION
	// ============================================================
	var jwtKey = builder.Configuration["Jwt:Key"];
	if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32 || jwtKey.Contains("CHANGE_ME") || jwtKey.Contains("DevOnly_ChangeThis"))
	{
		if (builder.Environment.IsDevelopment())
		{
			// Safe development fallback if user secrets wasn't initialized
			jwtKey = "DevEnvironment_Fallback_Secure_Key_Minimum_32_Characters_Long!";
		}
		else
		{
			throw new InvalidOperationException(
				"Jwt:Key is not configured or uses an insecure placeholder. " +
				"Configure a secret of at least 32 characters via environment variable JWT__KEY.");
		}
	}

	builder.Services
		.AddAuthentication(options =>
		{
			options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
			options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
		})
		.AddJwtBearer(options =>
		{
			options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
			options.SaveToken = true;
			options.TokenValidationParameters = new TokenValidationParameters
			{
				ValidateIssuerSigningKey = true,
				IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
				ValidateIssuer = true,
				ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "AiKnowledgeAssistant",
				ValidateAudience = true,
				ValidAudience = builder.Configuration["Jwt:Audience"] ?? "AiKnowledgeAssistant",
				ValidateLifetime = true,
				ClockSkew = TimeSpan.FromSeconds(30),
			};

			options.Events = new JwtBearerEvents
			{
				OnTokenValidated = async context =>
				{
					var userId = context.Principal?
						.FindFirst(ClaimTypes.NameIdentifier)?.Value;

					var stamp = context.Principal?
						.FindFirst(AuthService.SecurityStampClaim)?.Value;

					if (string.IsNullOrEmpty(userId) || stamp is null)
					{
						context.Fail(
							"Session is no longer valid. Please sign in again.");

						return;
					}

					var db = context.HttpContext.RequestServices
						.GetRequiredService<AppDbContext>();

					var user = await db.Users
						.AsNoTracking()
						.Where(u => u.Id == userId)
						.Select(u => new { u.SecurityStamp })
						.SingleOrDefaultAsync(
							context.HttpContext.RequestAborted);

					if (user is null ||
						!string.Equals(
							user.SecurityStamp ?? string.Empty,
							stamp,
							StringComparison.Ordinal))
					{
						context.Fail(
							"Session is no longer valid. Please sign in again.");
					}
				}
			};
		});

	builder.Services.AddAuthorization();

	// ============================================================
	// CORS – allow frontend origin(s)
	// ============================================================
	var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
		?? new[] { "http://localhost:5173", "https://localhost:5173" };

	builder.Services.AddCors(options =>
	{
		options.AddPolicy("FrontendPolicy", policy =>
			policy.WithOrigins(allowedOrigins)
				  .WithHeaders("Content-Type", "Authorization", "Accept", "X-Requested-With")
				  .WithMethods("GET", "POST", "PUT", "DELETE", "OPTIONS"));
	});

	builder.Services.Configure<ForwardedHeadersOptions>(options =>
	{
		options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
		// Clear default network/proxy restrictions so reverse proxies (Nginx, Docker, Azure) are respected
		options.KnownIPNetworks.Clear();
		options.KnownProxies.Clear();
	});

	// ============================================================
	// RATE LIMITING – protect sensitive and expensive endpoints
	// ============================================================
	builder.Services.AddRateLimiter(options =>
	{
		// Global sliding window: bypass health checks; 300 requests/min for SPA navigation
		options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
		{
			// Bypass health checks completely so frontend liveness checks never get throttled
			if (ctx.Request.Path.StartsWithSegments("/api/health"))
			{
				return RateLimitPartition.GetNoLimiter("health");
			}

			string clientIp = ctx.Request.Headers["X-Forwarded-For"].FirstOrDefault()?.Split(',')[0].Trim()
				?? ctx.Connection.RemoteIpAddress?.ToString()
				?? "unknown_client";

			var partitionKey = ctx.User.Identity?.IsAuthenticated == true
				? (ctx.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "auth_user")
				: clientIp;

			return RateLimitPartition.GetSlidingWindowLimiter(
				partitionKey,
				_ => new SlidingWindowRateLimiterOptions
				{
					PermitLimit = 300,
					Window = TimeSpan.FromMinutes(1),
					SegmentsPerWindow = 6,
				});
		});

		// Per-policy: strict limit for the expensive /api/chat endpoint
		options.AddSlidingWindowLimiter("chat", opt =>
		{
			opt.PermitLimit = 10;
			opt.Window = TimeSpan.FromMinutes(1);
			opt.SegmentsPerWindow = 6;
		});

		// Per-policy: brute-force mitigation for /api/auth endpoints (10 attempts per minute per IP)
		options.AddSlidingWindowLimiter("auth", opt =>
		{
			opt.PermitLimit = 10;
			opt.Window = TimeSpan.FromMinutes(1);
			opt.SegmentsPerWindow = 6;
		});

		options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
		options.OnRejected = async (ctx, _) =>
		{
			ctx.HttpContext.Response.ContentType = "application/json";
			await ctx.HttpContext.Response.WriteAsJsonAsync(
				new { message = "Too many requests. Please slow down and try again shortly." });
		};
	});

	// ============================================================
	// APPLICATION SERVICES
	// ============================================================
	builder.Services.AddScoped<IDocumentService, DocumentService>();
	builder.Services.AddScoped<IPdfTextExtractor, PdfPigTextExtractor>();

	builder.Services.AddSingleton(new ChunkingOptions
	{
		MaxTokens = 700,
		OverlapTokens = 100,
		MinimumTokens = 50
	});

	builder.Services.AddScoped<IChunkingService, ChunkingService>();
	builder.Services.AddScoped<IVectorSearchService, VectorSearchService>();
	builder.Services.AddScoped<IDocumentProcessingService, DocumentProcessingService>();
	builder.Services.AddSingleton<IDocumentProcessingQueue, DocumentProcessingQueue>();
	builder.Services.AddHostedService<DocumentProcessingBackgroundService>();
	builder.Services.AddHttpClient<OllamaLLMService>();
	builder.Services.AddSingleton<ILLMService, OllamaLLMService>();

	builder.Services.AddScoped<IAuthService, AuthService>();
	builder.Services.AddScoped<IEmailService, GmailEmailService>();

	builder.Services.AddSingleton<PasswordResetQueue>();

	builder.Services.AddHostedService<PasswordResetQueue>(
		sp => sp.GetRequiredService<PasswordResetQueue>());

	// ============================================================
	// BGE-M3 EMBEDDING
	// ============================================================
	OnnxEmbedding.Enable();
	var bgeM3Config = await OnnxEmbedding.UseBgeM3DefaultModelAsync();

	if (bgeM3Config.Instance is not IEmbedder bgeM3Embedder)
		throw new InvalidOperationException("BGE-M3 embedder could not be created.");

	await bgeM3Embedder.InitializeAsync();
	builder.Services.AddSingleton(bgeM3Embedder);
	builder.Services.AddSingleton<IEmbeddingService, BgeM3EmbeddingService>();

	// ============================================================
	// BUILD APP
	// ============================================================
	var app = builder.Build();

	// Apply pending EF Core + Identity migrations on startup if enabled (default true in development, configurable for CI/CD / prod pipelines)
	var autoMigrate = builder.Configuration.GetValue<bool?>("Database:AutoMigrate") ?? builder.Environment.IsDevelopment();
	if (autoMigrate)
	{
		using var scope = app.Services.CreateScope();
		var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
		db.Database.Migrate();
	}

	// ============================================================
	// MIDDLEWARE PIPELINE (order matters!)
	// ============================================================
	app.UseSerilogRequestLogging(opts =>
	{
		opts.MessageTemplate =
			"HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0}ms";
	});

	// Global exception handler – must be first in pipeline so it catches any unhandled error
	app.UseExceptionHandler(errorApp =>
	{
		errorApp.Run(async context =>
		{
			context.Response.StatusCode = StatusCodes.Status500InternalServerError;
			context.Response.ContentType = "application/json";
			await context.Response.WriteAsJsonAsync(new
			{
				message = "An unexpected server error occurred."
			});
		});
	});

	// Process forwarded headers from reverse proxies (X-Forwarded-For, X-Forwarded-Proto)
	app.UseForwardedHeaders();

	var swaggerEnabled = builder.Configuration.GetValue<bool?>("Swagger:Enabled") ?? app.Environment.IsDevelopment();
	if (swaggerEnabled)
	{
		app.UseSwagger();
		app.UseSwaggerUI();
	}
	if (!app.Environment.IsDevelopment())
	{
		app.UseHsts();
	}

	// Security Headers Middleware
	app.Use(async (context, next) =>
	{
		context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
		context.Response.Headers.Append("X-Frame-Options", "DENY");
		context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
		context.Response.Headers.Append("X-XSS-Protection", "0");
		context.Response.Headers.Append("Content-Security-Policy", "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; connect-src 'self' http://localhost:* https://localhost:*; frame-ancestors 'none';");
		context.Response.Headers.Append("Permissions-Policy", "camera=(), microphone=(), geolocation=()");
		await next();
	});

	app.UseHttpsRedirection();
	app.UseCors("FrontendPolicy");
	app.UseRateLimiter();
	app.UseAuthentication();
	app.UseAuthorization();

	// Minimal health-check endpoint – used by frontend polling, no DB query needed
	app.MapGet("/api/health", () => Results.Ok(new
	{
		status = "healthy",
		timestamp = DateTime.UtcNow
	})).AllowAnonymous();

	// Apply rate-limiting policy to the expensive chat endpoint
	app.MapControllers();

	app.Run();
}
catch (Exception ex)
{
	Log.Fatal(ex, "Host terminated unexpectedly.");
}
finally
{
	Log.CloseAndFlush();
}

// ============================================================
// Custom UTC JSON converters (kept at file scope for minimal APIs)
// ============================================================
public sealed class UtcDateTimeJsonConverter : JsonConverter<DateTime>
{
	public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		return DateTime.SpecifyKind(reader.GetDateTime(), DateTimeKind.Utc);
	}

	public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
	{
		var utc = value.Kind == DateTimeKind.Utc
			? value
			: DateTime.SpecifyKind(value, DateTimeKind.Utc);
		writer.WriteStringValue(utc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"));
	}
}

public sealed class NullableUtcDateTimeJsonConverter : JsonConverter<DateTime?>
{
	public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return null;
		return DateTime.SpecifyKind(reader.GetDateTime(), DateTimeKind.Utc);
	}

	public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
	{
		if (!value.HasValue)
		{
			writer.WriteNullValue();
			return;
		}
		var utc = value.Value.Kind == DateTimeKind.Utc
			? value.Value
			: DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);
		writer.WriteStringValue(utc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"));
	}
}