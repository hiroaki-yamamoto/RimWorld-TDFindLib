using System;

namespace TD_Find_Lib
{
	/// <summary>
	/// Caches the ordered array of enum values for <typeparamref name="T"/>.
	/// </summary>
	/// <typeparam name="T">The enum type.</typeparam>
	public static class EnumEx2<T>
	{
		/// <summary>Gets the cached array of declared enum values.</summary>
		public static readonly T[] Arr = (T[])Enum.GetValues(typeof(T));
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
		public static T Next<T>(this T src) where T : Enum
		{
			if (!typeof(T).IsEnum)
				throw new ArgumentException($"Argument {typeof(T).FullName} is not an Enum");

			int i = (Array.IndexOf(EnumEx2<T>.Arr, src) + 1) % EnumEx2<T>.Arr.Length;
			return EnumEx2<T>.Arr[i];
		}
	}
}
