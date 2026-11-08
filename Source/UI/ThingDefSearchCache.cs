using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;

namespace TD_Find_Lib
{
	/// <summary>
	/// Represents a pre-processed search candidate for a <see cref="ThingDef"/>,
	/// storing normalized lower-case search strings to eliminate string allocations during filtering.
	/// </summary>
	public sealed class ThingSearchCandidate
	{
		/// <summary>
		/// Gets the underlying <see cref="ThingDef"/>.
		/// </summary>
		public ThingDef Def { get; }

		/// <summary>
		/// Gets the user-facing display label.
		/// </summary>
		public string Label { get; }

		/// <summary>
		/// Gets the lower-cased label used for fast ordinal searching.
		/// </summary>
		public string SearchLabel { get; }

		/// <summary>
		/// Gets the internal defName of the <see cref="ThingDef"/>.
		/// </summary>
		public string DefName { get; }

		/// <summary>
		/// Gets the lower-cased defName used for fast ordinal searching.
		/// </summary>
		public string SearchDefName { get; }

		/// <summary>
		/// Gets the source Mod name that introduced this item.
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
		/// Initializes a new instance of the <see cref="ThingSearchCandidate"/> class.
		/// </summary>
		/// <param name="def">The target <see cref="ThingDef"/>.</param>
		public ThingSearchCandidate(ThingDef def)
		{
			Def = def ?? throw new ArgumentNullException(nameof(def));
			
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
		/// Clears the candidate cache. Useful during tests or when mod definitions reload.
		/// </summary>
		public static void ClearCache()
		{
			lock (s_lock)
			{
				s_cache.Clear();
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
