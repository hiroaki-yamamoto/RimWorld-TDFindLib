using System;
using System.Collections.Generic;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Utility methods providing high-performance, single-pass, allocation-free candidate gathering for <see cref="IThingSourceProvider"/>.
	/// Delegates filtering logic to <see cref="GatherFilterCore"/>.
	/// </summary>
	public static class ThingSourceGatherUtility
	{
		/// <summary>
		/// Determines whether the specified map is non-null and has an initialized <see cref="Map.listerThings"/>.
		/// </summary>
		public static bool HasValidListerThings(Map map) => map != null && map.listerThings != null;

		private static readonly Func<Thing, Map, bool> s_isThingFogged = static (t, m) => t.Position.Fogged(m);

		/// <summary>
		/// Appends items from a source list to a target list, applying visibility (fog check) and optional predicate filters in a single pass.
		/// </summary>
		public static void AppendFiltered(List<Thing> source, List<Thing> target, Map map, bool isGodMode, Predicate<Thing> extraFilter = null) =>
			GatherFilterCore.AppendFiltered(
				source,
				target,
				isGodMode,
				hasFogContext: map != null && map.fogGrid != null,
				fogContext: map,
				isFogged: s_isThingFogged,
				extraFilter: extraFilter);

		/// <summary>
		/// Appends items from an <see cref="IEnumerable{Thing}"/> to a target list, applying visibility and predicate filters in a single pass.
		/// </summary>
		public static void AppendFiltered(IEnumerable<Thing> source, List<Thing> target, Map map, bool isGodMode, Predicate<Thing> extraFilter = null) =>
			GatherFilterCore.AppendFiltered(
				source,
				target,
				isGodMode,
				hasFogContext: map != null && map.fogGrid != null,
				fogContext: map,
				isFogged: s_isThingFogged,
				extraFilter: extraFilter);
	}
}
