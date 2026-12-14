---
id: req
title: TD Find Lib Requirements Specification
description: Functional, non-functional, interface, compatibility, and verification requirements for TD Find Lib - Continued, derived from the current implementation.
---

# TD Find Lib - Continued — Requirements Specification

## 1. Purpose, Scope & Stakeholders

### 1.1 Product Overview
**TD Find Lib - Continued** (`Memegoddess.TDFindLib`) is an integrated RimWorld mod that unifies the original **TD Find Lib** search framework and the required **TDS Bugfixes** UI patches into a single standalone library and user utility.

The system serves two primary goals:
1. **In-Game Search Utility**: Enables players to build deep, composable filter queries over map entities (`Thing`, `Pawn`, `Building`, `Plant`, `Item`, etc.), organize searches into reusable libraries, import/export searches, and inspect or mass-select results.
2. **Modding Framework & API**: Exposes extensible query primitives (`QueryHolder`, `QuerySearch`, `ThingQuery`), pluggable candidate sourcing (`IThingSourceProvider`, `ThingSourceDispatcher`), serialization (`ScribeXmlFromString`), transfer endpoints (`SearchTransfer`, `SearchStorage`), and reusable UI windows/widgets for third-party RimWorld mods.

### 1.2 Stakeholders
- **RimWorld Players (End Users)**: Create, edit, organize, share, and execute map searches and interact with search results.
- **Third-Party Mod Authors**: Consume query holders, search windows, transfer APIs, and custom `ThingQueryDef` / `IThingSourceProvider` extensions.
- **Maintainers**: Maintain multi-version RimWorld compatibility, performance characteristics, and automated tests.

---

## 2. Target Environment & Dependencies

### 2.1 Supported RimWorld Versions & Build Toolchain
- **Supported Game Versions** (`About/About.xml`, `1.4`–`1.7` folders): `1.4`, `1.5`, `1.6`, `1.7`.
- **Current Build Configuration** (`Source/TD_Find_Lib.csproj`):
  - Target Framework: `net10.0` (`LangVersion: latest`, `Version: 1.7`)
  - RimWorld Reference: `Krafs.Rimworld.Ref` (`1.7.5028`)
  - Assembly Publicizing: `Krafs.Publicizer` (`2.3.2`) for `Assembly-CSharp`
  - Patching Library: `Lib.Harmony` (`2.4.3`, `ExcludeAssets="runtime"`)

### 2.2 External Dependencies & Load Order
- **Required Dependency** (`About/About.xml`):
  - `brrainz.harmony` (Harmony) — required at runtime for UI/UX bugfix Harmony patches (`Mod` constructor calls `harmony.PatchAll()`).
- **Removed Standalone Dependency**:
  - The legacy **TDS Bugfixes** mod is no longer required; its patches are built directly into `Source/BugFixes/`.
- **Optional / Load-Order Relations** (`About/About.xml` `<loadAfter>` & `Settings`):
  - `DerekBickley.LTOColonyGroupsFinal`, `Krkr.rule56`, `erdelf.HumanoidAlienRaces`, `kathanon.FloatSubMenu` (and `kathanon.FloatSubMenu_steam`).
  - **FloatSubMenu Integration** (`Settings.cs`, `Source/UI/FloatSubMenu.cs`): At startup, `Settings` checks `ModsConfig.IsActive("kathanon.FloatSubMenu") || ModsConfig.IsActive("kathanon.FloatSubMenu_steam")` and verifies that an assembly prefixed with `TDFindLib_FloatSubMenu` is loaded. If the compatibility assembly is absent, an error is logged and `Settings.FloatSubMenuInstalled` is forced to `false`.

---

## 3. Functional Requirements

### FR-1: Candidate Sourcing & Visibility Filtering
- **FR-1.1 Search List Scopes (`SearchListType`)**:
  The search engine shall support bitwise-combinable candidate list flags:
  - Normal scopes: `Selectable` (`1`), `Everyone` (`2`), `Items` (`4`), `Buildings` (`8`), `Plants` (`0x10`), `Natural` (`0x20`), `Junk` (`0x40`), `All` (`0x80`), `Inventory` (`0x100`).
  - DevMode-only scopes: `Haulables` (`0x200`), `Mergables` (`0x400`), `FilthInHomeArea` (`0x800`).
