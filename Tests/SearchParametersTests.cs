using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;
using Verse;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying <see cref="SearchParameters"/> cloning and state management.
	/// </summary>
	[TestClass]
	public class SearchParametersTests
	{
		/// <summary>
		/// Verifies that cloning with includeMaps false excludes map references while preserving search criteria.
		/// </summary>
		[TestMethod]
		public void Clone_IncludeMapsFalse_PreservesSettingsWithoutMaps()
		{
			// Arrange
			SearchParameters parameters = new()
			{
				listType = SearchListType.Selectable,
				mapType = SearchMapType.AllMaps
			};

			// Act
			var clone = parameters.Clone(includeMaps: false);

			// Assert
			Assert.AreEqual(SearchListType.Selectable, clone.listType);
			Assert.AreEqual(SearchMapType.AllMaps, clone.mapType);
			Assert.AreEqual(0, clone.searchMaps.Count, "searchMaps should be empty when includeMaps is false.");
		}

		/// <summary>
		/// Verifies that cloning with includeMaps true copies search criteria along with searchMaps collection.
		/// </summary>
		[TestMethod]
		public void Clone_IncludeMapsTrue_CopiesSearchMapsCollection()
		{
			// Arrange
			SearchParameters parameters = new()
			{
				listType = SearchListType.Buildings,
				mapType = SearchMapType.AllMaps
			};

			// Act
			var clone = parameters.Clone(includeMaps: true);

			// Assert
			Assert.AreEqual(SearchListType.Buildings, clone.listType);
			Assert.AreEqual(SearchMapType.AllMaps, clone.mapType);
			Assert.IsNotNull(clone.searchMaps);
		}
	}
}
