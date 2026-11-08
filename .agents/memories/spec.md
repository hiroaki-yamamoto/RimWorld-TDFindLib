---
id: spec
title: TD Find Lib Specification
description: Complete technical specification, architecture, and developer API reference for TD Find Lib (RimWorld Mod).
---

# TD Find Lib — Technical Specification & Architecture

## 1. Overview & Purpose

**TD Find Lib (TD Find Library - Continued)** is an extensible RimWorld library and UI framework developed to provide deep, customizable querying and searching of map objects (`Thing`, `Pawn`, `Building`, `Item`, `Plant`, etc.).

Originally authored by **Uuugggg** and maintained under `Memegoddess.TDFindLib`, this mod serves dual purposes:
1. **User-Facing Utility**: Provides a library of saved, customizable searches with an interactive UI, real-time results display, mass selection, and periodic auto-refreshing.
2. **Modding Framework & API**: Exposes reusable query building blocks (`QueryHolder`, `QuerySearch`, `ThingQuery`), search storage and transfer mechanisms (`SearchTransfer`, `SearchStorage`), and dialog widgets that third-party RimWorld mods can incorporate into their own features (e.g., stockpile filters, bill requirements, colony management rules).

### Supported Environments & Metadata
- **Package ID**: `Memegoddess.TDFindLib`
- **Supported RimWorld Versions**: 1.4, 1.5, 1.6, 1.7
- **Required Dependencies**: `brrainz.harmony` (Harmony)
- **Optional / Integrated Dependencies**:
  - `kathanon.FloatSubMenu` (Hierarchical submenu support in float menus)
  - `DerekBickley.LTOColonyGroupsFinal` (Colony Groups integration)
  - `Krkr.rule56` (Combat Extended / Real Fog of War compatibility)
  - Official Expansions: Royalty, Ideology, Biotech, Odyssey

---

## 2. Architecture & Design Principles

The codebase is built on **SOLID principles** and performance-oriented design to minimize GC allocations during gameplay ticks.

```mermaid
graph TD
    subgraph UI ["User Interface Layer"]
        SearchEditorWindow["SearchEditorWindow / SearchViewerWindow"]
        GroupLibraryWindow["GroupLibraryWindow"]
        ResultThingListWindow["ResultThingListWindow & ThingListDrawer"]
    end

    subgraph CoreEngine ["Core Search Engine"]
        QuerySearch["QuerySearch (Root Orchestrator)"]
        SearchParameters["SearchParameters (Map & List Types)"]
        SearchResult["SearchResult (Matches & Counts)"]
        HeldQueries["HeldQueries (Composite Filter)"]
    end

    subgraph Queries ["Query Hierarchy (ThingQuery)"]
        ThingQueryBase["ThingQuery (Abstract)"]
        ThingQueryWithOption["ThingQueryWithOption<T>"]
        ThingQueryDropDown["ThingQueryDropDown<T>"]
        ThingQueryAndOrGroup["ThingQueryAndOrGroup (AND/OR/Any X)"]
        ThingQueryCustom["ThingQueryCustom (Reflection Engine)"]
        ThingQuerySpecialized["Specific Queries (Stat, Health, Gear...)"]
    end

    subgraph DataSourcing ["Candidate Data Sourcing (Strategy Pattern)"]
        Dispatcher["ThingSourceDispatcher"]
        Providers["IThingSourceProvider implementations<br/>(Pawns, Items, Buildings, Plants, Inventory...)"]
    end

    subgraph Storage ["Search Transfer & Storage"]
        TransferRegistry["SearchTransferRegistry & SearchTransfer"]
        StorageParent["ISearchStorageParent (Mod Settings)"]
        ClipboardTransfer["ClipboardTransfer (XML Scribe)"]
        GameComp["TDFindLibGameComp (Periodic Refresh)"]
    end

    UI --> CoreEngine
    CoreEngine --> SearchParameters
    CoreEngine --> SearchResult
    CoreEngine --> HeldQueries
    HeldQueries --> ThingQueryBase
    ThingQueryBase <|-- ThingQueryWithOption
    ThingQueryWithOption <|-- ThingQueryDropDown
    ThingQueryBase <|-- ThingQueryAndOrGroup
    ThingQueryBase <|-- ThingQueryCustom
    ThingQueryDropDown <|-- ThingQuerySpecialized

    CoreEngine --> Dispatcher
    Dispatcher --> Providers
    UI --> Storage
    Storage --> TransferRegistry
    Storage --> GameComp
```

