using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using System.Text.Encodings.Web;

namespace AiKnowledgeAssistant.Services.EmailService
{
	public sealed class GmailEmailService : IEmailService
	{
		private readonly IConfiguration _configuration;
		private readonly IHostEnvironment _environment;

		public GmailEmailService(
			IConfiguration configuration,
			IHostEnvironment environment)
		{
			_configuration = configuration;
			_environment = environment;
		}

		public async Task SendPasswordResetAsync(
			string email,
			string token,
			CancellationToken ct = default)
		{
			var username =
				_configuration["SmtpSettings:Username"];

			var password =
				_configuration["SmtpSettings:Password"]
				?.Replace(" ", "");

			var senderName =
				_configuration["SmtpSettings:SenderName"]
				?? "SORACH";

			if (string.IsNullOrWhiteSpace(username) ||
				string.IsNullOrWhiteSpace(password))
			{
				throw new InvalidOperationException(
					"Gmail SMTP credentials are not configured.");
			}

			var frontendUrl =
				_configuration["PasswordReset:FrontendUrl"];

			if (!Uri.TryCreate(
					frontendUrl,
					UriKind.Absolute,
					out var frontendUri) ||
				(frontendUri.Scheme != Uri.UriSchemeHttps &&
				 !(_environment.IsDevelopment() &&
				   frontendUri.Scheme == Uri.UriSchemeHttp &&
				   frontendUri.IsLoopback)) ||
				!string.IsNullOrEmpty(frontendUri.UserInfo) ||
				!string.IsNullOrEmpty(frontendUri.Fragment))
			{
				throw new InvalidOperationException(
					"Invalid password reset frontend URL.");
			}

			var resetLink = new UriBuilder(frontendUri)
			{
				Fragment =
					$"mode=reset&email={Uri.EscapeDataString(email)}"
			}.Uri.AbsoluteUri;

			var safeResetLink = HtmlEncoder.Default.Encode(resetLink);

			var message = new MimeMessage();

			message.From.Add(
				new MailboxAddress(senderName, username));

			message.To.Add(
				new MailboxAddress("", email));

			message.Subject = "Password Reset OTP - SORACH";

			message.Body = new TextPart("html")
			{
				Text = $"""
        <!DOCTYPE html>
        <html>
        <body style="font-family: Arial, sans-serif;
                     background-color: #f4f6f9;
                     padding: 30px;">

            <div style="max-width: 500px;
                        margin: auto;
                        background: white;
                        padding: 30px;
                        border-radius: 12px;">

                <h2 style="color: #2563eb;
                           text-align: center;">
                   SORACH
                </h2>

                <h3 style="text-align: center;">
                    Password Reset Verification
                </h3>

                <p>Hello,</p>

                <p>
                    Use the following OTP to reset
                    your account password.
                </p>

                <div style="background-color: #eff6ff;
                            padding: 20px;
                            text-align: center;
                            border-radius: 8px;
                            margin: 25px 0;">

                    <span style="font-size: 36px;
                                 font-weight: bold;
                                 letter-spacing: 10px;
                                 color: #2563eb;">
                        {token}
                    </span>

                </div>

                <p>
                    This OTP is valid for
                    <strong>2 minutes</strong>.
                </p>

                <p>
                    Click the button below and enter
                    your OTP to reset your password.
                </p>

                <div style="text-align: center;
                            margin: 30px 0;">

                    <a href="{safeResetLink}"
                       style="background-color: #2563eb;
                              color: #ffffff;
                              padding: 14px 30px;
                              text-decoration: none;
                              border-radius: 8px;
                              display: inline-block;
                              font-weight: bold;
                              font-size: 16px;">
                        Reset Password
                    </a>

                </div>

                <p style="font-size: 13px;
                          color: #64748b;">
                    If the button does not work, click
                    or copy the following link:
                </p>

                <p style="font-size: 12px;
                          word-break: break-all;">

                    <a href="{safeResetLink}"
                       style="color: #2563eb;">
                        {safeResetLink}
                    </a>

                </p>

                <p>
                    Do not share this verification code
                    with anyone.
                </p>

                <p>
                    If you did not request a password reset,
                    you can safely ignore this email.
                </p>

                <hr style="border: 1px solid #eeeeee;">

                <p style="color: #64748b;
                          font-size: 12px;
                          text-align: center;">
                    SORACH | Automated Security Email
                </p>

            </div>
        </body>
        </html>
        """
			};

			using var timeout =
				CancellationTokenSource
					.CreateLinkedTokenSource(ct);

			timeout.CancelAfter(TimeSpan.FromSeconds(30));

			using var client = new SmtpClient();

			await client.ConnectAsync(
				"smtp.gmail.com",
				587,
				SecureSocketOptions.StartTls,
				timeout.Token);

			await client.AuthenticateAsync(
				username,
				password,
				timeout.Token);

			await client.SendAsync(
				message,
				timeout.Token);

			await client.DisconnectAsync(
				true,
				timeout.Token);
		}
	}
}