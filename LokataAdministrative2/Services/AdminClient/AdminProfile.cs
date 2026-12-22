using LokataAdministrative2.Models.Users;

namespace LokataAdministrative2.Services.AdminClient
{
    public static class AdminProfile
    {
        /// <summary>
        /// Saves the signed-in admin's own profile. Throws <see cref="HttpRequestException"/> when it isn't saved.
        /// A blank password means "unchanged".
        /// </summary>
        /// <returns>A new login token, or null to keep the current one, which stays valid.</returns>
        public static async Task<string?> SaveAsync(AdminDto profile, IAdminClient admins, AdminAuthClient auth, string token)
        {
            await admins.PutRequest(profile, token);

            // Signing in again only refreshes the name shown in the app, and it needs the password.
            if (string.IsNullOrEmpty(profile.Password))
                return null;

            return await auth.SignIn(new() { Username = profile.Username, Password = profile.Password });
        }
    }
}
