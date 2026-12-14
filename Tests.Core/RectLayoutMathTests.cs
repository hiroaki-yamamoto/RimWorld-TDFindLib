using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;

namespace TD_Find_Lib.Core.Tests
{
	[TestClass]
	public class RectLayoutMathTests
	{
		[TestMethod]
		public void RightHalfClamped_Unclamped_ReturnsRightHalf()
		{
			RectBounds rect = new(0f, 10f, 100f, 20f);
			RectBounds result = RectLayoutMath.RightHalfClamped(rect, 0f);

			Assert.AreEqual(50f, result.X, 0.001f);
			Assert.AreEqual(10f, result.Y, 0.001f);
			Assert.AreEqual(50f, result.Width, 0.001f);
			Assert.AreEqual(20f, result.Height, 0.001f);
		}

		[TestMethod]
		public void RightHalfClamped_PushedPastCenter_ClampsLeftEdge()
		{
			RectBounds rect = new(0f, 0f, 100f, 30f);
			RectBounds result = RectLayoutMath.RightHalfClamped(rect, 70f);

			Assert.AreEqual(70f, result.X, 0.001f);
			Assert.AreEqual(30f, result.Width, 0.001f);
		}

		[TestMethod]
		public void RightHalfClamped_NegativeCoordinates_ComputesCorrectBounds()
		{
			RectBounds rect = new(-100f, 50f, 100f, 40f);
			RectBounds result = RectLayoutMath.RightHalfClamped(rect, -80f);

			Assert.AreEqual(-50f, result.X, 0.001f);
			Assert.AreEqual(50f, result.Width, 0.001f);
		}

		[TestMethod]
		public void RightPartClamped_ProportionalPartition_ReturnsExpectedBounds()
		{
			RectBounds rect = new(100f, 0f, 100f, 50f);
			RectBounds result = RectLayoutMath.RightPartClamped(rect, 0.5f, 0f);

			Assert.AreEqual(100f, result.X, 0.001f);
			Assert.AreEqual(100f, result.Width, 0.001f);
		}

		[TestMethod]
		public void RightPartClamped_WithDesiredWidth_RespectsWidthLimit()
		{
			RectBounds rect = new(0f, 0f, 200f, 30f);
			RectBounds result = RectLayoutMath.RightPartClamped(rect, 0.5f, leftPushingX: 120f, desiredWidth: 50f);

			Assert.AreEqual(120f, result.X, 0.001f);
			Assert.AreEqual(80f, result.Width, 0.001f);
		}

		[TestMethod]
		public void RightPartClamped_PushedPastCalculatedMin_ClampsToPushingX()
		{
			RectBounds rect = new(0f, 0f, 100f, 20f);
			RectBounds result = RectLayoutMath.RightPartClamped(rect, 0.3f, leftPushingX: 80f);

			Assert.AreEqual(80f, result.X, 0.001f);
			Assert.AreEqual(20f, result.Width, 0.001f);
		}
	}
}
