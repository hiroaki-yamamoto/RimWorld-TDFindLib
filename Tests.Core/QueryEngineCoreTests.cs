using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TD_Find_Lib.Core.Tests
{
	[TestClass]
	public class QueryEngineCoreTests
	{
		private sealed class MockEntity
		{
			public int Id { get; init; }
			public MockEntity Inner { get; init; }
		}

		private sealed class MockQueryNode : IQueryFilterNode<MockEntity>
		{
			public bool Enabled { get; set; } = true;
			public bool Include { get; set; } = true;
			public Func<MockEntity, bool> Predicate { get; set; } = _ => true;
			public Func<MockEntity, MockEntity> InnerResolver { get; set; }

			public bool AppliesDirectlyTo(MockEntity item) => Predicate(item);

			public bool AppliesTo(MockEntity item) =>
				QueryFilterEvaluator.AppliesTo(this, item, InnerResolver);
		}

		[TestMethod]
		public void QueryFilterEvaluator_IncludeAndExcludeInversion()
		{
			MockEntity item = new() { Id = 1 };
			MockQueryNode node = new() { Include = true, Predicate = _ => true };

			Assert.IsTrue(node.AppliesTo(item));
			node.Predicate = _ => false;
			Assert.IsFalse(node.AppliesTo(item));

			node.Include = false;
			node.Predicate = _ => true;
			Assert.IsFalse(node.AppliesTo(item));
			node.Predicate = _ => false;
			Assert.IsTrue(node.AppliesTo(item));
		}

		[TestMethod]
		public void QueryFilterEvaluator_InnerItemResolver_MatchesInnerWhenOuterFails()
		{
			MockEntity inner = new() { Id = 42 };
			MockEntity outer = new() { Id = 1, Inner = inner };

			MockQueryNode node = new()
			{
				Include = true,
				Predicate = e => e.Id == 42,
				InnerResolver = e => e?.Inner ?? e
			};

			Assert.IsTrue(node.AppliesTo(outer));

			node.Include = false;
			Assert.IsFalse(node.AppliesTo(outer));
		}

		[TestMethod]
		public void QueryFilterEvaluator_Apply_ClearsDestinationAndFilters()
		{
			MockQueryNode node = new() { Predicate = e => e != null && e.Id % 2 == 0 };
			MockEntity e2 = new() { Id = 2 };
			MockEntity e3 = new() { Id = 3 };
			MockEntity e4 = new() { Id = 4 };

			List<MockEntity> inList = new() { e2, e3, e4 };
			List<MockEntity> outList = new() { new MockEntity { Id = 99 } };

			QueryFilterEvaluator.Apply(node, inList, outList);

			Assert.AreEqual(2, outList.Count);
			Assert.AreSame(e2, outList[0]);
			Assert.AreSame(e4, outList[1]);
		}

		[TestMethod]
		public void QueryGroupEvaluator_AppliesTo_MatchAll_WithDisabledHandling()
		{
			MockQueryNode q1 = new() { Predicate = _ => true };
			MockQueryNode q2 = new() { Predicate = _ => true };
			MockQueryNode qFail = new() { Predicate = _ => false };
			List<MockQueryNode> queries = new() { q1, q2 };
			MockEntity dummy = new() { Id = 1 };

			Assert.IsTrue(QueryGroupEvaluator.AppliesTo(queries, dummy, matchAllQueries: true, anyMin: 0));

			queries.Add(qFail);
			Assert.IsFalse(QueryGroupEvaluator.AppliesTo(queries, dummy, matchAllQueries: true, anyMin: 0));

			qFail.Enabled = false;
			Assert.IsTrue(QueryGroupEvaluator.AppliesTo(queries, dummy, matchAllQueries: true, anyMin: 0));
		}

		[TestMethod]
		public void QueryGroupEvaluator_AppliesTo_MatchAnyWithThreshold()
		{
			MockQueryNode q1 = new() { Predicate = _ => true };
			MockQueryNode q2 = new() { Predicate = _ => false };
			MockQueryNode q3 = new() { Predicate = _ => false };
			List<MockQueryNode> queries = new() { q1, q2, q3 };
			MockEntity dummy = new() { Id = 1 };

			Assert.IsTrue(QueryGroupEvaluator.AppliesTo(queries, dummy, matchAllQueries: false, anyMin: 0));
			Assert.IsFalse(QueryGroupEvaluator.AppliesTo(queries, dummy, matchAllQueries: false, anyMin: 2));

			q2.Predicate = _ => true;
			Assert.IsTrue(QueryGroupEvaluator.AppliesTo(queries, dummy, matchAllQueries: false, anyMin: 2));

			q3.Predicate = _ => true;
			Assert.IsTrue(QueryGroupEvaluator.AppliesTo(queries, dummy, matchAllQueries: false, anyMin: 2));
		}

		[TestMethod]
		public void QueryGroupEvaluator_Filter_MatchAll_CascadesAndShortCircuits()
		{
			int evalSecond = 0;
			int evalThird = 0;
			List<MockQueryNode> queries = new()
			{
				new MockQueryNode { Predicate = _ => false },
				new MockQueryNode { Predicate = _ => { evalSecond++; return true; } },
				new MockQueryNode { Predicate = _ => { evalThird++; return true; } }
			};

			List<MockEntity> candidates = new() { new MockEntity { Id = 1 }, new MockEntity { Id = 2 } };
			QueryGroupEvaluator.Filter(queries, ref candidates, matchAllQueries: true, anyMin: 0);

			Assert.AreEqual(0, candidates.Count);
			Assert.AreEqual(0, evalSecond);
			Assert.AreEqual(0, evalThird);
		}

		[TestMethod]
		public void QueryGroupEvaluator_Filter_MatchAny_FiltersCorrectly()
		{
			List<MockQueryNode> queries = new()
			{
				new MockQueryNode { Predicate = e => e.Id == 2 },
				new MockQueryNode { Predicate = e => e.Id == 7 }
			};

			MockEntity e2 = new() { Id = 2 };
			MockEntity e4 = new() { Id = 4 };
			MockEntity e7 = new() { Id = 7 };
			List<MockEntity> list = new() { e2, e4, e7 };

			QueryGroupEvaluator.Filter(queries, ref list, matchAllQueries: false, anyMin: 0);

			Assert.AreEqual(2, list.Count);
			CollectionAssert.Contains(list, e2);
			CollectionAssert.Contains(list, e7);
			CollectionAssert.DoesNotContain(list, e4);
		}

		[TestMethod]
		public void QueryGroupEvaluator_EmptyQueries_BoundaryBehaviors()
		{
			List<MockQueryNode> empty = new();
			MockEntity dummy = new() { Id = 1 };

			Assert.IsTrue(QueryGroupEvaluator.AppliesTo(empty, dummy, matchAllQueries: true, anyMin: 0));
			Assert.IsFalse(QueryGroupEvaluator.AppliesTo(empty, dummy, matchAllQueries: false, anyMin: 0));

			List<MockEntity> listAll = new() { dummy };
			List<MockEntity> listAny = new() { dummy };

			QueryGroupEvaluator.Filter(empty, ref listAll, matchAllQueries: true, anyMin: 0);
			Assert.AreEqual(1, listAll.Count);

			QueryGroupEvaluator.Filter(empty, ref listAny, matchAllQueries: false, anyMin: 0);
			Assert.AreEqual(0, listAny.Count);
		}

		[TestMethod]
		public void QueryGroupEvaluator_PruneNullsAndClone_SkipsNullEntries()
		{
			List<MockQueryNode> source = new() { null, new MockQueryNode(), null };
			int attached = 0;

			var cloned = QueryGroupEvaluator.CloneQueries(source, q => new MockQueryNode { Enabled = q.Enabled });
			Assert.AreEqual(1, cloned.Count);

			QueryGroupEvaluator.PruneNullsAndAttach(source, _ => attached++);
			Assert.AreEqual(1, source.Count);
			Assert.AreEqual(1, attached);
		}

		[TestMethod]
		public void QueryGroupEvaluator_Filter_IsThreadSafeAcrossParallelCalls()
		{
			List<MockQueryNode> queries = new()
			{
				new MockQueryNode { Predicate = e => e.Id % 2 == 0 },
				new MockQueryNode { Predicate = e => e.Id > 10 }
			};

			Parallel.For(0, 32, iteration =>
			{
				List<MockEntity> items = new()
				{
					new MockEntity { Id = 2 },
					new MockEntity { Id = 12 },
					new MockEntity { Id = 13 },
					new MockEntity { Id = 20 }
				};

				QueryGroupEvaluator.Filter(queries, ref items, matchAllQueries: true, anyMin: 0);
				Assert.AreEqual(2, items.Count, $"Iteration {iteration} returned unexpected count.");
				Assert.AreEqual(12, items[0].Id);
				Assert.AreEqual(20, items[1].Id);
			});
		}

		[TestMethod]
		public void QueryGroupEvaluator_Filter_SupportsNestedReentrantCalls()
		{
			List<MockQueryNode> innerQueries = new()
			{
				new MockQueryNode { Predicate = e => e.Id % 3 == 0 }
			};

			List<MockQueryNode> outerQueries = new()
			{
				new MockQueryNode
				{
					Predicate = e =>
					{
						List<MockEntity> nested = new()
						{
							new MockEntity { Id = e.Id },
							new MockEntity { Id = e.Id + 1 }
						};
						QueryGroupEvaluator.Filter(innerQueries, ref nested, matchAllQueries: true, anyMin: 0);
						return nested.Count > 0;
					}
				},
				new MockQueryNode { Predicate = e => e.Id >= 5 }
			};

			List<MockEntity> items = new()
			{
				new MockEntity { Id = 2 },
				new MockEntity { Id = 5 },
				new MockEntity { Id = 6 },
				new MockEntity { Id = 7 }
			};

			QueryGroupEvaluator.Filter(outerQueries, ref items, matchAllQueries: true, anyMin: 0);

			Assert.AreEqual(2, items.Count);
			Assert.AreEqual(5, items[0].Id); // nested contains 6 (divisible by 3)
			Assert.AreEqual(6, items[1].Id); // nested contains 6 (divisible by 3)
		}

		[TestMethod]
		public void QueryGroupEvaluator_Filter_RecoversScratchBuffersAfterException()
		{
			List<MockQueryNode> throwingQueries = new()
			{
				new MockQueryNode { Predicate = _ => throw new InvalidOperationException("Boom") }
			};
			List<MockEntity> firstBatch = new() { new MockEntity { Id = 1 } };

			Assert.ThrowsExactly<InvalidOperationException>(() =>
				QueryGroupEvaluator.Filter(throwingQueries, ref firstBatch, matchAllQueries: true, anyMin: 0));

			List<MockQueryNode> healthyQueries = new()
			{
				new MockQueryNode { Predicate = e => e.Id == 42 }
			};
			List<MockEntity> secondBatch = new() { new MockEntity { Id = 1 }, new MockEntity { Id = 42 } };
			QueryGroupEvaluator.Filter(healthyQueries, ref secondBatch, matchAllQueries: true, anyMin: 0);

			Assert.AreEqual(1, secondBatch.Count);
			Assert.AreEqual(42, secondBatch[0].Id);
		}
	}
}
