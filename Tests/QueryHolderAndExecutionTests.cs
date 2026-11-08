using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;
using Verse;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying <see cref="QueryHolder"/> and <see cref="HeldQueries"/> execution logic,
	/// boolean aggregation (AND / OR with threshold), list filtering, hierarchy traversal, and cloning.
	/// </summary>
	[TestClass]
	public class QueryHolderAndExecutionTests
	{
		private class TestQuery : ThingQuery
		{
			public Func<Thing, bool> Evaluator { get; set; } = _ => true;

			public override bool AppliesDirectlyTo(Thing thing) => Evaluator(thing);

			protected override ThingQuery Clone()
			{
				TestQuery clone = new()
				{
					Evaluator = Evaluator,
					include = include
				};
				return clone;
			}
		}

		#region AppliesTo Boolean Logic Tests

		/// <summary>
		/// Verifies that in ALL mode (AND logic), all queries must pass, and disabled queries are ignored.
		/// </summary>
		[TestMethod]
		public void HeldQueries_AppliesTo_MatchAll_EvaluatesAndLogicWithDisabledHandling()
		{
			// Arrange
			QueryHolder holder = new();
			holder.MatchAllQueries = true;

			TestQuery queryPass1 = new() { Evaluator = _ => true };
			TestQuery queryPass2 = new() { Evaluator = _ => true };
			TestQuery queryFail = new() { Evaluator = _ => false };

			holder.Children.Add(queryPass1);
			holder.Children.Add(queryPass2);

			Thing dummy = new() { thingIDNumber = 1 };

			// Act & Assert: both passing -> true
			Assert.IsTrue(holder.AppliesTo(dummy), "All passing queries should evaluate to true.");

			// Add a failing query -> false
			holder.Children.Add(queryFail);
			Assert.IsFalse(holder.AppliesTo(dummy), "Single failing query in AND mode should evaluate to false.");

			// Disable the failing query -> should pass again
			var enabledField = typeof(ThingQuery).GetField("enabled", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
			enabledField?.SetValue(queryFail, false);
			Assert.IsTrue(holder.AppliesTo(dummy), "Disabled failing query must be ignored in AND mode.");
		}

		/// <summary>
		/// Verifies that in ANY mode (OR logic), a single match satisfies the query when anyMin is 0 or 1.
		/// </summary>
		[TestMethod]
		public void HeldQueries_AppliesTo_MatchAny_SingleMatchSatisfies()
		{
			// Arrange
			QueryHolder holder = new();
			holder.MatchAllQueries = false;
			holder.Children.anyMin = 0; // default 1

			TestQuery queryFail1 = new() { Evaluator = _ => false };
			TestQuery queryPass = new() { Evaluator = _ => true };
			TestQuery queryFail2 = new() { Evaluator = _ => false };

			holder.Children.Add(queryFail1);
			holder.Children.Add(queryPass);
			holder.Children.Add(queryFail2);

			Thing dummy = new() { thingIDNumber = 1 };

			// Act & Assert
			Assert.IsTrue(holder.AppliesTo(dummy), "At least one passing query satisfies default ANY mode.");

			// Make the passing query fail -> false
			queryPass.Evaluator = _ => false;
			Assert.IsFalse(holder.AppliesTo(dummy), "No passing queries evaluates to false in ANY mode.");
		}

		/// <summary>
		/// Verifies that ANY mode with count threshold (anyMin >= 2) requires at least anyMin matches.
		/// </summary>
		[TestMethod]
		public void HeldQueries_AppliesTo_MatchAnyWithThreshold_EnforcesThreshold()
		{
			// Arrange
			QueryHolder holder = new();
			holder.MatchAllQueries = false;
			holder.Children.anyMin = 2; // requires at least 2 matches

			TestQuery q1 = new() { Evaluator = _ => true };
			TestQuery q2 = new() { Evaluator = _ => false };
			TestQuery q3 = new() { Evaluator = _ => false };

			holder.Children.Add(q1);
			holder.Children.Add(q2);
			holder.Children.Add(q3);

			Thing dummy = new() { thingIDNumber = 1 };

			// Act & Assert: Only 1 match -> false
			Assert.IsFalse(holder.AppliesTo(dummy), "1 match does not meet threshold of 2.");

			// Enable second match -> true
			q2.Evaluator = _ => true;
			Assert.IsTrue(holder.AppliesTo(dummy), "2 matches satisfies threshold of 2.");

			// Enable third match -> true
			q3.Evaluator = _ => true;
			Assert.IsTrue(holder.AppliesTo(dummy), "3 matches satisfies threshold of 2.");
		}

		#endregion

		#region List Filter Tests

		/// <summary>
		/// Verifies that <see cref="HeldQueries.Filter(ref List{Thing})"/> sequentially cascades filters in AND mode.
		/// </summary>
		[TestMethod]
		public void HeldQueries_Filter_MatchAll_CascadesFilters()
		{
			// Arrange
			QueryHolder holder = new();
			holder.MatchAllQueries = true;

			// Filter 1: even ID
			holder.Children.Add(new TestQuery { Evaluator = t => t.thingIDNumber % 2 == 0 });
			// Filter 2: ID > 4
			holder.Children.Add(new TestQuery { Evaluator = t => t.thingIDNumber > 4 });

			Thing t2 = new() { thingIDNumber = 2 };
			Thing t4 = new() { thingIDNumber = 4 };
			Thing t6 = new() { thingIDNumber = 6 };
			Thing t7 = new() { thingIDNumber = 7 };

			List<Thing> list = new() { t2, t4, t6, t7 };

			// Act
			holder.Filter(ref list);

			// Assert: Only t6 (even and > 4) survives
			Assert.AreEqual(1, list.Count);
			Assert.AreSame(t6, list[0]);
		}

		/// <summary>
		/// Verifies that <see cref="HeldQueries.Filter(ref List{Thing})"/> evaluates anyMin in ANY mode.
		/// </summary>
		[TestMethod]
		public void HeldQueries_Filter_MatchAny_FiltersCorrectly()
		{
			// Arrange
			QueryHolder holder = new();
			holder.MatchAllQueries = false;
			holder.Children.anyMin = 0;

			// Matches ID == 2 or ID == 7
			holder.Children.Add(new TestQuery { Evaluator = t => t.thingIDNumber == 2 });
			holder.Children.Add(new TestQuery { Evaluator = t => t.thingIDNumber == 7 });

			Thing t2 = new() { thingIDNumber = 2 };
			Thing t4 = new() { thingIDNumber = 4 };
			Thing t7 = new() { thingIDNumber = 7 };

			List<Thing> list = new() { t2, t4, t7 };

			// Act
			holder.Filter(ref list);

			// Assert: t2 and t7 survive
			Assert.AreEqual(2, list.Count);
			CollectionAssert.Contains(list, t2);
			CollectionAssert.Contains(list, t7);
			CollectionAssert.DoesNotContain(list, t4);
		}

		#endregion

		#region Collection Manipulation & Reordering Tests

		/// <summary>
		/// Verifies query insertion, deletion, and bulk removal.
		/// </summary>
		[TestMethod]
		public void HeldQueries_AddRemoveClear_ModifiesCollection()
		{
			QueryHolder holder = new();
			TestQuery q1 = new();
			TestQuery q2 = new();
			TestQuery q3 = new();

			// Add
			holder.Children.Add(q1);
			holder.Children.Add(q3);
			holder.Children.Add(q2, index: 1); // Insert between q1 and q3

			Assert.AreEqual(3, holder.Children.queries.Count);
			Assert.AreSame(q1, holder.Children.queries[0]);
			Assert.AreSame(q2, holder.Children.queries[1]);
			Assert.AreSame(q3, holder.Children.queries[2]);

			// RemoveAll
			HashSet<ThingQuery> toRemove = new() { q2 };
			holder.Children.RemoveAll(toRemove);
			Assert.AreEqual(2, holder.Children.queries.Count);
			Assert.IsFalse(holder.Children.queries.Contains(q2));

			// Clear
			holder.Children.Clear();
			Assert.AreEqual(0, holder.Children.queries.Count);
		}

		/// <summary>
		/// Verifies tree traversal using <see cref="HeldQueries.Any(Predicate{ThingQuery})"/>,
		/// <see cref="HeldQueries.Gather{T}(Func{IQueryHolder, T})"/>, and <see cref="HeldQueries.ForEach(Action{ThingQuery})"/>.
		/// </summary>
		[TestMethod]
		public void HeldQueries_Traversal_VisitsAllDescendants()
		{
			QueryHolder holder = new();
			TestQuery q1 = new();
			TestQuery q2 = new();
			holder.Children.Add(q1);
			holder.Children.Add(q2);

			// Any
			Assert.IsTrue(holder.Children.Any(q => q == q2));
			Assert.IsFalse(holder.Children.Any(q => q == null));

			// ForEach
			int count = 0;
			holder.Children.ForEach((ThingQuery q) => count++);
			Assert.AreEqual(2, count);

			// Gather
			var names = new List<string>(holder.Children.Gather(h => h.RootHolder?.Name));
			Assert.IsTrue(names.Count >= 1);
		}

		/// <summary>
		/// Verifies that cloning a <see cref="QueryHolder"/> replicates search logic and query list independently.
		/// </summary>
		[TestMethod]
		public void QueryHolder_CloneAsHolder_ReplicatesStateIndependently()
		{
			QueryHolder original = new()
			{
				name = "TestHolder",
				MatchAllQueries = false
			};
			original.Children.anyMin = 3;

			TestQuery q = new() { Evaluator = _ => true };
			original.Children.Add(q);

			// Act
			QueryHolder clone = original.CloneAsHolder();

			// Assert
			Assert.AreEqual(original.name, clone.name);
			Assert.AreEqual(original.MatchAllQueries, clone.MatchAllQueries);
			Assert.AreEqual(original.Children.anyMin, clone.Children.anyMin);
			Assert.AreEqual(1, clone.Children.queries.Count);
			Assert.AreNotSame(original.Children.queries[0], clone.Children.queries[0]);

			// Mutating clone does not affect original
			clone.Children.Clear();
			Assert.AreEqual(0, clone.Children.queries.Count);
			Assert.AreEqual(1, original.Children.queries.Count);
		}

		/// <summary>
		/// Verifies that in ALL mode, when an intermediate filter reduces the candidate list to zero,
		/// subsequent expensive queries are short-circuited and not evaluated.
		/// </summary>
		[TestMethod]
		public void HeldQueries_Filter_MatchAll_EarlyExitWhenListBecomesEmpty()
		{
			// Arrange
			QueryHolder holder = new();
			holder.MatchAllQueries = true;

			int evaluatedCountSecond = 0;
			int evaluatedCountThird = 0;

			// First query rejects everything
			TestQuery q1 = new() { Evaluator = _ => false };
			TestQuery q2 = new() { Evaluator = _ => { evaluatedCountSecond++; return true; } };
			TestQuery q3 = new() { Evaluator = _ => { evaluatedCountThird++; return true; } };

			holder.Children.Add(q1);
			holder.Children.Add(q2);
			holder.Children.Add(q3);

			List<Thing> candidates = new()
			{
				new Thing { thingIDNumber = 1 },
				new Thing { thingIDNumber = 2 }
			};

			// Act
			holder.Filter(ref candidates);

			// Assert
			Assert.AreEqual(0, candidates.Count, "All candidates should be filtered out by q1.");
			Assert.AreEqual(0, evaluatedCountSecond, "q2 should not be evaluated because list became empty early.");
			Assert.AreEqual(0, evaluatedCountThird, "q3 should not be evaluated because list became empty early.");
		}

		/// <summary>
		/// Verifies boundary condition behaviors when no enabled queries are present.
		/// </summary>
		[TestMethod]
		public void HeldQueries_EmptyQueries_BoundaryBehaviors()
		{
			// Arrange
			QueryHolder holderAll = new() { MatchAllQueries = true };
			QueryHolder holderAny = new() { MatchAllQueries = false };

			Thing dummy = new() { thingIDNumber = 1 };
			List<Thing> listAll = new() { dummy };
			List<Thing> listAny = new() { dummy };

			// AppliesTo
			Assert.IsTrue(holderAll.AppliesTo(dummy), "Empty queries in ALL mode means no restrictions (true).");
			Assert.IsFalse(holderAny.AppliesTo(dummy), "Empty queries in ANY mode means nothing matches (false).");

			// Filter
			holderAll.Filter(ref listAll);
			Assert.AreEqual(1, listAll.Count, "Empty queries in ALL mode should preserve all candidate items.");

			holderAny.Filter(ref listAny);
			Assert.AreEqual(0, listAny.Count, "Empty queries in ANY mode should clear candidate items.");
		}

		#endregion
	}
}
