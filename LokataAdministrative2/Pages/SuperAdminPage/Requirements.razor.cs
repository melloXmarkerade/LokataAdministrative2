using CurrieTechnologies.Razor.SweetAlert2;
using LokataAdministrative2.Models.Users;
using Microsoft.AspNetCore.Components;
using LokataAdministrative2.Services.Dashboard;
using LokataAdministrative2.Services;

namespace LokataAdministrative2.Pages.SuperAdminPage
{
    public partial class Requirements
    {
        readonly Paging paging = new();
        bool loading = true;
        bool failed;
        bool IsSaveRequirement = false;
        bool ViewRequirementPopup = false;
        public List<Requirement> RequirementList { get; set; } = new();
        public Requirement? Requirement { get; set; }

        protected override Task OnInitializedAsync() => LoadRequirements();

        private async Task LoadRequirements()
        {
            var token = await tokenProvider.GetTokenAsync();
            var loaded = await DashboardSummary.TryLoad(() => requirementClient.GetAllRequest(token));
            failed = loaded is null;
            RequirementList = loaded ?? new();
            loading = false;
        }

        private void AddRequirement()
        {
            Requirement = new();
            IsSaveRequirement = true;
            ViewRequirementPopup = true;

        }

        private async Task SaveRequirement()
        {
            if (!await Swal.Saved(async () => await requirementClient.PostRequest(Requirement!, await tokenProvider.GetTokenAsync())))
                return;

            Thread.Sleep(1000);
            await LoadRequirements();

            await Swal.FireAsync(new SweetAlertOptions
            {
                Title = "Changes saved",
                Icon = SweetAlertIcon.Success
            });

            IsSaveRequirement = false;
            ViewRequirementPopup = false;
        }

        private async Task UpdateRequirement()
        {
            if (!await Swal.Saved(async () => await requirementClient.PutRequest(Requirement!, await tokenProvider.GetTokenAsync())))
                return;

            RequirementList.ReplaceRow(Requirement!);

            await Swal.FireAsync(new SweetAlertOptions
            {
                Title = "Changes saved",
                Icon = SweetAlertIcon.Success
            });

            ViewRequirementPopup = false;
        }

        private async Task DeleteRequirement()
        {
            var delete = await Swal.FireAsync(new SweetAlertOptions
            {
                Icon = SweetAlertIcon.Warning,
                Title = "Delete this requirement?",
                ShowDenyButton = true,
                ConfirmButtonText = "Delete",
                DenyButtonText = "Cancel"
            });

            if (delete.IsConfirmed)
            {
                if (!await Swal.Saved(async () => await requirementClient.DeleteRequest(Requirement!.Id!, await tokenProvider.GetTokenAsync())))
                    return;

                RequirementList.RemoveRow(Requirement!);
                ViewRequirementPopup = false;
            }
        }

        private void ViewRequirement(Requirement req)
        {
            Requirement = Editing.Copy(req);
            ViewRequirementPopup = true;
        }

        private void CloseViewRequirement()
        {
            IsSaveRequirement = false;
            ViewRequirementPopup = false;
        }

        private void SelectedForVehicleOwner(ChangeEventArgs e)
        {
            if ((bool)e.Value!)
                Requirement!.IsForVehicleOwner = true;
            else
                Requirement!.IsForVehicleOwner = false;
        }

        private void SelectedForCompanyVehicle(ChangeEventArgs e)
        {
            if ((bool)e.Value!)
                Requirement!.IsForCompanyVehicle = true;
            else
                Requirement!.IsForCompanyVehicle = false;
        }
    }
}