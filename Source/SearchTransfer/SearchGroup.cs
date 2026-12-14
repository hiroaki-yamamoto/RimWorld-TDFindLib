using System;
using System.Collections.Generic;
using System.Xml;
using Verse;
using CloneArgs = TD_Find_Lib.QuerySearch.CloneArgs;

namespace TD_Find_Lib
{
	/// <summary>
	/// Represents an entity that owns and organizes <see cref="SearchGroup"/> children.
	/// </summary>
	public interface ISearchStorageParent
	{
		/// <summary>Notifies the parent that contents have changed.</summary>
		void NotifyChanged();

		/// <summary>Gets the list of child search groups.</summary>
		List<SearchGroup> Children { get; }

		/// <summary>Adds a search group to this parent.</summary>
		/// <param name="group">The search group to add.</param>
		/// <param name="refresh">Whether to trigger UI refresh.</param>
		void Add(SearchGroup group, bool refresh = true);

		/// <summary>Reorders a search group from one index to another.</summary>
		/// <param name="from">Origin index.</param>
		/// <param name="to">Destination index.</param>
		void ReorderGroup(int from, int to);
	}

	/// <summary>
	/// Represents a named collection of <see cref="QuerySearch"/> instances belonging to an <see cref="ISearchStorageParent"/>.
	/// </summary>
	public class SearchGroup : SearchGroupBase<QuerySearch>
	{
		/// <summary>The name of this search group.</summary>
		public string name;

		/// <summary>The parent storage owner of this group.</summary>
		public ISearchStorageParent parent;

		/// <summary>
		/// Initializes a new instance of the <see cref="SearchGroup"/> class.
		/// </summary>
		/// <param name="name">The group name.</param>
		/// <param name="parent">The owning parent storage.</param>
		public SearchGroup(string name, ISearchStorageParent parent)
		{
			this.name = name;
			this.parent = parent;
		}

		/// <summary>
		/// Creates a deep clone of this search group.
		/// </summary>
		/// <param name="cloneArgs">Arguments specifying how searches within the group are cloned.</param>
		/// <param name="newName">Optional replacement name for the clone.</param>
		/// <param name="newParent">Optional new parent for the clone.</param>
		/// <returns>A new <see cref="SearchGroup"/> instance.</returns>
		public SearchGroup Clone(CloneArgs cloneArgs, string newName = null, ISearchStorageParent newParent = null)
		{
			SearchGroup clone = new(newName ?? name, newParent);
			foreach (QuerySearch search in this)
			{
				clone.Add(search.Clone(cloneArgs));
			}
			return clone;
		}

		/// <inheritdoc />
		public override void Replace(QuerySearch newSearch, int i)
		{
			base.Replace(newSearch, i);
			parent?.NotifyChanged();
		}

		/// <inheritdoc />
		public override void Copy(QuerySearch newSearch, int i)
		{
			base.Copy(newSearch, i);
			parent?.NotifyChanged();
		}

		/// <inheritdoc />
		public override void DoAdd(QuerySearch newSearch)
		{
			base.DoAdd(newSearch);
			parent?.NotifyChanged();
		}

		/// <inheritdoc />
		public override void ExposeData()
		{
			Scribe_Values.Look(ref name, "name", Settings.defaultGroupName);
			base.ExposeData();
		}
	}

	/// <summary>
	/// Generic base class for a serializable list of search items.
	/// </summary>
	/// <typeparam name="T">The type of item in this group, implementing <see cref="IQuerySearch"/>.</typeparam>
	public abstract class SearchGroupBase<T> : List<T>, IExposable where T : IQuerySearch
	{
		/// <summary>
		/// Service responsible for confirming overwrite or copy when adding duplicate searches.
		/// Injected via Dependency Inversion Principle (DIP).
		/// </summary>
		public static IConfirmationDialogService ConfirmationService { get; set; } = new RimWorldConfirmationDialogService();

		/// <summary>
		/// Replaces an item at the specified index.
		/// </summary>
		/// <param name="newSearch">The replacement item.</param>
		/// <param name="i">The index to replace.</param>
		public virtual void Replace(T newSearch, int i)
		{
			this[i] = newSearch;
		}

		/// <summary>
		/// Inserts a copy of the item with a copy suffix at the specified index.
		/// </summary>
		/// <param name="newSearch">The item to copy.</param>
		/// <param name="i">The reference index.</param>
		public virtual void Copy(T newSearch, int i)
		{
			SearchGroupOperations.InsertCopy(this, newSearch, i, s => s.Search.name += "TD.CopyNameSuffix".Translate());
		}

		/// <summary>
		/// Appends an item to this group.
		/// </summary>
		/// <param name="newSearch">The item to add.</param>
		public virtual void DoAdd(T newSearch)
		{
			base.Add(newSearch);
		}

		/// <summary>
		/// Prompts confirmation to overwrite an existing search or save it as a copy.
		/// Uses the configured <see cref="ConfirmationService"/>.
		/// </summary>
		/// <param name="newSearch">The new search item.</param>
		/// <param name="i">The index of the existing matching item.</param>
		public void ConfirmPaste(T newSearch, int i)
		{
			ConfirmationService.ConfirmOverwriteOrCopy(
				newSearch.Search.name,
				() => Replace(newSearch, i),
				() => Copy(newSearch, i));
		}

		/// <summary>
		/// Adds an item, prompting confirmation if an item with the same name already exists.
		/// </summary>
		/// <param name="search">The item to add.</param>
		public void TryAdd(T search)
		{
			SearchGroupOperations.TryAdd(
				this,
				search,
				s => s.Search.name,
				ConfirmationService,
				Replace,
				Copy,
				DoAdd);
		}

		/// <inheritdoc />
		public virtual void ExposeData()
		{
			string label = "searches";

			if (Scribe.EnterNode(label))
			{
				try
				{
					if (Scribe.mode == LoadSaveMode.Saving)
					{
						foreach (T search in this)
						{
							T target = search;
							Scribe_Deep.Look(ref target, "li");
						}
					}
					else if (Scribe.mode == LoadSaveMode.LoadingVars)
					{
						XmlNode curXmlParent = Scribe.loader.curXmlParent;
						Clear();

						foreach (XmlNode node in curXmlParent.ChildNodes)
							base.Add(ScribeExtractor.SaveableFromNode<T>(node, Array.Empty<object>()));

						base.RemoveAll(i => i == null);
					}
				}
				finally
				{
					Scribe.ExitNode();
				}
			}
		}
	}
}
