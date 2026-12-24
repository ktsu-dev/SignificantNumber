// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.SignificantNumber;

using System;
using System.Buffers;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// Reads and writes a <see cref="SignificantNumber"/> as JSON.
/// </summary>
/// <remarks>
/// A value is written as a JSON string holding its round-trip ("R") form in the invariant culture, such as
/// <c>"9.81"</c>, so every digit survives and a reader in any language can parse it. When the magnitude of the
/// exponent is <see cref="MaxPositionalExponent"/> or more, the value is written as its significand and exponent
/// instead, such as <c>"15E169999999"</c>, because the positional form spells out every zero and becomes too long for
/// a JSON value. A value is read from either a
/// JSON string or a JSON number, parsed from its text with <see cref="NumberStyles.Float"/> in the invariant culture,
/// so a number such as <c>1.20</c> is read as written rather than through <see cref="double"/>.
/// </remarks>
public sealed class SignificantNumberJsonConverter : JsonConverter<SignificantNumber>
{
	private const NumberStyles Styles = NumberStyles.Float;

	/// <summary>
	/// The smallest exponent magnitude written as a significand and exponent rather than in positional notation.
	/// </summary>
	private const int MaxPositionalExponent = 20;

	/// <inheritdoc/>
	public override SignificantNumber Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
		reader.TokenType switch
		{
			JsonTokenType.String => ParseText(reader.GetString()!),
			JsonTokenType.Number => ParseText(GetRawText(ref reader)),
			_ => throw new JsonException(
				$"A {nameof(SignificantNumber)} must be a JSON string or number, but the token is {reader.TokenType}."),
		};

	/// <inheritdoc/>
	public override void Write(Utf8JsonWriter writer, SignificantNumber value, JsonSerializerOptions options)
	{
		Ensure.NotNull(writer);
		writer.WriteStringValue(Format(value));
	}

	/// <inheritdoc/>
	public override SignificantNumber ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
		ParseText(reader.GetString()!);

	/// <inheritdoc/>
	public override void WriteAsPropertyName(Utf8JsonWriter writer, SignificantNumber value, JsonSerializerOptions options)
	{
		Ensure.NotNull(writer);
		writer.WritePropertyName(Format(value));
	}

	private static string Format(SignificantNumber value) =>
		value.Exponent is > -MaxPositionalExponent and < MaxPositionalExponent
			? value.ToString("R", CultureInfo.InvariantCulture)
			: string.Create(CultureInfo.InvariantCulture, $"{value.Significand}E{value.Exponent}");

	private static string GetRawText(ref Utf8JsonReader reader)
	{
		ReadOnlySpan<byte> utf8 = reader.HasValueSequence ? reader.ValueSequence.ToArray() : reader.ValueSpan;
		return System.Text.Encoding.UTF8.GetString(utf8);
	}

	private static SignificantNumber ParseText(string text) =>
		SignificantNumber.TryParse(text, Styles, CultureInfo.InvariantCulture, out SignificantNumber result)
			? result
			: throw new JsonException($"\"{text}\" is not a valid {nameof(SignificantNumber)}.");
}
