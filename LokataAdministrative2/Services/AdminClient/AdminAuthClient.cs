using LokataAdministrative2.Models.Users;
using System.Net.Http.Json;

namespace LokataAdministrative2.Services.AdminClient
{
    public class AdminAuthClient
    {
        private readonly HttpClient _adminAuthClient;

        public AdminAuthClient(HttpClient adminAuthClient)
        {
            _adminAuthClient = adminAuthClient;
        }

        public async Task<string> LoginPostRequest(AdminLogin dto)
        {
            var response = await _adminAuthClient.PostAsJsonAsync("api/adminauth/signin", dto);
            return await response.Content.ReadAsStringAsync();
        }

        /// <summary>Returns the login token, or null when the sign-in fails.</summary>
        public async Task<string?> SignIn(AdminLogin dto)
        {
            try
            {
                var response = await _adminAuthClient.PostAsJsonAsync("api/adminauth/signin", dto);
                return response.IsSuccessStatusCode ? await response.Content.ReadAsStringAsync() : null;
            }
            catch (HttpRequestException)
            {
                return null;
            }
        }

        public async Task<string> SignupPostRequest(AdminDto dto)
        {
            var response = await _adminAuthClient.PostAsJsonAsync("api/adminauth/signup", dto);
            return await response.Content.ReadAsStringAsync();
        }
    }
}
