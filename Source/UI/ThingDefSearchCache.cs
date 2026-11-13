using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;

namespace TD_Find_Lib
{
	/// <summary>
	/// Represents a pre-processed search candidate for a <see cref="ThingDef"/> or a category "(Any)" option,
	/// storing normalized lower-case search strings to eliminate string allocations during filtering.
	/// </summary>
	public sealed class ThingSearchCandidate
	{
		/// <summary>
		/// Gets the underlying <see cref="ThingDef"/>, or <c>null</c> when this candidate represents a category "(Any)" option.
		/// </summary>
		public ThingDef Def { get; }

		/// <summary>
		/// Gets the category key if this candidate represents a category "(Any)" option; otherwise <c>null</c>.
		/// </summary>
		public string CategoryKey { get; }

		/// <summary>
		/// Gets a value indicating whether this candidate represents a category "(Any)" option.
		/// </summary>
		public bool IsCategory => CategoryKey != null;

		/// <summary>
		/// Gets the user-facing display label.
		/// </summary>
		public string Label { get; }

		/// <summary>
		/// Gets the lower-cased label used for fast ordinal searching.
		/// </summary>
		public string SearchLabel { get; }

		/// <summary>
		/// Gets the internal defName of the <see cref="ThingDef"/>, or an empty string for category options.
		/// </summary>
		public string DefName { get; }

		/// <summary>
		/// Gets the lower-cased defName used for fast ordinal searching.
		/// </summary>
		public string SearchDefName { get; }

		/// <summary>
		/// Gets the source Mod name that introduced this item, or an empty string for category options.
		/// </summary>
		public string ModName { get; }

		/// <summary>
		/// Gets the lower-cased Mod name used for fast ordinal searching.
		/// </summary>
		public string SearchModName { get; }

		/// <summary>
		/// Gets the category label of this item.
		/// </summary>
		public string CategoryName { get; }

		/// <summary>
		/// Gets the lower-cased category name used for fast ordinal searching.
		/// </summary>
		public string SearchCategory { get; }

		/// <summary>
		/// Initializes a new instance of the <see cref="ThingSearchCandidate"/> class for a <see cref="ThingDef"/>.
		/// </summary>
		/// <param name="def">The target <see cref="ThingDef"/>.</param>
		public ThingSearchCandidate(ThingDef def)
		{
			Def = def ?? throw new ArgumentNullException(nameof(def));
			CategoryKey = null;

			string label = null;
			try
			{
				label = def.LabelCap.RawText;
			}
			catch
			{
				label = def.label?.CapitalizeFirst();
			}

			if (string.IsNullOrEmpty(label))
				label = def.label ?? def.defName ?? "";

			Label = label;
			SearchLabel = label.ToLowerInvariant();

			DefName = def.defName ?? "";
			SearchDefName = DefName.ToLowerInvariant();

			ModName = def.modContentPack?.Name ?? "";
			SearchModName = ModName.ToLowerInvariant();

			string cat = "";
			try
			{
				cat = ThingQueryThingDefCategory.CategoryFor(def) ?? "";
			}
			catch
			{
				cat = "";
			}
			CategoryName = cat;
			SearchCategory = cat.ToLowerInvariant();
		}

		/// <summary>
		/// Initializes a new instance of the <see cref="ThingSearchCandidate"/> class for a category "(Any)" option.
		/// </summary>
		/// <param name="categoryKey">The category identifier matching <see cref="ThingQueryThingDefCategory.CategoryFor"/>.</param>
		/// <param name="displayLabel">The localized display label (e.g. "Weapons (Any)").</param>
		public ThingSearchCandidate(string categoryKey, string displayLabel)
		{
			if (string.IsNullOrEmpty(categoryKey))
				throw new ArgumentException("Category key must not be null or empty.", nameof(categoryKey));

			Def = null;
			CategoryKey = categoryKey;

			Label = string.IsNullOrEmpty(displayLabel) ? categoryKey : displayLabel;
			SearchLabel = Label.ToLowerInvariant();

			DefName = "";
			SearchDefName = "";

			ModName = "";
			SearchModName = "";

			CategoryName = categoryKey;
			SearchCategory = categoryKey.ToLowerInvariant();
		}

