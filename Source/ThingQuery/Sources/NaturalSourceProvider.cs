using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Provides natural candidate things (e.g. rubble rock) for <see cref="SearchListType.Natural"/>.
	/// </summary>
	public class NaturalSourceProvider : IThingSourceProvider
	{
		/// <inheritdoc />
		public SearchListType TargetType => SearchListType.Natural;

		/// <inheritdoc />
		public bool IsApplicable(SearchListType listType) =>
			(listType & SearchListType.Natural) != 0 && (listType & (SearchListType.Selectable | SearchListType.All)) == 0;

		/// <inheritdoc />
		public void GatherThings(Map map, SearchListType listType, List<Thing> outList, bool isGodMode)
		{
			Func<Thing, bool> visible = isGodMode ? null : t => !t.Position.Fogged(map);
			outList.AddRange(map.listerThings.AllThings
				.Where(t => t.def.filthLeaving == ThingDefOf.Filth_RubbleRock)
				.MaybeWhere(visible));
		}
	}
}
