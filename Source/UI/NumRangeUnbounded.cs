using System;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Represents an integer range that supports unbounded minimum and maximum semantics.
	/// </summary>
	/// <remarks>
	/// When the selected range includes the absolute boundaries, values beyond those boundaries
	/// are treated as inclusive ("or lower" / "or higher").
	/// </remarks>
	public struct IntRangeUB
	{
		/// <summary>The currently selected integer range.</summary>
		public IntRange range;

		/// <summary>The absolute maximum and minimum limits allowed.</summary>
		public IntRange absRange;

		/// <summary>
		/// Initializes a new instance with the specified bounds.
		/// </summary>
		/// <param name="min">The absolute and selected minimum.</param>
		/// <param name="max">The absolute and selected maximum.</param>
		public IntRangeUB(int min, int max)
		{
			absRange.min = min;
			absRange.max = max;
			range = absRange;
		}

		/// <summary>
		/// Initializes a new instance with explicit absolute and selected ranges.
		/// </summary>
		/// <param name="absMin">The absolute minimum boundary.</param>
		/// <param name="absMax">The absolute maximum boundary.</param>
		/// <param name="selMin">The selected minimum value.</param>
		/// <param name="selMax">The selected maximum value.</param>
		public IntRangeUB(int absMin, int absMax, int selMin, int selMax)
		{
			absRange.min = absMin;
			absRange.max = absMax;
			range.min = selMin;
			range.max = selMax;
		}

		/// <summary>
		/// Initializes a new instance from an existing <see cref="IntRange"/>.
		/// </summary>
		/// <param name="range">The integer range.</param>
		public IntRangeUB(IntRange range)
		{
			this.range = this.absRange = range;
		}

		/// <summary>
		/// Initializes a new instance from absolute and selected <see cref="IntRange"/> instances.
		/// </summary>
		/// <param name="absRange">The absolute boundary range.</param>
		/// <param name="selRange">The selected value range.</param>
		public IntRangeUB(IntRange absRange, IntRange selRange)
		{
			this.absRange = absRange;
			this.range = selRange;
		}

		public static implicit operator IntRangeUB(IntRange range) => new(range);

		public static implicit operator IntRangeUB(FloatRangeUB floatRange) =>
			new((int)floatRange.absRange.min, (int)floatRange.absRange.max, (int)floatRange.range.min, (int)floatRange.range.max);

		/// <summary>Gets or sets the selected minimum value.</summary>
		public int min
		{
			get => range.min;
			set => range.min = value;
		}

		/// <summary>Gets or sets the selected maximum value.</summary>
		public int max
		{
			get => range.max;
			set => range.max = value;
		}

		/// <summary>
		/// Determines whether the specified integer value falls within the unbounded range.
		/// </summary>
		/// <param name="val">The integer value to evaluate.</param>
		/// <returns><c>true</c> if included; otherwise, <c>false</c>.</returns>
		public bool Includes(int val) =>
			(val >= range.min && val <= range.max)
			|| (val < absRange.min && range.min == absRange.min)
			|| (val > absRange.max && range.max == absRange.max);
	}

	/// <summary>
	/// Represents a floating-point range that supports unbounded minimum and maximum semantics.
	/// </summary>
	public struct FloatRangeUB
	{
		/// <summary>The currently selected float range.</summary>
		public FloatRange range;

		/// <summary>The absolute maximum and minimum limits allowed.</summary>
		public FloatRange absRange;

		/// <summary>
		/// Initializes a new instance with the specified bounds.
		/// </summary>
		/// <param name="min">The absolute and selected minimum.</param>
		/// <param name="max">The absolute and selected maximum.</param>
		public FloatRangeUB(float min, float max)
		{
			absRange.min = min;
			absRange.max = max;
			range = absRange;
		}

		/// <summary>
		/// Initializes a new instance with explicit absolute and selected ranges.
		/// </summary>
		/// <param name="absMin">The absolute minimum boundary.</param>
		/// <param name="absMax">The absolute maximum boundary.</param>
		/// <param name="selMin">The selected minimum value.</param>
		/// <param name="selMax">The selected maximum value.</param>
		public FloatRangeUB(float absMin, float absMax, float selMin, float selMax)
		{
			absRange.min = absMin;
			absRange.max = absMax;
			range.min = selMin;
			range.max = selMax;
		}

		/// <summary>
		/// Initializes a new instance from an existing <see cref="FloatRange"/>.
		/// </summary>
		/// <param name="range">The float range.</param>
		public FloatRangeUB(FloatRange range)
		{
			this.range = this.absRange = range;
		}

		/// <summary>
		/// Initializes a new instance from absolute and selected <see cref="FloatRange"/> instances.
		/// </summary>
		/// <param name="absRange">The absolute boundary range.</param>
		/// <param name="selRange">The selected value range.</param>
		public FloatRangeUB(FloatRange absRange, FloatRange selRange)
		{
			this.absRange = absRange;
			this.range = selRange;
		}

		public static implicit operator FloatRangeUB(FloatRange range) => new(range);

		public static implicit operator FloatRangeUB(IntRangeUB intRange) =>
			new(intRange.absRange.min, intRange.absRange.max, intRange.range.min, intRange.range.max);

		/// <summary>Gets or sets the selected minimum value.</summary>
		public float min
		{
			get => range.min;
			set => range.min = value;
		}

		/// <summary>Gets or sets the selected maximum value.</summary>
		public float max
		{
			get => range.max;
			set => range.max = value;
		}

		/// <summary>
		/// Determines whether the specified float value falls within the unbounded range.
		/// </summary>
		/// <param name="val">The float value to evaluate.</param>
		/// <returns><c>true</c> if included; otherwise, <c>false</c>.</returns>
		public bool Includes(float val) =>
			(val >= range.min && val <= range.max)
			|| (val < absRange.min && range.min == absRange.min)
			|| (val > absRange.max && range.max == absRange.max);
	}
}
