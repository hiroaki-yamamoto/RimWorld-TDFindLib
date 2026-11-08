using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Provides things from special lister categories (<see cref="SearchListType.Haulables"/>,
	/// <see cref="SearchListType.Mergables"/>, and <see cref="SearchListType.FilthInHomeArea"/>).
	/// </summary>
	public class SpecialListSourceProvider : IThingSourceProvider
	{
		/// <inheritdoc />
		public SearchListType TargetType => SearchListType.Haulables | SearchListType.Mergables | SearchListType.FilthInHomeArea;

		/// <inheritdoc />
		public bool IsApplicable(SearchListType listType) =>
			(listType & TargetType) != 0;

		/// <inheritdoc />
		public void GatherThings(Map map, SearchListType listType, List<Thing> outList, bool isGodMode)
		{
			Func<Thing, bool> visible = isGodMode ? null : t => !t.Position.Fogged(map);

			if (listType.HasFlag(SearchListType.Haulables))
			{
				outList.AddRange(map.listerHaulables.ThingsPotentiallyNeedingHauling().MaybeWhere(visible));
			}

			if (listType.HasFlag(SearchListType.Mergables))
			{
				outList.AddRange(map.listerMergeables.ThingsPotentiallyNeedingMerging().MaybeWhere(visible));
			}

			if (listType.HasFlag(SearchListType.FilthInHomeArea))
			{
				outList.AddRange(map.listerFilthInHomeArea.FilthInHomeArea.MaybeWhere(visible));
			}
		}
	}
}
