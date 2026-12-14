using System;
using System.Collections.Generic;

namespace TD_Find_Lib
{
	/// <summary>
	/// Pure collection operations for managing named searches inside a search group,
	/// including duplicate-name conflict resolution via <see cref="IConfirmationDialogService"/>.
	/// </summary>
	public static class SearchGroupOperations
	{
		/// <summary>
		/// Adds <paramref name="item"/> to <paramref name="items"/>, prompting via <paramref name="confirmationService"/>
		/// if an existing entry shares the same name.
		/// </summary>
		public static void TryAdd<TItem>(
			IList<TItem> items,
			TItem item,
			Func<TItem, string> getName,
			IConfirmationDialogService confirmationService,
			Action<TItem, int> replaceAction,
			Action<TItem, int> copyAction,
			Action<TItem> addAction)
		{
			if (items == null) throw new ArgumentNullException(nameof(items));
			if (getName == null) throw new ArgumentNullException(nameof(getName));
			if (confirmationService == null) throw new ArgumentNullException(nameof(confirmationService));

			string targetName = getName(item);
			int existingIndex = -1;
			for (int i = 0; i < items.Count; i++)
			{
				if (string.Equals(getName(items[i]), targetName, StringComparison.Ordinal))
				{
					existingIndex = i;
					break;
				}
			}

			if (existingIndex != -1)
			{
				confirmationService.ConfirmOverwriteOrCopy(
					targetName,
					() => replaceAction(item, existingIndex),
					() => copyAction(item, existingIndex));
			}
			else
			{
				addAction(item);
			}
		}

		/// <summary>
		/// Inserts a copied <paramref name="item"/> directly after <paramref name="index"/> after applying <paramref name="applyCopySuffix"/>.
		/// </summary>
		public static void InsertCopy<TItem>(
			IList<TItem> items,
			TItem item,
			int index,
			Action<TItem> applyCopySuffix)
		{
			if (items == null) throw new ArgumentNullException(nameof(items));
			applyCopySuffix?.Invoke(item);
			items.Insert(index + 1, item);
		}
	}
}
