using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying <see cref="SearchTransferRegistry"/> and its adherence to
	/// Interface Segregation Principle (ISP) and Dependency Inversion Principle (DIP).
	/// </summary>
	[TestClass]
	public class SearchTransferRegistryTests
	{
		private class ReceiverOnlyMock : ISearchReceiver
		{
			public string Source => "ReceiverTag";
			public string ReceiveName => "ReceiverOnly";
			public QuerySearch.CloneArgs CloneArgs => default;
			public bool CanReceive() => true;
			public void Receive(QuerySearch search) { }
		}

		private class ProviderOnlyMock : ISearchProvider
		{
			public string Source => "ProviderTag";
			public string ProvideName => "ProviderOnly";
			public ISearchProvider.Method ProvideMethod() => ISearchProvider.Method.Single;
			public QuerySearch ProvideSingle() => null;
			public SearchGroup ProvideGroup() => null;
			public List<SearchGroup> ProvideLibrary() => null;
		}

		private class CompositeMock : ISearchReceiver, ISearchGroupReceiver, ISearchLibraryReceiver, ISearchProvider
		{
			public string Source => "CompositeTag";
			public string ReceiveName => "CompositeReceiver";
			public string ProvideName => "CompositeProvider";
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

		/// <summary>
		/// Verifies that registering an object implementing only one interface registers it
		/// exclusively in the matching category list.
		/// </summary>
		[TestMethod]
		public void Register_SegregatedInterfaces_RegistersOnlyToTargetCollections()
		{
			// Arrange
			SearchTransferRegistry registry = new();
			ReceiverOnlyMock receiverOnly = new();
			ProviderOnlyMock providerOnly = new();

			// Act
			registry.Register(receiverOnly);
			registry.Register(providerOnly);

			// Assert
			Assert.IsTrue(registry.Receivers.Contains(receiverOnly), "Receiver must be in Receivers.");
			Assert.IsFalse(registry.Providers.Contains(receiverOnly as ISearchProvider), "Receiver must not be in Providers.");
			Assert.AreEqual(0, registry.GroupReceivers.Count);
			Assert.AreEqual(0, registry.LibraryReceivers.Count);

			Assert.IsTrue(registry.Providers.Contains(providerOnly), "Provider must be in Providers.");
			Assert.IsFalse(registry.Receivers.Contains(providerOnly as ISearchReceiver), "Provider must not be in Receivers.");
		}

		/// <summary>
		/// Verifies that composite implementations are registered into all matching collections.
		/// </summary>
		[TestMethod]
		public void RegisterAndDeregister_CompositeEndpoint_ManagesAllCollections()
		{
			// Arrange
			SearchTransferRegistry registry = new();
			CompositeMock composite = new();

			// Act: Register
			registry.Register(composite);

			// Assert
			Assert.IsTrue(registry.Receivers.Contains(composite));
			Assert.IsTrue(registry.GroupReceivers.Contains(composite));
			Assert.IsTrue(registry.LibraryReceivers.Contains(composite));
			Assert.IsTrue(registry.Providers.Contains(composite));

			// Act: Duplicate register (idempotence)
			registry.Register(composite);
			Assert.AreEqual(1, registry.Receivers.Count);

			// Act: Deregister
			registry.Deregister(composite);
			Assert.IsFalse(registry.Receivers.Contains(composite));
			Assert.IsFalse(registry.GroupReceivers.Contains(composite));
			Assert.IsFalse(registry.LibraryReceivers.Contains(composite));
			Assert.IsFalse(registry.Providers.Contains(composite));
		}

		/// <summary>
		/// Verifies that the backward-compatible static facade <see cref="SearchTransfer"/>
		/// forwards registrations to <see cref="SearchTransferRegistry.Instance"/>.
		/// </summary>
		[TestMethod]
		public void StaticFacade_SearchTransfer_DelegatesToInstance()
		{
			// Arrange
			ReceiverOnlyMock mock = new();

			// Act
			SearchTransfer.Register(mock);

			// Assert
			try
			{
				Assert.IsTrue(SearchTransfer.receivers.Contains(mock));
				Assert.IsTrue(SearchTransferRegistry.Instance.Receivers.Contains(mock));
			}
			finally
			{
				SearchTransfer.Deregister(mock);
				Assert.IsFalse(SearchTransfer.receivers.Contains(mock));
			}
		}
	}
}
