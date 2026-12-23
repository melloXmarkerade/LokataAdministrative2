using CurrieTechnologies.Razor.SweetAlert2;
using LokataAdministrative2.Models;
using System.Xml.Linq;
using LokataAdministrative2.Services.Dashboard;
using LokataAdministrative2.Services;

namespace LokataAdministrative2.Pages.SuperAdminPage
{
    public partial class TowingRates
    {
        readonly Paging paging = new();
        bool loading = true;
        bool failed;
        bool IsSaveRate = false;
        bool ViewRatePopup = false;
        string FeeToString = "";
        public List<TowingRateDto> towingRates { get; set; } = new();
        public TowingRateDto? TowingRate { get; set; }

        protected override Task OnInitializedAsync() => LoadRates();

        private async Task LoadRates()
        {
            var token = await tokenProvider.GetTokenAsync();
            var loaded = await DashboardSummary.TryLoad(() => towingClient.GetAllRequest(token));
            failed = loaded is null;
            towingRates = loaded ?? new();
            loading = false;
        }

        private void AddTowingRate()
        {
            TowingRate = new();
            IsSaveRate = true;
            ViewRatePopup = true;
        }

        private async Task SaveTowingRate()
        {
            if (!double.TryParse(FeeToString, out double result))
            {
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = "Enter the fee as a number",
                    Icon = SweetAlertIcon.Info
                });
                return;
            }

            TowingRate!.Fee = result;
            if (!await Swal.Saved(async () => await towingClient.PostRequest(TowingRate!, await tokenProvider.GetTokenAsync())))
                return;

            Thread.Sleep(1000);
            await LoadRates();

            await Swal.FireAsync(new SweetAlertOptions
            {
                Title = "Changes saved",
                Icon = SweetAlertIcon.Success
            });

            IsSaveRate = false;
            ViewRatePopup = false;
        }

        private async Task UpdateTowingRate()
        {
            if (!double.TryParse(FeeToString, out double result))
            {
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = "Enter the fee as a number",
                    Icon = SweetAlertIcon.Info
                });
                return;
            }

            TowingRate!.Fee = result;
            if (!await Swal.Saved(async () => await towingClient.PutRequest(TowingRate!, await tokenProvider.GetTokenAsync())))
                return;

            towingRates.ReplaceRow(TowingRate!);

            await Swal.FireAsync(new SweetAlertOptions
            {
                Title = "Changes saved",
                Icon = SweetAlertIcon.Success
            });

            ViewRatePopup = false;
        }

        private async Task DeleteTowingRate()
        {
            var delete = await Swal.FireAsync(new SweetAlertOptions
            {
                Icon = SweetAlertIcon.Warning,
                Title = "Delete this towing rate?",
                ShowDenyButton = true,
                ConfirmButtonText = "Delete",
                DenyButtonText = "Cancel"
            });

            if (delete.IsConfirmed)
            {
                if (!await Swal.Saved(async () => await towingClient.DeleteRequest(TowingRate!.Id!, await tokenProvider.GetTokenAsync())))
                    return;

                towingRates.RemoveRow(TowingRate!);
                ViewRatePopup = false;
            }
        }

        private void ViewTowingRate(TowingRateDto storage)
        {
            TowingRate = Editing.Copy(storage);
            FeeToString = storage.Fee.ToString();
            ViewRatePopup = true;
        }

        private void CloseViewTowingRate()
        {
            FeeToString = string.Empty;
            IsSaveRate = false;
            ViewRatePopup = false;
        }
    }
}