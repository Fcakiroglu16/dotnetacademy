using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;

namespace AsyncValidation;

// Property rule that needs a lookup: one booking per email address.
public sealed class NotBookedYetAttribute : AsyncValidationAttribute
{
    // The sync path cannot answer this rule, so it refuses instead of passing silently.
    protected override ValidationResult? IsValid(object? value, ValidationContext context)
        => throw new NotSupportedException("NotBookedYet only runs asynchronously.");

    protected override async Task<ValidationResult?> IsValidAsync(
        object? value, ValidationContext context, CancellationToken cancellationToken)
    {
        if (value is not string email || email.Length == 0)
            return ValidationResult.Success; // [Required] reports empty values

        var store = context.GetRequiredService<WorkshopStore>();
        return await store.HasBookingAsync(email, cancellationToken)
            ? new ValidationResult($"{email} already has a booking.", [context.MemberName!])
            : ValidationResult.Success;
    }
}

public sealed class BookSeat : IAsyncValidatableObject
{
    [Required, EmailAddress, NotBookedYet]
    public string? Email { get; set; }

    [Required]
    public string? WorkshopCode { get; set; }

    [Range(1, 4)]
    public int Seats { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
        => throw new NotSupportedException("BookSeat only validates asynchronously.");

    // Object rule: needs WorkshopCode and Seats together, plus a lookup.
    public async IAsyncEnumerable<ValidationResult> ValidateAsync(
        ValidationContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var store = context.GetRequiredService<WorkshopStore>();
        var (workshop, taken) = await store.GetWorkshopAsync(WorkshopCode!, cancellationToken);

        if (workshop is null)
        {
            yield return new ValidationResult($"Workshop {WorkshopCode} does not exist.", [nameof(WorkshopCode)]);
            yield break;
        }

        if (!workshop.IsOpen)
            yield return new ValidationResult($"Workshop {WorkshopCode} is closed.", [nameof(WorkshopCode)]);

        var free = workshop.Capacity - taken;
        if (Seats > free)
            yield return new ValidationResult($"Only {free} seat(s) left.", [nameof(Seats)]);
    }
}
