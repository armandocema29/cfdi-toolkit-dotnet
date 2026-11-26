using System.Text.RegularExpressions;

namespace CfdiToolkit;

/// <summary>Pre-flight checks that catch the most common rejections before sending to a PAC.</summary>
public static partial class InvoiceValidator
{
    [GeneratedRegex(@"^[A-ZÑ&]{3,4}\d{6}[A-Z\d]{3}$")]
    private static partial Regex RfcPattern();

    [GeneratedRegex(@"^\d{5}$")]
    private static partial Regex PostalCodePattern();

    public static bool IsValidRfc(string? rfc) => rfc is not null && RfcPattern().IsMatch(rfc);

    public static IReadOnlyList<string> Validate(InvoiceRequest request)
    {
        var errors = new List<string>();

        if (!IsValidRfc(request.Issuer.Rfc)) errors.Add($"Issuer RFC '{request.Issuer.Rfc}' has an invalid format.");
        if (!IsValidRfc(request.Receiver.Rfc)) errors.Add($"Receiver RFC '{request.Receiver.Rfc}' has an invalid format.");
        if (!PostalCodePattern().IsMatch(request.IssuePostalCode)) errors.Add("Issue postal code must have 5 digits.");
        if (!PostalCodePattern().IsMatch(request.Receiver.PostalCode)) errors.Add("Receiver postal code must have 5 digits.");
        if (string.IsNullOrWhiteSpace(request.Receiver.CfdiUse)) errors.Add("Receiver CFDI use is required.");
        if (request.Series.Length > 25) errors.Add("Series cannot exceed 25 characters.");
        if (request.Folio.Length > 40) errors.Add("Folio cannot exceed 40 characters.");

        if (request.Items.Count == 0)
            errors.Add("The invoice needs at least one line item.");

        for (var i = 0; i < request.Items.Count; i++)
        {
            var item = request.Items[i];
            if (item.Quantity <= 0) errors.Add($"Line {i + 1}: quantity must be greater than zero.");
            if (item.UnitPrice < 0) errors.Add($"Line {i + 1}: unit price cannot be negative.");
            if (string.IsNullOrWhiteSpace(item.Description)) errors.Add($"Line {i + 1}: description is required.");
        }

        return errors;
    }
}
