using CurrieTechnologies.Razor.SweetAlert2;
using LokataAdministrative2.Models;
using LokataAdministrative2.Models.Users;
using LokataAdministrative2.Services.Review;
using LokataAdministrative2.Services.Dashboard;
using LokataAdministrative2.Services;

namespace LokataAdministrative2.Pages.UserPage
{
    public partial class UserSubmittedReciept
    {
        readonly Paging paging = new();
        bool loading = true;
        bool failed;
        private List<UserReceipt> Receipts { get; set; } = new();
        private UserRequirement? UserReq { get; set; }
        private UserReceipt Receipt { get; set; } = new();
        private string InputText { get; set; } = string.Empty;
        private bool ReceiptPopup { get; set; } = false;

        string token = string.Empty;
        CitationDto? citation;
        UserReceipt? opening;

        protected override async Task OnInitializedAsync()
        {
            token = await tokenProvider.GetTokenAsync();
            var loaded = await DashboardSummary.TryLoad(() => userReceipt.GetAllRequest(token));
            failed = loaded is null;
            Receipts = loaded ?? new();
            loading = false;
        }

        private async Task ViewReceipt(UserReceipt receipt)
        {
            opening = receipt;
            token = await tokenProvider.GetTokenAsync();
            var ticket = await citationClient.GetByTctNo(receipt.TctNo, token);
            var documents = await userRequirement.GetByTctNo(receipt.TctNo, token);

            // Another receipt was opened while this one was loading.
            if (opening != receipt)
                return;

            InputText = string.Empty;
            citation = ticket;
            UserReq = documents;
            Receipt = ReceiptReview.Copy(receipt);
            ReceiptPopup = true;
        }

        private async Task ApproveReceipt(FileRequirement receipt)
        {
            var message = ReceiptReview.CheckApprove(Receipt, citation, UserReq) switch
            {
                ApproveBlock.TicketMissing => "Ticket could not be loaded.",
                ApproveBlock.NoFile => "No file was uploaded with this receipt.",
                ApproveBlock.DocumentsMissing => "The owner hasn't submitted the requirements.",
                ApproveBlock.DocumentsNotApproved => "Approve the submitted requirements first.",
                _ => null
            };

            if (message is not null)
            {
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = "This receipt can't be approved yet",
                    Text = message,
                    Icon = SweetAlertIcon.Info
                });

                return;
            }

            receipt.IsApproved = true;
            receipt.IsDeclined = false;
        }

        private static void DeclineReceipt(FileRequirement receipt)
        {
            receipt.IsDeclined = true;
            receipt.IsApproved = false;
        }

        public async Task SendNotification()
        {
            if (Receipt.Receipt is not { } file || (!file.IsApproved && !file.IsDeclined))
            {
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = "The receipt is not reviewed yet",
                    Icon = SweetAlertIcon.Info
                });

                return;
            }

            token = await tokenProvider.GetTokenAsync();

            try
            {
                await userReceipt.PutRequest(Receipt, token);

                if (ReceiptReview.SettlesTicket(Receipt, citation))
                {
                    citation!.IsSettled = true;
                    await citationClient.PutRequest(citation, token);
                }
            }
            catch (HttpRequestException)
            {
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = "Not saved. Please sign in again and retry.",
                    Icon = SweetAlertIcon.Error
                });

                return;
            }

            var notified = await Swal.Saved(() => notificationClient.PostRequest(new NotificationDto { Email = Receipt.Email, Message = InputText }, token),
                "Review saved, but the driver was not notified.");

            var index = Receipts.FindIndex(r => r.Id == Receipt.Id);
            if (index >= 0)
                Receipts[index] = Receipt;

            if (notified)
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = "Review sent",
                    Icon = SweetAlertIcon.Success
                });

            ReceiptPopup = false;
        }

        static bool IsApproved(FileRequirement receipt) => receipt.IsApproved;

        static bool IsDeclined(FileRequirement receipt) => receipt.IsDeclined;

        private static string GetStatus(FileRequirement req)
        {
            if (req.IsApproved)
                return "Approved";
            else if (req.IsDeclined)
                return "Declined";
            else
                return "Pending";
        }

        private void ReceiptCloseDialog() => ReceiptPopup = false;
    }
}
