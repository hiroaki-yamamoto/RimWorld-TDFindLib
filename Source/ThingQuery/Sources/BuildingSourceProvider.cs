using System;
using System.Collections.Generic;
using System.Linq;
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
		public SearchListType TargetType => SearchListType.Buildings;

		/// <inheritdoc />
		public bool IsApplicable(SearchListType listType) =>
			(listType & SearchListType.Buildings) != 0 && (listType & (SearchListType.Selectable | SearchListType.All)) == 0;

		/// <inheritdoc />
		public void GatherThings(Map map, SearchListType listType, List<Thing> outList, bool isGodMode)
		{
			Func<Thing, bool> visible = isGodMode ? null : t => !t.Position.Fogged(map);
			outList.AddRange(map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial)
				.Where(t => t.def.filthLeaving != ThingDefOf.Filth_RubbleRock)
				.MaybeWhere(visible));
		}
	}
}
