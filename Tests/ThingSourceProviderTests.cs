using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Verse;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying all concrete implementations of <see cref="IThingSourceProvider"/>.
	/// Evaluates <see cref="ISourceProviderCore{TMap, TItem}.TargetType"/> and <see cref="ISourceProviderCore{TMap, TItem}.IsApplicable(SearchListType)"/>
	/// across comprehensive bitwise flag combinations.
	/// </summary>
	[TestClass]
	public class ThingSourceProviderTests
	{
		/// <summary>
		/// Verifies applicability rules for <see cref="AllThingsSourceProvider"/>.
		/// </summary>
		[TestMethod]
		public void AllThingsSourceProvider_Applicability_EvaluatesCorrectly()
		{
			AllThingsSourceProvider provider = new();

			Assert.AreEqual(SearchListType.All | SearchListType.Selectable, provider.TargetType);
			Assert.IsTrue(provider.IsApplicable(SearchListType.All));
			Assert.IsTrue(provider.IsApplicable(SearchListType.Selectable));
			Assert.IsTrue(provider.IsApplicable(SearchListType.All | SearchListType.Everyone));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Everyone));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Buildings));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Plants));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Items));
		}

		/// <summary>
		/// Verifies applicability rules for <see cref="PawnSourceProvider"/>.
		/// Excludes when broad All or Selectable scopes are active.
		/// </summary>
		[TestMethod]
		public void PawnSourceProvider_Applicability_EvaluatesCorrectly()
		{
			PawnSourceProvider provider = new();

			Assert.AreEqual(SearchListType.Everyone, provider.TargetType);
			Assert.IsTrue(provider.IsApplicable(SearchListType.Everyone));
			Assert.IsTrue(provider.IsApplicable(SearchListType.Everyone | SearchListType.Items));

			// When All or Selectable is included, broad provider handles it
			Assert.IsFalse(provider.IsApplicable(SearchListType.Everyone | SearchListType.All));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Everyone | SearchListType.Selectable));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Buildings));
		}

		/// <summary>
		/// Verifies applicability rules for <see cref="BuildingSourceProvider"/>.
		/// </summary>
		[TestMethod]
		public void BuildingSourceProvider_Applicability_EvaluatesCorrectly()
		{
			BuildingSourceProvider provider = new();

			Assert.AreEqual(SearchListType.Buildings, provider.TargetType);
			Assert.IsTrue(provider.IsApplicable(SearchListType.Buildings));
			Assert.IsTrue(provider.IsApplicable(SearchListType.Buildings | SearchListType.Plants));

			Assert.IsFalse(provider.IsApplicable(SearchListType.Buildings | SearchListType.All));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Buildings | SearchListType.Selectable));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Plants));
		}

		/// <summary>
		/// Verifies applicability rules for <see cref="PlantSourceProvider"/>.
		/// </summary>
		[TestMethod]
		public void PlantSourceProvider_Applicability_EvaluatesCorrectly()
		{
			PlantSourceProvider provider = new();

			Assert.AreEqual(SearchListType.Plants, provider.TargetType);
			Assert.IsTrue(provider.IsApplicable(SearchListType.Plants));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Plants | SearchListType.All));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Plants | SearchListType.Selectable));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Everyone));
		}

		/// <summary>
		/// Verifies applicability rules for <see cref="ItemJunkSourceProvider"/>.
		/// Handles both Items and Junk distinct and combined modes.
		/// </summary>
		[TestMethod]
		public void ItemJunkSourceProvider_Applicability_EvaluatesCorrectly()
		{
			ItemJunkSourceProvider provider = new();

			Assert.AreEqual(SearchListType.Items | SearchListType.Junk, provider.TargetType);
			Assert.IsTrue(provider.IsApplicable(SearchListType.Items));
			Assert.IsTrue(provider.IsApplicable(SearchListType.Junk));
			Assert.IsTrue(provider.IsApplicable(SearchListType.Items | SearchListType.Junk));

			Assert.IsFalse(provider.IsApplicable(SearchListType.Items | SearchListType.All));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Items | SearchListType.Selectable));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Natural));
		}

		/// <summary>
		/// Verifies applicability rules for <see cref="NaturalSourceProvider"/>.
		/// </summary>
		[TestMethod]
		public void NaturalSourceProvider_Applicability_EvaluatesCorrectly()
		{
			NaturalSourceProvider provider = new();

			Assert.AreEqual(SearchListType.Natural, provider.TargetType);
			Assert.IsTrue(provider.IsApplicable(SearchListType.Natural));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Natural | SearchListType.All));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Natural | SearchListType.Selectable));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Everyone));
		}

		/// <summary>
		/// Verifies applicability rules for <see cref="InventorySourceProvider"/>.
		/// Runs under explicit Inventory as well as broad All / Selectable searches.
		/// </summary>
		[TestMethod]
		public void InventorySourceProvider_Applicability_EvaluatesCorrectly()
		{
			InventorySourceProvider provider = new();

			Assert.AreEqual(SearchListType.Inventory, provider.TargetType);
			Assert.IsTrue(provider.IsApplicable(SearchListType.Inventory));
			Assert.IsTrue(provider.IsApplicable(SearchListType.All));
			Assert.IsTrue(provider.IsApplicable(SearchListType.Selectable));
			Assert.IsTrue(provider.IsApplicable(SearchListType.Inventory | SearchListType.Everyone));

			Assert.IsFalse(provider.IsApplicable(SearchListType.Everyone));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Buildings));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Plants));
		}

		/// <summary>
		/// Verifies applicability rules for <see cref="SpecialListSourceProvider"/>.
		/// Covers Haulables, Mergables, and FilthInHomeArea flags.
		/// </summary>
		[TestMethod]
		public void SpecialListSourceProvider_Applicability_EvaluatesCorrectly()
		{
			SpecialListSourceProvider provider = new();

			Assert.AreEqual(SearchListType.Haulables | SearchListType.Mergables | SearchListType.FilthInHomeArea, provider.TargetType);
			Assert.IsTrue(provider.IsApplicable(SearchListType.Haulables));
			Assert.IsTrue(provider.IsApplicable(SearchListType.Mergables));
			Assert.IsTrue(provider.IsApplicable(SearchListType.FilthInHomeArea));
			Assert.IsTrue(provider.IsApplicable(SearchListType.Haulables | SearchListType.Mergables));

			Assert.IsFalse(provider.IsApplicable(SearchListType.Everyone));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Items));
			Assert.IsFalse(provider.IsApplicable(SearchListType.Selectable));
		}

		/// <summary>
		/// Verifies that all standard <see cref="IThingSourceProvider"/> implementations safely ignore a null <see cref="Map"/>.
		/// </summary>
		[TestMethod]
		public void Providers_NullMap_DoNotThrow()
		{
			AssertProvidersSafeForMap(null);
		}

		/// <summary>
		/// Verifies that all standard <see cref="IThingSourceProvider"/> implementations safely ignore an uninitialized or disposed <see cref="Map"/> with null listers.
		/// </summary>
		[TestMethod]
		public void Providers_UninitializedMapWithNullListers_DoNotThrow()
		{
			Map uninitializedMap = (Map)RuntimeHelpers.GetUninitializedObject(typeof(Map));
			AssertProvidersSafeForMap(uninitializedMap);
		}

		/// <summary>
		/// Verifies that <see cref="ThingSourceGatherUtility.AppendFiltered(List{Thing}, List{Thing}, Map, bool, System.Predicate{Thing})"/> safely returns when map or fogGrid is null in non-god mode.
		/// </summary>
		[TestMethod]
		public void ThingSourceGatherUtility_AppendFiltered_NullMapOrFogGrid_DoesNotThrow()
		{
			List<Thing> source = new() { new Thing { thingIDNumber = 1 } };
			List<Thing> target = new();
			Map uninitializedMap = (Map)RuntimeHelpers.GetUninitializedObject(typeof(Map));

			ThingSourceGatherUtility.AppendFiltered(source, target, null, isGodMode: false);
			Assert.AreEqual(0, target.Count);

			ThingSourceGatherUtility.AppendFiltered(source, target, uninitializedMap, isGodMode: false);
			Assert.AreEqual(0, target.Count);

			IEnumerable<Thing> enumerableSource = source;
			ThingSourceGatherUtility.AppendFiltered(enumerableSource, target, null, isGodMode: false);
			ThingSourceGatherUtility.AppendFiltered(enumerableSource, target, uninitializedMap, isGodMode: false);
			Assert.AreEqual(0, target.Count);
		}

		private static void AssertProvidersSafeForMap(Map map)
		{
			List<Thing> outList = new();
			SearchListType[] listTypes =
			{
				SearchListType.All,
				SearchListType.Selectable,
				SearchListType.Everyone,
				SearchListType.Buildings,
				SearchListType.Plants,
				SearchListType.Items,
				SearchListType.Junk,
				SearchListType.Items | SearchListType.Junk,
				SearchListType.Natural,
				SearchListType.Inventory,
				SearchListType.Haulables | SearchListType.Mergables | SearchListType.FilthInHomeArea
			};

			foreach (IThingSourceProvider provider in ThingSourceDispatcher.Instance.Providers)
			{
				foreach (SearchListType listType in listTypes)
				{
					if (provider.IsApplicable(listType))
					{
						provider.GatherThings(map, listType, outList, isGodMode: false);
						provider.GatherThings(map, listType, outList, isGodMode: true);
					}
				}
			}

			Assert.AreEqual(0, outList.Count, "Invalid or uninitialized maps should yield no candidates.");
		}
	}
}
