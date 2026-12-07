using System.Security.Cryptography;

namespace GeneratorManagement.API.Helpers
{
     /// <summary>
     /// One-time passwords an admin (or an owner, for their own staff) reads out to someone who
     /// is locked out. The alphabet leaves out characters that get misheard or misread
     /// (0/O, 1/l/I), and the result is grouped for dictating over the phone.
     /// </summary>
     public static class TemporaryPassword
     {
          private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";

          private const int GroupLength = 4;

          private const int Groups = 3;

          public static string Generate()
          {
               var characters = RandomNumberGenerator.GetString(Alphabet, GroupLength * Groups);

               return string.Join('-', Enumerable
                    .Range(0, Groups)
                    .Select(i => characters.Substring(i * GroupLength, GroupLength)));
          }
     }
}
