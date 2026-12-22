using LokataAdministrative2.Models.Users;

namespace LokataAdministrative2.Services.Review
{
    /// <summary>The rules for reviewing the documents a driver submitted for one ticket.</summary>
    public static class DocumentReview
    {
        /// <summary>Reviews are made on a copy, so closing without sending changes nothing.</summary>
        public static UserRequirement Copy(UserRequirement source) => new()
        {
            Id = source.Id,
            TctNo = source.TctNo,
            LicenseNo = source.LicenseNo,
            Email = source.Email,
            DateSubmitted = source.DateSubmitted,
            Requirements = source.Requirements?.Select(file => new FileRequirement
            {
                FileName = file.FileName,
                FileUrl = file.FileUrl,
                IsApproved = file.IsApproved,
                IsDeclined = file.IsDeclined
            }).ToList()
        };

        public static bool CanSend(UserRequirement review)
            => review.Requirements?.Any(file => file.IsApproved || file.IsDeclined) ?? false;
    }
}
