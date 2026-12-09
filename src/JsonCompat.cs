using System;
using System.Collections.Generic;
using System.Text.Json;

namespace ThunderDock
{
    internal static class JsonCompat
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = false
        };

        public static string Serialize<T>(T value)
        {
            return JsonSerializer.Serialize(value, Options);
        }

        public static T Deserialize<T>(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return default(T);
            return JsonSerializer.Deserialize<T>(json, Options);
        }

        public static object DeserializeObject(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            using (JsonDocument doc = JsonDocument.Parse(json))
            {
                return ConvertElement(doc.RootElement);
            }
        }

        private static object ConvertElement(JsonElement el)
        {
            switch (el.ValueKind)
            {
                case JsonValueKind.Object:
                    Dictionary<string, object> dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                    foreach (JsonProperty prop in el.EnumerateObject())
                        dict[prop.Name] = ConvertElement(prop.Value);
                    return dict;

                case JsonValueKind.Array:
                    List<object> list = new List<object>();
                    foreach (JsonElement item in el.EnumerateArray())
                        list.Add(ConvertElement(item));
                    return list.ToArray();

                case JsonValueKind.String:
                    return el.GetString();

                case JsonValueKind.Number:
                    long l;
                    if (el.TryGetInt64(out l)) return l;
                    double d;
                    if (el.TryGetDouble(out d)) return d;
                    return el.GetRawText();

                case JsonValueKind.True:
                    return true;

                case JsonValueKind.False:
                    return false;

                default:
                    return null;
            }
        }
    }
}
