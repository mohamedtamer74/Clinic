namespace Clinic.Application.Records;

public record PhoneNumber
(
    [property: Required(ErrorMessage = Errors.RequiredField)]
    [property: Display(Name = DisplayNames.PhoneNumber)]
    [property: RegularExpression(RegexPatterns.MobileNumber, ErrorMessage = Errors.InvalidMobileNumber)]
    string Value
);
