using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying <see cref="SearchGroupBase{T}"/> and <see cref="SearchGroup"/>
	/// operations, duplicate resolution via <see cref="IConfirmationDialogService"/>, and parent notification.
	/// </summary>
	[TestClass]
	public class SearchGroupTests
	{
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

		private enum MockDialogAction { Overwrite, SaveCopy, Cancel }

		private class MockConfirmationDialogService : IConfirmationDialogService
		{
			public bool Prompted { get; private set; }
			public string LastPromptedName { get; private set; }
			public MockDialogAction ActionToTake { get; set; } = MockDialogAction.Overwrite;

			public void Reset()
			{
				Prompted = false;
				LastPromptedName = null;
				ActionToTake = MockDialogAction.Overwrite;
			}

			public void ConfirmOverwriteOrCopy(string searchName, Action onOverwrite, Action onSaveCopy)
			{
				Prompted = true;
				LastPromptedName = searchName;
				switch (ActionToTake)
				{
					case MockDialogAction.Overwrite:
						onOverwrite?.Invoke();
						break;
					case MockDialogAction.SaveCopy:
						onSaveCopy?.Invoke();
						break;
					case MockDialogAction.Cancel:
						// User cancels; do not invoke either callback
						break;
				}
			}
		}

		private class MockSearchStorageParent : ISearchStorageParent
		{
			public int NotifyChangedCallCount { get; private set; }
			public List<SearchGroup> Children { get; } = new();

			public void NotifyChanged()
			{
				NotifyChangedCallCount++;
			}

			public void Add(SearchGroup group, bool refresh = true)
			{
				Children.Add(group);
				if (refresh) NotifyChanged();
			}

			public void ReorderGroup(int from, int to)
			{
				var item = Children[from];
				Children.RemoveAt(from);
				Children.Insert(to, item);
				NotifyChanged();
			}
		}

		private IConfirmationDialogService _savedConfirmationService;
		private MockConfirmationDialogService _mockConfirmation;

		[TestInitialize]
		public void TestInit()
		{
			_savedConfirmationService = SearchGroupBase<TestSearchItem>.ConfirmationService;
			_mockConfirmation = new MockConfirmationDialogService();
			SearchGroupBase<TestSearchItem>.ConfirmationService = _mockConfirmation;
		}

		[TestCleanup]
		public void TestCleanup()
		{
			SearchGroupBase<TestSearchItem>.ConfirmationService = _savedConfirmationService;
		}

		/// <summary>
		/// Verifies that <see cref="SearchGroupBase{T}.DoAdd"/> appends items without confirmation.
		/// </summary>
		[TestMethod]
		public void DoAdd_AppendsItemsDirectly()
		{
			// Arrange
			TestSearchItemGroup group = new();
			TestSearchItem item1 = new("SearchA");
			TestSearchItem item2 = new("SearchB");

			// Act
			group.DoAdd(item1);
			group.DoAdd(item2);

			// Assert
			Assert.AreEqual(2, group.Count);
			Assert.AreEqual("SearchA", group[0].Search.name);
			Assert.AreEqual("SearchB", group[1].Search.name);
			Assert.IsFalse(_mockConfirmation.Prompted);
		}

		/// <summary>
		/// Verifies that <see cref="SearchGroupBase{T}.TryAdd"/> adds directly when the name is unique.
		/// </summary>
		[TestMethod]
		public void TryAdd_UniqueName_AddsWithoutConfirmation()
		{
			// Arrange
			TestSearchItemGroup group = new();
			TestSearchItem item1 = new("SearchA");

			// Act
			group.TryAdd(item1);

			// Assert
			Assert.AreEqual(1, group.Count);
			Assert.IsFalse(_mockConfirmation.Prompted);
		}

		/// <summary>
		/// Verifies that duplicate names prompt confirmation and overwrite the existing entry when chosen.
		/// </summary>
		[TestMethod]
		public void TryAdd_DuplicateName_Overwrite_ReplacesExisting()
		{
			// Arrange
			TestSearchItemGroup group = new();
			TestSearchItem original = new("SearchA");
			TestSearchItem duplicate = new("SearchA");
			group.DoAdd(original);

			_mockConfirmation.ActionToTake = MockDialogAction.Overwrite;

			// Act
			group.TryAdd(duplicate);

			// Assert
			Assert.IsTrue(_mockConfirmation.Prompted);
			Assert.AreEqual("SearchA", _mockConfirmation.LastPromptedName);
			Assert.AreEqual(1, group.Count);
			Assert.AreSame(duplicate, group[0]);
		}

		/// <summary>
		/// Verifies that duplicate names prompt confirmation and save as a copy when chosen.
		/// </summary>
		[TestMethod]
		public void TryAdd_DuplicateName_SaveCopy_InsertsWithSuffix()
		{
			// Arrange
			TestSearchItemGroup group = new();
			TestSearchItem original = new("SearchA");
			TestSearchItem duplicate = new("SearchA");
			group.DoAdd(original);

			_mockConfirmation.ActionToTake = MockDialogAction.SaveCopy;

			// Act
			group.TryAdd(duplicate);

			// Assert
			Assert.IsTrue(_mockConfirmation.Prompted);
			Assert.AreEqual(2, group.Count);
			Assert.AreSame(original, group[0]);
			Assert.AreSame(duplicate, group[1]);
		}

		/// <summary>
		/// Verifies that cancelling the duplicate prompt leaves the group unchanged.
		/// </summary>
		[TestMethod]
		public void TryAdd_DuplicateName_Cancel_DoesNotModifyGroup()
		{
			// Arrange
			TestSearchItemGroup group = new();
			TestSearchItem original = new("SearchA");
			TestSearchItem duplicate = new("SearchA");
			group.DoAdd(original);

			_mockConfirmation.ActionToTake = MockDialogAction.Cancel;

			// Act
			group.TryAdd(duplicate);

			// Assert
			Assert.IsTrue(_mockConfirmation.Prompted);
			Assert.AreEqual(1, group.Count);
			Assert.AreSame(original, group[0]);
		}

		/// <summary>
		/// Verifies that <see cref="SearchGroup"/> notifies its parent <see cref="ISearchStorageParent"/> on modifications.
		/// </summary>
		[TestMethod]
		public void SearchGroup_Modifications_NotifyParent()
		{
			// Arrange
			MockSearchStorageParent parent = new();
			SearchGroup group = new("TestGroup", parent);
			QuerySearch search1 = new() { name = "Item1" };
			QuerySearch search2 = new() { name = "Item2" };

			// Act: DoAdd
			group.DoAdd(search1);
			Assert.AreEqual(1, parent.NotifyChangedCallCount);

			// Act: Replace
			group.Replace(search2, 0);
			Assert.AreEqual(2, parent.NotifyChangedCallCount);

			// Act: Copy
			QuerySearch search3 = new() { name = "Item3" };
			group.Copy(search3, 0);
			Assert.AreEqual(3, parent.NotifyChangedCallCount);
		}

		/// <summary>
		/// Verifies that <see cref="SearchGroup.Clone"/> creates an independent deep copy of the group and searches.
		/// </summary>
		[TestMethod]
		public void Clone_CreatesIndependentCopy()
		{
			// Arrange
			MockSearchStorageParent parent1 = new();
			MockSearchStorageParent parent2 = new();
			SearchGroup original = new("OriginalGroup", parent1);
			QuerySearch search = new() { name = "Search1" };
			original.Add(search);

			// Act
			SearchGroup cloned = original.Clone(default, newName: "ClonedGroup", newParent: parent2);

			// Assert
			Assert.AreEqual("ClonedGroup", cloned.name);
			Assert.AreSame(parent2, cloned.parent);
			Assert.AreEqual(1, cloned.Count);
			Assert.AreEqual("Search1", cloned[0].name);
			Assert.AreNotSame(original[0], cloned[0], "Searches inside cloned group must be distinct cloned instances.");
		}
	}
}
