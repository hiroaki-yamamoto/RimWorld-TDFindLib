using System;
using System.Collections.Generic;

namespace TD_Find_Lib
{
	/// <summary>
	/// Pure descriptor for a transfer menu entry, decoupled from RimWorld <c>FloatMenuOption</c>.
	/// </summary>
	public sealed class TransferMenuOptionDescriptor
	{
		/// <summary>Gets the display label for the menu item.</summary>
		public string Label { get; }

		/// <summary>Gets the action invoked when a leaf menu item is selected (null for submenu headers).</summary>
		public Action Action { get; }

		/// <summary>Gets optional child options when this entry represents a hover submenu.</summary>
		public List<TransferMenuOptionDescriptor> SubOptions { get; }

		/// <summary>Initializes a leaf menu option descriptor.</summary>
		public TransferMenuOptionDescriptor(string label, Action action)
		{
			Label = label;
			Action = action;
		}

		/// <summary>Initializes a submenu descriptor.</summary>
		public TransferMenuOptionDescriptor(string label, List<TransferMenuOptionDescriptor> subOptions)
		{
			Label = label;
			SubOptions = subOptions ?? new List<TransferMenuOptionDescriptor>();
		}

		/// <summary>Gets whether this descriptor represents a nested submenu.</summary>
		public bool IsSubMenu => SubOptions != null;
	}

	/// <summary>
	/// Pure planner for search transfer import and export menu entries, decoupled from RimWorld UI types.
	/// </summary>
	public static class TransferMenuPlanner
	{
		/// <summary>
		/// Evaluates which endpoints are eligible for a transfer menu based on source matching and optional readiness predicate.
		/// </summary>
		public static List<TEndpoint> FilterEndpoints<TEndpoint>(
			IEnumerable<TEndpoint> endpoints,
			string callerSource,
			Func<TEndpoint, bool> extraPredicate = null)
			where TEndpoint : class, ISearchEndpoint
		{
			List<TEndpoint> result = new();
			if (endpoints == null)
				return result;

			foreach (TEndpoint endpoint in endpoints)
			{
				if (endpoint == null)
					continue;
				if (SearchTransferSourceMatcher.IsMatch(endpoint.Source, callerSource))
					continue;
				if (extraPredicate != null && !extraPredicate(endpoint))
					continue;

				result.Add(endpoint);
			}

			return result;
		}

		/// <summary>
		/// Plans import menu descriptors for single searches with an explicit flat-submenu presenter callback.
		/// </summary>
		public static List<TransferMenuOptionDescriptor> PlanImportSearchOptions<TProvider, TSearch, TGroup>(
			IEnumerable<TProvider> providers,
			string callerSource,
			bool useSubMenus,
			Func<TProvider, TransferMethod> getMethod,
			Func<TProvider, string> getName,
			Func<TProvider, TSearch> provideSingle,
			Func<TProvider, TGroup> provideGroup,
			Func<TProvider, IEnumerable<TGroup>> provideLibrary,
			Func<TGroup, string> getGroupName,
			Func<TGroup, IEnumerable<TSearch>> getGroupSearches,
			Func<TSearch, string> getSearchName,
			Action<TSearch> onSelectSearch,
			Action<TGroup> onOpenFlatGroupSubmenu,
			Action<List<TransferMenuOptionDescriptor>> onOpenFlatSubmenu)
			where TProvider : class, ISearchEndpoint
		{
			List<TransferMenuOptionDescriptor> options = new();
			foreach (TProvider provider in FilterEndpoints(providers, callerSource))
			{
				switch (getMethod(provider))
				{
					case TransferMethod.None:
						continue;

					case TransferMethod.Single:
						options.Add(new TransferMenuOptionDescriptor(getName(provider), () =>
						{
							onSelectSearch(provideSingle(provider));
						}));
						continue;

					case TransferMethod.Group:
						options.Add(new TransferMenuOptionDescriptor(getName(provider), () =>
						{
							onOpenFlatGroupSubmenu(provideGroup(provider));
						}));
						continue;

					case TransferMethod.Library:
						if (useSubMenus)
						{
							List<TransferMenuOptionDescriptor> groupMenus = new();
							foreach (TGroup group in provideLibrary(provider))
							{
								List<TransferMenuOptionDescriptor> searchItems = new();
								foreach (TSearch search in getGroupSearches(group))
								{
									TSearch capturedSearch = search;
									searchItems.Add(new TransferMenuOptionDescriptor(
										getSearchName(capturedSearch),
										() => onSelectSearch(capturedSearch)));
								}

								if (searchItems.Count > 0)
								{
									groupMenus.Add(new TransferMenuOptionDescriptor(getGroupName(group), searchItems));
								}
							}
							options.Add(new TransferMenuOptionDescriptor(getName(provider), groupMenus));
						}
						else
						{
							options.Add(new TransferMenuOptionDescriptor(getName(provider), () =>
							{
								List<TransferMenuOptionDescriptor> submenuOptions = new();
								foreach (TGroup group in provideLibrary(provider))
								{
									bool any = false;
									foreach (TSearch _ in getGroupSearches(group))
									{
										any = true;
										break;
									}
									if (any)
									{
										TGroup capturedGroup = group;
										submenuOptions.Add(new TransferMenuOptionDescriptor(
											"+ " + getGroupName(capturedGroup),
											() => onOpenFlatGroupSubmenu(capturedGroup)));
									}
								}
								onOpenFlatSubmenu?.Invoke(submenuOptions);
							}));
						}
						continue;
				}
			}

			return options;
		}

