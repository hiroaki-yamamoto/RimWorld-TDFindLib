using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;

namespace TD_Find_Lib.Core.Tests
{
	[TestClass]
	public class UtilityCoreTests
	{
		[TestMethod]
		public void SplitCamelCase_PascalCase_SplitsWithNbsp()
		{
			string result = StringFormattingUtility.SplitCamelCase("ThingQueryDef");
			Assert.AreEqual("Thing\u00A0Query\u00A0Def", result);
		}

		[TestMethod]
		public void SplitCamelCase_ConsecutiveUppercaseAcronym_SegmentsCorrectly()
		{
			string result = StringFormattingUtility.SplitCamelCase("XMLReader");
			Assert.AreEqual("X\u00A0ML\u00A0Reader", result);
		}

		[TestMethod]
		public void SplitCamelCase_SingleWord_Unchanged()
		{
			Assert.AreEqual("Pawn", StringFormattingUtility.SplitCamelCase("Pawn"));
			Assert.AreEqual("PAWN", StringFormattingUtility.SplitCamelCase("PAWN"));
		}

		[TestMethod]
		public void SplitCamelCase_WithUnderscores_StripsUnderscoresAndSpaces()
		{
			string result = StringFormattingUtility.SplitCamelCase("My_Custom_Thing");
			Assert.AreEqual("My\u00A0Custom\u00A0Thing", result);
		}

		[TestMethod]
		public void SplitCamelCase_NullOrEmpty_ReturnsOriginal()
		{
			Assert.IsNull(StringFormattingUtility.SplitCamelCase(null));
			Assert.AreEqual(string.Empty, StringFormattingUtility.SplitCamelCase(string.Empty));
		}

		[TestMethod]
		public void XmlStringValidator_IsValidTypeXml_ValidAndInvalidCases()
		{
			string validXml = "<TD_Find_Lib.QuerySearch>\n<name>Test</name>\n</TD_Find_Lib.QuerySearch>";
			Assert.IsTrue(XmlStringValidator.IsValidTypeXml(validXml, "TD_Find_Lib.QuerySearch"));

			Assert.IsFalse(XmlStringValidator.IsValidTypeXml("<WrongType>content</WrongType>", "TD_Find_Lib.QuerySearch"));
			Assert.IsFalse(XmlStringValidator.IsValidTypeXml(string.Empty, "TD_Find_Lib.QuerySearch"));
			Assert.IsFalse(XmlStringValidator.IsValidTypeXml(null, "TD_Find_Lib.QuerySearch"));
			Assert.IsFalse(XmlStringValidator.IsValidTypeXml("   ", "TD_Find_Lib.QuerySearch"));
			Assert.IsFalse(XmlStringValidator.IsValidTypeXml(validXml, null));
		}

		[TestMethod]
		public void XmlStringValidator_IsValidListXml_ValidAndInvalidCases()
		{
			string validListXml = "<List_TD_Find_Lib.SearchGroup>\n<li />\n</List_TD_Find_Lib.SearchGroup>";
			Assert.IsTrue(XmlStringValidator.IsValidListXml(validListXml, "TD_Find_Lib.SearchGroup"));

			Assert.IsFalse(XmlStringValidator.IsValidListXml("<TD_Find_Lib.SearchGroup>Single</TD_Find_Lib.SearchGroup>", "TD_Find_Lib.SearchGroup"));
			Assert.IsFalse(XmlStringValidator.IsValidListXml(string.Empty, "TD_Find_Lib.SearchGroup"));
			Assert.IsFalse(XmlStringValidator.IsValidListXml(null, "TD_Find_Lib.SearchGroup"));
		}
	}
}
