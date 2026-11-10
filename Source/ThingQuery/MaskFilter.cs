using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Base abstraction for dual-mask filters managing required (must-have) and prohibited (cannot-have) selections.
	/// </summary>
	/// <typeparam name="T">The individual element or flag type.</typeparam>
	/// <typeparam name="TGroup">The collection or composite mask type representing grouped options.</typeparam>
	public abstract class MaskFilter<T, TGroup>
	{
		public TGroup mustHave, cantHave;
		public string label;

		public MaskFilter()
		{
			// Subclasses should SetLabel in ctor.
		}

		public virtual MaskFilter<T, TGroup> Clone()
		{
			MaskFilter<T, TGroup> clone = (MaskFilter<T, TGroup>)Activator.CreateInstance(GetType());
			clone.label = label;
			clone.mustHave = mustHave;
			clone.cantHave = cantHave;
			return clone;
		}

		public virtual void PostExposeData()
		{
			if (Scribe.mode == LoadSaveMode.PostLoadInit)
			{
				SetLabel();
			}
		}

		/// <summary>
		/// Determines whether the specified candidate option group satisfies both must-have and cannot-have mask criteria.
		/// </summary>
		/// <param name="group">The candidate group or flag mask to test.</param>
		/// <returns><c>true</c> if all required options are present and no prohibited options are present; otherwise, <c>false</c>.</returns>
		public abstract bool AppliesTo(TGroup group);

		public abstract string MakeLabel(T option);
		public abstract string MakeLabelGroup(TGroup group);

		static readonly Color mustColor = Color.Lerp(Color.green, Color.gray, .5f);
		static readonly Color cantColor = Color.Lerp(Color.red, Color.gray, .5f);

		public void SetLabel()
		{
			string mustLabel = MakeLabelGroup(mustHave);
			string cantLabel = MakeLabelGroup(cantHave);

			StringBuilder sb = new();
			if (mustLabel.Length > 0)
			{
				sb.Append(mustLabel.Colorize(mustColor));
			}
			if (cantLabel.Length > 0)
			{
				if (sb.Length > 0)
					sb.Append(" ; ");
				sb.Append(cantLabel.Colorize(cantColor));
			}
			if (sb.Length == 0)
				label = "TD.AnyOption".Translate();
			else
				label = sb.ToString();
		}

		protected abstract bool Contains(TGroup group, T option);
		protected abstract void Remove(ref TGroup group, T option);
		protected abstract void Add(ref TGroup group, T option);

		public bool MustContains(T option) => Contains(mustHave, option);
		public bool CantContains(T option) => Contains(cantHave, option);
		public void RemoveMust(T option) => Remove(ref mustHave, option);
		public void RemoveCant(T option) => Remove(ref cantHave, option);
		public void AddMust(T option) => Add(ref mustHave, option);
		public void AddCant(T option) => Add(ref cantHave, option);

		public void DrawButton(Rect rect, ThingQuery parentQuery, List<T> options = null)
		{
			if (Widgets.ButtonText(rect, label))
			{
				List<FloatMenuOption> layerOptions = new();
				foreach (T option in options ?? Enum.GetValues(typeof(T)).OfType<T>().Where(t => Convert.ToUInt64(t) != 0))
				{
					layerOptions.Add(new FloatMenuOptionAndRefresh(
						MakeLabel(option),
						() => {
							if (Event.current.button == 1)
							{
								RemoveMust(option);
								RemoveCant(option);
							}
							// Cycle from must => cant => neither
							else if (MustContains(option))
							{
								RemoveMust(option);
								AddCant(option);
							}
							else if (CantContains(option))
							{
								RemoveCant(option);
							}
							else
							{
								AddMust(option);
							}
							SetLabel();
						},
						parentQuery,
						MustContains(option) ? Widgets.CheckboxOnTex
						: CantContains(option) ? Widgets.CheckboxOffTex
						: Widgets.CheckboxPartialTex));
				}

				Find.WindowStack.Add(new FloatMenu(layerOptions));
			}
		}
	}

	/// <summary>
	/// Manages dual-mask filtering for lists of RimWorld <see cref="Def"/> instances.
	/// Evaluates subset inclusion and exclusion with zero delegate heap allocations and early-exit branch pruning.
	/// </summary>
	/// <typeparam name="T">The concrete <see cref="Def"/> type.</typeparam>
	public class MaskFilterDef<T> : MaskFilter<T, List<T>> where T : Def
	{
		private Func<T, int> comparator;

		public MaskFilterDef()
		{
			mustHave = new();
			cantHave = new();
			SetLabel();
		}

		public MaskFilterDef(Func<T, int> c) : this()
		{
			comparator = c;
		}

		public override MaskFilter<T, List<T>> Clone()
		{
			MaskFilterDef<T> clone = (MaskFilterDef<T>)base.Clone();
			clone.mustHave = mustHave.ToList();
			clone.cantHave = cantHave.ToList();
			clone.comparator = comparator;
			return clone;
		}

		public override void PostExposeData()
		{
			base.PostExposeData();

			Scribe_Collections.Look(ref mustHave, "mustHave");
			Scribe_Collections.Look(ref cantHave, "cannotHave");
		}

		/// <inheritdoc />
		/// <remarks>
		/// <para>
		/// Time Complexity:
		/// Best-case O(1) via pigeonhole principle check (if mustHave.Count > group.Count) or first missing required element;
		/// Worst-case O(K1 * M + K2 * M) where M = group.Count, K1 = mustHave.Count, K2 = cantHave.Count.
		/// </para>
		/// <para>Space Complexity: O(1) auxiliary space with zero heap allocations.</para>
		/// </remarks>
		public override bool AppliesTo(List<T> group)
		{
			if (group == null)
				return mustHave.Count == 0;

			int mustCount = mustHave.Count;
			int groupCount = group.Count;

			// Pigeonhole principle: if more items are required than the candidate group has, it cannot match.
			if (mustCount > groupCount)
				return false;

			// Verify that every required item is present in the group.
			for (int i = 0; i < mustCount; i++)
			{
				T required = mustHave[i];
				bool found = false;
				for (int j = 0; j < groupCount; j++)
				{
					if (EqualityComparer<T>.Default.Equals(group[j], required))
					{
						found = true;
						break;
					}
				}
				if (!found)
					return false;
			}

			// Verify that no prohibited item is present in the group.
			int cantCount = cantHave.Count;
			if (cantCount > 0)
			{
				for (int i = 0; i < cantCount; i++)
				{
					T forbidden = cantHave[i];
					for (int j = 0; j < groupCount; j++)
					{
						if (EqualityComparer<T>.Default.Equals(group[j], forbidden))
							return false;
					}
				}
			}

			return true;
		}

		public override string MakeLabel(T def) => def.LabelCap;
		public override string MakeLabelGroup(List<T> defs) =>
			string.Join(", ", defs.Select(d => d.LabelCap));

		protected override bool Contains(List<T> group, T option) => group.Contains(option);
		protected override void Remove(ref List<T> group, T option) => group.Remove(option);
		protected override void Add(ref List<T> group, T option)
		{
			group.Add(option);
			if (comparator != null)
				group.SortBy(comparator);
		}
	}

	/// <summary>
	/// Manages dual-mask filtering for bitwise Enum flag combinations across all enum underlying types.
	/// Caches 64-bit integer bitmasks internally to completely eliminate boxing allocations during game-tick item evaluation
	/// and safely handle any enum backing type (byte, sbyte, short, ushort, int, uint, long, ulong).
	/// </summary>
	/// <typeparam name="T">The concrete Enum type.</typeparam>
	public class MaskFilterEnum<T> : MaskFilter<T, T> where T : Enum
	{
		private ulong _mustHaveMask;
		private ulong _cantHaveMask;

		/// <summary>
		/// Converts an enum value to a 64-bit unsigned integer without boxing allocations across all enum primitive sizes.
		/// </summary>
		/// <param name="value">The enum value to convert.</param>
		/// <returns>A 64-bit unsigned integer bitmask representation.</returns>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static ulong ToUInt64(T value)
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
		/// Converts a 64-bit unsigned integer bitmask back to an enum value without boxing allocations.
		/// </summary>
		/// <param name="raw">The 64-bit unsigned integer bitmask.</param>
		/// <returns>The reconstructed enum value of type <typeparamref name="T"/>.</returns>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static T FromUInt64(ulong raw)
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
				{
					return Unsafe.As<ulong, T>(ref raw);
				}
				default:
					return (T)Enum.ToObject(typeof(T), raw);
			}
		}

		private void UpdateCachedMasks()
		{
			_mustHaveMask = ToUInt64(mustHave);
			_cantHaveMask = ToUInt64(cantHave);
		}

		public MaskFilterEnum()
		{
			UpdateCachedMasks();
			SetLabel();
		}

		public override MaskFilter<T, T> Clone()
		{
			MaskFilterEnum<T> clone = (MaskFilterEnum<T>)base.Clone();
			clone._mustHaveMask = _mustHaveMask;
			clone._cantHaveMask = _cantHaveMask;
			return clone;
		}

		public override void PostExposeData()
		{
			base.PostExposeData();

			Scribe_Values.Look(ref mustHave, "mustHave");
			Scribe_Values.Look(ref cantHave, "cannotHave");

			UpdateCachedMasks();
		}

		/// <inheritdoc />
		/// <remarks>
		/// <para>Time Complexity: O(1) bitwise operations.</para>
		/// <para>Space Complexity: O(1) with zero boxing allocations due to cached bitmasks and direct memory reinterpretation.</para>
		/// </remarks>
		public override bool AppliesTo(T check)
		{
			ulong checkMask = ToUInt64(check);
			return ((_mustHaveMask & checkMask) == _mustHaveMask) && ((_cantHaveMask & checkMask) == 0);
		}

		private readonly string defaultLabel = default(T).ToString();
		public override string MakeLabel(T val)
		{
			string result = val.ToString();
			if (result == defaultLabel)
				return "TD.AnyOption".Translate();
			return result;
		}
		public override string MakeLabelGroup(T val)
		{
			string result = val.ToString();
			if (result == defaultLabel)
				return "";
			return result;
		}

		protected override bool Contains(T group, T option)
		{
			ulong optMask = ToUInt64(option);
			return optMask == 0 || (ToUInt64(group) & optMask) == optMask;
		}

		protected override void Remove(ref T group, T option)
		{
			group = FromUInt64(ToUInt64(group) & ~ToUInt64(option));
			UpdateCachedMasks();
		}

		protected override void Add(ref T group, T option)
		{
			group = FromUInt64(ToUInt64(group) | ToUInt64(option));
			UpdateCachedMasks();
		}
	}
}