		/// <summary>
		/// Evaluates whether this item matches all the specified search terms using zero-allocation ordinal checks.
		/// </summary>
		/// <param name="searchTerms">The pre-lowercased search terms.</param>
		/// <returns><c>true</c> if all terms match; otherwise, <c>false</c>.</returns>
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
		/// Determines match priority for ordering:
		/// 0: Exact match with label or defName
		/// 1: Label starts with term
		/// 2: DefName starts with term
		/// 3: Substring match
		/// </summary>
		/// <param name="primaryTerm">The primary query term.</param>
		/// <returns>Integer priority level (lower values denote higher precedence).</returns>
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
	/// Thread-safe caching service managing <see cref="ThingSearchCandidate"/> instances.
	/// Guarantees that metadata parsing and lower-case normalization are performed at most once per <see cref="ThingDef"/>.
	/// </summary>
	public static class ThingDefSearchCache
	{
		private static readonly Dictionary<ThingDef, ThingSearchCandidate> s_cache = new();
		private static readonly Dictionary<(string categoryKey, string displayLabel), ThingSearchCandidate> s_categoryCache = new();
		private static readonly object s_lock = new();

		/// <summary>
		/// Retrieves an existing <see cref="ThingSearchCandidate"/> or creates and caches a new one.
		/// </summary>
		/// <param name="def">The target <see cref="ThingDef"/>.</param>
		/// <returns>The cached candidate instance, or null if <paramref name="def"/> is null.</returns>
		public static ThingSearchCandidate GetOrCreate(ThingDef def)
		{
			if (def == null)
				return null;

			lock (s_lock)
			{
				if (!s_cache.TryGetValue(def, out var candidate))
				{
					candidate = new ThingSearchCandidate(def);
					s_cache[def] = candidate;
				}
				return candidate;
			}
		}

		/// <summary>
		/// Retrieves an existing category "(Any)" <see cref="ThingSearchCandidate"/> or creates and caches a new one.
		/// </summary>
		/// <param name="categoryKey">The category key.</param>
		/// <param name="displayLabel">The display label shown in the list.</param>
		/// <returns>The cached category candidate instance, or null if <paramref name="categoryKey"/> is null or empty.</returns>
		public static ThingSearchCandidate GetOrCreateCategory(string categoryKey, string displayLabel)
		{
			if (string.IsNullOrEmpty(categoryKey))
				return null;

			string normalizedLabel = string.IsNullOrEmpty(displayLabel) ? categoryKey : displayLabel;
			var key = (categoryKey, normalizedLabel);

			lock (s_lock)
			{
				if (!s_categoryCache.TryGetValue(key, out var candidate))
				{
					candidate = new ThingSearchCandidate(categoryKey, normalizedLabel);
					s_categoryCache[key] = candidate;
				}
				return candidate;
			}
		}

		/// <summary>
		/// Transforms an enumerable of <see cref="ThingDef"/> into a list of <see cref="ThingSearchCandidate"/> instances,
		/// filtering out invalid defs.
		/// </summary>
		/// <param name="defs">The sequence of defs to convert.</param>
		/// <returns>A list of cached search candidates.</returns>
		public static List<ThingSearchCandidate> GetCandidates(IEnumerable<ThingDef> defs)
		{
			var list = new List<ThingSearchCandidate>();
			if (defs == null)
				return list;

			foreach (var def in defs)
			{
				if (def != null && ThingQuery.ValidDef(def))
				{
					list.Add(GetOrCreate(def));
				}
			}
			return list;
		}

