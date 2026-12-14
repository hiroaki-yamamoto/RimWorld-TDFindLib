using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;

namespace TD_Find_Lib.Core.Tests
{
	[TestClass]
	public class SearchScopeCoreTests
	{
		private sealed class MockMap
		{
			public string Name { get; init; }
		}

		[TestMethod]
		public void SearchScopeRules_FixAddRemoveToggle_EnforcesExclusionsAndFallback()
		{
			Assert.AreEqual(SearchListType.Selectable, SearchScopeRules.FixListType(0));

			// Adding individual category clears All/Selectable
			SearchListType result = SearchScopeRules.AddListType(SearchListType.Selectable, SearchListType.Everyone);
			Assert.AreEqual(SearchListType.Everyone, result);

			// Adding All clears Selectable and individual flags
			result = SearchScopeRules.AddListType(SearchListType.Everyone | SearchListType.Buildings, SearchListType.All);
			Assert.AreEqual(SearchListType.All, result);

			// Removing last flag falls back to Selectable
			result = SearchScopeRules.RemoveListType(SearchListType.All, SearchListType.All);
			Assert.AreEqual(SearchListType.Selectable, result);

			// Toggle on/off
			result = SearchScopeRules.ToggleListType(SearchListType.Everyone, SearchListType.Items);
			Assert.AreEqual(SearchListType.Everyone | SearchListType.Items, result);
			result = SearchScopeRules.ToggleListType(result, SearchListType.Items);
			Assert.AreEqual(SearchListType.Everyone, result);
		}

		[TestMethod]
		public void SearchParametersCore_Clone_IncludeMapsControlsMapCopy()
		{
			MockMap mapA = new() { Name = "ColonyA" };
			SearchParametersCore<MockMap> parameters = new()
			{
				ListType = SearchListType.Buildings,
				MapType = SearchMapType.ChosenMaps
			};
			parameters.AddSearchMap(mapA);

			var withoutMaps = parameters.Clone(includeMaps: false);
			Assert.AreEqual(SearchListType.Buildings, withoutMaps.ListType);
			Assert.AreEqual(SearchMapType.ChosenMaps, withoutMaps.MapType);
			Assert.AreEqual(0, withoutMaps.SearchMaps.Count);

			var withMaps = parameters.Clone(includeMaps: true);
			Assert.AreEqual(1, withMaps.SearchMaps.Count);
			Assert.AreSame(mapA, withMaps.SearchMaps[0]);
		}

		[TestMethod]
		public void SearchParametersCore_SetAndAddMap_IgnoresNullsAndDuplicates()
		{
			MockMap mapA = new() { Name = "ColonyA" };
			SearchParametersCore<MockMap> parameters = new();

			parameters.SetSearchMap(null);
			Assert.AreEqual(0, parameters.SearchMaps.Count);

			parameters.AddSearchMap(null);
			Assert.AreEqual(0, parameters.SearchMaps.Count);

			parameters.SetSearchMaps(new MockMap[] { null, mapA, null });
			Assert.AreEqual(1, parameters.SearchMaps.Count);

			parameters.AddSearchMap(mapA);
			Assert.AreEqual(1, parameters.SearchMaps.Count);
		}

		[TestMethod]
		public void SearchExecutionUtility_ShouldExecuteThisTick_ThrottlesCorrectly()
		{
			bool changed = false;
			int lastTick = 10;

			// Inactive never executes
			Assert.IsFalse(SearchExecutionUtility.ShouldExecuteThisTick(false, true, 20, ref changed, ref lastTick));

			// Same tick without change is throttled
			Assert.IsFalse(SearchExecutionUtility.ShouldExecuteThisTick(true, true, 10, ref changed, ref lastTick));

			// Newer tick executes and updates lastTick
			Assert.IsTrue(SearchExecutionUtility.ShouldExecuteThisTick(true, true, 11, ref changed, ref lastTick));
			Assert.AreEqual(11, lastTick);

			// Same tick WITH changedSinceRemake executes and clears changed flag
			changed = true;
			Assert.IsTrue(SearchExecutionUtility.ShouldExecuteThisTick(true, true, 11, ref changed, ref lastTick));
			Assert.IsFalse(changed);
		}

		[TestMethod]
		public void SearchExecutionUtility_CompareThingSortKeys_OrdersDeterministically()
		{
			// Primary: defHash
			Assert.IsTrue(SearchExecutionUtility.CompareThingSortKeys(1, 0, 10, 10, 2, 0, 0, 0) < 0);

			// Secondary: stuffHash
			Assert.IsTrue(SearchExecutionUtility.CompareThingSortKeys(5, 1, 10, 10, 5, 2, 0, 0) < 0);

			// Tertiary: x + z * 1000
			Assert.IsTrue(SearchExecutionUtility.CompareThingSortKeys(5, 1, 10, 1, 5, 1, 1, 2) < 0);
			Assert.AreEqual(0, SearchExecutionUtility.CompareThingSortKeys(5, 1, 4, 7, 5, 1, 4, 7));
		}
	}
}
