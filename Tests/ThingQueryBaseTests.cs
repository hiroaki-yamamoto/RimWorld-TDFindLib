using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RimWorld;
using TD_Find_Lib;
using Verse;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying core logic in <see cref="ThingQuery"/>, including type validation,
	/// inclusion/exclusion inversion logic, and list filtering.
	/// </summary>
	[TestClass]
	public class ThingQueryBaseTests
	{
		private class MockQuery : ThingQuery
		{
			public Func<Thing, bool> Predicate { get; set; } = _ => true;

			public override bool AppliesDirectlyTo(Thing thing) => Predicate(thing);
		}

		#region ValidType Tests

		/// <summary>
		/// Verifies that whitelisted types (Thing, ThingWithComps, Pawn, Building, Filth) evaluate to true.
		/// </summary>
		[TestMethod]
		public void ValidType_WhitelistedTypes_ReturnsTrue()
		{
			Assert.IsTrue(ThingQuery.ValidType(typeof(Thing)));
			Assert.IsTrue(ThingQuery.ValidType(typeof(ThingWithComps)));
			Assert.IsTrue(ThingQuery.ValidType(typeof(Pawn)));
			Assert.IsTrue(ThingQuery.ValidType(typeof(Building)));
			Assert.IsTrue(ThingQuery.ValidType(typeof(Filth)));
			Assert.IsTrue(ThingQuery.ValidType(typeof(AttachableThing)));
		}

		/// <summary>
		/// Verifies that blacklisted subclasses (Projectile, Skyfaller, Tornado, OrbitalStrike) evaluate to false.
		/// </summary>
		[TestMethod]
		public void ValidType_BlacklistedSubclasses_ReturnsFalse()
		{
			Assert.IsFalse(ThingQuery.ValidType(typeof(Projectile)));
			Assert.IsFalse(ThingQuery.ValidType(typeof(Skyfaller)));
			Assert.IsFalse(ThingQuery.ValidType(typeof(Tornado)));
			Assert.IsFalse(ThingQuery.ValidType(typeof(OrbitalStrike)));
		}

		/// <summary>
		/// Verifies that non-Thing types evaluate to false.
		/// </summary>
		[TestMethod]
		public void ValidType_NonThingTypes_ReturnsFalse()
		{
			Assert.IsFalse(ThingQuery.ValidType(typeof(string)));
			Assert.IsFalse(ThingQuery.ValidType(typeof(object)));
			Assert.IsFalse(ThingQuery.ValidType(typeof(Map)));
		}

		#endregion

		#region AppliesTo & Inversion Tests

		/// <summary>
		/// Verifies that when <see cref="ThingQuery.include"/> is true, matching returns true and mismatch returns false.
		/// </summary>
		[TestMethod]
		public void AppliesTo_IncludeTrue_StandardMatching()
		{
			MockQuery query = new() { include = true, Predicate = _ => true };
			Assert.IsTrue(query.AppliesTo(null), "Matching predicate with include=true should return true.");

			query.Predicate = _ => false;
			Assert.IsFalse(query.AppliesTo(null), "Mismatch predicate with include=true should return false.");
		}

		/// <summary>
		/// Verifies that when <see cref="ThingQuery.include"/> is false (NOT modifier), matching returns false and mismatch returns true.
		/// </summary>
		[TestMethod]
		public void AppliesTo_IncludeFalse_InvertsMatching()
		{
			MockQuery query = new() { include = false, Predicate = _ => true };
			Assert.IsFalse(query.AppliesTo(null), "Matching predicate with include=false should be inverted to false.");

			query.Predicate = _ => false;
			Assert.IsTrue(query.AppliesTo(null), "Mismatch predicate with include=false should be inverted to true.");
		}

		/// <summary>
		/// Verifies that <see cref="ThingQuery.Apply(List{Thing}, List{Thing})"/> clears destination
		/// and appends only items satisfying <see cref="ThingQuery.AppliesTo(Thing)"/>.
		/// </summary>
		[TestMethod]
		public void Apply_FiltersListAndClearsOutput()
		{
			// Arrange
			MockQuery query = new()
			{
				include = true,
				Predicate = t => t != null && t.thingIDNumber % 2 == 0
			};

			Thing thing1 = new() { thingIDNumber = 2 };
			Thing thing2 = new() { thingIDNumber = 3 };
			Thing thing3 = new() { thingIDNumber = 4 };

			List<Thing> inList = new() { thing1, thing2, thing3 };
			List<Thing> outList = new() { new Thing() }; // pre-populated dummy to verify clear

			// Act
			query.Apply(inList, outList);

			// Assert
			Assert.AreEqual(2, outList.Count);
			Assert.AreSame(thing1, outList[0]);
			Assert.AreSame(thing3, outList[1]);
		}

		#endregion
	}
}
