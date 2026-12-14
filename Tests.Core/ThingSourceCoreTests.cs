using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TD_Find_Lib.Core.Tests
{
	[TestClass]
	public class ThingSourceCoreTests
	{
		private sealed class MockThing
		{
			public int Id { get; init; }
			public bool Fogged { get; init; }
		}

		private sealed class MockSourceProvider : ISourceProviderCore<object, MockThing>
		{
			public SearchListType TargetType { get; set; } = SearchListType.Selectable;
			public bool ApplicableResult { get; set; } = true;
			public bool GatherThingsCalled { get; private set; }
			public SearchListType LastPassedListType { get; private set; }

			public bool IsApplicable(SearchListType listType) => ApplicableResult && listType == TargetType;

			public void GatherThings(object map, SearchListType listType, List<MockThing> outList, bool isGodMode)
			{
				GatherThingsCalled = true;
				LastPassedListType = listType;
			}
		}

		[TestMethod]
		public void ThingSourcePolicies_AllProviders_EvaluateFlagsCorrectly()
		{
			// AllThings
			Assert.IsTrue(ThingSourcePolicies.IsAllThingsApplicable(SearchListType.All));
			Assert.IsTrue(ThingSourcePolicies.IsAllThingsApplicable(SearchListType.Selectable));
			Assert.IsTrue(ThingSourcePolicies.IsAllThingsApplicable(SearchListType.All | SearchListType.Everyone));
			Assert.IsFalse(ThingSourcePolicies.IsAllThingsApplicable(SearchListType.Everyone));

			// Pawn
			Assert.IsTrue(ThingSourcePolicies.IsPawnApplicable(SearchListType.Everyone));
			Assert.IsTrue(ThingSourcePolicies.IsPawnApplicable(SearchListType.Everyone | SearchListType.Items));
			Assert.IsFalse(ThingSourcePolicies.IsPawnApplicable(SearchListType.Everyone | SearchListType.All));
			Assert.IsFalse(ThingSourcePolicies.IsPawnApplicable(SearchListType.Everyone | SearchListType.Selectable));

			// Building
			Assert.IsTrue(ThingSourcePolicies.IsBuildingApplicable(SearchListType.Buildings));
			Assert.IsFalse(ThingSourcePolicies.IsBuildingApplicable(SearchListType.Buildings | SearchListType.All));
			Assert.IsFalse(ThingSourcePolicies.IsBuildingApplicable(SearchListType.Buildings | SearchListType.Selectable));

			// Plant
			Assert.IsTrue(ThingSourcePolicies.IsPlantApplicable(SearchListType.Plants));
			Assert.IsFalse(ThingSourcePolicies.IsPlantApplicable(SearchListType.Plants | SearchListType.All));

			// ItemJunk
			Assert.IsTrue(ThingSourcePolicies.IsItemJunkApplicable(SearchListType.Items));
			Assert.IsTrue(ThingSourcePolicies.IsItemJunkApplicable(SearchListType.Junk));
			Assert.IsTrue(ThingSourcePolicies.IsItemJunkApplicable(SearchListType.Items | SearchListType.Junk));
			Assert.IsFalse(ThingSourcePolicies.IsItemJunkApplicable(SearchListType.Items | SearchListType.Selectable));

			// Natural
			Assert.IsTrue(ThingSourcePolicies.IsNaturalApplicable(SearchListType.Natural));
			Assert.IsFalse(ThingSourcePolicies.IsNaturalApplicable(SearchListType.Natural | SearchListType.All));

			// Inventory
			Assert.IsTrue(ThingSourcePolicies.IsInventoryApplicable(SearchListType.Inventory));
			Assert.IsTrue(ThingSourcePolicies.IsInventoryApplicable(SearchListType.All));
			Assert.IsTrue(ThingSourcePolicies.IsInventoryApplicable(SearchListType.Selectable));
			Assert.IsFalse(ThingSourcePolicies.IsInventoryApplicable(SearchListType.Everyone));

			// SpecialList
			Assert.IsTrue(ThingSourcePolicies.IsSpecialListApplicable(SearchListType.Haulables));
			Assert.IsTrue(ThingSourcePolicies.IsSpecialListApplicable(SearchListType.Mergables));
			Assert.IsTrue(ThingSourcePolicies.IsSpecialListApplicable(SearchListType.FilthInHomeArea));
			Assert.IsFalse(ThingSourcePolicies.IsSpecialListApplicable(SearchListType.Items));
		}

		[TestMethod]
		public void SourceDispatcherCore_RegisterAndUnregister_IsIdempotentAndNullSafe()
		{
			SourceDispatcherCore<MockSourceProvider, object, MockThing> dispatcher = new();
			MockSourceProvider custom = new();

			dispatcher.RegisterProvider(custom);
			Assert.AreEqual(1, dispatcher.Providers.Count);

			dispatcher.RegisterProvider(custom);
			Assert.AreEqual(1, dispatcher.Providers.Count);

			dispatcher.RegisterProvider(null);
			Assert.AreEqual(1, dispatcher.Providers.Count);

			dispatcher.UnregisterProvider(custom);
			Assert.AreEqual(0, dispatcher.Providers.Count);

			dispatcher.UnregisterProvider(null);
			dispatcher.UnregisterProvider(custom);
			Assert.AreEqual(0, dispatcher.Providers.Count);
		}

		[TestMethod]
		public void SourceDispatcherCore_GatherCandidates_DispatchesOnlyToApplicableProviders()
		{
			SourceDispatcherCore<MockSourceProvider, object, MockThing> dispatcher = new();
			MockSourceProvider buildings = new() { TargetType = SearchListType.Buildings };
			MockSourceProvider plants = new() { TargetType = SearchListType.Plants };

			dispatcher.RegisterProvider(buildings);
			dispatcher.RegisterProvider(plants);

			List<MockThing> outList = new();
			dispatcher.GatherCandidates(null, SearchListType.Buildings, outList, false);

			Assert.IsTrue(buildings.GatherThingsCalled);
			Assert.AreEqual(SearchListType.Buildings, buildings.LastPassedListType);
			Assert.IsFalse(plants.GatherThingsCalled);
		}

		[TestMethod]
		public void GatherFilterCore_AppendFiltered_HandlesFogGodModeAndNullFogContext()
		{
			MockThing visible = new() { Id = 1, Fogged = false };
			MockThing fogged = new() { Id = 2, Fogged = true };
			List<MockThing> source = new() { visible, fogged };
			List<MockThing> target = new();

			// Missing fog context when not godMode -> yields nothing safely
			GatherFilterCore.AppendFiltered(source, target, isGodMode: false, hasFogContext: false, isFogged: null);
			Assert.AreEqual(0, target.Count);

			// Normal mode filters fogged items
			GatherFilterCore.AppendFiltered(source, target, isGodMode: false, hasFogContext: true, isFogged: t => t.Fogged);
			Assert.AreEqual(1, target.Count);
			Assert.AreSame(visible, target[0]);

			// GodMode bypasses fog filter and applies extraFilter
			target.Clear();
			GatherFilterCore.AppendFiltered(source, target, isGodMode: true, hasFogContext: false, isFogged: null, extraFilter: t => t.Id == 2);
			Assert.AreEqual(1, target.Count);
			Assert.AreSame(fogged, target[0]);

			// IEnumerable overload
			target.Clear();
			GatherFilterCore.AppendFiltered(source.AsEnumerable(), target, isGodMode: false, hasFogContext: true, isFogged: t => t.Fogged);
			Assert.AreEqual(1, target.Count);

			// Context-passing zero-closure overload
			target.Clear();
			object fogCtx = new();
			GatherFilterCore.AppendFiltered(source, target, isGodMode: false, hasFogContext: true, fogContext: fogCtx, isFogged: static (t, _) => t.Fogged);
			Assert.AreEqual(1, target.Count);
			Assert.AreSame(visible, target[0]);
		}

		[TestMethod]
		public void SourceDispatcherCore_CopyOnWrite_IsThreadSafeUnderConcurrentRegistrationAndDispatch()
		{
			SourceDispatcherCore<MockSourceProvider, object, MockThing> dispatcher = new();
			MockSourceProvider persistent = new() { TargetType = SearchListType.Buildings };
			dispatcher.RegisterProvider(persistent);

			Parallel.For(0, 64, i =>
			{
				if (i % 2 == 0)
				{
					MockSourceProvider temp = new() { TargetType = SearchListType.Plants };
					dispatcher.RegisterProvider(temp);
					dispatcher.UnregisterProvider(temp);
				}
				else
				{
					List<MockThing> outList = new();
					dispatcher.GatherCandidates(null, SearchListType.Buildings, outList, isGodMode: false);
					Assert.IsTrue(dispatcher.Providers.Count >= 1);
				}
			});

			Assert.IsTrue(persistent.GatherThingsCalled);
		}
	}
}
