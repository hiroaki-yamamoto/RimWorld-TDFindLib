using System;
using System.Collections.Generic;

namespace TD_Find_Lib
{
	/// <summary>
	/// Pure bitwise applicability policies for all standard thing source providers.
	/// Ensures RimWorld source providers and unit tests share a single source of truth.
	/// </summary>
	public static class ThingSourcePolicies
	{
		/// <summary>Target flags for <c>AllThingsSourceProvider</c>.</summary>
		public const SearchListType AllThingsTarget = SearchListType.All | SearchListType.Selectable;

		/// <summary>Target flags for <c>PawnSourceProvider</c>.</summary>
		public const SearchListType PawnTarget = SearchListType.Everyone;

		/// <summary>Target flags for <c>BuildingSourceProvider</c>.</summary>
		public const SearchListType BuildingTarget = SearchListType.Buildings;

		/// <summary>Target flags for <c>PlantSourceProvider</c>.</summary>
		public const SearchListType PlantTarget = SearchListType.Plants;

		/// <summary>Target flags for <c>ItemJunkSourceProvider</c>.</summary>
		public const SearchListType ItemJunkTarget = SearchListType.Items | SearchListType.Junk;

		/// <summary>Target flags for <c>NaturalSourceProvider</c>.</summary>
		public const SearchListType NaturalTarget = SearchListType.Natural;

		/// <summary>Target flags for <c>InventorySourceProvider</c>.</summary>
		public const SearchListType InventoryTarget = SearchListType.Inventory;

		/// <summary>Target flags for <c>SpecialListSourceProvider</c>.</summary>
		public const SearchListType SpecialListTarget =
			SearchListType.Haulables | SearchListType.Mergables | SearchListType.FilthInHomeArea;

		private const SearchListType BroadScopes = SearchListType.Selectable | SearchListType.All;

		/// <summary>Returns <c>true</c> when <paramref name="listType"/> includes <see cref="AllThingsTarget"/>.</summary>
		public static bool IsAllThingsApplicable(SearchListType listType) =>
			(listType & AllThingsTarget) != 0;

		/// <summary>Returns <c>true</c> when <paramref name="listType"/> targets <see cref="SearchListType.Everyone"/> without broad scopes.</summary>
		public static bool IsPawnApplicable(SearchListType listType) =>
			(listType & PawnTarget) != 0 && (listType & BroadScopes) == 0;

		/// <summary>Returns <c>true</c> when <paramref name="listType"/> targets <see cref="SearchListType.Buildings"/> without broad scopes.</summary>
		public static bool IsBuildingApplicable(SearchListType listType) =>
			(listType & BuildingTarget) != 0 && (listType & BroadScopes) == 0;

		/// <summary>Returns <c>true</c> when <paramref name="listType"/> targets <see cref="SearchListType.Plants"/> without broad scopes.</summary>
		public static bool IsPlantApplicable(SearchListType listType) =>
			(listType & PlantTarget) != 0 && (listType & BroadScopes) == 0;

		/// <summary>Returns <c>true</c> when <paramref name="listType"/> targets <see cref="ItemJunkTarget"/> without broad scopes.</summary>
		public static bool IsItemJunkApplicable(SearchListType listType) =>
			(listType & ItemJunkTarget) != 0 && (listType & BroadScopes) == 0;

		/// <summary>Returns <c>true</c> when <paramref name="listType"/> targets <see cref="SearchListType.Natural"/> without broad scopes.</summary>
		public static bool IsNaturalApplicable(SearchListType listType) =>
			(listType & NaturalTarget) != 0 && (listType & BroadScopes) == 0;

		/// <summary>Returns <c>true</c> when <paramref name="listType"/> includes Inventory, All, or Selectable.</summary>
		public static bool IsInventoryApplicable(SearchListType listType) =>
			(listType & (InventoryTarget | BroadScopes)) != 0;

		/// <summary>Returns <c>true</c> when <paramref name="listType"/> includes any <see cref="SpecialListTarget"/> flag.</summary>
		public static bool IsSpecialListApplicable(SearchListType listType) =>
			(listType & SpecialListTarget) != 0;
	}

	/// <summary>
	/// Generic strategy contract for gathering candidate items from a map context.
	/// </summary>
	public interface ISourceProviderCore<in TMap, TItem>
	{
		/// <summary>Gets the <see cref="SearchListType"/> flags targeted by this provider.</summary>
		SearchListType TargetType { get; }

		/// <summary>Determines whether this provider should execute for <paramref name="listType"/>.</summary>
		bool IsApplicable(SearchListType listType);

		/// <summary>Gathers matching candidates from <paramref name="map"/> into <paramref name="outList"/>.</summary>
		void GatherThings(TMap map, SearchListType listType, List<TItem> outList, bool isGodMode);
	}

