using System;
using System.Collections.Generic;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Provides candidate things for broad map-wide searches (<see cref="SearchListType.All"/> and <see cref="SearchListType.Selectable"/>).
	/// </summary>
	public class AllThingsSourceProvider : IThingSourceProvider
	{
		/// <inheritdoc />
		public SearchListType TargetType => ThingSourcePolicies.AllThingsTarget;

		/// <inheritdoc />
		public bool IsApplicable(SearchListType listType) =>
			ThingSourcePolicies.IsAllThingsApplicable(listType);

		/// <inheritdoc />
		public void GatherThings(Map map, SearchListType listType, List<Thing> outList, bool isGodMode)
		{
			if (!ThingSourceGatherUtility.HasValidListerThings(map) || outList == null)
				return;

			if (listType.HasFlag(SearchListType.All))
			{
				ThingSourceGatherUtility.AppendFiltered(
					map.listerThings.AllThings,
					outList,
					map,
					isGodMode,
					isGodMode ? null : t => ThingQuery.ValidDef(t.def));
			}
			else if (listType.HasFlag(SearchListType.Selectable))
			{
				ThingSourceGatherUtility.AppendFiltered(
					map.listerThings.AllThings,
					outList,
					map,
					isGodMode,
					isGodMode ? (t => t.def.selectable) : (t => t.def.selectable && ThingQuery.ValidDef(t.def)));
			}
		}
	}
}
