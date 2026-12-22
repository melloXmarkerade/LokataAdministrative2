using CurrieTechnologies.Razor.SweetAlert2;
using LokataAdministrative2.Models.Users;

namespace LokataAdministrative2.Pages.SuperAdminPage
{
    public partial class PendingAccounts
    {
        private List<AdminDto> Accounts { get; set; } = new();
        private List<AdminDto> FilteredAccounts { get; set; } = new();
        private AdminDto Account { get; set; } = new();
        private bool AccountPopup { get; set; } = false;

        protected override async Task OnInitializedAsync()
        {
            Accounts = await adminClient.GetAllRequest(await tokenProvider.GetTokenAsync());
            FilteredAccounts = Accounts;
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

        private async Task AprroveAccount()
        {
            Account.IsApproved = true;

            try
            {
                await adminClient.PutRequest(Account, await tokenProvider.GetTokenAsync());
            }
            catch (HttpRequestException)
            {
                Account.IsApproved = false;
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = "Not approved. Please sign in again and retry.",
                    Icon = SweetAlertIcon.Error
                });

                return;
            }

            var success = await Swal.FireAsync(new SweetAlertOptions
            {
                Title = "Account approved",
                Icon = SweetAlertIcon.Success
            });

            if(success.IsConfirmed)
            {
                await OnInitializedAsync();
                AccountCloseDialog();
            }
        }

        /// <summary>The API has no "declined" state, so declining deletes the sign-up.</summary>
        private async Task DeclineAccount()
        {
            var account = Account;
            var decline = await Swal.FireAsync(new SweetAlertOptions
            {
                Icon = SweetAlertIcon.Warning,
                Title = "Decline this account?",
                Text = "This permanently deletes their sign-up. They would have to sign up again.",
                ShowDenyButton = true,
                ConfirmButtonText = "Decline",
                DenyButtonText = "Cancel"
            });

            if (!decline.IsConfirmed)
                return;

            try
            {
                await adminClient.DeleteRequest(account.Id!, await tokenProvider.GetTokenAsync());
            }
            catch (HttpRequestException)
            {
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = "Not declined. Please sign in again and retry.",
                    Icon = SweetAlertIcon.Error
                });

                return;
            }

            // The API answers before it has finished deleting, so don't load the list again yet.
            Accounts.Remove(account);
            FilteredAccounts.Remove(account);
            AccountCloseDialog();
            StateHasChanged();

            await Swal.FireAsync(new SweetAlertOptions
            {
                Title = "Account declined",
                Icon = SweetAlertIcon.Success
            });
        }

        void UpdateFilteredPending(string searchItem)
        {
            if (string.IsNullOrEmpty(searchItem))
                FilteredAccounts = Accounts!;
            else
            {
                FilteredAccounts = Accounts!.Where(account => account.FirstName!.Contains(searchItem, StringComparison.OrdinalIgnoreCase) ||
                                                              account.LastName!.Contains(searchItem, StringComparison.OrdinalIgnoreCase) ||
                                                              account.GovernmentId!.Contains(searchItem, StringComparison.OrdinalIgnoreCase)).ToList();
            }
        }
    }
}
