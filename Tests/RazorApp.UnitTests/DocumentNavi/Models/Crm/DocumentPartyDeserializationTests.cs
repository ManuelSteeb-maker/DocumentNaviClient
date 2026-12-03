using System.Text.Json;
using DocumentNavi.Models.Crm;

namespace RazorApp.UnitTests.DocumentNavi.Models.Crm;

/// <summary>Regression coverage for Story 147 document-party wire contracts.</summary>
public sealed class DocumentPartyDeserializationTests
{
    /// <summary>Party-match result payload with nested evidence and enum strings must deserialize.</summary>
    [Fact]
    public void PartyMatchesResult_WithEvidenceAndFlags_Deserializes()
    {
        const string json = """
            {
              "documentId": "e18d8efa-6807-40a0-b891-64ecc42bbb5f",
              "extractionId": "f47d36c2-bbc5-4b96-b2f1-66896f6e7eaf",
              "runNumber": 4,
              "sourceContentVersion": "v4",
              "rowVersion": "0b3f00f3-6ecf-46a2-bef2-64d38f490f8f",
              "matches": [
                {
                  "candidateId": "fb13d159-5570-4bd1-b6ec-a19a7f595750",
                  "role": "Issuer",
                  "customerId": "7f3b0172-f8f0-4dc0-89d8-f816f7a568a3",
                  "customerDisplayName": "Bocholt",
                  "status": "Proposed",
                  "explanationCode": "MATCH_BY_TAXID",
                  "hasDuplicateEvidence": false,
                  "hasConflictingIdentifiers": true,
                  "evidence": [
                    {
                      "fieldId": "4e29acb9-b613-4cb4-a2f3-c7f7fd8d8adf",
                      "fieldPath": "Parties[0].TaxId",
                      "identifierKind": "TaxId",
                      "rawValue": "DE 123",
                      "normalizedValue": "DE123"
                    }
                  ]
                }
              ],
              "newCustomerProposals": [
                {
                  "candidateId": "f95e93ee-7ac1-4c43-aaad-e3c1df2d7a01",
                  "role": "Supplier",
                  "status": "Proposed",
                  "explanationCode": "NO_EXISTING_CUSTOMER",
                  "title": "Mr",
                  "familyName": "Steeb",
                  "givenName": "Manuel",
                  "companyName": "Steeb GmbH",
                  "iban": "DE44500105175407324931",
                  "vatId": "DE123",
                  "evidence": [
                    {
                      "fieldId": "9e29acb9-b613-4cb4-a2f3-c7f7fd8d8adf",
                      "fieldPath": "Parties[0].Name",
                      "identifierKind": "Name",
                      "rawValue": "Steeb GmbH",
                      "normalizedValue": "STEEB GMBH"
                    }
                  ]
                }
              ]
            }
            """;

        var result = JsonSerializer.Deserialize<ReadDocumentPartyMatchesResultDto>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        Assert.Equal(4, result.RunNumber);
        var match = Assert.Single(result.Matches);
        Assert.Equal(DocumentPartyRole.Issuer, match.Role);
        Assert.Equal(DocumentPartyMatchStatus.Proposed, match.Status);
        Assert.True(match.HasConflictingIdentifiers);
        var evidence = Assert.Single(match.Evidence);
        Assert.Equal(DocumentPartyIdentifierKind.TaxId, evidence.IdentifierKind);
        Assert.Equal("Parties[0].TaxId", evidence.FieldPath);
        Assert.Equal("DE123", evidence.NormalizedValue);
        var proposal = Assert.Single(result.NewCustomerProposals);
        Assert.Equal("Steeb", proposal.FamilyName);
        Assert.Equal(DocumentPartyRole.Supplier, proposal.Role);
        Assert.Equal(DocumentPartyIdentifierKind.Name, Assert.Single(proposal.Evidence).IdentifierKind);
    }

