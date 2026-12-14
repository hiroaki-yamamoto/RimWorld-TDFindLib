using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TD_Find_Lib.Core.Tests
{
	[TestClass]
	public class MaskFilterCoreTests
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

		private sealed class TestItem
		{
			public string Name { get; }
			public TestItem(string name) => Name = name;
		}

		[TestMethod]
		public void EnumMaskFilterCore_AppliesTo_EvaluatesFlagsCorrectly()
		{
			EnumMaskFilterCore<TestPermissions> filter = new();

			Assert.IsTrue(filter.AppliesTo(TestPermissions.None));
			Assert.IsTrue(filter.AppliesTo(TestPermissions.Read));
			Assert.IsTrue(filter.AppliesTo(TestPermissions.Read | TestPermissions.Write));

			filter.AddMust(TestPermissions.Read);
			Assert.IsTrue(filter.AppliesTo(TestPermissions.Read));
			Assert.IsTrue(filter.AppliesTo(TestPermissions.Read | TestPermissions.Write));
			Assert.IsFalse(filter.AppliesTo(TestPermissions.Write));
			Assert.IsFalse(filter.AppliesTo(TestPermissions.None));

			filter.AddCant(TestPermissions.Write);
			Assert.IsTrue(filter.AppliesTo(TestPermissions.Read));
			Assert.IsFalse(filter.AppliesTo(TestPermissions.Read | TestPermissions.Write));
			Assert.IsFalse(filter.AppliesTo(TestPermissions.Write));
		}

		[TestMethod]
		public void EnumMaskFilterCore_AddRemoveContains_UpdatesInternalMasks()
		{
			EnumMaskFilterCore<TestPermissions> filter = new();

			filter.AddMust(TestPermissions.Read);
			filter.AddMust(TestPermissions.Execute);

			Assert.IsTrue(filter.MustContains(TestPermissions.Read));
			Assert.IsTrue(filter.MustContains(TestPermissions.Execute));
			Assert.IsFalse(filter.MustContains(TestPermissions.Write));

			filter.RemoveMust(TestPermissions.Read);
			Assert.IsFalse(filter.MustContains(TestPermissions.Read));
			Assert.IsTrue(filter.MustContains(TestPermissions.Execute));

			filter.AddCant(TestPermissions.Admin);
			Assert.IsTrue(filter.CantContains(TestPermissions.Admin));
			Assert.IsFalse(filter.CantContains(TestPermissions.Write));

			filter.RemoveCant(TestPermissions.Admin);
			Assert.IsFalse(filter.CantContains(TestPermissions.Admin));
		}

		[TestMethod]
		public void EnumMaskFilterCore_Clone_CreatesIndependentCopy()
		{
			EnumMaskFilterCore<TestPermissions> original = new();
			original.AddMust(TestPermissions.Read);
			original.AddCant(TestPermissions.Write);

			EnumMaskFilterCore<TestPermissions> clone = original.Clone();

			Assert.IsTrue(clone.MustContains(TestPermissions.Read));
			Assert.IsTrue(clone.CantContains(TestPermissions.Write));

			clone.AddMust(TestPermissions.Admin);
			Assert.IsTrue(clone.MustContains(TestPermissions.Admin));
			Assert.IsFalse(original.MustContains(TestPermissions.Admin));
		}

		[TestMethod]
		public void EnumMaskFilterCore_ByteFlags_EvaluatesAndManipulatesCorrectly()
		{
			EnumMaskFilterCore<TestByteFlags> filter = new();
			filter.AddMust(TestByteFlags.OptionA);
			filter.AddCant(TestByteFlags.OptionC);

			Assert.IsTrue(filter.AppliesTo(TestByteFlags.OptionA | TestByteFlags.OptionB));
			Assert.IsFalse(filter.AppliesTo(TestByteFlags.OptionA | TestByteFlags.OptionC));
			Assert.IsFalse(filter.AppliesTo(TestByteFlags.OptionB));

			filter.RemoveMust(TestByteFlags.OptionA);
			Assert.IsFalse(filter.MustContains(TestByteFlags.OptionA));
			Assert.IsTrue(filter.AppliesTo(TestByteFlags.OptionB));
		}

		[TestMethod]
		public void EnumMaskFilterCore_LongFlags_EvaluatesHighBitsCorrectly()
		{
			EnumMaskFilterCore<TestLongFlags> filter = new();
			filter.AddMust(TestLongFlags.HighBit);
			filter.AddCant(TestLongFlags.LowBit);

			Assert.IsTrue(filter.AppliesTo(TestLongFlags.HighBit));
			Assert.IsFalse(filter.AppliesTo(TestLongFlags.HighBit | TestLongFlags.LowBit));
			Assert.IsFalse(filter.AppliesTo(TestLongFlags.LowBit));
		}

		[TestMethod]
		public void SetMaskFilterCore_AppliesTo_EvaluatesSubsetsAndPigeonholeCorrectly()
		{
			TestItem a = new("ItemA");
			TestItem b = new("ItemBB");
			TestItem c = new("ItemCCC");

			SetMaskFilterCore<TestItem> filter = new(x => x.Name.Length);

			Assert.IsTrue(filter.AppliesTo(new List<TestItem> { a, b }));
			Assert.IsTrue(filter.AppliesTo(new List<TestItem>()));
			Assert.IsTrue(filter.AppliesTo(null));

			filter.AddMust(a);
			Assert.IsTrue(filter.AppliesTo(new List<TestItem> { a, b }));
			Assert.IsTrue(filter.AppliesTo(new List<TestItem> { a }));
			Assert.IsFalse(filter.AppliesTo(new List<TestItem> { b, c }));
			Assert.IsFalse(filter.AppliesTo(new List<TestItem>()));
			Assert.IsFalse(filter.AppliesTo(null));

			// Pigeonhole early exit
			filter.AddMust(b);
			Assert.IsFalse(filter.AppliesTo(new List<TestItem> { a }));
			Assert.IsTrue(filter.AppliesTo(new List<TestItem> { a, b, c }));

			filter.AddCant(c);
			Assert.IsTrue(filter.AppliesTo(new List<TestItem> { a, b }));
			Assert.IsFalse(filter.AppliesTo(new List<TestItem> { a, b, c }));
		}

		[TestMethod]
		public void SetMaskFilterCore_Clone_CreatesIndependentCopy()
		{
			TestItem a = new("A");
			TestItem b = new("B");

			SetMaskFilterCore<TestItem> original = new();
			original.AddMust(a);

			SetMaskFilterCore<TestItem> clone = original.Clone();
			clone.AddMust(b);

			Assert.IsTrue(original.MustContains(a));
			Assert.IsFalse(original.MustContains(b));
			Assert.IsTrue(clone.MustContains(a));
			Assert.IsTrue(clone.MustContains(b));
		}

		[TestMethod]
		public void SetMaskFilterCore_LargeSet_UsesHashPathAccurately()
		{
			List<TestItem> items = new();
			for (int i = 0; i < 40; i++)
				items.Add(new TestItem($"Item{i}"));

			SetMaskFilterCore<TestItem> filter = new();
			filter.AddMust(items[0]);
			filter.AddMust(items[15]);
			filter.AddMust(items[39]);
			TestItem forbidden = new("Forbidden");
			filter.AddCant(forbidden);

			Assert.IsTrue(filter.AppliesTo(items));

			items.Add(forbidden);
			Assert.IsFalse(filter.AppliesTo(items));

			items.Remove(forbidden);
			items.RemoveAt(15);
			Assert.IsFalse(filter.AppliesTo(items));
		}

		[TestMethod]
		public void MaskFilters_AreThreadSafeUnderConcurrentReadsAndWrites()
		{
			EnumMaskFilterCore<TestPermissions> enumFilter = new();
			SetMaskFilterCore<TestItem> setFilter = new();
			TestItem a = new("A");
			TestItem b = new("B");
			List<TestItem> candidate = new() { a, b };

			Parallel.For(0, 64, i =>
			{
				if (i % 2 == 0)
				{
					enumFilter.AddMust(TestPermissions.Read);
					enumFilter.RemoveMust(TestPermissions.Read);
					setFilter.AddMust(a);
					setFilter.RemoveMust(a);
				}
				else
				{
					_ = enumFilter.AppliesTo(TestPermissions.Read | TestPermissions.Write);
					_ = setFilter.AppliesTo(candidate);
				}
			});
		}
	}
}
