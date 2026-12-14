using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Thread-safe reflection bridge to the optional Float Sub-Menu compatibility mod.
	/// Caches resolved types and constructor metadata once to avoid repeated reflection lookups on UI frames.
	/// </summary>
	public static class FloatSubMenu
	{
		private static readonly Lazy<Type> s_floatSubMenuType = new(() => AccessTools.TypeByName("FloatSubMenus.FloatSubMenu"));
		private static readonly Lazy<ConstructorInfo> s_floatSubMenuCtor = new(ResolveFloatSubMenuConstructor);
		private static readonly Lazy<Type> s_floatSubMenuAndRefreshType = new(() => AccessTools.TypeByName("TDFloatSubMenu.FloatSubMenuAndRefresh"));
		private static readonly Lazy<Type> s_floatMenuSearchType = new(() => AccessTools.TypeByName("FloatSubMenus.FloatMenuSearch"));
		private static readonly Lazy<ConstructorInfo> s_floatMenuSearchCtor = new(() => s_floatMenuSearchType.Value?.GetConstructor(new[] { typeof(bool) }));
		private static readonly ConcurrentDictionary<string, ConstructorInfo> s_refreshCtorCache = new(StringComparer.Ordinal);

		private static ConstructorInfo ResolveFloatSubMenuConstructor()
		{
			Type type = s_floatSubMenuType.Value;
			if (type == null)
				return null;

			ConstructorInfo[] constructors = type.GetConstructors();
			for (int i = 0; i < constructors.Length; i++)
			{
				ParameterInfo[] p = constructors[i].GetParameters();
				if (p.Length >= 3 && p[2].ParameterType == typeof(MenuOptionPriority))
					return constructors[i];
			}

			return null;
		}

		public static FloatMenuOption NewMenu(string label, List<FloatMenuOption> options)
		{
			if (options == null || options.Count == 0)
			{
				return new FloatMenuOption(label + " (empty)", null);
			}

			ConstructorInfo constructor = s_floatSubMenuCtor.Value;
			if (constructor == null)
			{
				const string errorText = "Unable to find valid constructor for Float Sub-Menu mod, even though it's installed.";
				Verse.Log.ErrorOnce(errorText, errorText.GetHashCode());
				return new FloatMenuOption("Failed to init Float Sub-Menu", () => { });
			}

			return InvokeWithDefaults<FloatMenuOption>(constructor, new object[] { label, options });
		}

		public static FloatMenuOption NewRefreshMenu(string label, List<FloatMenuOption> options, ThingQuery query,
			Color? color = null)
		{
			if (options == null || options.Count == 0)
			{
				return new FloatMenuOption(label + " (empty)", null);
			}

			return CreateRefreshMenu("color", new[] { typeof(string), typeof(List<FloatMenuOption>), typeof(ThingQuery), typeof(Color?) },
				label, options, query, color);
		}

		public static FloatMenuOption NewRefreshMenu(string label, List<FloatMenuOption> options, ThingQuery query,
			Texture2D itemIcon, Color? color = null)
		{
			if (options == null || options.Count == 0)
			{
				return new FloatMenuOption(label + " (empty)", null);
			}

			return CreateRefreshMenu("tex", new[] { typeof(string), typeof(List<FloatMenuOption>), typeof(ThingQuery), typeof(Texture2D), typeof(Color?) },
				label, options, query, itemIcon, color);
		}

		public static FloatMenuOption NewRefreshMenu(string label, List<FloatMenuOption> options, ThingQuery query,
			ThingDef defForItemIcon, Color? color = null)
		{
			if (options == null || options.Count == 0)
			{
				return new FloatMenuOption(label + " (empty)", null);
			}

			return CreateRefreshMenu("def", new[] { typeof(string), typeof(List<FloatMenuOption>), typeof(ThingQuery), typeof(ThingDef), typeof(Color?) },
				label, options, query, defForItemIcon, color);
		}

		public static void AddSearchIfInstalled(this List<FloatMenuOption> options)
		{
			if (!Settings.FloatSubMenuInstalled)
				return;

			ConstructorInfo ctor = s_floatMenuSearchCtor.Value;
			if (ctor != null)
			{
				options.Add((FloatMenuOption)ctor.Invoke(new object[] { true }));
			}
			else if (s_floatMenuSearchType.Value != null)
			{
				options.Add((FloatMenuOption)Activator.CreateInstance(s_floatMenuSearchType.Value, args: true));
			}
		}

		private static FloatMenuOption CreateRefreshMenu(string cacheKey, Type[] argTypes, params object[] suppliedArgs)
		{
			Type type = s_floatSubMenuAndRefreshType.Value;
			if (type == null)
				throw new MissingMethodException("TDFloatSubMenu.FloatSubMenuAndRefresh", "Constructor");

			ConstructorInfo ctor = s_refreshCtorCache.GetOrAdd(cacheKey, _ => ResolveMatchingConstructor(type, argTypes));
			if (ctor == null)
				throw new MissingMethodException(type.Name, "Constructor");

			return InvokeWithDefaults<FloatMenuOption>(ctor, suppliedArgs);
		}

		private static ConstructorInfo ResolveMatchingConstructor(Type type, Type[] argTypes)
		{
			ConstructorInfo[] constructors = type.GetConstructors();
			for (int c = 0; c < constructors.Length; c++)
			{
				ParameterInfo[] paramInfos = constructors[c].GetParameters();
				if (paramInfos.Length < argTypes.Length)
					continue;

				bool match = true;
				for (int i = 0; i < paramInfos.Length; i++)
				{
					ParameterInfo p = paramInfos[i];
					if (i < argTypes.Length)
					{
						if (p.ParameterType != argTypes[i] && !p.ParameterType.IsAssignableFrom(argTypes[i]))
						{
							match = false;
							break;
						}
					}
					else if (!p.HasDefaultValue)
					{
						match = false;
						break;
					}
				}

				if (match)
					return constructors[c];
			}

			return null;
		}

		private static T InvokeWithDefaults<T>(ConstructorInfo constructor, object[] suppliedArgs)
		{
			ParameterInfo[] parameters = constructor.GetParameters();
			object[] args = new object[parameters.Length];

			for (int i = 0; i < parameters.Length; i++)
			{
				if (i < suppliedArgs.Length)
					args[i] = suppliedArgs[i];
				else if (parameters[i].HasDefaultValue)
					args[i] = parameters[i].DefaultValue;
				else
					throw new ArgumentException($"Missing parameter {parameters[i].Name}");
			}

			return (T)constructor.Invoke(args);
		}
	}
}
