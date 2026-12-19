namespace Cirreum;

using Cirreum.Serialization;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

/// <summary>
/// Represents an optional value that may or may not be present.
/// </summary>
/// <remarks>
/// Use <see cref="Optional{T}"/> to model values that may be absent without implying an error.
/// Unlike <see cref="Result{T}"/>, which represents success or failure with error information,
/// <see cref="Optional{T}"/> simply indicates presence or absence of a value. This type is
/// thread-safe for read-only usage and is commonly used for lookups, searches, and nullable
/// domain modeling.
/// </remarks>
/// <typeparam name="T">The type of the value when present.</typeparam>
[JsonConverter(typeof(OptionalJsonConverterFactory))]
#if NET11_0_OR_GREATER
[System.Runtime.CompilerServices.Union]
public readonly struct Optional<T> : IEquatable<Optional<T>>, Optional<T>.IUnionMembers {
#else
public readonly struct Optional<T> : IEquatable<Optional<T>> {
#endif

#if NET11_0_OR_GREATER
	/// <summary>
	/// The union cases of <see cref="Optional{T}"/>: the value, or <see cref="Cirreum.None"/> when empty.
	/// </summary>
	/// <remarks>
	/// Lets a <c>switch</c> match an optional by its cases, with exhaustiveness checking:
	/// <c>optional switch { T value => …, None => … }</c>.
	/// </remarks>
	public interface IUnionMembers {

		/// <summary>Creates an optional holding a value.</summary>
		/// <param name="value">The value.</param>
		/// <returns>An optional with the value, or an empty optional when <paramref name="value"/> is null.</returns>
		public static Optional<T> Create(T value) => Optional.From(value);

		/// <summary>Creates an empty optional.</summary>
		/// <param name="value">The <see cref="Cirreum.None"/> value.</param>
		/// <returns>An empty optional.</returns>
		public static Optional<T> Create(Cirreum.None value) => default;

		/// <summary>Gets the active case: the value, or <see cref="Cirreum.None"/> when empty.</summary>
		object? Value { get; }

		/// <summary>Gets whether the optional holds a case; always <see langword="true"/>.</summary>
		bool HasValue { get; }

		/// <summary>Gets the value without boxing.</summary>
		/// <param name="value">The value, when present.</param>
		/// <returns><see langword="true"/> when a value is present.</returns>
		bool TryGetValue(out T value);

		/// <summary>Gets the empty case without boxing.</summary>
		/// <param name="value">The <see cref="Cirreum.None"/> value, when empty.</param>
		/// <returns><see langword="true"/> when the optional is empty.</returns>
		bool TryGetValue(out Cirreum.None value);

	}

	object? IUnionMembers.Value => this._hasValue ? this._value : Cirreum.None.Boxed;

	bool IUnionMembers.HasValue => true;

	bool IUnionMembers.TryGetValue(out T value) {
		value = this._value!;
		return this._hasValue;
	}

	bool IUnionMembers.TryGetValue(out Cirreum.None value) {
		value = default;
		return !this._hasValue;
	}
#endif

	private readonly bool _hasValue;
	private readonly T? _value;

	/// <summary>
	/// Creates a new <see cref="Optional{T}"/> instance that contains the specified non-null value.
	/// </summary>
	/// <param name="value">The value to be wrapped in the <see cref="Optional{T}"/>. Cannot be null.</param>
	/// <returns>An <see cref="Optional{T}"/> that contains the specified value.</returns>
	public static Optional<T> For(T value) {
		ArgumentNullException.ThrowIfNull(value);
		return new(value);
	}

	/// <summary>
	/// Represents an empty optional with no value.
	/// </summary>
	public static Optional<T> None => default;


	/// <summary>
	/// private constructor to create an <see cref="Optional{T}"/> with a value.
	/// </summary>
	/// <param name="value">the non-null value.</param>
	private Optional(T value) {
		this._value = value;
		this._hasValue = true;

		Debug.Assert(value is not null, "Optional value must be non-null when HasValue is true.");
	}

	/// <summary>
	/// Gets a value indicating whether this optional contains a value.
	/// </summary>
	[MemberNotNullWhen(true, nameof(Value))]
	[MemberNotNullWhen(true, nameof(_value))]
	public bool HasValue => this._hasValue;

	/// <summary>
	/// Gets a value indicating whether this optional is empty (has no value).
	/// </summary>
	[MemberNotNullWhen(false, nameof(Value))]
	[MemberNotNullWhen(false, nameof(_value))]
	public bool IsNone => !this._hasValue;

	/// <summary>
	/// Gets the value if present.
	/// </summary>
	/// <exception cref="InvalidOperationException">Thrown when accessing Value on an empty optional.</exception>
	public T Value => this._hasValue
		? this._value!
		: throw new InvalidOperationException("Optional has no value.");

	/// <summary>
	/// Attempts to retrieve the value if present.
	/// </summary>
	/// <param name="value">When this method returns <see langword="true"/>, contains the value;
	/// otherwise, the default value for <typeparamref name="T"/>.</param>
	/// <returns><see langword="true"/> if this optional contains a value; otherwise, <see langword="false"/>.</returns>
	public bool TryGetValue([NotNullWhen(true)] out T? value) {
		if (this._hasValue) {
			value = this._value!;
			return true;
		}
		value = default;
		return false;
	}

	/// <summary>
	/// Deconstructs the <see cref="Optional{T}"/> into its components.
	/// </summary>
	/// <param name="hasValue">When this method returns, contains the presence flag.</param>
	/// <param name="value">When this method returns, contains the value if present; otherwise, the default.</param>
	public void Deconstruct(out bool hasValue, out T? value) {
		hasValue = this._hasValue;
		value = this._value;
	}

	/// <summary>
	/// Transforms the value if present using the specified selector function.
	/// </summary>
	/// <typeparam name="TResult">The type of the transformed value.</typeparam>
	/// <param name="selector">The transformation function.</param>
	/// <returns>An <see cref="Optional{TResult}"/> containing the transformed value if present;
	/// otherwise, <see cref="Optional{TResult}.None"/>.</returns>
	/// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
	public Optional<TResult> Map<TResult>(Func<T, TResult> selector) {
		ArgumentNullException.ThrowIfNull(selector);
		return this._hasValue
			? Optional.From(selector(this._value!))
			: Optional<TResult>.None;
	}

	/// <summary>
	/// Chains another optional-returning operation if the value is present.
	/// </summary>
	/// <typeparam name="TResult">The type of the value in the chained optional.</typeparam>
	/// <param name="selector">The function that returns the next optional.</param>
	/// <returns>The result of the chained operation if present; otherwise, <see cref="Optional{TResult}.None"/>.</returns>
	/// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is null.</exception>
	public Optional<TResult> Then<TResult>(Func<T, Optional<TResult>> selector) {
		ArgumentNullException.ThrowIfNull(selector);
		return this._hasValue
			? selector(this._value!)
			: Optional<TResult>.None;
	}

	/// <summary>
	/// Projects the optional into a value by invoking the appropriate function.
	/// </summary>
	/// <typeparam name="TResult">The type of the value produced by the projection.</typeparam>
	/// <param name="onValue">Function invoked when the optional has a value.</param>
	/// <param name="onNone">Function invoked when the optional is empty.</param>
	/// <returns>The value produced by either <paramref name="onValue"/> or <paramref name="onNone"/>.</returns>
	/// <exception cref="ArgumentNullException">Thrown when <paramref name="onValue"/> or <paramref name="onNone"/> is null.</exception>
	public TResult Match<TResult>(Func<T, TResult> onValue, Func<TResult> onNone) {
		ArgumentNullException.ThrowIfNull(onValue);
		ArgumentNullException.ThrowIfNull(onNone);
		return this._hasValue
			? onValue(this._value!)
			: onNone();
	}

	/// <summary>
	/// Executes one of the provided actions based on whether the optional has a value.
	/// </summary>
	/// <param name="onValue">Action invoked when the optional has a value.</param>
	/// <param name="onNone">Action invoked when the optional is empty.</param>
	/// <exception cref="ArgumentNullException">Thrown when <paramref name="onValue"/> or <paramref name="onNone"/> is null.</exception>
	public void Switch(Action<T> onValue, Action onNone) {
		ArgumentNullException.ThrowIfNull(onValue);
		ArgumentNullException.ThrowIfNull(onNone);

		if (this._hasValue) {
			onValue(this._value!);
			return;
		}

		onNone();
	}

	/// <summary>
	/// Filters the optional based on a predicate.
	/// </summary>
	/// <param name="predicate">The condition to test the value against.</param>
	/// <returns>This optional if present and the predicate returns true; otherwise, <see cref="None"/>.</returns>
	/// <exception cref="ArgumentNullException">Thrown when <paramref name="predicate"/> is null.</exception>
	public Optional<T> Where(Func<T, bool> predicate) {
		ArgumentNullException.ThrowIfNull(predicate);
		return this._hasValue && predicate(this._value!)
			? this
			: None;
	}

	/// <summary>
	/// Returns the value if present; otherwise, returns the specified default value.
	/// </summary>
	/// <param name="defaultValue">The value to return if this optional is empty.</param>
	/// <returns>The contained value if present; otherwise, <paramref name="defaultValue"/>.</returns>
	public T GetValueOrDefault(T defaultValue) =>
		this._hasValue ? this._value! : defaultValue;

	/// <summary>
	/// Returns the value if present; otherwise, invokes the factory and returns its result.
	/// </summary>
	/// <param name="defaultFactory">A function that produces a default value.</param>
	/// <returns>The contained value if present; otherwise, the result of <paramref name="defaultFactory"/>.</returns>
	/// <exception cref="ArgumentNullException">Thrown when <paramref name="defaultFactory"/> is null.</exception>
	public T GetValueOrDefault(Func<T> defaultFactory) {
		ArgumentNullException.ThrowIfNull(defaultFactory);
		return this._hasValue ? this._value! : defaultFactory();
	}

	/// <summary>
	/// Returns the value if present; otherwise, returns <see langword="null"/>.
	/// </summary>
	/// <returns>The contained value if present; otherwise, <see langword="null"/>.</returns>
	public T? GetValueOrNull() =>
		this._hasValue ? this._value : default;

	/// <summary>
	/// Converts this optional to a <see cref="Result{T}"/>, using the specified error if empty.
	/// </summary>
	/// <param name="errorIfNone">The exception to use if this optional is empty.</param>
	/// <returns>A successful <see cref="Result{T}"/> if present; otherwise, a failed result.</returns>
	/// <exception cref="ArgumentNullException">Thrown when <paramref name="errorIfNone"/> is null.</exception>
	public Result<T> ToResult(Exception errorIfNone) {
		ArgumentNullException.ThrowIfNull(errorIfNone);
		return this._hasValue
			? Result<T>.Success(this._value!)
			: Result<T>.Fail(errorIfNone);
	}

	/// <summary>
	/// Converts this optional to a <see cref="Result{T}"/>, using the factory to create an error if empty.
	/// </summary>
	/// <param name="errorFactory">A function that creates the exception if this optional is empty.</param>
	/// <returns>A successful <see cref="Result{T}"/> if present; otherwise, a failed result.</returns>
	/// <exception cref="ArgumentNullException">Thrown when <paramref name="errorFactory"/> is null.</exception>
	public Result<T> ToResult(Func<Exception> errorFactory) {
		ArgumentNullException.ThrowIfNull(errorFactory);
		return this._hasValue
			? Result<T>.Success(this._value!)
			: Result<T>.Fail(errorFactory());
	}

	/// <inheritdoc />
	public bool Equals(Optional<T> other) {
		if (this._hasValue != other._hasValue) {
			return false;
		}

		if (!this._hasValue) {
			return true; // Both empty
		}

		return EqualityComparer<T>.Default.Equals(this._value!, other._value!);
	}

	/// <inheritdoc />
	public override bool Equals(object? obj) =>
		obj is Optional<T> other && this.Equals(other);

	/// <inheritdoc />
	public override int GetHashCode() =>
		this._hasValue
			? HashCode.Combine(this._hasValue, this._value!)
			: this._hasValue.GetHashCode();

	/// <inheritdoc />
	public override string ToString() =>
		this._hasValue ? $"HasValue({this._value})" : "None";

	/// <summary>
	/// Determines whether two <see cref="Optional{T}"/> instances are equal.
	/// </summary>
	/// <param name="left">The first optional to compare.</param>
	/// <param name="right">The second optional to compare.</param>
	/// <returns><see langword="true"/> if both optionals are equal; otherwise, <see langword="false"/>.</returns>
	public static bool operator ==(Optional<T> left, Optional<T> right) => left.Equals(right);

	/// <summary>
	/// Determines whether two <see cref="Optional{T}"/> instances are not equal.
	/// </summary>
	/// <param name="left">The first optional to compare.</param>
	/// <param name="right">The second optional to compare.</param>
	/// <returns><see langword="true"/> if the optionals are not equal; otherwise, <see langword="false"/>.</returns>
	public static bool operator !=(Optional<T> left, Optional<T> right) => !left.Equals(right);

}