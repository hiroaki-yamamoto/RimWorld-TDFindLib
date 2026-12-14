using System;
using System.Collections.Generic;

namespace TD_Find_Lib
{
	/// <summary>
	/// Evaluates whether a search provider/receiver source specification matches a requesting context.
	/// </summary>
	/// <remarks>
	/// Adheres to the Single Responsibility Principle (SRP) by isolating source tag parsing and matching
	/// logic from GUI presentation classes. Thread-safe and stateless.
	/// </remarks>
	public static class SearchTransferSourceMatcher
	{
		private const int HashSetThreshold = 8;

		/// <summary>
		/// Determines whether two source specifications match.
		/// </summary>
		/// <param name="otherSource">The source specification of the endpoint (provider or receiver).</param>
		/// <param name="thisSource">The source specification of the current caller context.</param>
		/// <returns>
		/// <c>true</c> if the sources match; otherwise, <c>false</c>.
		/// Returns <c>false</c> if either argument is <c>null</c> or empty.
		/// </returns>
		/// <remarks>
		/// <para>
		/// Time Complexity: O(min(N, M)) for single-tag and '=' comparisons; O(N + M) for multi-tag comparisons
		/// with large tag lists via hash-based lookup.
		/// </para>
		/// <para>
		/// Space Complexity: O(1) heap allocations for single-tag, '=' prefix, and small comma-separated comparisons
		/// via <see cref="ReadOnlySpan{T}"/> slicing.
		/// </para>
		/// </remarks>
		public static bool IsMatch(string otherSource, string thisSource)
		{
			if (string.IsNullOrEmpty(otherSource) || string.IsNullOrEmpty(thisSource))
				return false;

			// Prefix '=' denotes an exact inequality requirement: otherSource[1..] must not equal thisSource
			if (otherSource[0] == '=')
			{
				return !otherSource.AsSpan(1).SequenceEqual(thisSource.AsSpan());
			}

			// Fast path: single token comparison without splitting
			int otherComma = otherSource.IndexOf(',');
			int thisComma = thisSource.IndexOf(',');

			if (otherComma == -1 && thisComma == -1)
			{
				return string.Equals(otherSource, thisSource, StringComparison.Ordinal);
			}

			// For large tag lists, use O(N + M) HashSet lookup
			if (CountCommas(otherSource) >= HashSetThreshold && CountCommas(thisSource) >= HashSetThreshold)
			{
				return IntersectsUsingHashSet(otherSource, thisSource);
			}

			// Allocation-free span-based comparison for typical small multi-tag specifications
			ReadOnlySpan<char> otherSpan = otherSource.AsSpan();
			ReadOnlySpan<char> thisSpan = thisSource.AsSpan();

			while (!otherSpan.IsEmpty)
			{
				ReadOnlySpan<char> otherToken = NextTrimmedToken(ref otherSpan);
				if (otherToken.IsEmpty)
					continue;

				ReadOnlySpan<char> scanThis = thisSpan;
				while (!scanThis.IsEmpty)
				{
					ReadOnlySpan<char> thisToken = NextTrimmedToken(ref scanThis);
					if (otherToken.SequenceEqual(thisToken))
						return true;
				}
			}

			return false;
		}

		private static int CountCommas(string text)
		{
			int count = 0;
			for (int i = 0; i < text.Length; i++)
			{
				if (text[i] == ',')
					count++;
			}
			return count;
		}

		private static ReadOnlySpan<char> NextTrimmedToken(ref ReadOnlySpan<char> remaining)
		{
			int commaIdx = remaining.IndexOf(',');
			ReadOnlySpan<char> token;
			if (commaIdx < 0)
			{
				token = remaining;
				remaining = ReadOnlySpan<char>.Empty;
			}
			else
			{
				token = remaining.Slice(0, commaIdx);
				remaining = remaining.Slice(commaIdx + 1);
			}

			return token.Trim();
		}

		private static bool IntersectsUsingHashSet(string otherSource, string thisSource)
		{
			HashSet<string> thisSet = new(StringComparer.Ordinal);
			ReadOnlySpan<char> thisSpan = thisSource.AsSpan();
			while (!thisSpan.IsEmpty)
			{
				ReadOnlySpan<char> token = NextTrimmedToken(ref thisSpan);
				if (!token.IsEmpty)
					thisSet.Add(token.ToString());
			}

			if (thisSet.Count == 0)
				return false;

			var lookup = thisSet.GetAlternateLookup<ReadOnlySpan<char>>();
			ReadOnlySpan<char> otherSpan = otherSource.AsSpan();
			while (!otherSpan.IsEmpty)
			{
				ReadOnlySpan<char> token = NextTrimmedToken(ref otherSpan);
				if (!token.IsEmpty && lookup.Contains(token))
					return true;
			}

			return false;
		}
	}
}
