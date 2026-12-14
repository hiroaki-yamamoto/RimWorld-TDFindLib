using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using CloneArgs = TD_Find_Lib.QuerySearch.CloneArgs;

namespace TD_Find_Lib
{
	/// <summary>
	/// Builder service responsible for creating float menu options for search import and export workflows.
	/// Delegates endpoint filtering and menu planning to <see cref="TransferMenuPlanner"/>.
	/// </summary>
	public static class SearchTransferMenuBuilder
	{
		/// <summary>
		/// Factory function used to instantiate <see cref="FloatMenuOption"/> instances.
		/// Enables headless test execution without requiring active Unity font and GUI subsystems.
		/// </summary>
		public static Func<string, Action, FloatMenuOption> OptionFactory { get; set; } =
			(label, action) => new FloatMenuOption(label, action);

		private static IEnumerable<ISearchProvider> GetProviders(ISearchTransferRegistry registry) =>
			registry is SearchTransferRegistry concrete ? concrete.GetProvidersSnapshot() : registry.Providers;

		private static IEnumerable<ISearchReceiver> GetReceivers(ISearchTransferRegistry registry) =>
			registry is SearchTransferRegistry concrete ? concrete.GetReceiversSnapshot() : registry.Receivers;

		private static IEnumerable<ISearchGroupReceiver> GetGroupReceivers(ISearchTransferRegistry registry) =>
			registry is SearchTransferRegistry concrete ? concrete.GetGroupReceiversSnapshot() : registry.GroupReceivers;

		private static IEnumerable<ISearchLibraryReceiver> GetLibraryReceivers(ISearchTransferRegistry registry) =>
			registry is SearchTransferRegistry concrete ? concrete.GetLibraryReceiversSnapshot() : registry.LibraryReceivers;

		/// <summary>
		/// Builds the list of float menu options available for importing a single query search.
		/// </summary>
		public static List<FloatMenuOption> BuildImportSearchOptions(
			Action<QuerySearch> handler,
			string source = null,
			CloneArgs cloneArgs = default,
			ISearchTransferRegistry registry = null)
		{
			var activeRegistry = registry ?? SearchTransferRegistry.Instance;
			var descriptors = TransferMenuPlanner.PlanImportSearchOptions<ISearchProvider, QuerySearch, SearchGroup>(
				GetProviders(activeRegistry),
				source,
				Settings.FloatSubMenuInstalled,
				p => ToTransferMethod(p.ProvideMethod()),
				p => p.ProvideName,
				p => p.ProvideSingle(),
				p => p.ProvideGroup(),
				p => p.ProvideLibrary(),
				g => g.name,
				g => g,
				s => s.name,
				s => handler(s.Clone(cloneArgs)),
				g => BuildImportFromListSubmenu(g, handler, cloneArgs),
				subDescriptors => Find.WindowStack.Add(new FloatMenu(ToFloatMenuOptions(subDescriptors))));

			return ToFloatMenuOptions(descriptors);
		}

		/// <summary>
		/// Opens a submenu displaying the searches within a given <see cref="SearchGroup"/> for import selection.
		/// </summary>
		public static void BuildImportFromListSubmenu(SearchGroup searches, Action<QuerySearch> handler, CloneArgs cloneArgs = default)
		{
			List<FloatMenuOption> searchOptions = new();
			foreach (QuerySearch search in searches)
				searchOptions.Add(OptionFactory(search.name, () => handler(search.Clone(cloneArgs))));

			Find.WindowStack.Add(new FloatMenu(searchOptions));
		}

		/// <summary>
		/// Builds the list of float menu options available for exporting a query search.
		/// </summary>
		public static List<FloatMenuOption> BuildExportSearchOptions(
			QuerySearch search,
			string source = null,
			ISearchTransferRegistry registry = null)
		{
			List<FloatMenuOption> exportOptions = new();
			var activeRegistry = registry ?? SearchTransferRegistry.Instance;

			foreach (ISearchReceiver receiver in TransferMenuPlanner.FilterEndpoints(GetReceivers(activeRegistry), source, r => r.CanReceive()))
			{
				exportOptions.Add(Settings.FloatSubMenuInstalled && receiver is ISearchReceiverFloat receiverFloat
					? FloatSubMenu.NewMenu(receiver.ReceiveName, receiverFloat.ReceiveFloat(search.Clone(receiver.CloneArgs)))
					: OptionFactory(receiver.ReceiveName, () => receiver.Receive(search.Clone(receiver.CloneArgs))));
			}

			return exportOptions;
		}

		/// <summary>
		/// Builds the list of float menu options for exporting a generic <see cref="QueryHolder"/> as a search.
		/// </summary>
		public static List<FloatMenuOption> BuildExportHolderOptions(
			QueryHolder holder,
			string source = null,
			ISearchTransferRegistry registry = null)
		{
			List<FloatMenuOption> exportOptions = new();
			var activeRegistry = registry ?? SearchTransferRegistry.Instance;

			foreach (ISearchReceiver receiver in TransferMenuPlanner.FilterEndpoints(GetReceivers(activeRegistry), source, r => r.CanReceive()))
			{
				exportOptions.Add(OptionFactory(receiver.ReceiveName, () => receiver.Receive(holder.CloneAsSearch().Clone(receiver.CloneArgs))));
			}

			return exportOptions;
		}

