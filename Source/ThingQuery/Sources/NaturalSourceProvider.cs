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
		public SearchListType TargetType => SearchListType.Natural;

		/// <inheritdoc />
		public bool IsApplicable(SearchListType listType) =>
			(listType & SearchListType.Natural) != 0 && (listType & (SearchListType.Selectable | SearchListType.All)) == 0;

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
