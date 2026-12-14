using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TD_Find_Lib.Core.Tests
{
	[TestClass]
	public class TransferCoreTests
	{
		private interface IMockReceiver : ISearchEndpoint
		{
			string ReceiveName { get; }
			bool CanReceive();
		}

		private interface IMockGroupReceiver : ISearchEndpoint { }
		private interface IMockLibraryReceiver : ISearchEndpoint { }

		private interface IMockProvider : ISearchEndpoint
		{
			string ProvideName { get; }
			TransferMethod Method { get; }
		}

		private sealed class MockEndpoint : IMockReceiver, IMockGroupReceiver, IMockLibraryReceiver, IMockProvider
		{
			public string Source { get; set; } = "Mock";
			public string ReceiveName { get; set; } = "MockReceiver";
			public string ProvideName { get; set; } = "MockProvider";
			public TransferMethod Method { get; set; } = TransferMethod.Single;
			public bool CanReceiveResult { get; set; } = true;
			public bool CanReceive() => CanReceiveResult;
		}

		private sealed class ReceiverOnly : IMockReceiver
		{
			public string Source => "ReceiverTag";
			public string ReceiveName => "ReceiverOnly";
			public bool CanReceive() => true;
		}

		private sealed class MockConfirmationService : IConfirmationDialogService
		{
			public enum Choice { Overwrite, SaveCopy, Cancel }
			public bool Prompted { get; private set; }
			public string LastSearchName { get; private set; }
			public Choice NextChoice { get; set; } = Choice.Overwrite;

			public void ConfirmOverwriteOrCopy(string searchName, Action onOverwrite, Action onSaveCopy)
			{
				Prompted = true;
				LastSearchName = searchName;
				if (NextChoice == Choice.Overwrite) onOverwrite?.Invoke();
				else if (NextChoice == Choice.SaveCopy) onSaveCopy?.Invoke();
			}
		}

		private sealed class NamedSearch
		{
			public string Name { get; set; }
		}

		[TestMethod]
		public void SourceMatcher_EvaluatesAllCases()
		{
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch(null, "Storage"));
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch("Storage", null));
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch(string.Empty, "Storage"));

			Assert.IsTrue(SearchTransferSourceMatcher.IsMatch("=Storage", "Other"));
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch("=Storage", "Storage"));

			Assert.IsTrue(SearchTransferSourceMatcher.IsMatch("Storage", "Storage"));
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch("Storage", "storage"));
			Assert.IsTrue(SearchTransferSourceMatcher.IsMatch("A, B ,C", "C,D"));
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch("A,B", "C,D"));
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch(" , , ", "Storage"));
		}

		[TestMethod]
		public void TransferRegistryCore_RegisterAndDeregister_EnforcesSegregationAndIdempotence()
		{
			var registry = new TransferRegistryCore<IMockReceiver, IMockGroupReceiver, IMockLibraryReceiver, IMockProvider>();
			ReceiverOnly receiverOnly = new();
			MockEndpoint composite = new();

			registry.Register(receiverOnly);
			Assert.AreEqual(1, registry.Receivers.Count);
			Assert.AreEqual(0, registry.Providers.Count);

			registry.Register(composite);
			registry.Register(composite); // idempotent
			Assert.AreEqual(2, registry.Receivers.Count);
			Assert.AreEqual(1, registry.GroupReceivers.Count);
			Assert.AreEqual(1, registry.LibraryReceivers.Count);
			Assert.AreEqual(1, registry.Providers.Count);

			registry.Deregister(composite);
			Assert.AreEqual(1, registry.Receivers.Count);
			Assert.AreEqual(0, registry.GroupReceivers.Count);
			Assert.AreEqual(0, registry.LibraryReceivers.Count);
			Assert.AreEqual(0, registry.Providers.Count);
		}

		[TestMethod]
		public void SearchGroupOperations_TryAdd_HandlesUniqueOverwriteCopyAndCancel()
		{
			List<NamedSearch> group = new() { new NamedSearch { Name = "Alpha" } };
			MockConfirmationService confirm = new();

			// Unique adds directly
			SearchGroupOperations.TryAdd(
				group,
				new NamedSearch { Name = "Beta" },
				s => s.Name,
				confirm,
				(s, i) => group[i] = s,
				(s, i) => SearchGroupOperations.InsertCopy(group, s, i, x => x.Name += " (copy)"),
				s => group.Add(s));

			Assert.IsFalse(confirm.Prompted);
			Assert.AreEqual(2, group.Count);

			// Duplicate Overwrite
			NamedSearch replacement = new() { Name = "Alpha" };
			confirm.NextChoice = MockConfirmationService.Choice.Overwrite;
			SearchGroupOperations.TryAdd(
				group,
				replacement,
				s => s.Name,
				confirm,
				(s, i) => group[i] = s,
				(s, i) => SearchGroupOperations.InsertCopy(group, s, i, x => x.Name += " (copy)"),
				s => group.Add(s));

			Assert.IsTrue(confirm.Prompted);
			Assert.AreEqual(2, group.Count);
			Assert.AreSame(replacement, group[0]);

			// Duplicate SaveCopy
			confirm.NextChoice = MockConfirmationService.Choice.SaveCopy;
			SearchGroupOperations.TryAdd(
				group,
				new NamedSearch { Name = "Alpha" },
				s => s.Name,
				confirm,
				(s, i) => group[i] = s,
				(s, i) => SearchGroupOperations.InsertCopy(group, s, i, x => x.Name += " (copy)"),
				s => group.Add(s));

			Assert.AreEqual(3, group.Count);
			Assert.AreEqual("Alpha (copy)", group[1].Name);

			// Duplicate Cancel
			confirm.NextChoice = MockConfirmationService.Choice.Cancel;
			SearchGroupOperations.TryAdd(
				group,
				new NamedSearch { Name = "Beta" },
				s => s.Name,
				confirm,
				(s, i) => group[i] = s,
				(s, i) => SearchGroupOperations.InsertCopy(group, s, i, x => x.Name += " (copy)"),
				s => group.Add(s));

			Assert.AreEqual(3, group.Count);
		}

		[TestMethod]
		public void TransferMenuPlanner_FiltersEndpointsAndPlansImportMenus()
		{
			MockEndpoint matchingSource = new() { Source = "CallerSource", Method = TransferMethod.Single };
			MockEndpoint noneProvider = new() { Source = "Other", Method = TransferMethod.None };
			MockEndpoint validSingle = new() { Source = "Other", ProvideName = "ValidSingle", Method = TransferMethod.Single };
			MockEndpoint cannotReceive = new() { Source = "Other", CanReceiveResult = false };
			MockEndpoint validReceiver = new() { Source = "Other", CanReceiveResult = true };

			var filteredReceivers = TransferMenuPlanner.FilterEndpoints(
				new IMockReceiver[] { matchingSource, cannotReceive, validReceiver },
				"CallerSource",
				r => r.CanReceive());
			Assert.AreEqual(1, filteredReceivers.Count);
			Assert.AreSame(validReceiver, filteredReceivers[0]);

			string selected = null;
			var options = TransferMenuPlanner.PlanImportSearchOptions<IMockProvider, string, List<string>>(
				new[] { matchingSource, noneProvider, validSingle },
				"CallerSource",
				useSubMenus: false,
				p => p.Method,
				p => p.ProvideName,
				_ => "ImportedSearch",
				_ => null,
				_ => Array.Empty<List<string>>(),
				_ => "Group",
				g => g,
				s => s,
				s => selected = s,
				_ => { },
				_ => { });

			Assert.AreEqual(1, options.Count);
			Assert.AreEqual("ValidSingle", options[0].Label);
			options[0].Action();
			Assert.AreEqual("ImportedSearch", selected);
		}

		[TestMethod]
		public void SearchTransferSourceMatcher_LargeCommaSeparatedTags_UsesHashSetPathAccurately()
		{
			string left = "T0, T1, T2, T3, T4, T5, T6, T7, T8, MatchTag";
			string rightHit = "X0, X1, X2, X3, X4, X5, X6, X7, X8, MatchTag";
			string rightMiss = "X0, X1, X2, X3, X4, X5, X6, X7, X8, X9";

			Assert.IsTrue(SearchTransferSourceMatcher.IsMatch(left, rightHit));
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch(left, rightMiss));
		}

		[TestMethod]
		public void TransferRegistryCore_SnapshotsAreThreadSafeUnderConcurrentMutations()
		{
			TransferRegistryCore<IMockReceiver, IMockGroupReceiver, IMockLibraryReceiver, IMockProvider> registry = new();
			MockEndpoint baseline = new() { Source = "Base" };
			registry.Register(baseline);

			Parallel.For(0, 64, i =>
			{
				if (i % 2 == 0)
				{
					MockEndpoint transient = new() { Source = $"T{i}" };
					registry.Register(transient);
					registry.Deregister(transient);
				}
				else
				{
					var providers = registry.GetProvidersSnapshot();
					var receivers = registry.GetReceiversSnapshot();
					Assert.IsTrue(providers.Count >= 1);
					Assert.IsTrue(receivers.Count >= 1);
				}
			});
		}
	}
}
