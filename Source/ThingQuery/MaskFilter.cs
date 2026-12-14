using System;
using System.Collections.Generic;
using System.Linq;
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
	/// Delegates core subset evaluation to <see cref="SetMaskFilterCore{T}"/>.
	/// </summary>
	/// <typeparam name="T">The concrete <see cref="Def"/> type.</typeparam>
	public class MaskFilterDef<T> : MaskFilter<T, List<T>> where T : Def
	{
		private readonly SetMaskFilterCore<T> _core;
		private readonly Func<T, int> _comparator;

		public MaskFilterDef()
		{
			_core = new SetMaskFilterCore<T>();
			mustHave = _core.MustHave;
			cantHave = _core.CantHave;
			SetLabel();
		}

		public MaskFilterDef(Func<T, int> c)
		{
			_comparator = c;
			_core = new SetMaskFilterCore<T>(c);
			mustHave = _core.MustHave;
			cantHave = _core.CantHave;
			SetLabel();
		}

		public override MaskFilter<T, List<T>> Clone()
		{
			MaskFilterDef<T> clone = new(_comparator)
			{
				label = label
			};
			clone.mustHave.AddRange(mustHave);
			clone.cantHave.AddRange(cantHave);
			return clone;
		}

		public override void PostExposeData()
		{
			base.PostExposeData();

			Scribe_Collections.Look(ref mustHave, "mustHave");
			Scribe_Collections.Look(ref cantHave, "cannotHave");

			mustHave ??= new List<T>();
			cantHave ??= new List<T>();
			_core.MustHave = mustHave;
			_core.CantHave = cantHave;
		}

		/// <inheritdoc />
		public override bool AppliesTo(List<T> group)
		{
			SyncCoreCollections();
			return _core.AppliesTo(group);
		}

		public override string MakeLabel(T def) => def.LabelCap;
		public override string MakeLabelGroup(List<T> defs) =>
			string.Join(", ", defs.Select(d => d.LabelCap));

		protected override bool Contains(List<T> group, T option) => group.Contains(option);
		protected override void Remove(ref List<T> group, T option) => group.Remove(option);
		protected override void Add(ref List<T> group, T option)
		{
			group.Add(option);
			if (_comparator != null && group.Count > 1)
				group.Sort((a, b) => _comparator(a).CompareTo(_comparator(b)));
		}

		private void SyncCoreCollections()
		{
			if (!ReferenceEquals(_core.MustHave, mustHave))
				_core.MustHave = mustHave ??= new List<T>();
			if (!ReferenceEquals(_core.CantHave, cantHave))
				_core.CantHave = cantHave ??= new List<T>();
		}
	}

	/// <summary>
	/// Manages dual-mask filtering for bitwise Enum flag combinations across all enum underlying types.
	/// Delegates bitmask logic to <see cref="EnumMaskFilterCore{T}"/>.
	/// </summary>
	/// <typeparam name="T">The concrete Enum type.</typeparam>
	public class MaskFilterEnum<T> : MaskFilter<T, T> where T : Enum
	{
		private readonly EnumMaskFilterCore<T> _core = new();

		public MaskFilterEnum()
		{
			mustHave = _core.MustHave;
			cantHave = _core.CantHave;
			SetLabel();
		}

		public override MaskFilter<T, T> Clone()
		{
			MaskFilterEnum<T> clone = new()
			{
				label = label,
				mustHave = mustHave,
				cantHave = cantHave
			};
			clone._core.SetMasks(mustHave, cantHave);
			return clone;
		}

		public override void PostExposeData()
		{
			base.PostExposeData();

			Scribe_Values.Look(ref mustHave, "mustHave");
			Scribe_Values.Look(ref cantHave, "cannotHave");

			_core.SetMasks(mustHave, cantHave);
		}

		/// <inheritdoc />
		public override bool AppliesTo(T check) => _core.AppliesTo(check);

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
			ulong optMask = EnumMaskFilterCore<T>.ToUInt64(option);
			return optMask == 0 || (EnumMaskFilterCore<T>.ToUInt64(group) & optMask) == optMask;
		}

		protected override void Remove(ref T group, T option)
		{
			group = EnumMaskFilterCore<T>.FromUInt64(
				EnumMaskFilterCore<T>.ToUInt64(group) & ~EnumMaskFilterCore<T>.ToUInt64(option));
			_core.SetMasks(mustHave, cantHave);
		}

		protected override void Add(ref T group, T option)
		{
			group = EnumMaskFilterCore<T>.FromUInt64(
				EnumMaskFilterCore<T>.ToUInt64(group) | EnumMaskFilterCore<T>.ToUInt64(option));
			_core.SetMasks(mustHave, cantHave);
		}
	}
}
