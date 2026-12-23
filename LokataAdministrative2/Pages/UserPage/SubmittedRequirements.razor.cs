using CurrieTechnologies.Razor.SweetAlert2;
using LokataAdministrative2.Models;
using LokataAdministrative2.Models.Users;
using LokataAdministrative2.Services.Review;
using LokataAdministrative2.Services.Dashboard;
using LokataAdministrative2.Services;

namespace LokataAdministrative2.Pages.UserPage
{
    public partial class SubmittedRequirements
    {
        readonly Paging paging = new();
        bool loading = true;
        bool failed;
        private List<UserRequirement> Requirements { get; set; } = new();
        private UserRequirement Requirement { get; set; } = new();
        private string InputText { get; set; } = string.Empty;
        private bool ReqPopup { get; set; } = false;

        string token = string.Empty;

        protected override async Task OnInitializedAsync()
        {
            token = await tokenProvider.GetTokenAsync();
            var loaded = await DashboardSummary.TryLoad(() => userRequirement.GetAllRequest(token));
            failed = loaded is null;
            Requirements = loaded ?? new();
            loading = false;
        }

        private void ViewRequirement(UserRequirement req)
        {
            InputText = string.Empty;
            Requirement = DocumentReview.Copy(req);
            ReqPopup = true;
        }

        static void ApproveRequirement(FileRequirement req) => req.IsApproved = true;

        static void DeclineRequirement(FileRequirement req) => req.IsDeclined = true;

        public async Task SendNotification()
        {
            if (!DocumentReview.CanSend(Requirement))
            {
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = "Approve or decline a requirement first",
                    Text = "Approve or decline the requirements before sending a notification.",
                    Icon = SweetAlertIcon.Info
                });

                return;
            }

            token = await tokenProvider.GetTokenAsync();

            try
            {
                await userRequirement.PutRequest(Requirement, token);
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

            var notified = await Swal.Saved(() => notificationClient.PostRequest(new NotificationDto { Email = Requirement.Email, Message = InputText }, token),
                "Review saved, but the driver was not notified.");

            var index = Requirements.FindIndex(r => r.Id == Requirement.Id);
            if (index >= 0)
                Requirements[index] = Requirement;

            if (notified)
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = "Review sent",
                    Icon = SweetAlertIcon.Success
                });

            ReqPopup = false;
        }

        static bool IsApproved(FileRequirement req) => req.IsApproved;

        static bool IsDeclined(FileRequirement req) => req.IsDeclined;

        private static string GetStatus(FileRequirement req)
        {
            if (req.IsApproved)
                return "Approved";
            else if (req.IsDeclined)
                return "Declined";
            else
                return "Pending";
        }

        private void ReqCloseDialog() => ReqPopup = false;
    }
}
