using System;
using System.Collections.Generic;
using System.Linq;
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
			Func<Thing, bool> visible = isGodMode ? null : t => !t.Position.Fogged(map);

			// Both Items and Junk specified: haulable ever
			if (listType.HasFlag(SearchListType.Items | SearchListType.Junk))
			{
				outList.AddRange(map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver).MaybeWhere(visible));
			}
			else if (listType.HasFlag(SearchListType.Items))
			{
				outList.AddRange(map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableAlways).MaybeWhere(visible));
			}
			else if (listType.HasFlag(SearchListType.Junk))
			{
				outList.AddRange(map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver)
					.Where(t => !t.def.alwaysHaulable)
					.MaybeWhere(visible));
			}
		}
	}
}
