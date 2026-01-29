using System.Text.Json.Serialization;

namespace System.Text.Json
{
    internal class ByteArrayConverter : JsonConverter<byte[]>
    {
        public override void Write(Utf8JsonWriter writer, byte[] value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.Hex());
        }

        public override byte[]? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.TokenType switch
            {
                JsonTokenType.String => reader.GetString()!.UnHex(),
                JsonTokenType.Null => null,
                _ => throw new JsonException(),
            };
    }
}