### Key Architectural Patterns
1. **Strategy Pattern (`IThingSourceProvider` & `ThingSourceDispatcher`)**:
   Candidate gathering on maps is decoupled from search execution. Adding a new source category (e.g., custom modded objects) does not require modifying `QuerySearch`.
2. **Composite Pattern (`ThingQueryAndOrGroup`, `HeldQueries`)**:
   Queries can contain sub-queries with nested boolean logic (`MatchAllQueries = true/false` or `anyMin` threshold), allowing complex expressions such as `(A OR B) AND NOT (C AND D)`.
3. **Facade Pattern (`SearchStorage`, `SearchTransfer`)**:
   High-level GUI extension methods simplify opening library dialogs, import menus, and export menus across varied storage endpoints.
4. **Interface Segregation Principle (ISP)**:
   Transfers are segregated into `ISingleSearchProvider`, `IGroupSearchProvider`, `ILibrarySearchProvider`, `ISearchReceiver`, and float-menu variants (`ISearchReceiverFloat`).
5. **Zero/Low Allocation Optimization**:
   Static comparisons (`DefaultThingComparison`), fast string search caching (`ThingDefSearchCache`), and tick-throttling (`oncePerTick`) ensure minimal GC overhead.

---

## 3. Core Engine Specification

### 3.1 Search Parameters & Scopes

#### `SearchListType` (Bitwise Flags)
Specifies which broad categories of objects to gather as candidates:
| Flag | Value | Description |
|---|---|---|
| `Selectable` | `1` | Selectable map objects. Default fallback. |
| `Everyone` | `2` | All pawns (colonists, enemies, animals, mechanoids). |
| `Items` | `4` | Haulable items on the map ground. |
| `Buildings` | `8` | Constructed buildings and structures. |
| `Plants` | `0x10` | Selectable plants, trees, and crops. |
| `Natural` | `0x20` | Natural terrain features, rocks, and rubble. |
| `Junk` | `0x40` | Haulable non-standard items (chunks, slag, corpses). |
| `All` | `0x80` | All map things including non-selectable objects. |
| `Inventory` | `0x100` | Items held inside pawn inventories or containers (`IThingHolder`). |
| `Haulables` | `0x200` | Things in `listerHaulables.ThingsPotentiallyNeedingHauling()`. |
| `Mergables` | `0x400` | Stacks in `listerMergeables.ThingsPotentiallyNeedingMerging()`. |
| `FilthInHomeArea` | `0x800` | Filth within `listerFilthInHomeArea.FilthInHomeArea`. |

> [!NOTE]
> Setting `All` or `Selectable` automatically unsets individual item/pawn/building flags to prevent duplicate scans.

#### `SearchMapType` (Map Target Scope)
- `CurMap`: Executes strictly on `Find.CurrentMap`.
- `AllMaps`: Executes across all active maps in `Find.Maps`.
- `ChosenMaps`: Executes across an explicitly selected subset of `Map` references.
- `ForceCurMap()`: Automatically forces execution to the current map if any child query contains map-dependent references (e.g., custom zones, areas).

### 3.2 Search Execution Lifecycle (`QuerySearch.RemakeList`)

```mermaid
sequenceDiagram
    participant Caller
    participant QuerySearch
    participant Dispatcher as ThingSourceDispatcher
    participant Providers as IThingSourceProvider
    participant Filter as HeldQueries.Filter
    participant Result as SearchResult

    Caller->>QuerySearch: RemakeList()
    alt !active or throttled in same tick
        QuerySearch-->>Caller: Early return
    end
    QuerySearch->>QuerySearch: Determine target maps (CurMap, AllMaps, ChosenMaps)
    loop For each Map
        QuerySearch->>Dispatcher: GatherCandidates(map, listType, outList, godMode)
        loop Applicable Providers
            Dispatcher->>Providers: GatherThings(map, listType, outList, godMode)
        end
        QuerySearch->>Filter: Filter(ref outList, map)
        Note over Filter: Evaluates AppliesTo(thing)<br/>Applies inner-thing unpacking
        QuerySearch->>QuerySearch: Sort results via DefaultThingComparison
        QuerySearch->>Result: Record mapThings[map] & append to allThings
    end
    QuerySearch->>Result: Calculate allThingsCount & record godMode
    QuerySearch-->>Caller: Completed
```

