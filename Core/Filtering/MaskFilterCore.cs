using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace TD_Find_Lib
{
	/// <summary>
	/// Pure dual-mask bitwise filter for enum flag types across any underlying integer width (8/16/32/64-bit).
	/// Uses cached 64-bit masks and direct memory reinterpretation to eliminate boxing allocations during evaluation.
	/// </summary>
	/// <typeparam name="T">The concrete enum type.</typeparam>
	public sealed class EnumMaskFilterCore<T> where T : Enum
	{
		private T _mustHave;
		private T _cantHave;
		private ulong _mustHaveMask;
		private ulong _cantHaveMask;

		/// <summary>Gets the required flag mask.</summary>
		public T MustHave => _mustHave;

		/// <summary>Gets the prohibited flag mask.</summary>
		public T CantHave => _cantHave;

		/// <summary>
		/// Initializes an empty <see cref="EnumMaskFilterCore{T}"/> with no required or prohibited flags.
		/// </summary>
		public EnumMaskFilterCore()
		{
			_mustHave = default;
			_cantHave = default;
			_mustHaveMask = ToUInt64(_mustHave);
			_cantHaveMask = ToUInt64(_cantHave);
		}

		private EnumMaskFilterCore(T mustHave, T cantHave, ulong mustHaveMask, ulong cantHaveMask)
		{
			_mustHave = mustHave;
			_cantHave = cantHave;
			_mustHaveMask = mustHaveMask;
			_cantHaveMask = cantHaveMask;
		}

		/// <summary>
		/// Replaces both required and prohibited flag masks and updates cached bitmasks.
		/// </summary>
		public void SetMasks(T mustHave, T cantHave)
		{
			_mustHave = mustHave;
			_cantHave = cantHave;
			_mustHaveMask = ToUInt64(mustHave);
			_cantHaveMask = ToUInt64(cantHave);
		}

		/// <summary>
		/// Determines whether <paramref name="value"/> contains all required flags and none of the prohibited flags.
		/// </summary>
		/// <remarks>Time Complexity: O(1). Space Complexity: O(1) with zero boxing.</remarks>
		public bool AppliesTo(T value)
		{
			ulong checkMask = ToUInt64(value);
			return ((_mustHaveMask & checkMask) == _mustHaveMask) && ((_cantHaveMask & checkMask) == 0);
		}

		/// <summary>Returns <c>true</c> if <paramref name="option"/> is included in the required flags.</summary>
		public bool MustContains(T option) => Contains(_mustHaveMask, option);

		/// <summary>Returns <c>true</c> if <paramref name="option"/> is included in the prohibited flags.</summary>
		public bool CantContains(T option) => Contains(_cantHaveMask, option);

		/// <summary>Adds <paramref name="option"/> to the required flags.</summary>
		public void AddMust(T option)
		{
			_mustHaveMask |= ToUInt64(option);
			_mustHave = FromUInt64(_mustHaveMask);
		}

		/// <summary>Removes <paramref name="option"/> from the required flags.</summary>
		public void RemoveMust(T option)
		{
			_mustHaveMask &= ~ToUInt64(option);
			_mustHave = FromUInt64(_mustHaveMask);
		}

		/// <summary>Adds <paramref name="option"/> to the prohibited flags.</summary>
		public void AddCant(T option)
		{
			_cantHaveMask |= ToUInt64(option);
			_cantHave = FromUInt64(_cantHaveMask);
		}

		/// <summary>Removes <paramref name="option"/> from the prohibited flags.</summary>
		public void RemoveCant(T option)
		{
			_cantHaveMask &= ~ToUInt64(option);
			_cantHave = FromUInt64(_cantHaveMask);
		}

		/// <summary>Creates an independent copy of this filter without reflection.</summary>
		public EnumMaskFilterCore<T> Clone() =>
			new(_mustHave, _cantHave, _mustHaveMask, _cantHaveMask);

		/// <summary>
		/// Converts an enum value to a 64-bit unsigned integer without boxing across 1/2/4/8-byte enum types.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ulong ToUInt64(T value)
		{
			return Unsafe.SizeOf<T>() switch
			{
				1 => Unsafe.As<T, byte>(ref value),
				2 => Unsafe.As<T, ushort>(ref value),
				4 => Unsafe.As<T, uint>(ref value),
				8 => Unsafe.As<T, ulong>(ref value),
				_ => Convert.ToUInt64(value)
			};
		}

		/// <summary>
		/// Converts a 64-bit unsigned integer back to <typeparamref name="T"/> without boxing.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T FromUInt64(ulong raw)
		{
			switch (Unsafe.SizeOf<T>())
			{
				case 1:
				{
					byte b = (byte)raw;
					return Unsafe.As<byte, T>(ref b);
				}
				case 2:
				{
					ushort u = (ushort)raw;
					return Unsafe.As<ushort, T>(ref u);
				}
				case 4:
				{
					uint u = (uint)raw;
					return Unsafe.As<uint, T>(ref u);
				}
				case 8:
					return Unsafe.As<ulong, T>(ref raw);
				default:
					return (T)Enum.ToObject(typeof(T), raw);
			}
		}

		private static bool Contains(ulong groupMask, T option)
		{
			ulong optMask = ToUInt64(option);
			return optMask == 0 || (groupMask & optMask) == optMask;
		}
	}

	/// <summary>
	/// Pure dual-mask collection filter evaluating required (must-have) and prohibited (cannot-have) items
	/// with pigeonhole early-exit optimization and zero allocations during evaluation.
	/// </summary>
	/// <typeparam name="T">The item type.</typeparam>
	public sealed class SetMaskFilterCore<T>
	{
		private readonly Func<T, int> _sortKeySelector;

		/// <summary>Gets or sets the list of required items.</summary>
		public List<T> MustHave { get; set; }

		/// <summary>Gets or sets the list of prohibited items.</summary>
		public List<T> CantHave { get; set; }

		/// <summary>
		/// Initializes a new <see cref="SetMaskFilterCore{T}"/> with an optional sort key selector applied on <see cref="AddMust"/> / <see cref="AddCant"/>.
		/// </summary>
		public SetMaskFilterCore(Func<T, int> sortKeySelector = null)
		{
			_sortKeySelector = sortKeySelector;
			MustHave = new List<T>();
			CantHave = new List<T>();
		}

		/// <summary>
		/// Evaluates whether <paramref name="group"/> contains every item in <see cref="MustHave"/>
		/// and no item in <see cref="CantHave"/>.
		/// </summary>
		/// <remarks>
		/// Time Complexity: Best-case O(1) via pigeonhole check (<c>MustHave.Count &gt; group.Count</c>);
		/// Worst-case O((K1 + K2) * M) where M = group.Count.
		/// Space Complexity: O(1) auxiliary allocations.
		/// </remarks>
		public bool AppliesTo(IReadOnlyList<T> group)
		{
			int mustCount = MustHave.Count;
			if (group == null)
				return mustCount == 0;

			int groupCount = group.Count;

			// Pigeonhole principle: if more items are required than present, match is impossible.
			if (mustCount > groupCount)
				return false;

			var comparer = EqualityComparer<T>.Default;

			for (int i = 0; i < mustCount; i++)
			{
				T required = MustHave[i];
				bool found = false;
				for (int j = 0; j < groupCount; j++)
				{
					if (comparer.Equals(group[j], required))
					{
						found = true;
						break;
					}
				}
				if (!found)
					return false;
			}

			int cantCount = CantHave.Count;
			for (int i = 0; i < cantCount; i++)
			{
				T forbidden = CantHave[i];
				for (int j = 0; j < groupCount; j++)
				{
					if (comparer.Equals(group[j], forbidden))
						return false;
				}
			}

			return true;
		}

		/// <summary>Returns <c>true</c> if <paramref name="option"/> is in <see cref="MustHave"/>.</summary>
		public bool MustContains(T option) => MustHave.Contains(option);

		/// <summary>Returns <c>true</c> if <paramref name="option"/> is in <see cref="CantHave"/>.</summary>
		public bool CantContains(T option) => CantHave.Contains(option);

		/// <summary>Adds <paramref name="option"/> to <see cref="MustHave"/>.</summary>
		public void AddMust(T option)
		{
			MustHave.Add(option);
			SortIfConfigured(MustHave);
		}

		/// <summary>Removes <paramref name="option"/> from <see cref="MustHave"/>.</summary>
		public void RemoveMust(T option) => MustHave.Remove(option);

		/// <summary>Adds <paramref name="option"/> to <see cref="CantHave"/>.</summary>
		public void AddCant(T option)
		{
			CantHave.Add(option);
			SortIfConfigured(CantHave);
		}

		/// <summary>Removes <paramref name="option"/> from <see cref="CantHave"/>.</summary>
		public void RemoveCant(T option) => CantHave.Remove(option);

		/// <summary>Creates an independent deep copy of this filter without reflection.</summary>
		public SetMaskFilterCore<T> Clone()
		{
			SetMaskFilterCore<T> clone = new(_sortKeySelector);
			clone.MustHave.AddRange(MustHave);
			clone.CantHave.AddRange(CantHave);
			return clone;
		}

		private void SortIfConfigured(List<T> list)
		{
			if (_sortKeySelector != null && list.Count > 1)
			{
				list.Sort((a, b) => _sortKeySelector(a).CompareTo(_sortKeySelector(b)));
			}
		}
	}
}
