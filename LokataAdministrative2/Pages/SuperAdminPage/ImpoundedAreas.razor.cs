using CurrieTechnologies.Razor.SweetAlert2;
using LokataAdministrative2.Models.Citation;
using LokataAdministrative2.Services.Dashboard;
using LokataAdministrative2.Services;

namespace LokataAdministrative2.Pages.SuperAdminPage
{
    public partial class ImpoundedAreas
    {
        readonly Paging paging = new();
        bool loading = true;
        bool failed;
        bool ViewAreaPopup = false;
        bool SaveImpoundArea = false;
        public List<ImpoundedAreaDto> ImpoundAreas { get; set; } = new();
        public ImpoundedAreaDto? Area { get; set; }

        protected override Task OnInitializedAsync() => LoadAreas();

        private async Task LoadAreas()
        {
            var token = await tokenProvider.GetTokenAsync();
            var loaded = await DashboardSummary.TryLoad(() => impoundingClient.GetAllRequest(token));
            failed = loaded is null;
            ImpoundAreas = loaded ?? new();
            loading = false;
        }

        private void AddImpoundedArea()
        {
            Area = new();
            SaveImpoundArea = true;
            ViewAreaPopup = true;
        }

        private async Task SaveArea()
        {
            if (!await Saved(token => impoundingClient.PostRequest(Area!, token)))
                return;

            await LoadAreas();

            await Swal.FireAsync(new SweetAlertOptions
            {
                Title = "Changes saved",
                Icon = SweetAlertIcon.Success
            });

            SaveImpoundArea = false;
            ViewAreaPopup = false;
        }

        private async Task UpdateArea()
        {
            if (!await Saved(token => impoundingClient.PutRequest(Area!, token)))
                return;

            await Swal.FireAsync(new SweetAlertOptions
            {
                Title = "Changes saved",
                Icon = SweetAlertIcon.Success
            });

            ViewAreaPopup = false;
        }

        private async Task DeleteArea()
        {
            var delete = await Swal.FireAsync(new SweetAlertOptions
            {
                Icon = SweetAlertIcon.Warning,
                Title = "Delete this impounding area?",
                ShowDenyButton = true,
                ConfirmButtonText = "Delete",
                DenyButtonText = "Cancel"
            });

            if (delete.IsConfirmed)
            {
                if (!await Saved(token => impoundingClient.DeleteRequest(Area!.Id!, token)))
                    return;

                ImpoundAreas.Remove(Area!);
                ViewAreaPopup = false;
            }
        }

        private async Task<bool> Saved(Func<string, Task> change)
        {
            try
            {
                await change(await tokenProvider.GetTokenAsync());
                return true;
            }
            catch (HttpRequestException)
            {
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = "Not saved. Please sign in again and retry.",
                    Icon = SweetAlertIcon.Error
                });

                return false;
            }
        }

        private void ViewArea(ImpoundedAreaDto area)
        {
            Area = area;
            ViewAreaPopup = true;
        }

        private void CloseViewArea()
        {
            SaveImpoundArea = false;
            ViewAreaPopup = false;
        }
    }
}
