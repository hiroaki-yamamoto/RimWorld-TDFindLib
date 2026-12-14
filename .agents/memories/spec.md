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

The codebase is split into two runtime assemblies — a RimWorld-independent core library (**`TD_Find_Lib.Core`**, under `Core/`) and the RimWorld/Unity mod adapter (**`TD_Find_Lib`**, under `Source/`) — built on **SOLID principles**, **multi-threaded safety**, **reflection avoidance**, and low-allocation performance during gameplay ticks. Binary compatibility for external mods referencing types moved to `Core` is maintained via `[assembly: TypeForwardedTo(...)]` in `Source/Properties/TypeForwarding.cs`.

```mermaid
graph TD
    subgraph UI ["User Interface Layer (Source)"]
        SearchEditorWindow["SearchEditorWindow / SearchViewerWindow"]
        GroupLibraryWindow["GroupLibraryWindow"]
        ResultThingListWindow["ResultThingListWindow & ThingListDrawer"]
        DialogChooseThingDef["Dialog_ChooseThingDef"]
    end

    subgraph ModAdapter ["RimWorld Adapter Layer (Source)"]
        QuerySearch["QuerySearch (Root Orchestrator)"]
        SearchParameters["SearchParameters & SearchResult"]
        HeldQueries["HeldQueries (Composite Filter)"]
        ThingQueryHierarchy["ThingQuery Hierarchy & Built-in Factories"]
        Dispatcher["ThingSourceDispatcher & IThingSourceProvider"]
        TransferFacade["SearchTransfer, SearchStorage & MenuBuilder"]
        GameComp["TDFindLibGameComp (Periodic Refresh)"]
    end

    subgraph PureCore ["Pure Domain Core (TD_Find_Lib.Core)"]
        QueryCore["QueryGroupEvaluator & QueryFilterEvaluator"]
        ScopeCore["SearchScopeRules & SearchExecutionUtility"]
        SourceCore["SourceDispatcherCore, ThingSourcePolicies & GatherFilterCore"]
        FilterCore["EnumMaskFilterCore, SetMaskFilterCore & UnboundedRange"]
        CandidateCore["SearchCandidateCacheCore & SearchCandidateFilterCore"]
        TransferCore["TransferRegistryCore, TransferMenuPlanner & SourceMatcher"]
        UtilCore["FoodIngredientAnalyzer, RectLayoutMath, XmlStringValidator, EnumEx, LinqEx"]
    end

    UI --> ModAdapter
    DialogChooseThingDef --> CandidateCore
    ModAdapter --> PureCore
    QuerySearch --> SearchParameters
    QuerySearch --> HeldQueries
    QuerySearch --> Dispatcher
    QuerySearch --> ScopeCore
    HeldQueries --> QueryCore
    HeldQueries --> ThingQueryHierarchy
    Dispatcher --> SourceCore
    TransferFacade --> TransferCore
    TransferFacade --> GameComp
```

### Key Architectural Patterns
1. **Clean Core / Adapter Separation (`TD_Find_Lib.Core` & `TypeForwarding`)**:
   Pure algorithmic and domain logic resides in `Core/TD_Find_Lib.Core.csproj` with zero Unity/RimWorld dependencies, enabling fast cross-platform CI testing (`Tests.Core/`). `Source/Properties/TypeForwarding.cs` preserves binary compatibility for third-party mods compiled against older `TD_Find_Lib.dll` builds.
2. **Strategy Pattern (`IThingSourceProvider`, `ISourceProviderCore` & `SourceDispatcherCore`)**:
   Candidate gathering on maps is decoupled from search execution. `SourceDispatcherCore` maintains a volatile copy-on-write snapshot array for lock-free, zero-allocation hot-path dispatch.
3. **Composite Pattern (`ThingQueryAndOrGroup`, `HeldQueries`, `QueryGroupEvaluator`)**:
   Queries can contain sub-queries with nested boolean logic (`MatchAllQueries = true/false` or `anyMin` threshold), allowing complex expressions such as `(A OR B) AND NOT (C AND D)`.
4. **Facade Pattern (`SearchStorage`, `SearchTransfer`)**:
   High-level GUI extension methods simplify opening library dialogs, import menus, and export menus across varied storage endpoints.
