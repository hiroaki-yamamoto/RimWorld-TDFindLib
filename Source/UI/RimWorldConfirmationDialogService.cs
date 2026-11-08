using System;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Default RimWorld implementation of <see cref="IConfirmationDialogService"/> using <see cref="Dialog_MessageBox"/>.
	/// </summary>
	public class RimWorldConfirmationDialogService : IConfirmationDialogService
	{
		/// <summary>
		/// Displays a <see cref="Dialog_MessageBox"/> on the <see cref="Find.WindowStack"/>.
		/// </summary>
		/// <param name="searchName">The name of the conflicting search.</param>
		/// <param name="onOverwrite">Callback invoked when the user confirms overwriting.</param>
		/// <param name="onSaveCopy">Callback invoked when the user chooses to save as a copy.</param>
		public void ConfirmOverwriteOrCopy(string searchName, Action onOverwrite, Action onSaveCopy)
		{
			Find.WindowStack.Add(new Dialog_MessageBox(
				"TD.SaveChangesTo0".Translate(searchName),
				"Confirm".Translate(), onOverwrite,
				"No".Translate(), null,
				"TD.OverwriteSearch".Translate(),
				true, onOverwrite,
				delegate { }
			)
			{
				buttonCText = "TD.SaveAsCopy".Translate(),
				buttonCAction = onSaveCopy,
			});
		}
	}
}
