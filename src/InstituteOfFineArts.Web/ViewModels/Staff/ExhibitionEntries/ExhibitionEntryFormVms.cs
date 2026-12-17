using System.ComponentModel.DataAnnotations;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Implementations;

namespace InstituteOfFineArts.Web.ViewModels.Staff.ExhibitionEntries;

/// <summary>A customer in the buyer dropdown of the sale form.</summary>
/// <param name="Id">Customer id</param>
/// <param name="FullName">Full name</param>
/// <param name="Phone">Phone number</param>
/// <param name="Email">Email</param>
public record EntryCustomerOptionVm(long Id, string FullName, string? Phone, string? Email);

/// <summary>Reject a pending proposal (F-M09-05, UC-07 3a): the reason is required and shown to the student.</summary>
public class RejectFormVm
{
    /// <summary>Message when the reason is missing.</summary>
    public const string ReasonRequiredMessage = "Please enter the reason for rejecting";

    /// <summary>Reason for rejecting (stored in RejectReason).</summary>
    [Required(ErrorMessage = ReasonRequiredMessage)]
    [StringLength(500, ErrorMessage = "The reason must be at most 500 characters")]
    [Display(Name = "Reason for rejecting")]
    public string? Reason { get; set; }
}

/// <summary>
/// Record the sale of an accepted painting (F-M09-06, BR-44, US-13 AC3, TC-M09-05/06): sold price &gt; 0
/// (default = asking price), sale date within the exhibition dates and not in the future, customer required.
/// </summary>
public class SoldFormVm
{
    /// <summary>Message when the sold price is missing (TC-M09-06).</summary>
    public const string PriceRequiredMessage = "Please enter the sold price";

    /// <summary>Message when the sold price is 0 or negative (BR-44).</summary>
    public const string PriceMessage = "Sold price must be greater than 0 (USD)";

    /// <summary>Message when the sale date is missing.</summary>
    public const string DateRequiredMessage = "Please enter the sale date";

    /// <summary>Message when no customer is chosen (US-13 AC3, TC-M09-06).</summary>
    public const string CustomerRequiredMessage = "Please choose the customer who bought the painting";

    /// <summary>Price the customer paid.</summary>
    [Required(ErrorMessage = PriceRequiredMessage)]
    [Range(0.01d, 9999999999999999d, ErrorMessage = PriceMessage)]
    [Display(Name = "Sold price (USD)")]
    public decimal? SoldPrice { get; set; }

    /// <summary>Sale date.</summary>
    [Required(ErrorMessage = DateRequiredMessage)]
    [DataType(DataType.Date)]
    [Display(Name = "Sale date")]
    public DateOnly? SoldDate { get; set; }

    /// <summary>Buyer (customer table).</summary>
    [Required(ErrorMessage = CustomerRequiredMessage)]
    [Display(Name = "Customer")]
    public long? CustomerId { get; set; }
}

/// <summary>
/// Record the payment of the sale money to the student (F-M09-08, BR-45, US-13 AC4, TC-M09-07/08): only for a SOLD
/// painting; the amount is the full sale price; payment date on or after the sale date and not in the future.
/// </summary>
public class PaidFormVm
{
    /// <summary>Message when the amount is missing.</summary>
    public const string AmountRequiredMessage = "Please enter the amount paid to the student";

    /// <summary>Message when the amount is 0 or negative.</summary>
    public const string AmountMessage = "The amount paid must be greater than 0 (USD)";

    /// <summary>Message when the payment date is missing.</summary>
    public const string DateRequiredMessage = "Please enter the payment date";

    /// <summary>Amount paid to the student (default = sold price, BR-45).</summary>
    [Required(ErrorMessage = AmountRequiredMessage)]
    [Range(0.01d, 9999999999999999d, ErrorMessage = AmountMessage)]
    [Display(Name = "Amount paid (USD)")]
    public decimal? PaidAmount { get; set; }

    /// <summary>Payment date.</summary>
    [Required(ErrorMessage = DateRequiredMessage)]
    [DataType(DataType.Date)]
    [Display(Name = "Payment date")]
    public DateOnly? PaidDate { get; set; }
}
