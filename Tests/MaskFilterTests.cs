using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;
using Verse;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying <see cref="MaskFilter{T, TGroup}"/> implementations,
	/// including bitmask operations in <see cref="MaskFilterEnum{T}"/> and subset logic in <see cref="MaskFilterDef{T}"/>.
	/// </summary>
	[TestClass]
	public class MaskFilterTests
	{
		[Flags]
		public enum TestPermissions
		{
			None = 0,
			Read = 1,
			Write = 2,
			Execute = 4,
			Admin = 8
		}

		private class TestDef : Def
		{
			public TestDef(string defName, string label)
			{
				this.defName = defName;
				this.label = label;
			}
		}

		/// <summary>
		/// Verifies that <see cref="MaskFilterEnum{T}.AppliesTo(T)"/> correctly filters items
		/// based on required (mustHave) and prohibited (cantHave) bitwise flags.
		/// </summary>
		[TestMethod]
		public void MaskFilterEnum_AppliesTo_EvaluatesFlagsCorrectly()
		{
			// Arrange
			MaskFilterEnum<TestPermissions> filter = new();

			// Default: no restrictions, should apply to any
			Assert.IsTrue(filter.AppliesTo(TestPermissions.None));
			Assert.IsTrue(filter.AppliesTo(TestPermissions.Read));
			Assert.IsTrue(filter.AppliesTo(TestPermissions.Read | TestPermissions.Write));

			// Must have Read
			filter.AddMust(TestPermissions.Read);
			Assert.IsTrue(filter.AppliesTo(TestPermissions.Read), "Value with Read flag should pass.");
			Assert.IsTrue(filter.AppliesTo(TestPermissions.Read | TestPermissions.Write), "Value with Read and Write should pass.");
			Assert.IsFalse(filter.AppliesTo(TestPermissions.Write), "Value without Read flag must fail.");
			Assert.IsFalse(filter.AppliesTo(TestPermissions.None), "None must fail when Read is required.");

			// Cannot have Write
			filter.AddCant(TestPermissions.Write);
			Assert.IsTrue(filter.AppliesTo(TestPermissions.Read), "Read without Write passes.");
			Assert.IsFalse(filter.AppliesTo(TestPermissions.Read | TestPermissions.Write), "Read with Write must fail because Write is prohibited.");
			Assert.IsFalse(filter.AppliesTo(TestPermissions.Write), "Write must fail.");
		}

		/// <summary>
		/// Verifies flag manipulation methods (Add, Remove, Contains) on <see cref="MaskFilterEnum{T}"/>.
		/// </summary>
		[TestMethod]
		public void MaskFilterEnum_AddRemoveContains_UpdatesInternalMasks()
		{
			// Arrange
			MaskFilterEnum<TestPermissions> filter = new();

			// Act: Add Must
			filter.AddMust(TestPermissions.Read);
			filter.AddMust(TestPermissions.Execute);

			// Assert Must
			Assert.IsTrue(filter.MustContains(TestPermissions.Read));
			Assert.IsTrue(filter.MustContains(TestPermissions.Execute));
			Assert.IsFalse(filter.MustContains(TestPermissions.Write));

			// Act: Remove Must
			filter.RemoveMust(TestPermissions.Read);
			Assert.IsFalse(filter.MustContains(TestPermissions.Read));
			Assert.IsTrue(filter.MustContains(TestPermissions.Execute));

			// Act: Add & Remove Cant
			filter.AddCant(TestPermissions.Admin);
			Assert.IsTrue(filter.CantContains(TestPermissions.Admin));
			Assert.IsFalse(filter.CantContains(TestPermissions.Write));

			filter.RemoveCant(TestPermissions.Admin);
			Assert.IsFalse(filter.CantContains(TestPermissions.Admin));
		}

		/// <summary>
		/// Verifies that cloning a <see cref="MaskFilterEnum{T}"/> creates an independent copy.
		/// </summary>
		[TestMethod]
		public void MaskFilterEnum_Clone_CreatesIndependentCopy()
		{
			// Arrange
			MaskFilterEnum<TestPermissions> original = new();
			original.AddMust(TestPermissions.Read);
			original.AddCant(TestPermissions.Write);

			// Act
			var clone = (MaskFilterEnum<TestPermissions>)original.Clone();

			// Assert
			Assert.IsTrue(clone.MustContains(TestPermissions.Read));
			Assert.IsTrue(clone.CantContains(TestPermissions.Write));

			// Mutating clone should not mutate original
			clone.AddMust(TestPermissions.Admin);
			Assert.IsTrue(clone.MustContains(TestPermissions.Admin));
			Assert.IsFalse(original.MustContains(TestPermissions.Admin));
		}

		/// <summary>
		/// Verifies that <see cref="MaskFilterDef{T}.AppliesTo(List{T})"/> evaluates subset containment,
		/// exclusions, and pigeonhole short-circuiting correctly.
		/// </summary>
		[TestMethod]
		public void MaskFilterDef_AppliesTo_EvaluatesSubsetsAndPigeonholeCorrectly()
		{
			TestDef defA = new("DefA", "Alpha");
			TestDef defB = new("DefB", "Beta");
			TestDef defC = new("DefC", "Gamma");

			MaskFilterDef<TestDef> filter = new(d => d.defName.Length);

			// Empty filter matches any group
			Assert.IsTrue(filter.AppliesTo(new List<TestDef> { defA, defB }));
			Assert.IsTrue(filter.AppliesTo(new List<TestDef>()));
			Assert.IsTrue(filter.AppliesTo(null));

			// Must have DefA
			filter.AddMust(defA);
			Assert.IsTrue(filter.AppliesTo(new List<TestDef> { defA, defB }));
			Assert.IsTrue(filter.AppliesTo(new List<TestDef> { defA }));
			Assert.IsFalse(filter.AppliesTo(new List<TestDef> { defB, defC }));
			Assert.IsFalse(filter.AppliesTo(new List<TestDef>()));
			Assert.IsFalse(filter.AppliesTo(null));

			// Pigeonhole early exit: mustHave count (2) > candidate count (1)
			filter.AddMust(defB);
			Assert.IsFalse(filter.AppliesTo(new List<TestDef> { defA }), "Pigeonhole principle should reject candidate with fewer elements than required.");
			Assert.IsTrue(filter.AppliesTo(new List<TestDef> { defA, defB, defC }));

			// Prohibit DefC
			filter.AddCant(defC);
			Assert.IsTrue(filter.AppliesTo(new List<TestDef> { defA, defB }));
			Assert.IsFalse(filter.AppliesTo(new List<TestDef> { defA, defB, defC }), "Candidate containing prohibited def must fail.");
		}

		/// <summary>
		/// Verifies that cloning a <see cref="MaskFilterDef{T}"/> creates an independent deep copy.
		/// </summary>
		[TestMethod]
		public void MaskFilterDef_Clone_CreatesIndependentCopy()
		{
			TestDef defA = new("DefA", "Alpha");
			TestDef defB = new("DefB", "Beta");

			MaskFilterDef<TestDef> original = new();
			original.AddMust(defA);

			var clone = (MaskFilterDef<TestDef>)original.Clone();
			clone.AddMust(defB);

			Assert.IsTrue(original.MustContains(defA));
			Assert.IsFalse(original.MustContains(defB));
			Assert.IsTrue(clone.MustContains(defA));
			Assert.IsTrue(clone.MustContains(defB));
		}

		[Flags]
		public enum TestByteFlags : byte
		{
			None = 0,
			OptionA = 1,
			OptionB = 2,
			OptionC = 4,
			OptionD = 8
		}

		[Flags]
		public enum TestLongFlags : ulong
		{
			None = 0,
			LowBit = 1UL,
			HighBit = 1UL << 62
		}

		/// <summary>
		/// Verifies that <see cref="MaskFilterEnum{T}"/> functions correctly with <see cref="Verse.Gender"/> (byte-backed enum).
		/// Prevents InvalidCastException during initialization and query evaluation.
		/// </summary>
		[TestMethod]
		public void MaskFilterEnum_VerseGender_InitializesAndEvaluatesCorrectly()
		{
			// Arrange & Act (instantiation triggered InvalidCastException prior to fix)
			MaskFilterEnum<Gender> filter = new();

			// Default should apply to any gender
			Assert.IsTrue(filter.AppliesTo(Gender.None));
			Assert.IsTrue(filter.AppliesTo(Gender.Male));
			Assert.IsTrue(filter.AppliesTo(Gender.Female));

			// Must be Male
			filter.AddMust(Gender.Male);
			Assert.IsTrue(filter.MustContains(Gender.Male));
			Assert.IsTrue(filter.AppliesTo(Gender.Male));
			Assert.IsFalse(filter.AppliesTo(Gender.Female));
			Assert.IsFalse(filter.AppliesTo(Gender.None));

			// Prohibit Female
			filter.AddCant(Gender.Female);
			Assert.IsTrue(filter.CantContains(Gender.Female));
			Assert.IsTrue(filter.AppliesTo(Gender.Male));
			Assert.IsFalse(filter.AppliesTo(Gender.Female));

			// Clone should retain flags
			var clone = (MaskFilterEnum<Gender>)filter.Clone();
			Assert.IsTrue(clone.MustContains(Gender.Male));
			Assert.IsTrue(clone.CantContains(Gender.Female));
			Assert.IsTrue(clone.AppliesTo(Gender.Male));
		}

		/// <summary>
		/// Verifies bitmask evaluation and flag manipulation on byte-backed enum flags.
		/// </summary>
		[TestMethod]
		public void MaskFilterEnum_ByteFlags_EvaluatesAndManipulatesCorrectly()
		{
			MaskFilterEnum<TestByteFlags> filter = new();
			filter.AddMust(TestByteFlags.OptionA);
			filter.AddCant(TestByteFlags.OptionC);

			Assert.IsTrue(filter.AppliesTo(TestByteFlags.OptionA | TestByteFlags.OptionB));
			Assert.IsFalse(filter.AppliesTo(TestByteFlags.OptionA | TestByteFlags.OptionC));
			Assert.IsFalse(filter.AppliesTo(TestByteFlags.OptionB));

			filter.RemoveMust(TestByteFlags.OptionA);
			Assert.IsFalse(filter.MustContains(TestByteFlags.OptionA));
			Assert.IsTrue(filter.AppliesTo(TestByteFlags.OptionB));
		}

		/// <summary>
		/// Verifies bitmask evaluation on 64-bit unsigned enum flags.
		/// </summary>
		[TestMethod]
		public void MaskFilterEnum_LongFlags_EvaluatesHighBitsCorrectly()
		{
			MaskFilterEnum<TestLongFlags> filter = new();
			filter.AddMust(TestLongFlags.HighBit);
			filter.AddCant(TestLongFlags.LowBit);

			Assert.IsTrue(filter.AppliesTo(TestLongFlags.HighBit));
			Assert.IsFalse(filter.AppliesTo(TestLongFlags.HighBit | TestLongFlags.LowBit));
			Assert.IsFalse(filter.AppliesTo(TestLongFlags.LowBit));
		}
	}
}
