using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Provides plant candidate things for <see cref="SearchListType.Plants"/>.
	/// </summary>
	public class PlantSourceProvider : IThingSourceProvider
	{
		/// <inheritdoc />
		public SearchListType TargetType => SearchListType.Plants;

		/// <inheritdoc />
		public bool IsApplicable(SearchListType listType) =>
			(listType & SearchListType.Plants) != 0 && (listType & (SearchListType.Selectable | SearchListType.All)) == 0;

		/// <inheritdoc />
		public void GatherThings(Map map, SearchListType listType, List<Thing> outList, bool isGodMode)
		{
			Func<Thing, bool> visible = isGodMode ? null : t => !t.Position.Fogged(map);
			outList.AddRange(map.listerThings.ThingsInGroup(ThingRequestGroup.Plant)
				.Where(t => t.def.selectable)
				.MaybeWhere(visible));
		}
	}
}
