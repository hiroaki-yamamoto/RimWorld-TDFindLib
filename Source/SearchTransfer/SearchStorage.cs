using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using RimWorld;
using CloneArgs = TD_Find_Lib.QuerySearch.CloneArgs;

namespace TD_Find_Lib
{
	/// <summary>
	/// GUI facade providing extension methods and button triggers for searching, importing, and exporting.
	/// </summary>
	/// <remarks>
	/// Follows the Single Responsibility Principle (SRP) and Facade Pattern by delegating matching logic
	/// to <see cref="SearchTransferSourceMatcher"/> and menu generation to <see cref="SearchTransferMenuBuilder"/>.
	/// </remarks>
	public static class SearchStorage
	{
		/// <summary>
		/// Adds a button to the widget row that opens the search library window.
		/// </summary>
		/// <param name="row">The widget row to draw upon.</param>
		public static void ButtonOpenLibrary(this WidgetRow row)
		{
			if (row.ButtonIcon(FindTex.Book, "TD.OpenTheLibraryOfSearches".Translate()))
				Settings.Open();
		}

		/// <summary>
		/// Draws a square button in the given rect that opens the search library window.
		/// </summary>
		/// <param name="rect">The bounding rectangle for the button.</param>
		public static void ButtonOpenLibrary(Rect rect)
		{
			if (rect.width > rect.height)
				rect.width = rect.height;
			else
				rect.height = rect.width;

			if (Widgets.ButtonImage(rect, FindTex.Book))
				Settings.Open();

			TooltipHandler.TipRegion(rect, "TD.OpenTheLibraryOfSearches".Translate());
		}

		/// <summary>
		/// Adds a button to the widget row that opens an import float menu for a single search.
		/// </summary>
		/// <param name="row">The widget row.</param>
		/// <param name="handler">Callback invoked when a search is chosen.</param>
		/// <param name="source">Source filter tag.</param>
		/// <param name="cloneArgs">Clone parameters for the imported search.</param>
		public static void ButtonChooseImportSearch(this WidgetRow row, Action<QuerySearch> handler, string source = null, CloneArgs cloneArgs = default)
		{
			var options = ImportSearchOptions(handler, source, cloneArgs);

			if (options.Count == 0) return;

			if (row.ButtonIcon(FindTex.Import, "TD.ImportSearchFrom".Translate()))
				Find.WindowStack.Add(new FloatMenu(options));
		}

		/// <summary>
		/// Generates float menu options for importing a search.
		/// </summary>
		public static List<FloatMenuOption> ImportSearchOptions(Action<QuerySearch> handler, string source = null, CloneArgs cloneArgs = default) =>
			SearchTransferMenuBuilder.BuildImportSearchOptions(handler, source, cloneArgs);

		/// <summary>
		/// Opens a submenu of searches from a specific search group.
		/// </summary>
		public static void ImportFromListSubmenu(SearchGroup searches, Action<QuerySearch> handler, CloneArgs cloneArgs = default) =>
			SearchTransferMenuBuilder.BuildImportFromListSubmenu(searches, handler, cloneArgs);

		/// <summary>
		/// Adds a button to the widget row to export a query search.
		/// </summary>
		public static void ButtonChooseExportSearch(this WidgetRow row, QuerySearch search, string source = null)
		{
			if (row.ButtonIcon(FindTex.Export, "TD.ExportSearchTo".Translate()))
				Find.WindowStack.Add(new FloatMenu(ExportSearchOptions(search, source)));
		}

		/// <summary>
		/// Generates float menu options for exporting a query search.
		/// </summary>
		public static List<FloatMenuOption> ExportSearchOptions(QuerySearch search, string source = null) =>
			SearchTransferMenuBuilder.BuildExportSearchOptions(search, source);

		/// <summary>
		/// Adds a button to the widget row to export a query holder.
		/// </summary>
		public static void ButtonChooseExportQueryHolder(this WidgetRow row, QueryHolder holder, string source = null)
		{
			if (row.ButtonIcon(FindTex.Export, "TD.ExportSearchTo".Translate()))
				Find.WindowStack.Add(new FloatMenu(ExportHolderOptions(holder, source)));
		}

