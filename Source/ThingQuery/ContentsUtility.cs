using System;
using System.Collections.Generic;
using Verse;
using RimWorld;

namespace TD_Find_Lib
{
	/// <summary>
	/// Thread-safe utility methods for inspecting known container contents and in-game available options
	/// while respecting Fog-of-War and container privacy rules.
	/// </summary>
	public static class ContentsUtility
	{
		private const int MaxPooledLists = 8;

		[ThreadStatic]
		private static Stack<List<Thing>> s_thingListPool;

		private static List<Thing> RentThingList()
		{
			Stack<List<Thing>> pool = s_thingListPool;
			if (pool != null && pool.Count > 0)
				return pool.Pop();
			return new List<Thing>();
		}

		private static void ReturnThingList(List<Thing> list)
		{
			list.Clear();
			s_thingListPool ??= new Stack<List<Thing>>();
			if (s_thingListPool.Count < MaxPooledLists)
				s_thingListPool.Push(list);
		}

		public static bool IsValidHolder(this IThingHolder holder)
			=> holder.IsEnclosingContainer() && !(holder is MinifiedThing);

		// or godmode.
		public static bool CanPeekInventory(this IThingHolder holder) =>
			holder is Building_Casket c ? c.contentsKnown :
			true;

		/// <summary>
		/// Recursively gathers all known things inside the specified container, excluding corpses and minified things.
		/// Thread-safe and re-entrant via thread-local pooled buffers with single-pass indexing.
		/// </summary>
		/// <param name="holder">The container holder to inspect.</param>
		/// <param name="outThings">The output list receiving discovered items.</param>
		public static void AddAllKnownThingsInside(IThingHolder holder, List<Thing> outThings)
		{
			List<Thing> scratch = RentThingList();
			try
			{
				// outThings would get cleared inside so can't be added to directly
				ThingOwnerUtility.GetAllThingsRecursively(holder, scratch, true, DebugSettings.godMode ? null : CanPeekInventory);
				int count = scratch.Count;
				for (int i = 0; i < count; i++)
				{
					Thing thing = scratch[i];
					IThingHolder parentHolder = thing.ParentHolder;

					if (parentHolder is not Corpse && parentHolder is not MinifiedThing)
					{
						outThings.Add(thing);
					}
				}
			}
			finally
			{
				ReturnThingList(scratch);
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

		public static HashSet<T> AvailableInGame<T>(Func<Thing, IEnumerable<T>> availableOptionsGetter)
		{
			HashSet<T> ret = new();
			List<Thing> scratch = RentThingList();
			try
			{
				foreach (Map map in Find.Maps)
				{
					ThingOwnerUtility.GetAllThingsRecursively(map, scratch, true, h => CanPeekMap(map, h));
					int count = scratch.Count;
					for (int i = 0; i < count; i++)
					{
						Thing t = scratch[i];
						if (!CanPeekMap(map, t))
							continue;

						if (availableOptionsGetter(t) is IEnumerable<T> objs)
						{
							foreach (T o in objs)
								ret.Add(o);
						}
					}
				}
			}
			finally
			{
				ReturnThingList(scratch);
			}
			return ret;
		}

		public static HashSet<T> AvailableInGame<T>(Func<Thing, T> availableOptionGetter)
		{
			HashSet<T> ret = new();
			List<Thing> scratch = RentThingList();
			try
			{
				foreach (Map map in Find.Maps)
				{
					ThingOwnerUtility.GetAllThingsRecursively(map, scratch, true, h => CanPeekMap(map, h));
					int count = scratch.Count;
					for (int i = 0; i < count; i++)
					{
						Thing t = scratch[i];
						if (!CanPeekMap(map, t))
							continue;

						if (availableOptionGetter(t) is T o)
							ret.Add(o);
					}
				}
			}
			finally
			{
				ReturnThingList(scratch);
			}
			return ret;
		}
	}
}