		/// <summary>
		/// Builds the list of float menu options available for importing a <see cref="SearchGroup"/>.
		/// </summary>
		public static List<FloatMenuOption> BuildImportSearchGroupOptions(
			Action<SearchGroup> handler,
			string source,
			CloneArgs cloneArgs = default,
			ISearchTransferRegistry registry = null)
		{
			var activeRegistry = registry ?? SearchTransferRegistry.Instance;
			var descriptors = TransferMenuPlanner.PlanImportGroupOptions<ISearchProvider, SearchGroup>(
				GetProviders(activeRegistry),
				source,
				Settings.FloatSubMenuInstalled,
				p => ToTransferMethod(p.ProvideMethod()),
				p => p.ProvideName,
				p => p.ProvideGroup(),
				p => p.ProvideLibrary(),
				g => g.name,
				g => g.Any(),
				g => handler(g.Clone(cloneArgs)),
				subDescriptors => Find.WindowStack.Add(new FloatMenu(ToFloatMenuOptions(subDescriptors))));

			return ToFloatMenuOptions(descriptors);
		}

		/// <summary>
		/// Builds the list of float menu options available for exporting a <see cref="SearchGroup"/>.
		/// </summary>
		public static List<FloatMenuOption> BuildExportSearchGroupOptions(
			SearchGroup group,
			string source = null,
			ISearchTransferRegistry registry = null)
		{
			List<FloatMenuOption> exportOptions = new();
			var activeRegistry = registry ?? SearchTransferRegistry.Instance;

			foreach (ISearchGroupReceiver receiver in TransferMenuPlanner.FilterEndpoints(GetGroupReceivers(activeRegistry), source, r => r.CanReceive()))
			{
				exportOptions.Add(Settings.FloatSubMenuInstalled && receiver is ISearchGroupReceiverFloat receiverFloat
					? FloatSubMenu.NewMenu(receiver.ReceiveName, receiverFloat.ReceiveFloat(group.Clone(receiver.CloneArgs)))
					: OptionFactory(receiver.ReceiveName, () => receiver.Receive(group.Clone(receiver.CloneArgs))));
			}

			return exportOptions;
		}

		/// <summary>
		/// Builds the list of float menu options available for importing a search library.
		/// </summary>
		public static List<FloatMenuOption> BuildImportSearchLibraryOptions(
			Action<List<SearchGroup>> handler,
			string source,
			CloneArgs cloneArgs = default,
			ISearchTransferRegistry registry = null)
		{
			var activeRegistry = registry ?? SearchTransferRegistry.Instance;
			var descriptors = TransferMenuPlanner.PlanImportLibraryOptions<ISearchProvider, SearchGroup>(
				GetProviders(activeRegistry),
				source,
				p => ToTransferMethod(p.ProvideMethod()),
				p => p.ProvideName,
				p => p.ProvideLibrary(),
				lib => handler(lib.Select(g => g.Clone(cloneArgs)).ToList()));

			return ToFloatMenuOptions(descriptors);
		}

		/// <summary>
		/// Builds the list of float menu options available for exporting a search library.
		/// </summary>
		public static List<FloatMenuOption> BuildExportSearchLibraryOptions(
			List<SearchGroup> library,
			string source = null,
			ISearchTransferRegistry registry = null)
		{
			List<FloatMenuOption> exportOptions = new();
			var activeRegistry = registry ?? SearchTransferRegistry.Instance;

			foreach (ISearchLibraryReceiver receiver in TransferMenuPlanner.FilterEndpoints(GetLibraryReceivers(activeRegistry), source, r => r.CanReceive()))
			{
				exportOptions.Add(OptionFactory(receiver.ReceiveName,
					() => receiver.Receive(
						library.Select(g => g.Clone(receiver.CloneArgs)).ToList()
					)));
			}

			return exportOptions;
		}

		private static TransferMethod ToTransferMethod(ISearchProvider.Method method) => method switch
		{
			ISearchProvider.Method.Single => TransferMethod.Single,
			ISearchProvider.Method.Group => TransferMethod.Group,
			ISearchProvider.Method.Library => TransferMethod.Library,
			_ => TransferMethod.None
		};

		private static List<FloatMenuOption> ToFloatMenuOptions(List<TransferMenuOptionDescriptor> descriptors)
		{
			List<FloatMenuOption> result = new(descriptors.Count);
			for (int i = 0; i < descriptors.Count; i++)
			{
				TransferMenuOptionDescriptor d = descriptors[i];
				result.Add(d.IsSubMenu
					? FloatSubMenu.NewMenu(d.Label, ToFloatMenuOptions(d.SubOptions))
					: OptionFactory(d.Label, d.Action));
			}
			return result;
		}
	}
}
