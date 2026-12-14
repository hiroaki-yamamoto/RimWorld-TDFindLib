using System;
using System.Collections.Generic;

namespace TD_Find_Lib
{
	/// <summary>
	/// Pre-processed search candidate entry storing normalized lowercase strings
	/// for fast zero-allocation multi-term filtering and 3-bucket priority sorting.
	/// </summary>
	public class SearchCandidateEntry
	{
		/// <summary>Gets the category key when this entry represents a category "(Any)" option; otherwise <c>null</c>.</summary>
		public string CategoryKey { get; }

		/// <summary>Gets whether this entry represents a category "(Any)" option.</summary>
		public bool IsCategory => CategoryKey != null;

		/// <summary>Gets the user-facing display label.</summary>
		public string Label { get; }

		/// <summary>Gets the lower-cased label used for ordinal substring checks.</summary>
		public string SearchLabel { get; }

		/// <summary>Gets the internal definition name (empty for category options).</summary>
		public string DefName { get; }

		/// <summary>Gets the lower-cased definition name.</summary>
		public string SearchDefName { get; }

		/// <summary>Gets the originating mod name (empty for category options).</summary>
		public string ModName { get; }

		/// <summary>Gets the lower-cased mod name.</summary>
		public string SearchModName { get; }

		/// <summary>Gets the category display name.</summary>
		public string CategoryName { get; }

		/// <summary>Gets the lower-cased category name.</summary>
		public string SearchCategory { get; }

		/// <summary>
		/// Initializes an item candidate entry from normalized metadata strings.
		/// </summary>
		public SearchCandidateEntry(string label, string defName, string modName, string categoryName)
		{
			CategoryKey = null;

			Label = label ?? defName ?? string.Empty;
			SearchLabel = Label.ToLowerInvariant();

			DefName = defName ?? string.Empty;
			SearchDefName = DefName.ToLowerInvariant();

			ModName = modName ?? string.Empty;
			SearchModName = ModName.ToLowerInvariant();

			CategoryName = categoryName ?? string.Empty;
			SearchCategory = CategoryName.ToLowerInvariant();
		}

		/// <summary>
		/// Initializes a category "(Any)" candidate entry.
		/// </summary>
		/// <exception cref="ArgumentException">Thrown when <paramref name="categoryKey"/> is null or empty.</exception>
		public SearchCandidateEntry(string categoryKey, string displayLabel)
		{
			if (string.IsNullOrEmpty(categoryKey))
				throw new ArgumentException("Category key must not be null or empty.", nameof(categoryKey));

			CategoryKey = categoryKey;

			Label = string.IsNullOrEmpty(displayLabel) ? categoryKey : displayLabel;
			SearchLabel = Label.ToLowerInvariant();

			DefName = string.Empty;
			SearchDefName = string.Empty;

			ModName = string.Empty;
			SearchModName = string.Empty;

			CategoryName = categoryKey;
			SearchCategory = categoryKey.ToLowerInvariant();
		}

		/// <summary>
		/// Evaluates whether this candidate matches every non-whitespace search term across label, defName, modName, or category.
		/// </summary>
		public bool Matches(string[] searchTerms)
		{
			if (searchTerms == null || searchTerms.Length == 0)
				return true;

			for (int i = 0; i < searchTerms.Length; i++)
			{
				string term = searchTerms[i];
				if (string.IsNullOrWhiteSpace(term))
					continue;

				if (SearchLabel.IndexOf(term, StringComparison.Ordinal) < 0 &&
					SearchDefName.IndexOf(term, StringComparison.Ordinal) < 0 &&
					SearchModName.IndexOf(term, StringComparison.Ordinal) < 0 &&
					SearchCategory.IndexOf(term, StringComparison.Ordinal) < 0)
				{
					return false;
				}
			}

			return true;
		}

