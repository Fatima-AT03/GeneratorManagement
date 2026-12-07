using GeneratorManagement.API.DTOs.Subscribers;

namespace GeneratorManagement.API.DTOs.SubscriberAuth
{
     /// <summary>A signed-in subscriber, shaped the way both the portal and the mobile app read it.</summary>
     public class SubscriberLoginResultDto
     {
          public string Token { get; set; } = string.Empty;

          public DateTime ExpiresAt { get; set; }

          public int AccountId { get; set; }

          public string Phone { get; set; } = string.Empty;

          public List<SubscriptionSummaryDto> Subscriptions { get; set; } = new();
     }
}
