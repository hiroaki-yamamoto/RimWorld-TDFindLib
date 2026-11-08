using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying <see cref="MaskFilter{T, TGroup}"/> implementations,
	/// specifically bitmask operations in <see cref="MaskFilterEnum{T}"/>.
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
	}
}