		/// <summary>
		/// Determines match priority:
		/// 0 = exact label/defName, 1 = label prefix, 2 = defName prefix, 3 = substring match.
		/// </summary>
		public int GetMatchPriority(string primaryTerm)
		{
			if (string.IsNullOrEmpty(primaryTerm))
				return 3;

			if (SearchLabel.Equals(primaryTerm, StringComparison.Ordinal) || SearchDefName.Equals(primaryTerm, StringComparison.Ordinal))
				return 0;

			if (SearchLabel.StartsWith(primaryTerm, StringComparison.Ordinal))
				return 1;

			if (SearchDefName.StartsWith(primaryTerm, StringComparison.Ordinal))
				return 2;

			return 3;
		}
	}

	/// <summary>
	/// Thread-safe cache managing item and category <see cref="SearchCandidateEntry"/> instances keyed by <typeparamref name="TKey"/>.
	/// </summary>
	/// <typeparam name="TKey">The item definition key type.</typeparam>
	/// <typeparam name="TCandidate">The concrete candidate entry type.</typeparam>
	public sealed class SearchCandidateCacheCore<TKey, TCandidate>
		where TKey : class
		where TCandidate : SearchCandidateEntry
	{
		private readonly Dictionary<TKey, TCandidate> _itemCache = new();
		private readonly Dictionary<(string categoryKey, string displayLabel), TCandidate> _categoryCache = new();
		private readonly object _lock = new();
		private readonly Func<TKey, TCandidate> _itemFactory;
		private readonly Func<string, string, TCandidate> _categoryFactory;

		/// <summary>
		/// Initializes a new thread-safe candidate cache.
		/// </summary>
		public SearchCandidateCacheCore(
			Func<TKey, TCandidate> itemFactory,
			Func<string, string, TCandidate> categoryFactory)
		{
			_itemFactory = itemFactory ?? throw new ArgumentNullException(nameof(itemFactory));
			_categoryFactory = categoryFactory ?? throw new ArgumentNullException(nameof(categoryFactory));
		}

		/// <summary>Gets or creates a cached candidate for <paramref name="key"/>.</summary>
		public TCandidate GetOrCreate(TKey key)
		{
			if (key == null)
				return null;

			lock (_lock)
			{
				if (!_itemCache.TryGetValue(key, out TCandidate candidate))
				{
					candidate = _itemFactory(key);
					_itemCache[key] = candidate;
				}
				return candidate;
			}
		}

		/// <summary>Gets or creates a cached category "(Any)" candidate.</summary>
		public TCandidate GetOrCreateCategory(string categoryKey, string displayLabel)
		{
			if (string.IsNullOrEmpty(categoryKey))
				return null;

			string normalizedLabel = string.IsNullOrEmpty(displayLabel) ? categoryKey : displayLabel;
			var cacheKey = (categoryKey, normalizedLabel);

			lock (_lock)
			{
				if (!_categoryCache.TryGetValue(cacheKey, out TCandidate candidate))
				{
					candidate = _categoryFactory(categoryKey, normalizedLabel);
					_categoryCache[cacheKey] = candidate;
				}
				return candidate;
			}
		}

		/// <summary>Converts <paramref name="keys"/> into candidates, filtering with <paramref name="isValid"/>.</summary>
		public List<TCandidate> GetCandidates(IEnumerable<TKey> keys, Func<TKey, bool> isValid = null)
		{
			List<TCandidate> list = new();
			if (keys == null)
				return list;

			foreach (TKey key in keys)
			{
				if (key != null && (isValid == null || isValid(key)))
				{
					list.Add(GetOrCreate(key));
				}
			}
			return list;
		}

		/// <summary>Extracts unique category "(Any)" candidates from <paramref name="itemCandidates"/>.</summary>
		public List<TCandidate> GetCategoryCandidates(
			IEnumerable<TCandidate> itemCandidates,
			string anyLabel = "Any")
		{
			List<TCandidate> list = new();
			if (itemCandidates == null)
				return list;

			string effectiveAnyLabel = string.IsNullOrEmpty(anyLabel) ? "Any" : anyLabel;
			HashSet<string> seenCategories = new();

			foreach (TCandidate candidate in itemCandidates)
			{
				string category = candidate?.CategoryName;
				if (!string.IsNullOrEmpty(category) && seenCategories.Add(category))
				{
					string displayLabel = $"{category} ({effectiveAnyLabel})";
					list.Add(GetOrCreateCategory(category, displayLabel));
				}
			}

			return list;
		}

		/// <summary>
		/// Builds a label-sorted candidate list, optionally prepending sorted category "(Any)" candidates.
		/// </summary>
		public List<TCandidate> GetCandidatesWithCategories(
			IEnumerable<TKey> keys,
			bool includeCategories,
			string anyLabel = "Any",
			Func<TKey, bool> isValid = null)
		{
			List<TCandidate> itemCandidates = GetCandidates(keys, isValid);
			itemCandidates.Sort(CompareByLabel);

			if (!includeCategories || itemCandidates.Count == 0)
				return itemCandidates;

			List<TCandidate> categoryCandidates = GetCategoryCandidates(itemCandidates, anyLabel);
			categoryCandidates.Sort(CompareByLabel);

			List<TCandidate> combined = new(categoryCandidates.Count + itemCandidates.Count);
			combined.AddRange(categoryCandidates);
			combined.AddRange(itemCandidates);
			return combined;
		}

		/// <summary>Clears both item and category caches.</summary>
		public void ClearCache()
		{
			lock (_lock)
			{
				_itemCache.Clear();
				_categoryCache.Clear();
			}
		}

		private static int CompareByLabel(TCandidate a, TCandidate b) =>
			string.Compare(a.Label, b.Label, StringComparison.CurrentCultureIgnoreCase);
	}

