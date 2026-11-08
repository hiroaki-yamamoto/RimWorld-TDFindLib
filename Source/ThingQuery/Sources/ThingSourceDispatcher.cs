using System;
using System.Collections.Generic;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Coordinates the execution of registered <see cref="IThingSourceProvider"/> strategies.
	/// </summary>
	/// <remarks>
	/// Adheres to the Open/Closed Principle (OCP) by enabling new thing sources to be registered
	/// without modifying the dispatcher or <see cref="QuerySearch"/>.
	/// </remarks>
	public class ThingSourceDispatcher
	{
		private static ThingSourceDispatcher _instance;

		/// <summary>
		/// Gets the singleton instance of <see cref="ThingSourceDispatcher"/>.
		/// </summary>
		public static ThingSourceDispatcher Instance => _instance ??= CreateDefault();

		private readonly List<IThingSourceProvider> _providers = new();

		/// <summary>
		/// Gets the list of currently registered thing source providers.
		/// </summary>
		public IReadOnlyList<IThingSourceProvider> Providers => _providers;

		/// <summary>
		/// Creates the default dispatcher configured with all standard providers.
		/// </summary>
		private static ThingSourceDispatcher CreateDefault()
		{
			ThingSourceDispatcher dispatcher = new();
			dispatcher.RegisterProvider(new AllThingsSourceProvider());
			dispatcher.RegisterProvider(new PawnSourceProvider());
			dispatcher.RegisterProvider(new BuildingSourceProvider());
			dispatcher.RegisterProvider(new PlantSourceProvider());
			dispatcher.RegisterProvider(new ItemJunkSourceProvider());
			dispatcher.RegisterProvider(new NaturalSourceProvider());
			dispatcher.RegisterProvider(new InventorySourceProvider());
			dispatcher.RegisterProvider(new SpecialListSourceProvider());
			return dispatcher;
		}

		/// <summary>
		/// Registers a new thing source provider strategy.
		/// </summary>
		/// <param name="provider">The provider instance to register.</param>
		public void RegisterProvider(IThingSourceProvider provider)
		{
			if (provider != null && !_providers.Contains(provider))
			{
				_providers.Add(provider);
			}
		}

		/// <summary>
		/// Removes a previously registered thing source provider strategy.
		/// </summary>
		/// <param name="provider">The provider instance to unregister.</param>
		public void UnregisterProvider(IThingSourceProvider provider)
		{
			if (provider != null)
			{
				_providers.Remove(provider);
			}
		}

		/// <summary>
		/// Gathers all candidate things on the specified map matching the given list type.
		/// </summary>
		/// <param name="map">The map to search.</param>
		/// <param name="listType">The active search list type.</param>
		/// <param name="outList">Destination list for candidates.</param>
		/// <param name="isGodMode">Whether god mode is active.</param>
		/// <remarks>
		/// <para>
		/// Time Complexity: O(Sum(K_i)) where K_i is the count of items in the targeted listerThings groups.
		/// </para>
		/// <para>
		/// Space Complexity: O(1) auxiliary allocations beyond the result buffer <paramref name="outList"/>.
		/// </para>
		/// </remarks>
		public void GatherCandidates(Map map, SearchListType listType, List<Thing> outList, bool isGodMode)
		{
			for (int i = 0; i < _providers.Count; i++)
			{
				var provider = _providers[i];
				if (provider.IsApplicable(listType))
				{
					provider.GatherThings(map, listType, outList, isGodMode);
				}
			}
		}
	}
}
