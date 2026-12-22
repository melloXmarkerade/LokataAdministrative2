using LokataAdministrative2.Enums;
using LokataAdministrative2.Models;
using LokataAdministrative2.Models.Citation;

namespace LokataAdministrative2.Services.Review
{
    /// <summary>
    /// Changes to an impounded vehicle. When something can't be saved these throw
    /// <see cref="HttpRequestException"/> and leave the vehicle as it was.
    /// </summary>
    public static class VehicleActions
    {
        /// <summary>Settles the vehicle's ticket, then releases the vehicle.</summary>
        /// <param name="pause">Time the API gets to finish saving the ticket, which also saves its vehicle.</param>
        public static async Task ClaimAsync(VehicleDto vehicle, ICitationClient tickets, IVehicleClient vehicles, string token, TimeSpan pause)
        {
            var ticket = await tickets.GetByTctNo(vehicle.TctNo!, token)
                ?? throw new HttpRequestException("The ticket could not be loaded.");

            ticket.IsSettled = true;
            await tickets.PutRequest(ticket, token);
            await Task.Delay(pause);

            var (impounded, status) = (vehicle.IsImpounded, vehicle.Status);
            vehicle.IsImpounded = false;
            vehicle.Status = nameof(VehicleStatus.Settled);

            try
            {
                await vehicles.PutRequest(vehicle, token);
            }
            catch
            {
                (vehicle.IsImpounded, vehicle.Status) = (impounded, status);
                throw;
            }
        }

        public static async Task MoveAsync(VehicleDto vehicle, ImpoundedAreaDto? area, IVehicleClient vehicles, string token)
        {
            var old = vehicle.Location;
            vehicle.Location = area;

            try
            {
                await vehicles.PutRequest(vehicle, token);
            }
            catch
            {
                vehicle.Location = old;
                throw;
            }
        }

        /// <summary>
        /// A vehicle is impounded on the day it is apprehended, and storage is charged from that day,
        /// so correcting one date has to correct the other.
        /// </summary>
        public static void MatchImpoundDate(CitationDto ticket)
        {
            if (ticket.VehicleDescription is { } vehicle && !string.IsNullOrEmpty(ticket.PlaceApprehended?.Date))
                vehicle.DateImpounded = ticket.PlaceApprehended.Date;
        }
    }
}
