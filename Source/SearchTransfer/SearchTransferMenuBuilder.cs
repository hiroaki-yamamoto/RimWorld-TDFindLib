using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using CloneArgs = TD_Find_Lib.QuerySearch.CloneArgs;

namespace TD_Find_Lib
{
	/// <summary>
	/// Builder service responsible for creating float menu options for search import and export workflows.
	/// </summary>
	/// <remarks>
	/// Follows the Single Responsibility Principle (SRP) by decoupling menu construction logic
	/// from immediate-mode GUI button rendering.
	/// </remarks>
	public static class SearchTransferMenuBuilder
	{
		/// <summary>
		/// Builds the list of float menu options available for importing a single query search.
		/// </summary>
		/// <param name="handler">Callback to receive the imported search.</param>
		/// <param name="source">The source identifier of the caller.</param>
		/// <param name="cloneArgs">Arguments specifying how the search should be cloned upon import.</param>
		/// <returns>A list of <see cref="FloatMenuOption"/> instances.</returns>
		public static List<FloatMenuOption> BuildImportSearchOptions(Action<QuerySearch> handler, string source = null, CloneArgs cloneArgs = default)
		{
			List<FloatMenuOption> importOptions = new();

			foreach (ISearchProvider provider in SearchTransfer.providers)
			{
				if (SearchTransferSourceMatcher.IsMatch(provider.Source, source)) continue;

				switch (provider.ProvideMethod())
				{
					case ISearchProvider.Method.None:
						continue;

					case ISearchProvider.Method.Single:
						importOptions.Add(new FloatMenuOption(provider.ProvideName, () =>
						{
							handler(provider.ProvideSingle().Clone(cloneArgs));
						}));
						continue;

					case ISearchProvider.Method.Group:
						importOptions.Add(new FloatMenuOption(provider.ProvideName, () =>
						{
							BuildImportFromListSubmenu(provider.ProvideGroup(), handler, cloneArgs);
						}));
						continue;

					case ISearchProvider.Method.Library:
						if (Settings.FloatSubMenuInstalled)
						{
							var library = provider.ProvideLibrary();
							importOptions.Add(FloatSubMenu.NewMenu(provider.ProvideName, library
								.Where(group => group.Any())
								.Select(group =>
								{
									return FloatSubMenu.NewMenu(group.name,
										group.Select(x => new FloatMenuOption(x.name, () => handler(x.Clone(cloneArgs)))).ToList());
								}).ToList()));
						}
						else
						{
							importOptions.Add(new FloatMenuOption(provider.ProvideName, () =>
							{
								List<FloatMenuOption> submenuOptions = new();

								foreach (SearchGroup group in provider.ProvideLibrary())
									if (group.Any())
										submenuOptions.Add(new FloatMenuOption("+ " + group.name, () => BuildImportFromListSubmenu(group, handler, cloneArgs)));

								Find.WindowStack.Add(new FloatMenu(submenuOptions));
							}));
						}
						continue;
				}
			}

			return importOptions;
		}

		/// <summary>
		/// Opens a submenu displaying the searches within a given <see cref="SearchGroup"/> for import selection.
		/// </summary>
		/// <param name="searches">The group of searches to choose from.</param>
		/// <param name="handler">Callback to receive the selected search.</param>
		/// <param name="cloneArgs">Clone parameters for the imported search.</param>
		public static void BuildImportFromListSubmenu(SearchGroup searches, Action<QuerySearch> handler, CloneArgs cloneArgs = default)
		{
			List<FloatMenuOption> searchOptions = new();
			foreach (QuerySearch search in searches)
				searchOptions.Add(new FloatMenuOption(search.name, () => handler(search.Clone(cloneArgs))));

			Find.WindowStack.Add(new FloatMenu(searchOptions));
		}

		/// <summary>
		/// Builds the list of float menu options available for exporting a query search.
		/// </summary>
		/// <param name="search">The search to export.</param>
		/// <param name="source">The source identifier of the caller.</param>
		/// <returns>A list of <see cref="FloatMenuOption"/> instances.</returns>
		public static List<FloatMenuOption> BuildExportSearchOptions(QuerySearch search, string source = null)
		{
			List<FloatMenuOption> exportOptions = new();

			foreach (ISearchReceiver receiver in SearchTransfer.receivers)
			{
				if (SearchTransferSourceMatcher.IsMatch(receiver.Source, source)) continue;
				if (!receiver.CanReceive()) continue;

				exportOptions.Add(Settings.FloatSubMenuInstalled && receiver is ISearchReceiverFloat receiverFloat
					? FloatSubMenu.NewMenu(receiver.ReceiveName, receiverFloat.ReceiveFloat(search.Clone(receiver.CloneArgs)))
					: new FloatMenuOption(receiver.ReceiveName, () => receiver.Receive(search.Clone(receiver.CloneArgs))));
			}

			return exportOptions;
		}

		/// <summary>
		/// Builds the list of float menu options for exporting a generic <see cref="QueryHolder"/> as a search.
		/// </summary>
		/// <param name="holder">The query holder to export.</param>
		/// <param name="source">The source identifier of the caller.</param>
		/// <returns>A list of <see cref="FloatMenuOption"/> instances.</returns>
		public static List<FloatMenuOption> BuildExportHolderOptions(QueryHolder holder, string source = null)
		{
			List<FloatMenuOption> exportOptions = new();

			foreach (ISearchReceiver receiver in SearchTransfer.receivers)
			{
				if (SearchTransferSourceMatcher.IsMatch(receiver.Source, source)) continue;
				if (!receiver.CanReceive()) continue;

				exportOptions.Add(new FloatMenuOption(receiver.ReceiveName, () => receiver.Receive(holder.CloneAsSearch().Clone(receiver.CloneArgs))));
			}

			return exportOptions;
		}

