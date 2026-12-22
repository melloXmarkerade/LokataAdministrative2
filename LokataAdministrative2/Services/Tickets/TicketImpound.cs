using System.Text.Json;
using LokataAdministrative2.Enums;
using LokataAdministrative2.Models;
using LokataAdministrative2.Models.Citation;

namespace LokataAdministrative2.Services.Tickets
{
    /// <summary>
    /// Impounding the vehicle of a ticket that is being edited. The API works out the amounts the driver
    /// owes from the rates saved here, so nothing is added up on this side.
    /// </summary>
    public static class TicketImpound
    {
        public const string Item = "Motor Vehicle";

        /// <summary>A separate copy, so closing the pop-up without saving leaves the listed ticket as it was.</summary>
        public static CitationDto Copy(CitationDto ticket)
            => JsonSerializer.Deserialize<CitationDto>(JsonSerializer.Serialize(ticket))!;

        public static bool IsImpounded(CitationDto ticket) => ticket.ItemConfiscated?.Contains(Item) ?? false;

        /// <summary>Storage can't be charged without a rate, and a vehicle without an area is missing from the impounded list.</summary>
        public static bool CanSave(StorageRateDto? storage, ImpoundedAreaDto? area) => storage is not null && area is not null;

        public static void Impound(CitationDto ticket, StorageRateDto storage, TowingRateDto? towing, ImpoundedAreaDto area)
        {
            TicketSummary.FillMissingParts(ticket);

            if (!IsImpounded(ticket))
                ticket.ItemConfiscated!.Add(Item);

            var vehicle = ticket.VehicleDescription!;
            vehicle.IsImpounded = true;
            vehicle.Location = area;
            vehicle.TctNo = ticket.TctNo;
            vehicle.LicenseNo = ticket.LicenseNo;
            vehicle.Status = nameof(VehicleStatus.Unsettled);

            ticket.PaymentSummary!.StorageRate = storage;
            ticket.PaymentSummary.TowingRate = towing;
            ticket.PaymentSummary.TotalStorageFee = storage.Fee; // the API replaces this with the fee for the days stored
        }

        /// <summary>Undoes <see cref="Impound"/>, including the rates: a towing fee would still be charged otherwise.</summary>
        public static void Release(CitationDto ticket)
        {
            TicketSummary.FillMissingParts(ticket);

            ticket.ItemConfiscated!.RemoveAll(item => item == Item);
            ticket.VehicleDescription!.IsImpounded = false;
            ticket.VehicleDescription.Location = null;
            ticket.PaymentSummary!.StorageRate = null;
            ticket.PaymentSummary.TowingRate = null;
            ticket.PaymentSummary.TotalStorageFee = 0;
        }

        public static string Describe(CitationDto ticket)
        {
            var storage = ticket.PaymentSummary?.StorageRate;
            var towing = ticket.PaymentSummary?.TowingRate;

            return string.Join(" · ",
                ticket.VehicleDescription?.Location?.ImpoundingArea ?? "No impounding area",
                storage is null ? "No storage rate" : $"Storage ₱{storage.Fee:N2} a day",
                towing is null ? "No towing fee" : $"Towing ₱{towing.Fee:N2}");
        }
    }
}
