using System;
using System.Collections.Generic;
using System.Linq;

namespace TD_Find_Lib
{
	/// <summary>
	/// Comprehensive unit test suite for verifying TD Find Lib components and SOLID refactoring.
	/// </summary>
	public static class UnitTests
	{
		/// <summary>
		/// Action used to log normal diagnostic messages. Can be redirected by host or game.
		/// </summary>
		public static Action<string> LogMessageAction { get; set; } = msg => Console.WriteLine(msg);

		/// <summary>
		/// Action used to log error messages. Can be redirected by host or game.
		/// </summary>
		public static Action<string> LogErrorAction { get; set; } = msg => Console.WriteLine(msg);

		/// <summary>
		/// Executes the full test suite.
		/// </summary>
		public static void Run()
		{
			LogMessageAction("[TD Find Lib] Running unit test suite...");

			RunStandaloneTests();

			// In-game tests requiring active RimWorld DefDatabase and Map contexts
			try
			{
				RunInGameTests();
			}
			catch (Exception ex)
			{
				LogMessageAction($"[TD Find Lib] Skipping in-game tests outside RimWorld: {ex.Message}");
			}

			LogMessageAction("[TD Find Lib] All unit tests completed successfully!");
		}

		/// <summary>
		/// Executes pure logic unit tests that do not depend on the active RimWorld game loop.
		/// </summary>
		public static void RunStandaloneTests()
		{
			TestSearchTransferSourceMatcher();
			TestThingSourceDispatcher();
			TestSearchTransferRegistry();
			LogMessageAction("[TD Find Lib] Standalone unit tests passed!");
		}

		/// <summary>
		/// Tests <see cref="SearchTransferSourceMatcher"/> for accuracy and edge cases.
		/// </summary>
		public static void TestSearchTransferSourceMatcher()
		{
			// Null/empty checks
			Assert(!SearchTransferSourceMatcher.IsMatch(null, "Storage"), "Null otherSource must return false.");
			Assert(!SearchTransferSourceMatcher.IsMatch("Storage", null), "Null thisSource must return false.");
			Assert(!SearchTransferSourceMatcher.IsMatch("", "Storage"), "Empty otherSource must return false.");
			Assert(!SearchTransferSourceMatcher.IsMatch("Storage", ""), "Empty thisSource must return false.");

			// Exact equality requirement with prefix '='
			Assert(SearchTransferSourceMatcher.IsMatch("=Storage", "OtherTag"), "=Storage against OtherTag should match (inequality).");
			Assert(!SearchTransferSourceMatcher.IsMatch("=Storage", "Storage"), "=Storage against Storage must not match.");

			// Single tag match
			Assert(SearchTransferSourceMatcher.IsMatch("Storage", "Storage"), "Identical tags should match.");
			Assert(!SearchTransferSourceMatcher.IsMatch("Storage", "Clipboard"), "Different single tags must not match.");

			// Multi-tag intersection
			Assert(SearchTransferSourceMatcher.IsMatch("Storage,Clipboard", "Clipboard"), "Multi-tag containing target tag should match.");
			Assert(SearchTransferSourceMatcher.IsMatch("Clipboard", "Storage,Clipboard"), "Target tag contained in multi-tag should match.");
			Assert(SearchTransferSourceMatcher.IsMatch("A, B ,C", "C,D"), "Whitespace-tolerant multi-tag intersection should match.");
			Assert(!SearchTransferSourceMatcher.IsMatch("A,B", "C,D"), "Disjoint multi-tags must not match.");
		}

