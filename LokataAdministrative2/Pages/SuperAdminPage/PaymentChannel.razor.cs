using CurrieTechnologies.Razor.SweetAlert2;
using LokataAdministrative2.Models;
using LokataAdministrative2.Services.Dashboard;
using LokataAdministrative2.Services;

namespace LokataAdministrative2.Pages.SuperAdminPage
{
    public partial class PaymentChannel
    {
        readonly Paging paging = new();
        bool loading = true;
        bool failed;
        bool IsSaveChannel = false;
        bool ViewChannelPopup = false;
        public List<PaymentChannelDto> PaymentChannels { get; set; } = new();
        public PaymentChannelDto? Channel { get; set; }

        protected override Task OnInitializedAsync() => LoadChannels();

        private async Task LoadChannels()
        {
            var token = await tokenProvider.GetTokenAsync();
            var loaded = await DashboardSummary.TryLoad(() => paymentClient.GetAllRequest(token));
            failed = loaded is null;
            PaymentChannels = loaded ?? new();
            loading = false;
        }

        private void AddPaymentChannel()
        {
            Channel = new();
            IsSaveChannel = true;
            ViewChannelPopup = true;

        }

        private async Task SaveChannel()
        {
            if (!await Swal.Saved(async () => await paymentClient.PostRequest(Channel!, await tokenProvider.GetTokenAsync())))
                return;

            Thread.Sleep(1000);
            await LoadChannels();

            await Swal.FireAsync(new SweetAlertOptions
            {
                Title = "Changes saved",
                Icon = SweetAlertIcon.Success
            });

            IsSaveChannel = false;
            ViewChannelPopup = false;
        }

        private async Task UpdateChannel()
        {
            if (!await Swal.Saved(async () => await paymentClient.PutRequest(Channel!, await tokenProvider.GetTokenAsync())))
                return;

            PaymentChannels.ReplaceRow(Channel!);

            await Swal.FireAsync(new SweetAlertOptions
            {
                Title = "Changes saved",
                Icon = SweetAlertIcon.Success
            });

            ViewChannelPopup = false;
        }

        private async Task DeleteChannel()
        {
            var delete = await Swal.FireAsync(new SweetAlertOptions
            {
                Icon = SweetAlertIcon.Warning,
                Title = "Delete this payment channel?",
                ShowDenyButton = true,
                ConfirmButtonText = "Delete",
                DenyButtonText = "Cancel"
            });

            if (delete.IsConfirmed)
            {
                if (!await Swal.Saved(async () => await paymentClient.DeleteRequest(Channel!.Id!, await tokenProvider.GetTokenAsync())))
                    return;

                PaymentChannels.RemoveRow(Channel!);
                ViewChannelPopup = false;
            }
        }

        private void ViewChannel(PaymentChannelDto req)
        {
            Channel = Editing.Copy(req);
            ViewChannelPopup = true;
        }

        private void CloseViewChannel()
        {
            IsSaveChannel = false;
            ViewChannelPopup = false;
        }
    }
}