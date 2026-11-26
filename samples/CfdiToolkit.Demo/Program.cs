using CfdiToolkit;

var request = new InvoiceRequest(
    Series: "A",
    Folio: "1001",
    IssuedAt: DateTime.Now,
    IssuePostalCode: "37800",
    Issuer: new Issuer("EKU9003173C9", "ESCUELA KEMPER URGATE", "601"),
    Receiver: new Receiver("XAXX010101000", "PUBLICO EN GENERAL", "37800", "616", "S01"),
    Items:
    [
        new LineItem("81111500", "E48", "Software development service", 10, 850m),
        new LineItem("81111508", "E48", "Application support (monthly)", 1, 3200m)
    ]);

var errors = InvoiceValidator.Validate(request);
if (errors.Count > 0)
{
    Console.WriteLine("Validation errors:");
    errors.ToList().ForEach(e => Console.WriteLine($" - {e}"));
    return;
}

var unsigned = CfdiBuilder.Build(request).ToString();
Console.WriteLine("=== Unsigned CFDI 4.0 ===");
Console.WriteLine(unsigned);

var stamped = await new FakePacClient().StampAsync(unsigned);
Console.WriteLine();
Console.WriteLine($"=== Demo stamp (NOT a real one) — UUID {stamped.Uuid} ===");