		/// <summary>
		/// Extracts unique category "(Any)" candidates from a sequence of <see cref="ThingDef"/> candidates.
		/// </summary>
		/// <param name="defCandidates">The source <see cref="ThingDef"/> candidates.</param>
		/// <param name="anyLabel">Localized text for "Any" (e.g. from <c>TD.AnyOption</c>).</param>
		/// <returns>A list of distinct category "(Any)" candidates.</returns>
		public static List<ThingSearchCandidate> GetCategoryCandidates(
			IEnumerable<ThingSearchCandidate> defCandidates,
			string anyLabel = "Any")
		{
			var list = new List<ThingSearchCandidate>();
			if (defCandidates == null)
				return list;

			string effectiveAnyLabel = string.IsNullOrEmpty(anyLabel) ? "Any" : anyLabel;
			var seenCategories = new HashSet<string>();

			foreach (var candidate in defCandidates)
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
		/// Builds a sorted candidate list from <paramref name="defs"/>, optionally prepending category "(Any)" candidates.
		/// </summary>
		/// <param name="defs">The sequence of <see cref="ThingDef"/> options.</param>
		/// <param name="includeCategories">Whether to include category "(Any)" options at the start of the list.</param>
		/// <param name="anyLabel">Localized text for "Any" (e.g. from <c>TD.AnyOption</c>).</param>
		/// <returns>A combined list with sorted category candidates (if requested) followed by sorted def candidates.</returns>
		public static List<ThingSearchCandidate> GetCandidatesWithCategories(
			IEnumerable<ThingDef> defs,
			bool includeCategories,
			string anyLabel = "Any")
		{
			List<ThingSearchCandidate> defCandidates = GetCandidates(defs);
			defCandidates.Sort(CompareByLabel);

			if (!includeCategories || defCandidates.Count == 0)
				return defCandidates;

			List<ThingSearchCandidate> categoryCandidates = GetCategoryCandidates(defCandidates, anyLabel);
			categoryCandidates.Sort(CompareByLabel);

			var combined = new List<ThingSearchCandidate>(categoryCandidates.Count + defCandidates.Count);
			combined.AddRange(categoryCandidates);
			combined.AddRange(defCandidates);
			return combined;
		}

		private static int CompareByLabel(ThingSearchCandidate a, ThingSearchCandidate b) =>
			string.Compare(a.Label, b.Label, StringComparison.CurrentCultureIgnoreCase);

		/// <summary>
		/// Clears the candidate cache. Useful during tests or when mod definitions reload.
		/// </summary>
		public static void ClearCache()
		{
			lock (s_lock)
			{
				s_cache.Clear();
				s_categoryCache.Clear();
			}
		}
	}

	/// <summary>
	/// High-performance filtering utility for <see cref="ThingSearchCandidate"/> collections.
	/// Executes multi-term AND searches with zero string allocations and bucket-based O(N) priority ordering.
	/// </summary>
	public static class ThingDefSearchFilter
	{
		/// <summary>
		/// Filters the candidate list according to the specified search query, populating the reusable output list.
		/// </summary>
		/// <param name="source">The source candidate list.</param>
		/// <param name="filterText">The raw query string entered by the user.</param>
		/// <param name="output">The destination list to populate with matching candidates.</param>
		public static void Filter(
			List<ThingSearchCandidate> source,
			string filterText,
			List<ThingSearchCandidate> output)
		{
			if (output == null)
				throw new ArgumentNullException(nameof(output));

			output.Clear();
			if (source == null || source.Count == 0)
				return;

			string trimmed = (filterText ?? "").Trim();
			if (trimmed.Length == 0)
			{
				output.AddRange(source);
				return;
			}

			string[] terms = trimmed.ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			if (terms.Length == 0)
			{
				output.AddRange(source);
				return;
			}

			string primaryTerm = terms[0];

			// Distribute matches into 3 buckets for single-pass O(N) prioritization
			// without incurring O(N log N) comparison overhead or string re-allocations.
			var bucketExact = new List<ThingSearchCandidate>();
			var bucketPrefix = new List<ThingSearchCandidate>();
			var bucketContains = new List<ThingSearchCandidate>();

			for (int i = 0; i < source.Count; i++)
			{
				var candidate = source[i];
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
	}
}
