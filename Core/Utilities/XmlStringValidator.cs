using System;

namespace TD_Find_Lib
{
	/// <summary>
	/// Validates XML wrapper headers used by Scribe string serialization without depending on RimWorld's Scribe runtime.
	/// </summary>
	public static class XmlStringValidator
	{
		/// <summary>Prefix prepended to list wrapper root XML tags.</summary>
		public const string ListPrefix = "List_";

		/// <summary>
		/// Formats the root element tag name for a single serialized object of <paramref name="typeName"/>.
		/// </summary>
		/// <param name="typeName">The serialized type name (typically <c>typeof(T).ToString()</c>).</param>
		/// <returns>The opening XML tag prefix <c>&lt;TypeName&gt;</c>.</returns>
		public static string FormatTypeHeader(string typeName) => $"<{typeName}>";

		/// <summary>
		/// Formats the root element tag name for a serialized list of <paramref name="typeName"/>.
		/// </summary>
		/// <param name="typeName">The serialized element type name (typically <c>typeof(T).ToString()</c>).</param>
		/// <returns>The opening XML tag prefix <c>&lt;List_TypeName&gt;</c>.</returns>
		public static string FormatListHeader(string typeName) => $"<{ListPrefix}{typeName}>";

		/// <summary>
		/// Determines whether <paramref name="xmlText"/> starts with the expected single-object wrapper tag for <paramref name="typeName"/>.
		/// </summary>
		/// <param name="xmlText">The raw XML string to check.</param>
		/// <param name="typeName">The expected type name.</param>
		/// <returns><c>true</c> if non-empty and starting with <c>&lt;typeName&gt;</c>; otherwise, <c>false</c>.</returns>
		/// <remarks>Time Complexity: O(L) where L is <paramref name="typeName"/> length. Space Complexity: O(1) with zero heap allocations.</remarks>
		public static bool IsValidTypeXml(string xmlText, string typeName)
		{
			if (string.IsNullOrEmpty(xmlText) || string.IsNullOrEmpty(typeName))
				return false;

			int requiredLength = typeName.Length + 2;
			if (xmlText.Length < requiredLength)
				return false;

			return xmlText[0] == '<' &&
				xmlText[typeName.Length + 1] == '>' &&
				xmlText.AsSpan(1, typeName.Length).SequenceEqual(typeName.AsSpan());
		}

		/// <summary>
		/// Determines whether <paramref name="xmlText"/> starts with the expected list wrapper tag for <paramref name="typeName"/>.
		/// </summary>
		/// <param name="xmlText">The raw XML string to check.</param>
		/// <param name="typeName">The expected element type name.</param>
		/// <returns><c>true</c> if non-empty and starting with <c>&lt;List_typeName&gt;</c>; otherwise, <c>false</c>.</returns>
		/// <remarks>Time Complexity: O(L) where L is <paramref name="typeName"/> length. Space Complexity: O(1) with zero heap allocations.</remarks>
		public static bool IsValidListXml(string xmlText, string typeName)
		{
			if (string.IsNullOrEmpty(xmlText) || string.IsNullOrEmpty(typeName))
				return false;

			int prefixLen = ListPrefix.Length;
			int requiredLength = prefixLen + typeName.Length + 2;
			if (xmlText.Length < requiredLength)
				return false;

			return xmlText[0] == '<' &&
				xmlText[prefixLen + typeName.Length + 1] == '>' &&
				xmlText.AsSpan(1, prefixLen).SequenceEqual(ListPrefix.AsSpan()) &&
				xmlText.AsSpan(1 + prefixLen, typeName.Length).SequenceEqual(typeName.AsSpan());
		}
	}
}
