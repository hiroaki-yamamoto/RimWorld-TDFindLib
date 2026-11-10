using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;
using Verse;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying <see cref="HeldQueries"/> behavior and null tolerance during deserialization and manipulation.
	/// </summary>
	[TestClass]
	public class HeldQueriesTests
	{
		private class TestQueryHolder : IQueryHolderRoot
		{
			public HeldQueries Children { get; set; }
			public IQueryHolder Parent => null;
			public IQueryHolderRoot RootHolder => this;
			public bool AcceptsDrops => true;
			public string Name => "TestHolder";
			public void NotifyUpdated() { }
			public void NotifyRefUpdated() { }
			public bool Active => true;
			public Map BoundMap => null;
		}

		/// <summary>
		/// Verifies that <see cref="HeldQueries.Clone(IQueryHolder)"/> handles null elements gracefully without throwing NullReferenceException.
		/// </summary>
		[TestMethod]
		public void HeldQueries_Clone_WithNullEntries_DoesNotThrow()
		{
			// Arrange
			TestQueryHolder parent1 = new();
			TestQueryHolder parent2 = new();
			HeldQueries held = new(parent1);
			held.queries.Add(null);

			// Act
			HeldQueries cloned = held.Clone(parent2);

			// Assert
			Assert.IsNotNull(cloned);
			Assert.AreEqual(0, cloned.queries.Count, "Null queries should be skipped during cloning.");
		}

		/// <summary>
		/// Verifies that <see cref="HeldQueries.Import(HeldQueries)"/> prunes null elements and safely sets parent references.
		/// </summary>
		[TestMethod]
		public void HeldQueries_Import_WithNullEntries_PrunesNullsSafely()
		{
			// Arrange
			TestQueryHolder parent1 = new();
			TestQueryHolder parent2 = new();
			HeldQueries source = new(parent1);
			source.queries.Add(null);

			HeldQueries target = new(parent2);

			// Act
			target.Import(source);

			// Assert
			Assert.AreEqual(0, target.queries.Count, "Null elements must be pruned during import.");
		}
	}
}