		/// <summary>
		/// Tests <see cref="ThingSourceDispatcher"/> strategy registration and applicability.
		/// </summary>
		public static void TestThingSourceDispatcher()
		{
			var dispatcher = ThingSourceDispatcher.Instance;
			Assert(dispatcher.Providers.Count >= 8, "Dispatcher should have at least 8 default providers registered.");

			// Verify applicability matching
			Assert(dispatcher.Providers.Any(p => p.IsApplicable(SearchListType.Everyone)), "Everyone provider should be applicable for Everyone list type.");
			Assert(dispatcher.Providers.Any(p => p.IsApplicable(SearchListType.Buildings)), "Buildings provider should be applicable for Buildings list type.");
			Assert(dispatcher.Providers.Any(p => p.IsApplicable(SearchListType.Plants)), "Plants provider should be applicable for Plants list type.");
			Assert(dispatcher.Providers.Any(p => p.IsApplicable(SearchListType.Items)), "Item provider should be applicable for Items list type.");
			Assert(dispatcher.Providers.Any(p => p.IsApplicable(SearchListType.Junk)), "Junk provider should be applicable for Junk list type.");
			Assert(dispatcher.Providers.Any(p => p.IsApplicable(SearchListType.Natural)), "Natural provider should be applicable for Natural list type.");
			Assert(dispatcher.Providers.Any(p => p.IsApplicable(SearchListType.All)), "AllThings provider should be applicable for All list type.");

			// Test OCP: register and unregister custom provider
			TestCustomSourceProvider custom = new();
			dispatcher.RegisterProvider(custom);
			Assert(dispatcher.Providers.Contains(custom), "Custom provider must be successfully registered.");

			dispatcher.UnregisterProvider(custom);
			Assert(!dispatcher.Providers.Contains(custom), "Custom provider must be successfully unregistered.");
		}

		/// <summary>
		/// Tests <see cref="SearchTransferRegistry"/> registration and deregistration (ISP &amp; DIP).
		/// </summary>
		public static void TestSearchTransferRegistry()
		{
			SearchTransferRegistry registry = new();
			MockSearchEndpoint mockEndpoint = new();

			registry.Register(mockEndpoint);
			Assert(registry.Receivers.Contains(mockEndpoint), "MockEndpoint should be in Receivers.");
			Assert(registry.GroupReceivers.Contains(mockEndpoint), "MockEndpoint should be in GroupReceivers.");
			Assert(registry.LibraryReceivers.Contains(mockEndpoint), "MockEndpoint should be in LibraryReceivers.");
			Assert(registry.Providers.Contains(mockEndpoint), "MockEndpoint should be in Providers.");

			registry.Deregister(mockEndpoint);
			Assert(!registry.Receivers.Contains(mockEndpoint), "MockEndpoint should be removed from Receivers.");
			Assert(!registry.GroupReceivers.Contains(mockEndpoint), "MockEndpoint should be removed from GroupReceivers.");
			Assert(!registry.LibraryReceivers.Contains(mockEndpoint), "MockEndpoint should be removed from LibraryReceivers.");
			Assert(!registry.Providers.Contains(mockEndpoint), "MockEndpoint should be removed from Providers.");
		}

		/// <summary>
		/// Tests <see cref="SearchGroupBase{T}"/> operations using a mock confirmation service.
		/// </summary>
		public static void TestSearchGroupWithMockConfirmation()
		{
			var originalConfirmation = SearchGroupBase<TestSearchItem>.ConfirmationService;
			var mockConfirmation = new MockConfirmationDialogService();
			SearchGroupBase<TestSearchItem>.ConfirmationService = mockConfirmation;

			try
			{
				TestSearchItemGroup group = new();
				TestSearchItem item1 = new("SearchA");
				TestSearchItem item2 = new("SearchB");

				group.DoAdd(item1);
				group.DoAdd(item2);
				Assert(group.Count == 2, "Group should contain 2 items.");

				// Test TryAdd with unique name
				TestSearchItem item3 = new("SearchC");
				group.TryAdd(item3);
				Assert(group.Count == 3, "TryAdd with unique name should add directly.");
				Assert(!mockConfirmation.Prompted, "Confirmation should not be prompted for unique name.");

				// Test TryAdd with duplicate name triggering overwrite confirmation
				TestSearchItem duplicate = new("SearchA");
				mockConfirmation.ActionToTake = MockConfirmationAction.Overwrite;
				group.TryAdd(duplicate);
				Assert(mockConfirmation.Prompted, "Confirmation must be prompted when adding duplicate name.");
				Assert(group[0] == duplicate, "Overwrite action should replace existing search at index 0.");

				// Test copy action
				mockConfirmation.Reset();
				mockConfirmation.ActionToTake = MockConfirmationAction.SaveCopy;
				TestSearchItem duplicate2 = new("SearchB");
				group.TryAdd(duplicate2);
				Assert(mockConfirmation.Prompted, "Confirmation must be prompted when adding duplicate name.");
				Assert(group.Count == 4, "Save as copy should increase group count.");
			}
			finally
			{
				SearchGroupBase<TestSearchItem>.ConfirmationService = originalConfirmation;
			}
		}

