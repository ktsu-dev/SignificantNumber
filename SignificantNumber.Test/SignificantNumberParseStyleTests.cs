// Copyright (c) 2023-2026 ktsu-dev contributors

namespace SignificantNumber.Test;

using System.Globalization;
using ktsu.SignificantNumber;

/// <summary>
/// Covers <see cref="SignificantNumber.Parse(string, NumberStyles, IFormatProvider?)"/> and
/// <see cref="SignificantNumber.TryParse(string?, NumberStyles, IFormatProvider?, out SignificantNumber)"/>,
/// which must accept and reject input as the requested <see cref="NumberStyles"/> says, as <see cref="decimal"/> does.
/// </summary>
[TestClass]
public class SignificantNumberParseStyleTests
{
	/// <summary>
	/// Invariant formatting with a dollar currency symbol, built by hand so the tests do not depend on the
	/// cultures the host has installed.
	/// </summary>
	private static readonly NumberFormatInfo EnUs = CreateDollarFormat();

	private static NumberFormatInfo CreateDollarFormat()
	{
		NumberFormatInfo format = (NumberFormatInfo)NumberFormatInfo.InvariantInfo.Clone();
		format.CurrencySymbol = "$";
		format.CurrencyPositivePattern = 0;
		format.CurrencyNegativePattern = 0;
		return NumberFormatInfo.ReadOnly(format);
	}

	[TestMethod]
	[DataRow("5.5", NumberStyles.Integer)]
	[DataRow("1e5", NumberStyles.Integer)]
	[DataRow("1e5", NumberStyles.Number)]
	[DataRow("-5", NumberStyles.None)]
	[DataRow(" 5", NumberStyles.None)]
	[DataRow("5 ", NumberStyles.AllowLeadingWhite)]
	[DataRow("(5)", NumberStyles.Integer)]
	[DataRow("5-", NumberStyles.Integer)]
	[DataRow("1,234", NumberStyles.Integer)]
	[DataRow("$5", NumberStyles.Number)]
	public void Parse_InputTheStyleForbids_Throws(string text, NumberStyles style)
	{
		Assert.IsFalse(decimal.TryParse(text, style, CultureInfo.InvariantCulture, out _), "decimal must reject this row");
		Assert.ThrowsExactly<FormatException>(() => SignificantNumber.Parse(text, style, CultureInfo.InvariantCulture));
		Assert.IsFalse(SignificantNumber.TryParse(text, style, CultureInfo.InvariantCulture, out _));
		Assert.IsFalse(SignificantNumber.TryParse(text.AsSpan(), style, CultureInfo.InvariantCulture, out _));
	}

	[TestMethod]
	[DataRow("5", NumberStyles.None, "5")]
	[DataRow(" -5 ", NumberStyles.Integer, "-5")]
	[DataRow("1,234.5", NumberStyles.Number, "1234.5")]
	[DataRow("1e5", NumberStyles.Float, "1E5")]
	[DataRow("(5)", NumberStyles.AllowParentheses, "-5")]
	[DataRow("5-", NumberStyles.AllowTrailingSign, "-5")]
	[DataRow("$1,234.50", NumberStyles.Currency, "1234.5")]
	[DataRow("($45)", NumberStyles.Currency, "-45")]
	public void Parse_InputTheStyleAllows_MatchesDecimal(string text, NumberStyles style, string expected)
	{
		decimal reference = decimal.Parse(text, style, EnUs);
		SignificantNumber want = SignificantNumber.Parse(expected, NumberStyles.Float, CultureInfo.InvariantCulture);
		Assert.AreEqual(want, reference.ToSignificantNumber());
		Assert.AreEqual(want, SignificantNumber.Parse(text, style, EnUs));
		Assert.AreEqual(want, SignificantNumber.Parse(text.AsSpan(), style, EnUs));
		Assert.IsTrue(SignificantNumber.TryParse(text, style, EnUs, out SignificantNumber result));
		Assert.AreEqual(want, result);
	}

	[TestMethod]
	[DataRow("FF", NumberStyles.HexNumber)]
	[DataRow("10", NumberStyles.AllowHexSpecifier)]
	[DataRow("101", NumberStyles.BinaryNumber)]
	public void Parse_HexOrBinaryStyle_ThrowsArgumentExceptionLikeDecimal(string text, NumberStyles style)
	{
		Assert.ThrowsExactly<ArgumentException>(() => decimal.Parse(text, style, CultureInfo.InvariantCulture), "decimal must refuse this style");
		Assert.Throws<ArgumentException>(() => SignificantNumber.Parse(text, style, CultureInfo.InvariantCulture));
		Assert.Throws<ArgumentException>(() => SignificantNumber.TryParse(text, style, CultureInfo.InvariantCulture, out _));
	}
}
