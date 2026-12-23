using CurrieTechnologies.Razor.SweetAlert2;
using LokataAdministrative2.Enums;
using LokataAdministrative2.Models;
using LokataAdministrative2.Models.Citation;
using LokataAdministrative2.Pages.SuperAdminPage;
using LokataAdministrative2.Services.Review;
using LokataAdministrative2.Services.Tickets;
using Microsoft.AspNetCore.Components;
using LokataAdministrative2.Services;

namespace LokataAdministrative2.Pages.AdminPage
{
    public partial class IssuedTicket
    {
        readonly Paging paging = new();
        [Parameter]
        public bool SelectProfessional { get; set; } = false;

        [Parameter]
        public bool SelectNonProfessional { get; set; } = false;

        [Parameter]
        public bool SelectVehicle { get; set; } = false;

        [Parameter]
        public bool SelectLicense { get; set; } = false;

        public string ProvinceSelectedOption { get; set; } = string.Empty;
        public string CitySelectedOption { get; set; } = string.Empty;
        public string BarangaySelectedOption { get; set; } = string.Empty;
        public AddressDto Address { get; set; } = new();
        private List<ProvinceDto> Provinces { get; set; } = new();
        private List<CityDto> Cities { get; set; } = new();
        private List<BarangayDto> Barangays { get; set; } = new();
        private List<ViolationCategoryDto> Categories { get; set; } = new();
        private List<ViolationDto> Violations { get; set; } = new();
        //private List<ViolationFeeDto> ViolationFees { get; set; } = new();
        private UserViolationDto Violation { get; set; } = new(); 
        private bool Popup { get; set; } = false;
        public bool PaymentSummaryPopup { get; set; } = false;
        private bool ViewCitationPopup { get; set; } = false;
        private bool ViolationPopup { get; set; } = false;
        private CitationDto? Citation { get; set; }

        string token = string.Empty;
        List<StorageRateDto> storages = new();
        List<TowingRateDto> towings = new();
        List<ImpoundedAreaDto> impoundingAreas = new();
        List<CitationDto> filteredTickets = new();
        List<CitationDto>? citationList;
        bool ticketsLoading = true;
        string search = string.Empty;
        StorageRateDto? storageRate;
        TowingRateDto? towingRate;
        ImpoundedAreaDto? impoundingArea;
        CitationDto? listedTicket;
        ViolationDto? violationTemp = new();

        // While editing, the address lives in the drop-downs until it is saved.
        private string DriverAddress => Popup
            ? TicketSummary.Join(", ", BarangaySelectedOption == "0" ? null : BarangaySelectedOption, CitySelectedOption, ProvinceSelectedOption)
            : TicketSummary.Join(", ", Citation?.Address?.Barangay, Citation?.Address?.City, Citation?.Address?.Province);

        private string VehicleText => TicketSummary.Join(" ",
            Citation?.VehicleDescription?.Color, Citation?.VehicleDescription?.Make, Citation?.VehicleDescription?.Model);

        private void ShowViolationPopup() => ViolationPopup = true;
        private void CloseViewCitationPopup() => ViewCitationPopup = false;
        private void ViolationCloseDialog() => ViolationPopup = false;

        private void ShowPaymentSummary()
        {
            storageRate = Citation!.PaymentSummary!.StorageRate;
            towingRate = Citation.PaymentSummary.TowingRate;
            impoundingArea = Citation.VehicleDescription!.Location;
            PaymentSummaryPopup = true;
        }

        private void ClosePaymentSummary()
        {
            PaymentSummaryPopup = false;
            SelectVehicle = TicketImpound.IsImpounded(Citation!); // unticks the box again when no rates were saved
        }

        private void ClosePopup()
        {
            BarangaySelectedOption = Citation!.Address!.Barangay!;
            Popup = false;
        }

