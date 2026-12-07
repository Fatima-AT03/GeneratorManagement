namespace GeneratorManagement.API.Helpers
{
     public static class PasswordVerifier
     {
          private static readonly string DummyHash =
               BCrypt.Net.BCrypt.HashPassword("timing-equalizer-not-a-real-password");

          public static bool Verify(string password, string? passwordHash)
          {
               if (passwordHash == null)
               {
                    BCrypt.Net.BCrypt.Verify(password, DummyHash);
                    return false;
               }

               return BCrypt.Net.BCrypt.Verify(password, passwordHash);
          }
     }
}
