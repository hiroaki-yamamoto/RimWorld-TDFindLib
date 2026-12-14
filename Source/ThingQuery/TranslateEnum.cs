using System;
using System.Collections.Generic;
using Verse;

namespace TD_Find_Lib
{
	public static class TranslateEnumEx
	{
		private static readonly Dictionary<object, string> _enumStringCache = new();

		public static string TranslateEnum(this object e) =>
			TranslateEnum(e as Enum);

		public static string TranslateEnum<TEnum>(this TEnum e) where TEnum : Enum
		{
			if (_enumStringCache.TryGetValue(e, out string tr))
				return tr;

			string translated = DoTranslateEnum(e);
			_enumStringCache[e] = translated;
			return translated;
		}

		private static string DoTranslateEnum(object e)
		{
			string type = e.GetType().Name;
			string name = e.ToString();
			List<string> flagNames = new();
			foreach (string flagName in name.Split(new string[] { ", " }, StringSplitOptions.None))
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


	public static class LabelByDefName
	{
		private static readonly Dictionary<Def, string> _defLabelCache = new();

		//Don't use GetLabel if you're sure the def has labels. Then just LabelCap.
		public static string GetLabel(this Def def)
		{
			try
			{
				if (_defLabelCache.TryGetValue(def, out string tr))
					return tr;
			}
			catch (ArgumentNullException)
			{
				return "???Null def???";
			}

			string translated = DoGetLabel(def);
			_defLabelCache[def] = translated;
			return translated;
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
