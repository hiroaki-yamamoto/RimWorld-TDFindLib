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
		public SearchListType TargetType => ThingSourcePolicies.PawnTarget;

		/// <inheritdoc />
		public bool IsApplicable(SearchListType listType) =>
			ThingSourcePolicies.IsPawnApplicable(listType);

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
