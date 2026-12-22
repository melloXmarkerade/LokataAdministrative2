using LokataAdministrative2.Models.Users;
using LokataAdministrative2.Services.Dashboard;
using LokataAdministrative2.Services;

namespace LokataAdministrative2.Pages.SuperAdminPage
{
    public partial class ApprovedAccounts
    {
        readonly Paging paging = new();
        bool loading = true;
        bool failed;
        string search = string.Empty;
        private List<AdminDto> Accounts { get; set; } = new();
        private List<AdminDto> FilteredAccounts { get; set; } = new();
        private AdminDto Account { get; set; } = new();
        private bool AccountPopup { get; set; } = false;

        protected override async Task OnInitializedAsync()
        {
            var token = await tokenProvider.GetTokenAsync();
            var loaded = await DashboardSummary.TryLoad(() => adminClient.GetRegisteredAccounts(token));
            failed = loaded is null;
            Accounts = loaded ?? new();
            UpdateFilteredApproved(search);
            loading = false;
        }

        void UpdateFilteredApproved(string searchItem)
        {
            if (searchItem != search)
                paging.Restart();

            search = searchItem;

            if (string.IsNullOrEmpty(searchItem))
                FilteredAccounts = Accounts!;
            else
            {
                FilteredAccounts = Accounts!.Where(account => account.FirstName!.Contains(searchItem, StringComparison.OrdinalIgnoreCase) ||
                                                              account.LastName!.Contains(searchItem, StringComparison.OrdinalIgnoreCase) ||
                                                              account.GovernmentId!.Contains(searchItem, StringComparison.OrdinalIgnoreCase)).ToList();
            }
        }

        private void ViewAccount(AdminDto account)
        {
            Account = account;
            AccountPopup = true;
        }

        private void AccountCloseDialog()
        {
            Account = null;
            AccountPopup = false;
        }
    }
}
