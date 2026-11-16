using System;
using System.Collections.Generic;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Gathers candidate things located inside inventory holders (<see cref="SearchListType.Inventory"/>,
	/// <see cref="SearchListType.All"/>, or <see cref="SearchListType.Selectable"/>).
	/// </summary>
	public class InventorySourceProvider : IThingSourceProvider
	{
		/// <inheritdoc />
		public SearchListType TargetType => SearchListType.Inventory;

		/// <inheritdoc />
		public bool IsApplicable(SearchListType listType) =>
			(listType & (SearchListType.Inventory | SearchListType.All | SearchListType.Selectable)) != 0;

		/// <inheritdoc />
		public void GatherThings(Map map, SearchListType listType, List<Thing> outList, bool isGodMode)
		{
			if (!ThingSourceGatherUtility.HasValidListerThings(map) || outList == null)
				return;
			if (!isGodMode && map.fogGrid == null)
				return;

			List<Thing> holders = map.listerThings.ThingsInGroup(ThingRequestGroup.ThingHolder);
			if (holders == null || holders.Count == 0) return;

			int count = holders.Count;
			for (int i = 0; i < count; i++)
			{
				Thing t = holders[i];
				if ((isGodMode || !t.Position.Fogged(map)) && t is IThingHolder holder)
				{
					ContentsUtility.AddAllKnownThingsInside(holder, outList);
				}
			}
		}
	}
}