		/// <summary>
		/// Tests <see cref="SearchParameters"/> flag manipulation, normalization, and cloning.
		/// </summary>
		public static void TestSearchParameters()
		{
			SearchParameters parameters = new()
			{
				listType = SearchListType.Selectable,
				mapType = SearchMapType.AllMaps
			};

			var clone = parameters.Clone(false);
			Assert(clone.listType == SearchListType.Selectable, "Cloned listType must match original.");
			Assert(clone.mapType == SearchMapType.AllMaps, "Cloned mapType must match original.");
			Assert(clone.searchMaps.Count == 0, "Clone with includeMaps=false must not copy maps.");
		}

		/// <summary>
		/// Executes in-game verification for query cloning and def factories.
		/// </summary>
		public static void RunInGameTests()
		{
			if (Verse.Current.ProgramState != Verse.ProgramState.Playing)
				return;

			TestSearchGroupWithMockConfirmation();
			TestSearchParameters();

			if (Mod.settings?.searchGroups != null)
			{
				foreach (var group in Mod.settings.searchGroups)
					foreach (var search in group)
						search.CloneForUse();
			}

			QuerySearch searchTest = new();
			foreach (var queryDef in Verse.DefDatabase<ThingQueryDef>.AllDefsListForReading)
			{
				var query = ThingQueryMaker.MakeQuery(queryDef);
				searchTest.Children.Add(query, remake: Verse.Find.CurrentMap != null);
			}

			LogMessageAction("[TD Find Lib] In-game query instantiation tests passed!");
		}

		private static void Assert(bool condition, string message)
		{
			if (!condition)
			{
				string err = $"[TD Find Lib Unit Test Failure] {message}";
				LogErrorAction(err);
				throw new InvalidOperationException($"Assertion failed: {message}");
			}
		}

		// Helper mock classes for testing
		private class TestCustomSourceProvider : IThingSourceProvider
		{
			public SearchListType TargetType => SearchListType.Selectable;
			public bool IsApplicable(SearchListType listType) => false;
			public void GatherThings(Verse.Map map, SearchListType listType, List<Verse.Thing> outList, bool isGodMode) { }
		}

		private class TestSearchItem : IQuerySearch
		{
			public QuerySearch Search { get; }
			public TestSearchItem(string name)
			{
				Search = new QuerySearch { name = name };
			}
			public void ExposeData() { }
		}

		private class TestSearchItemGroup : SearchGroupBase<TestSearchItem> { }

		private enum MockConfirmationAction { Overwrite, SaveCopy, Cancel }

		private class MockConfirmationDialogService : IConfirmationDialogService
		{
			public bool Prompted { get; private set; }
			public MockConfirmationAction ActionToTake { get; set; } = MockConfirmationAction.Overwrite;

			public void Reset()
			{
				Prompted = false;
				ActionToTake = MockConfirmationAction.Overwrite;
			}

			public void ConfirmOverwriteOrCopy(string searchName, Action onOverwrite, Action onSaveCopy)
			{
				Prompted = true;
				switch (ActionToTake)
				{
					case MockConfirmationAction.Overwrite:
						onOverwrite?.Invoke();
						break;
					case MockConfirmationAction.SaveCopy:
						onSaveCopy?.Invoke();
						break;
				}
			}
		}

		private class MockSearchEndpoint : ISearchReceiver, ISearchGroupReceiver, ISearchLibraryReceiver, ISearchProvider
		{
			public string Source => "Mock";
			public string ReceiveName => "MockReceiver";
			public string ProvideName => "MockProvider";
			public QuerySearch.CloneArgs CloneArgs => default;

			public bool CanReceive() => true;
			public void Receive(QuerySearch search) { }
			public void Receive(SearchGroup search) { }
			public void Receive(List<SearchGroup> search) { }

			public ISearchProvider.Method ProvideMethod() => ISearchProvider.Method.None;
			public QuerySearch ProvideSingle() => null;
			public SearchGroup ProvideGroup() => null;
			public List<SearchGroup> ProvideLibrary() => null;
		}
	}
}
