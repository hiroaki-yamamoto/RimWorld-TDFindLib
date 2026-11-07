using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Verse;

namespace TD_Find_Lib
{
	[HarmonyPatch(typeof(Window), nameof(Window.InnerWindowOnGUI))]
	public static class FixWindowDragInsteadOfReorderable
	{
		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			FieldInfo draggableInfo = AccessTools.Field(typeof(Window), nameof(Window.draggable));
			foreach (var inst in instructions)
			{
				if (inst.LoadsField(draggableInfo))
				{
					yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(FixWindowDragInsteadOfReorderable), nameof(DraggableAndNotReordering)));
				}
				else
					yield return inst;
			}
		}

		public static bool DraggableAndNotReordering(Window window)
		{
			return window.draggable && ReorderableWidget.draggingReorderable == -1;
		}
	}
}
