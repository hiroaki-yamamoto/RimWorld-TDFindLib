using System;
using System.Collections.Generic;

namespace TD_Find_Lib
{
	/// <summary>
	/// Bitwise flags representing the broad categories of things to search across a map.
	/// </summary>
	[Flags]
	public enum SearchListType
	{
		/// <summary>Selectable things across the map.</summary>
		Selectable = 1,

		/// <summary>All pawns (humans, animals, mechanoids).</summary>
		Everyone = 2,

		/// <summary>Haulable items.</summary>
		Items = 4,

		/// <summary>Artificial buildings and structures.</summary>
		Buildings = 8,

		/// <summary>Selectable plants and flora.</summary>
		Plants = 0x10,

		/// <summary>Natural terrain features and rubble.</summary>
		Natural = 0x20,

		/// <summary>Haulable things that are not standard items.</summary>
		Junk = 0x40,

		/// <summary>All things across the entire map including unselectable items.</summary>
		All = 0x80,

		/// <summary>Things inside containers and pawn inventories.</summary>
		Inventory = 0x100,

		/// <summary>Things potentially needing hauling (DevMode).</summary>
		Haulables = 0x200,

		/// <summary>Things potentially needing merging (DevMode).</summary>
		Mergables = 0x400,

		/// <summary>Filth within the home area (DevMode).</summary>
		FilthInHomeArea = 0x800
	}

	/// <summary>
	/// Target map selection mode for a search.
	/// </summary>
	public enum SearchMapType
	{
		/// <summary>Search only the current active map.</summary>
		CurMap,

		/// <summary>Search across all active maps.</summary>
		AllMaps,

		/// <summary>Search across specifically selected maps.</summary>
		ChosenMaps
	}

	/// <summary>
	/// Pure normalization and flag-combination rules for <see cref="SearchListType"/>.
	/// </summary>
	public static class SearchScopeRules
	{
		private const SearchListType IndividualCategoryFlags =
			SearchListType.Everyone | SearchListType.Items | SearchListType.Buildings
			| SearchListType.Plants | SearchListType.Natural | SearchListType.Junk;

		/// <summary>
		/// Normalizes conflicting <see cref="SearchListType"/> flags, ensuring <see cref="SearchListType.Selectable"/> fallback when zero.
		/// </summary>
		public static SearchListType FixListType(SearchListType listType)
		{
			if ((listType & (SearchListType.Selectable | SearchListType.All)) != 0)
				listType &= ~IndividualCategoryFlags;

			if ((listType & SearchListType.All) != 0)
				listType &= ~SearchListType.Selectable;

			if (listType == 0)
				listType = SearchListType.Selectable;

			return listType;
		}

		/// <summary>
		/// Adds <paramref name="newType"/> to <paramref name="current"/> and resolves mutual exclusions.
		/// </summary>
		public static SearchListType AddListType(SearchListType current, SearchListType newType)
		{
			current |= newType;

			if ((newType & IndividualCategoryFlags) != 0)
				current &= ~(SearchListType.Selectable | SearchListType.All);

			if (newType == SearchListType.Selectable)
				current &= ~SearchListType.All;

			return FixListType(current);
		}

		/// <summary>
		/// Removes <paramref name="oldType"/> from <paramref name="current"/> and normalizes fallback flags.
		/// </summary>
		public static SearchListType RemoveListType(SearchListType current, SearchListType oldType) =>
			FixListType(current & ~oldType);

		/// <summary>
		/// Toggles <paramref name="toggleType"/> in <paramref name="current"/> and normalizes flags.
		/// </summary>
		public static SearchListType ToggleListType(SearchListType current, SearchListType toggleType) =>
			current.HasFlag(toggleType)
				? RemoveListType(current, toggleType)
				: AddListType(current, toggleType);
	}

	/// <summary>
	/// Pure search parameter state container parameterized over the map handle type <typeparamref name="TMap"/>.
	/// </summary>
	/// <typeparam name="TMap">The map reference type.</typeparam>
	public sealed class SearchParametersCore<TMap> where TMap : class
	{
		/// <summary>Gets or sets the candidate list scope flags.</summary>
		public SearchListType ListType { get; set; } = SearchListType.Selectable;

		/// <summary>Gets or sets the map targeting mode.</summary>
		public SearchMapType MapType { get; set; }