- **FR-1.2 Flag Conflict Normalization (`QuerySearch.FixListType`)**:
  - Selecting `All` or `Selectable` shall clear individual category flags (`Everyone`, `Items`, `Buildings`, `Plants`, `Natural`, `Junk`).
  - Selecting `All` shall clear `Selectable`.
  - If `listType` becomes `0`, it shall default back to `Selectable`.
- **FR-1.3 Extensible Source Dispatch (`ThingSourceDispatcher`, `IThingSourceProvider`)**:
  Candidate collection shall be delegated to registered `IThingSourceProvider` instances, supporting runtime `RegisterProvider` / `UnregisterProvider`. Default providers shall cover:
  - `AllThingsSourceProvider` (`All` / `Selectable`)
  - `PawnSourceProvider` (`Everyone`)
  - `BuildingSourceProvider` (`Buildings`, excluding `Filth_RubbleRock` leaving buildings)
  - `PlantSourceProvider` (`Plants`, selectable plants only)
  - `ItemJunkSourceProvider` (`Items` via `HaulableAlways`, `Junk` via `HaulableEver` where `!alwaysHaulable`, or combined via `HaulableEver`)
  - `NaturalSourceProvider` (`Natural`, `filthLeaving == ThingDefOf.Filth_RubbleRock`)
  - `InventorySourceProvider` (`Inventory`, `All`, or `Selectable` via `ThingRequestGroup.ThingHolder`, excluding `Corpse` and `MinifiedThing` parent holders to avoid duplicate container entries)
  - `SpecialListSourceProvider` (`Haulables`, `Mergables`, `FilthInHomeArea`)
- **FR-1.4 Fog-of-War & Container Privacy (`ThingSourceGatherUtility`, `ContentsUtility`)**:
  - When `DebugSettings.godMode` is `false`, fogged map things (`t.Position.Fogged(map)`), `TradeShip` objects, and unknown container contents (e.g., unopened `Building_Casket` where `!contentsKnown`) shall be excluded from candidates and "available in game" option scans.
  - When `DebugSettings.godMode` is `true`, fog and container-knowledge checks shall be bypassed, and search results shall record `result.godMode = true`.

### FR-2: Map Targeting & Reference Lifecycle
- **FR-2.1 Map Selection Modes (`SearchMapType`)**:
  Searches shall support `CurMap` (current active map), `AllMaps` (all maps in `Find.Maps`), and `ChosenMaps` (explicit `List<Map>`).
- **FR-2.2 Automatic Map Restriction (`QuerySearch.ForceCurMap`)**:
  If any child query sets `CurMapOnly == true`, the search shall automatically behave as `CurMap` regardless of `SearchMapType`, and the UI shall lock map selection with an explanatory tooltip.
- **FR-2.3 Safe Map Validation (`QuerySearch.IsValidSearchMap`)**:
  Search execution shall guard against `null` maps, uninitialized `map.listerThings`, and deinitialized/abandoned maps no longer in `Find.Maps` (e.g., during Odyssey gravship transitions), unbinding stale `BoundMap` references automatically.
- **FR-2.4 Three-Tier Serialization & Reference Resolution (`ThingQueryWithOption<T>`)**:
  - Primitive/raw option values shall serialize directly via RimWorld `Scribe`.
  - `Def` references (`UsesResolveName`) shall serialize by `refName` (`selName`) and resolve at `LoadSaveMode.ResolvingCrossRefs` using `GenDefDatabase.GetDefSilentFail` so missing-mod searches do not crash load.
  - Map/world `ILoadReferenceable` references (`UsesResolveRef`, e.g., areas, zones, factions) shall serialize by `refName` and resolve dynamically per map via `BindToMap` / `DoResolveRef(map)`.
  - Unresolved names/references shall set `selectionError` / `selectionErrorCurMap`, render a red error box + tooltip in the UI, disable the failing filter on that map, and warn the user at most once per error (`refErrorOnAnyMap`).