		/// <summary>
		/// Plans import menu descriptors for search groups across eligible providers.
		/// </summary>
		public static List<TransferMenuOptionDescriptor> PlanImportGroupOptions<TProvider, TGroup>(
			IEnumerable<TProvider> providers,
			string callerSource,
			bool useSubMenus,
			Func<TProvider, TransferMethod> getMethod,
			Func<TProvider, string> getName,
			Func<TProvider, TGroup> provideGroup,
			Func<TProvider, IEnumerable<TGroup>> provideLibrary,
			Func<TGroup, string> getGroupName,
			Func<TGroup, bool> hasAnySearches,
			Action<TGroup> onSelectGroup,
			Action<List<TransferMenuOptionDescriptor>> onOpenFlatSubmenu)
			where TProvider : class, ISearchEndpoint
		{
			List<TransferMenuOptionDescriptor> options = new();
			foreach (TProvider provider in FilterEndpoints(providers, callerSource))
			{
				switch (getMethod(provider))
				{
					case TransferMethod.None:
					case TransferMethod.Single:
						continue;

					case TransferMethod.Group:
						options.Add(new TransferMenuOptionDescriptor(getName(provider), () =>
						{
							onSelectGroup(provideGroup(provider));
						}));
						continue;

					case TransferMethod.Library:
						if (useSubMenus)
						{
							List<TransferMenuOptionDescriptor> groupItems = new();
							foreach (TGroup group in provideLibrary(provider))
							{
								if (hasAnySearches(group))
								{
									TGroup capturedGroup = group;
									groupItems.Add(new TransferMenuOptionDescriptor(
										getGroupName(capturedGroup),
										() => onSelectGroup(capturedGroup)));
								}
							}
							options.Add(new TransferMenuOptionDescriptor(getName(provider), groupItems));
						}
						else
						{
							options.Add(new TransferMenuOptionDescriptor(getName(provider), () =>
							{
								List<TransferMenuOptionDescriptor> submenuOptions = new();
								foreach (TGroup group in provideLibrary(provider))
								{
									TGroup capturedGroup = group;
									submenuOptions.Add(new TransferMenuOptionDescriptor(
										getGroupName(capturedGroup),
										() => onSelectGroup(capturedGroup)));
								}
								onOpenFlatSubmenu?.Invoke(submenuOptions);
							}));
						}
						continue;
				}
			}

			return options;
		}

		/// <summary>
		/// Plans import menu descriptors for search libraries across eligible providers.
		/// </summary>
		public static List<TransferMenuOptionDescriptor> PlanImportLibraryOptions<TProvider, TGroup>(
			IEnumerable<TProvider> providers,
			string callerSource,
			Func<TProvider, TransferMethod> getMethod,
			Func<TProvider, string> getName,
			Func<TProvider, IEnumerable<TGroup>> provideLibrary,
			Action<IEnumerable<TGroup>> onSelectLibrary)
			where TProvider : class, ISearchEndpoint
		{
			List<TransferMenuOptionDescriptor> options = new();
			foreach (TProvider provider in FilterEndpoints(providers, callerSource))
			{
				if (getMethod(provider) == TransferMethod.Library)
				{
					options.Add(new TransferMenuOptionDescriptor(getName(provider), () =>
					{
						onSelectLibrary(provideLibrary(provider));
					}));
				}
			}
			return options;
		}
	}
}