	/// <summary>
	/// Single-pass O(N) 3-bucket priority filter over <see cref="SearchCandidateEntry"/> lists.
	/// </summary>
	public static class SearchCandidateFilterCore
	{
		private static readonly char[] SpaceSeparator = { ' ' };

		/// <summary>
		/// Filters <paramref name="source"/> by whitespace-separated terms in <paramref name="filterText"/>
		/// and populates <paramref name="output"/> ordered by match priority (exact &gt; prefix &gt; contains).
		/// </summary>
		public static void Filter<TCandidate>(
			IReadOnlyList<TCandidate> source,
			string filterText,
			List<TCandidate> output)
			where TCandidate : SearchCandidateEntry
		{
			if (output == null)
				throw new ArgumentNullException(nameof(output));

			output.Clear();
			if (source == null || source.Count == 0)
				return;

			string trimmed = (filterText ?? string.Empty).Trim();
			if (trimmed.Length == 0)
			{
				AddAll(source, output);
				return;
			}

			string[] terms = trimmed.ToLowerInvariant().Split(SpaceSeparator, StringSplitOptions.RemoveEmptyEntries);
			if (terms.Length == 0)
			{
				AddAll(source, output);
				return;
			}

			string primaryTerm = terms[0];
			List<TCandidate> bucketExact = new();
			List<TCandidate> bucketPrefix = new();
			List<TCandidate> bucketContains = new();

			for (int i = 0; i < source.Count; i++)
			{
				TCandidate candidate = source[i];
				if (!candidate.Matches(terms))
					continue;

				int priority = candidate.GetMatchPriority(primaryTerm);
				if (priority == 0)
					bucketExact.Add(candidate);
				else if (priority == 1 || priority == 2)
					bucketPrefix.Add(candidate);
				else
					bucketContains.Add(candidate);
			}

			output.AddRange(bucketExact);
			output.AddRange(bucketPrefix);
			output.AddRange(bucketContains);
		}

		private static void AddAll<TCandidate>(IReadOnlyList<TCandidate> source, List<TCandidate> output)
		{
			if (source is List<TCandidate> list)
			{
				output.AddRange(list);
				return;
			}

			for (int i = 0; i < source.Count; i++)
				output.Add(source[i]);
		}
	}
}
