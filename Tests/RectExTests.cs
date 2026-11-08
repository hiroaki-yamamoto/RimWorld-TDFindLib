using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;
using UnityEngine;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying <see cref="RectEx"/> extension methods for bounding box clamping and layout calculations.
	/// </summary>
	[TestClass]
	public class RectExTests
	{
		/// <summary>
		/// Verifies that <see cref="RectEx.RightHalfClamped(Rect, float)"/> splits the rectangle in half when leftPushingX is below the center.
		/// </summary>
		[TestMethod]
		public void RightHalfClamped_Unclamped_ReturnsRightHalf()
		{
			// Arrange: rectangle from x=0 to x=100 (width=100), center is at x=50
			Rect rect = new(0f, 10f, 100f, 20f);

			// Act
			Rect result = rect.RightHalfClamped(0f);

			// Assert
			Assert.AreEqual(50f, result.x, 0.001f, "x must start at rect center (50).");
			Assert.AreEqual(10f, result.y, 0.001f, "y must be preserved.");
			Assert.AreEqual(50f, result.width, 0.001f, "width must be right half (50).");
			Assert.AreEqual(20f, result.height, 0.001f, "height must be preserved.");
		}

		/// <summary>
		/// Verifies that <see cref="RectEx.RightHalfClamped(Rect, float)"/> clamps the left edge when leftPushingX exceeds the center.
		/// </summary>
		[TestMethod]
		public void RightHalfClamped_PushedPastCenter_ClampsLeftEdge()
		{
			// Arrange: rectangle from x=0 to x=100, pushing at x=70
			Rect rect = new(0f, 0f, 100f, 30f);

			// Act
			Rect result = rect.RightHalfClamped(70f);

			// Assert
			Assert.AreEqual(70f, result.x, 0.001f, "x must be clamped to leftPushingX (70).");
			Assert.AreEqual(30f, result.width, 0.001f, "width must be rect.xMax - 70 = 30.");
		}

		/// <summary>
		/// Verifies that <see cref="RectEx.RightHalfClamped(Rect, float)"/> handles negative and offset coordinates accurately.
		/// </summary>
		[TestMethod]
		public void RightHalfClamped_NegativeCoordinates_ComputesCorrectBounds()
		{
			// Arrange: rect from x=-100 to x=0 (width=100), center is -50
			Rect rect = new(-100f, 50f, 100f, 40f);

			// Act
			Rect result = rect.RightHalfClamped(-80f);

			// Assert
			Assert.AreEqual(-50f, result.x, 0.001f, "Max(-50, -80) is -50.");
			Assert.AreEqual(50f, result.width, 0.001f, "0 - (-50) = 50.");
		}

		/// <summary>
		/// Verifies that <see cref="RectEx.RightPartClamped(Rect, float, float, float)"/> computes proportional partition without desiredWidth.
		/// </summary>
		[TestMethod]
		public void RightPartClamped_ProportionalPartition_ReturnsExpectedBounds()
		{
			// Arrange: rect from x=100 to x=200 (width=100)
			// pct = 0.5: xMin = 100*0.5 + 100*0.5 = 100.
			Rect rect = new(100f, 0f, 100f, 50f);

			// Act
			Rect result = rect.RightPartClamped(0.5f, 0f);

			// Assert
			Assert.AreEqual(100f, result.x, 0.001f);
			Assert.AreEqual(100f, result.width, 0.001f);
		}

		/// <summary>
		/// Verifies that <see cref="RectEx.RightPartClamped(Rect, float, float, float)"/> applies desiredWidth constraint.
		/// </summary>
		[TestMethod]
		public void RightPartClamped_WithDesiredWidth_RespectsWidthLimit()
		{
			// Arrange: rect from x=0 to x=200, desiredWidth = 50 -> rect.xMax - desiredWidth = 150
			Rect rect = new(0f, 0f, 200f, 30f);

			// Act: pct = 0.5 -> x * pct + width * (1-pct) = 0 + 200*0.5 = 100
			// Min(150, 100) = 100, Max(100, leftPushingX: 120) = 120
			Rect result = rect.RightPartClamped(0.5f, leftPushingX: 120f, desiredWidth: 50f);

			// Assert
			Assert.AreEqual(120f, result.x, 0.001f);
			Assert.AreEqual(80f, result.width, 0.001f);
		}

		/// <summary>
		/// Verifies that <see cref="RectEx.RightPartClamped(Rect, float, float, float)"/> clamps at leftPushingX when pushed.
		/// </summary>
		[TestMethod]
		public void RightPartClamped_PushedPastCalculatedMin_ClampsToPushingX()
		{
			// Arrange: rect from 0 to 100
			Rect rect = new(0f, 0f, 100f, 20f);

			// Act: pushingX is 80
			Rect result = rect.RightPartClamped(0.3f, leftPushingX: 80f);

			// Assert
			Assert.AreEqual(80f, result.x, 0.001f);
			Assert.AreEqual(20f, result.width, 0.001f);
		}
	}
}
