using System.Net;
using System.Net.Mail;

public sealed class PasswordResetEmailSender(IConfiguration configuration)
{
    public async Task SendAsync(string email, string token, ILogger logger)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var resetLink = BuildResetLink(normalizedEmail, token);
        var host = configuration["Smtp:Host"];
        var from = configuration["Smtp:From"];

        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from))
        {
            logger.LogWarning("SMTP is not configured; password reset email was not sent for {Email}.", normalizedEmail);
            return;
        }

        using var message = new MailMessage(from, normalizedEmail)
        {
            Subject = "Recuperação de senha Poupa+",
            Body = $"Use este link para redefinir sua senha no Poupa+: {resetLink}",
            IsBodyHtml = false
        };

        using var client = new SmtpClient(host, GetInt("Smtp:Port", 587))
        {
            EnableSsl = GetBool("Smtp:EnableSsl", true)
        };

        var username = configuration["Smtp:Username"];
        var password = configuration["Smtp:Password"];
        if (!string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password))
        {
            client.Credentials = new NetworkCredential(username, password);
        }

        await client.SendMailAsync(message);
        logger.LogInformation("Password reset email sent to {Email}.", normalizedEmail);
    }

    private string BuildResetLink(string email, string token)
    {
        var publicBaseUrl = (configuration["PasswordReset:PublicBaseUrl"] ?? "http://127.0.0.1:5173").TrimEnd('/');
        return $"{publicBaseUrl}/reset-password?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
    }

    private int GetInt(string key, int fallback)
        => int.TryParse(configuration[key], out var value) ? value : fallback;

    private bool GetBool(string key, bool fallback)
        => bool.TryParse(configuration[key], out var value) ? value : fallback;
}
