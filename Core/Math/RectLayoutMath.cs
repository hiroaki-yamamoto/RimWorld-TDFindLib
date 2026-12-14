using System;

namespace TD_Find_Lib
{
	/// <summary>
	/// Immutable, Unity-free rectangle value used for pure layout calculations.
	/// </summary>
	public readonly struct RectBounds : IEquatable<RectBounds>
	{
		/// <summary>Gets the left coordinate.</summary>
		public float X { get; }

		/// <summary>Gets the top coordinate.</summary>
		public float Y { get; }

		/// <summary>Gets the rectangle width.</summary>
		public float Width { get; }

		/// <summary>Gets the rectangle height.</summary>
		public float Height { get; }

		/// <summary>Gets the right edge coordinate (<see cref="X"/> + <see cref="Width"/>).</summary>
		public float XMax => X + Width;

		/// <summary>
		/// Initializes a new <see cref="RectBounds"/>.
		/// </summary>
		public RectBounds(float x, float y, float width, float height)
		{
			X = x;
			Y = y;
			Width = width;
			Height = height;
		}

		/// <inheritdoc />
		public bool Equals(RectBounds other) =>
			X.Equals(other.X) && Y.Equals(other.Y) && Width.Equals(other.Width) && Height.Equals(other.Height);

		/// <inheritdoc />
		public override bool Equals(object obj) => obj is RectBounds other && Equals(other);

		/// <inheritdoc />
		public override int GetHashCode() => HashCode.Combine(X, Y, Width, Height);
	}

	/// <summary>
	/// Provides pure rectangle layout calculations decoupled from <c>UnityEngine.Rect</c>.
	/// </summary>
	public static class RectLayoutMath
	{
		/// <summary>
		/// Returns the right half of <paramref name="rect"/>, clamping its left edge to at least <paramref name="leftPushingX"/>.
		/// </summary>
		/// <param name="rect">The source rectangle bounds.</param>
		/// <param name="leftPushingX">Minimum allowed left X coordinate.</param>
		/// <returns>The clamped right-half rectangle bounds.</returns>
		public static RectBounds RightHalfClamped(RectBounds rect, float leftPushingX)
		{
			float xMin = MathF.Max(rect.X + rect.Width / 2f, leftPushingX);
			return new RectBounds(xMin, rect.Y, rect.XMax - xMin, rect.Height);
		}

		/// <summary>
		/// Returns a right-aligned partition of <paramref name="rect"/> clamped by <paramref name="leftPushingX"/> and <paramref name="desiredWidth"/>.
		/// </summary>
		/// <param name="rect">The source rectangle bounds.</param>
		/// <param name="pct">Proportional split factor.</param>
		/// <param name="leftPushingX">Minimum allowed left X coordinate.</param>
		/// <param name="desiredWidth">Maximum desired width from the right edge.</param>
		/// <returns>The clamped partition rectangle bounds.</returns>
		public static RectBounds RightPartClamped(RectBounds rect, float pct, float leftPushingX, float desiredWidth = 0f)
		{
			float xMin = MathF.Max(MathF.Min(rect.XMax - desiredWidth, rect.X * pct + rect.Width * (1f - pct)), leftPushingX);
			return new RectBounds(xMin, rect.Y, rect.XMax - xMin, rect.Height);
		}
	}
}
