using System;

namespace TD_Find_Lib
{
	/// <summary>
	/// Service abstraction for prompting user confirmation when saving or pasting searches with conflicting names.
	/// </summary>
	/// <remarks>
	/// Adheres to the Dependency Inversion Principle (DIP) and Single Responsibility Principle (SRP)
	/// by decoupling domain collection classes from the RimWorld windowing system.
	/// </remarks>
	public interface IConfirmationDialogService
	{
		/// <summary>
		/// Displays a confirmation prompt allowing the user to overwrite an existing search or save as a copy.
		/// </summary>
		/// <param name="searchName">The name of the conflicting search.</param>
		/// <param name="onOverwrite">Callback invoked when the user confirms overwriting.</param>
		/// <param name="onSaveCopy">Callback invoked when the user chooses to save as a copy.</param>
		void ConfirmOverwriteOrCopy(string searchName, Action onOverwrite, Action onSaveCopy);
	}
}
