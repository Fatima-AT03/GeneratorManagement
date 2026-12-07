namespace GeneratorManagement.API.Models
{
     /// <summary>
     /// One in-app notification for one staff user. The text is rendered client-side from
     /// <see cref="Type"/> and the JSON parameters in <see cref="Data"/>, so it can be localized.
     /// </summary>
     public class Notification
     {
          public long Id { get; set; }

          public int RecipientUserId { get; set; }

          public User? RecipientUser { get; set; }

          public string Type { get; set; } = string.Empty;

          public string Severity { get; set; } = Helpers.NotificationSeverities.Info;

          public string? Data { get; set; }

          public string? TargetType { get; set; }

          public int? TargetId { get; set; }

          /// <summary>Set for sweep-generated notifications so the same condition only fires once per recipient.</summary>
          public string? DedupeKey { get; set; }

          public DateTime CreatedAt { get; set; }

          public DateTime? ReadAt { get; set; }

          /// <summary>
          /// Removed from the user's list. Kept as a row until the retention purge so its
          /// <see cref="DedupeKey"/> still stops the sweep from raising the same alert again.
          /// </summary>
          public DateTime? DismissedAt { get; set; }
     }
}
