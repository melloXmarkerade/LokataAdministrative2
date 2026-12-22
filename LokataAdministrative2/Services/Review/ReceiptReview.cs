using LokataAdministrative2.Models;
using LokataAdministrative2.Models.Users;

namespace LokataAdministrative2.Services.Review
{
    /// <summary>Why a receipt can't be approved yet, in the order the reasons are checked.</summary>
    public enum ApproveBlock { None, TicketMissing, NoFile, DocumentsMissing, DocumentsNotApproved }

    /// <summary>The rules for reviewing a driver's payment receipt.</summary>
    public static class ReceiptReview
    {
        public static ApproveBlock CheckApprove(FileRequirement? receipt, CitationDto? ticket, UserRequirement? documents)
        {
            if (ticket?.VehicleDescription is null)
                return ApproveBlock.TicketMissing;

            if (string.IsNullOrEmpty(receipt?.FileUrl))
                return ApproveBlock.NoFile;

            if (!ticket.VehicleDescription.IsImpounded)
                return ApproveBlock.None;

            if (documents?.Id is null || documents.Requirements is null || documents.Requirements.Count == 0)
                return ApproveBlock.DocumentsMissing;

            return documents.Requirements.All(r => r.IsApproved) ? ApproveBlock.None : ApproveBlock.DocumentsNotApproved;
        }

        /// <summary>A ticket with an impounded vehicle settles when the vehicle is claimed, not here.</summary>
        public static bool SettlesTicket(FileRequirement? receipt, CitationDto? ticket)
            => receipt is { IsApproved: true } && ticket?.VehicleDescription is { IsImpounded: false };

        /// <summary>Reviews are made on a copy, so closing without sending changes nothing.</summary>
        public static UserReceipt Copy(UserReceipt source) => new()
        {
            Id = source.Id,
            TctNo = source.TctNo,
            LicenseNo = source.LicenseNo,
            Email = source.Email,
            DateSubmitted = source.DateSubmitted,
            Receipt = source.Receipt is null ? null : new FileRequirement
            {
                FileName = source.Receipt.FileName,
                FileUrl = source.Receipt.FileUrl,
                IsApproved = source.Receipt.IsApproved,
                IsDeclined = source.Receipt.IsDeclined
            }
        };
    }
}
