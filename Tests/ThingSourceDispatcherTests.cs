using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Verse;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying <see cref="ThingSourceDispatcher"/> strategy registration,
	/// execution dispatching, and Open/Closed Principle compliance.
	/// </summary>
	[TestClass]
	public class ThingSourceDispatcherTests
	{
		private class MockSourceProvider : IThingSourceProvider
		{
			public SearchListType TargetType { get; set; } = SearchListType.Selectable;
			public bool ApplicableResult { get; set; } = true;
			public bool GatherThingsCalled { get; private set; }
			public SearchListType LastPassedListType { get; private set; }

			public bool IsApplicable(SearchListType listType) => ApplicableResult && listType == TargetType;

			public void GatherThings(Map map, SearchListType listType, List<Thing> outList, bool isGodMode)
			{
				GatherThingsCalled = true;
				LastPassedListType = listType;
			}
		}

		/// <summary>
		/// Verifies that the default singleton dispatcher contains standard game providers.
		/// </summary>
		[TestMethod]
		public void Instance_Default_ContainsStandardProviders()
		{
			// Act
			var dispatcher = ThingSourceDispatcher.Instance;

			// Assert
			Assert.IsNotNull(dispatcher);
			Assert.IsTrue(dispatcher.Providers.Count >= 8, "Default dispatcher should have at least 8 standard providers.");
			Assert.IsTrue(dispatcher.Providers.Any(p => p.IsApplicable(SearchListType.Everyone)), "Everyone provider should be registered.");
			Assert.IsTrue(dispatcher.Providers.Any(p => p.IsApplicable(SearchListType.Buildings)), "Buildings provider should be registered.");
			Assert.IsTrue(dispatcher.Providers.Any(p => p.IsApplicable(SearchListType.Plants)), "Plants provider should be registered.");
			Assert.IsTrue(dispatcher.Providers.Any(p => p.IsApplicable(SearchListType.Items)), "Items provider should be registered.");
			Assert.IsTrue(dispatcher.Providers.Any(p => p.IsApplicable(SearchListType.Junk)), "Junk provider should be registered.");
			Assert.IsTrue(dispatcher.Providers.Any(p => p.IsApplicable(SearchListType.Natural)), "Natural provider should be registered.");
			Assert.IsTrue(dispatcher.Providers.Any(p => p.IsApplicable(SearchListType.All)), "AllThings provider should be registered.");
		}

		/// <summary>
		/// Verifies provider registration and unregistration on isolated dispatcher instances.
		/// </summary>
		[TestMethod]
		public void RegisterAndUnregister_CustomProvider_ModifiesProviderList()
		{
			// Arrange
			ThingSourceDispatcher dispatcher = new();
			MockSourceProvider customProvider = new();

			// Act: Register
			dispatcher.RegisterProvider(customProvider);

			// Assert
			Assert.AreEqual(1, dispatcher.Providers.Count);
			Assert.IsTrue(dispatcher.Providers.Contains(customProvider));

			// Act: Duplicate register (idempotency check)
			dispatcher.RegisterProvider(customProvider);
			Assert.AreEqual(1, dispatcher.Providers.Count, "Duplicate registration should be ignored.");

			// Act: Register null
			dispatcher.RegisterProvider(null);
			Assert.AreEqual(1, dispatcher.Providers.Count, "Registering null should be safely ignored.");

			// Act: Unregister
			dispatcher.UnregisterProvider(customProvider);
			Assert.AreEqual(0, dispatcher.Providers.Count, "Provider should be removed.");

			// Act: Unregister null or non-registered
			dispatcher.UnregisterProvider(null);
			dispatcher.UnregisterProvider(customProvider);
			Assert.AreEqual(0, dispatcher.Providers.Count, "Unregistering null or missing provider should not throw.");
		}

		/// <summary>
		/// Verifies that <see cref="SourceDispatcherCore{TProvider, TMap, TItem}.GatherCandidates"/> dispatches only
		/// to providers that are applicable for the requested list type.
		/// </summary>
		[TestMethod]
		public void GatherCandidates_DispatchesOnlyToApplicableProviders()
		{
			// Arrange
			ThingSourceDispatcher dispatcher = new();
			MockSourceProvider applicableProvider = new()
			{
				TargetType = SearchListType.Buildings,
				ApplicableResult = true
			};
			MockSourceProvider nonApplicableProvider = new()
			{
				TargetType = SearchListType.Plants,
				ApplicableResult = true
			};

			dispatcher.RegisterProvider(applicableProvider);
			dispatcher.RegisterProvider(nonApplicableProvider);

			List<Thing> outList = new();

			// Act
			dispatcher.GatherCandidates(null, SearchListType.Buildings, outList, false);

			// Assert
			Assert.IsTrue(applicableProvider.GatherThingsCalled, "Applicable provider must be invoked.");
			Assert.AreEqual(SearchListType.Buildings, applicableProvider.LastPassedListType);
			Assert.IsFalse(nonApplicableProvider.GatherThingsCalled, "Non-applicable provider must not be invoked.");
		}
	}
}