    /// <summary>Numeric identifier kinds from backend enums must map to expected evidence kinds.</summary>
    [Fact]
    public void PartyMatchesResult_WithNumericIdentifierKinds_Deserializes()
    {
        const string json = """
            {
              "documentId": "e18d8efa-6807-40a0-b891-64ecc42bbb5f",
              "extractionId": "f47d36c2-bbc5-4b96-b2f1-66896f6e7eaf",
              "runNumber": 1,
              "sourceContentVersion": "v1",
              "rowVersion": "0b3f00f3-6ecf-46a2-bef2-64d38f490f8f",
              "matches": [
                {
                  "candidateId": "fb13d159-5570-4bd1-b6ec-a19a7f595750",
                  "role": 2,
                  "customerId": "7f3b0172-f8f0-4dc0-89d8-f816f7a568a3",
                  "customerDisplayName": "Bocholt",
                  "status": 0,
                  "explanationCode": "documents.party_match.duplicate_evidence",
                  "hasDuplicateEvidence": true,
                  "hasConflictingIdentifiers": false,
                  "evidence": [
                    { "fieldId": "4e29acb9-b613-4cb4-a2f3-c7f7fd8d8adf", "fieldPath": "CustomerName", "identifierKind": 1, "rawValue": "Steeb", "normalizedValue": "STEEB" },
                    { "fieldId": "5e29acb9-b613-4cb4-a2f3-c7f7fd8d8adf", "fieldPath": "CustomerIban", "identifierKind": 2, "rawValue": "DE44...", "normalizedValue": "DE4450" },
                    { "fieldId": "6e29acb9-b613-4cb4-a2f3-c7f7fd8d8adf", "fieldPath": "CustomerVatId", "identifierKind": 3, "rawValue": "DE999", "normalizedValue": "DE999" }
                  ]
                }
              ]
            }
            """;

        var result = JsonSerializer.Deserialize<ReadDocumentPartyMatchesResultDto>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        var evidence = Assert.Single(result.Matches).Evidence;
        Assert.Equal(DocumentPartyIdentifierKind.Name, evidence[0].IdentifierKind);
        Assert.Equal(DocumentPartyIdentifierKind.Iban, evidence[1].IdentifierKind);
        Assert.Equal(DocumentPartyIdentifierKind.VatId, evidence[2].IdentifierKind);
    }

    /// <summary>Party decision payload serializes numeric enum values for backend model binding.</summary>
    [Fact]
    public void PartyDecisionRequest_SerializesDecisionAsNumber()
    {
        var request = new ReviewDocumentPartyMatchDecisionDto
        {
            CandidateId = Guid.Parse("fb13d159-5570-4bd1-b6ec-a19a7f595750"),
            Decision = DocumentPartyMatchDecision.Confirm,
            RowVersion = "0b3f00f3-6ecf-46a2-bef2-64d38f490f8f"
        };

        var json = JsonSerializer.Serialize(request, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Contains("\"decision\":1", json);
        Assert.Contains("\"rowVersion\":\"0b3f00f3-6ecf-46a2-bef2-64d38f490f8f\"", json);
    }

    /// <summary>New customer acceptance payload serializes the backend-compatible request body.</summary>
    [Fact]
    public void CreatePartyCustomerRequest_SerializesExpectedProperties()
    {
        var request = new CreateDocumentPartyCustomerDto
        {
            CandidateId = Guid.Parse("fb13d159-5570-4bd1-b6ec-a19a7f595750"),
            RowVersion = "row-v1",
            CustomerNumber = 101,
            Title = "Ms",
            FamilyName = "Doe",
            GivenName = "Jane",
            CompanyName = "Doe Consulting",
            Description = "Created during optional workflow review",
            PaymodeId = "paymode-1",
            LimitId = "limit-1",
            Iban = "DE44500105175407324931",
            VatId = "DE999"
        };

        var json = JsonSerializer.Serialize(request, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Contains("\"candidateId\":\"fb13d159-5570-4bd1-b6ec-a19a7f595750\"", json);
        Assert.Contains("\"rowVersion\":\"row-v1\"", json);
        Assert.Contains("\"customerNumber\":101", json);
        Assert.Contains("\"paymodeId\":\"paymode-1\"", json);
        Assert.Contains("\"limitId\":\"limit-1\"", json);
    }

    /// <summary>Review-history events must accept Story 147 party decision event types.</summary>
    [Fact]
    public void ReviewHistory_WithPartyMatchEventType_Deserializes()
    {
        const string json = """
            {
              "id": "fb13d159-5570-4bd1-b6ec-a19a7f595750",
              "extractionId": "f47d36c2-bbc5-4b96-b2f1-66896f6e7eaf",
              "eventType": "PartyMatchConfirmed",
              "at": "2025-01-01T10:00:00Z"
            }
            """;

        var entry = JsonSerializer.Deserialize<ReadDocumentExtractionReviewEventDto>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        Assert.Equal(DocumentExtractionReviewEventType.PartyMatchConfirmed, entry.EventType);
    }
}
