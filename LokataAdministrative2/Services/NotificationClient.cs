using LokataAdministrative2.Models;
using System.Net.Http.Json;

namespace LokataAdministrative2.Services
{
    public interface INotificationClient : IClient<NotificationDto> { }

    public class NotificationClient : INotificationClient
    {
        private readonly HttpClient notificationClient;

        public NotificationClient(HttpClient notificationClient)
        {
            this.notificationClient = notificationClient;
        }

        public void AuthenticateToken(string token)
        {
            notificationClient.DefaultRequestHeaders.Authorization = new("Bearer", token);
        }

        public Task DeleteRequest(string id, string token)
        {
            throw new NotImplementedException();
        }

        public Task<List<NotificationDto>> GetAllRequest(string token)
        {
            throw new NotImplementedException();
        }

        public Task<NotificationDto?> GetRequestById(string id, string token)
        {
            throw new NotImplementedException();
        }

        public async Task PostRequest(NotificationDto dto, string token)
        {
            AuthenticateToken(token);
            var response = await notificationClient.PostAsJsonAsync("api/notifications", dto);
            response.EnsureSuccessStatusCode();
        }

        public Task PutRequest(NotificationDto dto, string token)
        {
            throw new NotImplementedException();
        }
    }
}
