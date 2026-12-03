using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DocumentNavi.Models.Crm.DocumentExtraction;

/// <summary>Converts backend classification outcomes sent either as string tokens or numeric enum values into the frontend string representation.</summary>
internal sealed class ClassificationOutcomeJsonConverter : JsonConverter<string?>
{
    /// <inheritdoc />
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.TokenType switch
    {
        JsonTokenType.Null => null,
        JsonTokenType.String => reader.GetString(),
        JsonTokenType.Number when reader.TryGetInt32(out var value) => value switch
        {
            0 => "Known",
            1 => "Unknown",
            2 => "Ambiguous",
            3 => "Mixed",
            _ => value.ToString(CultureInfo.InvariantCulture)
        },
        _ => throw new JsonException($"Unexpected token '{reader.TokenType}' for classificationOutcome.")
    };

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
    {
        if (value is null) writer.WriteNullValue();
        else writer.WriteStringValue(value);
    }
}
