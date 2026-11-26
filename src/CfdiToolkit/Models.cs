namespace CfdiToolkit;

public record Issuer(string Rfc, string Name, string TaxRegime);

public record Receiver(string Rfc, string Name, string PostalCode, string TaxRegime, string CfdiUse);

/// <summary>One invoice line. Amounts are pre-tax; VAT (IVA) is added by the builder.</summary>
public record LineItem(
    string ProductServiceKey,
    string UnitKey,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal VatRate = 0.16m);

public record InvoiceRequest(
    string Series,
    string Folio,
    DateTime IssuedAt,
    string IssuePostalCode,
    Issuer Issuer,
    Receiver Receiver,
    IReadOnlyList<LineItem> Items,
    string PaymentForm = "03",
    string PaymentMethod = "PUE",
    string Currency = "MXN");

public record StampResult(string Uuid, string StampedXml);
