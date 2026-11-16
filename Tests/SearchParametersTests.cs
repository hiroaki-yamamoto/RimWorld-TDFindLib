using System.Collections.Generic;
using System.Runtime.CompilerServices;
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

		/// <summary>
		/// Verifies that <see cref="QuerySearch.RemakeList"/> does not throw when targeting CurMap and <see cref="Find.CurrentMap"/> is null
		/// (for example during Odyssey gravship travel or world map transitions).
		/// </summary>
		[TestMethod]
		public void QuerySearch_RemakeList_CurMapWhenCurrentMapNull_DoesNotThrow()
		{
			// Arrange
			QuerySearch search = new()
			{
				active = true
			};
			search.SetListType(SearchListType.Items, remake: false);
			search.SetSearchCurrentMap(remake: false);

			// Act
			search.RemakeList();

			// Assert
			Assert.AreEqual(0, search.result.resultMaps.Count);
			Assert.AreEqual(0, search.result.allThings.Count);
			Assert.AreEqual(0, search.result.allThingsCount);
		}

		/// <summary>
		/// Verifies that <see cref="QuerySearch.RemakeList"/> skips null and uninitialized maps when targeting ChosenMaps.
		/// </summary>
		[TestMethod]
		public void QuerySearch_RemakeList_ChosenMapsWithInvalidMaps_DoesNotThrow()
		{
			// Arrange
			Map uninitializedMap = (Map)RuntimeHelpers.GetUninitializedObject(typeof(Map));
			QuerySearch search = new()
			{
				active = true
			};
			search.SetListType(SearchListType.Items, remake: false);
			search.SetSearchChosenMaps();
			search.parameters.searchMaps.Add(null);
			search.parameters.searchMaps.Add(uninitializedMap);

			// Act
			search.RemakeList();

			// Assert
			Assert.AreEqual(0, search.result.resultMaps.Count);
			Assert.AreEqual(0, search.result.allThings.Count);
			Assert.AreEqual(0, search.result.allThingsCount);
		}

		/// <summary>
		/// Verifies that map setter helpers ignore null map references.
		/// </summary>
		[TestMethod]
		public void QuerySearch_SetAndAddSearchMap_NullMap_IgnoresNull()
		{
			// Arrange
			QuerySearch search = new();

			// Act
			search.SetSearchMap(null, remake: false);
			Assert.AreEqual(0, search.parameters.searchMaps.Count);

			search.AddSearchMap(null, remake: false);
			Assert.AreEqual(0, search.parameters.searchMaps.Count);

			search.SetSearchMaps(new Map[] { null }, remake: false);
			Assert.AreEqual(0, search.parameters.searchMaps.Count);
		}

		/// <summary>
		/// Verifies that map label helpers handle null maps and maps with null Parent safely.
		/// </summary>
		[TestMethod]
		public void QuerySearch_GetMapLabels_NullOrUnparentedMap_DoesNotThrow()
		{
			// Arrange
			Map unparentedMap = (Map)RuntimeHelpers.GetUninitializedObject(typeof(Map));
			QuerySearch search = new();
			search.SetSearchChosenMaps();
			search.parameters.searchMaps.Add(unparentedMap);

			// Act & Assert
			Assert.IsNotNull(search.GetMapOptionLabel());
			Assert.AreEqual(string.Empty, search.GetMapNameSuffix());
		}
	}
}
