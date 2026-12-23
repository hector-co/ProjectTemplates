using System.Text.Json.Serialization;
using System.Text.Json;

namespace Shared.Application;

public class JsonRedactConverter : JsonConverter<string>
{
    public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return JsonSerializer.Deserialize<string>(ref reader, options)!;
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
    {
        writer.WriteStringValue("[redacted]");
    }
}