### FR-3: Query Hierarchy, Filter Logic & Catalog
- **FR-3.1 Composite Evaluation (`QueryHolder`, `HeldQueries`, `ThingQueryAndOrGroup`)**:
  - Holders and groups shall support three matching modes:
    - **ALL (`matchAllQueries = true`)**: Every enabled child query must match.
    - **ANY (`matchAllQueries = false, anyMin <= 0`)**: At least 1 enabled child query must match.
    - **Any X of (`matchAllQueries = false, anyMin >= 1`)**: At least `anyMin` enabled child queries must match.
  - Each `ThingQuery` shall support an `enabled` toggle (temporarily bypass without deleting) and an `include` toggle (`true` = Include, `false` = Exclude / `NOT`).
- **FR-3.2 Inner-Thing Unpacking (`ThingQuery.AppliesTo`, `GetInnerThingUtility`)**:
  Evaluating a `ThingQuery` against a `Thing` shall test `AppliesDirectlyTo(thing)` and, if false, also test `thing.GetInnerThing()` (unwrapping `MinifiedThing.InnerThing` and `Corpse.InnerPawn`) before applying the `include` negation flag.
- **FR-3.3 XML-Driven Query Registry & Mod Extensibility (`ThingQueryMaker`, `ThingQuerySelectableDef`)**:
  - Queries and categories shall be defined in XML via `ThingQueryDef`, `ThingQueryCategoryDef`, and `ThingQueryPreselectDef` (pre-configured defaults applied via reflection).
  - Queries with `obsolete = true` shall be hidden from selection menus while remaining loadable for backward compatibility.
  - Queries with `devOnly = true` shall be visible only when `DebugSettings.godMode` is active.
  - Queries from external mods or tagged with `mod` (excluding official expansions) shall be tracked in `moddedQueries`, grouped into `Category_Mod` (alongside `Query_Mod`), and optionally inserted into `insertCategory` / `insertCategories`.
- **FR-3.4 Core Query Catalog (`1.7/Defs/ThingQueries.xml` & `Source/ThingQuery/Queries/`)**:
  The mod shall provide built-in query implementations across the following functional groups:
  - **General & Physical**: Name substring (`ThingQueryName`), specific `ThingDef` (`ThingQueryThingDef`), general category (`ThingQueryCategory`), stat range (`ThingQueryStat`), health % (`ThingQueryHP`), stuff/material (`ThingQueryStuff`), quality (`ThingQueryQuality`), forbidden (`ThingQueryForbidden`), reservation (`ThingQueryReserved`), art (`ThingQueryArt`), salvageable/accessible parts (`ThingQueryAccessible`), onscreen visibility (`ThingQueryOnScreen`), mod origin (`ThingQueryModded`), filter grouping (`ThingQueryAndOrGroup`), alerts (`ThingQueryAlert`, if defined).
  - **Pawn Details**: Basic properties (`ThingQueryBasicProperty`), dying countdown (`ThingQueryDying`), skills & passion (`ThingQuerySkill`), traits (`ThingQueryTrait`), thoughts (`ThingQueryThought`), needs (`ThingQueryNeed`), health/hediffs (`ThingQueryHealth`), capacities (`ThingQueryCapacity`), incapable work tags (`ThingQueryIncapable`), temperature & comfort (`ThingQueryTemp`, `ThingQueryComfyTemp`), area restriction (`ThingQueryRestricted`), gear/equipment/carried (`ThingQueryEquipment`), inventory container/contained (`ThingQueryInventory`), abilities (`ThingQueryAbility`), drafted (`ThingQueryDrafted`), current job (`ThingQueryJob`), schedule (`ThingQuerySchedule`), inspiration (`ThingQueryInspiration`), guest/prisoner/quest (`ThingQueryGuestStatus`, `ThingQueryPrisoner`, `ThingQueryQuest`), work types (`ThingQueryWork`), apparel/food/drug policies & allowed items (`ThingQueryOutfit`, `ThingQueryFoodRestriction`, `ThingQueryDrugPolicy`, `ThingQueryOutfitThing`, `ThingQueryFoodRestrictionThing`, `ThingQueryDrugPolicyThing`, `ThingQueryKeepInInventoryThing`), age/developmental stage/gender/relations/records/missing body parts.
  - **Animal Details**: Race properties (`ThingQueryRaceProps`), meat/leather/eggs/milk/wool yield (`ThingQueryMeat`, `ThingQueryLeather`, `ThingQueryEgg`, `ThingQueryMilk`, `ThingQueryWool`), product progress (`ThingQueryProductProgress`), training (`ThingQueryTrained`), bonded (`ThingQueryBonded`).
  - **Items, Buildings & Plants**: Item/building categories, special filter, food ingredient (`ThingQueryFoodIngredient`), apparel layer/coverage (`ThingQueryApparelLayer`, `ThingQueryApparelCoverage`), mineable (`ThingQueryMineableDef`), door status (`ThingQueryDoorOpen`), crop/harvest/growth/freshness/rot time/blight/cold death queries, designations (`ThingQueryDesignation`, `ThingQueryCanDesignate`).
  - **Location**: Area (`ThingQueryArea`), zone (`ThingQueryZone`), deterioration (`ThingQueryDeterioration`), nearby grid search (`ThingQueryNearby`, radius slider capped at `max: 10`).
  - **Advanced Reflection (`ThingQueryCustom`)**: Dynamic navigation of C# fields, properties, extension methods, `ThingComp`s, and subclasses on `Thing` with typed comparers (`Bool`, `Int`, `Float`, `Enum`, `String`, `Def`, `Null`/`NotNull`).
  - **Dev/Cheat Queries**: `ThingQuerySelectable`, `ThingQueryClassType`, `ThingQueryDrawerType`, `ThingQueryFogged`.
