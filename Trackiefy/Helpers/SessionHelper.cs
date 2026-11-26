using Trackiefy.Models.Domain;

namespace Trackiefy.Helpers
{
    /// <summary>
    /// Centralizes Session keys and strongly-typed read/write helpers
    /// for authenticated user state.
    /// </summary>
    public static class SessionHelper
    {
        public const string KeyUserId = "Trackiefy_UserId";
        public const string KeyUsername = "Trackiefy_Username";
        public const string KeyFullName = "Trackiefy_FullName";
        public const string KeyRoleName = "Trackiefy_RoleName";
        public const string KeyDepartmentId = "Trackiefy_DepartmentId";
        public const string KeyDepartmentName = "Trackiefy_DepartmentName";

        public static void SetUserSession(ISession session, User user)
        {
            session.SetInt32(KeyUserId, user.Id);
            session.SetString(KeyUsername, user.Username);
            session.SetString(KeyFullName, user.FullName);
            session.SetString(KeyRoleName, user.RoleName);

            if (user.DepartmentId.HasValue)
                session.SetInt32(KeyDepartmentId, user.DepartmentId.Value);
            else
                session.Remove(KeyDepartmentId);

            if (!string.IsNullOrEmpty(user.DepartmentName))
                session.SetString(KeyDepartmentName, user.DepartmentName);
            else
                session.Remove(KeyDepartmentName);
        }

        public static int? GetUserId(ISession session) => session.GetInt32(KeyUserId);

        public static string? GetUsername(ISession session) => session.GetString(KeyUsername);

        public static string? GetFullName(ISession session) => session.GetString(KeyFullName);

        public static string? GetRoleName(ISession session) => session.GetString(KeyRoleName);

        public static int? GetDepartmentId(ISession session) => session.GetInt32(KeyDepartmentId);

        public static string? GetDepartmentName(ISession session) => session.GetString(KeyDepartmentName);

        public static bool IsAuthenticated(ISession session) => session.GetInt32(KeyUserId).HasValue;

        public static bool IsAdmin(ISession session) =>
            string.Equals(GetRoleName(session), "Admin", StringComparison.OrdinalIgnoreCase);

        public static void ClearSession(ISession session) => session.Clear();
    }
}
