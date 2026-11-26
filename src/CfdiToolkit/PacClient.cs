using System.Xml.Linq;

namespace CfdiToolkit;

/// <summary>
/// Abstraction over a PAC (authorized certification provider). A real implementation would sign the XML with
/// the issuer's certificate (CSD) and call the provider's stamping API.
/// </summary>
public interface IPacClient
{
    Task<StampResult> StampAsync(string unsignedXml, CancellationToken cancellationToken = default);
}

/// <summary>
/// Demo implementation: it does NOT sign or stamp anything. It adds a clearly fake stamp complement so the
/// rest of the pipeline (storage, PDF, e-mail) can be developed and tested without PAC credentials.
/// </summary>
public class FakePacClient(TimeProvider? clock = null) : IPacClient
{
    private static readonly XNamespace Tfd = "http://www.sat.gob.mx/TimbreFiscalDigital";
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    public Task<StampResult> StampAsync(string unsignedXml, CancellationToken cancellationToken = default)
    {
        var document = XDocument.Parse(unsignedXml);
        var uuid = Guid.NewGuid().ToString().ToUpperInvariant();

        var stamp = new XElement(CfdiBuilder.Cfdi + "Complemento",
            new XElement(Tfd + "TimbreFiscalDigital",
                new XAttribute(XNamespace.Xmlns + "tfd", Tfd),
                new XAttribute("Version", "1.1"),
                new XAttribute("UUID", uuid),
                new XAttribute("FechaTimbrado", _clock.GetUtcNow().UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss")),
                new XAttribute("SelloCFD", "DEMO-NOT-A-REAL-SEAL")));

        document.Root!.Add(stamp);
        return Task.FromResult(new StampResult(uuid, document.ToString()));
    }
}
