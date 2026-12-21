using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Manager.Infrastructure;

// Optional scope arrays on older promotions can be default(ImmutableArray<T>).
// Persist them as [], without omitting false/zero values on accounts or shifts.
internal sealed class ImmutableArrayJsonConverterFactory : JsonConverterFactory
{
    // Kiểm tra kiểu dữ liệu có phải ImmutableArray hay không.
    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert.IsGenericType && typeToConvert.GetGenericTypeDefinition() == typeof(ImmutableArray<>);

    // Tạo bộ chuyển đổi JSON cho kiểu phần tử của ImmutableArray.
    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(typeof(ArrayConverter<>).MakeGenericType(typeToConvert.GetGenericArguments()))!;

    private sealed class ArrayConverter<T> : JsonConverter<ImmutableArray<T>>
    {
        // Đọc mảng JSON thành ImmutableArray.
        public override ImmutableArray<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            (JsonSerializer.Deserialize<T[]>(ref reader, options) ?? []).ToImmutableArray();

        // Ghi ImmutableArray dưới dạng mảng JSON.
        public override void Write(Utf8JsonWriter writer, ImmutableArray<T> value, JsonSerializerOptions options)
        {
            writer.WriteStartArray();
            if (!value.IsDefault)
                foreach (var item in value) JsonSerializer.Serialize(writer, item, options);
            writer.WriteEndArray();
        }
    }
}
