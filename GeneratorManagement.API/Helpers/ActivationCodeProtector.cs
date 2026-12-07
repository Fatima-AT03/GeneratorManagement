using System.Security.Cryptography;
using System.Text;

namespace GeneratorManagement.API.Helpers
{
     public class ActivationCodeProtector
     {
          private readonly byte[] _key;

          public ActivationCodeProtector(IConfiguration configuration)
          {
               var dataKey = Encoding.UTF8.GetBytes(configuration["Security:DataProtectionKey"]!);

               _key = HMACSHA256.HashData(dataKey, Encoding.UTF8.GetBytes("activation-code-v1"));
          }

          public (string code, string hash) Generate()
          {
               var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

               return (code, Hash(code));
          }

          public bool Matches(string? storedHash, string code)
          {
               var stored = new byte[32];

               if (storedHash == null ||
                   !Convert.TryFromBase64String(storedHash, stored, out var length) ||
                   length != stored.Length)
               {
                    return false;
               }

               return CryptographicOperations.FixedTimeEquals(
                    stored,
                    Convert.FromBase64String(Hash(code)));
          }

          private string Hash(string code) =>
               Convert.ToBase64String(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(code)));
     }
}
