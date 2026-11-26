using System.Xml.Linq;

namespace CfdiToolkit.Tests;

public class CfdiTests
{
    // Fictional test data: generic RFCs published by the tax authority for testing.
    private static InvoiceRequest Sample(params LineItem[] items) => new(
        Series: "A",
        Folio: "1001",
        IssuedAt: new DateTime(2026, 3, 10, 9, 30, 0),
        IssuePostalCode: "37800",
        Issuer: new Issuer("EKU9003173C9", "ESCUELA KEMPER URGATE", "601"),
        Receiver: new Receiver("XAXX010101000", "PUBLICO EN GENERAL", "37800", "616", "S01"),
        Items: items.Length > 0 ? items : [new LineItem("81111500", "E48", "Software development service", 1, 1000m)]);

    private static readonly XNamespace Cfdi = CfdiBuilder.Cfdi;

    [Fact]
    public void Build_ComputesSubtotalVatAndTotal()
    {
        var xml = CfdiBuilder.Build(Sample(new LineItem("81111500", "E48", "Consulting", 2, 500m)));
        var root = xml.Root!;

        Assert.Equal("1000.00", root.Attribute("SubTotal")!.Value);
        Assert.Equal("160.00", root.Element(Cfdi + "Impuestos")!.Attribute("TotalImpuestosTrasladados")!.Value);
        Assert.Equal("1160.00", root.Attribute("Total")!.Value);
    }

    [Fact]
    public void Build_RoundsEachLineAwayFromZero()
    {
        // 3 x 33.33 = 99.99 ; 16% of 99.99 = 15.9984 -> 16.00
        var xml = CfdiBuilder.Build(Sample(new LineItem("81111500", "E48", "Item", 3, 33.33m)));
        var concept = xml.Root!.Element(Cfdi + "Conceptos")!.Element(Cfdi + "Concepto")!;
        var transfer = concept.Descendants(Cfdi + "Traslado").Single();

        Assert.Equal("99.99", concept.Attribute("Importe")!.Value);
        Assert.Equal("16.00", transfer.Attribute("Importe")!.Value);
        Assert.Equal("115.99", xml.Root!.Attribute("Total")!.Value);
    }

    [Fact]
    public void Build_UsesCfdi40StructureAndInvariantNumbers()
    {
        var root = CfdiBuilder.Build(Sample()).Root!;

        Assert.Equal("4.0", root.Attribute("Version")!.Value);
        Assert.Equal("I", root.Attribute("TipoDeComprobante")!.Value);
        Assert.Equal("2026-03-10T09:30:00", root.Attribute("Fecha")!.Value);
        Assert.Equal("0.160000", root.Descendants(Cfdi + "Traslado").First().Attribute("TasaOCuota")!.Value);
        Assert.Equal("S01", root.Element(Cfdi + "Receptor")!.Attribute("UsoCFDI")!.Value);
    }

    [Fact]
    public void Build_GroupsTotalTaxesByRate()
    {
        var xml = CfdiBuilder.Build(Sample(
            new LineItem("81111500", "E48", "Standard VAT", 1, 100m),
            new LineItem("81111500", "E48", "Zero rate", 1, 100m, 0m)));

        var totals = xml.Root!.Element(Cfdi + "Impuestos")!.Element(Cfdi + "Traslados")!.Elements().ToList();

        Assert.Equal(2, totals.Count);
        Assert.Equal("216.00", xml.Root!.Attribute("Total")!.Value);
    }

    [Theory]
    [InlineData("XAXX010101000", true)]
    [InlineData("EKU9003173C9", true)]
    [InlineData("xaxx010101000", false)]
    [InlineData("XAXX0101", false)]
    [InlineData("", false)]
    public void IsValidRfc_ChecksFormat(string rfc, bool expected)
    {
        Assert.Equal(expected, InvoiceValidator.IsValidRfc(rfc));
    }

    [Fact]
    public void Validate_ReportsAllProblemsAtOnce()
    {
        var bad = Sample() with
        {
            IssuePostalCode = "123",
            Issuer = new Issuer("BAD", "Nobody", "601"),
            Items = [new LineItem("81111500", "E48", "", 0, -5m)]
        };

        var errors = InvoiceValidator.Validate(bad);

        Assert.Contains(errors, e => e.Contains("Issuer RFC"));
        Assert.Contains(errors, e => e.Contains("postal code"));
        Assert.Contains(errors, e => e.Contains("quantity"));
        Assert.Contains(errors, e => e.Contains("unit price"));
        Assert.Contains(errors, e => e.Contains("description"));
    }

    [Fact]
    public void Build_WithNoItems_Throws()
    {
        var empty = Sample() with { Items = [] };

        Assert.Throws<ArgumentException>(() => CfdiBuilder.Build(empty));
    }

    [Fact]
    public async Task FakePac_AddsStampComplementAndKeepsInvoiceData()
    {
        var unsigned = CfdiBuilder.Build(Sample()).ToString();

        var result = await new FakePacClient().StampAsync(unsigned);
        var stamped = XDocument.Parse(result.StampedXml);

        Assert.True(Guid.TryParse(result.Uuid, out _));
        Assert.Contains("TimbreFiscalDigital", result.StampedXml);
        Assert.Equal("1160.00", stamped.Root!.Attribute("Total")!.Value);
    }
}
