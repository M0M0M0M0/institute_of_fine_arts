using System.ComponentModel.DataAnnotations;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.ViewModels.Common;
using InstituteOfFineArts.Web.ViewModels.Invitations;

namespace InstituteOfFineArts.Web.ViewModels.Exhibitions;

/// <summary>One of the student's paintings that can go to exhibitions, with what the student allows (BR-55).</summary>
/// <param name="Id">submission.id</param>
/// <param name="Title">Painting title</param>
/// <param name="CompetitionTitle">Competition</param>
/// <param name="Rating">Rating of the painting</param>
/// <param name="Score">Jury average, 2 decimals (null for results graded before the jury)</param>
/// <param name="HasThumbnail">A thumbnail exists</param>
/// <param name="Offer">What the student allows</param>
/// <param name="OfferPrice">Asking price of an offer for sale</param>
public record MyOfferRowVm(long Id, string Title, string CompetitionTitle, Rating Rating, decimal? Score, bool HasThumbnail,
    ExhibitionOffer Offer, decimal? OfferPrice);

/// <summary>The student's choice for one painting: not offered, shown only, or for sale at a price (BR-55).</summary>
public class OfferFormVm
{
    /// <summary>Message when the choice is unknown.</summary>
    public const string ChoiceMessage = "Please choose what the staff may do with this painting";

    /// <summary>Painting (from the route).</summary>
    public long SubmissionId { get; set; }

    /// <summary>What the student allows.</summary>
    [Display(Name = "At exhibitions")]
    public ExhibitionOffer Offer { get; set; } = ExhibitionOffer.NONE;

    /// <summary>Asking price in USD when the painting is for sale (checked by the service).</summary>
    [Range(0.01d, 9999999999999999d, ErrorMessage = Services.Implementations.ExhibitionEntryRules.PriceMessage)]
    [Display(Name = "Asking price (USD)")]
    public decimal? OfferPrice { get; set; }
}

/// <summary>A painting of the pool: its student allows the staff to add it to exhibitions (BR-55).</summary>
public record PoolCandidateVm(long Id, string Title, string StudentName, string StudentCode, string CompetitionTitle, Rating Rating,
    bool HasThumbnail, decimal? Score, ExhibitionOffer Offer, decimal? OfferPrice);

/// <summary>Staff form "Add from the pool" of an upcoming exhibition: filters, one page of paintings, the chosen ones.</summary>
public class PoolFormVm
{
    /// <summary>Message when nothing is chosen.</summary>
    public const string SelectMessage = "Please choose at least one painting";

    /// <summary>Exhibition.</summary>
    public long ExhibitionId { get; set; }

    /// <summary>Chosen paintings.</summary>
    public List<long> SubmissionIds { get; set; } = [];

    /// <summary>Filter: part of the painting's title.</summary>
    public string? Painting { get; set; }

    /// <summary>Filter: part of the student's name or code.</summary>
    public string? Student { get; set; }

    /// <summary>Filter: competition of the painting.</summary>
    public long? CompetitionId { get; set; }

    /// <summary>Page of the list (kept when the form is shown again).</summary>
    public int Page { get; set; } = 1;

    // Display only
    public string ExhibitionName { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public IReadOnlyList<InvitationCompetitionOption> Competitions { get; set; } = [];
    public PagedResult<PoolCandidateVm> Candidates { get; set; } = new();
}
