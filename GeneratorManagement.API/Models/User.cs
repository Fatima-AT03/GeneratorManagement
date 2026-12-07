namespace GeneratorManagement.API.Models
{
     public class User
     {
          public int Id { get; set; }

          public string FullName { get; set; } = string.Empty;

          public string Email { get; set; } = string.Empty;

          public string? AvatarUrl { get; set; }

          public string? Phone { get; set; }

          public string PasswordHash { get; set; } = string.Empty;

          public int RoleId { get; set; }

          public Role? Role { get; set; }

          public int? OwnerId { get; set; }

          public User? Owner { get; set; }

          public bool IsActive { get; set; }

          public bool MustChangePassword { get; set; }

          public int TokenVersion { get; set; }

          public DateTime CreatedAt { get; set; }

          public DateTime? UpdatedAt { get; set; }
     }
}
