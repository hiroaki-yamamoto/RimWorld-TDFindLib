using System;
using System.Collections.Generic;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Utility methods providing high-performance, single-pass, allocation-free candidate gathering for <see cref="IThingSourceProvider"/>.
	/// </summary>
	public static class ThingSourceGatherUtility
	{
		/// <summary>
		/// Determines whether the specified map is non-null and has an initialized <see cref="Map.listerThings"/>.
		/// </summary>
		/// <param name="map">The map to inspect.</param>
		/// <returns><c>true</c> if candidate things can be safely queried from <paramref name="map"/>; otherwise, <c>false</c>.</returns>
		public static bool HasValidListerThings(Map map) => map != null && map.listerThings != null;

		/// <summary>
		/// Appends items from a source list to a target list, applying visibility (fog check) and optional predicate filters in a single pass.
		/// Eliminates multiple LINQ iterator allocations to conserve memory bandwidth and maintain high game TPS.
		/// </summary>
		/// <param name="source">The source collection of things (e.g. from ListerThings).</param>
		/// <param name="target">The target buffer collection where passing items will be added.</param>
		/// <param name="map">The map context for fog checks.</param>
		/// <param name="isGodMode">Whether god mode is active (bypasses fog check).</param>
		/// <param name="extraFilter">Optional additional predicate to filter items.</param>
		/// <remarks>
		/// <para>Time Complexity: O(N) where N is source.Count with single-pass evaluation.</para>
		/// <para>Space Complexity: O(1) auxiliary heap allocations.</para>
		/// </remarks>
		public static void AppendFiltered(List<Thing> source, List<Thing> target, Map map, bool isGodMode, Predicate<Thing> extraFilter = null)
		{
			if (source == null || target == null || source.Count == 0) return;
			if (!isGodMode && (map == null || map.fogGrid == null)) return;

			int count = source.Count;
			if (isGodMode)
			{
				if (extraFilter == null)
				{
					target.AddRange(source);
				}
				else
				{
					for (int i = 0; i < count; i++)
					{
						Thing t = source[i];
						if (extraFilter(t))
							target.Add(t);
					}
				}
			}
			else
			{
				for (int i = 0; i < count; i++)
				{
					Thing t = source[i];
					if (!t.Position.Fogged(map) && (extraFilter == null || extraFilter(t)))
						target.Add(t);
				}
			}
		}

		/// <summary>
		/// Appends items from an <see cref="IEnumerable{Thing}"/> to a target list, applying visibility and predicate filters in a single pass.
		/// </summary>
		/// <param name="source">The source sequence of things.</param>
		/// <param name="target">The target buffer collection.</param>
		/// <param name="map">The map context for fog checks.</param>
		/// <param name="isGodMode">Whether god mode is active.</param>
		/// <param name="extraFilter">Optional additional predicate to filter items.</param>
		/// <remarks>
		/// <para>Time Complexity: O(N) where N is the number of elements in <paramref name="source"/>.</para>
		/// <para>Space Complexity: O(1) auxiliary heap allocations.</para>
		/// </remarks>
		public static void AppendFiltered(IEnumerable<Thing> source, List<Thing> target, Map map, bool isGodMode, Predicate<Thing> extraFilter = null)
		{
			if (source == null || target == null) return;

			if (source is List<Thing> list)
			{
				AppendFiltered(list, target, map, isGodMode, extraFilter);
				return;
			}

			if (!isGodMode && (map == null || map.fogGrid == null)) return;

			foreach (Thing t in source)
			{
				if ((isGodMode || !t.Position.Fogged(map)) && (extraFilter == null || extraFilter(t)))
				{
					target.Add(t);
				}
			}
		}
	}
}