- **FR-3.5 Expansion Query Classes (`Source/ThingQuery/Compat/`)**:
  The assembly includes `[IgnoreMissing]` query classes for **Royalty**, **Ideology**, **Biotech**, and **Odyssey** (e.g., royal titles, honor, psyfocus, permits, ideology/memes/precepts/styles/Gauranlen, mechanitor bandwidth/overseer/weight class/xenotypes/genes, unique weapons, gravship pilot console fuel/capacity/cooldown), along with `ExpansionHider` startup hooks that mark defs targeting inactive expansions as `devOnly = true`.
- **FR-3.6 Unbounded Ranges & Dual-Mask Filters**:
  - `IntRangeUB` and `FloatRangeUB` shall treat selected values equal to `absRange.min` or `absRange.max` as unbounded ("or lower" / "or higher").
  - `MaskFilterEnum<T>` and `MaskFilterDef<T>` shall evaluate both required (`mustHave`) and prohibited (`cantHave`) criteria simultaneously.

### FR-4: Search Execution, Sorting & Periodic Refresh
- **FR-4.1 Throttled Execution (`QuerySearch.RemakeList`)**:
  - Inactive searches (`active == false`) shall not execute.
  - When `oncePerTick` is `true`, `RemakeList` shall run at most once per `TicksGame` unless `changedSinceRemake` is `true`.
  - Exceptions during search execution shall be caught and logged via `Verse.Log.Error` without crashing the game loop.
- **FR-4.2 Deterministic Result Ordering (`QuerySearch.DefaultThingComparison`)**:
  Per-map results shall be sorted deterministically by:
  1. `def.shortHash` (ascending)
  2. `Stuff?.shortHash ?? 0` (ascending)
  3. Map cell key `Position.x + Position.z * 1000` (ascending)
  And `result.allThingsCount` shall equal the sum of `stackCount` across `result.allThings`.
- **FR-4.3 Periodic GameComponent Refresh (`TDFindLibGameComp`)**:
  - Registered `RefreshQuerySearch` entries shall invoke `RemakeList()` whenever `Find.TickManager.TicksGame % period == 0`.
  - Entries flagged `permanent = true` shall persist in the save file (`ExposeData`).

### FR-5: Persistence, Library Management & Search Transfer
- **FR-5.1 Mod Settings Storage (`Settings`)**:
  - Persist `onlyAvailable`, `warnedCustom`, `warnedExtension`, `warnedListing`, `firstUse`, `warnedModdedFilterLibrary`, `QueryCustomSetup`, and `searchGroups` (`LookMode.Deep`).
  - Maintain at least one default `SearchGroup` via `SanityCheck()`.
  - On `firstUse == true` during `ModStartup`, import cloned sample groups from `About/DefaultSearches.xml` (`DefaultSearches.CopyLibrary`), set `firstUse = false`, and write settings.
  - Warn the user once (`warnedModdedFilterLibrary`) if saving library searches containing `ThingQueryMaker.moddedQueries`.
