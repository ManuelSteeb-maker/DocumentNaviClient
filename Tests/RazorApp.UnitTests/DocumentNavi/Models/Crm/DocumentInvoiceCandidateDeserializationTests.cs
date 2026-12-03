using System.Text.Json;
using DocumentNavi.Models.Crm;

namespace RazorApp.UnitTests.DocumentNavi.Models.Crm;

/// <summary>Regression coverage for Story 148 invoice-candidate wire contracts.</summary>
public sealed class DocumentInvoiceCandidateDeserializationTests
{
    /// <summary>Invoice candidate payload with nested lines, tax breakdowns and lineage must deserialize.</summary>
    [Fact]
    public void InvoiceCandidatePayload_WithNestedCollections_Deserializes()
    {
        const string json = """
            {
              "id": "50dd3088-3f56-4f7f-aae8-7f8a29f13265",
              "documentId": "47dfffcc-f97a-4728-8b90-729b27c66f89",
              "extractionId": "42e87d96-a327-4d90-9f52-e2d104ac5d2d",
              "sourceRunNumber": 7,
              "sourceContentVersion": "v3",
              "kind": "Incoming",
              "status": "Pending",
              "invoiceNumber": "RE-2026-001",
              "invoiceDate": "2026-01-10",
              "dueDate": "2026-01-24",
              "currency": "EUR",
              "netAmount": 100.00,
              "taxAmount": 19.00,
              "grossAmount": 119.00,
              "issuerName": "Supplier GmbH",
              "recipientName": "Steeb Consulting",
              "reasonCodes": ["invoice_tax_breakdown_missing"],
              "requiresSourceReconciliation": true,
              "rowVersion": "cf39b8bc-3d5b-46ff-bae4-266d2d6d1c2a",
              "lines": [
                {
                  "id": "1d37f681-a418-4969-a39f-c6aa8ffcb4a6",
                  "position": 1,
                  "description": "Service",
                  "quantity": 1,
                  "unitPrice": 100.00,
                  "netAmount": 100.00,
                  "taxAmount": 19.00,
                  "grossAmount": 119.00,
                  "taxRatePercent": 19.0,
                  "taxSemantics": "Taxable"
                }
              ],
              "taxBreakdowns": [
                {
                  "id": "f79f6b3f-f19f-4df3-b4f3-d05704152768",
                  "category": "standard",
                  "taxRatePercent": 19.0,
                  "netAmount": 100.00,
                  "taxAmount": 19.00,
                  "grossAmount": 119.00,
                  "taxSemantics": "Taxable"
                }
              ],
              "fieldLineage": [
                {
                  "fieldPath": "InvoiceNumber",
                  "typedValue": "RE-2026-001",
                  "extractionFieldId": "8c6d5ab4-a030-4341-9bc5-0fcb7c2a6c9f",
                  "sourcePath": "Header.InvoiceNumber",
                  "xmlPath": "/Invoice/cbc:ID",
                  "evidenceKind": "Extracted",
                  "lineageKind": "Direct",
                  "ruleOrDecision": "ocr",
                  "spansJson": "[{\"offset\":10,\"length\":11}]",
                  "spanOffset": 10,
                  "spanLength": 11
                }
              ]
            }
            """;

        var candidate = JsonSerializer.Deserialize<ReadDocumentInvoiceCandidateDto>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        Assert.Equal(DocumentInvoiceKind.Incoming, candidate.Kind);
        Assert.Equal(DocumentInvoiceCandidateStatus.Pending, candidate.Status);
        Assert.True(candidate.RequiresSourceReconciliation);
        Assert.Equal("invoice_tax_breakdown_missing", Assert.Single(candidate.ReasonCodes));
        Assert.Equal(7, candidate.SourceRunNumber);
        Assert.Equal("v3", candidate.SourceContentVersion);

        var line = Assert.Single(candidate.Lines);
        Assert.Equal(1, line.Position);
        Assert.Equal(DocumentInvoiceTaxSemantics.Taxable, line.TaxSemantics);

        var bucket = Assert.Single(candidate.TaxBreakdowns);
        Assert.Equal(19m, bucket.TaxRatePercent);
        Assert.Equal(DocumentInvoiceTaxSemantics.Taxable, bucket.TaxSemantics);

        var lineage = Assert.Single(candidate.FieldLineage);
        Assert.Equal("InvoiceNumber", lineage.FieldPath);
        Assert.Equal(DocumentFieldEvidenceKind.Extracted, lineage.EvidenceKind);
        Assert.Equal(DocumentInvoiceCandidateLineageKind.Direct, lineage.LineageKind);
    }

    /// <summary>Numeric enum payloads remain compatible for invoice kind and status values.</summary>
    [Fact]
    public void InvoiceCandidatePayload_WithNumericEnums_Deserializes()
    {
        const string json = """
            {
              "id": "50dd3088-3f56-4f7f-aae8-7f8a29f13265",
              "documentId": "47dfffcc-f97a-4728-8b90-729b27c66f89",
              "kind": 2,
              "status": 1,
              "rowVersion": "cf39b8bc-3d5b-46ff-bae4-266d2d6d1c2a"
            }
            """;

        var candidate = JsonSerializer.Deserialize<ReadDocumentInvoiceCandidateDto>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        Assert.Equal(DocumentInvoiceKind.Outgoing, candidate.Kind);
        Assert.Equal(DocumentInvoiceCandidateStatus.Validated, candidate.Status);
    }
}
