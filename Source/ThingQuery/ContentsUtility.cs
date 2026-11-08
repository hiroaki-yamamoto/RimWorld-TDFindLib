using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Verse;
using RimWorld;
using UnityEngine;

namespace TD_Find_Lib
{
	[StaticConstructorOnStartup]
	public static class ContentsUtility
	{
		public static bool IsValidHolder(this IThingHolder holder)
			=> holder.IsEnclosingContainer() && !(holder is MinifiedThing);


		// or godmode.
		public static bool CanPeekInventory(this IThingHolder holder) =>
			holder is Building_Casket c ? c.contentsKnown :
			true;

		private static List<Thing> _allKnownThingsList = new();

		/// <summary>
		/// Recursively gathers all known things inside the specified container, excluding corpses and minified things.
		/// Performs single-pass indexing to avoid LINQ iterator allocations.
		/// </summary>
		/// <param name="holder">The container holder to inspect.</param>
		/// <param name="outThings">The output list receiving discovered items.</param>
		public static void AddAllKnownThingsInside(IThingHolder holder, List<Thing> outThings)
		{
			// outThings would get cleared inside so can't be added to directly
			ThingOwnerUtility.GetAllThingsRecursively(holder, _allKnownThingsList, true, DebugSettings.godMode ? null : CanPeekInventory);
			int count = _allKnownThingsList.Count;
			for (int i = 0; i < count; i++)
			{
				Thing thing = _allKnownThingsList[i];
				IThingHolder parentHolder = thing.ParentHolder;

				if (parentHolder is not Corpse && parentHolder is not MinifiedThing)
				{
					outThings.Add(thing);
				}
			}
		}

		// I assume you won't ask about fogged things, or tradeships
		public static void AllKnownThingsInside(IThingHolder holder, List<Thing> outThings)
		{
			ThingOwnerUtility.GetAllThingsRecursively(holder, outThings, true, DebugSettings.godMode ? null : CanPeekInventory);
		}

		private static bool CanPeekMap(Map map, object obj)
		{
			// Let's not look at tradeships
			if (obj is TradeShip) return false;

			// After this, godmode can peek in
			if (DebugSettings.godMode) return true;

			// Can't list what you don't know
			if (obj is Building_Casket c && !c.contentsKnown)
				return false;

			// Can't list what you can't see
			if (obj is Thing t && t.Position.Fogged(map))
				return false;

			return true;
		}

		private static IEnumerable<Thing> AllKnownThings(Map map)
		{
			ThingOwnerUtility.GetAllThingsRecursively(map, _allKnownThingsList, true, h => CanPeekMap(map, h));

			_allKnownThingsList.RemoveAll(t => !CanPeekMap(map, t));
			
			return _allKnownThingsList;
		}

		public static HashSet<T> AvailableInGame<T>(Func<Thing, IEnumerable<T>> availableOptionsGetter)
		{
			HashSet<T> ret = new();
			foreach(Map map in Find.Maps)
				foreach (Thing t in AllKnownThings(map))
					if(availableOptionsGetter(t) is IEnumerable<T> objs)
						foreach (T o in objs)
							ret.Add(o);

			_allKnownThingsList.Clear();
			return ret;
		}

		public static HashSet<T> AvailableInGame<T>(Func<Thing, T> availableOptionGetter)
		{
			HashSet<T> ret = new();
			foreach (Map map in Find.Maps)
				foreach (Thing t in AllKnownThings(map))
					if(availableOptionGetter(t) is T o)
						ret.Add(o);

			_allKnownThingsList.Clear();
			return ret;
		}
	}
}
