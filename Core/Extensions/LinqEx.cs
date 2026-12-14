using System;
using System.Collections.Generic;
using System.Linq;

namespace TD_Find_Lib
{
	/// <summary>
	/// Provides high-performance LINQ and collection extensions optimized to minimize GC pressure and execution time.
	/// </summary>
	public static class LinqEx
	{
		/// <summary>
		/// Conditionally filters a sequence using the specified predicate, or returns the original sequence if the predicate is null.
		/// </summary>
		/// <typeparam name="TSource">The type of elements in the collection.</typeparam>
		/// <param name="source">The collection to filter.</param>
		/// <param name="predicate">The condition to filter by, or <c>null</c> to bypass filtering.</param>
		/// <returns>A filtered sequence or the original sequence.</returns>
		public static IEnumerable<TSource> MaybeWhere<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate) =>
			predicate == null ? source : source.Where(predicate);

		/// <summary>
		/// Determines whether a specified minimum number of elements satisfy a condition.
		/// </summary>
		/// <typeparam name="TSource">The type of elements in the collection.</typeparam>
		/// <param name="source">The sequence to evaluate.</param>
		/// <param name="predicate">The condition to test against each element.</param>
		/// <param name="countMin">
		/// The minimum number of matching elements required.
		/// Values less than or equal to 0 default to 1 (equivalent to standard <see cref="Enumerable.Any{TSource}(IEnumerable{TSource}, Func{TSource, bool})"/>).
		/// </param>
		/// <returns><c>true</c> if at least <paramref name="countMin"/> elements satisfy the predicate; otherwise, <c>false</c>.</returns>
		/// <remarks>
		/// <para>Time Complexity: Best-case O(1) via short-circuit return upon reaching threshold; Worst-case O(N).</para>
		/// <para>Space Complexity: O(1) auxiliary space.</para>
		/// </remarks>
		public static bool AnyX<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate, int countMin)
		{
			if (source == null) return false;

			int target = countMin <= 0 ? 1 : countMin;
			int count = 0;

			foreach (TSource element in source)
			{
				if (predicate(element))
				{
					if (++count == target)
						return true;
				}
			}

			return false;
		}

		/// <summary>
		/// Determines whether a specified minimum number of elements in a <see cref="List{TSource}"/> satisfy a condition.
		/// Employs index-based traversal and remaining-element branch pruning to optimize game tick performance.
		/// </summary>
		/// <typeparam name="TSource">The type of elements in the list.</typeparam>
		/// <param name="source">The list to evaluate.</param>
		/// <param name="predicate">The condition to test against each element.</param>
		/// <param name="countMin">
		/// The minimum number of matching elements required.
		/// Values less than or equal to 0 default to 1.
		/// </param>
		/// <returns><c>true</c> if at least <paramref name="countMin"/> elements satisfy the predicate; otherwise, <c>false</c>.</returns>
		/// <remarks>
		/// <para>Time Complexity: Best-case O(1) via early short-circuit; Worst-case O(N).
		/// Prunes evaluation early when remaining elements cannot satisfy the remaining quota.</para>
		/// <para>Space Complexity: O(1) auxiliary space with zero heap allocations.</para>
		/// </remarks>
		public static bool AnyX<TSource>(this List<TSource> source, Func<TSource, bool> predicate, int countMin)
		{
			if (source == null || source.Count == 0) return false;

			int target = countMin <= 0 ? 1 : countMin;
			int total = source.Count;
			if (target > total) return false;

			int count = 0;
			for (int i = 0; i < total; i++)
			{
				if (predicate(source[i]))
				{
					if (++count == target)
						return true;
				}

				// Early pruning: abort if remaining candidates cannot meet the threshold
				if (count + (total - 1 - i) < target)
					return false;
			}

			return false;
		}
	}
}
