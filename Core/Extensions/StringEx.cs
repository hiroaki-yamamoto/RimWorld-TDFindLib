using System.Text.RegularExpressions;

namespace TD_Find_Lib
{
	/// <summary>
	/// Provides pure string manipulation helpers decoupled from RimWorld localization APIs.
	/// </summary>
	public static class StringFormattingUtility
	{
		private static readonly Regex CamelCaseBoundaryRegex = new(
			@"(\B[A-Z]+?(?=[A-Z][^A-Z])|\B[A-Z]+?(?=[^A-Z]))",
			RegexOptions.Compiled);

		/// <summary>
		/// Strips underscores and inserts non-breaking spaces (<c>\u00A0</c>) at camelCase / PascalCase word boundaries.
		/// </summary>
		/// <param name="str">The input identifier string.</param>
		/// <returns>The formatted string, or the original value if <c>null</c> or empty.</returns>
		public static string SplitCamelCase(string str) =>
			string.IsNullOrEmpty(str)
				? str
				: CamelCaseBoundaryRegex.Replace(str.Replace("_", string.Empty), "\u00A0$1");
	}
}
