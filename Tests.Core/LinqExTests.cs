using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;

namespace TD_Find_Lib.Core.Tests
{
	[TestClass]
	public class LinqExTests
	{
		[TestMethod]
		public void MaybeWhere_NullPredicate_ReturnsOriginalSequence()
		{
			int[] numbers = { 1, 2, 3, 4, 5 };
			var result = numbers.MaybeWhere(null).ToList();
			CollectionAssert.AreEqual(numbers, result);
		}

		[TestMethod]
		public void MaybeWhere_ValidPredicate_FiltersElements()
		{
			int[] numbers = { 1, 2, 3, 4, 5 };
			var result = numbers.MaybeWhere(n => n % 2 == 0).ToList();
			CollectionAssert.AreEqual(new[] { 2, 4 }, result);
		}

		[TestMethod]
		public void AnyX_IEnumerable_EvaluatesCountThresholds()
		{
			IEnumerable<int> numbers = new[] { 2, 4, 6, 7, 8 };

			Assert.IsTrue(numbers.AnyX(n => n % 2 == 0, countMin: 0));
			Assert.IsTrue(numbers.AnyX(n => n % 2 == 0, countMin: 3));
			Assert.IsTrue(numbers.AnyX(n => n % 2 == 0, countMin: 4));
			Assert.IsFalse(numbers.AnyX(n => n % 2 == 0, countMin: 5));
			Assert.IsFalse(numbers.AnyX(n => n > 100, countMin: 1));
		}

		[TestMethod]
		public void AnyX_List_EvaluatesCountThresholds()
		{
			List<string> words = new() { "apple", "apricot", "banana", "avocado" };

			Assert.IsTrue(words.AnyX(w => w.StartsWith("a"), countMin: 3));
			Assert.IsFalse(words.AnyX(w => w.StartsWith("a"), countMin: 4));
			Assert.IsTrue(words.AnyX(w => w.StartsWith("a"), countMin: 0));
			Assert.IsTrue(words.AnyX(w => w.StartsWith("b"), countMin: 1));
			Assert.IsFalse(words.AnyX(w => w.StartsWith("z"), countMin: 1));
		}

		[TestMethod]
		public void LinqEx_EmptyCollections_HandledGracefully()
		{
			List<int> emptyList = new();
			IEnumerable<int> emptyEnumerable = Array.Empty<int>();

			Assert.AreEqual(0, emptyList.MaybeWhere(x => x > 0).Count());
			Assert.AreEqual(0, emptyEnumerable.MaybeWhere(x => x > 0).Count());
			Assert.AreEqual(0, emptyList.MaybeWhere(null).Count());

			Assert.IsFalse(emptyList.AnyX(x => true, countMin: 0));
			Assert.IsFalse(emptyList.AnyX(x => true, countMin: 1));
			Assert.IsFalse(emptyEnumerable.AnyX(x => true, countMin: 0));
			Assert.IsFalse(emptyEnumerable.AnyX(x => true, countMin: 1));
		}
	}
}