### 3.3 Sorting & Determinism
Result items are ordered using `QuerySearch.DefaultThingComparison`:
1. **Primary**: `a.def.shortHash.CompareTo(b.def.shortHash)`
2. **Secondary**: `a.Stuff.shortHash.CompareTo(b.Stuff.shortHash)` (0 if null)
3. **Tertiary**: `(a.Position.x + a.Position.z * 1000).CompareTo(b.Position.x + b.Position.z * 1000)`

---

## 4. Query Hierarchy & Filter System

### 4.1 Base Query Model (`ThingQuery`)

All queries inherit from `ThingQuery` (or derived generic base classes).

```csharp
public abstract class ThingQuery : IExposable
{
    public ThingQueryDef def;
    public IQueryHolder parent;
    public bool enabled;           // Whether this query is active
    public bool include;           // true = Include matching; false = NOT (Exclude)
    
    public abstract bool AppliesDirectlyTo(Thing thing);
    public bool AppliesTo(Thing thing); // Resolves minified/inner things automatically
    
    public (bool changed, bool delete) Listing(Listing_StandardIndent listing, bool locked);
    protected virtual bool DrawMain(Rect rect, bool locked, Rect fullRect);
    protected virtual bool DrawUnder(Listing_StandardIndent listing, bool locked);
}
```

### 4.2 Generic Base Classes
- **`ThingQueryWithOption<T>`**:
  Base class for queries holding a selected state `_sel` of type `T`. Handles Scribe serialization, cross-reference saving by name (`SaveLoadByName`), and error tracking (`DisableReason`, `DisableReasonCurMap`).
- **`ThingQueryDropDown<T>`**:
  Adds interactive dropdown float menus (`RowButtonFloatMenuDef`, `RowButtonFloatMenuEnum`).
- **`ThingQueryCategorizedDropdown<T, C>`**:
  Two-tier dropdown where items of type `T` are organized under category `C` (e.g., `ThingDef` grouped by `ThingCategoryDef`).
- **`ThingQueryFloatRange` / `ThingQueryIntRange`**:
  Numerical range filtering using `FloatRangeUB` / `IntRangeUB` (unbounded ranges supporting open-ended `<` or `>` bounds).
- **`ThingQueryMask<T>`**:
  Bitwise or flag mask filtering.

### 4.3 Composite & Relational Queries
- **`ThingQueryAndOrGroup`**:
  Contains nested child queries. Provides three matching modes via `ButtonToggleAny`:
  - `MatchAllQueries = true`: All child queries must match (**AND**).
  - `MatchAllQueries = false, anyMin = 0`: At least one child query must match (**OR**).
  - `anyMin >= 1`: At least $X$ child queries must match (**Any $X$ of**).
- **`ThingQueryInventory`**:
  Recursively checks either things held inside this container (`holdingThis = false`) or parent holders containing this item (`holdingThis = true`).
- **`ThingQueryEquipment`**:
  Filters items worn, equipped, held in inventory, or carried by a pawn (`EquipmentFilterType`: `Any`, `Primary`, `Equipment`, `Apparel`, `Inventory`, `Carried`, `Unused`).
- **`ThingQueryNearby`**:
  Filters things located within $N$ tiles on the map grid. Uses `map.thingGrid.ThingsListAtFast` and bounds clipping for high performance.
- **`ThingQueryCustom`**:
  Reflection-based advanced query engine. Allows dynamic navigation of C# members (`FieldDataMember`, `FieldDataProperty`, `FieldDataMethod`, `CompPower`, `CompRefuelable`) with comparison operators.

---

## 5. Query Defs & Categories Catalog

Queries are registered via `ThingQueryDef` and `ThingQueryCategoryDef` in XML.

### 5.1 General & Physical Queries
| DefName | Label | Query Class | Description |
|---|---|---|---|
| `Query_Name` | Search by name | `ThingQueryName` | Matches label substring (case-insensitive). |
| `Query_Def` | Specific thing | `ThingQueryThingDef` | Matches exact `ThingDef`. |
| `Query_Category` | General category | `ThingQueryCategory` | Filter by `ThingCategoryDef`. |
| `Query_Stat` | Stat value | `ThingQueryStat` | Checks numerical `StatDef` range. |
| `Query_HP` | Health % | `ThingQueryHP` | Hit points percentage range. |
| `Query_Stuff` | Made from | `ThingQueryStuff` | Material/stuff def. |
| `Query_Quality` | Quality | `ThingQueryQuality` | Item quality category. |
| `Query_Forbidden` | Forbidden | `ThingQueryForbidden` | Player forbidden/allowed state. |
| `Query_Reserved` | Reservation | `ThingQueryReserved` | Whether reserved by colonists/jobs. |
| `Query_Art` | Is art | `ThingQueryArt` | Checks artwork comp and author. |
| `Query_Accessible` | Accessible parts | `ThingQueryAccessible` | Salvageable materials from deconstruction/butchering. |
| `Query_Onscreen` | Currently on screen | `ThingQueryOnscreen` | Visible within current camera view. |

