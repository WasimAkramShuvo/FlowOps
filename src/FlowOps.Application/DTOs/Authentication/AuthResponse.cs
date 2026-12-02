namespace FlowOps.Application.DTOs.Authentication
{
    public sealed class AuthResponse
    {
        public Guid UserId { get; set; }

        public string Email { get; set; } = string.Empty;

        public string AccessToken { get; set; } = string.Empty;

        public DateTime ExpiresAt { get; set; }

        public IReadOnlyCollection<string> Roles { get; set; }
            = Array.Empty<string>();
    }
}