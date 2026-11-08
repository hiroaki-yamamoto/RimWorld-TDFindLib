using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Provides things from special lister categories (<see cref="SearchListType.Haulables"/>,
	/// <see cref="SearchListType.Mergables"/>, and <see cref="SearchListType.FilthInHomeArea"/>).
	/// </summary>
	public class SpecialListSourceProvider : IThingSourceProvider
	{
		/// <inheritdoc />
		public SearchListType TargetType => SearchListType.Haulables | SearchListType.Mergables | SearchListType.FilthInHomeArea;

		/// <inheritdoc />
		public bool IsApplicable(SearchListType listType) =>
			(listType & TargetType) != 0;

		/// <inheritdoc />
		public void GatherThings(Map map, SearchListType listType, List<Thing> outList, bool isGodMode)
		{
			if (listType.HasFlag(SearchListType.Haulables))
			{
				ThingSourceGatherUtility.AppendFiltered(
					map.listerHaulables.ThingsPotentiallyNeedingHauling(),
					outList,
					map,
					isGodMode);
			}

			if (listType.HasFlag(SearchListType.Mergables))
			{
				ThingSourceGatherUtility.AppendFiltered(
					map.listerMergeables.ThingsPotentiallyNeedingMerging(),
					outList,
					map,
					isGodMode);
			}

			if (listType.HasFlag(SearchListType.FilthInHomeArea))
			{
				ThingSourceGatherUtility.AppendFiltered(
					map.listerFilthInHomeArea.FilthInHomeArea,
					outList,
					map,
					isGodMode);
			}
		}
	}
}
