using AiKnowledgeAssistant.DbContext;
using AiKnowledgeAssistant.Models;
using AiKnowledgeAssistant.Models.Auth;
using AiKnowledgeAssistant.Services.EmailService;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using static AiKnowledgeAssistant.Models.Auth.AuthResponse;

namespace AiKnowledgeAssistant.Services.AuthService
{
	public sealed class AuthService : IAuthService
	{
		private readonly AppDbContext _db;
		private readonly IPasswordHasher<AppUser> _passwordHasher;
		private readonly IConfiguration _configuration;
		private readonly ILogger<AuthService> _logger;

		private readonly IEmailService _emailService;

		private static readonly TimeSpan ResetLifetime =
			TimeSpan.FromMinutes(2);

		private static readonly TimeSpan ResetCooldown =
			TimeSpan.FromMinutes(1);

		public const string SecurityStampClaim = "security_stamp";
		private const int MaxOtpAttempts = 5;

		public AuthService(
			AppDbContext db,
			IPasswordHasher<AppUser> passwordHasher,
			IConfiguration configuration,
			ILogger<AuthService> logger,
			IEmailService emailService)
		{
			_db = db;
			_passwordHasher = passwordHasher;
			_configuration = configuration;
			_logger = logger;
			_emailService = emailService;
		}

		public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
		{
			var normalizedUsername = request.Username.Trim().ToUpperInvariant();
			var normalizedEmail = request.Email.Trim().ToUpperInvariant();

			var existing = await _db.Users.AnyAsync(
				u => u.NormalizedUserName == normalizedUsername || u.NormalizedEmail == normalizedEmail,
				ct);
			if (existing)
				throw new InvalidOperationException("Username or email is already taken.");

			var user = new AppUser
			{
				Id = Guid.NewGuid().ToString(),
				UserName = request.Username.Trim(),
				NormalizedUserName = normalizedUsername,
				Email = request.Email.Trim(),
				NormalizedEmail = normalizedEmail,
				DisplayName = request.DisplayName,
				SecurityStamp = Guid.NewGuid().ToString(),
				ConcurrencyStamp = Guid.NewGuid().ToString(),
				CreatedAt = DateTime.UtcNow,
			};
			user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

			_db.Users.Add(user);
			await _db.SaveChangesAsync(ct);

			_logger.LogInformation("New user registered: {Username}", request.Username);
			return BuildToken(user);
		}

