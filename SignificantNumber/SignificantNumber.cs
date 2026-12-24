// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.SignificantNumber;

using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json.Serialization;

using ktsu.PreciseNumber;

/// <summary>
/// Represents a number whose arithmetic follows the rules for significant figures.
/// </summary>
/// <remarks>
/// <para>
/// A <see cref="SignificantNumber"/> is a value type that holds a <see cref="PreciseNumber"/>. Its default value is
/// zero, so an uninitialized field or array element is a valid number.
/// </para>
/// <para>
/// Addition, subtraction, and modulus round the result to the fewest decimal places among the operands.
/// Multiplication and division round it to the fewest significant digits. An operand of exactly -1, 0, or 1 is treated
/// as having unlimited precision, so it never limits the result.
/// </para>
/// <para>
/// System.Text.Json reads and writes it through <see cref="SignificantNumberJsonConverter"/>, as a string such as
/// <c>"9.81"</c>, without any registration.
/// </para>
/// </remarks>
[DebuggerDisplay("{Significand}e{Exponent}")]
[JsonConverter(typeof(SignificantNumberJsonConverter))]
public readonly record struct SignificantNumber
	: INumber<SignificantNumber>
{
	/// <summary>
	/// Initializes a new instance of the <see cref="SignificantNumber"/> struct that holds the specified value.
	/// </summary>
	/// <param name="value">The value to hold.</param>
	public SignificantNumber(PreciseNumber value) => Value = value;

	/// <summary>
	/// Gets the value this number holds.
	/// </summary>
	public PreciseNumber Value { get; }

	/// <summary>
	/// Gets the value -1.
	/// </summary>
	public static SignificantNumber NegativeOne { get; } = new(PreciseNumber.NegativeOne);

	/// <summary>
	/// Gets the value 1.
	/// </summary>
	public static SignificantNumber One { get; } = new(PreciseNumber.One);

	/// <summary>
	/// Gets the value 0, which is also the default value of the type.
	/// </summary>
	public static SignificantNumber Zero => default;

	/// <summary>
	/// Gets the value of e.
	/// </summary>
	public static SignificantNumber E { get; } = new(PreciseNumber.E);

	/// <summary>
	/// Gets the value of pi.
	/// </summary>
	public static SignificantNumber Pi { get; } = new(PreciseNumber.Pi);

	/// <summary>
	/// Gets the value of tau.
	/// </summary>
	public static SignificantNumber Tau { get; } = new(PreciseNumber.Tau);

	/// <inheritdoc/>
	public static int Radix => PreciseNumber.Radix;

	/// <summary>
	/// Gets the additive identity for significant numbers, which is zero.
	/// </summary>
	public static SignificantNumber AdditiveIdentity => Zero;

	/// <summary>
	/// Gets the multiplicative identity for significant numbers, which is one.
	/// </summary>
	public static SignificantNumber MultiplicativeIdentity => One;

	/// <summary>
	/// Gets the exponent of the number.
	/// </summary>
	public int Exponent => Value.Exponent;

	/// <summary>
	/// Gets the significand of the number.
	/// </summary>
	public BigInteger Significand => Value.Significand;

	/// <summary>
	/// Gets the number of significant digits in the number.
	/// </summary>
	public int SignificantDigits => Value.SignificantDigits;

	/// <summary>
	/// Converts a significant number to the <see cref="PreciseNumber"/> it holds.
	/// </summary>
	/// <param name="value">The significant number to convert.</param>
	public static implicit operator PreciseNumber(SignificantNumber value) => value.Value;

	/// <summary>
	/// Converts a <see cref="PreciseNumber"/> to a significant number that holds it.
	/// </summary>
	/// <param name="value">The value to convert.</param>
	public static explicit operator SignificantNumber(PreciseNumber value) => new(value);

	/// <summary>
	/// Gets the <see cref="PreciseNumber"/> this number holds.
	/// </summary>
	/// <returns>The value this number holds.</returns>
	public PreciseNumber ToPreciseNumber() => Value;

	/// <summary>
	/// Creates a significant number that holds the specified value.
	/// </summary>
	/// <param name="value">The value to hold.</param>
	/// <returns>A significant number that holds <paramref name="value"/>.</returns>
	public static SignificantNumber FromPreciseNumber(PreciseNumber value) => new(value);

	/// <summary>
	/// Creates a significant number from a significand and an exponent, removing trailing zeros from the significand.
	/// </summary>
	/// <param name="exponent">The exponent of the number.</param>
	/// <param name="significand">The significand of the number.</param>
	/// <returns>The number <paramref name="significand"/> × 10^<paramref name="exponent"/>.</returns>
	internal static SignificantNumber CreateFromComponents(int exponent, BigInteger significand) =>
		// PreciseNumber has no public constructor that takes components, and parsing scientific notation is exact.
		new(PreciseNumber.Parse(
			string.Create(CultureInfo.InvariantCulture, $"{significand}E{exponent}"),
			NumberStyles.Float,
			CultureInfo.InvariantCulture));

	/// <summary>
	/// Determines whether a number is exactly -1, 0, or 1, which the significant figure rules treat as having
	/// unlimited precision.
	/// </summary>
	/// <param name="value">The number to check.</param>
	/// <returns><see langword="true"/> when <paramref name="value"/> is -1, 0, or 1.</returns>
	private static bool HasInfinitePrecision(PreciseNumber value) =>
		value.Exponent == 0 && BigInteger.Abs(value.Significand) <= BigInteger.One;

	/// <summary>
	/// Counts the decimal places of a number's least significant digit.
	/// </summary>
	/// <param name="value">The number to count the decimal digits of.</param>
	/// <returns>
	/// The number of digits after the decimal point, or, when the least significant digit is left of the decimal point,
	/// the negated count of places it sits to the left of the units: -1 for tens, -2 for hundreds, and so on.
	/// </returns>
	private static int CountDecimalDigits(PreciseNumber value) => -value.Exponent;

	/// <summary>
	/// Gets the lower of the decimal digit counts of two numbers, ignoring an operand with unlimited precision.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	/// <returns>The lower of the decimal digit counts of the two numbers.</returns>
	private static int LowestDecimalDigits(PreciseNumber left, PreciseNumber right)
	{
		int leftDecimalDigits = CountDecimalDigits(left);
		int rightDecimalDigits = CountDecimalDigits(right);

		leftDecimalDigits = HasInfinitePrecision(left) ? rightDecimalDigits : leftDecimalDigits;
		rightDecimalDigits = HasInfinitePrecision(right) ? leftDecimalDigits : rightDecimalDigits;

		return leftDecimalDigits < rightDecimalDigits
			? leftDecimalDigits
			: rightDecimalDigits;
	}

	/// <summary>
	/// Gets the lower of the significant digit counts of two numbers, ignoring an operand with unlimited precision.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	/// <returns>
	/// The lower of the significant digit counts of the two numbers, or 1 when both have unlimited precision, since any
	/// product, quotient, or remainder of -1, 0, and 1 is exact at one significant digit.
	/// </returns>
	private static int LowestSignificantDigits(PreciseNumber left, PreciseNumber right)
	{
		bool leftIsExact = HasInfinitePrecision(left);
		bool rightIsExact = HasInfinitePrecision(right);

		if (leftIsExact && rightIsExact)
		{
			return 1;
		}

		if (leftIsExact)
		{
			return right.SignificantDigits;
		}

		if (rightIsExact)
		{
			return left.SignificantDigits;
		}

		return int.Min(left.SignificantDigits, right.SignificantDigits);
	}

	/// <summary>
	/// Subtracts one number from another.
	/// </summary>
	/// <param name="left">The number to subtract from.</param>
	/// <param name="right">The number to subtract.</param>
	/// <returns>The result of the subtraction.</returns>
	public static SignificantNumber Subtract(PreciseNumber left, PreciseNumber right)
	{
		int lowestDecimalDigits = LowestDecimalDigits(left, right);
		return new(PreciseNumber.Subtract(left, right).Round(lowestDecimalDigits));
	}

	/// <summary>
	/// Adds two numbers.
	/// </summary>
	/// <param name="left">The first number to add.</param>
	/// <param name="right">The second number to add.</param>
	/// <returns>The result of the addition.</returns>
	public static SignificantNumber Add(PreciseNumber left, PreciseNumber right)
	{
		int lowestDecimalDigits = LowestDecimalDigits(left, right);
		return new(PreciseNumber.Add(left, right).Round(lowestDecimalDigits));
	}

	/// <summary>
	/// Multiplies two numbers.
	/// </summary>
	/// <param name="left">The first number to multiply.</param>
	/// <param name="right">The second number to multiply.</param>
	/// <returns>The result of the multiplication.</returns>
	public static SignificantNumber Multiply(PreciseNumber left, PreciseNumber right)
	{
		int lowestSignificantDigits = LowestSignificantDigits(left, right);
		return PreciseNumber.Multiply(left, right)
			.ToSignificantNumber(lowestSignificantDigits);
	}

	/// <summary>
	/// Divides one number by another.
	/// </summary>
	/// <param name="left">The number to divide.</param>
	/// <param name="right">The number to divide by.</param>
	/// <returns>The result of the division.</returns>
	public static SignificantNumber Divide(PreciseNumber left, PreciseNumber right)
	{
		int lowestSignificantDigits = LowestSignificantDigits(left, right);
		return PreciseNumber.Divide(left, right)
			.ToSignificantNumber(lowestSignificantDigits);
	}

	/// <summary>
	/// Computes the modulus of two numbers.
	/// </summary>
	/// <param name="left">The number to divide.</param>
	/// <param name="right">The number to divide by.</param>
	/// <returns>The modulus of the two numbers, whose magnitude is always less than that of <paramref name="right"/>.</returns>
	/// <remarks>
	/// A remainder is a subtraction, <c>left - right × quotient</c>, so it is rounded to the fewest decimal places like
	/// <see cref="Subtract(PreciseNumber, PreciseNumber)"/>. When that rounding carries the remainder up to the divisor
	/// or beyond, the remainder is indistinguishable from a whole multiple of the divisor, so the result is zero.
	/// </remarks>
	public static SignificantNumber Mod(PreciseNumber left, PreciseNumber right)
	{
		int lowestDecimalDigits = LowestDecimalDigits(left, right);
		PreciseNumber remainder = PreciseNumber.Mod(left, right).Round(lowestDecimalDigits);
		return PreciseNumber.Abs(remainder) >= PreciseNumber.Abs(right)
			? Zero
			: new(remainder);
	}

	/// <summary>
	/// Increments the specified significant number by one.
	/// </summary>
	/// <param name="value">The significant number to increment.</param>
	/// <returns>The incremented value.</returns>
	public static SignificantNumber Increment(SignificantNumber value) =>
		new(PreciseNumber.Increment(value.Value));

	/// <summary>
	/// Decrements the specified significant number by one.
	/// </summary>
	/// <param name="value">The significant number to decrement.</param>
	/// <returns>The decremented value.</returns>
	public static SignificantNumber Decrement(SignificantNumber value) =>
		new(PreciseNumber.Decrement(value.Value));

	/// <summary>
	/// Returns the unary plus of a number.
	/// </summary>
	/// <param name="value">The number.</param>
	/// <returns>The unary plus of the number.</returns>
	public static SignificantNumber Plus(SignificantNumber value) =>
		new(PreciseNumber.Plus(value.Value));

	/// <summary>
	/// Negates the specified significant number.
	/// </summary>
	/// <param name="value">The significant number to negate.</param>
	/// <returns>The negated value.</returns>
	public static SignificantNumber Negate(SignificantNumber value) =>
		new(PreciseNumber.Negate(value.Value));

	/// <summary>
	/// Determines whether one number is greater than another.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	/// <returns><see langword="true"/> if the first number is greater than the second; otherwise, <see langword="false"/>.</returns>
	public static bool GreaterThan(PreciseNumber left, PreciseNumber right) =>
		left.CompareTo(right) > 0;

	/// <summary>
	/// Determines whether one number is greater than or equal to another.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	/// <returns><see langword="true"/> if the first number is greater than or equal to the second; otherwise, <see langword="false"/>.</returns>
	public static bool GreaterThanOrEqual(PreciseNumber left, PreciseNumber right) =>
		left.CompareTo(right) >= 0;

	/// <summary>
	/// Determines whether one number is less than another.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	/// <returns><see langword="true"/> if the first number is less than the second; otherwise, <see langword="false"/>.</returns>
	public static bool LessThan(PreciseNumber left, PreciseNumber right) =>
		left.CompareTo(right) < 0;

	/// <summary>
	/// Determines whether one number is less than or equal to another.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	/// <returns><see langword="true"/> if the first number is less than or equal to the second; otherwise, <see langword="false"/>.</returns>
	public static bool LessThanOrEqual(PreciseNumber left, PreciseNumber right) =>
		left.CompareTo(right) <= 0;

	/// <summary>
	/// Determines whether two numbers are equal.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	/// <returns><see langword="true"/> if the two numbers are equal; otherwise, <see langword="false"/>.</returns>
	public static bool Equal(PreciseNumber left, PreciseNumber right) =>
		left.CompareTo(right) == 0;

	/// <summary>
	/// Determines whether two numbers are not equal.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	/// <returns><see langword="true"/> if the two numbers are not equal; otherwise, <see langword="false"/>.</returns>
	public static bool NotEqual(PreciseNumber left, PreciseNumber right) =>
		left.CompareTo(right) != 0;

	/// <summary>
	/// Compares two numbers at the lower of their significant digit counts.
	/// </summary>
	/// <remarks>
	/// This is not a total order: <c>1.23</c> and <c>1.2</c> compare equal, as do <c>1.2</c> and <c>1.17</c>, but
	/// <c>1.23</c> is greater than <c>1.17</c>. Use it to ask whether two measurements agree to the precision they
	/// share, and use <see cref="CompareTo(SignificantNumber)"/> to sort.
	/// </remarks>
	/// <param name="left">The first number to compare.</param>
	/// <param name="right">The second number to compare.</param>
	/// <returns>
	/// A signed integer that indicates the relative values of <paramref name="left"/> and <paramref name="right"/>:
	/// <list type="bullet">
	/// <item>
	/// <description>Less than zero: <paramref name="left"/> is less than <paramref name="right"/>.</description>
	/// </item>
	/// <item>
	/// <description>Zero: <paramref name="left"/> is equal to <paramref name="right"/>.</description>
	/// </item>
	/// <item>
	/// <description>Greater than zero: <paramref name="left"/> is greater than <paramref name="right"/>.</description>
	/// </item>
	/// </list>
	/// </returns>
	public static int CompareAtSignificance(PreciseNumber left, PreciseNumber right)
	{
		int lowestSignificantDigits = LowestSignificantDigits(left, right);
		return left.ReduceSignificance(lowestSignificantDigits).CompareTo(right.ReduceSignificance(lowestSignificantDigits));
	}

	/// <inheritdoc/>
	public static SignificantNumber operator -(SignificantNumber value) =>
		Negate(value);

	/// <inheritdoc/>
	public static SignificantNumber operator -(SignificantNumber left, PreciseNumber right) =>
		Subtract(left, right);

	/// <inheritdoc/>
	public static SignificantNumber operator -(PreciseNumber left, SignificantNumber right) =>
		Subtract(left, right);

	/// <inheritdoc/>
	public static SignificantNumber operator -(SignificantNumber left, SignificantNumber right) =>
		Subtract(left, right);

	/// <inheritdoc/>
	public static SignificantNumber operator *(SignificantNumber left, PreciseNumber right) =>
		Multiply(left, right);

	/// <inheritdoc/>
	public static SignificantNumber operator *(PreciseNumber left, SignificantNumber right) =>
		Multiply(left, right);

	/// <inheritdoc/>
	public static SignificantNumber operator *(SignificantNumber left, SignificantNumber right) =>
		Multiply(left, right);

	/// <inheritdoc/>
	public static SignificantNumber operator /(SignificantNumber left, PreciseNumber right) =>
		Divide(left, right);

	/// <inheritdoc/>
	public static SignificantNumber operator /(PreciseNumber left, SignificantNumber right) =>
		Divide(left, right);

	/// <inheritdoc/>
	public static SignificantNumber operator /(SignificantNumber left, SignificantNumber right) =>
		Divide(left, right);

	/// <inheritdoc/>
	public static SignificantNumber operator +(SignificantNumber value) =>
		Plus(value);

	/// <inheritdoc/>
	public static SignificantNumber operator +(SignificantNumber left, PreciseNumber right) =>
		Add(left, right);

	/// <inheritdoc/>
	public static SignificantNumber operator +(PreciseNumber left, SignificantNumber right) =>
		Add(left, right);

	/// <inheritdoc/>
	public static SignificantNumber operator +(SignificantNumber left, SignificantNumber right) =>
		Add(left, right);

	/// <summary>
	/// Determines whether a significant number and a <see cref="PreciseNumber"/> are equal.
	/// </summary>
	/// <param name="left">The significant number.</param>
	/// <param name="right">The precise number.</param>
	/// <returns><see langword="true"/> if the two numbers are equal; otherwise, <see langword="false"/>.</returns>
	public static bool operator ==(SignificantNumber left, PreciseNumber right) =>
		Equal(left, right);

	/// <summary>
	/// Determines whether a <see cref="PreciseNumber"/> and a significant number are equal.
	/// </summary>
	/// <param name="left">The precise number.</param>
	/// <param name="right">The significant number.</param>
	/// <returns><see langword="true"/> if the two numbers are equal; otherwise, <see langword="false"/>.</returns>
	public static bool operator ==(PreciseNumber left, SignificantNumber right) =>
		Equal(left, right);

	/// <summary>
	/// Determines whether a significant number and a <see cref="PreciseNumber"/> are not equal.
	/// </summary>
	/// <param name="left">The significant number.</param>
	/// <param name="right">The precise number.</param>
	/// <returns><see langword="true"/> if the two numbers are not equal; otherwise, <see langword="false"/>.</returns>
	public static bool operator !=(SignificantNumber left, PreciseNumber right) =>
		NotEqual(left, right);

	/// <summary>
	/// Determines whether a <see cref="PreciseNumber"/> and a significant number are not equal.
	/// </summary>
	/// <param name="left">The precise number.</param>
	/// <param name="right">The significant number.</param>
	/// <returns><see langword="true"/> if the two numbers are not equal; otherwise, <see langword="false"/>.</returns>
	public static bool operator !=(PreciseNumber left, SignificantNumber right) =>
		NotEqual(left, right);

	/// <inheritdoc/>
	public static bool operator >(SignificantNumber left, PreciseNumber right) =>
		GreaterThan(left, right);

	/// <inheritdoc/>
	public static bool operator >(PreciseNumber left, SignificantNumber right) =>
		GreaterThan(left, right);

	/// <inheritdoc/>
	public static bool operator >(SignificantNumber left, SignificantNumber right) =>
		GreaterThan(left, right);

	/// <inheritdoc/>
	public static bool operator <(SignificantNumber left, PreciseNumber right) =>
		LessThan(left, right);

	/// <inheritdoc/>
	public static bool operator <(PreciseNumber left, SignificantNumber right) =>
		LessThan(left, right);

	/// <inheritdoc/>
	public static bool operator <(SignificantNumber left, SignificantNumber right) =>
		LessThan(left, right);

	/// <inheritdoc/>
	public static bool operator >=(SignificantNumber left, PreciseNumber right) =>
		GreaterThanOrEqual(left, right);

	/// <inheritdoc/>
	public static bool operator >=(PreciseNumber left, SignificantNumber right) =>
		GreaterThanOrEqual(left, right);

	/// <inheritdoc/>
	public static bool operator >=(SignificantNumber left, SignificantNumber right) =>
		GreaterThanOrEqual(left, right);

	/// <inheritdoc/>
	public static bool operator <=(SignificantNumber left, PreciseNumber right) =>
		LessThanOrEqual(left, right);

	/// <inheritdoc/>
	public static bool operator <=(PreciseNumber left, SignificantNumber right) =>
		LessThanOrEqual(left, right);

	/// <inheritdoc/>
	public static bool operator <=(SignificantNumber left, SignificantNumber right) =>
		LessThanOrEqual(left, right);

	/// <inheritdoc/>
	public static SignificantNumber operator %(SignificantNumber left, PreciseNumber right) =>
		Mod(left, right);

	/// <inheritdoc/>
	public static SignificantNumber operator %(PreciseNumber left, SignificantNumber right) =>
		Mod(left, right);

	/// <inheritdoc/>
	public static SignificantNumber operator %(SignificantNumber left, SignificantNumber right) =>
		Mod(left, right);

	/// <inheritdoc/>
	public static SignificantNumber operator --(SignificantNumber value) =>
		Decrement(value);

	/// <inheritdoc/>
	public static SignificantNumber operator ++(SignificantNumber value) =>
		Increment(value);

	/// <summary>
	/// Asserts that a type implements a specified generic interface.
	/// </summary>
	/// <param name="type">The type to check.</param>
	/// <param name="genericInterface">The generic interface to check for.</param>
	/// <exception cref="ArgumentException">Thrown when the specified type does not implement the generic interface.</exception>
	internal static void AssertDoesImplementGenericInterface(Type type, Type genericInterface)
	{
		if (!DoesImplementGenericInterface(type, genericInterface))
		{
			throw new ArgumentException($"{type.Name} does not implement {genericInterface.Name}", nameof(type));
		}
	}

	/// <summary>
	/// Determines whether a type implements a specified generic interface.
	/// </summary>
	/// <param name="type">The type to check.</param>
	/// <param name="genericInterface">The generic interface to check for.</param>
	/// <returns><see langword="true"/> if the type implements the generic interface; otherwise, <see langword="false"/>.</returns>
	/// <exception cref="ArgumentException">Thrown when the specified type is not a valid generic interface.</exception>
	internal static bool DoesImplementGenericInterface(Type type, Type genericInterface)
	{
		bool genericInterfaceIsValid = genericInterface.IsInterface && genericInterface.IsGenericType;

		return genericInterfaceIsValid
			? Array.Exists(type.GetInterfaces(), x => x.IsGenericType && x.GetGenericTypeDefinition() == genericInterface)
			: throw new ArgumentException($"{genericInterface.Name} is not a generic interface");
	}

	/// <summary>
	/// Returns the result of raising the current significant number to the specified power.
	/// </summary>
	/// <param name="power">The power to raise the significant number to.</param>
	/// <returns>The current number raised to <paramref name="power"/>, rounded to the fewest significant digits of the two.</returns>
	/// <exception cref="DivideByZeroException">Thrown when the current number is zero and <paramref name="power"/> is negative.</exception>
	/// <exception cref="ArgumentException">Thrown when the current number is negative and <paramref name="power"/> is not an integer, as the result is not a real number.</exception>
	/// <exception cref="OverflowException">Thrown when the result's power of ten is too large or too small to represent.</exception>
	public SignificantNumber Pow(PreciseNumber power)
	{
		if (Equal(power, Zero))
		{
			return One;
		}
		else if (Equal(this, Zero))
		{
			return PreciseNumber.IsNegative(power)
				? throw new DivideByZeroException("Cannot raise zero to a negative power.")
				: Zero;
		}
		else if (Equal(this, One))
		{
			return One;
		}
		else if (Equal(this, NegativeOne) && PreciseNumber.IsInteger(power))
		{
			// (-1)^n is exact for any integer n, however far beyond the range of a double it is.
			return PreciseNumber.IsEvenInteger(power) ? One : NegativeOne;
		}

		bool isNegativeBase = PreciseNumber.IsNegative(Value);
		if (isNegativeBase && !PreciseNumber.IsInteger(power))
		{
			throw new ArgumentException("Cannot raise a negative number to a non-integer power.", nameof(power));
		}

		if (PreciseNumber.IsInteger(power) && Math.Abs(power.To<double>()) <= MaxExactIntegerPower)
		{
			// An integer power is an exact count, like the counting numbers in a multiplication, so the
			// result keeps the base's significant digits. Computing it by exact repeated multiplication
			// makes x.Pow(2) agree with x * x and keeps the sign of a negative base.
			BigInteger exponent = IntegerValue(power);
			PreciseNumber positivePower = ExactIntegerPower(Value, BigInteger.Abs(exponent));
			PreciseNumber exact = exponent.Sign < 0 ? PreciseNumber.Divide(PreciseNumber.One, positivePower) : positivePower;
			return exact.ToSignificantNumber(Value.SignificantDigits);
		}

		// An integer power too large to compute exactly is still exact, so it keeps the base's
		// precision, bounded by the double the result is computed in.
		int significantDigits = PreciseNumber.IsInteger(power)
			? int.Min(Value.SignificantDigits, DoubleSignificantDigits)
			: LowestSignificantDigits(this, power);

		// This computes |x|^p, so the sign of a negative base is restored for odd integer powers.
		bool isNegativeResult = isNegativeBase && PreciseNumber.IsOddInteger(power);
		return PowByLogarithm(Value, power, isNegativeResult, significantDigits);
	}

	/// <summary>
	/// Raises the magnitude of a nonzero number to a power by logarithm and exponential, which supports decimal powers.
	/// </summary>
	/// <param name="value">The nonzero base.</param>
	/// <param name="power">The power to raise the magnitude of <paramref name="value"/> to.</param>
	/// <param name="isNegative">Whether the result is negative.</param>
	/// <param name="significantDigits">The number of significant digits the result should have.</param>
	/// <returns>|<paramref name="value"/>|^<paramref name="power"/>, negated when <paramref name="isNegative"/> is set.</returns>
	private static SignificantNumber PowByLogarithm(PreciseNumber value, PreciseNumber power, bool isNegative, int significantDigits)
	{
		// |x|^p = e^(p × ln|x|), so the digits are bounded by how precisely e^(p × ln|x|) is known.
		significantDigits = CapToExponentPrecision(significantDigits, Log10OfMagnitude(value) * Math.Log(10) * power.To<double>());

		// A base outside the normal double range (subnormal, or beyond double.MaxValue) loses digits or becomes
		// infinite as a double, so its logarithm is built from its significand and exponent instead.
		double baseMagnitude = Math.Abs(value.To<double>());
		double logValue = double.IsNormal(baseMagnitude)
			? Math.Log(baseMagnitude)
			: Log10OfMagnitude(value) * Math.Log(10);
		double magnitude = Math.Exp(logValue * power.To<double>());
		if (double.IsNormal(magnitude))
		{
			double result = isNegative ? -magnitude : magnitude;
			return result.ToSignificantNumber(significantDigits);
		}

		// The base or the result is outside the range of a double, so work in base-10 logarithms
		// built from the base's significand and exponent, which never pass through a double.
		double log10Magnitude = Log10OfMagnitude(value) * power.To<double>();
		return FromLog10OfMagnitude(log10Magnitude, isNegative, significantDigits);
	}

	/// <summary>
	/// Returns the result of raising e to the specified power.
	/// </summary>
	/// <param name="power">The power to raise e to.</param>
	/// <returns>e raised to <paramref name="power"/>, rounded to the fewest significant digits of the two.</returns>
	/// <exception cref="OverflowException">Thrown when the result's power of ten is too large or too small to represent.</exception>
	public static SignificantNumber Exp(PreciseNumber power)
	{
		if (Equal(power, Zero))
		{
			return One;
		}
		else if (Equal(power, One))
		{
			return E;
		}

		// An integer power is exact, so the precision is bounded only by the double the result is
		// computed in, not by the single significant digit an integer like 2 carries.
		int significantDigits = PreciseNumber.IsInteger(power)
			? int.Min(E.SignificantDigits, DoubleSignificantDigits)
			: LowestSignificantDigits(E, power);
		significantDigits = CapToExponentPrecision(significantDigits, power.To<double>());

		double result = Math.Exp(power.To<double>());
		if (double.IsNormal(result))
		{
			return result.ToSignificantNumber(significantDigits);
		}

		// The result is outside the range of a double: e^p = 10^(p × log10(e)).
		return FromLog10OfMagnitude(power.To<double>() * Math.Log10(Math.E), isNegative: false, significantDigits);
	}

	/// <summary>
	/// Limits a significant digit count to the digits that e^<paramref name="exponent"/> computed in a
	/// <see cref="double"/> can be trusted to. The exponent carries a relative error of about 2⁻⁵³, which
	/// becomes an absolute error of |exponent| × 2⁻⁵³ in it, and so a relative error of that size in the result:
	/// every power of ten in |exponent| costs one of the double's significant digits.
	/// </summary>
	/// <param name="significantDigits">The significant digit count to limit.</param>
	/// <param name="exponent">The natural logarithm of the magnitude of the result.</param>
	/// <returns>The lower of <paramref name="significantDigits"/> and the digits the double result determines, and at least 1.</returns>
	private static int CapToExponentPrecision(int significantDigits, double exponent)
	{
		double magnitude = Math.Abs(exponent);
		int lostDigits = !double.IsFinite(magnitude)
			? DoubleSignificantDigits
			: magnitude > 1 ? (int)Math.Ceiling(Math.Log10(magnitude)) : 0;

		return int.Max(1, int.Min(significantDigits, DoubleSignificantDigits - lostDigits));
	}

	/// <summary>
	/// Computes the base-10 logarithm of the magnitude of a nonzero number from its significand and exponent, so
	/// that it works for magnitudes outside the range of a <see cref="double"/>.
	/// </summary>
	/// <param name="value">A nonzero number.</param>
	/// <returns>log10(|<paramref name="value"/>|).</returns>
	private static double Log10OfMagnitude(PreciseNumber value) =>
		BigInteger.Log10(BigInteger.Abs(value.Significand)) + value.Exponent;

	/// <summary>
	/// Builds a number from the base-10 logarithm of its magnitude, keeping the power of ten as an integer so that
	/// the result can lie outside the range of a <see cref="double"/>.
	/// </summary>
	/// <param name="log10Magnitude">log10 of the magnitude of the result.</param>
	/// <param name="isNegative">Whether the result is negative.</param>
	/// <param name="significantDigits">The number of significant digits the result should have.</param>
	/// <returns>
	/// The result, rounded to <paramref name="significantDigits"/>, or to fewer digits when the logarithm cannot
	/// determine that many: a double carries about 15 significant digits, and the integer part of the logarithm
	/// uses some of them.
	/// </returns>
	/// <exception cref="OverflowException">Thrown when the result's power of ten is too large or too small to represent.</exception>
	private static SignificantNumber FromLog10OfMagnitude(double log10Magnitude, bool isNegative, int significantDigits)
	{
		double wholePart = Math.Floor(log10Magnitude);
		if (!double.IsFinite(wholePart) || Math.Abs(wholePart) > MaxLog10Magnitude)
		{
			throw new OverflowException(log10Magnitude > 0
				? "The result is too large to represent."
				: "The result is too small to represent.");
		}

		// 10^fraction is in [1, 10), so scaling it by 10^16 gives a 17-digit significand that a double holds exactly.
		double mantissa = Math.Pow(10, log10Magnitude - wholePart);
		BigInteger significand = new(Math.Round(mantissa * 1e16));
		int powerOfTen = (int)wholePart;
		int exponent = powerOfTen - 16;

		int integerDigits = int.Abs(powerOfTen).ToString(CultureInfo.InvariantCulture).Length;
		int determinedDigits = int.Max(1, DoubleSignificantDigits - integerDigits);

		return CreateFromComponents(exponent, isNegative ? -significand : significand)
			.Value
			.ToSignificantNumber(int.Min(significantDigits, determinedDigits));
	}

	/// <summary>
	/// The number of significant decimal digits a <see cref="double"/> always represents exactly.
	/// </summary>
	private const int DoubleSignificantDigits = 15;

	/// <summary>
	/// The largest integer power <see cref="Pow"/> computes exactly. Larger powers fall back to the
	/// logarithm path, so that an extreme exponent cannot build an arbitrarily large intermediate.
	/// </summary>
	private const int MaxExactIntegerPower = 1024;

	/// <summary>
	/// The largest power of ten, in either direction, that <see cref="Pow"/> and <see cref="Exp"/> produce. It keeps the
	/// exponent of the result well inside the range of an <see cref="int"/>.
	/// </summary>
	private const int MaxLog10Magnitude = 1_000_000_000;

	/// <summary>
	/// Gets the value of an integer <see cref="PreciseNumber"/> as a <see cref="BigInteger"/>.
	/// </summary>
	/// <param name="value">A number that <see cref="PreciseNumber.IsInteger"/> reports as an integer.</param>
	/// <returns>The integer value of <paramref name="value"/>.</returns>
	private static BigInteger IntegerValue(PreciseNumber value) =>
		value.Exponent >= 0
			? value.Significand * BigInteger.Pow(10, value.Exponent)
			: value.Significand / BigInteger.Pow(10, -value.Exponent);

	/// <summary>
	/// Raises a number to a non-negative integer power by exact repeated squaring.
	/// </summary>
	/// <param name="value">The base.</param>
	/// <param name="exponent">The non-negative power.</param>
	/// <returns><paramref name="value"/> raised to <paramref name="exponent"/>, with no rounding.</returns>
	private static PreciseNumber ExactIntegerPower(PreciseNumber value, BigInteger exponent)
	{
		PreciseNumber result = PreciseNumber.One;
		PreciseNumber square = value;
		while (!exponent.IsZero)
		{
			if (!exponent.IsEven)
			{
				result = PreciseNumber.Multiply(result, square);
			}

			exponent >>= 1;
			if (!exponent.IsZero)
			{
				square = PreciseNumber.Multiply(square, square);
			}
		}

		return result;
	}

	/// <summary>
	/// Compares the value of the current instance with another <see cref="SignificantNumber"/>.
	/// </summary>
	/// <param name="other">The <see cref="SignificantNumber"/> to compare with the current instance.</param>
	/// <returns>
	/// A signed integer that indicates the relative values of the current instance and <paramref name="other"/>:
	/// <list type="bullet">
	/// <item>
	/// <description>Less than zero: The current instance is less than <paramref name="other"/>.</description>
	/// </item>
	/// <item>
	/// <description>Zero: The current instance is equal to <paramref name="other"/>.</description>
	/// </item>
	/// <item>
	/// <description>Greater than zero: The current instance is greater than <paramref name="other"/>.</description>
	/// </item>
	/// </list>
	/// </returns>
	/// <remarks>
	/// The values are compared exactly, without applying significant figure rules, so the order agrees with
	/// <c>==</c>, <c>&lt;</c> and <c>&gt;</c> and is a consistent total order for sorting. Use
	/// <see cref="CompareAtSignificance(PreciseNumber, PreciseNumber)"/> to compare at the lower of the two
	/// significant digit counts.
	/// </remarks>
	public int CompareTo(SignificantNumber other) =>
		Value.CompareTo(other.Value);

	/// <summary>
	/// Compares the current instance with an object.
	/// </summary>
	/// <param name="obj">The object to compare with the current instance.</param>
	/// <returns>
	/// A signed integer that indicates the relative values of the current instance and <paramref name="obj"/>. A
	/// <see langword="null"/> object sorts before every number.
	/// </returns>
	/// <remarks>
	/// A <see cref="SignificantNumber"/> or <see cref="PreciseNumber"/> is compared by exact value, the same as
	/// <see cref="CompareTo(SignificantNumber)"/>. Any other object is passed to <see cref="PreciseNumber.CompareTo(object)"/>.
	/// </remarks>
	public int CompareTo(object? obj) =>
		obj switch
		{
			null => 1,
			SignificantNumber significantNumber => Value.CompareTo(significantNumber.Value),
			PreciseNumber preciseNumber => Value.CompareTo(preciseNumber),
			_ => Value.CompareTo(obj),
		};

	/// <summary>
	/// Compares the value of the current instance with another number, without applying significant figure rules.
	/// </summary>
	/// <typeparam name="TInput">The type of the other number.</typeparam>
	/// <param name="other">The number to compare with the current instance.</param>
	/// <returns>A signed integer that indicates the relative values of the current instance and <paramref name="other"/>.</returns>
	public int CompareTo<TInput>(TInput other)
		where TInput : INumber<TInput> =>
		typeof(TInput) == typeof(SignificantNumber)
			? Value.CompareTo(((SignificantNumber)(object)other).Value)
			: Value.CompareTo(other);

	/// <summary>
	/// Compares the value of the current instance with another number, without applying significant figure rules.
	/// </summary>
	/// <typeparam name="TNumber">The type of the other number.</typeparam>
	/// <param name="obj">The number to compare with the current instance.</param>
	/// <returns>A signed integer that indicates the relative values of the current instance and <paramref name="obj"/>.</returns>
	public int CompareTo<TNumber>(INumber<TNumber>? obj)
		where TNumber : INumber<TNumber> =>
		obj is SignificantNumber significantNumber
			? Value.CompareTo(significantNumber.Value)
			: Value.CompareTo(obj);

	/// <summary>
	/// Determines whether the current instance holds the same value as a <see cref="PreciseNumber"/>.
	/// </summary>
	/// <param name="other">The precise number to compare with the current instance.</param>
	/// <returns><see langword="true"/> if the values are equal; otherwise, <see langword="false"/>.</returns>
	/// <remarks>
	/// The values are compared exactly, so the result agrees with <c>==</c> and with
	/// <see cref="PreciseNumber.Equals(PreciseNumber)"/> called the other way round. A <see cref="PreciseNumber"/> boxed as
	/// an <see cref="object"/> still goes to <see cref="Equals(SignificantNumber)"/> through the record's
	/// <c>Equals(object)</c>, which returns <see langword="false"/> because the object is not a
	/// <see cref="SignificantNumber"/>, even though <see cref="CompareTo(object)"/> returns zero for it.
	/// </remarks>
	public bool Equals(PreciseNumber other) =>
		Value.Equals(other);

	/// <summary>
	/// Returns the absolute value of the specified <see cref="SignificantNumber"/>.
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to compute the absolute value for.</param>
	/// <returns>The absolute value of <paramref name="value"/>.</returns>
	public static SignificantNumber Abs(SignificantNumber value) =>
		new(PreciseNumber.Abs(value.Value));

	/// <summary>
	/// Returns the absolute value of the current instance.
	/// </summary>
	/// <returns>The absolute value of the number this instance holds.</returns>
	public PreciseNumber Abs() => Value.Abs();

	/// <summary>
	/// Rounds the current instance to the specified number of decimal digits.
	/// </summary>
	/// <param name="decimalDigits">The number of digits to keep after the decimal point.</param>
	/// <returns>The rounded value.</returns>
	public PreciseNumber Round(int decimalDigits) => Value.Round(decimalDigits);

	/// <summary>
	/// Reduces the current instance to the specified number of significant digits.
	/// </summary>
	/// <param name="significantDigits">The number of significant digits to keep.</param>
	/// <returns>The reduced value.</returns>
	public PreciseNumber ReduceSignificance(int significantDigits) => Value.ReduceSignificance(significantDigits);

	/// <summary>
	/// Clamps the current instance between a minimum and a maximum.
	/// </summary>
	/// <typeparam name="TNumber">The type of the bounds.</typeparam>
	/// <param name="min">The lowest value to return.</param>
	/// <param name="max">The highest value to return.</param>
	/// <returns>The clamped value.</returns>
	public PreciseNumber Clamp<TNumber>(TNumber min, TNumber max)
		where TNumber : INumber<TNumber> =>
		typeof(TNumber) == typeof(SignificantNumber)
			? Value.Clamp(((SignificantNumber)(object)min).Value, ((SignificantNumber)(object)max).Value)
			: Value.Clamp(min, max);

	/// <summary>
	/// Returns the larger of two numbers, compared by value without applying significant figure rules.
	/// </summary>
	/// <param name="x">The first number.</param>
	/// <param name="y">The second number.</param>
	/// <returns><paramref name="x"/> when it is greater than <paramref name="y"/>; otherwise, <paramref name="y"/>.</returns>
	public static SignificantNumber Max(SignificantNumber x, SignificantNumber y) =>
		new(PreciseNumber.Max(x.Value, y.Value));

	/// <summary>
	/// Returns the smaller of two numbers, compared by value without applying significant figure rules.
	/// </summary>
	/// <param name="x">The first number.</param>
	/// <param name="y">The second number.</param>
	/// <returns><paramref name="x"/> when it is less than <paramref name="y"/>; otherwise, <paramref name="y"/>.</returns>
	public static SignificantNumber Min(SignificantNumber x, SignificantNumber y) =>
		new(PreciseNumber.Min(x.Value, y.Value));

	/// <summary>
	/// Clamps a number between a minimum and a maximum, compared by value without applying significant figure rules.
	/// </summary>
	/// <param name="value">The number to clamp.</param>
	/// <param name="min">The lowest value to return.</param>
	/// <param name="max">The highest value to return.</param>
	/// <returns>The clamped value.</returns>
	public static SignificantNumber Clamp(SignificantNumber value, SignificantNumber min, SignificantNumber max) =>
		new(PreciseNumber.Clamp(value.Value, min.Value, max.Value));

	/// <summary>
	/// Rounds a number to the specified number of decimal digits.
	/// </summary>
	/// <param name="value">The number to round.</param>
	/// <param name="decimalDigits">The number of digits to keep after the decimal point.</param>
	/// <returns>The rounded value.</returns>
	public static SignificantNumber Round(SignificantNumber value, int decimalDigits) =>
		new(PreciseNumber.Round(value.Value, decimalDigits));

	/// <summary>
	/// Returns the square of the current instance.
	/// </summary>
	/// <returns>The value multiplied by itself.</returns>
	public PreciseNumber Squared() => Value.Squared();

	/// <summary>
	/// Returns the cube of the current instance.
	/// </summary>
	/// <returns>The value multiplied by itself twice.</returns>
	public PreciseNumber Cubed() => Value.Cubed();

	/// <summary>
	/// Converts the current instance to the specified numeric type.
	/// </summary>
	/// <typeparam name="TOutput">The type to convert to.</typeparam>
	/// <returns>The converted value.</returns>
	/// <exception cref="OverflowException">Thrown when the value is outside the range of <typeparamref name="TOutput"/>.</exception>
	public TOutput To<TOutput>()
		where TOutput : INumber<TOutput> =>
		TryWrap(this, out TOutput? wrapped) ? wrapped! : Value.To<TOutput>();

	/// <summary>
	/// Converts the current instance to a string using the current culture.
	/// </summary>
	/// <returns>The string representation of the number.</returns>
	public override string ToString() => ToString(CultureInfo.CurrentCulture);

	/// <summary>
	/// Converts the current instance to a string using the specified format provider.
	/// </summary>
	/// <param name="formatProvider">
	/// An object that provides culture-specific formatting information, or <see langword="null"/> for the current culture.
	/// </param>
	/// <returns>The string representation of the number.</returns>
	public string ToString(IFormatProvider? formatProvider) =>
		PreciseNumber.ToString(Value, null, formatProvider ?? CultureInfo.CurrentCulture);

	/// <summary>
	/// Converts the current instance to a string using the specified format.
	/// </summary>
	/// <param name="format">The format to use.</param>
	/// <returns>The string representation of the number.</returns>
	/// <remarks><inheritdoc cref="ToString(string?, IFormatProvider?)" path="/remarks"/></remarks>
	public string ToString(string format) => ToString(format, null);

	/// <inheritdoc/>
	/// <remarks>
	/// The standard formats G, R, F, N and E are written from the exact value. Any other format, such as C, P or a
	/// custom pattern like <c>0.00</c>, is written the way <see cref="decimal"/> writes the same value, limited to
	/// the digits <see cref="decimal"/> holds when it can't hold it exactly. It is rounded once, at the digits the
	/// format shows, including when the format shows the last digit <see cref="decimal"/> keeps; digits past that
	/// are written as zeros. C and P write a value too large for <see cref="decimal"/> from its exact digits, in the
	/// culture's currency or percent pattern. Any other value too large
	/// for <see cref="decimal"/>, or too small for <see cref="decimal"/> to keep the 15 significant digits
	/// <see cref="double"/> would, is written the way <see cref="double"/> writes it. A value outside the
	/// normal range of <see cref="double"/> can't be written that way, so it throws rather than being written as an
	/// infinity, a zero, or a subnormal <see cref="double"/> that holds too few digits to be the same number.
	/// </remarks>
	/// <exception cref="FormatException">
	/// The format is not G, R, F, N or E, and the value is too large or too small for <see cref="double"/> to write.
	/// Use the E or G format for such a value.
	/// </exception>
	/// <param name="format">The format to use, or <see langword="null"/> for the G format.</param>
	/// <param name="formatProvider">
	/// An object that provides culture-specific formatting information, or <see langword="null"/> for the current
	/// culture, whatever the format.
	/// </param>
	public string ToString(string? format, IFormatProvider? formatProvider)
	{
		formatProvider ??= CultureInfo.CurrentCulture;
		if (IsExactFormat(format))
		{
			return PreciseNumber.ToString(Value, format, formatProvider);
		}

		if (TryToFormattingDecimal(format, formatProvider, out decimal asDecimal))
		{
			return asDecimal.ToString(format, formatProvider);
		}

		if (TryFormatCurrencyOrPercentExactly(format, formatProvider, out string? exact))
		{
			return exact;
		}

		return WithoutSignOfRoundedZero(ToFormattingDouble(format), format, formatProvider).ToString(format, formatProvider);
	}

	/// <inheritdoc/>
	/// <remarks><inheritdoc cref="ToString(string?, IFormatProvider?)" path="/remarks"/></remarks>
	public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
	{
		provider ??= CultureInfo.CurrentCulture;
		if (IsExactFormat(format))
		{
			return Value.TryFormat(destination, out charsWritten, format, provider);
		}

		if (TryToFormattingDecimal(format, provider, out decimal asDecimal))
		{
			return asDecimal.TryFormat(destination, out charsWritten, format, provider);
		}

		if (TryFormatCurrencyOrPercentExactly(format, provider, out string? exact))
		{
			if (exact.AsSpan().TryCopyTo(destination))
			{
				charsWritten = exact.Length;
				return true;
			}

			charsWritten = 0;
			return false;
		}

		return WithoutSignOfRoundedZero(ToFormattingDouble(format), format.ToString(), provider).TryFormat(destination, out charsWritten, format, provider);
	}

	/// <summary>
	/// Writes a value too large for <see cref="decimal"/> in the C or P format from its exact digits.
	/// </summary>
	/// <param name="format">The format to write.</param>
	/// <param name="provider">The format provider to write with.</param>
	/// <param name="result">The formatted value, when the method returns <see langword="true"/>.</param>
	/// <returns>
	/// <see langword="true"/> if <paramref name="format"/> is C or P, with an optional precision, and the value is too
	/// large for <see cref="decimal"/>; otherwise, <see langword="false"/>.
	/// </returns>
	/// <remarks>
	/// For C and P, <see cref="double"/> writes its own exact binary value digit for digit, so above
	/// <see cref="decimal"/>'s range every digit past about the 17th would be noise: 1.5E29 under C0 would read
	/// ¤149,999,999,999,999,995,945,819,308,032. Instead the magnitude, times 100 for P, is written in the N format
	/// with the culture's currency or percent separators, group sizes and decimal digits, and placed in the culture's
	/// currency or percent pattern, as <see cref="decimal"/> does for a value it holds. A value outside the normal
	/// range of <see cref="double"/> still throws, as it does for every other format that isn't written exactly.
	/// </remarks>
	private bool TryFormatCurrencyOrPercentExactly(ReadOnlySpan<char> format, IFormatProvider provider, [NotNullWhen(true)] out string? result)
	{
		result = null;
		if (format.IsEmpty || char.ToUpperInvariant(format[0]) is not ('C' or 'P'))
		{
			return false;
		}

		ReadOnlySpan<char> precisionText = format[1..];
		foreach (char digit in precisionText)
		{
			if (!char.IsAsciiDigit(digit))
			{
				return false;
			}
		}

		PreciseNumber magnitude = PreciseNumber.Abs(Value);
		if (magnitude <= DecimalMaxValue)
		{
			return false;
		}

		_ = ToFormattingDouble(format);

		bool percent = char.ToUpperInvariant(format[0]) == 'P';
		NumberFormatInfo info = NumberFormatInfo.GetInstance(provider);
		if (percent)
		{
			magnitude *= Hundred;
		}

		string number = PreciseNumber.ToString(magnitude, NumberFormatFor(precisionText, info, percent), NumberInfoFor(info, percent));
		string pattern = PatternFor(info, percent, PreciseNumber.IsNegative(Value));

		StringBuilder builder = new(pattern.Length + number.Length + 8);
		foreach (char part in pattern)
		{
			_ = part switch
			{
				'n' => builder.Append(number),
				'$' => builder.Append(info.CurrencySymbol),
				'%' => builder.Append(info.PercentSymbol),
				'-' => builder.Append(info.NegativeSign),
				_ => builder.Append(part),
			};
		}

		result = builder.ToString();
		return true;
	}

	/// <summary>
	/// Builds the N format that writes a C or P value's number part, with the format's precision or else the culture's
	/// currency or percent decimal digits.
	/// </summary>
	private static string NumberFormatFor(ReadOnlySpan<char> precisionText, NumberFormatInfo info, bool percent)
	{
		int decimalDigits;
		if (!precisionText.IsEmpty)
		{
			decimalDigits = int.Parse(precisionText.ToString(), NumberStyles.None, CultureInfo.InvariantCulture);
		}
		else if (percent)
		{
			decimalDigits = info.PercentDecimalDigits;
		}
		else
		{
			decimalDigits = info.CurrencyDecimalDigits;
		}

		return "N" + decimalDigits.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>
	/// Copies <paramref name="info"/> with its number separators and group sizes taken from its currency or percent ones.
	/// </summary>
	private static NumberFormatInfo NumberInfoFor(NumberFormatInfo info, bool percent)
	{
		NumberFormatInfo numberInfo = (NumberFormatInfo)info.Clone();
		if (percent)
		{
			numberInfo.NumberDecimalSeparator = info.PercentDecimalSeparator;
			numberInfo.NumberGroupSeparator = info.PercentGroupSeparator;
			numberInfo.NumberGroupSizes = info.PercentGroupSizes;
		}
		else
		{
			numberInfo.NumberDecimalSeparator = info.CurrencyDecimalSeparator;
			numberInfo.NumberGroupSeparator = info.CurrencyGroupSeparator;
			numberInfo.NumberGroupSizes = info.CurrencyGroupSizes;
		}

		return numberInfo;
	}

	/// <summary>
	/// Picks the culture's currency or percent pattern for a positive or negative value.
	/// </summary>
	private static string PatternFor(NumberFormatInfo info, bool percent, bool negative)
	{
		if (percent)
		{
			return negative ? PercentNegativePatterns[info.PercentNegativePattern] : PercentPositivePatterns[info.PercentPositivePattern];
		}

		return negative ? CurrencyNegativePatterns[info.CurrencyNegativePattern] : CurrencyPositivePatterns[info.CurrencyPositivePattern];
	}

	private static readonly PreciseNumber Hundred = 100.ToPreciseNumber();

	// The patterns NumberFormatInfo's pattern properties index, as .NET writes them: n is the number, $ the currency
	// symbol, % the percent symbol and - the negative sign.
	private static readonly string[] CurrencyPositivePatterns = ["$n", "n$", "$ n", "n $"];

	private static readonly string[] CurrencyNegativePatterns =
	[
		"($n)", "-$n", "$-n", "$n-", "(n$)", "-n$", "n-$", "n$-", "-n $", "-$ n", "n $-", "$ n-", "$ -n", "n- $", "($ n)", "(n $)", "$- n",
	];

	private static readonly string[] PercentPositivePatterns = ["n %", "n%", "%n", "% n"];

	private static readonly string[] PercentNegativePatterns =
	[
		"-n %", "-n%", "-%n", "%-n", "%n-", "n-%", "n%-", "-% n", "n %-", "% n-", "% -n", "n- %",
	];

	/// <summary>
	/// Determines whether a format is one that <see cref="PreciseNumber"/> writes from the exact value: empty, or
	/// G, R, F, N or E, in either case, optionally followed by a precision.
	/// </summary>
	/// <param name="format">The format to check.</param>
	/// <returns><see langword="true"/> if <see cref="PreciseNumber"/> handles <paramref name="format"/>; otherwise, <see langword="false"/>.</returns>
	private static bool IsExactFormat(ReadOnlySpan<char> format)
	{
		if (format.IsEmpty)
		{
			return true;
		}

		if (char.ToUpperInvariant(format[0]) is not ('G' or 'R' or 'F' or 'N' or 'E'))
		{
			return false;
		}

		foreach (char digit in format[1..])
		{
			if (!char.IsAsciiDigit(digit))
			{
				return false;
			}
		}

		return true;
	}

	/// <summary>
	/// Converts the current instance to the <see cref="decimal"/> that formats it, when <see cref="decimal"/> holds it
	/// exactly or keeps at least as many significant digits as <see cref="double"/> would.
	/// </summary>
	/// <param name="format">The format the <see cref="decimal"/> will be written in.</param>
	/// <param name="provider">The format provider it will be written with.</param>
	/// <param name="asDecimal">The value as a <see cref="decimal"/>, when the method returns <see langword="true"/>.</param>
	/// <returns><see langword="true"/> if the value should be formatted as <paramref name="asDecimal"/>; otherwise, <see langword="false"/>.</returns>
	/// <remarks>
	/// When <see cref="decimal"/> can't hold the value, it lies strictly between two neighbouring <see cref="decimal"/>
	/// values, <c>low</c> (toward zero) and <c>high</c>. Formatting rounds, so it never decreases as the value grows:
	/// <list type="bullet">
	/// <item>If <c>low</c> and <c>high</c> are written the same, the value is written that way too, so <c>low</c> is
	/// used. This is the usual case, a format showing fewer digits than <see cref="decimal"/> keeps. Rounding the
	/// value to <see cref="decimal"/> first would round twice: <c>1.00499…9</c> would become <c>1.005</c> and then
	/// <c>1.01</c> under <c>C2</c>.</item>
	/// <item>If they are written differently and the format shows the last digit <see cref="decimal"/> keeps, the
	/// dropped digits decide how that digit rounds, so the value is rounded to <see cref="decimal"/>, half away from
	/// zero as <see cref="decimal"/> rounds when it formats. Truncating there gave <c>…789</c> for <c>…789.6</c>
	/// under <c>0</c>.</item>
	/// <item>Otherwise <c>high</c> is the halfway point of a coarser digit the format shows. The value is below it,
	/// so <c>low</c> is used.</item>
	/// </list>
	/// The format shows the last kept digit exactly when <c>low</c> and the <see cref="decimal"/> just below it are
	/// written differently. A halfway point of a coarser digit is at least ten of those steps from the next.
	/// </remarks>
	private bool TryToFormattingDecimal(ReadOnlySpan<char> format, IFormatProvider provider, out decimal asDecimal)
	{
		PreciseNumber magnitude = PreciseNumber.Abs(Value);
		if (magnitude > DecimalMaxValue)
		{
			asDecimal = default;
			return false;
		}

		DecimalDigits digits = SplitToDecimal(Value);
		asDecimal = digits.ToDecimal(0);
		if (digits.Dropped == DroppedDigits.None)
		{
			return true;
		}

		if (magnitude < DecimalFormattingMinMagnitude)
		{
			return false;
		}

		string? formatText = format.IsEmpty ? null : format.ToString();
		string lowText = asDecimal.ToString(formatText, provider);
		decimal high = digits.ToDecimal(1);
		if (lowText == high.ToString(formatText, provider))
		{
			return true;
		}

		bool showsLastDigit = lowText != digits.ToDecimal(-1).ToString(formatText, provider);
		if (showsLastDigit && digits.Dropped == DroppedDigits.HalfOrMore)
		{
			asDecimal = high;
		}

		return true;
	}

	/// <summary>
	/// How the digits dropped to fit a value in <see cref="decimal"/> compare with half of its last kept digit.
	/// </summary>
	private enum DroppedDigits
	{
		/// <summary>No non-zero digit was dropped.</summary>
		None,

		/// <summary>The dropped digits are less than half of the last kept digit.</summary>
		LessThanHalf,

		/// <summary>The dropped digits are at least half of the last kept digit.</summary>
		HalfOrMore,
	}

	/// <summary>
	/// A value cut to the digits <see cref="decimal"/> holds, toward zero.
	/// </summary>
	/// <param name="Mantissa">The magnitude of the digits kept, as an integer.</param>
	/// <param name="Scale">The number of decimal places the digits kept have.</param>
	/// <param name="Negative">Whether the value is negative.</param>
	/// <param name="Dropped">How the digits dropped compare with half of the last one kept.</param>
	private readonly record struct DecimalDigits(BigInteger Mantissa, int Scale, bool Negative, DroppedDigits Dropped)
	{
		/// <summary>
		/// Builds the <see cref="decimal"/> whose magnitude is <paramref name="steps"/> of the last kept digit away
		/// from the digits kept.
		/// </summary>
		/// <param name="steps">How many of the last kept digit to add to the magnitude.</param>
		/// <returns>The <see cref="decimal"/>.</returns>
		public decimal ToDecimal(int steps)
		{
			BigInteger mantissa = Mantissa + steps;
			byte[] bytes = new byte[12];
			mantissa.TryWriteBytes(bytes, out _, isUnsigned: true, isBigEndian: false);
			return new decimal(
				BitConverter.ToInt32(bytes, 0),
				BitConverter.ToInt32(bytes, 4),
				BitConverter.ToInt32(bytes, 8),
				Negative,
				(byte)Scale);
		}
	}

	/// <summary>
	/// Cuts a value no larger in magnitude than <see cref="decimal.MaxValue"/> to the digits <see cref="decimal"/>
	/// holds, toward zero, recording how the dropped digits compare with half of the last one kept.
	/// </summary>
	/// <remarks>
	/// When digits are dropped, one more is dropped if needed so that the <see cref="decimal"/> one step further from
	/// zero can still be built.
	/// </remarks>
	/// <param name="value">The value to cut.</param>
	/// <returns>The digits kept and how the dropped ones compare with half of the last one kept.</returns>
	private static DecimalDigits SplitToDecimal(PreciseNumber value)
	{
		bool isNegative = value.Significand.Sign < 0;
		BigInteger significand = BigInteger.Abs(value.Significand);
		if (value.Exponent >= 0)
		{
			return new(significand * BigInteger.Pow(10, value.Exponent), 0, isNegative, DroppedDigits.None);
		}

		int scale = -value.Exponent;
		int drop = Math.Max(scale - DecimalMaxScale, 0);
		while (true)
		{
			BigInteger divisor = BigInteger.Pow(10, drop);
			BigInteger mantissa = BigInteger.DivRem(significand, divisor, out BigInteger remainder);
			bool fits = remainder.IsZero ? mantissa <= DecimalMaxMantissa : mantissa < DecimalMaxMantissa;
			if (fits || drop == scale)
			{
				DroppedDigits dropped = DroppedDigits.None;
				if (!remainder.IsZero)
				{
					dropped = remainder * 2 >= divisor ? DroppedDigits.HalfOrMore : DroppedDigits.LessThanHalf;
				}

				return new(mantissa, scale - drop, isNegative, dropped);
			}

			drop++;
		}
	}

	/// <summary>
	/// The most decimal places a <see cref="decimal"/> holds.
	/// </summary>
	private const int DecimalMaxScale = 28;

	/// <summary>
	/// The largest 96-bit integer a <see cref="decimal"/> scales.
	/// </summary>
	private static readonly BigInteger DecimalMaxMantissa = (BigInteger.One << 96) - 1;

	/// <summary>
	/// Converts the current instance to the <see cref="double"/> that formats it.
	/// </summary>
	/// <param name="format">The format being written, for the exception message.</param>
	/// <returns>The value as a <see cref="double"/>.</returns>
	/// <remarks>
	/// A subnormal <see cref="double"/> keeps fewer significant bits the smaller it is (4.9E-324 keeps one), so it would
	/// be written as a different number: 3E-324 as 4.9E-324. Such a value is refused like one that underflows to zero.
	/// </remarks>
	/// <exception cref="FormatException">
	/// The value overflows <see cref="double"/> to an infinity, or underflows it to a subnormal value or zero.
	/// </exception>
	private double ToFormattingDouble(ReadOnlySpan<char> format)
	{
		double asDouble = Value.To<double>();
		if (double.IsInfinity(asDouble) || double.IsSubnormal(asDouble) || (asDouble == 0 && !PreciseNumber.IsZero(Value)))
		{
			throw new FormatException(
				$"The format \"{format}\" can't write {PreciseNumber.ToString(Value, "E", CultureInfo.InvariantCulture)}, which is outside the range of double. Use the E or G format instead.");
		}

		return asDouble;
	}

	/// <summary>
	/// Replaces a negative <see cref="double"/> that rounds to zero in <paramref name="format"/> with zero, so it is
	/// written without a minus sign or currency parentheses, as the F and N formats and <see cref="decimal"/> write it.
	/// </summary>
	/// <param name="value">The value about to be formatted.</param>
	/// <param name="format">The format it will be written in.</param>
	/// <param name="provider">The format provider it will be written with.</param>
	/// <returns>Zero if <paramref name="value"/> is negative and its magnitude is written the same as zero; otherwise, <paramref name="value"/>.</returns>
	/// <remarks>
	/// <see cref="double"/> keeps the sign of a value that rounds to zero: <c>(-1E-30).ToString("0.00")</c> is
	/// <c>"-0.00"</c> and <c>(-1E-30).ToString("C")</c> is <c>"(¤0.00)"</c>. Comparing the magnitude's text with zero's
	/// asks the format itself whether the value rounds to zero, whatever its precision. A custom pattern with a zero
	/// section already writes that section for such a value, so its magnitude doesn't match zero's text and the value
	/// is left as it is.
	/// </remarks>
	private static double WithoutSignOfRoundedZero(double value, string? format, IFormatProvider? provider) =>
		value < 0 && (-value).ToString(format, provider) == 0d.ToString(format, provider) ? 0d : value;

	/// <summary>
	/// The largest <see cref="decimal"/>, as a <see cref="PreciseNumber"/>.
	/// </summary>
	private static readonly PreciseNumber DecimalMaxValue = decimal.MaxValue.ToPreciseNumber();

	/// <summary>
	/// The smallest magnitude at which <see cref="decimal"/>, with its 28 decimal places, still keeps 16 significant
	/// digits: at least the 15 that <see cref="double"/> formats a custom pattern from.
	/// </summary>
	private static readonly PreciseNumber DecimalFormattingMinMagnitude = 1e-13m.ToPreciseNumber();

	/// <summary>
	/// Determines whether the specified <see cref="SignificantNumber"/> is canonical.
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to check.</param>
	/// <returns><see langword="true"/> if the <paramref name="value"/> is canonical; otherwise, <see langword="false"/>.</returns>
	public static bool IsCanonical(SignificantNumber value) =>
		PreciseNumber.IsCanonical(value.Value);

	/// <summary>
	/// Determines whether the specified <see cref="SignificantNumber"/> is a complex number.
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to check.</param>
	/// <returns><see langword="true"/> if the <paramref name="value"/> is a complex number; otherwise, <see langword="false"/>.</returns>
	public static bool IsComplexNumber(SignificantNumber value) =>
		PreciseNumber.IsComplexNumber(value.Value);

	/// <summary>
	/// Determines whether the specified <see cref="SignificantNumber"/> is an even integer.
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to check.</param>
	/// <returns><see langword="true"/> if the <paramref name="value"/> is an even integer; otherwise, <see langword="false"/>.</returns>
	public static bool IsEvenInteger(SignificantNumber value) =>
		PreciseNumber.IsEvenInteger(value.Value);

	/// <summary>
	/// Determines whether the specified <see cref="SignificantNumber"/> is finite.
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to check.</param>
	/// <returns><see langword="true"/> if the <paramref name="value"/> is finite; otherwise, <see langword="false"/>.</returns>
	public static bool IsFinite(SignificantNumber value) =>
		PreciseNumber.IsFinite(value.Value);

	/// <summary>
	/// Determines whether the specified <see cref="SignificantNumber"/> is an imaginary number.
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to check.</param>
	/// <returns><see langword="true"/> if the <paramref name="value"/> is an imaginary number; otherwise, <see langword="false"/>.</returns>
	public static bool IsImaginaryNumber(SignificantNumber value) =>
		PreciseNumber.IsImaginaryNumber(value.Value);

	/// <summary>
	/// Determines whether the specified <see cref="SignificantNumber"/> represents infinity.
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to check.</param>
	/// <returns><see langword="true"/> if the <paramref name="value"/> represents infinity; otherwise, <see langword="false"/>.</returns>
	public static bool IsInfinity(SignificantNumber value) =>
		PreciseNumber.IsInfinity(value.Value);

	/// <summary>
	/// Determines whether the specified <see cref="SignificantNumber"/> is an integer.
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to check.</param>
	/// <returns><see langword="true"/> if the <paramref name="value"/> is an integer; otherwise, <see langword="false"/>.</returns>
	public static bool IsInteger(SignificantNumber value) =>
		PreciseNumber.IsInteger(value.Value);

	/// <summary>
	/// Determines whether the specified <see cref="SignificantNumber"/> is not a number (NaN).
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to check.</param>
	/// <returns><see langword="true"/> if the <paramref name="value"/> is NaN; otherwise, <see langword="false"/>.</returns>
	public static bool IsNaN(SignificantNumber value) =>
		PreciseNumber.IsNaN(value.Value);

	/// <summary>
	/// Determines whether the specified <see cref="SignificantNumber"/> is negative.
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to check.</param>
	/// <returns><see langword="true"/> if the <paramref name="value"/> is negative; otherwise, <see langword="false"/>.</returns>
	public static bool IsNegative(SignificantNumber value) =>
		PreciseNumber.IsNegative(value.Value);

	/// <summary>
	/// Determines whether the specified <see cref="SignificantNumber"/> represents negative infinity.
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to check.</param>
	/// <returns><see langword="true"/> if the <paramref name="value"/> represents negative infinity; otherwise, <see langword="false"/>.</returns>
	public static bool IsNegativeInfinity(SignificantNumber value) =>
		PreciseNumber.IsNegativeInfinity(value.Value);

	/// <summary>
	/// Determines whether the specified <see cref="SignificantNumber"/> is a normal number.
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to check.</param>
	/// <returns><see langword="true"/> if the <paramref name="value"/> is a normal number; otherwise, <see langword="false"/>.</returns>
	public static bool IsNormal(SignificantNumber value) =>
		PreciseNumber.IsNormal(value.Value);

	/// <summary>
	/// Determines whether the specified <see cref="SignificantNumber"/> is an odd integer.
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to check.</param>
	/// <returns><see langword="true"/> if the <paramref name="value"/> is an odd integer; otherwise, <see langword="false"/>.</returns>
	public static bool IsOddInteger(SignificantNumber value) =>
		PreciseNumber.IsOddInteger(value.Value);

	/// <summary>
	/// Determines whether the specified <see cref="SignificantNumber"/> is positive.
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to check.</param>
	/// <returns><see langword="true"/> if the <paramref name="value"/> is positive; otherwise, <see langword="false"/>.</returns>
	public static bool IsPositive(SignificantNumber value) =>
		PreciseNumber.IsPositive(value.Value);

	/// <summary>
	/// Determines whether the specified <see cref="SignificantNumber"/> represents positive infinity.
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to check.</param>
	/// <returns><see langword="true"/> if the <paramref name="value"/> represents positive infinity; otherwise, <see langword="false"/>.</returns>
	public static bool IsPositiveInfinity(SignificantNumber value) =>
		PreciseNumber.IsPositiveInfinity(value.Value);

	/// <summary>
	/// Determines whether the specified <see cref="SignificantNumber"/> is a real number.
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to check.</param>
	/// <returns><see langword="true"/> if the <paramref name="value"/> is a real number; otherwise, <see langword="false"/>.</returns>
	public static bool IsRealNumber(SignificantNumber value) =>
		PreciseNumber.IsRealNumber(value.Value);

	/// <summary>
	/// Determines whether the specified <see cref="SignificantNumber"/> is subnormal.
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to check.</param>
	/// <returns><see langword="true"/> if the <paramref name="value"/> is subnormal; otherwise, <see langword="false"/>.</returns>
	public static bool IsSubnormal(SignificantNumber value) =>
		PreciseNumber.IsSubnormal(value.Value);

	/// <summary>
	/// Determines whether the specified <see cref="SignificantNumber"/> is zero.
	/// </summary>
	/// <param name="value">The <see cref="SignificantNumber"/> to check.</param>
	/// <returns><see langword="true"/> if the <paramref name="value"/> is zero; otherwise, <see langword="false"/>.</returns>
	public static bool IsZero(SignificantNumber value) =>
		PreciseNumber.IsZero(value.Value);

	/// <summary>
	/// Returns the larger magnitude of two <see cref="SignificantNumber"/> instances.
	/// </summary>
	/// <param name="x">The first <see cref="SignificantNumber"/> to compare.</param>
	/// <param name="y">The second <see cref="SignificantNumber"/> to compare.</param>
	/// <returns>The <see cref="SignificantNumber"/> with the larger magnitude.</returns>
	public static SignificantNumber MaxMagnitude(SignificantNumber x, SignificantNumber y) =>
		new(PreciseNumber.MaxMagnitude(x.Value, y.Value));

	/// <summary>
	/// Returns the larger magnitude of two <see cref="SignificantNumber"/> instances, or the first one if both have the same magnitude.
	/// </summary>
	/// <param name="x">The first <see cref="SignificantNumber"/> to compare.</param>
	/// <param name="y">The second <see cref="SignificantNumber"/> to compare.</param>
	/// <returns>The <see cref="SignificantNumber"/> with the larger magnitude, or <paramref name="x"/> if both have the same magnitude.</returns>
	public static SignificantNumber MaxMagnitudeNumber(SignificantNumber x, SignificantNumber y) =>
		new(PreciseNumber.MaxMagnitudeNumber(x.Value, y.Value));

	/// <summary>
	/// Returns the smaller magnitude of two <see cref="SignificantNumber"/> instances.
	/// </summary>
	/// <param name="x">The first <see cref="SignificantNumber"/> to compare.</param>
	/// <param name="y">The second <see cref="SignificantNumber"/> to compare.</param>
	/// <returns>The <see cref="SignificantNumber"/> with the smaller magnitude.</returns>
	public static SignificantNumber MinMagnitude(SignificantNumber x, SignificantNumber y) =>
		new(PreciseNumber.MinMagnitude(x.Value, y.Value));

	/// <summary>
	/// Returns the smaller magnitude of two <see cref="SignificantNumber"/> instances, or the first one if both have the same magnitude.
	/// </summary>
	/// <param name="x">The first <see cref="SignificantNumber"/> to compare.</param>
	/// <param name="y">The second <see cref="SignificantNumber"/> to compare.</param>
	/// <returns>The <see cref="SignificantNumber"/> with the smaller magnitude, or <paramref name="x"/> if both have the same magnitude.</returns>
	public static SignificantNumber MinMagnitudeNumber(SignificantNumber x, SignificantNumber y) =>
		new(PreciseNumber.MinMagnitudeNumber(x.Value, y.Value));

	/// <summary>
	/// Parses a span of characters into a <see cref="SignificantNumber"/> using the specified style and format provider.
	/// </summary>
	/// <param name="s">The span of characters to parse.</param>
	/// <param name="style">A bitwise combination of enumeration values that indicates the permitted format of <paramref name="s"/>.</param>
	/// <param name="provider">An object that provides culture-specific formatting information, or <see langword="null"/> for the current culture.</param>
	/// <returns>A <see cref="SignificantNumber"/> parsed from the input span.</returns>
	public static SignificantNumber Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) =>
		new(PreciseNumber.Parse(s, style, provider ?? CultureInfo.CurrentCulture));

	/// <summary>
	/// Parses a string into a <see cref="SignificantNumber"/> using the specified style and format provider.
	/// </summary>
	/// <param name="s">The string to parse.</param>
	/// <param name="style">A bitwise combination of enumeration values that indicates the permitted format of <paramref name="s"/>.</param>
	/// <param name="provider">An object that provides culture-specific formatting information, or <see langword="null"/> for the current culture.</param>
	/// <returns>A <see cref="SignificantNumber"/> parsed from the input string.</returns>
	public static SignificantNumber Parse(string s, NumberStyles style, IFormatProvider? provider) =>
		new(PreciseNumber.Parse(s, style, provider ?? CultureInfo.CurrentCulture));

	/// <summary>
	/// Parses a span of characters into a <see cref="SignificantNumber"/> using the specified format provider.
	/// </summary>
	/// <param name="s">The span of characters to parse.</param>
	/// <param name="provider">An object that provides culture-specific formatting information, or <see langword="null"/> for the current culture.</param>
	/// <returns>A <see cref="SignificantNumber"/> parsed from the input span.</returns>
	/// <exception cref="FormatException">Thrown when the input span is not in a valid format.</exception>
	public static SignificantNumber Parse(ReadOnlySpan<char> s, IFormatProvider? provider) =>
		new(PreciseNumber.Parse(s, provider ?? CultureInfo.CurrentCulture));

	/// <summary>
	/// Parses a string into a <see cref="SignificantNumber"/> using the specified format provider.
	/// </summary>
	/// <param name="s">The string to parse.</param>
	/// <param name="provider">An object that provides culture-specific formatting information, or <see langword="null"/> for the current culture.</param>
	/// <returns>A <see cref="SignificantNumber"/> parsed from the input string.</returns>
	/// <exception cref="FormatException">Thrown when the input string is not in a valid format.</exception>
	public static SignificantNumber Parse(string s, IFormatProvider? provider) =>
		new(PreciseNumber.Parse(s, provider ?? CultureInfo.CurrentCulture));

	/// <summary>
	/// Attempts to parse a span of characters into a <see cref="SignificantNumber"/> using the specified style and format provider.
	/// </summary>
	/// <param name="s">The span of characters to parse.</param>
	/// <param name="style">A bitwise combination of enumeration values that indicates the permitted format of <paramref name="s"/>.</param>
	/// <param name="provider">An object that provides culture-specific formatting information, or <see langword="null"/> for the current culture.</param>
	/// <param name="result">When this method returns, contains the parsed number if parsing succeeded, or zero if it failed.</param>
	/// <returns><see langword="true"/> if the parsing succeeded; otherwise, <see langword="false"/>.</returns>
	public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out SignificantNumber result)
	{
		bool parsed = PreciseNumber.TryParse(s, style, provider ?? CultureInfo.CurrentCulture, out PreciseNumber preciseResult);
		result = new(preciseResult);
		return parsed;
	}

	/// <summary>
	/// Attempts to parse a string into a <see cref="SignificantNumber"/> using the specified style and format provider.
	/// </summary>
	/// <param name="s">The string to parse.</param>
	/// <param name="style">A bitwise combination of enumeration values that indicates the permitted format of <paramref name="s"/>.</param>
	/// <param name="provider">An object that provides culture-specific formatting information, or <see langword="null"/> for the current culture.</param>
	/// <param name="result">When this method returns, contains the parsed number if parsing succeeded, or zero if it failed.</param>
	/// <returns><see langword="true"/> if the parsing succeeded; otherwise, <see langword="false"/>.</returns>
	public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out SignificantNumber result)
	{
		bool parsed = PreciseNumber.TryParse(s, style, provider ?? CultureInfo.CurrentCulture, out PreciseNumber preciseResult);
		result = new(preciseResult);
		return parsed;
	}

	/// <summary>
	/// Attempts to parse a span of characters into a <see cref="SignificantNumber"/> using the specified format provider.
	/// </summary>
	/// <param name="s">The span of characters to parse.</param>
	/// <param name="provider">An object that provides culture-specific formatting information, or <see langword="null"/> for the current culture.</param>
	/// <param name="result">When this method returns, contains the parsed number if parsing succeeded, or zero if it failed.</param>
	/// <returns><see langword="true"/> if the parsing succeeded; otherwise, <see langword="false"/>.</returns>
	public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out SignificantNumber result)
	{
		bool parsed = PreciseNumber.TryParse(s, provider ?? CultureInfo.CurrentCulture, out PreciseNumber preciseResult);
		result = new(preciseResult);
		return parsed;
	}

	/// <summary>
	/// Attempts to parse a string into a <see cref="SignificantNumber"/> using the specified format provider.
	/// </summary>
	/// <param name="s">The string to parse.</param>
	/// <param name="provider">An object that provides culture-specific formatting information, or <see langword="null"/> for the current culture.</param>
	/// <param name="result">When this method returns, contains the parsed number if parsing succeeded, or zero if it failed.</param>
	/// <returns><see langword="true"/> if the parsing succeeded; otherwise, <see langword="false"/>.</returns>
	public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out SignificantNumber result)
	{
		bool parsed = PreciseNumber.TryParse(s, provider ?? CultureInfo.CurrentCulture, out PreciseNumber preciseResult);
		result = new(preciseResult);
		return parsed;
	}

	/// <summary>
	/// Attempts to convert a value of type <typeparamref name="TOther"/> to a <see cref="SignificantNumber"/> using a checked conversion.
	/// </summary>
	/// <typeparam name="TOther">The type of the value to convert.</typeparam>
	/// <param name="value">The value to convert.</param>
	/// <param name="result">When this method returns, contains the converted number if the conversion succeeded, or zero if it failed.</param>
	/// <returns><see langword="true"/> if the conversion succeeded; <see langword="false"/> if <typeparamref name="TOther"/> isn't supported.</returns>
	/// <remarks>Follows <see cref="PreciseNumber.TryConvertFromChecked{TOther}(TOther, out PreciseNumber)"/>.</remarks>
	public static bool TryConvertFromChecked<TOther>(TOther value, out SignificantNumber result)
		where TOther : INumberBase<TOther>
	{
		if (TryUnwrap(value, out result))
		{
			return true;
		}

		bool converted = PreciseNumber.TryConvertFromChecked(value, out PreciseNumber preciseResult);
		result = new(preciseResult);
		return converted;
	}

	/// <summary>
	/// Attempts to convert a value of type <typeparamref name="TOther"/> to a <see cref="SignificantNumber"/> using a saturating conversion.
	/// </summary>
	/// <typeparam name="TOther">The type of the value to convert.</typeparam>
	/// <param name="value">The value to convert.</param>
	/// <param name="result">When this method returns, contains the converted number if the conversion succeeded, or zero if it failed.</param>
	/// <returns><see langword="true"/> if the conversion succeeded; <see langword="false"/> if <typeparamref name="TOther"/> isn't supported.</returns>
	/// <remarks>Follows <see cref="PreciseNumber.TryConvertFromSaturating{TOther}(TOther, out PreciseNumber)"/>.</remarks>
	public static bool TryConvertFromSaturating<TOther>(TOther value, out SignificantNumber result)
		where TOther : INumberBase<TOther>
	{
		if (TryUnwrap(value, out result))
		{
			return true;
		}

		bool converted = PreciseNumber.TryConvertFromSaturating(value, out PreciseNumber preciseResult);
		result = new(preciseResult);
		return converted;
	}

	/// <summary>
	/// Attempts to convert a value of type <typeparamref name="TOther"/> to a <see cref="SignificantNumber"/> using a truncating conversion.
	/// </summary>
	/// <typeparam name="TOther">The type of the value to convert.</typeparam>
	/// <param name="value">The value to convert.</param>
	/// <param name="result">When this method returns, contains the converted number if the conversion succeeded, or zero if it failed.</param>
	/// <returns><see langword="true"/> if the conversion succeeded; <see langword="false"/> if <typeparamref name="TOther"/> isn't supported.</returns>
	/// <remarks>Follows <see cref="PreciseNumber.TryConvertFromTruncating{TOther}(TOther, out PreciseNumber)"/>.</remarks>
	public static bool TryConvertFromTruncating<TOther>(TOther value, out SignificantNumber result)
		where TOther : INumberBase<TOther>
	{
		if (TryUnwrap(value, out result))
		{
			return true;
		}

		bool converted = PreciseNumber.TryConvertFromTruncating(value, out PreciseNumber preciseResult);
		result = new(preciseResult);
		return converted;
	}

	/// <summary>
	/// Attempts to convert a <see cref="SignificantNumber"/> to a value of type <typeparamref name="TOther"/> using a checked conversion.
	/// </summary>
	/// <typeparam name="TOther">The type to convert to.</typeparam>
	/// <param name="value">The <see cref="SignificantNumber"/> to convert.</param>
	/// <param name="result">When this method returns, contains the converted value if the conversion succeeded.</param>
	/// <returns><see langword="true"/> if the conversion succeeded; <see langword="false"/> if <typeparamref name="TOther"/> isn't supported.</returns>
	/// <remarks>Follows <see cref="PreciseNumber.TryConvertToChecked{TOther}(PreciseNumber, out TOther)"/>.</remarks>
	public static bool TryConvertToChecked<TOther>(SignificantNumber value, [MaybeNullWhen(false)] out TOther result)
		where TOther : INumberBase<TOther> =>
		TryWrap(value, out result) || PreciseNumber.TryConvertToChecked(value.Value, out result);

	/// <summary>
	/// Attempts to convert a <see cref="SignificantNumber"/> to a value of type <typeparamref name="TOther"/> using a saturating conversion.
	/// </summary>
	/// <typeparam name="TOther">The type to convert to.</typeparam>
	/// <param name="value">The <see cref="SignificantNumber"/> to convert.</param>
	/// <param name="result">When this method returns, contains the converted value if the conversion succeeded.</param>
	/// <returns><see langword="true"/> if the conversion succeeded; <see langword="false"/> if <typeparamref name="TOther"/> isn't supported.</returns>
	/// <remarks>Follows <see cref="PreciseNumber.TryConvertToSaturating{TOther}(PreciseNumber, out TOther)"/>.</remarks>
	public static bool TryConvertToSaturating<TOther>(SignificantNumber value, [MaybeNullWhen(false)] out TOther result)
		where TOther : INumberBase<TOther> =>
		TryWrap(value, out result) || PreciseNumber.TryConvertToSaturating(value.Value, out result);

	/// <summary>
	/// Attempts to convert a <see cref="SignificantNumber"/> to a value of type <typeparamref name="TOther"/> using a truncating conversion.
	/// </summary>
	/// <typeparam name="TOther">The type to convert to.</typeparam>
	/// <param name="value">The <see cref="SignificantNumber"/> to convert.</param>
	/// <param name="result">When this method returns, contains the converted value if the conversion succeeded.</param>
	/// <returns><see langword="true"/> if the conversion succeeded; <see langword="false"/> if <typeparamref name="TOther"/> isn't supported.</returns>
	/// <remarks>Follows <see cref="PreciseNumber.TryConvertToTruncating{TOther}(PreciseNumber, out TOther)"/>.</remarks>
	public static bool TryConvertToTruncating<TOther>(SignificantNumber value, [MaybeNullWhen(false)] out TOther result)
		where TOther : INumberBase<TOther> =>
		TryWrap(value, out result) || PreciseNumber.TryConvertToTruncating(value.Value, out result);

	/// <summary>
	/// Converts a <see cref="SignificantNumber"/> or <see cref="PreciseNumber"/> without going through
	/// <see cref="PreciseNumber"/>'s conversions, which don't recognize <see cref="SignificantNumber"/>.
	/// </summary>
	/// <typeparam name="TOther">The type of the value to convert.</typeparam>
	/// <param name="value">The value to convert.</param>
	/// <param name="result">When this method returns, contains the converted number, or zero for any other type.</param>
	/// <returns><see langword="true"/> when <typeparamref name="TOther"/> is one of the two types.</returns>
	private static bool TryUnwrap<TOther>(TOther value, out SignificantNumber result)
	{
		if (typeof(TOther) == typeof(SignificantNumber))
		{
			result = (SignificantNumber)(object)value!;
			return true;
		}

		if (typeof(TOther) == typeof(PreciseNumber))
		{
			result = new((PreciseNumber)(object)value!);
			return true;
		}

		result = default;
		return false;
	}

	/// <summary>
	/// Converts to a <see cref="SignificantNumber"/> or <see cref="PreciseNumber"/> without going through
	/// <see cref="PreciseNumber"/>'s conversions, which don't recognize <see cref="SignificantNumber"/>.
	/// </summary>
	/// <typeparam name="TOther">The type to convert to.</typeparam>
	/// <param name="value">The value to convert.</param>
	/// <param name="result">When this method returns, contains the converted value when <typeparamref name="TOther"/> is one of the two types.</param>
	/// <returns><see langword="true"/> when <typeparamref name="TOther"/> is one of the two types.</returns>
	private static bool TryWrap<TOther>(SignificantNumber value, [MaybeNullWhen(false)] out TOther result)
	{
		if (typeof(TOther) == typeof(PreciseNumber))
		{
			result = (TOther)(object)value.Value;
			return true;
		}

		if (typeof(TOther) == typeof(SignificantNumber))
		{
			result = (TOther)(object)value;
			return true;
		}

		result = default;
		return false;
	}
}
