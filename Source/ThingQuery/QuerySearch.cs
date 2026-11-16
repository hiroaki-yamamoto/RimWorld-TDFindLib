using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Verse;
using RimWorld;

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
	/// Holds parameters defining what and where a <see cref="QuerySearch"/> should execute.
	/// </summary>
	public class SearchParameters
	{
		/// <summary>What basic list of things to search.</summary>
		public SearchListType listType = SearchListType.Selectable;

		/// <summary>Map target selection mode.</summary>
		public SearchMapType mapType;

		/// <summary>Specific maps to search when <see cref="mapType"/> is <see cref="SearchMapType.ChosenMaps"/>.</summary>
		public List<Map> searchMaps = new();

		/// <summary>
		/// Creates a deep copy of these search parameters.
		/// </summary>
		/// <param name="includeMaps">Whether to copy map references.</param>
		/// <returns>A new <see cref="SearchParameters"/> instance.</returns>
		public SearchParameters Clone(bool includeMaps = true)
		{
			SearchParameters result = new()
			{
				listType = listType,
				mapType = mapType
			};

			if (includeMaps)
				result.searchMaps.AddRange(searchMaps);

			return result;
		}

		/// <summary>
		/// Serializes or deserializes parameters via RimWorld Scribe.
		/// </summary>
		public void ExposeData()
		{
			Scribe_Values.Look(ref listType, "listType");
			Scribe_Values.Look(ref mapType, "mapType");

			if (listType == 0)
				listType = SearchListType.Selectable;

			Scribe_Collections.Look(ref searchMaps, "searchMaps", LookMode.Reference);
			searchMaps.RemoveAll(map => map == null);
		}
	}

	/// <summary>
	/// Holds the found items and statistics resulting from executing a <see cref="QuerySearch"/>.
	/// </summary>
	public class SearchResult
	{
		/// <summary>The maps that were searched.</summary>
		public List<Map> resultMaps = new();

		/// <summary>Combined list of all found things across searched maps.</summary>
		public List<Thing> allThings = new();

		/// <summary>Total count of found things including individual stack sizes.</summary>
		public int allThingsCount;

		/// <summary>Dictionary mapping each searched map to its matching things.</summary>
		public Dictionary<Map, List<Thing>> mapThings = new();

		/// <summary>Whether god mode was active when the search was executed.</summary>
		public bool godMode;
	}

	/// <summary>
	/// Interface representing an entity that exposes an underlying <see cref="QuerySearch"/>.
	/// </summary>
	public interface IQuerySearch : IExposable
	{
		/// <summary>Gets the search instance.</summary>
		QuerySearch Search { get; }
	}

	/// <summary>
	/// Root orchestrator for a TD Find Lib search.
	/// </summary>
	/// <remarks>
	/// Refactored to adhere to the Single Responsibility Principle (SRP) and Open/Closed Principle (OCP):
	/// candidate item retrieval is delegated to <see cref="ThingSourceDispatcher"/>, and first-use
	/// notifications are handled by <see cref="TutorialNotificationService"/>.
	/// </remarks>
	public class QuerySearch : QueryHolder, IQuerySearch
	{
		/// <inheritdoc />
		public QuerySearch Search => this;

		/// <summary>Configuration parameters defining the search scope.</summary>
		public SearchParameters parameters = new();

		/// <summary>The results produced by the latest search execution.</summary>
		public SearchResult result = new();

		/// <inheritdoc />
		public override string ToString() => $"QuerySearch \"{name}\"";

		/// <summary>
		/// Whether this search is actively running and updating its result list.
		/// Inactive searches in the library do not execute periodically.
		/// </summary>
		public bool active;

		/// <inheritdoc />
		public override void NotifyUpdated()
		{
			RebindMap();
			Changed();
		}

		/// <inheritdoc />
		public override bool Active => active;

		/// <summary>Gets the current search list type flags.</summary>
		public SearchListType ListType => parameters.listType;

		/// <summary>Sets a new search list type, normalizing conflicting flags.</summary>
		public void SetListType(SearchListType newType, bool remake = true)
		{
			parameters.listType = newType;
			FixListType();
			if (remake) Changed();
		}

		/// <summary>Adds a search list type flag, resolving conflicts.</summary>
		public void AddListType(SearchListType newType, bool remake = true)
		{
			parameters.listType |= newType;

			if ((newType & (SearchListType.Everyone | SearchListType.Items | SearchListType.Buildings
					| SearchListType.Plants | SearchListType.Natural | SearchListType.Junk)) != 0)
			{
				parameters.listType &= ~(SearchListType.Selectable | SearchListType.All);
			}

			if (newType == SearchListType.Selectable)
			{
				parameters.listType &= ~SearchListType.All;
			}

			FixListType();
			if (remake) Changed();
		}

		/// <summary>Removes a search list type flag.</summary>
		public void RemoveListType(SearchListType oldType, bool remake = true)
		{
			parameters.listType &= ~oldType;
			FixListType();
			if (remake) Changed();
		}

		/// <summary>Toggles a search list type flag.</summary>
		public void ToggleListType(SearchListType toggleType, bool remake = true)
		{
			if (parameters.listType.HasFlag(toggleType))
				RemoveListType(toggleType);
			else
				AddListType(toggleType);
		}

		private void FixListType()
		{
			if ((parameters.listType & (SearchListType.Selectable | SearchListType.All)) != 0)
			{
				parameters.listType &= ~(SearchListType.Everyone | SearchListType.Items | SearchListType.Buildings
					| SearchListType.Plants | SearchListType.Natural | SearchListType.Junk);
			}
			if ((parameters.listType & SearchListType.All) != 0)
			{
				parameters.listType &= ~SearchListType.Selectable;
			}
			if (parameters.listType == 0)
				parameters.listType = SearchListType.Selectable;
		}

		/// <summary>Notifies all child queries that target maps have changed.</summary>
		public void NotifyMapChange()
		{
			UnbindMap();
			children.ForEach((ThingQuery q) => q.Notify_NewMap());
		}

		/// <summary>Configures the search to target custom chosen maps.</summary>
		public void SetSearchChosenMaps()
		{
			parameters.mapType = SearchMapType.ChosenMaps;
			parameters.searchMaps.Clear();
		}

		/// <summary>Sets a single map to search.</summary>
		public void SetSearchMap(Map newMap, bool remake = true)
		{
			parameters.mapType = SearchMapType.ChosenMaps;
			parameters.searchMaps.Clear();
			if (newMap != null)
				parameters.searchMaps.Add(newMap);

			NotifyMapChange();
			if (remake) Changed();
		}

		/// <summary>Sets multiple maps to search.</summary>
		public void SetSearchMaps(IEnumerable<Map> newMaps, bool remake = true)
		{
			parameters.mapType = SearchMapType.ChosenMaps;
			parameters.searchMaps.Clear();
			if (newMaps != null)
			{
				foreach (Map map in newMaps)
				{
					if (map != null)
						parameters.searchMaps.Add(map);
				}
			}

			NotifyMapChange();
			if (remake) Changed();
		}

		/// <summary>Adds a map to the search list.</summary>
		public void AddSearchMap(Map newMap, bool remake = true)
		{
			parameters.mapType = SearchMapType.ChosenMaps;
			if (newMap != null && !parameters.searchMaps.Contains(newMap))
				parameters.searchMaps.Add(newMap);

			NotifyMapChange();
			if (remake) Changed();
		}

		/// <summary>Removes a map from the search list.</summary>
		public void RemoveSearchMap(Map oldMap, bool remake = true)
		{
			if (parameters.mapType != SearchMapType.ChosenMaps) return;

			parameters.searchMaps.Remove(oldMap);

			NotifyMapChange();
			if (remake) Changed();
		}

		/// <summary>Toggles inclusion of a map in the search list.</summary>
		public void ToggleSearchMap(Map toggleMap, bool remake = true)
		{
			if (parameters.mapType != SearchMapType.ChosenMaps)
			{
				SetSearchMap(toggleMap, remake);
				return;
			}

			if (parameters.searchMaps.Contains(toggleMap))
			{
				if (parameters.searchMaps.Count == 1)
					Messages.Message("TD.HeyManWeHaveToSearchSomewhere".Translate(), MessageTypeDefOf.RejectInput, false);
				else
					parameters.searchMaps.Remove(toggleMap);
			}
			else
				parameters.searchMaps.Add(toggleMap);

			NotifyMapChange();
			if (remake) Changed();
		}

		/// <summary>Configures search to execute on the current active map.</summary>
		public void SetSearchCurrentMap(bool remake = true)
		{
			if (parameters.mapType == SearchMapType.CurMap) return;

			parameters.mapType = SearchMapType.CurMap;
			parameters.searchMaps.Clear();

			NotifyMapChange();
			if (remake) Changed();
		}

		/// <summary>Configures search to execute across all loaded maps.</summary>
		public void SetSearchAllMaps(bool remake = true)
		{
			if (parameters.mapType == SearchMapType.AllMaps) return;

			parameters.mapType = SearchMapType.AllMaps;
			parameters.searchMaps.Clear();

			NotifyMapChange();
			if (remake) Changed();
		}

		/// <summary>Gets the current map selection mode.</summary>
		public SearchMapType MapType => parameters.mapType;

		/// <summary>Gets the list of chosen maps, or <c>null</c> if not in chosen maps mode.</summary>
		public List<Map> ChosenMaps =>
			parameters.mapType == SearchMapType.ChosenMaps && !ForceCurMap() ? parameters.searchMaps : null;

		/// <summary>Determines whether the search targets all maps.</summary>
		public bool AllMaps() =>
			parameters.mapType == SearchMapType.AllMaps && !ForceCurMap();

		/// <summary>Determines whether the search targets the current map.</summary>
		public bool CurMap() =>
			parameters.mapType == SearchMapType.CurMap || ForceCurMap();

		/// <summary>Determines whether any child query restricts execution strictly to the current map.</summary>
		public bool ForceCurMap() => children.Any(f => f.CurMapOnly);

		/// <summary>
		/// Initializes an inactive query search targeting the current map.
		/// </summary>
		public QuerySearch() : base()
		{
			TutorialNotificationService.CheckAndShowListingTutorial();
		}

		/// <summary>
		/// Initializes an active query search bound to the specified map.
		/// </summary>
		/// <param name="map">The map to search.</param>
		public QuerySearch(Map map = null) : this()
		{
			if (map != null)
			{
				active = true;
				SetSearchMap(map, false);
			}
		}

		/// <inheritdoc />
		public override void Reset()
		{
			base.Reset();
			parameters = new();
			result = new();
			changedSinceRemake = true;
		}

		/// <inheritdoc />
		public override void ExposeData()
		{
			Scribe_Values.Look(ref name, "name");
			Scribe_Values.Look(ref active, "active");
			parameters.ExposeData();
			base.ExposeData();
		}

		/// <summary>Generates a formatted string suffix describing the maps searched.</summary>
		public string GetMapNameSuffix()
		{
			StringBuilder sb = new(" <i>(");

			if (AllMaps())
				sb.Append("TD.AllMaps".Translate());
			else if (result.resultMaps.Any(x => x?.info?.parent != null))
				sb.Append(string.Join(", ", result.resultMaps.Where(x => x?.info?.parent != null).Select(m => m.Parent.LabelCap)));
			else if (parameters.searchMaps.Any(x => x?.info?.parent != null))
				sb.Append(string.Join(", ", parameters.searchMaps.Where(x => x?.info?.parent != null).Select(m => m.Parent.LabelCap)));
			else return "";

			sb.Append(")</i>");
			return sb.ToString();
		}

		/// <summary>Generates a user-facing label for the map selection option button.</summary>
		public string GetMapOptionLabel()
		{
			StringBuilder sb = new("TD.Searching".Translate());

			if (AllMaps())
				sb.Append("TD.AllMaps".Translate());
			else if (CurMap())
				sb.Append("TD.CurrentMap".Translate());
			else if (parameters.searchMaps.Count == 1 && parameters.searchMaps[0]?.info?.parent != null)
				sb.Append(parameters.searchMaps[0].Parent.LabelCap);
			else
				sb.Append("TD.ChosenMaps".Translate());

			return sb.ToString();
		}

		/// <summary>Defines the type of clone operation to perform.</summary>
		public enum CloneType { Save, Edit, Use }

		/// <summary>
		/// Arguments parameterizing a search cloning operation.
		/// </summary>
		public struct CloneArgs
		{
			public CloneType type;
			public Map map;
			public List<Map> maps;
			public string newName;

			public static readonly CloneArgs save = new();
			public static readonly CloneArgs edit = new() { type = CloneType.Edit };
			public static readonly CloneArgs use = new() { type = CloneType.Use };
		}

		/// <summary>
		/// Clones this search according to the specified arguments.
		/// </summary>
		public QuerySearch Clone(CloneArgs args)
		{
			return args.type switch
			{
				CloneType.Save => CloneInactive(args.newName),
				CloneType.Edit => CloneInactive(args.newName),
				CloneType.Use =>
					args.maps != null ? CloneForUse(args.maps, args.newName)
					: CloneForUseSingle(args.map, args.newName),
				_ => null
			};
		}

		/// <summary>Clones this search as an inactive copy for saving in a library.</summary>
		public QuerySearch CloneInactive(string newName = null)
		{
			QuerySearch newSearch = new()
			{
				name = newName ?? name,
				active = false,
				parameters = parameters.Clone(false)
			};

			newSearch.children = children.Clone(newSearch);
			return newSearch;
		}

		/// <summary>Clones this search as an active copy for immediate execution on a single map.</summary>
		public QuerySearch CloneForUseSingle(Map newMap = null, string newName = null)
		{
			return newMap != null
				? CloneForUse(new List<Map> { newMap }, newName)
				: CloneForUse(null, newName);
		}

		/// <summary>Clones this search as an active copy for immediate execution on multiple maps.</summary>
		public QuerySearch CloneForUse(List<Map> newMaps = null, string newName = null)
		{
			QuerySearch newSearch = new()
			{
				name = newName ?? name,
				active = true,
				parameters = parameters.Clone()
			};

			if (newMaps != null)
				newSearch.SetSearchMaps(newMaps, false);

			if (newSearch.parameters.mapType == SearchMapType.ChosenMaps && newSearch.parameters.searchMaps.Count == 0)
				newSearch.SetSearchMap(Find.CurrentMap, false);

			newSearch.children = children.Clone(newSearch);
			newSearch.RemakeList();
			return newSearch;
		}

		/// <summary>Whether search recalculation is throttled to at most once per tick.</summary>
		public bool oncePerTick = true;

		/// <summary>Indicates that filters have changed since the last remake.</summary>
		public bool changedSinceRemake;

		/// <summary>Game tick on which the search list was last refreshed.</summary>
		public int lastRemakeTick;

		/// <inheritdoc />
		public override void Changed()
		{
			base.Changed();
			changedSinceRemake = true;
			RemakeList();
		}

		/// <summary>
		/// Static comparison delegate providing a deterministic ordering of result things:
		/// 1) Primary: def shortHash
		/// 2) Secondary: stuff shortHash (0 if none)
		/// 3) Tertiary: grid position key (x + z * 1000)
		/// Uses static delegate with zero heap allocations during sort comparisons.
		/// </summary>
		public static readonly Comparison<Thing> DefaultThingComparison = (a, b) =>
		{
			int cmp = a.def.shortHash.CompareTo(b.def.shortHash);
			if (cmp != 0) return cmp;

			ushort aStuff = a.Stuff?.shortHash ?? 0;
			ushort bStuff = b.Stuff?.shortHash ?? 0;
			cmp = aStuff.CompareTo(bStuff);
			if (cmp != 0) return cmp;

			int aPos = a.Position.x + a.Position.z * 1000;
			int bPos = b.Position.x + b.Position.z * 1000;
			return aPos.CompareTo(bPos);
		};

		/// <summary>
		/// Determines whether a <see cref="Map"/> is valid and initialized for candidate gathering.
		/// Protects against null <see cref="Find.CurrentMap"/> or deinitialized maps during map transitions (e.g., Odyssey gravship travel).
		/// </summary>
		private static bool IsValidSearchMap(Map map)
		{
			if (map == null || map.listerThings == null)
				return false;

			// In active gameplay, skip maps removed from Find.Maps (e.g., abandoned/deinited after gravship takeoff)
			if (Current.Game != null && Find.Maps != null && !Find.Maps.Contains(map))
				return false;

			return true;
		}

		private void AddValidSearchMaps(List<Map> sourceMaps)
		{
			if (sourceMaps == null)
				return;

			int count = sourceMaps.Count;
			for (int i = 0; i < count; i++)
			{
				Map map = sourceMaps[i];
				if (IsValidSearchMap(map))
					result.resultMaps.Add(map);
			}
		}

		private void PopulateTargetMaps()
		{
			if (CurMap())
			{
				Map currentMap = Find.CurrentMap;
				if (IsValidSearchMap(currentMap))
					result.resultMaps.Add(currentMap);
			}
			else if (AllMaps())
			{
				AddValidSearchMaps(Find.Maps);
			}
			else
			{
				if (Current.Game != null && Find.Maps != null)
					parameters.searchMaps.RemoveAll(m => m == null || !Find.Maps.Contains(m));

				AddValidSearchMaps(parameters.searchMaps);
			}
		}

		/// <summary>
		/// Re-executes the search across configured maps, updating <see cref="result"/>.
		/// Eliminates LINQ delegate allocations in sort and sum operations to minimize GC pressure and preserve game TPS.
		/// </summary>
		public void RemakeList()
		{
			if (!active)
				return;

			if (oncePerTick && Current.Game?.tickManager != null)
			{
				int curTick = Current.Game.tickManager.TicksGame;
				if (changedSinceRemake || lastRemakeTick < curTick)
				{
					changedSinceRemake = false;
					lastRemakeTick = curTick;
				}
				else
					return;
			}

			result.resultMaps.Clear();
			result.allThings.Clear();
			result.mapThings.Clear();

			if (BoundMap != null && !IsValidSearchMap(BoundMap))
				UnbindMap();

			PopulateTargetMaps();

			try
			{
				foreach (Map map in result.resultMaps)
				{
					List<Thing> things = new(Get(map, parameters.listType));

					things.Sort(DefaultThingComparison);

					result.mapThings[map] = things;
					result.allThings.AddRange(things);
				}
			}
			catch (Exception e)
			{
				Verse.Log.Error($"Oh bother! TD Find Lib search has failed somehow ({e})");
			}

			newListedThings.Clear();

			int totalCount = 0;
			int allCount = result.allThings.Count;
			for (int i = 0; i < allCount; i++)
			{
				totalCount += result.allThings[i].stackCount;
			}
			result.allThingsCount = totalCount;
			result.godMode = DebugSettings.godMode;
		}

		private List<Thing> newListedThings = new();

		/// <summary>
		/// Gathers and filters candidate things on the specified map matching the target list type.
		/// </summary>
		/// <param name="searchMap">The map to search.</param>
		/// <param name="searchListType">The composite list type flags.</param>
		/// <returns>A list of matching things.</returns>
		/// <remarks>
		/// Conforms to Open/Closed Principle (OCP) by delegating candidate collection to <see cref="ThingSourceDispatcher.Instance"/>.
		/// </remarks>
		private List<Thing> Get(Map searchMap, SearchListType searchListType)
		{
			newListedThings.Clear();

			if (!IsValidSearchMap(searchMap))
				return newListedThings;

			ThingSourceDispatcher.Instance.GatherCandidates(searchMap, searchListType, newListedThings, DebugSettings.godMode);

			Filter(ref newListedThings, searchMap);

			return newListedThings;
		}
	}
}
