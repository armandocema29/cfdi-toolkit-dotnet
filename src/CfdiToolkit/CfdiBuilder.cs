using System.Globalization;
using System.Xml.Linq;

namespace CfdiToolkit;

/// <summary>
/// Builds an UNSIGNED CFDI 4.0 "Ingreso" XML document. Seal, certificate and stamp are added later by a PAC.
/// </summary>
public static class CfdiBuilder
{
    public static readonly XNamespace Cfdi = "http://www.sat.gob.mx/cfd/4";
    private static readonly XNamespace Xsi = "http://www.w3.org/2001/XMLSchema-instance";

    public static decimal Round2(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string Money(decimal value) => value.ToString("F2", CultureInfo.InvariantCulture);
    private static string Rate(decimal value) => value.ToString("F6", CultureInfo.InvariantCulture);

    public static XDocument Build(InvoiceRequest request)
    {
        var errors = InvoiceValidator.Validate(request);
        if (errors.Count > 0)
            throw new ArgumentException("Invalid invoice: " + string.Join(" ", errors), nameof(request));

        var lines = request.Items.Select(item =>
        {
            var amount = Round2(item.Quantity * item.UnitPrice);
            var vat = Round2(amount * item.VatRate);
            return (item, amount, vat);
        }).ToList();

        var subtotal = lines.Sum(l => l.amount);
        var totalVat = lines.Sum(l => l.vat);

        var root = new XElement(Cfdi + "Comprobante",
            new XAttribute(XNamespace.Xmlns + "cfdi", Cfdi),
            new XAttribute(XNamespace.Xmlns + "xsi", Xsi),
            new XAttribute(Xsi + "schemaLocation",
                "http://www.sat.gob.mx/cfd/4 http://www.sat.gob.mx/sat/cfd/4/cfdv40.xsd"),
            new XAttribute("Version", "4.0"),
            new XAttribute("Serie", request.Series),
            new XAttribute("Folio", request.Folio),
            new XAttribute("Fecha", request.IssuedAt.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture)),
            new XAttribute("FormaPago", request.PaymentForm),
            new XAttribute("SubTotal", Money(subtotal)),
            new XAttribute("Moneda", request.Currency),
            new XAttribute("Total", Money(subtotal + totalVat)),
            new XAttribute("TipoDeComprobante", "I"),
            new XAttribute("Exportacion", "01"),
            new XAttribute("MetodoPago", request.PaymentMethod),
            new XAttribute("LugarExpedicion", request.IssuePostalCode),
            new XElement(Cfdi + "Emisor",
                new XAttribute("Rfc", request.Issuer.Rfc),
                new XAttribute("Nombre", request.Issuer.Name),
                new XAttribute("RegimenFiscal", request.Issuer.TaxRegime)),
            new XElement(Cfdi + "Receptor",
                new XAttribute("Rfc", request.Receiver.Rfc),
                new XAttribute("Nombre", request.Receiver.Name),
                new XAttribute("DomicilioFiscalReceptor", request.Receiver.PostalCode),
                new XAttribute("RegimenFiscalReceptor", request.Receiver.TaxRegime),
                new XAttribute("UsoCFDI", request.Receiver.CfdiUse)),
            new XElement(Cfdi + "Conceptos", lines.Select(l => BuildConcept(l.item, l.amount, l.vat))),
            new XElement(Cfdi + "Impuestos",
                new XAttribute("TotalImpuestosTrasladados", Money(totalVat)),
                new XElement(Cfdi + "Traslados", BuildTotalsByRate(lines))));

        return new XDocument(new XDeclaration("1.0", "utf-8", null), root);
    }

    private static XElement BuildConcept(LineItem item, decimal amount, decimal vat) =>
        new(Cfdi + "Concepto",
            new XAttribute("ClaveProdServ", item.ProductServiceKey),
            new XAttribute("Cantidad", item.Quantity.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("ClaveUnidad", item.UnitKey),
            new XAttribute("Descripcion", item.Description),
            new XAttribute("ValorUnitario", item.UnitPrice.ToString("F2", CultureInfo.InvariantCulture)),
            new XAttribute("Importe", Money(amount)),
            new XAttribute("ObjetoImp", "02"),
            new XElement(Cfdi + "Impuestos",
                new XElement(Cfdi + "Traslados",
                    new XElement(Cfdi + "Traslado",
                        new XAttribute("Base", Money(amount)),
                        new XAttribute("Impuesto", "002"),
                        new XAttribute("TipoFactor", "Tasa"),
                        new XAttribute("TasaOCuota", Rate(item.VatRate)),
                        new XAttribute("Importe", Money(vat))))));

    private static IEnumerable<XElement> BuildTotalsByRate(
        List<(LineItem item, decimal amount, decimal vat)> lines) =>
        lines.GroupBy(l => l.item.VatRate).Select(g =>
            new XElement(Cfdi + "Traslado",
                new XAttribute("Base", Money(g.Sum(l => l.amount))),
                new XAttribute("Impuesto", "002"),
                new XAttribute("TipoFactor", "Tasa"),
                new XAttribute("TasaOCuota", Rate(g.Key)),
                new XAttribute("Importe", Money(g.Sum(l => l.vat)))));
}
