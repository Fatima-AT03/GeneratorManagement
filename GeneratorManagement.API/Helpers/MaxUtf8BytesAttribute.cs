using System.ComponentModel.DataAnnotations;
using System.Text;

namespace GeneratorManagement.API.Helpers
{
     [AttributeUsage(AttributeTargets.Property)]
     public class MaxUtf8BytesAttribute : ValidationAttribute
     {
          public MaxUtf8BytesAttribute(int maxBytes)
               : base($"Must be at most {maxBytes} bytes long.")
          {
               MaxBytes = maxBytes;
          }

          public int MaxBytes { get; }

          public override bool IsValid(object? value) =>
               value is not string text || Encoding.UTF8.GetByteCount(text) <= MaxBytes;
     }
}
