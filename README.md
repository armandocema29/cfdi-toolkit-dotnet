# CFDI Toolkit (.NET 8)

A small library that builds and validates **unsigned CFDI 4.0 "Ingreso"** invoices (Mexican e-invoicing) and shows
where a PAC (authorized certification provider) fits in the flow.

![CI](https://github.com/armandocema29/cfdi-toolkit-dotnet/actions/workflows/ci.yml/badge.svg)

> **Scope and honesty note.** This is a learning/demo project. It does **not** sign invoices, does **not** use
> real certificates (CSD) and does **not** stamp anything. `FakePacClient` only adds a clearly fake stamp
> complement. Use fictional or SAT test data only. Do not use it as-is to issue real invoices.

## What it does

- **`CfdiBuilder`** — creates the CFDI 4.0 XML (`Comprobante`, `Emisor`, `Receptor`, `Conceptos`, `Impuestos`)
  with per-line VAT (IVA) calculation, `AwayFromZero` rounding to 2 decimals, totals grouped by tax rate, and
  invariant-culture number formatting.
- **`InvoiceValidator`** — pre-flight checks that avoid common PAC rejections: RFC format, postal codes,
  series/folio length, line quantities and prices, required CFDI use. It reports **all** problems at once.
- **`IPacClient` / `FakePacClient`** — the seam where a real provider integration goes (sign with the issuer's
  certificate, call the PAC's stamping API, store the UUID).

## Why this design

| Decision | Reason |
|---|---|
| Validate before building | Failing locally is faster and cheaper than a rejected stamp. |
| Per-line rounding, then sum | Matches how the authority checks that `Total = SubTotal + taxes`. |
| `IPacClient` interface | PAC providers differ; the domain code should not. Easy to swap and to fake in tests. |
| `XDocument` instead of string concatenation | Correct escaping and namespaces for free. |
| Invariant culture for numbers | A server with a different locale must never write `1.160,00`. |

## Quick start

```bash
dotnet test
dotnet run --project samples/CfdiToolkit.Demo
```

```csharp
var request = new InvoiceRequest(
    Series: "A", Folio: "1001", IssuedAt: DateTime.Now, IssuePostalCode: "37800",
    Issuer:   new Issuer("EKU9003173C9", "ESCUELA KEMPER URGATE", "601"),
    Receiver: new Receiver("XAXX010101000", "PUBLICO EN GENERAL", "37800", "616", "S01"),
    Items: [ new LineItem("81111500", "E48", "Software development service", 10, 850m) ]);

var errors = InvoiceValidator.Validate(request);
var xml = CfdiBuilder.Build(request).ToString();
var stamped = await new FakePacClient().StampAsync(xml);   // swap for a real IPacClient
```

## Tests

12 tests cover totals and VAT, rounding, CFDI 4.0 structure, grouping by tax rate, RFC format, multi-error
validation, and the PAC abstraction.

## Not implemented (on purpose)

Digital seal (`Sello`) and certificate fields, the original-string XSLT, tax withholdings, payment and payroll
complements, cancellation, and a real PAC client. These are the natural next steps.
