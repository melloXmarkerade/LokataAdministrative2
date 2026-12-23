using CurrieTechnologies.Razor.SweetAlert2;

namespace LokataAdministrative2.Services
{
    public static class Saving
    {
        /// <summary>Makes a change through the API. When it isn't saved, shows <paramref name="error"/> and returns false.</summary>
        public static async Task<bool> Saved(this SweetAlertService alerts, Func<Task> change, string error = "Not saved. Please sign in again and retry.")
        {
            try
            {
                await change();
                return true;
            }
            catch (HttpRequestException)
            {
                await alerts.FireAsync(new SweetAlertOptions { Title = error, Icon = SweetAlertIcon.Error });
                return false;
            }
        }
    }
}