### 5.2 Pawn Details & Properties
| DefName | Category | Query Class | Description |
|---|---|---|---|
| `Query_PawnProperty` | Personal details | `ThingQueryBasicProperty` | Colonist, Prisoner, Slave, Colony Mech, Downed, Dead, Psylink. |
| `Query_Skill` | Statistics | `ThingQuerySkill` | Skill level range and passion (`None`, `Minor`, `Major`, `Any`). |
| `Query_Trait` | Statistics | `ThingQueryTrait` | Pawn trait and degree. |
| `Query_Health` | Status | `ThingQueryHealth` | Hediffs, injuries, diseases, implants. |
| `Query_PawnDying` | Status | `ThingQueryDying` | Ticks until death from blood loss. |
| `Query_Thought` | Status | `ThingQueryThought` | Current thoughts and mood impact. |
| `Query_Need` | Status | `ThingQueryNeed` | Need levels (Food, Rest, Recreation). |
| `Query_Job` | Status | `ThingQueryJob` | Active job / driver def. |
| `Query_MentalState`| Status | `ThingQueryMentalState`| Current mental break state. |
| `Query_Guest` | Guests | `ThingQueryGuestStatus` | Guest, slave, prisoner status. |
| `Query_Faction` | General | `ThingQueryFaction` | Assigned faction or player relation. |
| `Query_Work` | Assign | `ThingQueryWork` | Enabled work types in work tab. |
| `Query_AssignOutfit`| Assign | `ThingQueryOutfit` | Assigned apparel policy. |
| `Query_AssignFood` | Assign | `ThingQueryFoodRestriction`| Assigned food restriction. |
| `Query_AssignDrug` | Assign | `ThingQueryDrugPolicy` | Assigned drug policy. |
| `Query_Drafted` | Details | `ThingQueryDrafted` | Colonist drafting status. |
| `Query_Relation` | Statistics | `ThingQueryRelation` | Pawn relations (Spouse, Parent, Child, Sibling). |
| `Query_Age` | Statistics | `ThingQueryAge` | Biological or chronological age range. |

### 5.3 Animals & Plants
- **Animals (`Category_AnimalProp`)**: `ThingQueryRaceProps` (predator, prey, pack, wildness, petness, trainability, revenge chances), meat def, leather def, milk/egg/wool production per year, product progress, training degree.
- **Plants & Food (`Category_Plants`)**: `ThingQueryPlantCrop` (is domestic crop), harvest product, harvestable status, growth %, growth rate, freshness %, days until rot, blighted status, dies from cold (`DiesLeafless`).

### 5.4 Expansion Support (DLCs)
- **Royalty**:
  - `ThingQueryRoyalTitle`: Title in faction (or any title).
  - `ThingQueryRoyalTitleRange`: Seniority range filtering.
  - `ThingQueryPermit`: Active royal permits.
  - `ThingQueryPsyfocus`: Current psyfocus percentage.
- **Ideology**:
  - `ThingQueryThingStyle` & `ThingQueryStyleCategory`: Memes, style categories, and structure styling.
  - `ThingQueryPrecept`: Beliefs and precepts.
  - `ThingQueryGauranlen`: Gauranlen tree connection and dryad roles.
- **Biotech**:
  - `ThingQueryMechanitorBandwidth`: Mechanitor bandwidth (total, used, free).
  - `ThingQueryMechOverseer`: Controlled mechs / overseer relation.
  - `ThingQueryMechWeightClass`: Mechanoid size class.
  - `ThingQueryXenotype` & `ThingQueryGene`: Xenotype and specific genes.
- **Odyssey** (v1.6 / v1.7):
  - `ThingQueryIsUnique`: Unique weapons with `CompUniqueWeapon`.
  - `ThingQueryPercentFuel`, `ThingQueryPercentCapacity`, `ThingQueryIsOnCooldown`: Pilot console engine metrics (`CompPilotConsole`).

---

## 6. Transfer, Storage & Serialization

