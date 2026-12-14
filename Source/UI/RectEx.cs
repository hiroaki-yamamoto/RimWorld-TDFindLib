using UnityEngine;

namespace TD_Find_Lib
{
	public static class RectEx
	{
		public static Rect RightHalfClamped(this Rect rect, float leftPushingX)
		{
			RectBounds result = RectLayoutMath.RightHalfClamped(
				new RectBounds(rect.x, rect.y, rect.width, rect.height),
				leftPushingX);
			return new Rect(result.X, result.Y, result.Width, result.Height);
		}

		public static Rect RightPartClamped(this Rect rect, float pct, float leftPushingX, float desiredWidth = 0)
		{
			RectBounds result = RectLayoutMath.RightPartClamped(
				new RectBounds(rect.x, rect.y, rect.width, rect.height),
				pct,
				leftPushingX,
				desiredWidth);
			return new Rect(result.X, result.Y, result.Width, result.Height);
		}
	}
}
