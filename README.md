# TD Find Lib - Continued (Integrated Fork)

> [!NOTE]
> **AI-assisted development notice**
> This mod was developed with AI coding assistance from **Gemini**, used
> through **Antigravity**. The code has been tested, but unexpected bugs may
> remain. Please send Pull Requests you find.

A framework for user-customizable, detailed searches of things on the map.
Build deep filters (by item, pawn, building, plant, and more), save them, and
reuse them from other mods and in-game tools.

## About this fork

This mod is an **integrated fork** of two upstream projects:

- [TDS Bugfixes](https://github.com/MemeGoddess/RimWorld-TDS-Bugfixes) – UI and
  bug-fix patches that TD Find Lib used to depend on.
- [TDFindLib](https://github.com/MemeGoddess/RimWorld-TDFindLib) – the search
  library itself.

The bug fixes that TD Find Lib needs are now built in, so you **no longer need
to install TDS Bugfixes** alongside it.

## Differences from the original

The original refers to [TDFindLib](https://github.com/MemeGoddess/RimWorld-TDFindLib)
at commit `6718073a19d3c7c8dc412bee28e488dab2be8e64` and earlier. This fork
changes the following after that commit.

| Area | Original (up to `6718073`) | This fork (after `6718073`) |
| --- | --- | --- |
| Dependencies | Requires **TDS Bugfixes** and Harmony | Requires only **Harmony**. The needed TDS Bugfixes patches are built in. |
| UI fixes | Provided by the separate TDS Bugfixes mod | Built in: reorderable lists inside draggable windows and nested reorder areas, consistent button sizes in widget rows, no extra gap before the first label, and no double-closing of windows when pressing Esc. |
| Choosing items | Basic selection menu | A new **searchable dialog** ("Select Item") for choosing item definitions, with fast filtering. |
| Search import/export | Single built-in menu logic | Rebuilt menus for importing and exporting saved searches. They are filtered by source and method. |
| Search performance | Filters used allocation-heavy evaluation | Search evaluation was optimized. Candidates are gathered in a single pass, and a search stops early once no candidates remain. |
| Search sources | Fixed logic | Searches draw candidates from pluggable sources: all things, buildings, inventory, natural objects, pawns, plants, item junk, and special lists. |
| Onboarding | None | Tutorial notifications for new users. |
| Add-on projects | Separate `ModSupport` projects (CAIFOW, FloatSubMenu, LTO Colony Groups, RealFOW) and a cookie-cutter template | These were removed from this repository. The RealFOW compatibility code was also removed. |
| Quality | Few tests | Added unit tests that cover the query, search transfer, and source logic. |
| Maintenance | Maintained by MemeGoddess | Maintained by Hiroaki Yamamoto with AI assistance. |

Save data and saved searches created with the original mod are intended to
keep working. Back up your saves before switching mods.

## Installation

1. Install [Harmony](https://steamcommunity.com/workshop/filedetails/?id=2009463077).
2. Place this mod in your RimWorld `Mods` folder.
3. Enable **Harmony** first, then **TD Find Lib - Continued**, in the mod list.
4. If you use the original TD Find Lib or TDS Bugfixes, disable them. This fork
   replaces both.

Supported RimWorld versions: 1.4, 1.5, 1.6, 1.7.

## Credits

| Name | Role |
| --- | --- |
| **Uuugggg** | Original author of TD Find Lib. |
| **MemeGoddess** | Maintainer of the upstream TDFindLib and TDS Bugfixes forks this project builds on. |
| **Hiroaki Yamamoto** | Maintainer of this integrated fork. |
| **Gemini** (via Antigravity) | AI coding assistant that helped develop this fork. |

## License

See [LICENSE.txt](LICENSE.txt).