- **FR-5.2 XML String Serialization (`ScribeXmlFromString`)**:
  Serialize and deserialize single `IExposable` objects and `List<T>` collections to/from XML strings, including format validation (`IsValid<T>`, `IsValidList<T>`).
- **FR-5.3 Segregated Transfer Registry (`SearchTransferRegistry`, `SearchTransfer`)**:
  Support registration/deregistration of endpoints implementing `ISingleSearchProvider`, `IGroupSearchProvider`, `ILibrarySearchProvider`, `ISearchProvider`, `ISearchReceiver`, `ISearchGroupReceiver`, `ISearchLibraryReceiver`, and float-menu variants (`ISearchReceiverFloat`, `ISearchGroupReceiverFloat`).
  Built-in endpoints:
  - `ClipboardTransfer` (`Source = null`, reads/writes `GUIUtility.systemCopyBuffer`)
  - `Settings` (`Source = "Storage"`)
  - `DefaultSearches` (`Source = "=Storage"`, read-only sample library from `About/DefaultSearches.xml`)
- **FR-5.4 Source Tag Matching & Menu Construction (`SearchTransferSourceMatcher`, `SearchTransferMenuBuilder`)**:
  - Endpoints whose `Source` matches the caller's `source` via `SearchTransferSourceMatcher.IsMatch(endpoint.Source, callerSource)` are excluded from import/export menus (`null`/empty returns `false`, `=` prefix matches inequality, comma-separated tags match on any trimmed token intersection).
  - When `Settings.FloatSubMenuInstalled` is true, library/float menus shall render as hierarchical hover submenus; otherwise, nested `FloatMenu` dialogs shall be used.
- **FR-5.5 Duplicate Name Conflict Resolution (`SearchGroupBase<T>.TryAdd`, `IConfirmationDialogService`)**:
  Adding or saving a search whose name already exists in a group shall prompt the user via `ConfirmationService.ConfirmOverwriteOrCopy` to overwrite or save a copy with `TD.CopyNameSuffix`.

### FR-6: User Interface & Interaction
- **FR-6.1 Search Editor & Viewer Windows (`QueryDrawerWindow`, `SearchEditorWindow`, `SearchViewerWindow`, `SearchEditorRevertableWindow`, `HolderEditorWindow`, `HolderEditorRevertableWindow`)**:
  - Prevent opening duplicate windows for the same `QueryHolder` and window type; focus the existing window instead.
  - Support header controls for `SearchListType` (single-click replace; Ctrl+click toggle flag; Ctrl+Shift+click set), `MatchAllQueries` toggle, and `SearchMapType` / individual map toggles (Shift+click single map).
  - Support lock/unlock editing, reset all, rename, library open, import, export, and Ctrl+C / Ctrl+V clipboard shortcuts.
  - Revertable windows shall snapshot `CloneInactive()` on open and prompt `TD.KeepChanges` on close if `changed == true`, reverting on "No".
  - `SearchViewerWindow` shall provide a button to open `ResultThingListWindow` (`Search.CloneForUseSingle()`), and in `DEBUG` + `GodMode`, a button to trigger `UnitTests.Run()`.
  - Handle Esc key via `filter.Unfocus()` before closing the window, and detect/recover from Unity Layout/Repaint `GUI.GetNameOfFocusedControl()` mismatches by re-opening the window at the same `windowRect`.
- **FR-6.2 Result List Window (`ResultThingListWindow`, `ThingListDrawer`)**:
  - Dock initially to the bottom-right area (`InitialSize` 360x800).
  - Display total item count (`allThingsCount`), GodMode warning icon when applicable, and Select All button (bounded by `Selector.MaxNumSelected` via `TrySelect`).
  - Support hover arrow/target highlighting (`TargetHighlighter.Highlight`), left-click select or jump-if-already-selected, Shift+click/drag multi-select/deselect, double-click to select all matching `ThingDef` on the current map, and right-click/drag camera jumping (including unspawned/non-selectable targets).
