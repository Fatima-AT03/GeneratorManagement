namespace GeneratorManagement.API.Helpers
{
     /// <summary>
     /// The wording a failed sign-in gets back. Deliberately the same whether the account is
     /// unknown, the password is wrong or the throttle is holding it, so none of them can be
     /// told apart from outside.
     /// </summary>
     public static class AuthMessages
     {
          public const string InvalidEmailOrPassword =
               "Invalid email or password. After several failed attempts, sign-in is paused for 15 minutes.";

          public const string InvalidPhoneOrPassword =
               "Invalid phone number or password. After several failed attempts, sign-in is paused for 15 minutes.";

          public const string NoActiveSubscriptions = "This account has no active subscriptions.";
     }
}
