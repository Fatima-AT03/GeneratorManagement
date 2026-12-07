using System.Text.Json.Serialization;

namespace GeneratorManagement.API.DTOs.Authentication
{
     public class LoginResponseDto
     {
          [JsonIgnore]
          public string Token { get; set; } = string.Empty;

          public int UserId { get; set; }

          public string FullName { get; set; } = string.Empty;

          public string Email { get; set; } = string.Empty;

          public string? AvatarUrl { get; set; }

          public string? Phone { get; set; }

          public int RoleId { get; set; }

          public string Role { get; set; } = string.Empty;

          public bool MustChangePassword { get; set; }

          /// <summary>True when this session was started with "Remember me".</summary>
          public bool RememberMe { get; set; }

          /// <summary>How long this session lasts; the controller matches the cookie to it.</summary>
          [JsonIgnore]
          public TimeSpan Lifetime { get; set; }

          [JsonIgnore]
          public DateTime TokenExpiresAt { get; set; }

          /// <summary>
          /// The JWT, returned only to native clients that ask for Bearer mode. Browser sessions
          /// never see it; they get the HttpOnly cookie instead.
          /// </summary>
          [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
          public string? AccessToken { get; set; }

          /// <summary>When <see cref="AccessToken"/> expires (UTC). Bearer mode only.</summary>
          [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
          public DateTime? ExpiresAt { get; set; }
     }
}
