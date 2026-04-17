using MatheeBookingSystem.Data;

namespace MatheeBookingSystem.Helpers;

public static class SessionManager
{
    public static User? CurrentUser { get; private set; }

    public static bool IsAuthenticated => CurrentUser is not null;

    public static void SetCurrentUser(User user)
    {
        CurrentUser = user;
    }

    public static void Logout()
    {
        CurrentUser = null;
    }

    public static bool IsInRole(string roleName)
    {
        return CurrentUser?.Role?.Name == roleName;
    }

    public static bool IsAdminOrModerator()
    {
        return IsInRole("Admin") || IsInRole("Moderator");
    }
}

