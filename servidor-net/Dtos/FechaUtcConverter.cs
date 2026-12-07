// Dtos/FechaUtcConverter.cs · Escribe las fechas como el contrato y como Express: 2026-09-08T15:00:00.000Z
// (ISO 8601 en UTC, siempre con milisegundos y la Z final).
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace InnovationHubApi.Dtos;

public class FechaUtcConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.GetDateTime().ToUniversalTime();
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture));
    }
}