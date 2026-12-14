using System;
using System.Collections.Generic;

namespace TD_Find_Lib
{
	/// <summary>
	/// Abstraction for a single filter predicate node evaluated against candidate items of type <typeparamref name="TItem"/>.
	/// </summary>
	/// <typeparam name="TItem">The item type evaluated by the query.</typeparam>
	public interface IQueryFilterNode<in TItem>
	{
		/// <summary>Gets whether this query node is currently active.</summary>
		bool Enabled { get; }

		/// <summary>Gets whether matching items are included (<c>true</c>) or excluded (<c>false</c>, logical NOT).</summary>
		bool Include { get; }

		/// <summary>Evaluates the raw filter condition directly on <paramref name="item"/> without negation.</summary>
		bool AppliesDirectlyTo(TItem item);

		/// <summary>Evaluates the query against <paramref name="item"/>, applying inner-item fallback and negation.</summary>
		bool AppliesTo(TItem item);
	}

	/// <summary>
	/// Evaluates single <see cref="IQueryFilterNode{TItem}"/> nodes including inner-item unpacking and include/exclude negation.
	/// </summary>
	public static class QueryFilterEvaluator
	{
		/// <summary>
		/// Evaluates <paramref name="node"/> against <paramref name="item"/>, checking an optional unwrapped inner item
		/// before applying <see cref="IQueryFilterNode{TItem}.Include"/> negation.
		/// </summary>
		public static bool AppliesTo<TItem>(
			IQueryFilterNode<TItem> node,
			TItem item,
			Func<TItem, TItem> innerItemResolver = null)
			where TItem : class
		{
			bool applies = node.AppliesDirectlyTo(item);
			if (!applies && innerItemResolver != null)
			{
				TItem inner = innerItemResolver(item);
				if (inner != null && !ReferenceEquals(inner, item))
				{
					applies = node.AppliesDirectlyTo(inner);
				}
			}

			return applies == node.Include;
		}

		/// <summary>
		/// Clears <paramref name="outList"/> and appends every item in <paramref name="inList"/> satisfying <paramref name="node"/>.
		/// </summary>
		public static void Apply<TItem>(IQueryFilterNode<TItem> node, IReadOnlyList<TItem> inList, List<TItem> outList)
		{
			outList.Clear();

			int count = inList.Count;
			for (int i = 0; i < count; i++)
			{
				TItem item = inList[i];
				if (node.AppliesTo(item))
					outList.Add(item);
			}
		}
	}

	/// <summary>
	/// Thread-safe, low-allocation evaluator for composite query collections supporting ALL, ANY, and Any-X-of logic.
	/// </summary>
	public static class QueryGroupEvaluator
	{
		private static class ScratchBuffers<TQuery, TItem>
		{
			private const int MaxPooledBuffers = 8;

			[ThreadStatic]
			private static Stack<List<TQuery>> s_enabledQueriesPool;

			[ThreadStatic]
			private static Stack<List<TItem>> s_filteredItemsPool;

			public static List<TQuery> RentEnabledQueries()
			{
				Stack<List<TQuery>> pool = s_enabledQueriesPool;
				if (pool != null && pool.Count > 0)
					return pool.Pop();
				return new List<TQuery>();
			}

			public static void ReturnEnabledQueries(List<TQuery> list)
			{
				list.Clear();
				s_enabledQueriesPool ??= new Stack<List<TQuery>>();
				if (s_enabledQueriesPool.Count < MaxPooledBuffers)
					s_enabledQueriesPool.Push(list);
			}

			public static List<TItem> RentFilteredItems()
			{
				Stack<List<TItem>> pool = s_filteredItemsPool;
				if (pool != null && pool.Count > 0)
					return pool.Pop();
				return new List<TItem>();
			}

			public static void ReturnFilteredItems(List<TItem> list)
			{
				list.Clear();
				s_filteredItemsPool ??= new Stack<List<TItem>>();
				if (s_filteredItemsPool.Count < MaxPooledBuffers)
					s_filteredItemsPool.Push(list);
			}
		}