        protected override async Task OnInitializedAsync()
        {
            token = await tokenProvider.GetTokenAsync();

            try
            {
                citationList = await citationClient.GetAllRequest(token);
            }
            catch (HttpRequestException)
            {
                citationList = null; // the table says the tickets could not be loaded
            }

            ticketsLoading = false;
            UpdateFilteredTicket(search);

            if (citationList is null)
                return;

            StateHasChanged(); // show the tickets now; the lists below are only for the pop-ups

            Provinces = await provinceClient.GetAllRequest(token);
            Cities = await cityClient.GetAllRequest(token   );
            Categories = await violationCatClient.GetAllRequest(token);
            storages = await storageClient.GetAllRequest(token);
            towings = await towingClient.GetAllRequest(token);
            impoundingAreas = await impoundingClient.GetAllRequest(token) ?? new();
        }

        void UpdateFilteredTicket(string searchItem)
        {
            if (searchItem != search)
                paging.Restart();

            search = searchItem;

            if (string.IsNullOrEmpty(searchItem) || citationList is null)
                filteredTickets = citationList ?? new();
            else
            {
                filteredTickets = citationList.Where(ticket => ticket.TctNo!.Contains(searchItem, StringComparison.OrdinalIgnoreCase) || 
                                                      ticket.LicenseNo!.Contains(searchItem, StringComparison.OrdinalIgnoreCase)).ToList();
            }
        }

        private void LicenseTypeChecked()
        {
            SelectProfessional = Citation!.LicenseType == nameof(LicenseType.Professional);
            SelectNonProfessional = !SelectProfessional;
        }

        private void SelectedLicenseType(ChangeEventArgs e)
        {
            if (e.Value!.ToString() is not null)
                Citation!.LicenseType = e.Value!.ToString()!;
        }

        private async Task DeleteCitation(string id)
        {
            var delete = await Swal.FireAsync(new SweetAlertOptions
            {
                Icon = SweetAlertIcon.Warning,
                Title = "Delete this ticket?",
                ShowDenyButton = true,
                ConfirmButtonText = "Delete",
                DenyButtonText = "Cancel"
            });

            if(delete.IsConfirmed)
            {
                var citation = filteredTickets.Find(e => e.Id == id);
                if (!await Swal.Saved(() => citationClient.DeleteRequest(id, token)))
                    return;

                filteredTickets.Remove(citation!);
            }
        }

        private void ViewTicket(CitationDto citation)
        {
            if(citation is not null)
            {
                Citation = TicketSummary.FillMissingParts(citation);
                SelectVehicle = Citation!.ItemConfiscated!.Contains("Motor Vehicle");
                SelectLicense = Citation!.ItemConfiscated!.Contains("Driver's License");
                LicenseTypeChecked();
                ViewCitationPopup = true;
            }
        }

        private async Task EditTicket(CitationDto citation)
        {
            if (citation is not null)
            {
                listedTicket = citation;
                Citation = TicketSummary.FillMissingParts(TicketImpound.Copy(citation));
                SelectVehicle = TicketImpound.IsImpounded(Citation);
                SelectLicense = Citation.ItemConfiscated!.Contains("Driver's License");
                LicenseTypeChecked();

                ProvinceSelectedOption = Citation.Address!.Province!;
                CitySelectedOption     = Citation.Address!.City!;
                BarangaySelectedOption = Citation.Address!.Barangay!;

                Barangays = await barangayClient.GetRequestByCityId(CitySelectedOption, token);
                Popup = true;                
            }
        }

        private void SelectedVehicle(ChangeEventArgs e)
        {
            SelectVehicle = (bool)e.Value!;

            if (SelectVehicle)
                ShowPaymentSummary();
            else
                TicketImpound.Release(Citation!);
        }

        private void SelectedLicense(ChangeEventArgs e)
        {
            if ((bool)e.Value!)
                Citation!.ItemConfiscated!.Add("Driver's License");
            else
                Citation!.ItemConfiscated!.Remove("Driver's License");
        }

        private void TicketIssuePage() => navigation.NavigateTo("/issuedTicketPage");