- **FR-6.3 Library Window (`GroupLibraryWindow`)**:
  - Manage groups and searches: create, rename, delete (confirmation dialog, bypassed when holding Shift), export/import at search, group, and library levels.
  - Support drag-and-drop reordering of groups and searches within/across groups (holding Ctrl during drag clones with copy suffix).
  - When a game is loaded, display `RefreshSearchGroupDrawer` listing active `TDFindLibGameComp.searchRefreshers` grouped by `tag`, allowing view, open owner UI, edit tick period, and stop non-permanent refreshers.
- **FR-6.4 Searchable ThingDef Selection Dialog (`Dialog_ChooseThingDef`)**:
  - Replace deep nested menus for `ThingDef` selection with a searchable dialog (`InitialSize` 720x650) auto-focusing the search box.
  - Support optional category `"(Any)"` entries, toggle between available-in-game vs. all options (`TD.DropwdownAllOptions`, Shift-click or `forceAll`), clear button, match counter (`matched / total`), item icons/mod names/categories/tooltips, and pressing Enter/KeypadEnter to select the top matched candidate.
- **FR-6.5 Onboarding & Warnings (`TutorialNotificationService`)**:
  - Show a one-time forced tutorial dialog (`warnedListing`) when constructing a `QuerySearch` in `ProgramState.Playing`.
  - Show a one-time warning dialog (`warnedCustom`, `TD.WarnCustom`) when instantiating `ThingQueryCustom`.

### FR-7: Built-in Vanilla UI Bugfixes (`Source/BugFixes/`)
The mod shall patch vanilla RimWorld via Harmony to fix:
1. `FixWindowDragInsteadOfReorderable`: Prevent `Window.InnerWindowOnGUI` from dragging the window while `ReorderableWidget.draggingReorderable != -1`.
2. `FixReorderableHoveredGroup`, `FixNewGroupAbsRect`, `FixModsConfigRect`, `FixNestedDrag`: Prevent full-screen overlays (e.g., colonist bar) from hijacking multi-group drops, fix `NewGroup` `absRect` positioning, and support nested reorderable groups without dragging parent containers during child slider/widget interaction.
3. `ButtonrectHeightFixer`: Align `WidgetRow.ButtonRect` fixed-width button height from `24f` to `22f` to match `ButtonText`.
4. `FixWidgetRowLabelGap`: Replace the leading `IncrementPosition` in `WidgetRow.Label` with `Gap` to eliminate spurious initial left padding.
5. `Notify_PressedCancelUseEvent` / `Notify_PressedAcceptUseEvent`: Call `Event.current.Use()` after `OnCancelKeyPressed` / `OnAcceptKeyPressed` to prevent double-closing stacked windows.

---

## 4. Non-Functional Requirements

### NFR-1: Performance & Memory Efficiency
- **NFR-1.1 Hot-Path Allocation Minimization**:
  - `ThingSourceGatherUtility.AppendFiltered`, `HeldQueries.AppliesTo`, `HeldQueries.Filter`, `ThingQueryNearby.AppliesDirectlyTo`, and `QuerySearch.RemakeList` shall use indexed `for` loops, reusable static buffers (`_newFilteredThings`, `_enabledQueries`, `_allKnownThingsList`), and static delegates (`DefaultThingComparison`) to minimize GC pressure during gameplay ticks.
  - `HeldQueries.Filter` shall short-circuit immediately in `ALL` mode when intermediate candidates reach `0` and prune impossible branches in `ANY` mode.
  - `MaskFilterEnum<T>` shall pre-cache 64-bit integer bitmasks (`_mustHaveMask`, `_cantHaveMask`) using `Unsafe.SizeOf<T>()` / `Unsafe.As` to avoid enum boxing allocations.
- **NFR-1.2 Large-Catalog UI Responsiveness**:
  - `ThingDefSearchCache` shall thread-safely (`lock`) normalize and cache `ThingSearchCandidate` metadata (`SearchLabel`, `SearchDefName`, `SearchModName`, `SearchCategory`) once per `ThingDef`.
  - `ThingDefSearchFilter` shall perform multi-term ordinal `IndexOf` matching and single-pass $O(N)$ 3-bucket priority sorting (Exact > Prefix > Contains), while `Dialog_ChooseThingDef` performs incremental search pooling when extending the previous prefix.
  - `Dialog_ChooseThingDef` and `ThingListDrawer` shall use viewport-culled virtual scrolling so per-frame GUI work scales with visible rows rather than total dataset size.

