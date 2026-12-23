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
            if (!await Swal.Saved(async () => await impoundingClient.PostRequest(Area!, await tokenProvider.GetTokenAsync())))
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
            if (!await Swal.Saved(async () => await impoundingClient.PutRequest(Area!, await tokenProvider.GetTokenAsync())))
                return;

            ImpoundAreas.ReplaceRow(Area!);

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
                if (!await Swal.Saved(async () => await impoundingClient.DeleteRequest(Area!.Id!, await tokenProvider.GetTokenAsync())))
                    return;

                ImpoundAreas.RemoveRow(Area!);
                ViewAreaPopup = false;
            }
        }

        private void ViewArea(ImpoundedAreaDto area)
        {
            Area = Editing.Copy(area);
            ViewAreaPopup = true;
        }

        private void CloseViewArea()
        {
            SaveImpoundArea = false;
            ViewAreaPopup = false;
        }
    }
}
