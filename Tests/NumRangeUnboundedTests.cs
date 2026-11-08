using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying unbounded number range calculations (<see cref="IntRangeUB"/> and <see cref="FloatRangeUB"/>).
	/// </summary>
	[TestClass]
	public class NumRangeUnboundedTests
	{
		/// <summary>
		/// Verifies that integer values within the selected range are included.
		/// </summary>
		[TestMethod]
		public void IntRangeUB_Includes_WithinBounds_ReturnsTrue()
		{
			// Arrange: abs range 0..100, selected range 10..50
			IntRangeUB range = new(absMin: 0, absMax: 100, selMin: 10, selMax: 50);

			// Act & Assert
			Assert.IsTrue(range.Includes(10), "Lower selected boundary should be included.");
			Assert.IsTrue(range.Includes(30), "Interior value should be included.");
			Assert.IsTrue(range.Includes(50), "Upper selected boundary should be included.");
			Assert.IsFalse(range.Includes(5), "Value below bounded minimum should not be included.");
			Assert.IsFalse(range.Includes(60), "Value above bounded maximum should not be included.");
		}

		/// <summary>
		/// Verifies that when the selected minimum equals the absolute minimum, values below are treated as unbounded.
		/// </summary>
		[TestMethod]
		public void IntRangeUB_Includes_LowerUnbounded_ReturnsTrueForValuesBelow()
		{
			// Arrange: abs range 10..100, selected range 10..50 (lower unbounded)
			IntRangeUB range = new(absMin: 10, absMax: 100, selMin: 10, selMax: 50);

			// Act & Assert
			Assert.IsTrue(range.Includes(5), "Value below absMin must be included when selected min equals absMin.");
			Assert.IsTrue(range.Includes(-100), "Extreme negative value must be included when lower unbounded.");
			Assert.IsFalse(range.Includes(60), "Value above upper bound should still be excluded.");
		}

		/// <summary>
		/// Verifies that when the selected maximum equals the absolute maximum, values above are treated as unbounded.
		/// </summary>
		[TestMethod]
		public void IntRangeUB_Includes_UpperUnbounded_ReturnsTrueForValuesAbove()
		{
			// Arrange: abs range 0..100, selected range 50..100 (upper unbounded)
			IntRangeUB range = new(absMin: 0, absMax: 100, selMin: 50, selMax: 100);

			// Act & Assert
			Assert.IsTrue(range.Includes(150), "Value above absMax must be included when selected max equals absMax.");
			Assert.IsFalse(range.Includes(30), "Value below lower bound should still be excluded.");
		}

		/// <summary>
		/// Verifies that float unbounded ranges correctly include boundary and unbounded edge values.
		/// </summary>
		[TestMethod]
		public void FloatRangeUB_Includes_BoundsAndUnboundedEdges()
		{
			// Arrange: abs range 0.0..10.0, selected 0.0..5.0 (lower unbounded)
			FloatRangeUB range = new(absMin: 0.0f, absMax: 10.0f, selMin: 0.0f, selMax: 5.0f);

			// Act & Assert
			Assert.IsTrue(range.Includes(2.5f), "Interior float should be included.");
			Assert.IsTrue(range.Includes(-5.0f), "Negative float below absMin should be included when lower unbounded.");
			Assert.IsFalse(range.Includes(6.0f), "Float above selected max should be excluded.");
		}

		/// <summary>
		/// Verifies that <see cref="FloatRangeUB"/> correctly includes unbounded upper values and supports implicit conversions.
		/// </summary>
		[TestMethod]
		public void FloatRangeUB_UpperUnbounded_AndConversions()
		{
			// Arrange: upper unbounded
			FloatRangeUB range = new(absMin: 0.0f, absMax: 10.0f, selMin: 5.0f, selMax: 10.0f);

			// Assert
			Assert.IsTrue(range.Includes(20.0f), "Float above absMax should be included when upper unbounded.");
			Assert.IsFalse(range.Includes(2.0f), "Float below lower bound should be excluded.");

			// Implicit conversion to IntRangeUB
			IntRangeUB intRange = range;
			Assert.AreEqual(0, intRange.absRange.min);
			Assert.AreEqual(10, intRange.absRange.max);
			Assert.AreEqual(5, intRange.range.min);
			Assert.AreEqual(10, intRange.range.max);
		}

		/// <summary>
		/// Verifies that when both boundaries match the absolute boundaries, any value is included.
		/// </summary>
		[TestMethod]
		public void IntRangeUB_BothUnbounded_IncludesAllValues()
		{
			// Arrange: both min and max match abs limits
			IntRangeUB range = new(absMin: 10, absMax: 50, selMin: 10, selMax: 50);

			// Assert
			Assert.IsTrue(range.Includes(-1000), "Negative unbounded value should be included.");
			Assert.IsTrue(range.Includes(30), "Interior value should be included.");
			Assert.IsTrue(range.Includes(1000), "Positive unbounded value should be included.");
		}

		/// <summary>
		/// Verifies all constructor overloads for <see cref="IntRangeUB"/> and property accessors.
		/// </summary>
		[TestMethod]
		public void IntRangeUB_ConstructorsAndProperties_InitializeCorrectly()
		{
			// 2-arg constructor
			IntRangeUB ub1 = new(5, 25);
			Assert.AreEqual(5, ub1.min);
			Assert.AreEqual(25, ub1.max);
			Assert.AreEqual(5, ub1.absRange.min);
			Assert.AreEqual(25, ub1.absRange.max);

			// Mutate properties
			ub1.min = 8;
			ub1.max = 20;
			Assert.AreEqual(8, ub1.min);
			Assert.AreEqual(20, ub1.max);

			// Verse.IntRange constructor
			Verse.IntRange vr = new(2, 12);
			IntRangeUB ub2 = new(vr);
			Assert.AreEqual(2, ub2.min);
			Assert.AreEqual(12, ub2.max);

			// 2 IntRange constructor
			Verse.IntRange abs = new(0, 100);
			Verse.IntRange sel = new(10, 40);
			IntRangeUB ub3 = new(abs, sel);
			Assert.AreEqual(0, ub3.absRange.min);
			Assert.AreEqual(100, ub3.absRange.max);
			Assert.AreEqual(10, ub3.min);
			Assert.AreEqual(40, ub3.max);

			// Implicit conversion from Verse.IntRange
			IntRangeUB implicitUb = vr;
			Assert.AreEqual(2, implicitUb.min);
			Assert.AreEqual(12, implicitUb.max);

			// Implicit conversion to FloatRangeUB
			FloatRangeUB floatUb = ub3;
			Assert.AreEqual(0f, floatUb.absRange.min);
			Assert.AreEqual(100f, floatUb.absRange.max);
			Assert.AreEqual(10f, floatUb.min);
			Assert.AreEqual(40f, floatUb.max);
		}

		/// <summary>
		/// Verifies all constructor overloads and property accessors for <see cref="FloatRangeUB"/>.
		/// </summary>
		[TestMethod]
		public void FloatRangeUB_ConstructorsAndProperties_InitializeCorrectly()
		{
			// 2-arg constructor
			FloatRangeUB ub1 = new(1.5f, 9.5f);
			Assert.AreEqual(1.5f, ub1.min);
			Assert.AreEqual(9.5f, ub1.max);

			// Property mutation
			ub1.min = 2.0f;
			ub1.max = 8.0f;
			Assert.AreEqual(2.0f, ub1.min);
			Assert.AreEqual(8.0f, ub1.max);

			// Verse.FloatRange constructor & implicit conversion
			Verse.FloatRange vfr = new(3.0f, 7.0f);
			FloatRangeUB ub2 = new(vfr);
			Assert.AreEqual(3.0f, ub2.min);
			Assert.AreEqual(7.0f, ub2.max);

			FloatRangeUB implicitUb = vfr;
			Assert.AreEqual(3.0f, implicitUb.min);
			Assert.AreEqual(7.0f, implicitUb.max);

			// 2 FloatRange constructor
			Verse.FloatRange abs = new(0f, 50f);
			Verse.FloatRange sel = new(5f, 25f);
			FloatRangeUB ub3 = new(abs, sel);
			Assert.AreEqual(0f, ub3.absRange.min);
			Assert.AreEqual(50f, ub3.absRange.max);
			Assert.AreEqual(5f, ub3.min);
			Assert.AreEqual(25f, ub3.max);
		}
	}
}
