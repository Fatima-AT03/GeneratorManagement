namespace GeneratorManagement.API.Helpers
{
     public static class PhoneNumber
     {
          public static bool TryNormalize(string? raw, out string normalized)
          {
               normalized = string.Empty;

               if (string.IsNullOrWhiteSpace(raw))
               {
                    return false;
               }

               var digits = new string(raw.Where(char.IsDigit).ToArray());

               if (digits.StartsWith("00"))
               {
                    digits = digits[2..];
               }

               if (digits.StartsWith("961") && digits.Length > 8)
               {
                    digits = digits[3..];
               }
               else if (digits.StartsWith("0"))
               {
                    digits = digits[1..];
               }

               if (digits.Length is < 7 or > 8)
               {
                    return false;
               }

               normalized = "+961" + digits;
               return true;
          }
     }
}