		public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
		{
			var normalizedUsername = request.Username.Trim().ToUpperInvariant();
			var user = await _db.Users.FirstOrDefaultAsync(u => u.NormalizedUserName == normalizedUsername, ct);
			if (user is null || string.IsNullOrEmpty(user.PasswordHash) ||
				_passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
			{
				_logger.LogWarning("Failed login attempt for username: {Username}", request.Username);
				throw new UnauthorizedAccessException("Invalid username or password.");
			}

			_logger.LogInformation("User logged in: {Username}", request.Username);
			return BuildToken(user);
		}

		public async Task ForgotPasswordAsync(
		ForgotPasswordRequest request,
		CancellationToken ct = default)
		{
			var user = await FindUniqueUserByEmailAsync(
				request.Email,
				ct);

			if (user is null ||
				string.IsNullOrWhiteSpace(user.Email))
			{
				return;
			}

			var now = DateTime.UtcNow;

			// Prevent repeated OTP requests within one minute.
			if (user.PasswordResetTokenExpiresAt is DateTime expiry &&
				expiry > now.Add(ResetLifetime - ResetCooldown))
			{
				return;
			}

			// Generate a secure six-digit OTP.
			var otp = RandomNumberGenerator
				.GetInt32(0, 1_000_000)
				.ToString("D6");

			// Store only the OTP hash.
			user.PasswordResetTokenHash =
				HashResetToken(user, otp);

			user.PasswordResetTokenExpiresAt =
				now.Add(ResetLifetime);

			user.PasswordResetAttempts = 0;

			user.ConcurrencyStamp =
				Guid.NewGuid().ToString();

			try
			{
				await _db.SaveChangesAsync(ct);
			}
			catch (DbUpdateConcurrencyException)
			{
				return;
			}

			// Send the original six-digit OTP to Gmail.
			await _emailService.SendPasswordResetAsync(
				user.Email,
				otp,
				ct);
		}
		public async Task<bool> ResetPasswordAsync(
			ResetPasswordRequest request,
			CancellationToken ct = default)
		{
			if (string.IsNullOrWhiteSpace(request.NewPassword) ||
				request.NewPassword.Length < 8 ||
				request.NewPassword.Length > 128 ||
				string.IsNullOrWhiteSpace(request.Token))
			{
				return false;
			}

			var otp = request.Token.Trim();

			// OTP must contain exactly six numeric digits.
			if (otp.Length != 6 ||
				!otp.All(c => c >= '0' && c <= '9'))
			{
				return false;
			}

			var user = await FindUniqueUserByEmailAsync(
				request.Email,
				ct);

			if (user is null ||
				user.PasswordResetTokenHash is null ||
				user.PasswordResetTokenExpiresAt is null ||
				user.PasswordResetTokenExpiresAt <= DateTime.UtcNow ||
				user.PasswordResetAttempts >= MaxOtpAttempts)
			{
				return false;
			}

			var suppliedHash = HashResetToken(user, otp);

			var now = DateTime.UtcNow;

			var eligibleUser = _db.Users.Where(u =>
				u.Id == user.Id &&
				u.ConcurrencyStamp == user.ConcurrencyStamp &&
				u.PasswordResetTokenHash == user.PasswordResetTokenHash &&
				u.PasswordResetTokenExpiresAt > now);

			// Atomically reserve one verification attempt.
			var attemptsUpdated = await eligibleUser
				.Where(u => u.PasswordResetAttempts < MaxOtpAttempts)
				.ExecuteUpdateAsync(setters => setters
					.SetProperty(
						u => u.PasswordResetAttempts,
						u => u.PasswordResetAttempts + 1),
					ct);

			if (attemptsUpdated != 1)
			{
				return false;
			}

			// Validate the OTP.
			var isValid = CryptographicOperations.FixedTimeEquals(
				Encoding.ASCII.GetBytes(user.PasswordResetTokenHash),
				Encoding.ASCII.GetBytes(suppliedHash));

			if (!isValid)
			{
				return false;
			}

			// Hash the new password.
			var passwordHash = _passwordHasher.HashPassword(
				user,
				request.NewPassword);

			var securityStamp = Guid.NewGuid().ToString();
			var concurrencyStamp = Guid.NewGuid().ToString();
			var completedAt = DateTime.UtcNow;

			// Update the password and invalidate the OTP atomically.
			var updated = await eligibleUser
				.Where(u => u.PasswordResetTokenExpiresAt > completedAt)
				.ExecuteUpdateAsync(setters => setters
					.SetProperty(u => u.PasswordHash, passwordHash)
					.SetProperty(u => u.PasswordResetTokenHash, (string?)null)
					.SetProperty(u => u.PasswordResetTokenExpiresAt, (DateTime?)null)
					.SetProperty(u => u.PasswordResetAttempts, 0)
					.SetProperty(u => u.SecurityStamp, securityStamp)
					.SetProperty(u => u.ConcurrencyStamp, concurrencyStamp),
					ct);

			return updated == 1;
		}
		private async Task<AppUser?> FindUniqueUserByEmailAsync(
			string email,
			CancellationToken ct)
		{
			var normalizedEmail =
				email.Trim().ToUpperInvariant();

			var matches = await _db.Users
				.Where(u => u.NormalizedEmail == normalizedEmail)
				.Take(2)
				.ToListAsync(ct);

			return matches.Count == 1
				? matches[0]
				: null;
		}

		private string HashResetToken(AppUser user, string token)
		{
			var secret = _configuration[
				"PasswordReset:OtpSigningKey"];

			if (string.IsNullOrWhiteSpace(secret))
			{
				throw new InvalidOperationException(
					"OTP signing key is not configured.");
			}

			var key = Convert.FromBase64String(secret);

			if (key.Length < 32)
			{
				throw new InvalidOperationException(
					"OTP signing key must be at least 32 bytes.");
			}


			var data = Encoding.UTF8.GetBytes(
				$"{user.Id}:{token}");

			var hash = HMACSHA256.HashData(key, data);

			return Convert.ToHexString(hash);
		}

		private AuthResponse BuildToken(AppUser user)
		{
			var jwtKey = _configuration["Jwt:Key"];
			if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32 || jwtKey.Contains("CHANGE_ME") || jwtKey.Contains("DevOnly_ChangeThis"))
			{
				jwtKey = "DevEnvironment_Fallback_Secure_Key_Minimum_32_Characters_Long!";
			}

			var jwtIssuer = _configuration["Jwt:Issuer"] ?? "AiKnowledgeAssistant";
			var jwtAudience = _configuration["Jwt:Audience"] ?? "AiKnowledgeAssistant";
			var expiryMinutes = int.TryParse(_configuration["Jwt:ExpiryMinutes"], out var m) ? m : 480; // 8 hours

			var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
			var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
			var expiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes);

			var claims = new[]
			{
				new Claim(ClaimTypes.NameIdentifier, user.Id),
				new Claim(JwtRegisteredClaimNames.Sub, user.Id),
				new Claim(ClaimTypes.Name, user.UserName!),
				new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName!),
				new Claim(JwtRegisteredClaimNames.Email, user.Email ?? ""),
				new Claim("displayName", user.DisplayName ?? user.UserName!),
				new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
				new Claim(SecurityStampClaim,user.SecurityStamp ?? string.Empty),
			};

			var token = new JwtSecurityToken(
				issuer: jwtIssuer,
				audience: jwtAudience,
				claims: claims,
				expires: expiresAt,
				signingCredentials: credentials);

			return new AuthResponse
			{
				Token = new JwtSecurityTokenHandler().WriteToken(token),
				ExpiresAt = expiresAt,
				Username = user.UserName!,
				DisplayName = user.DisplayName
			};
		}
	}
}
