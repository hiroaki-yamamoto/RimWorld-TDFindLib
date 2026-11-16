using System;
using System.Collections.Generic;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Provides pawn candidate things for <see cref="SearchListType.Everyone"/>.
	/// </summary>
	public class PawnSourceProvider : IThingSourceProvider
	{
		/// <inheritdoc />
		public SearchListType TargetType => SearchListType.Everyone;

		/// <inheritdoc />
		public bool IsApplicable(SearchListType listType) =>
			(listType & SearchListType.Everyone) != 0 && (listType & (SearchListType.Selectable | SearchListType.All)) == 0;

		/// <inheritdoc />
		public void GatherThings(Map map, SearchListType listType, List<Thing> outList, bool isGodMode)
		{
			if (!ThingSourceGatherUtility.HasValidListerThings(map) || outList == null)
				return;

			ThingSourceGatherUtility.AppendFiltered(
				map.listerThings.ThingsInGroup(ThingRequestGroup.Pawn),
				outList,
				map,
				isGodMode);
		}
	}
}
