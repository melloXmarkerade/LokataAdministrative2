using CurrieTechnologies.Razor.SweetAlert2;
using LokataAdministrative2.Models;
using LokataAdministrative2.Models.Citation;
using LokataAdministrative2.Services.Dashboard;
using LokataAdministrative2.Services;

namespace LokataAdministrative2.Pages.SuperAdminPage
{
    public partial class Violations
    {
        readonly Paging paging = new();
        bool loading = true;
        bool failed;
        bool IsSaveViolation = false;
        bool ViewViolationPopup = false;

        private string FirstOffense
        {
            get => Violation!.ViolationFees!.FirstOffense.ToString() ?? "";
            set
            {
                if (double.TryParse(value, out var parsedValue))
                {
                    Violation!.ViolationFees!.FirstOffense = parsedValue;
                }
            }
        }
        private string SecondOffense
        {
            get => Violation!.ViolationFees!.SecondOffense.ToString();
            set
            {
                if (double.TryParse(value, out var parsedValue))
                {
                    Violation!.ViolationFees!.SecondOffense = parsedValue;
                }
            }
        }
        private string ThirdOffense
        {
            get => Violation!.ViolationFees.ThirdOffense.ToString();
            set
            {
                if (double.TryParse(value, out var parsedValue))
                {
                    Violation!.ViolationFees.ThirdOffense = parsedValue;
                }
            }
        }

        public ViolationCategoryDto? ViolationCategory { get; set; }
        public List<ViolationDto> ViolationList { get; set; } = new();
        public ViolationDto? Violation { get; set; }

        protected override Task OnInitializedAsync() => LoadViolations();

        private async Task LoadViolations()
        {
            var token = await tokenProvider.GetTokenAsync();
            var loaded = await DashboardSummary.TryLoad(() => violationClient.GetAllRequest(token));
            failed = loaded is null;
            ViolationList = loaded ?? new();
            loading = false;
        }

        private void AddViolation()
        {
            Violation = new();
            IsSaveViolation = true;
            ViewViolationPopup = true;
        }

        private async Task SaveViolation()
        {
            //validate the violation Category if existed not add to db, if not add to category

            if (!await Swal.Saved(async () => await violationClient.PostRequest(Violation!, await tokenProvider.GetTokenAsync())))
                return;

            Thread.Sleep(1000);
            await LoadViolations();

            await Swal.FireAsync(new SweetAlertOptions
            {
                Title = "Changes saved",
                Icon = SweetAlertIcon.Success
            });

            IsSaveViolation = false;
            ViewViolationPopup = false;
        }

        private async Task UpdateViolation()
        {
            if (!await Swal.Saved(async () => await violationClient.PutRequest(Violation!, await tokenProvider.GetTokenAsync())))
                return;

            ViolationList.ReplaceRow(Violation!);

            await Swal.FireAsync(new SweetAlertOptions
            {
                Title = "Changes saved",
                Icon = SweetAlertIcon.Success
            });
            ViewViolationPopup = false;
        }

        private async Task DeleteViolation()
        {
            var delete = await Swal.FireAsync(new SweetAlertOptions
            {
                Icon = SweetAlertIcon.Warning,
                Title = "Delete this violation?",
                ShowDenyButton = true,
                ConfirmButtonText = "Delete",
                DenyButtonText = "Cancel"
            });

            if (delete.IsConfirmed)
            {
                if (!await Swal.Saved(async () => await violationClient.DeleteRequest(Violation!.Id!, await tokenProvider.GetTokenAsync())))
                    return;

                ViolationList.RemoveRow(Violation!);
                ViewViolationPopup = false;
            }
        }

        private void ViewViolation(ViolationDto req)
        {
            Violation = Editing.Copy(req);
            FirstOffense = req.ViolationFees!.FirstOffense.ToString();
            SecondOffense = req.ViolationFees!.SecondOffense.ToString();
            ThirdOffense = req.ViolationFees!.ThirdOffense.ToString();
            ViewViolationPopup = true;
        }

        private void CloseViewViolation()
        {
            IsSaveViolation = false;
            ViewViolationPopup = false;
        }
    }
}