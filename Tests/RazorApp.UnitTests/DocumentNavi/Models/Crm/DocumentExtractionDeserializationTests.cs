using System.Text.Json;
using DocumentNavi.Models.Crm;

namespace RazorApp.UnitTests.DocumentNavi.Models.Crm;

/// <summary>Regression coverage for the backend extraction wire contract (integer enums and nullable optional lists).</summary>
public sealed class DocumentExtractionDeserializationTests
{
    /// <summary>Backend payload with integer enum values and ProcessingSteps/Pages null must deserialize.</summary>
    [Fact]
    public void ExtractionPayload_WithIntegerEnumsAndNullOptionalLists_Deserializes()
    {
        const string json = """
            {
              "documentId": "e18d8efa-6807-40a0-b891-64ecc42bbb5f",
              "detectedType": 0,
              "approvalStatus": 0,
              "classificationOutcome": "Unknown",
              "classificationReasonCode": "CLASSIFICATION_UNCERTAIN",
              "isUnknownClassification": true,
              "isMixedClassification": false,
              "extractedAt": "2025-01-01T10:00:00",
              "fields": [
                { "fieldKey": "Vendor", "value": "Supplier", "group": 0 }
              ],
              "keyValues": [],
              "fieldDefinitions": [
                { "id": "6f1a9c2e-0d7b-4f3a-9d1e-2b3c4d5e6f70", "fieldKey": "Total", "labelKey": "Invoice.Total",
                  "group": 2, "sortOrder": 1, "isKeyField": true, "valueKind": 2, "isRequired": false, "isDeleted": false }
              ],
              "processingSteps": null,
              "pages": null,
              "hints": [
                { "severity": 1, "code": "Check", "args": { "count": "2" } }
              ]
            }
            """;

        var extraction = JsonSerializer.Deserialize<ReadDocumentExtractionDto>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        Assert.Null(extraction.ProcessingSteps);
        Assert.Null(extraction.Pages);
        Assert.Empty(extraction.KeyValues ?? []);
        Assert.Equal("Unknown", extraction.ClassificationOutcome);
        Assert.Equal("CLASSIFICATION_UNCERTAIN", extraction.ClassificationReasonCode);
        Assert.True(extraction.IsUnknownClassification);
        Assert.False(extraction.IsMixedClassification);
        Assert.Equal(DocumentFieldGroup.Parties, extraction.Fields[0].Group);
        var definition = Assert.Single(extraction.FieldDefinitions);
        Assert.Equal(DocumentFieldGroup.Amounts, definition.Group);
        Assert.Equal(DocumentFieldValueKind.Currency, definition.ValueKind);
    }

    /// <summary>Story 151 monetary candidate and exact field values deserialize without coercing currencies or authoritative totals.</summary>
    [Fact]
    public void ExtractionPayload_WithStory151MonetaryFields_Deserializes()
    {
        const string json = """
            {
              "documentId": "e18d8efa-6807-40a0-b891-64ecc42bbb5f",
              "detectedType": 1,
              "approvalStatus": 1,
              "extractedAt": "2025-01-01T10:00:00",
              "totalAmount": 5712.00,
              "currency": "EUR",
              "monetaryAggregateKind": 0,
              "accountingValueStatus": 1,
              "monetaryReasonCodes": ["monetary.extraction_candidate_only", "accounting.authoritative_value_unavailable"],
              "authoritativeTotalAmount": null,
              "authoritativeCurrency": null,
              "fields": [
                { "fieldKey": "InvoiceTotal", "value": "5.712,00 EUR", "normalizedValue": "5712.00|EUR", "monetaryAmount": 5712.00, "monetaryCurrency": "EUR" }
              ]
            }
            """;

        var extraction = JsonSerializer.Deserialize<ReadDocumentExtractionDto>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        Assert.Equal(5712.00m, extraction.TotalAmount);
        Assert.Equal("EUR", extraction.Currency);
        Assert.Equal(DocumentMonetaryAggregateKind.ExtractionCandidate, extraction.MonetaryAggregateKind);
        Assert.Equal(DocumentAccountingValueStatus.CandidateOnly, extraction.AccountingValueStatus);
        Assert.Null(extraction.AuthoritativeTotalAmount);
        Assert.Null(extraction.AuthoritativeCurrency);
        Assert.Contains("monetary.extraction_candidate_only", extraction.MonetaryReasonCodes);
        Assert.Equal(5712.00m, extraction.Fields[0].MonetaryAmount);
        Assert.Equal("EUR", extraction.Fields[0].MonetaryCurrency);
    }

    /// <summary>Backend processing steps must map integer stage and state values.</summary>
    [Fact]
    public void ProcessingStep_WithIntegerValues_Deserializes()
    {
        const string json = """
            { "id": "6f1a9c2e-0d7b-4f3a-9d1e-2b3c4d5e6f70", "documentId": "e18d8efa-6807-40a0-b891-64ecc42bbb5f",
              "step": 2, "state": 1, "startedAt": "2025-01-01T10:00:00", "attempt": 1 }
            """;

        var step = JsonSerializer.Deserialize<ReadDocumentProcessingStepDto>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        Assert.Equal(DocumentProcessingStep.Analysis, step.Step);
        Assert.Equal(DocumentProcessingStepState.Succeeded, step.State);
    }

