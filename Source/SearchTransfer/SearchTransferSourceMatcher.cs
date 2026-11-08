using System;
using System.Linq;

namespace TD_Find_Lib
{
	/// <summary>
	/// Evaluates whether a search provider/receiver source specification matches a requesting context.
	/// </summary>
	/// <remarks>
	/// Adheres to the Single Responsibility Principle (SRP) by isolating source tag parsing and matching
	/// logic from GUI presentation classes.
	/// </remarks>
	public static class SearchTransferSourceMatcher
	{
		/// <summary>
		/// Determines whether two source specifications match.
		/// </summary>
		/// <param name="otherSource">The source specification of the endpoint (provider or receiver).</param>
		/// <param name="thisSource">The source specification of the current caller context.</param>
		/// <returns>
		/// <c>true</c> if the sources match; otherwise, <c>false</c>.
		/// Returns <c>false</c> if either argument is <c>null</c>.
		/// </returns>
		/// <remarks>
		/// <para>
		/// Time Complexity: O(N + M) where N and M are the lengths of <paramref name="otherSource"/> and <paramref name="thisSource"/>.
		/// In common non-comma cases, direct string equality check runs in O(min(N, M)) with O(1) space complexity.
		/// </para>
		/// <para>
		/// Space Complexity: O(1) heap allocations for single-tag comparisons; O(K) temporary string tokens when commas are present.
		/// </para>
		/// </remarks>
		public static bool IsMatch(string otherSource, string thisSource)
		{
			if (otherSource == null || thisSource == null)
				return false;

			if (otherSource.Length == 0 || thisSource.Length == 0)
				return false;

			// Prefix '=' denotes an exact inequality requirement: otherSource must not equal thisSource
			if (otherSource[0] == '=')
			{
				string requiredExact = otherSource.Substring(1);
				return !string.Equals(requiredExact, thisSource, StringComparison.Ordinal);
			}

			// Fast path: single token comparison without string.Split allocations
			int otherComma = otherSource.IndexOf(',');
			int thisComma = thisSource.IndexOf(',');

			if (otherComma == -1 && thisComma == -1)
			{
				return string.Equals(otherSource, thisSource, StringComparison.Ordinal);
			}

			// Multi-tag matching: check if any tag in otherSource intersects with any tag in thisSource
			string[] otherTokens = otherSource.Split(',');
			string[] thisTokens = thisSource.Split(',');

			for (int i = 0; i < otherTokens.Length; i++)
			{
				string token = otherTokens[i].Trim();
				if (token.Length == 0)
					continue;

				for (int j = 0; j < thisTokens.Length; j++)
				{
					if (string.Equals(token, thisTokens[j].Trim(), StringComparison.Ordinal))
						return true;
				}
			}

			return false;
		}
	}
}