### 6.1 Scribe XML String Serialization (`ScribeXmlFromString`)
TD Find Lib introduces XML string serialization wrapping RimWorld's internal `Scribe` system. Any object implementing `IExposable` can be converted to and from an XML string directly:
- `ScribeXmlFromString.SaveAsString(IExposable obj)` $\rightarrow$ `<TypeName><saveable>...</saveable></TypeName>`
- `ScribeXmlFromString.SaveListAsString<T>(List<T> list)` $\rightarrow$ `<List_TypeName><saveable>...</saveable></List_TypeName>`
- `ScribeXmlFromString.LoadFromString<T>(string xmlText)`
- `ScribeXmlFromString.LoadListFromString<T>(string xmlText)`

### 6.2 Search Transfer Registry (`SearchTransferRegistry`)
Maintains registered providers and receivers:
```csharp
public interface ISearchTransferRegistry
{
    List<ISearchReceiver> Receivers { get; }
    List<ISearchGroupReceiver> GroupReceivers { get; }
    List<ISearchLibraryReceiver> LibraryReceivers { get; }
    List<ISearchProvider> Providers { get; }

    void Register(object obj);
    void Deregister(object obj);
}
```

#### Transfer Sources & Tag Matching (`SearchTransferSourceMatcher`)
Transfer endpoints expose a `Source` tag string:
- `null`: Matches universally across all sources (e.g. system clipboard).
- `"=" + tag`: Matches when importing from a different source (inequality match).
- `"TagA, TagB"`: Comma-separated tags match if there is any intersection.

#### Default Endpoints
1. **`ClipboardTransfer`**: Serializes searches directly to/from `GUIUtility.systemCopyBuffer`.
2. **`Settings` / `ModSettings`**: Serializes searches to `searchGroups` in the mod configuration file.
3. **`DefaultSearches`**: Read-only provider loading sample templates from `About/DefaultSearches.xml`.

---

## 7. Periodic Refresh System (`TDFindLibGameComp`)

Continuous searches update automatically via `TDFindLibGameComp`, a RimWorld `GameComponent`:
- Maintains a `RefreshGroup` of active `RefreshQuerySearch` entries.
- In `GameComponentTick()`:
  ```csharp
  if (Find.TickManager.TicksGame % refreshSearch.period == 0)
  {
      refreshSearch.search.RemakeList();
  }
  ```
- Entries marked with `permanent = true` are persisted into the game save file via Scribe.

---

## 8. User Interface Components

### 8.1 Windows & Drawers
1. **`SearchEditorWindow`**:
   The primary interactive editor window for creating, modifying, reordering, and deleting queries.
2. **`SearchEditorRevertableWindow`**:
   Editor window that stores an inactive clone of the original query on opening. If the user cancels or presses Esc with unsaved changes, a confirmation dialog appears to revert or keep changes.
3. **`GroupLibraryWindow`**:
   Organizes searches into collapsible groups. Supports drag-and-drop reordering between groups, copying searches (Ctrl+drag), and batch import/export.
4. **`ResultThingListWindow` & `ThingListDrawer`**:
   Floating viewport docked to the screen corner displaying matching entities with live count, click-to-center camera, right-click jump, and mass selection up to `Selector.MaxNumSelected`.

### 8.2 Custom Widgets
- **`Listing_StandardIndent`**: Extended listing providing nested indentation (`NestedIndent` / `NestedOutdent`) for hierarchical queries.
- **`TDWidgets`**: Specialized controls for unbound float ranges, int ranges, and toggle buttons.
- **`ThingDefSearchCache`**: Pre-processes lower-case searchable strings across all `ThingDef` entries to eliminate string allocations during user text typing.

---

## 9. Bug Fixes & Vanilla Patches

TD Find Lib incorporates several patches addressing vanilla RimWorld UI and widget shortcomings:
1. **`FixReorderableHoveredGroup`**:
   Addresses a vanilla issue where the full-screen colonist bar rect intercepts drop events in multi-group reorderable widgets.
2. **`ReorderableInDraggableWindow`**:
   Ensures list dragging and window dragging events do not conflict when reordering items inside a draggable window.
3. **`WidgetRowFixedButtonWidthHeight`**:
   Corrects button dimension handling in `WidgetRow`.
4. **`WidgetRowNoFirstLabelGap`**:
   Removes spurious leading spacing in widget rows.
5. **`WindowCancelDoubleClose`**:
   Prevents double-close execution when pressing Esc/Cancel in dialog sequences.