		/// <summary>
		/// Generates float menu options for exporting a query holder as a search.
		/// </summary>
		public static List<FloatMenuOption> ExportHolderOptions(QueryHolder holder, string source = null) =>
			SearchTransferMenuBuilder.BuildExportHolderOptions(holder, source);

		/// <summary>
		/// Adds a button to the widget row to import a search group.
		/// </summary>
		public static void ButtonChooseImportSearchGroup(this WidgetRow row, Action<SearchGroup> handler, string source = null, CloneArgs cloneArgs = default)
		{
			var options = ImportSearchGroupOptions(handler, source, cloneArgs);

			if (options.Count == 0) return;

			if (row.ButtonIcon(FindTex.ImportGroup, "TD.ImportGroupFrom".Translate()))
				Find.WindowStack.Add(new FloatMenu(options));
		}

		/// <summary>
		/// Generates float menu options for importing a search group.
		/// </summary>
		public static List<FloatMenuOption> ImportSearchGroupOptions(Action<SearchGroup> handler, string source, CloneArgs cloneArgs = default) =>
			SearchTransferMenuBuilder.BuildImportSearchGroupOptions(handler, source, cloneArgs);

		/// <summary>
		/// Adds a button to the widget row to export a search group.
		/// </summary>
		public static void ButtonChooseExportSearchGroup(this WidgetRow row, SearchGroup group, string source = null)
		{
			if (group.Count == 0) return;

			if (row.ButtonIcon(FindTex.ExportGroup, "TD.ExportGroupTo".Translate()))
				Find.WindowStack.Add(new FloatMenu(ExportSearchGroupOptions(group, source)));
		}

		/// <summary>
		/// Generates float menu options for exporting a search group.
		/// </summary>
		public static List<FloatMenuOption> ExportSearchGroupOptions(SearchGroup group, string source = null) =>
			SearchTransferMenuBuilder.BuildExportSearchGroupOptions(group, source);

		/// <summary>
		/// Adds a button to the widget row to import a search library.
		/// </summary>
		public static void ButtonChooseImportSearchLibrary(this WidgetRow row, Action<List<SearchGroup>> handler, string source = null, CloneArgs cloneArgs = default)
		{
			var options = ImportSearchLibraryOptions(handler, source, cloneArgs);

			if (options.Count == 0) return;

			if (row.ButtonIcon(FindTex.ImportGroup, "TD.ImportLibraryFrom".Translate()))
				Find.WindowStack.Add(new FloatMenu(options));
		}

		/// <summary>
		/// Generates float menu options for importing a search library.
		/// </summary>
		public static List<FloatMenuOption> ImportSearchLibraryOptions(Action<List<SearchGroup>> handler, string source, CloneArgs cloneArgs = default) =>
			SearchTransferMenuBuilder.BuildImportSearchLibraryOptions(handler, source, cloneArgs);

		/// <summary>
		/// Adds a button to the widget row to export a search library.
		/// </summary>
		public static void ButtonChooseExportSearchLibrary(this WidgetRow row, List<SearchGroup> library, string source = null)
		{
			if (library.Count == 0) return;

			if (row.ButtonIcon(FindTex.ExportGroup, "TD.ExportLibraryTo".Translate()))
				Find.WindowStack.Add(new FloatMenu(ExportSearchLibraryOptions(library, source)));
		}

		/// <summary>
		/// Generates float menu options for exporting a search library.
		/// </summary>
		public static List<FloatMenuOption> ExportSearchLibraryOptions(List<SearchGroup> library, string source = null) =>
			SearchTransferMenuBuilder.BuildExportSearchLibraryOptions(library, source);

		/// <summary>
		/// Evaluates whether two source tags match.
		/// Delegates to <see cref="SearchTransferSourceMatcher.IsMatch"/>.
		/// </summary>
		public static bool SourceMatch(string otherSource, string thisSource) =>
			SearchTransferSourceMatcher.IsMatch(otherSource, thisSource);
	}
}
