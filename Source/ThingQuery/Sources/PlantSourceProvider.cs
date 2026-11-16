using System;
using System.Collections.Generic;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Provides plant candidate things for <see cref="SearchListType.Plants"/>.
	/// </summary>
	public class PlantSourceProvider : IThingSourceProvider
	{
		/// <inheritdoc />
		public SearchListType TargetType => SearchListType.Plants;

		/// <inheritdoc />
		public bool IsApplicable(SearchListType listType) =>
			(listType & SearchListType.Plants) != 0 && (listType & (SearchListType.Selectable | SearchListType.All)) == 0;

		/// <inheritdoc />
		public void GatherThings(Map map, SearchListType listType, List<Thing> outList, bool isGodMode)
		{
			if (!ThingSourceGatherUtility.HasValidListerThings(map) || outList == null)
				return;

			ThingSourceGatherUtility.AppendFiltered(
				map.listerThings.ThingsInGroup(ThingRequestGroup.Plant),
				outList,
				map,
				isGodMode,
				t => t.def.selectable);
		}
	}
}
