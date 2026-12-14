using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Provides natural candidate things (e.g. rubble rock) for <see cref="SearchListType.Natural"/>.
	/// </summary>
	public class NaturalSourceProvider : IThingSourceProvider
	{
		/// <inheritdoc />
		public SearchListType TargetType => ThingSourcePolicies.NaturalTarget;

		/// <inheritdoc />
		public bool IsApplicable(SearchListType listType) =>
			ThingSourcePolicies.IsNaturalApplicable(listType);

		/// <inheritdoc />
		public void GatherThings(Map map, SearchListType listType, List<Thing> outList, bool isGodMode)
		{
			if (!ThingSourceGatherUtility.HasValidListerThings(map) || outList == null)
				return;

			ThingSourceGatherUtility.AppendFiltered(
				map.listerThings.AllThings,
				outList,
				map,
				isGodMode,
				t => t.def.filthLeaving == ThingDefOf.Filth_RubbleRock);
		}
	}
}
