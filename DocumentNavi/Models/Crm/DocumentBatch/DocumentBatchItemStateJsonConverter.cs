using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DocumentNavi.Models.Crm;

/// <summary>Converts batch item state values sent as string tokens or numeric enum values into stable string labels.</summary>
internal sealed class DocumentBatchItemStateJsonConverter : JsonConverter<string?>
{
    /// <inheritdoc />
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.TokenType switch
    {
        JsonTokenType.Null => null,
        JsonTokenType.String => reader.GetString(),
        JsonTokenType.Number when reader.TryGetInt32(out var value) => value switch
        {
            0 => "Pending",
            1 => "Running",
            2 => "Succeeded",
            3 => "Failed",
            4 => "RetryExhausted",
            5 => "Skipped",
            _ => value.ToString(CultureInfo.InvariantCulture)
        },
        _ => throw new JsonException($"Unexpected token '{reader.TokenType}' for batch item state.")
    };

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
    {
        if (value is null)
            writer.WriteNullValue();
        else
            writer.WriteStringValue(value);
    }
}
