using CurrieTechnologies.Razor.SweetAlert2;
using LokataAdministrative2.Models;
using System.Threading.Channels;
using LokataAdministrative2.Services.Dashboard;
using LokataAdministrative2.Services;

namespace LokataAdministrative2.Pages.SuperAdminPage
{
    public partial class StorageRates
    {
        readonly Paging paging = new();
        bool loading = true;
        bool failed;
        bool IsSaveRate = false;
        bool ViewRatePopup = false;
        string FeeToString = "";
        public List<StorageRateDto> storageRates { get; set; } = new();
        public StorageRateDto? StorageRate { get; set; }

        protected override Task OnInitializedAsync() => LoadRates();

        private async Task LoadRates()
        {
            var token = await tokenProvider.GetTokenAsync();
            var loaded = await DashboardSummary.TryLoad(() => storageClient.GetAllRequest(token));
            failed = loaded is null;
            storageRates = loaded ?? new();
            loading = false;
        }

        private void AddStorageRate()
        {
            StorageRate = new();
            IsSaveRate = true;
            ViewRatePopup = true;
        }

        private async Task SaveStorageRate()
        {
            if(!double.TryParse(FeeToString, out double result))
            {
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = "Enter the fee as a number",
                    Icon = SweetAlertIcon.Info
                });
                return;
            }

            StorageRate!.Fee = result;
            if (!await Swal.Saved(async () => await storageClient.PostRequest(StorageRate!, await tokenProvider.GetTokenAsync())))
                return;

            Thread.Sleep(1000);
            await LoadRates();

            await Swal.FireAsync(new SweetAlertOptions
            {
                Title = "Changes saved",
                Icon = SweetAlertIcon.Success
            });

            FeeToString = string.Empty;
            IsSaveRate = false;
            ViewRatePopup = false;
        }

        private async Task UpdateStorageRate()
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

            StorageRate!.Fee = result;
            if (!await Swal.Saved(async () => await storageClient.PutRequest(StorageRate!, await tokenProvider.GetTokenAsync())))
                return;

            storageRates.ReplaceRow(StorageRate!);

            await Swal.FireAsync(new SweetAlertOptions
            {
                Title = "Changes saved",
                Icon = SweetAlertIcon.Success
            });

            ViewRatePopup = false;
        }

        private async Task DeleteStorageRate()
        {
            var delete = await Swal.FireAsync(new SweetAlertOptions
            {
                Icon = SweetAlertIcon.Warning,
                Title = "Delete this storage rate?",
                ShowDenyButton = true,
                ConfirmButtonText = "Delete",
                DenyButtonText = "Cancel"
            });

            if (delete.IsConfirmed)
            {
                if (!await Swal.Saved(async () => await storageClient.DeleteRequest(StorageRate!.Id!, await tokenProvider.GetTokenAsync())))
                    return;

                storageRates.RemoveRow(StorageRate!);
                ViewRatePopup = false;
            }
        }

        private void ViewStorageRate(StorageRateDto storage)
        {
            StorageRate = Editing.Copy(storage);
            FeeToString = storage.Fee.ToString();
            ViewRatePopup = true;
        }

        private void CloseViewStorageRate()
        {
            FeeToString = string.Empty;
            IsSaveRate = false;
            ViewRatePopup = false;
        }
    }
}