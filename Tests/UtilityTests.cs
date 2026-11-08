using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit test suite verifying general utility and helper methods, including string formatting and XML validation.
	/// </summary>
	[TestClass]
	public class UtilityTests
	{
		#region SplitCamelCase Tests

		/// <summary>
		/// Verifies that standard camelCase / PascalCase words are separated with non-breaking spaces.
		/// </summary>
		[TestMethod]
		public void SplitCamelCase_PascalCase_SplitsWithNbsp()
		{
			// Act
			string result = "ThingQueryDef".SplitCamelCase();

			// Assert: Non-breaking space is '\u00A0'
			Assert.AreEqual("Thing\u00A0Query\u00A0Def", result);
		}

		/// <summary>
		/// Verifies that consecutive capital letters (acronyms) followed by lowercase are segmented.
		/// </summary>
		[TestMethod]
		public void SplitCamelCase_ConsecutiveUppercaseAcronym_SegmentsCorrectly()
		{
			// Act
			string result = "XMLReader".SplitCamelCase();

			// Assert: Non-greedy uppercase match segments consecutive capitals
			Assert.AreEqual("X\u00A0ML\u00A0Reader", result);
		}

		/// <summary>
		/// Verifies that single words are returned without injected spaces.
		/// </summary>
		[TestMethod]
		public void SplitCamelCase_SingleWord_Unchanged()
		{
			// Act & Assert
			Assert.AreEqual("Pawn", "Pawn".SplitCamelCase());
			Assert.AreEqual("PAWN", "PAWN".SplitCamelCase());
		}

		/// <summary>
		/// Verifies that underscores are removed and word boundaries capitalized are spaced.
		/// </summary>
		[TestMethod]
		public void SplitCamelCase_WithUnderscores_StripsUnderscoresAndSpaces()
		{
			// Act
			string result = "My_Custom_Thing".SplitCamelCase();

			// Assert
			Assert.AreEqual("My\u00A0Custom\u00A0Thing", result);
		}

		/// <summary>
		/// Verifies that null or empty strings are safely returned without throwing.
		/// </summary>
		[TestMethod]
		public void SplitCamelCase_NullOrEmpty_ReturnsOriginal()
		{
			// Act & Assert
			Assert.IsNull(((string)null).SplitCamelCase());
			Assert.AreEqual(string.Empty, string.Empty.SplitCamelCase());
		}

		#endregion

		#region ScribeXmlFromString Validation Tests

		/// <summary>
		/// Verifies that <see cref="ScribeXmlFromString.IsValid{T}"/> accepts well-formed XML strings starting with the type tag.
		/// </summary>
		[TestMethod]
		public void ScribeXmlFromString_IsValid_ValidTypeHeader_ReturnsTrue()
		{
			// Arrange
			string validXml = $"<{typeof(QuerySearch)}>\n<name>Test</name>\n</{typeof(QuerySearch)}>";

			// Act & Assert
			Assert.IsTrue(ScribeXmlFromString.IsValid<QuerySearch>(validXml));
		}

		/// <summary>
		/// Verifies that <see cref="ScribeXmlFromString.IsValid{T}"/> rejects mismatched tags, empty, or null strings.
		/// </summary>
		[TestMethod]
		public void ScribeXmlFromString_IsValid_InvalidOrNull_ReturnsFalse()
		{
			// Act & Assert
			Assert.IsFalse(ScribeXmlFromString.IsValid<QuerySearch>("<WrongType>content</WrongType>"));
			Assert.IsFalse(ScribeXmlFromString.IsValid<QuerySearch>(string.Empty));
			Assert.IsFalse(ScribeXmlFromString.IsValid<QuerySearch>(null));
			Assert.IsFalse(ScribeXmlFromString.IsValid<QuerySearch>("   "));
		}

		/// <summary>
		/// Verifies that <see cref="ScribeXmlFromString.IsValidList{T}"/> accepts well-formed list XML strings.
		/// </summary>
		[TestMethod]
		public void ScribeXmlFromString_IsValidList_ValidListHeader_ReturnsTrue()
		{
			// Arrange
			string validListXml = $"<List_{typeof(SearchGroup)}>\n<li />\n</List_{typeof(SearchGroup)}>";

			// Act & Assert
			Assert.IsTrue(ScribeXmlFromString.IsValidList<SearchGroup>(validListXml));
		}

		/// <summary>
		/// Verifies that <see cref="ScribeXmlFromString.IsValidList{T}"/> rejects mismatched tags, empty, or null strings.
		/// </summary>
		[TestMethod]
		public void ScribeXmlFromString_IsValidList_InvalidOrNull_ReturnsFalse()
		{
			// Act & Assert
			Assert.IsFalse(ScribeXmlFromString.IsValidList<SearchGroup>($"<{typeof(SearchGroup)}>Single</{typeof(SearchGroup)}>"));
			Assert.IsFalse(ScribeXmlFromString.IsValidList<SearchGroup>(string.Empty));
			Assert.IsFalse(ScribeXmlFromString.IsValidList<SearchGroup>(null));
		}

		#endregion
	}
}
