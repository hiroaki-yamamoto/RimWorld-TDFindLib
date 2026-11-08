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
			Func<Thing, bool> visible = isGodMode ? null : t => !t.Position.Fogged(map);

			foreach (Thing t in map.listerThings.ThingsInGroup(ThingRequestGroup.ThingHolder).MaybeWhere(visible))
			{
				if (t is IThingHolder holder)
				{
					ContentsUtility.AddAllKnownThingsInside(holder, outList);
				}
			}
		}
	}
}
