using System;
using System.Collections.Generic;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Represents a pre-processed search candidate for a <see cref="ThingDef"/> or a category "(Any)" option,
	/// inheriting core normalized search and priority matching from <see cref="SearchCandidateEntry"/>.
	/// </summary>
	public sealed class ThingSearchCandidate : SearchCandidateEntry
	{
		/// <summary>
		/// Gets the underlying <see cref="ThingDef"/>, or <c>null</c> when this candidate represents a category "(Any)" option.
		/// </summary>
		public ThingDef Def { get; }

		/// <summary>
		/// Initializes a new instance of the <see cref="ThingSearchCandidate"/> class for a <see cref="ThingDef"/>.
		/// </summary>
		public ThingSearchCandidate(ThingDef def)
			: base(
				ExtractLabel(def ?? throw new ArgumentNullException(nameof(def))),
				def.defName,
				def.modContentPack?.Name,
				ExtractCategory(def))
		{
			Def = def;
		}

		/// <summary>
		/// Initializes a new instance of the <see cref="ThingSearchCandidate"/> class for a category "(Any)" option.
		/// </summary>
		public ThingSearchCandidate(string categoryKey, string displayLabel)
			: base(categoryKey, displayLabel)
		{
			Def = null;
		}

		private static string ExtractLabel(ThingDef def)
		{
			string label = null;
			try
			{
				label = def.LabelCap.RawText;
			}
			catch
			{
				label = def.label?.CapitalizeFirst();
			}

			return string.IsNullOrEmpty(label) ? (def.label ?? def.defName ?? string.Empty) : label;
		}

		private static string ExtractCategory(ThingDef def)
		{
			try
			{
				return ThingQueryThingDefCategory.CategoryFor(def) ?? string.Empty;
			}
			catch
			{
				return string.Empty;
			}
		}
	}

	/// <summary>
	/// Thread-safe caching service managing <see cref="ThingSearchCandidate"/> instances via <see cref="SearchCandidateCacheCore{TKey, TCandidate}"/>.
	/// </summary>
	public static class ThingDefSearchCache
	{
		private static readonly SearchCandidateCacheCore<ThingDef, ThingSearchCandidate> s_core = new(
			def => new ThingSearchCandidate(def),
			(categoryKey, displayLabel) => new ThingSearchCandidate(categoryKey, displayLabel));

		/// <summary>Retrieves an existing <see cref="ThingSearchCandidate"/> or creates and caches a new one.</summary>
		public static ThingSearchCandidate GetOrCreate(ThingDef def) => s_core.GetOrCreate(def);

		/// <summary>Retrieves an existing category "(Any)" <see cref="ThingSearchCandidate"/> or creates and caches a new one.</summary>
		public static ThingSearchCandidate GetOrCreateCategory(string categoryKey, string displayLabel) =>
			s_core.GetOrCreateCategory(categoryKey, displayLabel);

		/// <summary>Transforms <paramref name="defs"/> into valid cached <see cref="ThingSearchCandidate"/> instances.</summary>
		public static List<ThingSearchCandidate> GetCandidates(IEnumerable<ThingDef> defs) =>
			s_core.GetCandidates(defs, ThingQuery.ValidDef);

		/// <summary>Extracts unique category "(Any)" candidates from <paramref name="defCandidates"/>.</summary>
		public static List<ThingSearchCandidate> GetCategoryCandidates(
			IEnumerable<ThingSearchCandidate> defCandidates,
			string anyLabel = "Any") =>
			s_core.GetCategoryCandidates(defCandidates, anyLabel);

		/// <summary>Builds a sorted candidate list from <paramref name="defs"/>, optionally prepending category "(Any)" candidates.</summary>
		public static List<ThingSearchCandidate> GetCandidatesWithCategories(
			IEnumerable<ThingDef> defs,
			bool includeCategories,
			string anyLabel = "Any") =>
			s_core.GetCandidatesWithCategories(defs, includeCategories, anyLabel, ThingQuery.ValidDef);

		/// <summary>Clears the candidate cache.</summary>
		public static void ClearCache() => s_core.ClearCache();
	}

	/// <summary>
	/// High-performance filtering utility delegating to <see cref="SearchCandidateFilterCore"/>.
	/// </summary>
	public static class ThingDefSearchFilter
	{
		/// <summary>
		/// Filters the candidate list according to <paramref name="filterText"/>, populating <paramref name="output"/>.
		/// </summary>
		public static void Filter(
			List<ThingSearchCandidate> source,
			string filterText,
			List<ThingSearchCandidate> output) =>
			SearchCandidateFilterCore.Filter(source, filterText, output);
	}
}
