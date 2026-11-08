using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying <see cref="SearchTransferSourceMatcher"/> edge cases,
	/// boundary conditions, and algorithmic correctness.
	/// </summary>
	[TestClass]
	public class SearchTransferSourceMatcherTests
	{
		/// <summary>
		/// Verifies that null or empty string arguments always return false.
		/// </summary>
		[TestMethod]
		public void IsMatch_NullOrEmptyParameters_ReturnsFalse()
		{
			// Arrange & Act & Assert
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch(null, "Storage"), "Null otherSource must evaluate to false.");
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch("Storage", null), "Null thisSource must evaluate to false.");
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch(null, null), "Both null arguments must evaluate to false.");

			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch(string.Empty, "Storage"), "Empty otherSource must evaluate to false.");
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch("Storage", string.Empty), "Empty thisSource must evaluate to false.");
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch(string.Empty, string.Empty), "Both empty arguments must evaluate to false.");
		}

		/// <summary>
		/// Verifies the prefix '=' behavior indicating an exact inequality requirement.
		/// When otherSource starts with '=', it matches any thisSource EXCEPT the exact string following '='.
		/// </summary>
		[TestMethod]
		public void IsMatch_ExactInequalityPrefix_MatchesOnlyWhenNotIdentical()
		{
			// Arrange
			string otherSource = "=Storage";

			// Act & Assert
			Assert.IsTrue(SearchTransferSourceMatcher.IsMatch(otherSource, "OtherTag"), "Different tag should match against inequality requirement.");
			Assert.IsTrue(SearchTransferSourceMatcher.IsMatch(otherSource, "Clipboard"), "Different tag should match against inequality requirement.");
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch(otherSource, "Storage"), "Identical tag must not match against inequality requirement.");
		}

		/// <summary>
		/// Verifies single tag comparisons with fast-path execution.
		/// </summary>
		[TestMethod]
		public void IsMatch_SingleTag_MatchesIdenticalAndRejectsDiffering()
		{
			// Act & Assert
			Assert.IsTrue(SearchTransferSourceMatcher.IsMatch("Storage", "Storage"), "Identical single tags must match.");
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch("Storage", "Clipboard"), "Differing single tags must not match.");
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch("Storage", "storage"), "Case-sensitive comparison using Ordinal must not match.");
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch("Storage", "StorageTag"), "Prefix match substring must not erroneously match.");
		}

		/// <summary>
		/// Verifies multi-tag comparisons separated by commas, including whitespace trimming and token skipping.
		/// </summary>
		[TestMethod]
		public void IsMatch_MultiTagIntersection_MatchesOnCommonToken()
		{
			// Act & Assert
			Assert.IsTrue(SearchTransferSourceMatcher.IsMatch("Storage,Clipboard", "Clipboard"), "Subset multi-tag should match.");
			Assert.IsTrue(SearchTransferSourceMatcher.IsMatch("Clipboard", "Storage,Clipboard"), "Superset multi-tag should match.");
			Assert.IsTrue(SearchTransferSourceMatcher.IsMatch("A, B ,C", "C,D"), "Whitespace-tolerant token match should evaluate to true.");
			Assert.IsTrue(SearchTransferSourceMatcher.IsMatch("A,,B", "B"), "Empty tokens from consecutive commas must be skipped cleanly.");
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch("A,B", "C,D"), "Disjoint multi-tags must evaluate to false.");
		}

		/// <summary>
		/// Verifies edge cases such as single '=' or tags with unusual formatting.
		/// </summary>
		[TestMethod]
		public void IsMatch_EdgeCases_HandlesGracefully()
		{
			// Act & Assert
			Assert.IsTrue(SearchTransferSourceMatcher.IsMatch("=", "Storage"), "Single '=' should compare empty string against 'Storage', returning true.");
			Assert.IsFalse(SearchTransferSourceMatcher.IsMatch(" , , ", "Storage"), "Tokens of only whitespace should evaluate to false.");
		}
	}
}