		/// <summary>
		/// Evaluates whether <paramref name="item"/> satisfies the composite query collection.
		/// </summary>
		/// <remarks>
		/// Time Complexity: Best-case O(1) via short-circuiting; worst-case O(K) where K is query count.
		/// Space Complexity: O(1) auxiliary heap allocations.
		/// </remarks>
		public static bool AppliesTo<TQuery, TItem>(
			IList<TQuery> queries,
			TItem item,
			bool matchAllQueries,
			int anyMin)
			where TQuery : class, IQueryFilterNode<TItem>
		{
			int count = queries?.Count ?? 0;
			if (count == 0)
				return matchAllQueries;

			if (matchAllQueries)
			{
				for (int i = 0; i < count; i++)
				{
					TQuery q = queries[i];
					if (q != null && q.Enabled && !q.AppliesTo(item))
						return false;
				}
				return true;
			}

			int target = anyMin <= 0 ? 1 : anyMin;
			int matched = 0;
			for (int i = 0; i < count; i++)
			{
				TQuery q = queries[i];
				if (q != null && q.Enabled && q.AppliesTo(item))
				{
					if (++matched == target)
						return true;
				}

				// Early pruning: remaining queries cannot reach the required match threshold
				if (matched + (count - 1 - i) < target)
					return false;
			}
			return false;
		}

		/// <summary>
		/// Filters <paramref name="items"/> in-place/via thread-local pooled buffer swap against <paramref name="queries"/>.
		/// </summary>
		/// <remarks>
		/// Thread-safe and re-entrant via <see cref="ThreadStaticAttribute"/> pooled buffers with O(1) amortized auxiliary allocations.
		/// Guarantees scratch buffers are cleared and returned even if a query throws.
		/// </remarks>
		public static void Filter<TQuery, TItem>(
			IList<TQuery> queries,
			ref List<TItem> items,
			bool matchAllQueries,
			int anyMin)
			where TQuery : class, IQueryFilterNode<TItem>
		{
			if (items == null || items.Count == 0)
				return;

			List<TQuery> enabledQueries = ScratchBuffers<TQuery, TItem>.RentEnabledQueries();
			List<TItem> filtered = ScratchBuffers<TQuery, TItem>.RentFilteredItems();

			try
			{
				int queryCount = queries?.Count ?? 0;
				for (int i = 0; i < queryCount; i++)
				{
					TQuery q = queries[i];
					if (q != null && q.Enabled)
						enabledQueries.Add(q);
				}

				int enabledCount = enabledQueries.Count;
				if (enabledCount == 0)
				{
					// In ALL mode, zero active constraints passes all items; in ANY mode, nothing matches.
					if (!matchAllQueries)
						items.Clear();
					return;
				}

				if (matchAllQueries)
				{
					for (int i = 0; i < enabledCount; i++)
					{
						QueryFilterEvaluator.Apply(enabledQueries[i], items, filtered);
						(items, filtered) = (filtered, items);

						// Early exit once intermediate candidate list becomes empty
						if (items.Count == 0)
							break;
					}
				}
				else
				{
					filtered.Clear();
					int target = anyMin <= 0 ? 1 : anyMin;
					int itemCount = items.Count;

					for (int i = 0; i < itemCount; i++)
					{
						TItem item = items[i];
						int matchCount = 0;

						for (int j = 0; j < enabledCount; j++)
						{
							if (enabledQueries[j].AppliesTo(item))
							{
								if (++matchCount == target)
								{
									filtered.Add(item);
									break;
								}
							}

							if (matchCount + (enabledCount - 1 - j) < target)
								break;
						}
					}

					(items, filtered) = (filtered, items);
				}
			}
			finally
			{
				ScratchBuffers<TQuery, TItem>.ReturnEnabledQueries(enabledQueries);
				ScratchBuffers<TQuery, TItem>.ReturnFilteredItems(filtered);
			}
		}

		/// <summary>
		/// Removes <c>null</c> entries from <paramref name="queries"/> and invokes <paramref name="onValidQuery"/> on remaining elements.
		/// </summary>
		public static void PruneNullsAndAttach<TQuery>(List<TQuery> queries, Action<TQuery> onValidQuery = null)
			where TQuery : class
		{
			if (queries == null)
				return;

			queries.RemoveAll(q => q == null);
			if (onValidQuery != null)
			{
				for (int i = 0; i < queries.Count; i++)
					onValidQuery(queries[i]);
			}
		}

		/// <summary>
		/// Clones non-null queries from <paramref name="source"/> into a new list using <paramref name="cloneFactory"/>.
		/// </summary>
		public static List<TQuery> CloneQueries<TQuery>(IEnumerable<TQuery> source, Func<TQuery, TQuery> cloneFactory)
			where TQuery : class
		{
			List<TQuery> result = new();
			if (source == null || cloneFactory == null)
				return result;

			foreach (TQuery query in source)
			{
				if (query != null)
					result.Add(cloneFactory(query));
			}

			return result;
		}
	}
}
