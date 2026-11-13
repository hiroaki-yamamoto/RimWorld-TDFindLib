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

		private static ThingDef CreateMockDef(string defName, string label, string categoryLabel = null)
		{
			ThingDef def = new()
			{
				defName = defName,
				label = label,
				thingClass = typeof(Thing),
				drawerType = DrawerType.MapMeshOnly
			};

			if (!string.IsNullOrEmpty(categoryLabel))
			{
				def.thingCategories = new List<ThingCategoryDef>
				{
					new ThingCategoryDef
					{
						defName = categoryLabel,
						label = categoryLabel
					}
				};
			}

			return def;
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

		[TestMethod]
		public void Filter_WithCategories_SearchByCategoryNameAndAny()
		{
			ThingDef rifle = CreateMockDef("Gun_AssaultRifle", "Assault rifle", "weapons");
			ThingDef parka = CreateMockDef("Apparel_Parka", "Parka", "apparel");

			List<ThingSearchCandidate> source = ThingDefSearchCache.GetCandidatesWithCategories(
				new[] { rifle, parka },
				includeCategories: true,
				anyLabel: "Any");

			List<ThingSearchCandidate> output = new();

			// Search by category name
			ThingDefSearchFilter.Filter(source, "weapons", output);
			Assert.AreEqual(2, output.Count);
			Assert.IsTrue(output[0].IsCategory);
			Assert.AreEqual("Weapons", output[0].CategoryKey);
			Assert.AreEqual("Gun_AssaultRifle", output[1].DefName);

			// Search by "any" returns all category (Any) options
			ThingDefSearchFilter.Filter(source, "any", output);
			Assert.AreEqual(2, output.Count);
			Assert.IsTrue(output[0].IsCategory);
			Assert.IsTrue(output[1].IsCategory);
		}

		[TestMethod]
		public void Filter_WithCategories_ExactDefRanksAboveCategoryAny()
		{
			ThingDef medicine = CreateMockDef("MedicineIndustrial", "Medicine", "medicine");

			List<ThingSearchCandidate> source = ThingDefSearchCache.GetCandidatesWithCategories(
				new[] { medicine },
				includeCategories: true,
				anyLabel: "Any");

			List<ThingSearchCandidate> output = new();
			ThingDefSearchFilter.Filter(source, "medicine", output);

			Assert.AreEqual(2, output.Count);
			Assert.IsFalse(output[0].IsCategory);
			Assert.AreEqual("MedicineIndustrial", output[0].DefName);
			Assert.IsTrue(output[1].IsCategory);
			Assert.AreEqual("Medicine (Any)", output[1].Label);
		}

		#endregion

		#region Category Candidate Tests

		[TestMethod]
		public void CategoryCandidate_Constructor_InitializesProperties()
		{
			ThingSearchCandidate candidate = new("Weapons", "Weapons (Any)");

			Assert.IsTrue(candidate.IsCategory);
			Assert.IsNull(candidate.Def);
			Assert.AreEqual("Weapons", candidate.CategoryKey);
			Assert.AreEqual("Weapons (Any)", candidate.Label);
			Assert.AreEqual("weapons (any)", candidate.SearchLabel);
			Assert.AreEqual("", candidate.DefName);
			Assert.AreEqual("", candidate.ModName);
			Assert.AreEqual("Weapons", candidate.CategoryName);
			Assert.AreEqual("weapons", candidate.SearchCategory);
		}

		[TestMethod]
		public void CategoryCandidate_Constructor_NullOrEmptyKey_Throws()
		{
			Assert.ThrowsException<ArgumentException>(() => new ThingSearchCandidate(null, "Any"));
			Assert.ThrowsException<ArgumentException>(() => new ThingSearchCandidate("", "Any"));
		}

		[TestMethod]
		public void Cache_GetOrCreateCategory_ReusesAndClearsCache()
		{
			ThingSearchCandidate first = ThingDefSearchCache.GetOrCreateCategory("Weapons", "Weapons (Any)");
			ThingSearchCandidate second = ThingDefSearchCache.GetOrCreateCategory("Weapons", "Weapons (Any)");

			Assert.IsNotNull(first);
			Assert.AreSame(first, second);

			ThingDefSearchCache.ClearCache();
			ThingSearchCandidate third = ThingDefSearchCache.GetOrCreateCategory("Weapons", "Weapons (Any)");
			Assert.AreNotSame(first, third);
		}

		[TestMethod]
		public void Cache_GetCandidatesWithCategories_PlacesCategoriesBeforeDefsSorted()
		{
			ThingDef wood = CreateMockDef("WoodLog", "Wood log", "resources");
			ThingDef rifle = CreateMockDef("Gun_Rifle", "Rifle", "weapons");
			ThingDef bow = CreateMockDef("Bow_Short", "Short bow", "weapons");

			List<ThingSearchCandidate> candidates = ThingDefSearchCache.GetCandidatesWithCategories(
				new[] { wood, rifle, bow },
				includeCategories: true,
				anyLabel: "Any");

			// 2 distinct categories ("Resources", "Weapons") + 3 defs
			Assert.AreEqual(5, candidates.Count);

			Assert.IsTrue(candidates[0].IsCategory);
			Assert.AreEqual("Resources (Any)", candidates[0].Label);
			Assert.IsTrue(candidates[1].IsCategory);
			Assert.AreEqual("Weapons (Any)", candidates[1].Label);

			Assert.IsFalse(candidates[2].IsCategory);
			Assert.AreEqual("Rifle", candidates[2].Label);
			Assert.IsFalse(candidates[3].IsCategory);
			Assert.AreEqual("Short bow", candidates[3].Label);
			Assert.IsFalse(candidates[4].IsCategory);
			Assert.AreEqual("Wood log", candidates[4].Label);
		}

		[TestMethod]
		public void Cache_GetCandidatesWithCategories_WithoutCategories_ExcludesCategories()
		{
			ThingDef wood = CreateMockDef("WoodLog", "Wood log", "resources");
			ThingDef rifle = CreateMockDef("Gun_Rifle", "Rifle", "weapons");

			List<ThingSearchCandidate> candidates = ThingDefSearchCache.GetCandidatesWithCategories(
				new[] { wood, rifle },
				includeCategories: false,
				anyLabel: "Any");

			Assert.AreEqual(2, candidates.Count);
			Assert.IsFalse(candidates[0].IsCategory);
			Assert.IsFalse(candidates[1].IsCategory);
		}

		#endregion
	}
}
