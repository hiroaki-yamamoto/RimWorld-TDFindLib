using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Provides artificial building candidate things for <see cref="SearchListType.Buildings"/>.
	/// </summary>
	public class BuildingSourceProvider : IThingSourceProvider
	{
		/// <inheritdoc />
		public SearchListType TargetType => ThingSourcePolicies.BuildingTarget;

		/// <inheritdoc />
		public bool IsApplicable(SearchListType listType) =>
			ThingSourcePolicies.IsBuildingApplicable(listType);

		/// <inheritdoc />
		public void GatherThings(Map map, SearchListType listType, List<Thing> outList, bool isGodMode)
		{
			if (!ThingSourceGatherUtility.HasValidListerThings(map) || outList == null)
				return;

			ThingSourceGatherUtility.AppendFiltered(
				map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial),
				outList,
				map,
				isGodMode,
				t => t.def.filthLeaving != ThingDefOf.Filth_RubbleRock);
		}
	}
}
