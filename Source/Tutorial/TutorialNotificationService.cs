using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Service responsible for managing user onboarding and tutorial notifications.
	/// </summary>
	/// <remarks>
	/// Adheres to the Single Responsibility Principle (SRP) by decoupling UI popup alerts
	/// from core data model constructors and query factories.
	/// </remarks>
	public static class TutorialNotificationService
	{
		/// <summary>
		/// Displays the forced tutorial message regarding search listing scopes if not previously dismissed.
		/// </summary>
		public static void CheckAndShowListingTutorial()
		{
			if (Mod.settings == null) return;
			if (!Mod.settings.warnedListing && Current.ProgramState == ProgramState.Playing && Find.WindowStack != null)
			{
				Mod.settings.warnedListing = true;
				Mod.settings.Write();

				Find.WindowStack.Add(new Dialog_MessageBox(
					@"Hello This is TD ; Too many of you guys are not using the ""Listing:"" Setting in their searches, so I'm popping this message up as a sort of forced tutorial:

Firstly, it's now named ""Searching Through: Everything"" to make that a little clearer.

For MOST searches you'll want to set that to something else, like ""Searching Through : Everyone"" because you don't want to search through every tree on the map when you're only looking for a cat, right?

"));
			}
		}

		/// <summary>
		/// Displays the warning dialog when creating a custom query if not previously dismissed.
		/// </summary>
		public static void CheckAndShowCustomQueryWarning()
		{
			if (Mod.settings == null) return;
			if (Find.WindowStack != null && !Mod.settings.warnedCustom)
			{
				Mod.settings.warnedCustom = true;
				Mod.settings.Write();

				Find.WindowStack.Add(new Dialog_MessageBox("TD.WarnCustom".Translate()));
			}
		}
	}
}
