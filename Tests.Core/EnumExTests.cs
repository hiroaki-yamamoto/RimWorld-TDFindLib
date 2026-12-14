using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;

namespace TD_Find_Lib.Core.Tests
{
	[TestClass]
	public class EnumExTests
	{
		private enum TestTrafficLight
		{
			Red,
			Yellow,
			Green
		}

		private enum SingleValueEnum
		{
			OnlyOne
		}

		private enum FourVariants
		{
			Alpha,
			Beta,
			Gamma,
			Delta
		}

		[TestMethod]
		public void Next_AdvancesToNextValueAndCyclesAround()
		{
			TestTrafficLight light = TestTrafficLight.Red;

			light = light.Next();
			Assert.AreEqual(TestTrafficLight.Yellow, light);

			light = light.Next();
			Assert.AreEqual(TestTrafficLight.Green, light);

			light = light.Next();
			Assert.AreEqual(TestTrafficLight.Red, light);
		}

		[TestMethod]
		public void Next_SingleValueEnum_ReturnsSelf()
		{
			SingleValueEnum val = SingleValueEnum.OnlyOne;
			Assert.AreEqual(SingleValueEnum.OnlyOne, val.Next());
		}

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

		[TestMethod]
		public void Next_NonConcreteEnum_ThrowsArgumentException()
		{
			Enum genericEnum = FourVariants.Alpha;
			Assert.ThrowsExactly<ArgumentException>(() => genericEnum.Next());
		}
	}
}
