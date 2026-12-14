using System;
using System.Collections.Generic;

namespace TD_Find_Lib
{
	/// <summary>
	/// Caches the ordered array of enum values and O(1) cyclic successor map for <typeparamref name="T"/>.
	/// </summary>
	/// <typeparam name="T">The enum type.</typeparam>
	public static class EnumEx2<T>
	{
		/// <summary>Gets the cached array of declared enum values.</summary>
		public static readonly T[] Arr = (T[])Enum.GetValues(typeof(T));

		private static readonly Dictionary<T, T> s_nextMap = BuildNextMap(Arr);

		private static Dictionary<T, T> BuildNextMap(T[] values)
		{
			Dictionary<T, T> map = new(values.Length);
			for (int i = 0; i < values.Length; i++)
			{
				// Preserve first-occurrence index semantics matching Array.IndexOf
				if (!map.ContainsKey(values[i]))
				{
					map[values[i]] = values[(i + 1) % values.Length];
				}
			}
			return map;
		}

		internal static T GetNext(T src)
		{
			if (Arr.Length == 0)
				throw new InvalidOperationException($"Enum type {typeof(T).FullName} defines no values.");

			return s_nextMap.TryGetValue(src, out T next) ? next : Arr[0];
		}
	}

	/// <summary>
	/// Provides extension methods for cycling through <see cref="Enum"/> values.
	/// </summary>
	public static class EnumEx
	{
		/// <summary>
		/// Returns the next declared value of <typeparamref name="T"/>, wrapping around to the first value after the last.
		/// </summary>
		/// <typeparam name="T">A concrete enum type (not <see cref="Enum"/> itself).</typeparam>
		/// <param name="src">The current enum value.</param>
		/// <returns>The subsequent enum value in declaration order.</returns>
		/// <exception cref="ArgumentException">Thrown when <typeparamref name="T"/> is not a concrete enum type.</exception>
		/// <remarks>Time Complexity: O(1) via precomputed dictionary lookup. Thread-safe (immutable cache).</remarks>
		public static T Next<T>(this T src) where T : Enum
		{
			if (!typeof(T).IsEnum)
				throw new ArgumentException($"Argument {typeof(T).FullName} is not an Enum");

			return EnumEx2<T>.GetNext(src);
		}
	}
}