### NFR-2: Architecture & Maintainability
- **NFR-2.1 SOLID Compliance**:
  - Decouple candidate collection (`IThingSourceProvider`), menu building (`SearchTransferMenuBuilder`), source matching (`SearchTransferSourceMatcher`), confirmation prompts (`IConfirmationDialogService`), registry (`ISearchTransferRegistry`), and onboarding (`TutorialNotificationService`) to enable unit testing without active Unity/RimWorld UI subsystems.
- **NFR-2.2 Multi-Language Support**:
  - Provide keyed and DefInjected localization support (`English` across `1.4`–`1.7`; `ChineseTraditional` in `1.6`–`1.7`), plus cached enum and def-label fallback translation (`TranslateEnumEx`, `LabelByDefName`).

### NFR-3: Backward Compatibility & Error Resilience
- **NFR-3.1 Save & API Compatibility**:
  - Preserve `SearchTransfer` static properties/methods and XML Scribe tag names (`queries`, `matchAllQueries`, `anyMin`, `searchGroups`, `refName`, `ex`, etc.) so saved searches from earlier `TDFindLib` versions continue to load.
- **NFR-3.2 Graceful Degradation**:
  - Missing `ThingDef`s, missing map references, and invalid clipboard XML strings shall fail safely with warnings/UI error indicators rather than throwing unhandled exceptions.

### NFR-4: Verification & Testability
- **NFR-4.1 Automated Unit Test Suite (`Tests/TD_Find_Lib.Tests.csproj`)**:
  - Maintain a headless `MSTest` (`net10.0`) suite covering `EnumEx`, `HeldQueries`, `LinqEx`, `MaskFilter`, `NumRangeUnbounded`, `QueryHolder` execution, `RectEx`, `RimWorldAssemblyLocator`, `SearchGroup`, `SearchParameters`, `SearchTransferMenuBuilder`, `SearchTransferRegistry`, `SearchTransferSourceMatcher`, `ThingDefSearchCache`, `ThingQuery` base logic, `ThingQueryFoodIngredient`, `ThingSourceDispatcher`, `ThingSourceProvider` implementations, and general utilities.
- **NFR-4.2 In-Game Self-Test (`UnitTests.Run`)**:
  - Support standalone and in-game verification (`CloneForUse` on saved searches and `ThingQueryMaker.MakeQuery` across all loaded `ThingQueryDef`s) runnable from `SearchViewerWindow` in `DEBUG` + `GodMode`.

---

## 5. Known Constraints & Implementation Notes

1. **Legacy `LoadFolders.xml` vs. Current Directory Layout**:
   `LoadFolders.xml` still declares conditional paths under `<v1.4>`–`<v1.7>` for `ModSupport/LTOColonyGroups`, `ModSupport/CAIFOW`, `ModSupport/FloatSubMenu`, `ModSupport/Royalty`, `ModSupport/Ideology`, `ModSupport/Biotech`, and `ModSupport/Odyssey`. However, those `ModSupport` directories have been removed from the repository (`1.4`–`1.7` contain only `Assemblies`, `Defs`, and `Languages`).
2. **Expansion Query Def Registration**:
   While C# query classes for Royalty, Ideology, Biotech, and Odyssey reside in `Source/ThingQuery/Compat/` with `[IgnoreMissing]`, their corresponding XML `ThingQueryDef` definitions are not present in `1.4`–`1.7/Defs/ThingQueries.xml`.
3. **FloatSubMenu Runtime Assembly Check**:
   `Settings` requires an assembly named `TDFindLib_FloatSubMenu*` to enable `FloatSubMenuInstalled`, which is not produced by `Source/TD_Find_Lib.csproj` alone unless provided separately.
4. **Search Scope & Query Constraints**:
   - `ThingQueryNearby` search radius slider is bounded to `0..10` tiles.
   - `ThingQuery.AppliesTo` checks both outer (`MinifiedThing` / `Corpse`) and inner (`GetInnerThing()`) objects, meaning negation or property checks apply if either matches.
