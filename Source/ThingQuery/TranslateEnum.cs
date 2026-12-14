using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Thread-safe cached enum localization helpers.
	/// </summary>
	public static class TranslateEnumEx
	{
		private static readonly ConcurrentDictionary<object, string> s_enumStringCache = new();
		private static readonly string[] s_flagSeparator = { ", " };

		public static string TranslateEnum(this object e) =>
			e is Enum enumValue ? TranslateEnum(enumValue) : e?.ToString() ?? string.Empty;

		public static string TranslateEnum<TEnum>(this TEnum e) where TEnum : Enum
		{
			if (e == null)
				return string.Empty;

			return s_enumStringCache.GetOrAdd(e, DoTranslateEnum);
		}

		private static string DoTranslateEnum(object e)
		{
			string type = e.GetType().Name;
			string name = e.ToString();
			List<string> flagNames = new();
			foreach (string flagName in name.Split(s_flagSeparator, StringSplitOptions.None))
			{
				string key = $"TD.{type}.{flagName}";//notranslate

				TaggedString result;
				if (key.TryTranslate(out result))
				{
					flagNames.Add(result);
				}
				// fallback on translation in vanilla. Sometimes I plan for this, it gets translations so that's nice.
				else if (name.TryTranslate(out result))
				{
					Log.Message($"TD here! Enum {e} Translated to {result} because no key ({key}) was found but {name} was a normal translation");
					flagNames.Add(result);
				}
			}

			if (!flagNames.NullOrEmpty())
			{
				return string.Join(", ", flagNames);
			}
			Verse.Log.Warning($"TD here! Enum ({e}) Translated to \"{name}\" because no translation was found");

			return name;
		}
	}

	/// <summary>
	/// Thread-safe cached <see cref="Def"/> label fallback helpers.
	/// </summary>
	public static class LabelByDefName
	{
		private static readonly ConcurrentDictionary<Def, string> s_defLabelCache = new();

		//Don't use GetLabel if you're sure the def has labels. Then just LabelCap.
		public static string GetLabel(this Def def)
		{
			if (def == null)
				return "???Null def???";

			return s_defLabelCache.GetOrAdd(def, DoGetLabel);
		}

		private static string DoGetLabel(Def def)
		{
			if (!def.LabelCap.NullOrEmpty())
				return def.LabelCap;

			if ($"TD.DefLabel.{def.defName}".TryTranslate(out TaggedString labelOverride))
				return labelOverride;

			// Just stupid add spaces before capital letters.
			return def.defName.SplitCamelCase();
		}

		public static string SplitCamelCase(this string str) =>
			StringFormattingUtility.SplitCamelCase(str);
	}
}
