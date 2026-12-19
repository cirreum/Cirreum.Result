#if NET11_0_OR_GREATER
namespace Cirreum.ResultMonad.Tests;

using Cirreum;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Runtime.CompilerServices;

/// <summary>
/// C# 15 union behaviour of <see cref="Result{T}"/>, <see cref="Result"/> and <see cref="Optional{T}"/>
/// (net11.0 only).
/// </summary>
[TestClass]
public class UnionTests {

	private static string Describe(Result<string> result) => result switch {
		string value => $"value:{value}",
		Exception error => $"error:{error.Message}",
	};

	private static string Describe(Result result) => result switch {
		Unit => "success",
		Exception error => $"error:{error.Message}",
	};

	private static string Describe(Optional<string> optional) => optional switch {
		string value => $"value:{value}",
		None => "none",
	};

	[TestMethod]
	public void ResultOfT_Switch_Success_MatchesValueArm() {
		Assert.AreEqual("value:ok", Describe(Result<string>.Success("ok")));
	}

	[TestMethod]
	public void ResultOfT_Switch_Failure_MatchesExceptionArm() {
		Assert.AreEqual("error:boom", Describe(Result<string>.Fail(new InvalidOperationException("boom"))));
	}

	[TestMethod]
	public void ResultOfT_Switch_MatchesSpecificErrorType() {
		var result = Result<int>.Fail(new ArgumentException("bad"));

		var text = result switch {
			int value => $"value:{value}",
			ArgumentException => "argument",
			Exception => "other",
		};

		Assert.AreEqual("argument", text);
	}

	[TestMethod]
	public void ResultOfT_Switch_ValueTypeSuccess_MatchesValueArm() {
		var result = Result<int>.Success(42);

		var value = result switch {
			int v => v,
			Exception => -1,
		};

		Assert.AreEqual(42, value);
	}

	[TestMethod]
	public void ResultOfT_Switch_Default_Throws() {
		var result = default(Result<string>);

		Assert.ThrowsExactly<SwitchExpressionException>(() => Describe(result));
	}

	[TestMethod]
	public void Result_Switch_Success_MatchesUnitArm() {
		Assert.AreEqual("success", Describe(Result.Success));
	}

	[TestMethod]
	public void Result_Switch_Failure_MatchesExceptionArm() {
		Assert.AreEqual("error:boom", Describe(Result.Fail(new InvalidOperationException("boom"))));
	}

	[TestMethod]
	public void Result_Switch_Default_Throws() {
		var result = default(Result);

		Assert.ThrowsExactly<SwitchExpressionException>(() => Describe(result));
	}

	[TestMethod]
	public void Optional_Switch_Value_MatchesValueArm() {
		Assert.AreEqual("value:x", Describe(Optional.From("x")));
	}

	[TestMethod]
	public void Optional_Switch_None_MatchesNoneArm() {
		Assert.AreEqual("none", Describe(Optional<string>.None));
	}

	[TestMethod]
	public void Optional_Switch_Default_MatchesNoneArm() {
		Assert.AreEqual("none", Describe(default(Optional<string>)));
	}

	[TestMethod]
	public void Optional_UnionConversion_FromValue_HasValue() {
		Optional<string> optional = "x";

		Assert.IsTrue(optional.HasValue);
		Assert.AreEqual("x", optional.Value);
	}

	[TestMethod]
	public void Optional_UnionConversion_FromNull_IsNone() {
		string? missing = null;
		Optional<string> optional = missing!;

		Assert.IsTrue(optional.IsNone);
	}

	[TestMethod]
	public void Optional_UnionConversion_FromNone_IsNone() {
		Optional<int> optional = None.Value;

		Assert.IsTrue(optional.IsNone);
	}

	[TestMethod]
	public void None_ValuesAreEqual() {
		Assert.AreEqual(None.Value, default(None));
		Assert.IsTrue(None.Value == default);
		Assert.AreEqual("None", None.Value.ToString());
	}

	[TestMethod]
	public void TypePattern_OnUnion_TestsTheCase_NotTheStruct() {
		// On a union, a type pattern tests the case the union holds, not the struct itself.
		// A failed result holds an Exception, which is not an IResult.
		var failed = Result.Fail(new InvalidOperationException("boom"));

		Assert.IsFalse(failed is IResult { IsSuccess: false });
		Assert.IsTrue((object)failed is IResult { IsSuccess: false });
		Assert.IsTrue(IsFailed(failed));
	}

	private static bool IsFailed<TResult>(TResult result) where TResult : IResult =>
		result is { IsSuccess: false };

	[TestMethod]
	public void Switch_DoesNotAllocate() {
		var success = Result<int>.Success(1);
		var failure = Result<int>.Fail(new InvalidOperationException());
		var unit = Result.Success;
		var some = Optional.From(1);
		var none = Optional<int>.None;

		var sum = Run(success, failure, unit, some, none);
		var before = GC.GetAllocatedBytesForCurrentThread();
		for (var i = 0; i < 10_000; i++) {
			sum += Run(success, failure, unit, some, none);
		}
		var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

		Assert.AreEqual(0L, allocated);
		Assert.AreEqual(10_001 * 4, sum);
	}

	private static int Run(Result<int> success, Result<int> failure, Result unit, Optional<int> some, Optional<int> none) {
		var total = success switch { int v => v, Exception => 0 };
		total += failure switch { int => 0, Exception => 1 };
		total += unit switch { Unit => 1, Exception => 0 };
		total += some switch { int v => v, None => 0 };
		total += none switch { int => 0, None => 0 };
		return total;
	}

}
#endif
