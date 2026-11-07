using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace TD_Find_Lib
{
	[HarmonyPatch(typeof(WindowStack), nameof(WindowStack.Notify_PressedCancel))]
	public static class Notify_PressedCancelUseEvent
	{
		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			MethodInfo OnCancelKeyPressedInfo = AccessTools.Method(typeof(Window), nameof(Window.OnCancelKeyPressed));

			foreach (var inst in instructions)
			{
				yield return inst;

				if (inst.Calls(OnCancelKeyPressedInfo))
				{
					yield return new CodeInstruction(OpCodes.Call, AccessTools.PropertyGetter(typeof(Event), nameof(Event.current)));
					yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Event), nameof(Event.Use)));
				}
			}
		}
	}

	[HarmonyPatch(typeof(WindowStack), nameof(WindowStack.Notify_PressedAccept))]
	public static class Notify_PressedAcceptUseEvent
	{
		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			MethodInfo OnAcceptKeyPressedInfo = AccessTools.Method(typeof(Window), nameof(Window.OnAcceptKeyPressed));

			foreach (var inst in instructions)
			{
				yield return inst;

				if (inst.Calls(OnAcceptKeyPressedInfo))
				{
					yield return new CodeInstruction(OpCodes.Call, AccessTools.PropertyGetter(typeof(Event), nameof(Event.current)));
					yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Event), nameof(Event.Use)));
				}
			}
		}
	}
}
