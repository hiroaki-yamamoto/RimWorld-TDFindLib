using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Provides candidate things for broad map-wide searches (<see cref="SearchListType.All"/> and <see cref="SearchListType.Selectable"/>).
	/// </summary>
	public class AllThingsSourceProvider : IThingSourceProvider
	{
		/// <inheritdoc />
		public SearchListType TargetType => SearchListType.All | SearchListType.Selectable;

		/// <inheritdoc />
		public bool IsApplicable(SearchListType listType) =>
			(listType & TargetType) != 0;

		/// <inheritdoc />
		public void GatherThings(Map map, SearchListType listType, List<Thing> outList, bool isGodMode)
		{
			Func<Thing, bool> valid = isGodMode ? null : t => ThingQuery.ValidDef(t.def) && !t.Position.Fogged(map);

			if (listType.HasFlag(SearchListType.All))
			{
				outList.AddRange(map.listerThings.AllThings.MaybeWhere(valid));
			}
			else if (listType.HasFlag(SearchListType.Selectable))
			{
				outList.AddRange(map.listerThings.AllThings.Where(t => t.def.selectable).MaybeWhere(valid));
			}
		}
	}
}