---

## 10. Developer API & Code Examples

The following examples demonstrate how to construct queries, register custom providers, and execute searches programmatically.

### Example 1: Creating and Executing a Custom Search Programmatically

```csharp
using TD_Find_Lib;
using Verse;
using RimWorld;

/// <summary>
/// Demonstrates programmatic query assembly and execution.
/// </summary>
public static class SearchApiExample
{
    public static QuerySearch CreateColonistWeaponSearch()
    {
        // 1. Initialize search targeting the current active map
        QuerySearch search = new QuerySearch(Find.CurrentMap)
        {
            name = "Colonists Carrying Weapons"
        };

        // 2. Target pawns exclusively
        search.SetListType(SearchListType.Everyone, remake: false);

        // 3. Query 1: Must be a player colonist
        var colonistQuery = ThingQueryMaker.MakeQuery<ThingQueryBasicProperty>();
        colonistQuery.sel = QueryPawnProperty.IsColonist;
        search.Children.Add(colonistQuery);

        // 4. Query 2: Must have a primary weapon equipped
        var gearGroup = ThingQueryMaker.MakeQuery<ThingQueryEquipment>();
        // GearFor will check equipped weapons
        var weaponQuery = ThingQueryMaker.MakeQuery<ThingQueryCategory>();
        weaponQuery.sel = ThingCategoryDefOf.Weapons;
        gearGroup.Children.Add(weaponQuery);
        
        search.Children.Add(gearGroup);

        // 5. Execute search
        search.RemakeList();

        Log.Message($"Found {search.result.allThings.Count} matching colonists.");
        return search;
    }
}
```

### Example 2: Implementing a Custom Candidate Source Provider (Strategy Pattern)

```csharp
using System.Collections.Generic;
using TD_Find_Lib;
using Verse;

/// <summary>
/// Custom provider gathering specific quest-related target objects.
/// </summary>
public class QuestTargetSourceProvider : IThingSourceProvider
{
    public SearchListType TargetType => SearchListType.Selectable;

    public bool IsApplicable(SearchListType listType) =>
        (listType & SearchListType.Selectable) != 0;

    public void GatherThings(Map map, SearchListType listType, List<Thing> outList, bool isGodMode)
    {
        // O(K) direct retrieval without allocating new collections
        List<Thing> allThings = map.listerThings.AllThings;
        int count = allThings.Count;
        for (int i = 0; i < count; i++)
        {
            Thing t = allThings[i];
            if (t.questTags != null && t.questTags.Count > 0)
            {
                if (isGodMode || !t.Position.Fogged(map))
                {
                    outList.Add(t);
                }
            }
        }
    }
}

// Registration during startup:
// ThingSourceDispatcher.Instance.RegisterProvider(new QuestTargetSourceProvider());
```

### Example 3: Registering a Search Receiver Endpoint

```csharp
using TD_Find_Lib;
using Verse;

/// <summary>
/// Allows exporting searches to a custom external mod configuration.
/// </summary>
public class MyModSearchReceiver : ISearchReceiver
{
    public string Source => "MyModStorage";
    public string ReceiveName => "Save to My Mod Settings";
    public QuerySearch.CloneArgs CloneArgs => default;

    public bool CanReceive() => Current.Game != null;

    public void Receive(QuerySearch search)
    {
        QuerySearch copy = search.CloneInactive();
        // Persist to custom mod storage...
        Messages.Message($"Saved search '{copy.name}' to My Mod!", MessageTypeDefOf.PositiveEvent, false);
    }
}

// Registration:
// SearchTransfer.Register(new MyModSearchReceiver());
```

---

## 11. Known Caveats & Considerations

1. **Fogged Things**:
   By default, fogged things are excluded from search results to preserve gameplay balance. Enabling `godMode` (`DebugSettings.godMode`) reveals all fogged items and renders a GodMode indicator badge.
2. **Minified Items**:
   `ThingQuery.AppliesTo` transparently inspects inner contents via `GetInnerThing()`. For example, searching for a Minigun will successfully match both uninstalled Miniguns and Miniguns packed inside minified furniture containers.
3. **Map Locality & References**:
   Queries referring to map-specific structures (such as `ThingQueryArea` or `ThingQueryZone`) require a valid `Map` context. Cloned searches transferred to a new map must invoke `RebindMap()` to resolve local name references correctly. If a reference cannot be resolved on the destination map, `selectionErrorCurMap` is flagged and displayed with a red outline in the UI.
