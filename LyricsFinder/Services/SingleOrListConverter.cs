using System.Text.Json;
using System.Text.Json.Serialization;

namespace MusicWaffle.OfficialPlugins.LyricsFinder.Services;

/// <summary>
/// Reads a list of a provider file that may be written as a single item: { ... } means the same as [ { ... } ]
/// </summary>
internal sealed class SingleOrListConverter<T> : JsonConverter<List<T>>
{
    public override List<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var items = new List<T>();
        if (reader.TokenType == JsonTokenType.StartArray)
        {
            while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
            {
                items.Add(ReadItem(ref reader, options));
            }
        }
        else
        {
            items.Add(ReadItem(ref reader, options));
        }
        
        return items;
    }
    
    public override void Write(Utf8JsonWriter writer, List<T> value, JsonSerializerOptions options)
    {
        JsonSerializer.Serialize(writer, value, options);
    }
    
    private static T ReadItem(ref Utf8JsonReader reader, JsonSerializerOptions options)
    {
        return JsonSerializer.Deserialize<T>(ref reader, options) ?? throw new JsonException("An empty entry (null) is not allowed here.");
    }
}
