using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace TD_Find_Lib
{
	/// <summary>
	/// Thread-safe dual-mask bitwise filter for enum flag types across any underlying integer width (8/16/32/64-bit).
	/// Uses immutable volatile mask snapshots and direct memory reinterpretation for lock-free, zero-boxing evaluation.
	/// </summary>
	/// <typeparam name="T">The concrete enum type.</typeparam>
	public sealed class EnumMaskFilterCore<T> where T : Enum
	{
		private sealed class MaskSnapshot
		{
			public readonly T MustHave;
			public readonly T CantHave;
			public readonly ulong MustHaveMask;
			public readonly ulong CantHaveMask;

			public MaskSnapshot(T mustHave, T cantHave, ulong mustHaveMask, ulong cantHaveMask)
			{
				MustHave = mustHave;
				CantHave = cantHave;
				MustHaveMask = mustHaveMask;
				CantHaveMask = cantHaveMask;
			}
		}

		private readonly object _lock = new();
		private volatile MaskSnapshot _state;

		/// <summary>Gets the required flag mask.</summary>
		public T MustHave => _state.MustHave;

		/// <summary>Gets the prohibited flag mask.</summary>
		public T CantHave => _state.CantHave;

		/// <summary>
		/// Initializes an empty <see cref="EnumMaskFilterCore{T}"/> with no required or prohibited flags.
		/// </summary>
		public EnumMaskFilterCore()
		{
			T empty = default;
			ulong emptyMask = ToUInt64(empty);
			_state = new MaskSnapshot(empty, empty, emptyMask, emptyMask);
		}

		private EnumMaskFilterCore(MaskSnapshot snapshot)
		{
			_state = snapshot;
		}

		/// <summary>
		/// Replaces both required and prohibited flag masks atomically and updates cached bitmasks.
		/// </summary>
		public void SetMasks(T mustHave, T cantHave)
		{
			ulong mustMask = ToUInt64(mustHave);
			ulong cantMask = ToUInt64(cantHave);
			lock (_lock)
			{
				_state = new MaskSnapshot(mustHave, cantHave, mustMask, cantMask);
			}
		}

		/// <summary>
		/// Determines whether <paramref name="value"/> contains all required flags and none of the prohibited flags.
		/// </summary>
		/// <remarks>Time Complexity: O(1). Space Complexity: O(1) with zero boxing and lock-free snapshot read.</remarks>
		public bool AppliesTo(T value)
		{
			MaskSnapshot snapshot = _state;
			ulong checkMask = ToUInt64(value);
			return ((snapshot.MustHaveMask & checkMask) == snapshot.MustHaveMask) && ((snapshot.CantHaveMask & checkMask) == 0);
		}

		/// <summary>Returns <c>true</c> if <paramref name="option"/> is included in the required flags.</summary>
		public bool MustContains(T option) => Contains(_state.MustHaveMask, option);

		/// <summary>Returns <c>true</c> if <paramref name="option"/> is included in the prohibited flags.</summary>
		public bool CantContains(T option) => Contains(_state.CantHaveMask, option);

		/// <summary>Adds <paramref name="option"/> to the required flags.</summary>
		public void AddMust(T option)
		{
			ulong optMask = ToUInt64(option);
			lock (_lock)
			{
				MaskSnapshot current = _state;
				ulong nextMask = current.MustHaveMask | optMask;
				_state = new MaskSnapshot(FromUInt64(nextMask), current.CantHave, nextMask, current.CantHaveMask);
			}
		}

		/// <summary>Removes <paramref name="option"/> from the required flags.</summary>
		public void RemoveMust(T option)
		{
			ulong optMask = ToUInt64(option);
			lock (_lock)
			{
				MaskSnapshot current = _state;
				ulong nextMask = current.MustHaveMask & ~optMask;
				_state = new MaskSnapshot(FromUInt64(nextMask), current.CantHave, nextMask, current.CantHaveMask);
			}
		}

		/// <summary>Adds <paramref name="option"/> to the prohibited flags.</summary>
		public void AddCant(T option)
		{
			ulong optMask = ToUInt64(option);
			lock (_lock)
			{
				MaskSnapshot current = _state;
				ulong nextMask = current.CantHaveMask | optMask;
				_state = new MaskSnapshot(current.MustHave, FromUInt64(nextMask), current.MustHaveMask, nextMask);
			}
		}

		/// <summary>Removes <paramref name="option"/> from the prohibited flags.</summary>
		public void RemoveCant(T option)
		{
			ulong optMask = ToUInt64(option);
			lock (_lock)
			{
				MaskSnapshot current = _state;
				ulong nextMask = current.CantHaveMask & ~optMask;
				_state = new MaskSnapshot(current.MustHave, FromUInt64(nextMask), current.MustHaveMask, nextMask);
			}
		}

		/// <summary>Creates an independent copy of this filter without reflection.</summary>
		public EnumMaskFilterCore<T> Clone() => new(_state);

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
	/// Thread-safe dual-mask collection filter evaluating required (must-have) and prohibited (cannot-have) items
	/// with pigeonhole early-exit optimization and adaptive O(M + K1 + K2) hash acceleration for larger sets.
	/// </summary>
	/// <typeparam name="T">The item type.</typeparam>
	public sealed class SetMaskFilterCore<T>
	{
		private const int HashLookupProductThreshold = 64;

		private readonly object _lock = new();
		private readonly Func<T, int> _sortKeySelector;
		private List<T> _mustHave;
		private List<T> _cantHave;

		/// <summary>Gets or sets the list of required items.</summary>
		public List<T> MustHave
		{
			get
			{
				lock (_lock)
					return _mustHave;
			}
			set
			{
				lock (_lock)
					_mustHave = value ?? new List<T>();
			}
		}

		/// <summary>Gets or sets the list of prohibited items.</summary>
		public List<T> CantHave
		{
			get
			{
				lock (_lock)
					return _cantHave;
			}
			set
			{
				lock (_lock)
					_cantHave = value ?? new List<T>();
			}
		}

		/// <summary>
		/// Initializes a new <see cref="SetMaskFilterCore{T}"/> with an optional sort key selector applied on <see cref="AddMust"/> / <see cref="AddCant"/>.
		/// </summary>
		public SetMaskFilterCore(Func<T, int> sortKeySelector = null)
		{
			_sortKeySelector = sortKeySelector;
			_mustHave = new List<T>();
			_cantHave = new List<T>();
		}

		/// <summary>
		/// Evaluates whether <paramref name="group"/> contains every item in <see cref="MustHave"/>
		/// and no item in <see cref="CantHave"/>.
		/// </summary>
		/// <remarks>
		/// Time Complexity: Best-case O(1) via pigeonhole check (<c>MustHave.Count &gt; group.Count</c>);
		/// O((K1 + K2) * M) zero-allocation scan for tiny sets; O(M + K1 + K2) via hash set for larger sets.
		/// </remarks>
		public bool AppliesTo(IReadOnlyList<T> group)
		{
			lock (_lock)
			{
				int mustCount = _mustHave.Count;
				if (group == null)
					return mustCount == 0;

				int groupCount = group.Count;

				// Pigeonhole principle: if more items are required than present, match is impossible.
				if (mustCount > groupCount)
					return false;

				int cantCount = _cantHave.Count;
				if (mustCount == 0 && cantCount == 0)
					return true;

				// Adaptive hash lookup for larger sets to achieve O(M + K1 + K2) time complexity
				if ((long)groupCount * (mustCount + cantCount) >= HashLookupProductThreshold)
				{
					HashSet<T> groupSet = new(groupCount);
					for (int i = 0; i < groupCount; i++)
						groupSet.Add(group[i]);

					for (int i = 0; i < mustCount; i++)
					{
						if (!groupSet.Contains(_mustHave[i]))
							return false;
					}

					for (int i = 0; i < cantCount; i++)
					{
						if (groupSet.Contains(_cantHave[i]))
							return false;
					}

					return true;
				}

				var comparer = EqualityComparer<T>.Default;

				for (int i = 0; i < mustCount; i++)
				{
					T required = _mustHave[i];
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

				for (int i = 0; i < cantCount; i++)
				{
					T forbidden = _cantHave[i];
					for (int j = 0; j < groupCount; j++)
					{
						if (comparer.Equals(group[j], forbidden))
							return false;
					}
				}

				return true;
			}
		}

		/// <summary>Returns <c>true</c> if <paramref name="option"/> is in <see cref="MustHave"/>.</summary>
		public bool MustContains(T option)
		{
			lock (_lock)
				return _mustHave.Contains(option);
		}

		/// <summary>Returns <c>true</c> if <paramref name="option"/> is in <see cref="CantHave"/>.</summary>
		public bool CantContains(T option)
		{
			lock (_lock)
				return _cantHave.Contains(option);
		}

		/// <summary>Adds <paramref name="option"/> to <see cref="MustHave"/>.</summary>
		public void AddMust(T option)
		{
			lock (_lock)
			{
				_mustHave.Add(option);
				SortIfConfigured(_mustHave);
			}
		}

		/// <summary>Removes <paramref name="option"/> from <see cref="MustHave"/>.</summary>
		public void RemoveMust(T option)
		{
			lock (_lock)
				_mustHave.Remove(option);
		}

		/// <summary>Adds <paramref name="option"/> to <see cref="CantHave"/>.</summary>
		public void AddCant(T option)
		{
			lock (_lock)
			{
				_cantHave.Add(option);
				SortIfConfigured(_cantHave);
			}
		}

		/// <summary>Removes <paramref name="option"/> from <see cref="CantHave"/>.</summary>
		public void RemoveCant(T option)
		{
			lock (_lock)
				_cantHave.Remove(option);
		}

		/// <summary>Creates an independent deep copy of this filter without reflection.</summary>
		public SetMaskFilterCore<T> Clone()
		{
			lock (_lock)
			{
				SetMaskFilterCore<T> clone = new(_sortKeySelector);
				clone._mustHave.AddRange(_mustHave);
				clone._cantHave.AddRange(_cantHave);
				return clone;
			}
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