		/// <summary>
		/// Builds the list of float menu options available for importing a <see cref="SearchGroup"/>.
		/// </summary>
		/// <param name="handler">Callback to receive the imported group.</param>
		/// <param name="source">The source identifier of the caller.</param>
		/// <param name="cloneArgs">Clone parameters for the imported group.</param>
		/// <returns>A list of <see cref="FloatMenuOption"/> instances.</returns>
		public static List<FloatMenuOption> BuildImportSearchGroupOptions(Action<SearchGroup> handler, string source, CloneArgs cloneArgs = default)
		{
			List<FloatMenuOption> importOptions = new();

			foreach (ISearchProvider provider in SearchTransfer.providers)
			{
				if (SearchTransferSourceMatcher.IsMatch(provider.Source, source)) continue;

				switch (provider.ProvideMethod())
				{
					case ISearchProvider.Method.None:
					case ISearchProvider.Method.Single:
						continue;
					case ISearchProvider.Method.Group:
						importOptions.Add(new FloatMenuOption(provider.ProvideName, () =>
						{
							handler(provider.ProvideGroup().Clone(cloneArgs));
						}));
						continue;
					case ISearchProvider.Method.Library:
						if (Settings.FloatSubMenuInstalled)
						{
							var library = provider.ProvideLibrary();
							importOptions.Add(FloatSubMenu.NewMenu(provider.ProvideName, library
								.Where(group => group.Any())
								.Select(group =>
								{
									return new FloatMenuOption(group.name, () =>
									{
										handler(group.Clone(cloneArgs));
									});
								}).ToList()));
						}
						else
						{
							importOptions.Add(new FloatMenuOption(provider.ProvideName, () =>
							{
								List<FloatMenuOption> submenuOptions = new();

								foreach (SearchGroup group in provider.ProvideLibrary())
								{
									submenuOptions.Add(new FloatMenuOption(group.name, () =>
									{
										handler(group.Clone(cloneArgs));
									}));
								}

								Find.WindowStack.Add(new FloatMenu(submenuOptions));
							}));
						}
						continue;
				}
			}

			return importOptions;
		}

		/// <summary>
		/// Builds the list of float menu options available for exporting a <see cref="SearchGroup"/>.
		/// </summary>
		/// <param name="group">The search group to export.</param>
		/// <param name="source">The source identifier of the caller.</param>
		/// <returns>A list of <see cref="FloatMenuOption"/> instances.</returns>
		public static List<FloatMenuOption> BuildExportSearchGroupOptions(SearchGroup group, string source = null)
		{
			List<FloatMenuOption> exportOptions = new();

			foreach (ISearchGroupReceiver receiver in SearchTransfer.groupReceivers)
			{
				if (SearchTransferSourceMatcher.IsMatch(receiver.Source, source)) continue;
				if (!receiver.CanReceive()) continue;

				exportOptions.Add(Settings.FloatSubMenuInstalled && receiver is ISearchGroupReceiverFloat receiverFloat
					? FloatSubMenu.NewMenu(receiver.ReceiveName, receiverFloat.ReceiveFloat(group.Clone(receiver.CloneArgs)))
					: new FloatMenuOption(receiver.ReceiveName, () => receiver.Receive(group.Clone(receiver.CloneArgs))));
			}

			return exportOptions;
		}

		/// <summary>
		/// Builds the list of float menu options available for importing a search library.
		/// </summary>
		/// <param name="handler">Callback to receive the imported library.</param>
		/// <param name="source">The source identifier of the caller.</param>
		/// <param name="cloneArgs">Clone parameters for each group in the library.</param>
		/// <returns>A list of <see cref="FloatMenuOption"/> instances.</returns>
		public static List<FloatMenuOption> BuildImportSearchLibraryOptions(Action<List<SearchGroup>> handler, string source, CloneArgs cloneArgs = default)
		{
			List<FloatMenuOption> importOptions = new();

			foreach (ISearchProvider provider in SearchTransfer.providers)
			{
				if (SearchTransferSourceMatcher.IsMatch(provider.Source, source)) continue;

				switch (provider.ProvideMethod())
				{
					case ISearchProvider.Method.None:
					case ISearchProvider.Method.Single:
					case ISearchProvider.Method.Group:
						continue;
					case ISearchProvider.Method.Library:
						importOptions.Add(new FloatMenuOption(provider.ProvideName, () =>
						{
							handler(provider.ProvideLibrary().Select(g => g.Clone(cloneArgs)).ToList());
						}));
						continue;
				}
			}

			return importOptions;
		}

		/// <summary>
		/// Builds the list of float menu options available for exporting a search library.
		/// </summary>
		/// <param name="library">The list of search groups to export.</param>
		/// <param name="source">The source identifier of the caller.</param>
		/// <returns>A list of <see cref="FloatMenuOption"/> instances.</returns>
		public static List<FloatMenuOption> BuildExportSearchLibraryOptions(List<SearchGroup> library, string source = null)
		{
			List<FloatMenuOption> exportOptions = new();

			foreach (ISearchLibraryReceiver receiver in SearchTransfer.libraryReceivers)
			{
				if (SearchTransferSourceMatcher.IsMatch(receiver.Source, source)) continue;
				if (!receiver.CanReceive()) continue;

				exportOptions.Add(new FloatMenuOption(receiver.ReceiveName,
					() => receiver.Receive(
						library.Select(g => g.Clone(receiver.CloneArgs)).ToList()
					)));
			}

			return exportOptions;
		}
	}
}