		/// <summary>Gets the explicitly chosen maps when <see cref="MapType"/> is <see cref="SearchMapType.ChosenMaps"/>.</summary>
		public List<TMap> SearchMaps { get; } = new();

		/// <summary>Creates a deep copy of these parameters, optionally including <see cref="SearchMaps"/>.</summary>
		public SearchParametersCore<TMap> Clone(bool includeMaps = true)
		{
			SearchParametersCore<TMap> result = new()
			{
				ListType = ListType,
				MapType = MapType
			};

			if (includeMaps)
				result.SearchMaps.AddRange(SearchMaps);

			return result;
		}

		/// <summary>Configures chosen-maps mode and clears previous map selections.</summary>
		public void SetSearchChosenMaps()
		{
			MapType = SearchMapType.ChosenMaps;
			SearchMaps.Clear();
		}

		/// <summary>Targets a single <paramref name="newMap"/> (ignoring <c>null</c>).</summary>
		public void SetSearchMap(TMap newMap)
		{
			MapType = SearchMapType.ChosenMaps;
			SearchMaps.Clear();
			if (newMap != null)
				SearchMaps.Add(newMap);
		}

		/// <summary>Targets multiple <paramref name="newMaps"/> (ignoring <c>null</c> entries).</summary>
		public void SetSearchMaps(IEnumerable<TMap> newMaps)
		{
			MapType = SearchMapType.ChosenMaps;
			SearchMaps.Clear();
			if (newMaps != null)
			{
				foreach (TMap map in newMaps)
				{
					if (map != null)
						SearchMaps.Add(map);
				}
			}
		}

		/// <summary>Adds a non-null, non-duplicate map to <see cref="SearchMaps"/>.</summary>
		public void AddSearchMap(TMap newMap)
		{
			MapType = SearchMapType.ChosenMaps;
			if (newMap != null && !SearchMaps.Contains(newMap))
				SearchMaps.Add(newMap);
		}

		/// <summary>Removes <paramref name="oldMap"/> when in <see cref="SearchMapType.ChosenMaps"/> mode.</summary>
		public bool RemoveSearchMap(TMap oldMap)
		{
			if (MapType != SearchMapType.ChosenMaps)
				return false;

			SearchMaps.Remove(oldMap);
			return true;
		}

		/// <summary>Switches to <see cref="SearchMapType.CurMap"/> mode.</summary>
		public bool SetSearchCurrentMap()
		{
			if (MapType == SearchMapType.CurMap)
				return false;

			MapType = SearchMapType.CurMap;
			SearchMaps.Clear();
			return true;
		}

		/// <summary>Switches to <see cref="SearchMapType.AllMaps"/> mode.</summary>
		public bool SetSearchAllMaps()
		{
			if (MapType == SearchMapType.AllMaps)
				return false;

			MapType = SearchMapType.AllMaps;
			SearchMaps.Clear();
			return true;
		}
	}

	/// <summary>
	/// Pure execution throttling and deterministic result sorting helpers.
	/// </summary>
	public static class SearchExecutionUtility
	{
		/// <summary>
		/// Determines whether a search should re-execute on the current tick and updates throttling state.
		/// </summary>
		public static bool ShouldExecuteThisTick(
			bool active,
			bool oncePerTick,
			int? currentTick,
			ref bool changedSinceRemake,
			ref int lastRemakeTick)
		{
			if (!active)
				return false;

			if (oncePerTick && currentTick.HasValue)
			{
				int tick = currentTick.Value;
				if (changedSinceRemake || lastRemakeTick < tick)
				{
					changedSinceRemake = false;
					lastRemakeTick = tick;
				}
				else
				{
					return false;
				}
			}

			return true;
		}

		/// <summary>
		/// Deterministic comparison matching RimWorld thing sort order: def shortHash, stuff shortHash, and grid cell key (<c>x + z * 1000</c>).
		/// </summary>
		public static int CompareThingSortKeys(
			ushort defHashA, ushort stuffHashA, int posXA, int posZA,
			ushort defHashB, ushort stuffHashB, int posXB, int posZB)
		{
			int cmp = defHashA.CompareTo(defHashB);
			if (cmp != 0)
				return cmp;

			cmp = stuffHashA.CompareTo(stuffHashB);
			if (cmp != 0)
				return cmp;

			int posA = posXA + posZA * 1000;
			int posB = posXB + posZB * 1000;
			return posA.CompareTo(posB);
		}
	}
}
