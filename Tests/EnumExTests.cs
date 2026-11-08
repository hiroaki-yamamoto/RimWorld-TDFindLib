using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying enum extension methods in <see cref="EnumEx"/>.
	/// </summary>
	[TestClass]
	public class EnumExTests
	{
		private enum TestTrafficLight
		{
			Red,
			Yellow,
			Green
		}

		/// <summary>
		/// Verifies that <see cref="EnumEx.Next{T}"/> steps through subsequent values and wraps around from last to first.
		/// </summary>
		[TestMethod]
		public void Next_AdvancesToNextValueAndCyclesAround()
		{
			// Arrange & Act & Assert
			TestTrafficLight light = TestTrafficLight.Red;

			light = light.Next();
			Assert.AreEqual(TestTrafficLight.Yellow, light, "Red.Next() must equal Yellow.");

			light = light.Next();
			Assert.AreEqual(TestTrafficLight.Green, light, "Yellow.Next() must equal Green.");

			light = light.Next();
			Assert.AreEqual(TestTrafficLight.Red, light, "Green.Next() must wrap around to Red.");
		}

		private enum SingleValueEnum
		{
			OnlyOne
		}

		/// <summary>
		/// Verifies that an enum with a single variant wraps around to itself.
		/// </summary>
		[TestMethod]
		public void Next_SingleValueEnum_ReturnsSelf()
		{
			SingleValueEnum val = SingleValueEnum.OnlyOne;
			Assert.AreEqual(SingleValueEnum.OnlyOne, val.Next());
		}

		private enum FourVariants
		{
			Alpha,
			Beta,
			Gamma,
			Delta
		}

		/// <summary>
		/// Verifies that <see cref="EnumEx.Next{T}"/> steps through four variants in order.
		/// </summary>
		[TestMethod]
		public void Next_FourVariants_CyclesCorrectly()
		{
			var val = FourVariants.Alpha;
			val = val.Next();
			Assert.AreEqual(FourVariants.Beta, val);
			val = val.Next();
			Assert.AreEqual(FourVariants.Gamma, val);
			val = val.Next();
			Assert.AreEqual(FourVariants.Delta, val);
			val = val.Next();
			Assert.AreEqual(FourVariants.Alpha, val);
		}

		/// <summary>
		/// Verifies that calling Next when T is System.Enum throws <see cref="ArgumentException"/>.
		/// </summary>
		[TestMethod]
		[ExpectedException(typeof(ArgumentException))]
		public void Next_NonConcreteEnum_ThrowsArgumentException()
		{
			Enum genericEnum = FourVariants.Alpha;
			genericEnum.Next();
		}
	}
}
