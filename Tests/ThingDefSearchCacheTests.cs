using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;
using Verse;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying <see cref="ThingSearchCandidate"/>, <see cref="ThingDefSearchCache"/>,
	/// and <see cref="ThingDefSearchFilter"/> components.
	/// Validates performance-critical zero-allocation searching, multi-term AND matching,
	/// case-insensitivity, and priority sorting.
	/// </summary>
	[TestClass]
	public class ThingDefSearchCacheTests
	{
		[TestInitialize]
		public void Setup()
		{
			ThingDefSearchCache.ClearCache();
		}

		[TestCleanup]
		public void Cleanup()
		{
			ThingDefSearchCache.ClearCache();
		}

		private static ThingDef CreateMockDef(string defName, string label)
		{
			return new ThingDef
			{
				defName = defName,
				label = label
			};
		}

		#region ThingSearchCandidate Tests

		[TestMethod]
		public void Candidate_Constructor_InitializesNormalizedProperties()
		{
			ThingDef def = CreateMockDef("WoodLog", "Wood log");
			ThingSearchCandidate candidate = new(def);

			Assert.AreSame(def, candidate.Def);
			Assert.AreEqual("Wood log", candidate.Label);
			Assert.AreEqual("wood log", candidate.SearchLabel);
			Assert.AreEqual("WoodLog", candidate.DefName);
			Assert.AreEqual("woodlog", candidate.SearchDefName);
		}

		[TestMethod]
		public void Candidate_Matches_SingleTerm_CaseInsensitive()
		{
			ThingDef def = CreateMockDef("SteelSword", "Steel Gladius");
			ThingSearchCandidate candidate = new(def);

			Assert.IsTrue(candidate.Matches(new[] { "gladius" }));
			Assert.IsTrue(candidate.Matches(new[] { "steel" }));
			Assert.IsTrue(candidate.Matches(new[] { "sword" })); // matches defName
			Assert.IsFalse(candidate.Matches(new[] { "plasteel" }));
		}

		[TestMethod]
		public void Candidate_Matches_MultiTerm_AndCondition()
		{
			ThingDef def = CreateMockDef("Gun_AssaultRifle", "Assault rifle");
			ThingSearchCandidate candidate = new(def);

			// All terms match
			Assert.IsTrue(candidate.Matches(new[] { "assault", "rifle" }));
			Assert.IsTrue(candidate.Matches(new[] { "gun", "rifle" }));

			// One term does not match
			Assert.IsFalse(candidate.Matches(new[] { "assault", "pistol" }));
			Assert.IsFalse(candidate.Matches(new[] { "sniper", "rifle" }));
		}

		[TestMethod]
		public void Candidate_Matches_EmptyOrNullTerms_ReturnsTrue()
		{
			ThingDef def = CreateMockDef("MealSimple", "Simple meal");
			ThingSearchCandidate candidate = new(def);

			Assert.IsTrue(candidate.Matches(null));
			Assert.IsTrue(candidate.Matches(Array.Empty<string>()));
			Assert.IsTrue(candidate.Matches(new[] { "", "   " }));
		}

		[TestMethod]
		public void Candidate_GetMatchPriority_CorrectOrder()
		{
			ThingDef exact = CreateMockDef("Wood", "Wood");
			ThingDef prefix = CreateMockDef("WoodLog", "Wood Log");
			ThingDef defPrefix = CreateMockDef("WoodPlank", "Plank");
			ThingDef contains = CreateMockDef("PetrifiedWood", "Petrified Wood");

			ThingSearchCandidate cExact = new(exact);
			ThingSearchCandidate cPrefix = new(prefix);
			ThingSearchCandidate cDefPrefix = new(defPrefix);
			ThingSearchCandidate cContains = new(contains);

			// Exact match should be 0
			Assert.AreEqual(0, cExact.GetMatchPriority("wood"));

			// Prefix in label should be 1
			Assert.AreEqual(1, cPrefix.GetMatchPriority("wood"));

			// Prefix in defName should be 2
			Assert.AreEqual(2, cDefPrefix.GetMatchPriority("wood"));

			// Substring match should be 3
			Assert.AreEqual(3, cContains.GetMatchPriority("wood"));
		}

		#endregion

		#region ThingDefSearchCache Tests

		[TestMethod]
		public void Cache_GetOrCreate_ReusesExistingInstance()
		{
			ThingDef def = CreateMockDef("Steel", "Steel");

			ThingSearchCandidate first = ThingDefSearchCache.GetOrCreate(def);
			ThingSearchCandidate second = ThingDefSearchCache.GetOrCreate(def);

			Assert.IsNotNull(first);
			Assert.AreSame(first, second);
		}

		[TestMethod]
		public void Cache_GetOrCreate_NullDef_ReturnsNull()
		{
			Assert.IsNull(ThingDefSearchCache.GetOrCreate(null));
		}

		[TestMethod]
		public void Cache_ClearCache_RemovesCachedInstances()
		{
			ThingDef def = CreateMockDef("Silver", "Silver");
			ThingSearchCandidate first = ThingDefSearchCache.GetOrCreate(def);

			ThingDefSearchCache.ClearCache();
			ThingSearchCandidate second = ThingDefSearchCache.GetOrCreate(def);

			Assert.IsNotNull(first);
			Assert.IsNotNull(second);
			Assert.AreNotSame(first, second);
		}

		#endregion

		#region ThingDefSearchFilter Tests

		[TestMethod]
		public void Filter_EmptyOrWhitespaceQuery_ReturnsAll()
		{
			List<ThingSearchCandidate> source = new()
			{
				new(CreateMockDef("A", "Alpha")),
				new(CreateMockDef("B", "Beta")),
				new(CreateMockDef("C", "Gamma"))
			};

			List<ThingSearchCandidate> output = new();

			ThingDefSearchFilter.Filter(source, "", output);
			Assert.AreEqual(3, output.Count);

			ThingDefSearchFilter.Filter(source, "   ", output);
			Assert.AreEqual(3, output.Count);

			ThingDefSearchFilter.Filter(source, null, output);
			Assert.AreEqual(3, output.Count);
		}

		[TestMethod]
		public void Filter_WithKeywords_FiltersAndPrioritizesMatches()
		{
			List<ThingSearchCandidate> source = new()
			{
				new(CreateMockDef("OakWood", "Petrified Wood")),
				new(CreateMockDef("Wood", "Wood")),
				new(CreateMockDef("WoodLog", "Wood Log")),
				new(CreateMockDef("Steel", "Steel"))
			};

			List<ThingSearchCandidate> output = new();
			ThingDefSearchFilter.Filter(source, "wood", output);

			// Should match 3 items (Wood, Wood Log, Petrified Wood), excluding Steel
			Assert.AreEqual(3, output.Count);

			// Exact match first
			Assert.AreEqual("Wood", output[0].DefName);

			// Prefix match second
			Assert.AreEqual("WoodLog", output[1].DefName);

			// Substring match last
			Assert.AreEqual("OakWood", output[2].DefName);
		}

		[TestMethod]
		public void Filter_MultiWordAndSearch_MatchesAllTerms()
		{
			List<ThingSearchCandidate> source = new()
			{
				new(CreateMockDef("Melee_SwordSteel", "Steel Longsword")),
				new(CreateMockDef("Melee_ClubWood", "Wooden Club")),
				new(CreateMockDef("Melee_SpearSteel", "Steel Spear")),
			};

			List<ThingSearchCandidate> output = new();
			ThingDefSearchFilter.Filter(source, "steel sword", output);

			Assert.AreEqual(1, output.Count);
			Assert.AreEqual("Melee_SwordSteel", output[0].DefName);
		}

		[TestMethod]
		public void Filter_NoMatch_ReturnsEmpty()
		{
			List<ThingSearchCandidate> source = new()
			{
				new(CreateMockDef("Steel", "Steel")),
				new(CreateMockDef("Wood", "Wood")),
			};

			List<ThingSearchCandidate> output = new();
			ThingDefSearchFilter.Filter(source, "uranium", output);

			Assert.AreEqual(0, output.Count);
		}

		#endregion
	}
}
