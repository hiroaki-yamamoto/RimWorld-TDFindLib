using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying LINQ extension methods in <see cref="LinqEx"/>.
	/// </summary>
	[TestClass]
	public class LinqExTests
	{
		/// <summary>
		/// Verifies that <see cref="LinqEx.MaybeWhere{TSource}"/> bypasses filtering when predicate is null.
		/// </summary>
		[TestMethod]
		public void MaybeWhere_NullPredicate_ReturnsOriginalSequence()
		{
			// Arrange
			int[] numbers = new[] { 1, 2, 3, 4, 5 };

			// Act
			var result = numbers.MaybeWhere(null).ToList();

			// Assert
			CollectionAssert.AreEqual(numbers, result);
		}

		/// <summary>
		/// Verifies that <see cref="LinqEx.MaybeWhere{TSource}"/> applies filtering when predicate is provided.
		/// </summary>
		[TestMethod]
		public void MaybeWhere_ValidPredicate_FiltersElements()
		{
			// Arrange
			int[] numbers = new[] { 1, 2, 3, 4, 5 };

			// Act
			var result = numbers.MaybeWhere(n => n % 2 == 0).ToList();

			// Assert
			CollectionAssert.AreEqual(new[] { 2, 4 }, result);
		}

		/// <summary>
		/// Verifies that <see cref="LinqEx.AnyX{TSource}(IEnumerable{TSource}, Func{TSource, bool}, int)"/>
		/// evaluates threshold counts correctly for general <see cref="IEnumerable{T}"/>.
		/// </summary>
		[TestMethod]
		public void AnyX_IEnumerable_EvaluatesCountThresholds()
		{
			// Arrange
			IEnumerable<int> numbers = new[] { 2, 4, 6, 7, 8 };

			// Act & Assert
			Assert.IsTrue(numbers.AnyX(n => n % 2 == 0, countMin: 0), "countMin 0 should match if at least 1 element matches.");
			Assert.IsTrue(numbers.AnyX(n => n % 2 == 0, countMin: 3), "4 even numbers exist, should meet countMin 3.");
			Assert.IsTrue(numbers.AnyX(n => n % 2 == 0, countMin: 4), "4 even numbers exist, should meet countMin 4.");
			Assert.IsFalse(numbers.AnyX(n => n % 2 == 0, countMin: 5), "Only 4 even numbers exist, should not meet countMin 5.");
			Assert.IsFalse(numbers.AnyX(n => n > 100, countMin: 1), "No element matches, should return false.");
		}

		/// <summary>
		/// Verifies that <see cref="LinqEx.AnyX{TSource}(List{TSource}, Func{TSource, bool}, int)"/>
		/// operates correctly on <see cref="List{T}"/> instances.
		/// </summary>
		[TestMethod]
		public void AnyX_List_EvaluatesCountThresholds()
		{
			// Arrange
			List<string> words = new() { "apple", "apricot", "banana", "avocado" };

			// Act & Assert
			Assert.IsTrue(words.AnyX(w => w.StartsWith("a"), countMin: 3), "3 words start with 'a', should meet countMin 3.");
			Assert.IsFalse(words.AnyX(w => w.StartsWith("a"), countMin: 4), "Only 3 words start with 'a', should not meet countMin 4.");
			Assert.IsTrue(words.AnyX(w => w.StartsWith("a"), countMin: 0), "countMin 0 should default to Any().");
			Assert.IsTrue(words.AnyX(w => w.StartsWith("b"), countMin: 1), "countMin 1 should match 1 occurrence.");
			Assert.IsFalse(words.AnyX(w => w.StartsWith("z"), countMin: 1), "No match should return false.");
		}

		/// <summary>
		/// Verifies that <see cref="LinqEx"/> methods handle empty collections gracefully.
		/// </summary>
		[TestMethod]
		public void LinqEx_EmptyCollections_HandledGracefully()
		{
			List<int> emptyList = new();
			IEnumerable<int> emptyEnumerable = Array.Empty<int>();

			// MaybeWhere
			Assert.AreEqual(0, emptyList.MaybeWhere(x => x > 0).Count());
			Assert.AreEqual(0, emptyEnumerable.MaybeWhere(x => x > 0).Count());
			Assert.AreEqual(0, emptyList.MaybeWhere(null).Count());

			// AnyX
			Assert.IsFalse(emptyList.AnyX(x => true, countMin: 0));
			Assert.IsFalse(emptyList.AnyX(x => true, countMin: 1));
			Assert.IsFalse(emptyEnumerable.AnyX(x => true, countMin: 0));
			Assert.IsFalse(emptyEnumerable.AnyX(x => true, countMin: 1));
		}
	}
}
