namespace Mesh247.Application.Common.Options;

public sealed class EmailSettings
{
    public const string SectionName = "EmailSettings";

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 587;

    public bool EnableSsl { get; set; } = true;

    public string SenderEmail { get; set; } = string.Empty;

    public string SenderDisplayName { get; set; } = "Mesh 24/7";

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string FrontendBaseUrl { get; set; } = string.Empty;

    public string ResetPasswordRoute { get; set; } = "/reset-password";
}
