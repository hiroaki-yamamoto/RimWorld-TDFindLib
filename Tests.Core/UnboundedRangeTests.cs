using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;

namespace TD_Find_Lib.Core.Tests
{
	[TestClass]
	public class UnboundedRangeTests
	{
		[TestMethod]
		public void UnboundedIntRange_Includes_WithinBounds_ReturnsTrue()
		{
			UnboundedIntRange range = new(absMin: 0, absMax: 100, selMin: 10, selMax: 50);

			Assert.IsTrue(range.Includes(10));
			Assert.IsTrue(range.Includes(30));
			Assert.IsTrue(range.Includes(50));
			Assert.IsFalse(range.Includes(5));
			Assert.IsFalse(range.Includes(60));
		}

		[TestMethod]
		public void UnboundedIntRange_LowerUnbounded_ReturnsTrueForValuesBelow()
		{
			UnboundedIntRange range = new(absMin: 10, absMax: 100, selMin: 10, selMax: 50);

			Assert.IsTrue(range.Includes(5));
			Assert.IsTrue(range.Includes(-100));
			Assert.IsFalse(range.Includes(60));
		}

		[TestMethod]
		public void UnboundedIntRange_UpperUnbounded_ReturnsTrueForValuesAbove()
		{
			UnboundedIntRange range = new(absMin: 0, absMax: 100, selMin: 50, selMax: 100);

			Assert.IsTrue(range.Includes(150));
			Assert.IsFalse(range.Includes(30));
		}

		[TestMethod]
		public void UnboundedFloatRange_BoundsAndUnboundedEdges()
		{
			UnboundedFloatRange range = new(absMin: 0.0f, absMax: 10.0f, selMin: 0.0f, selMax: 5.0f);

			Assert.IsTrue(range.Includes(2.5f));
			Assert.IsTrue(range.Includes(-5.0f));
			Assert.IsFalse(range.Includes(6.0f));
		}

		[TestMethod]
		public void UnboundedFloatRange_UpperUnbounded_AndImplicitConversions()
		{
			UnboundedFloatRange range = new(absMin: 0.0f, absMax: 10.0f, selMin: 5.0f, selMax: 10.0f);

			Assert.IsTrue(range.Includes(20.0f));
			Assert.IsFalse(range.Includes(2.0f));

			UnboundedIntRange intRange = range;
			Assert.AreEqual(0, intRange.absMin);
			Assert.AreEqual(10, intRange.absMax);
			Assert.AreEqual(5, intRange.min);
			Assert.AreEqual(10, intRange.max);

			UnboundedFloatRange backToFloat = intRange;
			Assert.AreEqual(0f, backToFloat.absMin);
			Assert.AreEqual(10f, backToFloat.absMax);
		}

		[TestMethod]
		public void UnboundedIntRange_BothUnbounded_IncludesAllValues()
		{
			UnboundedIntRange range = new(absMin: 10, absMax: 50, selMin: 10, selMax: 50);

			Assert.IsTrue(range.Includes(-1000));
			Assert.IsTrue(range.Includes(30));
			Assert.IsTrue(range.Includes(1000));
		}
	}
}
