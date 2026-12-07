using GeneratorManagement.API.DTOs.SubscriberAuth;
using GeneratorManagement.API.DTOs.Subscribers;

namespace GeneratorManagement.API.DTOs.Authentication
{
     /// <summary>
     /// One session shape for both audiences, so the app reads a single response and only
     /// branches on <see cref="Kind"/>. Fields that belong to the other audience stay empty.
     /// </summary>
     public class MobileLoginResponseDto
     {
          public const string TechnicianKind = "technician";
          public const string SubscriberKind = "subscriber";

          /// <summary>"technician" or "subscriber".</summary>
          public string Kind { get; set; } = string.Empty;

          public string Token { get; set; } = string.Empty;

          public DateTime ExpiresAt { get; set; }

          /// <summary>Staff user id for a technician, subscriber account id for a subscriber.</summary>
          public int UserId { get; set; }

          public string FullName { get; set; } = string.Empty;

          public string? Email { get; set; }

          public string? Phone { get; set; }

          public string? AvatarUrl { get; set; }

          public string? Role { get; set; }

          /// <summary>Technicians only: the API blocks everything else until they pick a password.</summary>
          public bool MustChangePassword { get; set; }

          /// <summary>Subscribers only: the active subscriptions the account can see.</summary>
          public List<SubscriptionSummaryDto> Subscriptions { get; set; } = new();

          public static MobileLoginResponseDto ForTechnician(LoginResponseDto session) => new()
          {
               Kind = TechnicianKind,
               Token = session.Token,
               ExpiresAt = session.TokenExpiresAt,
               UserId = session.UserId,
               FullName = session.FullName,
               Email = session.Email,
               Phone = session.Phone,
               AvatarUrl = session.AvatarUrl,
               Role = session.Role,
               MustChangePassword = session.MustChangePassword
          };

          public static MobileLoginResponseDto ForSubscriber(SubscriberLoginResultDto session) => new()
          {
               Kind = SubscriberKind,
               Token = session.Token,
               ExpiresAt = session.ExpiresAt,
               UserId = session.AccountId,
               // Subscriber accounts have no name of their own; the first subscription carries it.
               FullName = session.Subscriptions.FirstOrDefault()?.FullName ?? session.Phone,
               Phone = session.Phone,
               Subscriptions = session.Subscriptions
          };
     }
}