5. **Interface Segregation Principle (ISP)**:
   Transfers are segregated into `ISingleSearchProvider`, `IGroupSearchProvider`, `ILibrarySearchProvider`, `ISearchProvider`, `ISearchReceiver`, `ISearchGroupReceiver`, `ISearchLibraryReceiver`, and float-menu variants (`ISearchReceiverFloat`, `ISearchGroupReceiverFloat`).
6. **Reflection Avoidance**:
   Built-in query instantiation (`ThingQueryMaker.s_builtInFactories`), preselect defaults (`ThingQuery.TryApplyDefaultValue`), custom inline drawer detection (`ThingQueryDropDown<T>.HasCustom`), mask cloning (`MaskFilter<T, TGroup>.Clone`), and `FieldData` cloning (`FieldData.CreateCloneInstance`) all execute without runtime reflection. Reflection is retained only where inherently required (third-party modded query fallbacks, `ThingQueryCustom` C# member inspection, Harmony transpilers, and cached optional `FloatSubMenu` interop).
7. **Thread-Safe Low-Allocation Execution**:
   Uses copy-on-write `volatile` arrays, immutable bitmask snapshots (`EnumMaskFilterCore<T>`), lock-free-read `ConcurrentDictionary` caches, `[ThreadStatic]` re-entrant list pools (`try`/`finally` cleanup), `ReadOnlySpan<char>` parsing, `Lazy<T>` singletons, `Interlocked.Increment` IDs, and context-passing delegates (`GatherFilterCore`) to minimize GC overhead while remaining safe under concurrent execution.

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
> Setting `All` or `Selectable` automatically unsets individual item/pawn/building flags to prevent duplicate scans via `SearchScopeRules.FixListType`.

#### `SearchMapType` (Map Target Scope)
- `CurMap`: Executes strictly on `Find.CurrentMap`.
- `AllMaps`: Executes across all active maps in `Find.Maps`.
- `ChosenMaps`: Executes across an explicitly selected subset of `Map` references.
- `ForceCurMap()`: Automatically forces execution to the current map if any child query contains map-dependent references (e.g., custom zones, areas).

### 3.2 Search Execution Lifecycle (`QuerySearch.RemakeList`)
`QuerySearch.RemakeList` is synchronized via an instance lock (`_remakeLock`), delegates tick-throttling to `SearchExecutionUtility.ShouldExecuteThisTick`, gathers candidates directly into per-map result lists via lock-free copy-on-write `ThingSourceDispatcher` / `GatherFilterCore`, filters via thread-safe re-entrant `QueryGroupEvaluator.Filter`, and sorts via `SearchExecutionUtility.CompareThingSortKeys`.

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
Result items are ordered using `QuerySearch.DefaultThingComparison` (delegating to `SearchExecutionUtility.CompareThingSortKeys`):
1. **Primary**: `a.def.shortHash.CompareTo(b.def.shortHash)`
2. **Secondary**: `a.Stuff.shortHash.CompareTo(b.Stuff.shortHash)` (0 if null)
3. **Tertiary**: `(a.Position.x + a.Position.z * 1000).CompareTo(b.Position.x + b.Position.z * 1000)`

---

## 4. Query Hierarchy & Filter System

### 4.1 Base Query Model (`ThingQuery`)

All queries inherit from `ThingQuery` (or derived generic base classes) and implement `IQueryFilterNode<Thing>`. Unique widget IDs are generated thread-safely via `Interlocked.Increment`.

```csharp
public abstract class ThingQuery : IExposable, IQueryFilterNode<Thing>
{
    public ThingQueryDef def;
    public IQueryHolder parent;
    public virtual bool Enabled { get; } // enabled && DisableReasonCurMap == null
    public bool include { get; set; }    // true = Include matching; false = NOT (Exclude)
    
    public abstract bool AppliesDirectlyTo(Thing thing);
    public bool AppliesTo(Thing thing); // Delegates to QueryFilterEvaluator (inner-thing unpacking + negation)
    public virtual bool TryApplyDefaultValue(string key, string value); // Reflection-free preselect hook
    
    public (bool changed, bool delete) Listing(Listing_StandardIndent listing, bool locked);
    protected virtual bool DrawMain(Rect rect, bool locked, Rect fullRect);
    protected virtual bool DrawUnder(Listing_StandardIndent listing, bool locked);
}
```

### 4.2 Generic Base Classes
- **`ThingQueryWithOption<T>`**:
  Base class for queries holding a selected state `_sel` of type `T`. Handles Scribe serialization, cross-reference saving by name (`SaveLoadByName`), safe `null` map short-circuiting in `DoResolveRef`, and error tracking (`DisableReason`, `DisableReasonCurMap`).
- **`ThingQueryDropDown<T>`**:
  Adds interactive dropdown float menus (`RowButtonFloatMenuDef`, `RowButtonFloatMenuEnum`) and custom inline rendering via `protected virtual bool HasCustom => false` + `DrawCustom(Rect)` (reflection-free).
- **`ThingQueryCategorizedDropdown<T, C>`**:
  Two-tier dropdown where items of type `T` are organized under category `C` (e.g., `ThingDef` grouped by `ThingCategoryDef`).
- **`ThingQueryFloatRange` / `ThingQueryIntRange`**:
  Numerical range filtering using `FloatRangeUB` / `IntRangeUB` (backed by `UnboundedFloatRange` / `UnboundedIntRange` in `Core`).
- **`ThingQueryMask<T>`**:
  Dual-mask filtering backed by `MaskFilterDef<T>` / `SetMaskFilterCore<T>` (and `MaskFilterEnum<T>` / `EnumMaskFilterCore<T>` for flag enums) with reflection-free `Clone()`.

### 4.3 Composite & Relational Queries
- **`ThingQueryAndOrGroup`**:
  Contains nested child queries evaluated via `QueryGroupEvaluator`. Provides three matching modes via `ButtonToggleAny`:
  - `MatchAllQueries = true`: All child queries must match (**AND**).
  - `MatchAllQueries = false, anyMin = 0`: At least one child query must match (**OR**).
  - `anyMin >= 1`: At least $X$ child queries must match (**Any $X$ of**).
- **`ThingQueryInventory`**:
  Recursively checks either things held inside this container (`holdingThis = false`) or parent holders containing this item (`holdingThis = true`), using a thread-local re-entrant list pool for safe nested and concurrent evaluation.
- **`ThingQueryEquipment`**:
  Filters items worn, equipped, held in inventory, or carried by a pawn (`EquipmentFilterType`: `Any`, `Primary`, `Equipment`, `Apparel`, `Inventory`, `Carried`, `Unused`).
- **`ThingQueryNearby`**:
  Filters things located within $N$ tiles on the map grid. Uses `map.thingGrid.ThingsListAtFast` and bounds clipping for high performance.
- **`ThingQueryCustom`**:
  Reflection-based advanced query engine. Allows dynamic navigation of C# members (`FieldDataMember`, `FieldDataProperty`, `FieldDataMethod`, `CompPower`, `CompRefuelable`) with comparison operators. Uses reflection-free `CreateCloneInstance()` overrides and thread-safe `ConcurrentDictionary` caches for accessors, member discovery, and mod-name resolution.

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
| `Query_Onscreen` | Currently on screen | `ThingQueryOnScreen` | Visible within current camera view (`CurMapOnly`). |
| `Query_FoodIngredient` | Food ingredient | `ThingQueryFoodIngredient` | Filters meals/baby food by `CompIngredients` ingredient or category via `FoodIngredientAnalyzer`. |
| `Query_Mod` | From mod | `ThingQueryModded` | Filters things originating from a specific `ModContentPack`. |
| `Query_Group` | Query group | `ThingQueryAndOrGroup` | Nested composite AND / OR / Any X of filter group. |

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
  - `ThingQueryRoyalTitleRequirementUnmet`: Unmet throne, bedroom, food, or apparel requirements.
  - `ThingQueryHonor`: Royal favor range by faction.
  - `ThingQueryPermit` & `ThingQueryPermitPoints`: Active royal permits and permit points.
  - `ThingQueryPsyfocus` & `ThingQueryEntropyValue`: Current psyfocus percentage and neural heat.
- **Ideology**:
  - `ThingQueryThingStyle` & `ThingQueryStyleCategory`: Style categories and item styling.
  - `ThingQueryIdeoligion`, `ThingQueryMeme`, `ThingQueryPrecept`, `ThingQueryRole`: Ideoligions, memes, precepts (with $O(N)$ single-precept issue grouping), and specialist roles.
  - `ThingQueryWeaponClass`, `ThingQueryWeaponDisposition`, `ThingQueryVeneratedAnimal`, `ThingQueryIdeoXenotype`: Ideoligion-linked weapon/animal/xenotype filters.
  - `ThingQueryGauranlen`: Gauranlen tree connection and dryad roles.
- **Biotech**:
  - `ThingQueryMechanitorBandwidth`, `ThingQueryMechBandwidthCost`, `ThingQueryMechOverseer`, `ThingQueryMechWeightClass`, `ThingQueryMechWorkMode`, `ThingQueryMechFeral`: Mechanitor and mechanoid controls.
  - `ThingQueryXenotype` & `ThingQueryGene` (with thread-safe `ThingQueryGeneCategory` evaluation): Xenotype and specific endogene/xenogene matching.
- **Odyssey** (v1.6 / v1.7):
  - `ThingQueryIsUnique`: Unique weapons with `CompUniqueWeapon`.
  - `ThingQueryPercentFuel`, `ThingQueryPercentCapacity`, `ThingQueryIsOnCooldown`: Pilot console engine metrics (`CompPilotConsole`).

---

## 6. Transfer, Storage & Serialization

### 6.1 Scribe XML String Serialization (`ScribeXmlFromString`, `XmlStringValidator`)
TD Find Lib introduces thread-safe (`s_scribeLock`-guarded) XML string serialization wrapping RimWorld's internal `Scribe` system, with zero-allocation header validation delegated to `XmlStringValidator` (`Core`):
- `ScribeXmlFromString.SaveAsString(IExposable obj)` $\rightarrow$ `<TypeName><saveable>...</saveable></TypeName>`
- `ScribeXmlFromString.SaveListAsString<T>(List<T> list)` $\rightarrow$ `<List_TypeName><saveable>...</saveable></List_TypeName>`
- `ScribeXmlFromString.IsValid<T>(string xmlText)` / `IsValidList<T>(string xmlText)`
- `ScribeXmlFromString.LoadFromString<T>(string xmlText)`
- `ScribeXmlFromString.LoadListFromString<T>(string xmlText)`

### 6.2 Search Transfer Registry (`TransferRegistryCore`, `SearchTransferRegistry`)
Maintains registered providers and receivers with lock-free copy-on-write snapshot methods (`GetReceiversSnapshot`, `GetGroupReceiversSnapshot`, `GetLibraryReceiversSnapshot`, `GetProvidersSnapshot`) for safe concurrent enumeration alongside backward-compatible list properties:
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
- `null` or empty: Never matches (e.g. system clipboard is available across all sources).
- `"=" + tag`: Matches when importing from a different source (inequality match via `ReadOnlySpan<char>`).
- `"TagA, TagB"`: Comma-separated tags match if there is any trimmed token intersection (allocation-free span slicing for small lists; $O(N + M)$ `HashSet<string>` for large lists).

#### Default Endpoints
1. **`ClipboardTransfer`**: Serializes searches directly to/from `GUIUtility.systemCopyBuffer`.
2. **`Settings` / `ModSettings`**: Serializes searches to `searchGroups` in the mod configuration file.
3. **`DefaultSearches`**: Read-only provider lazily loading (`Lazy<List<SearchGroup>>`) sample templates from `About/DefaultSearches.xml`.

---

## 7. Periodic Refresh System (`TDFindLibGameComp`)

Continuous searches update automatically via `TDFindLibGameComp`, a RimWorld `GameComponent`:
- Maintains a `RefreshGroup` of active `RefreshQuerySearch` entries synchronized via `_refreshersLock`.
- In `GameComponentTick()`, takes a snapshot under lock and guards against non-positive periods:
  ```csharp
  if (refreshSearch != null && refreshSearch.period > 0 && ticksGame % refreshSearch.period == 0)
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
5. **`Dialog_ChooseThingDef`**:
   Virtual-scrolled searchable selector dialog for `ThingDef` and category `(Any)` options, with incremental prefix-narrowing pooling and keyboard Enter confirmation.

### 8.2 Custom Widgets & Utilities
- **`Listing_StandardIndent`**: Extended listing providing nested indentation (`NestedIndent` / `NestedOutdent`) for hierarchical queries.
- **`TDWidgets`**: Specialized controls for unbound float ranges, int ranges, and toggle buttons.
- **`ThingDefSearchCache` / `SearchCandidateCacheCore` & `SearchCandidateFilterCore`**: Thread-safe `ConcurrentDictionary` candidate cache and single-pass $O(N)$ 3-bucket priority filter using thread-local pooled buckets.
- **`FloatSubMenu`**: Thread-safe cached reflection bridge (`Lazy<Type>`, `Lazy<ConstructorInfo>`, `ConcurrentDictionary`) to the optional Float Sub-Menu compatibility mod.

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
