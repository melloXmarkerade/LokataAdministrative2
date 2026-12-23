using CurrieTechnologies.Razor.SweetAlert2;
using LokataAdministrative2.Models.Users;

namespace LokataAdministrative2.Pages.Login
{
    public partial class Login
    {
        readonly AdminLogin login = new();
        bool signingIn;

        private async Task SubmitCredentials()
        {
            signingIn = true;
            string result;

            try
            {
                // Lets the lane line fill once, so a quick answer does not make the screen flash
                var minimumTime = Task.Delay(900);
                result = await adminAuthClient.LoginPostRequest(login);
                await minimumTime;
            }
            catch
            {
                signingIn = false;
                throw;
            }

            if (result.ToString() is "Admin Not Found" or "Wrong password.")
            {
                ShowForm();
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = result,
                    Icon = SweetAlertIcon.Error,
                    ShowCloseButton = true
                });

                return;
            }

            if (result.ToString() is "Pending Approval.")
            {
                ShowForm();
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = result,
                    Icon = SweetAlertIcon.Info,
                    ShowCloseButton = true
                });

                return;
            }

            await tokenProvider.SetTokenAsync(result);
            navigation.NavigateTo("/dashboard");
        }

        // The message pop-up opens over the form, with what was typed still in it
        private void ShowForm()
        {
            signingIn = false;
            StateHasChanged();
        }

        private void NavigateToSignUp() => navigation.NavigateTo("/signup");
    }
}