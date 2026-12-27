using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RandomEvents.Encounters
{
    /// <summary>
    /// How much one stat rises: flat points (<c>5</c>) or a percentage of the enemy's own value (<c>"50%"</c>).
    /// Two of them (<c>[5, 10]</c>) are the limits of a random roll.
    /// </summary>
    [JsonConverter(typeof(Converter))]
    public readonly record struct StatBoost(float Min, float Max, bool IsPercent)
    {
        /// <summary>One roll as a factor and flat points. Only one of the two changes anything.</summary>
        public (float Factor, int Points) Roll()
        {
            return IsPercent
                ? (1f + UnityEngine.Random.Range(Min, Max) / 100f, 0)
                : (1f, UnityEngine.Random.Range((int)Min, (int)Max + 1));
        }

        private sealed class Converter : JsonConverter<StatBoost>
        {
            public override StatBoost Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                if (reader.TokenType != JsonTokenType.StartArray)
                {
                    (float value, bool isPercent) = ReadValue(ref reader);
                    return new StatBoost(value, value, isPercent);
                }

                reader.Read();
                (float first, bool isFirstPercent) = ReadValue(ref reader);
                reader.Read();
                (float second, bool isSecondPercent) = ReadValue(ref reader);
                reader.Read();
                if (reader.TokenType != JsonTokenType.EndArray || isFirstPercent != isSecondPercent) throw Invalid(ref reader);

                return new StatBoost(Math.Min(first, second), Math.Max(first, second), isFirstPercent);
            }

            private static (float Value, bool IsPercent) ReadValue(ref Utf8JsonReader reader)
            {
                if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out int points)) return (points, false);

                string? text = reader.TokenType == JsonTokenType.String ? reader.GetString()!.Trim() : null;
                if (text != null && text.EndsWith('%')
                    && float.TryParse(text.AsSpan(0, text.Length - 1), NumberStyles.Float, CultureInfo.InvariantCulture, out float percent)
                    && percent > -100f && float.IsFinite(percent))
                {
                    return (percent, true);
                }

                throw Invalid(ref reader);
            }

            private static JsonException Invalid(ref Utf8JsonReader reader)
            {
                return new JsonException("a boost is a whole number like 5, a percentage like \"50%\" (above -100%), " +
                    $"or two of the same kind like [\"10%\", \"40%\"]. Wrong value near byte {reader.TokenStartIndex}");
            }

            public override void Write(Utf8JsonWriter writer, StatBoost value, JsonSerializerOptions options)
            {
                throw new NotSupportedException();
            }
        }
    }
}