	/// <summary>
	/// Thread-safe, copy-on-write strategy dispatcher coordinating <see cref="ISourceProviderCore{TMap, TItem}"/> implementations.
	/// </summary>
	/// <remarks>
	/// Uses a volatile copy-on-write snapshot array so <see cref="GatherCandidates"/> and <see cref="Providers"/>
	/// execute lock-free with zero heap allocations on hot paths.
	/// </remarks>
	public class SourceDispatcherCore<TProvider, TMap, TItem>
		where TProvider : class, ISourceProviderCore<TMap, TItem>
	{
		private readonly List<TProvider> _providers = new();
		private readonly object _lock = new();
		private volatile TProvider[] _providersSnapshot = Array.Empty<TProvider>();

		/// <summary>Gets a thread-safe, immutable snapshot of registered providers without allocating.</summary>
		public IReadOnlyList<TProvider> Providers => _providersSnapshot;

		/// <summary>Registers <paramref name="provider"/> idempotently, ignoring <c>null</c>.</summary>
		public void RegisterProvider(TProvider provider)
		{
			if (provider == null)
				return;

			lock (_lock)
			{
				if (!_providers.Contains(provider))
				{
					_providers.Add(provider);
					_providersSnapshot = _providers.ToArray();
				}
			}
		}

		/// <summary>Unregisters <paramref name="provider"/>, ignoring <c>null</c> or absent instances.</summary>
		public void UnregisterProvider(TProvider provider)
		{
			if (provider == null)
				return;

			lock (_lock)
			{
				if (_providers.Remove(provider))
				{
					_providersSnapshot = _providers.ToArray();
				}
			}
		}

		/// <summary>Dispatches candidate collection to all providers applicable to <paramref name="listType"/>.</summary>
		public void GatherCandidates(TMap map, SearchListType listType, List<TItem> outList, bool isGodMode)
		{
			TProvider[] snapshot = _providersSnapshot;

			for (int i = 0; i < snapshot.Length; i++)
			{
				TProvider provider = snapshot[i];
				if (provider.IsApplicable(listType))
					provider.GatherThings(map, listType, outList, isGodMode);
			}
		}
	}

	/// <summary>
	/// Pure single-pass candidate filtering utility decoupled from RimWorld <c>Map</c> and <c>Thing</c> types.
	/// </summary>
	public static class GatherFilterCore
	{
		/// <summary>
		/// Appends items from <paramref name="source"/> to <paramref name="target"/> applying fog-of-war visibility and <paramref name="extraFilter"/>.
		/// </summary>
		public static void AppendFiltered<TItem>(
			IList<TItem> source,
			List<TItem> target,
			bool isGodMode,
			bool hasFogContext,
			Func<TItem, bool> isFogged,
			Predicate<TItem> extraFilter = null)
		{
			AppendFiltered(
				source,
				target,
				isGodMode,
				hasFogContext,
				isFogged,
				static (item, fn) => fn(item),
				extraFilter);
		}

		/// <summary>
		/// Appends items from <paramref name="source"/> to <paramref name="target"/> using a caller-supplied context
		/// to avoid per-call closure allocations on hot paths.
		/// </summary>
		public static void AppendFiltered<TItem, TContext>(
			IList<TItem> source,
			List<TItem> target,
			bool isGodMode,
			bool hasFogContext,
			TContext fogContext,
			Func<TItem, TContext, bool> isFogged,
			Predicate<TItem> extraFilter = null)
		{
			if (source == null || target == null || source.Count == 0)
				return;

			if (!isGodMode && (!hasFogContext || isFogged == null || fogContext == null))
				return;

			int count = source.Count;
			if (isGodMode)
			{
				if (extraFilter == null)
				{
					if (source is List<TItem> concreteList)
					{
						target.AddRange(concreteList);
					}
					else
					{
						for (int i = 0; i < count; i++)
							target.Add(source[i]);
					}
				}
				else
				{
					for (int i = 0; i < count; i++)
					{
						TItem item = source[i];
						if (extraFilter(item))
							target.Add(item);
					}
				}
			}
			else if (extraFilter == null)
			{
				for (int i = 0; i < count; i++)
				{
					TItem item = source[i];
					if (!isFogged(item, fogContext))
						target.Add(item);
				}
			}
			else
			{
				for (int i = 0; i < count; i++)
				{
					TItem item = source[i];
					if (!isFogged(item, fogContext) && extraFilter(item))
						target.Add(item);
				}
			}
		}

		/// <summary>
		/// Appends items from an <see cref="IEnumerable{TItem}"/> to <paramref name="target"/> applying visibility and <paramref name="extraFilter"/>.
		/// </summary>
		public static void AppendFiltered<TItem>(
			IEnumerable<TItem> source,
			List<TItem> target,
			bool isGodMode,
			bool hasFogContext,
			Func<TItem, bool> isFogged,
			Predicate<TItem> extraFilter = null)
		{
			AppendFiltered(
				source,
				target,
				isGodMode,
				hasFogContext,
				isFogged,
				static (item, fn) => fn(item),
				extraFilter);
		}

		/// <summary>
		/// Appends items from an <see cref="IEnumerable{TItem}"/> to <paramref name="target"/> using a caller-supplied context
		/// to avoid per-call closure allocations.
		/// </summary>
		public static void AppendFiltered<TItem, TContext>(
			IEnumerable<TItem> source,
			List<TItem> target,
			bool isGodMode,
			bool hasFogContext,
			TContext fogContext,
			Func<TItem, TContext, bool> isFogged,
			Predicate<TItem> extraFilter = null)
		{
			if (source == null || target == null)
				return;

			if (source is IList<TItem> list)
			{
				AppendFiltered(list, target, isGodMode, hasFogContext, fogContext, isFogged, extraFilter);
				return;
			}

			if (!isGodMode && (!hasFogContext || isFogged == null || fogContext == null))
				return;

			foreach (TItem item in source)
			{
				if ((isGodMode || !isFogged(item, fogContext)) && (extraFilter == null || extraFilter(item)))
					target.Add(item);
			}
		}
	}
}