        private async Task ProvinceOnValueChanged(string value)
        {
            Cities.Clear();

            if (value == "0")
            {
                Barangays.Clear();
                return;
            }

            ProvinceSelectedOption = value;
            Cities = await cityClient.GetRequestByProvinceId(value, token);
        }

        private async Task CityOnValueChanged(string value)
        {
            Barangays.Clear();

            if (value == "0")
                return;

            CitySelectedOption = value;
            Barangays = await barangayClient.GetRequestByCityId(value, token);
        }

        private Task BarangayOnValueChanged(string value)
        {
            BarangaySelectedOption = value;
            return Task.CompletedTask;
        }

        private void StorageRateClicked(ChangeEventArgs storageEvent)
        {
            storageRate = storages.Find(s => s.Id == storageEvent.Value!.ToString());
            this.StateHasChanged();
        }

        private void TowingRateClicked(ChangeEventArgs towingEvent)
        {
            towingRate = towings.Find(t => t.Id == towingEvent.Value!.ToString());
            this.StateHasChanged();
        }

        private void ImpoundingAreaClicked(ChangeEventArgs impoundingEvent)
        {
            impoundingArea = impoundingAreas.Find(t => t.Id == impoundingEvent.Value!.ToString());
            this.StateHasChanged();
        }

        private async void ViolationCategoryClicked(ChangeEventArgs violationEvent)
        {
            Violations.Clear();

            if (violationEvent.Value!.ToString()! == "0")
                return;

            Violations = await violationClient.GetRequestByCategoryId(violationEvent.Value!.ToString()!, token);
            Violation.Category = violationEvent.Value!.ToString()!;
            this.StateHasChanged();
        }

        private void ViolationClicked(ChangeEventArgs violationEvent)
        {
            if (violationEvent.Value!.ToString()! == "0") 
                return;

            violationTemp = Violations.Find(i => i.Name == violationEvent.Value!.ToString()!);
            Violation.Name = violationEvent.Value!.ToString()!;
            this.StateHasChanged();
        }

        private void ViolationFeeClicked(ChangeEventArgs violationFeeEvent)
        {
            // Back on "-- Select Offense --"
            if (violationFeeEvent.Value!.ToString() is "" or "0")
            {
                Violation.Offense = null;
                Violation.Fine = 0;
                return;
            }

            Violation.Offense = violationFeeEvent.Value!.ToString()![..1];
            Violation.Fine = Double.Parse(violationFeeEvent.Value!.ToString()![3..]);
            this.StateHasChanged();
        }

        private void SaveViolations()
        {
            Citation!.Violations!.Add(Violation);
            ViolationPopup = false;
            Violation = new();
        }

        private async Task UpdatePaymentSummary()
        {
            if (!TicketImpound.CanSave(storageRate, impoundingArea))
            {
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = "Select a storage rate and an impounding area",
                    Icon = SweetAlertIcon.Info
                });

                return;
            }

            TicketImpound.Impound(Citation!, storageRate!, towingRate, impoundingArea!);
            PaymentSummaryPopup = false;
        }

        private void ReplaceListedTicket()
        {
            foreach (var list in new[] { citationList!, filteredTickets }.Distinct())
            {
                var index = list.IndexOf(listedTicket!);
                if (index >= 0)
                    list[index] = Citation!;
            }
        }

        private async Task UpdateChanges()
        {
            double totalViolations = 0;
            Citation!.Violations!.ForEach(v => { totalViolations += v.Fine; });

            Citation!.PaymentSummary!.TotalViolationFees = totalViolations;
            Citation!.Address!.Province = ProvinceSelectedOption;
            Citation.Address.City = CitySelectedOption;
            Citation.Address.Barangay = BarangaySelectedOption;
            VehicleActions.MatchImpoundDate(Citation);
            token = await tokenProvider.GetTokenAsync();

            try
            {
                await citationClient.PutRequest(Citation, token);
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

            await Swal.FireAsync(new SweetAlertOptions
            {
                Title = "Changes saved",
                Icon = SweetAlertIcon.Success
            });

            ReplaceListedTicket();
            Popup = false;
        }
    }
}
