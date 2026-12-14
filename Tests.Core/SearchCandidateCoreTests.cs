using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TD_Find_Lib.Core.Tests
{
	[TestClass]
	public class SearchCandidateCoreTests
	{
		private sealed class MockDef
		{
			public string DefName { get; init; }
			public string Label { get; init; }
			public string ModName { get; init; }
			public string Category { get; init; }
		}

		private sealed class MockCandidate : SearchCandidateEntry
		{
			public MockDef Def { get; }

			public MockCandidate(MockDef def)
				: base(def.Label, def.DefName, def.ModName, def.Category)
			{
				Def = def;
			}

			public MockCandidate(string categoryKey, string displayLabel)
				: base(categoryKey, displayLabel)
			{
				Def = null;
			}
		}

		private static SearchCandidateCacheCore<MockDef, MockCandidate> CreateCache() => new(
			def => new MockCandidate(def),
			(cat, label) => new MockCandidate(cat, label));

		[TestMethod]
		public void Candidate_Constructor_InitializesNormalizedProperties()
		{
			MockDef def = new() { DefName = "WoodLog", Label = "Wood log" };
			MockCandidate candidate = new(def);

			Assert.AreSame(def, candidate.Def);
			Assert.AreEqual("Wood log", candidate.Label);
			Assert.AreEqual("wood log", candidate.SearchLabel);
			Assert.AreEqual("WoodLog", candidate.DefName);
			Assert.AreEqual("woodlog", candidate.SearchDefName);
		}

		[TestMethod]
		public void Candidate_Matches_SingleAndMultiTerm()
		{
			MockCandidate rifle = new(new MockDef { DefName = "Gun_AssaultRifle", Label = "Assault rifle" });

			Assert.IsTrue(rifle.Matches(new[] { "assault", "rifle" }));
			Assert.IsTrue(rifle.Matches(new[] { "gun", "rifle" }));
			Assert.IsFalse(rifle.Matches(new[] { "assault", "pistol" }));
			Assert.IsTrue(rifle.Matches(null));
			Assert.IsTrue(rifle.Matches(Array.Empty<string>()));
			Assert.IsTrue(rifle.Matches(new[] { "", "   " }));
		}

		[TestMethod]
		public void Candidate_GetMatchPriority_CorrectOrder()
		{
			MockCandidate exact = new(new MockDef { DefName = "Wood", Label = "Wood" });
			MockCandidate prefix = new(new MockDef { DefName = "WoodLog", Label = "Wood Log" });
			MockCandidate defPrefix = new(new MockDef { DefName = "WoodPlank", Label = "Plank" });
			MockCandidate contains = new(new MockDef { DefName = "PetrifiedWood", Label = "Petrified Wood" });

			Assert.AreEqual(0, exact.GetMatchPriority("wood"));
			Assert.AreEqual(1, prefix.GetMatchPriority("wood"));
			Assert.AreEqual(2, defPrefix.GetMatchPriority("wood"));
			Assert.AreEqual(3, contains.GetMatchPriority("wood"));
		}

		[TestMethod]
		public void Cache_GetOrCreateAndClear_ManagesInstances()
		{
			var cache = CreateCache();
			MockDef def = new() { DefName = "Steel", Label = "Steel" };

			MockCandidate first = cache.GetOrCreate(def);
			MockCandidate second = cache.GetOrCreate(def);
			Assert.AreSame(first, second);
			Assert.IsNull(cache.GetOrCreate(null));

			cache.ClearCache();
			MockCandidate third = cache.GetOrCreate(def);
			Assert.AreNotSame(first, third);
		}

		[TestMethod]
		public void Filter_PrioritizesExactThenPrefixThenContains()
		{
			List<MockCandidate> source = new()
			{
				new(new MockDef { DefName = "OakWood", Label = "Petrified Wood" }),
				new(new MockDef { DefName = "Wood", Label = "Wood" }),
				new(new MockDef { DefName = "WoodLog", Label = "Wood Log" }),
				new(new MockDef { DefName = "Steel", Label = "Steel" })
			};

			List<MockCandidate> output = new();
			SearchCandidateFilterCore.Filter(source, "wood", output);

			Assert.AreEqual(3, output.Count);
			Assert.AreEqual("Wood", output[0].DefName);
			Assert.AreEqual("WoodLog", output[1].DefName);
			Assert.AreEqual("OakWood", output[2].DefName);
		}

		[TestMethod]
		public void Filter_WithCategories_RanksExactDefAboveCategoryAny()
		{
			var cache = CreateCache();
			MockDef medicine = new() { DefName = "MedicineIndustrial", Label = "Medicine", Category = "Medicine" };
			MockDef rifle = new() { DefName = "Gun_Rifle", Label = "Rifle", Category = "Weapons" };

			List<MockCandidate> source = cache.GetCandidatesWithCategories(
				new[] { medicine, rifle },
				includeCategories: true,
				anyLabel: "Any");

			Assert.AreEqual(4, source.Count);
			Assert.IsTrue(source[0].IsCategory);
			Assert.IsTrue(source[1].IsCategory);

			List<MockCandidate> output = new();
			SearchCandidateFilterCore.Filter(source, "medicine", output);

			Assert.AreEqual(2, output.Count);
			Assert.IsFalse(output[0].IsCategory);
			Assert.AreEqual("MedicineIndustrial", output[0].DefName);
			Assert.IsTrue(output[1].IsCategory);
			Assert.AreEqual("Medicine (Any)", output[1].Label);
		}

		[TestMethod]
		public void CategoryCandidate_NullOrEmptyKey_ThrowsArgumentException()
		{
			Assert.ThrowsExactly<ArgumentException>(() => new MockCandidate(null, "Any"));
			Assert.ThrowsExactly<ArgumentException>(() => new MockCandidate("", "Any"));
		}

		[TestMethod]
		public void CacheAndFilter_AreThreadSafeUnderConcurrentAccess()
		{
			var cache = CreateCache();
			List<MockDef> defs = new();
			for (int i = 0; i < 50; i++)
				defs.Add(new MockDef { DefName = $"Item_{i}", Label = $"Steel Sword {i}", Category = "Weapons" });

			List<MockCandidate> source = cache.GetCandidatesWithCategories(defs, includeCategories: true);

			Parallel.For(0, 32, i =>
			{
				var cached = cache.GetOrCreate(defs[i % defs.Count]);
				Assert.IsNotNull(cached);

				List<MockCandidate> output = new();
				SearchCandidateFilterCore.Filter(source, "steel", output);
				Assert.AreEqual(50, output.Count);
			});
		}
	}
}
