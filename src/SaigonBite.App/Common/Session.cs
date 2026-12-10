using SaigonBite.Domain;

namespace SaigonBite.Common
{
    public static class Session
    {
        public static readonly TimeSpan Timeout = TimeSpan.FromMinutes(30);

        public static string? CurrentUserId { get; private set; }
        public static UserRole? CurrentRole { get; private set; }
        public static DateTime LastActivity { get; private set; }

        public static bool IsSignedIn => CurrentUserId != null;

        public static bool IsExpired => !IsSignedIn || DateTime.Now - LastActivity > Timeout;

        public static void SignIn(User user)
        {
            CurrentUserId = user.UserId;
            CurrentRole = user.Role;
            LastActivity = DateTime.Now;
        }

        public static void Touch()
        {
            LastActivity = DateTime.Now;
        }

        public static void SignOut()
        {
            CurrentUserId = null;
            CurrentRole = null;
        }
    }
}
