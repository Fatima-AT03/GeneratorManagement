namespace GeneratorManagement.API.DTOs.Users
{
     public class ResetPasswordResultDto
     {
          public int UserId { get; set; }

          public string FullName { get; set; } = string.Empty;

          public string Email { get; set; } = string.Empty;

          /// <summary>Shown once to whoever ran the reset; it is never stored in readable form.</summary>
          public string TemporaryPassword { get; set; } = string.Empty;
     }
}