    /// <summary>Numeric classification outcomes from backend enums map to stable wire tokens used by the UI.</summary>
    [Fact]
    public void ExtractionPayload_WithNumericClassificationOutcome_Deserializes()
    {
        const string json = """
            {
              "documentId": "e18d8efa-6807-40a0-b891-64ecc42bbb5f",
              "classificationOutcome": 2,
              "approvalStatus": 0,
              "detectedType": 0,
              "extractedAt": "2025-01-01T10:00:00",
              "fields": []
            }
            """;

        var extraction = JsonSerializer.Deserialize<ReadDocumentExtractionDto>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        Assert.Equal("Ambiguous", extraction.ClassificationOutcome);
    }

    /// <summary>Story 141 extraction run and field evidence metadata deserializes without breaking existing fields.</summary>
    [Fact]
    public void ExtractionPayload_WithStory141RunAndEvidenceFields_Deserializes()
    {
        const string json = """
            {
              "documentId": "e18d8efa-6807-40a0-b891-64ecc42bbb5f",
              "id": "11111111-2222-3333-4444-555555555555",
              "runNumber": 3,
              "previousExtractionId": "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
              "isCurrent": false,
              "isAccepted": true,
              "provider": "AzureDocumentIntelligence",
              "apiVersion": "2024-11-30",
              "deploymentName": "doc-intel-eu",
              "promptVersion": "prompt-v3",
              "schemaVersion": "schema-v2",
              "taxonomyVersion": "taxonomy-v5",
              "configurationVersion": "cfg-v7",
              "routingReason": "ROUTED_BY_ACCEPTED_CATEGORY",
              "sourceContentVersion": "content-v4",
              "providerResponseReference": "blob://provider/response/123",
              "providerResponseHash": "sha256:abcd",
              "providerResponseRetainUntil": "2027-01-01T00:00:00Z",
              "segmentId": "66666666-7777-8888-9999-000000000000",
              "segmentBoundaryVersionId": "12345678-1234-1234-1234-1234567890ab",
              "approvalStatus": 1,
              "detectedType": 1,
              "extractedAt": "2025-01-01T10:00:00",
              "fields": [
                {
                  "id": "6f1a9c2e-0d7b-4f3a-9d1e-2b3c4d5e6f70",
                  "fieldKey": "InvoiceNumber",
                  "value": "RE-123",
                  "typedValue": "RE-123",
                  "xmlPath": "/rsm:CrossIndustryInvoice/ram:ID",
                  "evidenceKind": "Extracted",
                  "evidenceInputPaths": ["Header.InvoiceNumber"],
                  "evidenceRule": null,
                  "spans": [
                    { "offset": 5, "length": 6 },
                    { "offset": 20, "length": 3 }
                  ]
                }
              ]
            }
            """;

        var extraction = JsonSerializer.Deserialize<ReadDocumentExtractionDto>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        Assert.Equal(3, extraction.RunNumber);
        Assert.False(extraction.IsCurrent);
        Assert.True(extraction.IsAccepted);
        Assert.Equal("AzureDocumentIntelligence", extraction.Provider);
        Assert.Equal("content-v4", extraction.SourceContentVersion);
        Assert.Equal(Guid.Parse("66666666-7777-8888-9999-000000000000"), extraction.SegmentId);

        var field = Assert.Single(extraction.Fields);
        Assert.Equal("RE-123", field.TypedValue);
        Assert.Equal("/rsm:CrossIndustryInvoice/ram:ID", field.XmlPath);
        Assert.Equal(DocumentFieldEvidenceKind.Extracted, field.EvidenceKind);
        Assert.Equal("Header.InvoiceNumber", Assert.Single(field.EvidenceInputPaths));
        Assert.Equal(2, field.Spans.Count);
        Assert.Equal(5, field.Spans[0].Offset);
        Assert.Equal(6, field.Spans[0].Length);
    }

    /// <summary>Extraction list rows keep readiness and monetary states distinguishable from missing values.</summary>
    [Fact]
    public void ExtractionListPayload_WithReadinessAndMonetaryStates_Deserializes()
    {
        const string json = """
            {
              "documentId": "e18d8efa-6807-40a0-b891-64ecc42bbb5f",
              "documentTitle": "Invoice 4711",
              "originalFileName": "invoice.pdf",
              "approvalStatus": 0,
              "detectedType": 1,
              "modelId": "layout",
              "extractedAt": "2025-01-01T10:00:00",
              "financialReadinessStatus": 1,
              "financialReadinessReasonCodes": ["documents.financial_readiness_required_fields_missing"],
              "totalAmount": null,
              "currency": null,
              "monetaryAggregateKind": 0,
              "accountingValueStatus": 0,
              "monetaryReasonCodes": ["accounting.authoritative_value_unavailable"],
              "authoritativeTotalAmount": null,
              "authoritativeCurrency": null
            }
            """;

        var row = JsonSerializer.Deserialize<ReadDocumentExtractionListDto>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        Assert.Equal(DocumentFinancialReadinessStatus.NotReady, row.FinancialReadinessStatus);
        Assert.Contains("documents.financial_readiness_required_fields_missing", row.FinancialReadinessReasonCodes);
        Assert.Null(row.TotalAmount);
        Assert.Null(row.Currency);
        Assert.Equal(DocumentMonetaryAggregateKind.ExtractionCandidate, row.MonetaryAggregateKind);
        Assert.Equal(DocumentAccountingValueStatus.Unavailable, row.AccountingValueStatus);
        Assert.Contains("accounting.authoritative_value_unavailable", row.MonetaryReasonCodes);
        Assert.Null(row.AuthoritativeTotalAmount);
        Assert.Null(row.AuthoritativeCurrency);
    }
}
