#if NET11_0_OR_GREATER
namespace Cirreum;

/// <summary>
/// The empty case of <see cref="Optional{T}"/>, matched in a <c>switch</c> with a <c>None</c> arm.
/// </summary>
public readonly struct None : IEquatable<None> {

	/// <summary>
	/// Gets the <see cref="None"/> value.
	/// </summary>
	public static readonly None Value = default;

	internal static readonly object Boxed = Value;

	/// <inheritdoc />
	public bool Equals(None other) => true;

	/// <inheritdoc />
	public override bool Equals(object? obj) => obj is None;

	/// <inheritdoc />
	public override int GetHashCode() => 0;

	/// <inheritdoc />
	public override string ToString() => "None";

	/// <summary>
	/// Determines whether two <see cref="None"/> values are equal; always <see langword="true"/>.
	/// </summary>
	public static bool operator ==(None left, None right) => true;

	/// <summary>
	/// Determines whether two <see cref="None"/> values differ; always <see langword="false"/>.
	/// </summary>
	public static bool operator !=(None left, None right) => false;

}
#endif
