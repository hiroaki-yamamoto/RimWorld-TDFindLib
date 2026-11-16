using System;
using System.Collections.Generic;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Provides item and junk candidate things for <see cref="SearchListType.Items"/> and <see cref="SearchListType.Junk"/>.
	/// </summary>
	public class ItemJunkSourceProvider : IThingSourceProvider
	{
		/// <inheritdoc />
		public SearchListType TargetType => SearchListType.Items | SearchListType.Junk;

		/// <inheritdoc />
		public bool IsApplicable(SearchListType listType) =>
			(listType & TargetType) != 0 && (listType & (SearchListType.Selectable | SearchListType.All)) == 0;

		/// <inheritdoc />
		public void GatherThings(Map map, SearchListType listType, List<Thing> outList, bool isGodMode)
		{
			if (!ThingSourceGatherUtility.HasValidListerThings(map) || outList == null)
				return;

			// Both Items and Junk specified: haulable ever
			if (listType.HasFlag(SearchListType.Items | SearchListType.Junk))
			{
				ThingSourceGatherUtility.AppendFiltered(
					map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver),
					outList,
					map,
					isGodMode);
			}
			else if (listType.HasFlag(SearchListType.Items))
			{
				ThingSourceGatherUtility.AppendFiltered(
					map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableAlways),
					outList,
					map,
					isGodMode);
			}
			else if (listType.HasFlag(SearchListType.Junk))
			{
				ThingSourceGatherUtility.AppendFiltered(
					map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver),
					outList,
					map,
					isGodMode,
					t => !t.def.alwaysHaulable);
			}
		}
	}
}
