using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;
using Verse;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying <see cref="SearchTransferMenuBuilder"/> menu option generation,
	/// filtering by source matching, receiver validity, and provider methods.
	/// </summary>
	[TestClass]
	public class SearchTransferMenuBuilderTests
	{
		private class TestRegistry : ISearchTransferRegistry
		{
			public List<ISearchReceiver> Receivers { get; } = new();
			public List<ISearchGroupReceiver> GroupReceivers { get; } = new();
			public List<ISearchLibraryReceiver> LibraryReceivers { get; } = new();
			public List<ISearchProvider> Providers { get; } = new();

			public void Register(object obj) { }
			public void Deregister(object obj) { }
		}

		private class MockProvider : ISearchProvider
		{
			public string Source { get; set; } = "TestProvider";
			public string ProvideName { get; set; } = "Mock Provider";
			public ISearchProvider.Method MethodToReturn { get; set; } = ISearchProvider.Method.Single;
			public QuerySearch SingleToReturn { get; set; }
			public SearchGroup GroupToReturn { get; set; }
			public List<SearchGroup> LibraryToReturn { get; set; }

			public ISearchProvider.Method ProvideMethod() => MethodToReturn;
			public QuerySearch ProvideSingle() => SingleToReturn;
			public SearchGroup ProvideGroup() => GroupToReturn;
			public List<SearchGroup> ProvideLibrary() => LibraryToReturn;
		}

		private class MockReceiver : ISearchReceiver
		{
			public string Source { get; set; } = "TestReceiver";
			public string ReceiveName { get; set; } = "Mock Receiver";
			public QuerySearch.CloneArgs CloneArgs => default;
			public bool CanReceiveResult { get; set; } = true;
			public QuerySearch ReceivedSearch { get; private set; }

			public bool CanReceive() => CanReceiveResult;
			public void Receive(QuerySearch search)
			{
				ReceivedSearch = search;
			}
		}

		private class MockGroupReceiver : ISearchGroupReceiver
		{
			public string Source { get; set; } = "GroupReceiver";
			public string ReceiveName { get; set; } = "Mock Group Receiver";
			public QuerySearch.CloneArgs CloneArgs => default;
			public bool CanReceiveResult { get; set; } = true;
			public SearchGroup ReceivedGroup { get; private set; }

			public bool CanReceive() => CanReceiveResult;
			public void Receive(SearchGroup search)
			{
				ReceivedGroup = search;
			}
		}

		private class MockLibraryReceiver : ISearchLibraryReceiver
		{
			public string Source { get; set; } = "LibraryReceiver";
			public string ReceiveName { get; set; } = "Mock Library Receiver";
			public QuerySearch.CloneArgs CloneArgs => default;
			public bool CanReceiveResult { get; set; } = true;
			public List<SearchGroup> ReceivedLibrary { get; private set; }

			public bool CanReceive() => CanReceiveResult;
			public void Receive(List<SearchGroup> search)
			{
				ReceivedLibrary = search;
			}
		}

		/// <summary>
		/// Verifies that <see cref="SearchTransferMenuBuilder.BuildImportSearchOptions"/> filters out
		/// providers whose source matches the caller context or whose method is None.
		/// </summary>
		[TestMethod]
		public void BuildImportSearchOptions_FiltersBySourceAndMethod()
		{
			// Arrange
			TestRegistry registry = new();
			MockProvider matchingProvider = new()
			{
				Source = "CallerSource",
				MethodToReturn = ISearchProvider.Method.Single
			};
			MockProvider noneProvider = new()
			{
				Source = "OtherSource",
				MethodToReturn = ISearchProvider.Method.None
			};
			MockProvider validProvider = new()
			{
				Source = "OtherSource",
				ProvideName = "ValidSingle",
				MethodToReturn = ISearchProvider.Method.Single,
				SingleToReturn = new QuerySearch { name = "ImportedSearch" }
			};

			registry.Providers.Add(matchingProvider);
			registry.Providers.Add(noneProvider);
			registry.Providers.Add(validProvider);

			QuerySearch imported = null;

			// Act
			var options = SearchTransferMenuBuilder.BuildImportSearchOptions(
				s => imported = s,
				source: "CallerSource",
				registry: registry);

			// Assert
			Assert.AreEqual(1, options.Count, "Only validProvider should produce a menu option.");
			Assert.AreEqual("ValidSingle", options[0].Label);

			// Invoke the menu callback to verify execution
			options[0].action();
			Assert.IsNotNull(imported);
			Assert.AreEqual("ImportedSearch", imported.name);
		}

		/// <summary>
		/// Verifies that <see cref="SearchTransferMenuBuilder.BuildExportSearchOptions"/> excludes
		/// receivers that cannot receive or whose source matches the caller context.
		/// </summary>
		[TestMethod]
		public void BuildExportSearchOptions_FiltersByCanReceiveAndSource()
		{
			// Arrange
			TestRegistry registry = new();
			MockReceiver cannotReceive = new()
			{
				Source = "SourceA",
				CanReceiveResult = false
			};
			MockReceiver sourceMatch = new()
			{
				Source = "CallerSource",
				CanReceiveResult = true
			};
			MockReceiver validReceiver = new()
			{
				Source = "SourceB",
				ReceiveName = "ValidReceiver",
				CanReceiveResult = true
			};

			registry.Receivers.Add(cannotReceive);
			registry.Receivers.Add(sourceMatch);
			registry.Receivers.Add(validReceiver);

			QuerySearch searchToExport = new() { name = "ExportMe" };

			// Act
			var options = SearchTransferMenuBuilder.BuildExportSearchOptions(
				searchToExport,
				source: "CallerSource",
				registry: registry);

			// Assert
			Assert.AreEqual(1, options.Count);
			Assert.AreEqual("ValidReceiver", options[0].Label);

			// Invoke callback
			options[0].action();
			Assert.IsNotNull(validReceiver.ReceivedSearch);
			Assert.AreEqual("ExportMe", validReceiver.ReceivedSearch.name);
		}

		/// <summary>
		/// Verifies that <see cref="SearchTransferMenuBuilder.BuildExportHolderOptions"/> exports a
		/// generic <see cref="QueryHolder"/> to registered single search receivers.
		/// </summary>
		[TestMethod]
		public void BuildExportHolderOptions_ExecutesReceivers()
		{
			// Arrange
			TestRegistry registry = new();
			MockReceiver receiver = new()
			{
				Source = "OtherSource",
				ReceiveName = "HolderReceiver",
				CanReceiveResult = true
			};
			registry.Receivers.Add(receiver);

			QueryHolder holder = new();
			holder.name = "HolderSearch";

			// Act
			var options = SearchTransferMenuBuilder.BuildExportHolderOptions(
				holder,
				source: "ContextSource",
				registry: registry);

			// Assert
			Assert.AreEqual(1, options.Count);
			Assert.AreEqual("HolderReceiver", options[0].Label);

			options[0].action();
			Assert.IsNotNull(receiver.ReceivedSearch);
			Assert.AreEqual("HolderSearch", receiver.ReceivedSearch.name);
		}

		/// <summary>
		/// Verifies that <see cref="SearchTransferMenuBuilder.BuildImportSearchGroupOptions"/> excludes
		/// providers offering only Single methods.
		/// </summary>
		[TestMethod]
		public void BuildImportSearchGroupOptions_ExcludesSingleMethodProviders()
		{
			// Arrange
			TestRegistry registry = new();
			MockProvider singleProvider = new()
			{
				Source = "SourceA",
				MethodToReturn = ISearchProvider.Method.Single
			};
			MockProvider groupProvider = new()
			{
				Source = "SourceB",
				ProvideName = "ValidGroupProvider",
				MethodToReturn = ISearchProvider.Method.Group,
				GroupToReturn = new SearchGroup("SampleGroup", null)
			};

			registry.Providers.Add(singleProvider);
			registry.Providers.Add(groupProvider);

			SearchGroup importedGroup = null;

			// Act
			var options = SearchTransferMenuBuilder.BuildImportSearchGroupOptions(
				g => importedGroup = g,
				source: "ContextSource",
				registry: registry);

			// Assert
			Assert.AreEqual(1, options.Count);
			Assert.AreEqual("ValidGroupProvider", options[0].Label);

			options[0].action();
			Assert.IsNotNull(importedGroup);
			Assert.AreEqual("SampleGroup", importedGroup.name);
		}

		/// <summary>
		/// Verifies that <see cref="SearchTransferMenuBuilder.BuildExportSearchGroupOptions"/> generates
		/// valid options for registered group receivers.
		/// </summary>
		[TestMethod]
		public void BuildExportSearchGroupOptions_ExecutesGroupReceivers()
		{
			// Arrange
			TestRegistry registry = new();
			MockGroupReceiver groupReceiver = new()
			{
				Source = "TargetTag",
				ReceiveName = "ExportGroupReceiver",
				CanReceiveResult = true
			};
			registry.GroupReceivers.Add(groupReceiver);

			SearchGroup groupToExport = new("MyGroup", null);

			// Act
			var options = SearchTransferMenuBuilder.BuildExportSearchGroupOptions(
				groupToExport,
				source: "ContextTag",
				registry: registry);

			// Assert
			Assert.AreEqual(1, options.Count);
			Assert.AreEqual("ExportGroupReceiver", options[0].Label);

			options[0].action();
			Assert.IsNotNull(groupReceiver.ReceivedGroup);
			Assert.AreEqual("MyGroup", groupReceiver.ReceivedGroup.name);
		}

		/// <summary>
		/// Verifies that <see cref="SearchTransferMenuBuilder.BuildExportSearchLibraryOptions"/> generates
		/// valid options for registered library receivers.
		/// </summary>
		[TestMethod]
		public void BuildExportSearchLibraryOptions_ExecutesLibraryReceivers()
		{
			// Arrange
			TestRegistry registry = new();
			MockLibraryReceiver libReceiver = new()
			{
				Source = "LibTag",
				ReceiveName = "ExportLibReceiver",
				CanReceiveResult = true
			};
			registry.LibraryReceivers.Add(libReceiver);

			List<SearchGroup> library = new() { new SearchGroup("Lib1", null) };

			// Act
			var options = SearchTransferMenuBuilder.BuildExportSearchLibraryOptions(
				library,
				source: "ContextTag",
				registry: registry);

			// Assert
			Assert.AreEqual(1, options.Count);
			Assert.AreEqual("ExportLibReceiver", options[0].Label);

			options[0].action();
			Assert.IsNotNull(libReceiver.ReceivedLibrary);
			Assert.AreEqual(1, libReceiver.ReceivedLibrary.Count);
		}
	}
}
