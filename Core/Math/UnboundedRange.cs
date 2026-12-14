namespace TD_Find_Lib
{
	/// <summary>
	/// Pure integer range supporting unbounded minimum and maximum semantics without RimWorld dependencies.
	/// When selected boundaries equal absolute boundaries, values beyond those boundaries are treated as included.
	/// </summary>
	public struct UnboundedIntRange
	{
		/// <summary>The absolute minimum allowed boundary.</summary>
		public int absMin;

		/// <summary>The absolute maximum allowed boundary.</summary>
		public int absMax;

		/// <summary>The selected minimum value.</summary>
		public int min;

		/// <summary>The selected maximum value.</summary>
		public int max;

		/// <summary>
		/// Initializes a new <see cref="UnboundedIntRange"/> with matching absolute and selected bounds.
		/// </summary>
		public UnboundedIntRange(int min, int max)
		{
			absMin = min;
			absMax = max;
			this.min = min;
			this.max = max;
		}

		/// <summary>
		/// Initializes a new <see cref="UnboundedIntRange"/> with explicit absolute and selected bounds.
		/// </summary>
		public UnboundedIntRange(int absMin, int absMax, int selMin, int selMax)
		{
			this.absMin = absMin;
			this.absMax = absMax;
			min = selMin;
			max = selMax;
		}

		/// <summary>
		/// Converts an <see cref="UnboundedFloatRange"/> to an <see cref="UnboundedIntRange"/> by truncating bounds.
		/// </summary>
		public static implicit operator UnboundedIntRange(UnboundedFloatRange floatRange) =>
			new((int)floatRange.absMin, (int)floatRange.absMax, (int)floatRange.min, (int)floatRange.max);

		/// <summary>
		/// Determines whether <paramref name="val"/> falls within the unbounded range.
		/// </summary>
		/// <param name="val">The integer value to evaluate.</param>
		/// <returns><c>true</c> if included; otherwise, <c>false</c>.</returns>
		public readonly bool Includes(int val) =>
			(val >= min && val <= max)
			|| (val < absMin && min == absMin)
			|| (val > absMax && max == absMax);
	}

	/// <summary>
	/// Pure floating-point range supporting unbounded minimum and maximum semantics without RimWorld dependencies.
	/// </summary>
	public struct UnboundedFloatRange
	{
		/// <summary>The absolute minimum allowed boundary.</summary>
		public float absMin;

		/// <summary>The absolute maximum allowed boundary.</summary>
		public float absMax;

		/// <summary>The selected minimum value.</summary>
		public float min;

		/// <summary>The selected maximum value.</summary>
		public float max;

		/// <summary>
		/// Initializes a new <see cref="UnboundedFloatRange"/> with matching absolute and selected bounds.
		/// </summary>
		public UnboundedFloatRange(float min, float max)
		{
			absMin = min;
			absMax = max;
			this.min = min;
			this.max = max;
		}

		/// <summary>
		/// Initializes a new <see cref="UnboundedFloatRange"/> with explicit absolute and selected bounds.
		/// </summary>
		public UnboundedFloatRange(float absMin, float absMax, float selMin, float selMax)
		{
			this.absMin = absMin;
			this.absMax = absMax;
			min = selMin;
			max = selMax;
		}

		/// <summary>
		/// Converts an <see cref="UnboundedIntRange"/> to an <see cref="UnboundedFloatRange"/>.
		/// </summary>
		public static implicit operator UnboundedFloatRange(UnboundedIntRange intRange) =>
			new(intRange.absMin, intRange.absMax, intRange.min, intRange.max);

		/// <summary>
		/// Determines whether <paramref name="val"/> falls within the unbounded range.
		/// </summary>
		/// <param name="val">The float value to evaluate.</param>
		/// <returns><c>true</c> if included; otherwise, <c>false</c>.</returns>
		public readonly bool Includes(float val) =>
			(val >= min && val <= max)
			|| (val < absMin && min == absMin)
			|| (val > absMax && max == absMax);
	}
}
