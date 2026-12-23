using CurrieTechnologies.Razor.SweetAlert2;
using LokataAdministrative2.Models;
using LokataAdministrative2.Models.Citation;
using LokataAdministrative2.Models.Users;
using LokataAdministrative2.Services.Review;
using LokataAdministrative2.Services;

namespace LokataAdministrative2.Pages.AdminPage
{
    public partial class ImpoundedVehicle
    {
        readonly Paging paging = new();
        string token = string.Empty;
        VehicleDto? opening;
        UserReceipt? receipt;
        List<VehicleDto>? vehicleList;
        bool vehiclesLoading = true;
        string search = string.Empty;
        List<VehicleDto> filteredVehicles = new();
        List<ImpoundedAreaDto> impoundingAreas = new();
        private string ImpoundingAreaSelected { get; set; } = string.Empty;
        private VehicleDto Vehicle { get; set; } = new();
        private bool VehiclePopup { get; set; } = false;

        protected override async Task OnInitializedAsync()
        {
            token = await tokenProvider.GetTokenAsync();

            try
            {
                vehicleList = await vehicleImpoundedClient.GetAllRequest(token);
            }
            catch (HttpRequestException)
            {
                vehicleList = null; // the table says the vehicles could not be loaded
            }

            vehiclesLoading = false;
            UpdateFilteredVehicle(search);

            if (vehicleList is null)
                return;

            StateHasChanged(); // show the vehicles now; the areas are only for the pop-up
            impoundingAreas = await impoundingClient.GetAllRequest(token) ?? new();
        }

        void UpdateFilteredVehicle(string searchItem)
        {
            if (searchItem != search)
                paging.Restart();

            search = searchItem;

            if (string.IsNullOrEmpty(searchItem) || vehicleList is null)
            {
                filteredVehicles = vehicleList ?? new();
            }
            else
            {
                filteredVehicles = vehicleList.Where(vehicle => vehicle.PlateNo!.Contains(searchItem, StringComparison.OrdinalIgnoreCase) || 
                                                      vehicle.TctNo!.Contains(searchItem, StringComparison.OrdinalIgnoreCase) || 
                                                      vehicle.LicenseNo!.Contains(searchItem, StringComparison.OrdinalIgnoreCase)).ToList();
            }
        }

        private async Task UpdateImpoundedArea()
        {
            var selectedArea = impoundingAreas.Find(e => e.ImpoundingArea == ImpoundingAreaSelected);
            if (selectedArea is null)
            {
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = "Select an impounding area first",
                    Icon = SweetAlertIcon.Info
                });

                return;
            }

            token = await tokenProvider.GetTokenAsync();

            try
            {
                await VehicleActions.MoveAsync(Vehicle, selectedArea, vehicleImpoundedClient, token);
            }
            catch (HttpRequestException)
            {
                await ShowNotSaved();
                return;
            }

            await NotifyDriver($"Your vehicle has been moved to {ImpoundingAreaSelected}");

            await Swal.FireAsync(new SweetAlertOptions
            {
                Title = "Impounding area updated",
                Icon = SweetAlertIcon.Success
            });

            VehiclePopup = false;
        }

        private async Task ClaimedVehicle()
        {
            if (receipt is null)
            {
                await ShowNotSaved();
                return;
            }

            if (receipt.Id is null)
            {
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = "The driver has not submitted a payment receipt yet",
                    Icon = SweetAlertIcon.Info
                });

                return;
            }

            if (!receipt.Receipt!.IsApproved)
            {
                await Swal.FireAsync(new SweetAlertOptions
                {
                    Title = "Approve the payment receipt first",
                    Icon = SweetAlertIcon.Info
                });

                return;
            }

            token = await tokenProvider.GetTokenAsync();

            try
            {
                await VehicleActions.ClaimAsync(Vehicle, citationClient, vehicleImpoundedClient, token, TimeSpan.FromSeconds(2));
            }
            catch (HttpRequestException)
            {
                await ShowNotSaved();
                return;
            }

            await NotifyDriver($"Your vehicle with a plate no. {Vehicle.PlateNo} has been claimed.");

            await Swal.FireAsync(new SweetAlertOptions
            {
                Title = "Vehicle marked as claimed",
                Icon = SweetAlertIcon.Success
            });

            VehiclePopup = false;
        }

        private async Task NotifyDriver(string message)
        {
            var driver = await userClient.GetRequestById(Vehicle.LicenseNo!, token);
            if (string.IsNullOrEmpty(driver?.Email))
                return;

            await Swal.Saved(() => notificationClient.PostRequest(new NotificationDto { Email = driver.Email, Message = message }, token),
                "Saved, but the driver was not notified.");
        }

        private Task ShowNotSaved() => Swal.FireAsync(new SweetAlertOptions
        {
            Title = "Not saved. Please sign in again and retry.",
            Icon = SweetAlertIcon.Error
        });

        private async Task ViewVehicle(VehicleDto vehicle)
        {
            opening = vehicle;
            token = await tokenProvider.GetTokenAsync();
            var latest = await userReceipt.GetByTctNo(vehicle.TctNo!, token);

            // Another vehicle was opened while this one was loading.
            if (opening != vehicle)
                return;

            ImpoundingAreaSelected = vehicle.Location!.ImpoundingArea;
            Vehicle = vehicle;
            receipt = latest;
            VehiclePopup = true;
        }

        private void VehicleCloseDialog()
        {
            receipt = null!;
            VehiclePopup = false;
        }

        private void ImpoundingAreaOnValueChanged(string value)
        {
            if (value == "0")
                return;

            ImpoundingAreaSelected = value;
        }
    }
}