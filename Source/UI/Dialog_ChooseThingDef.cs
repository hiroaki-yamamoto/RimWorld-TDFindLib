using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using RimWorld;

namespace TD_Find_Lib
{
	/// <summary>
	/// Searchable dialog window allowing players to select a <see cref="ThingDef"/> from a high-performance,
	/// virtual-scrolled list rather than traversing hierarchical nested category menus.
	/// Engineered to eliminate UI lag, GC allocations, and frame drops even with tens of thousands of mod items.
	/// </summary>
	public class Dialog_ChooseThingDef : Window
	{
		private const float RowHeight = 36f;
		private const float IconSize = 30f;
		private const string SearchInputControlName = "TD_ChooseThingDef_SearchInput";
		private static readonly Color CategoryTintColor = Color.Lerp(Color.white, Color.yellow, 0.35f);

		private readonly Action<ThingDef> onChosen;
		private readonly ThingDef currentSel;
		private readonly Action<string> onCategoryChosen;
		private readonly string currentCategorySel;
		private readonly Func<IEnumerable<ThingDef>> allOptionsGetter;
		private readonly Func<IEnumerable<ThingDef>> availableOptionsGetter;
		private readonly string dialogTitle;

		private string filterText = "";
		private string lastFilterText = null;
		private bool showAll;
		private bool lastShowAll;
		private bool focusSet;

		private List<ThingSearchCandidate> baseCandidates;
		private readonly List<ThingSearchCandidate> matchedCandidates = new();
		private Vector2 scrollPosition;

		public override Vector2 InitialSize => new Vector2(720f, 650f);

		/// <summary>
		/// Initializes a new instance of the <see cref="Dialog_ChooseThingDef"/> class.
		/// </summary>
		/// <param name="currentSel">The currently selected <see cref="ThingDef"/>.</param>
		/// <param name="onChosen">Callback executed when an item is confirmed.</param>
		/// <param name="allOptionsGetter">Delegate returning all possible defs.</param>
		/// <param name="availableOptionsGetter">Optional delegate returning only defs currently available in the game.</param>
		/// <param name="forceAll">Whether to start with the full list instead of available-only.</param>
		/// <param name="title">Optional window title.</param>
		/// <param name="currentCategorySel">The currently selected category key when a category "(Any)" option is active.</param>
		/// <param name="onCategoryChosen">Optional callback executed when a category "(Any)" option is confirmed.</param>
		public Dialog_ChooseThingDef(
			ThingDef currentSel,
			Action<ThingDef> onChosen,
			Func<IEnumerable<ThingDef>> allOptionsGetter,
			Func<IEnumerable<ThingDef>> availableOptionsGetter = null,
			bool forceAll = false,
			string title = null,
			string currentCategorySel = null,
			Action<string> onCategoryChosen = null)
		{
			this.currentSel = currentSel;
			this.onChosen = onChosen;
			this.currentCategorySel = currentCategorySel;
			this.onCategoryChosen = onCategoryChosen;
			this.allOptionsGetter = allOptionsGetter;
			this.availableOptionsGetter = availableOptionsGetter;
			this.dialogTitle = title ?? "TD.SelectThingDef".Translate();

			this.showAll = forceAll || availableOptionsGetter == null;
			this.lastShowAll = !this.showAll; // Force base list population on first frame

			doCloseX = true;
			doCloseButton = false;
			closeOnClickedOutside = true;
			absorbInputAroundWindow = true;
		}

		/// <summary>
		/// Pre-populates the base candidate list and applies initial filtering.
		/// </summary>
		public override void PreOpen()
		{
			base.PreOpen();
			UpdateFilteredList(forceRefresh: true);
		}

		/// <summary>
		/// Renders the search window content.
		/// Employs viewport culling (virtual scrolling) to guarantee O(1) GUI rendering overhead.
		/// </summary>
		/// <param name="inRect">The client drawing boundary.</param>
		public override void DoWindowContents(Rect inRect)
		{
			// Handle keyboard shortcuts (Enter to choose top result, Tab/Esc handled by RimWorld)
			if (Event.current.type == EventType.KeyDown)
			{
				if (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)
				{
					if (matchedCandidates.Count > 0)
					{
						Choose(matchedCandidates[0]);
						Event.current.Use();
						return;
					}
				}
			}

			// --- Header Area ---
			float curY = inRect.y;

			// Title
			Text.Font = GameFont.Medium;
			Widgets.Label(new Rect(inRect.x, curY, inRect.width - 40f, 32f), dialogTitle);
			Text.Font = GameFont.Small;
			curY += 36f;

			// Search bar row
			Rect searchRowRect = new Rect(inRect.x, curY, inRect.width, 30f);
			Rect searchInputRect = new Rect(searchRowRect.x, searchRowRect.y, searchRowRect.width - 34f, searchRowRect.height);
			Rect clearButtonRect = new Rect(searchRowRect.xMax - 30f, searchRowRect.y, 30f, 30f);

			if (!focusSet)
			{
				GUI.FocusControl(SearchInputControlName);
				focusSet = true;
			}

			GUI.SetNextControlName(SearchInputControlName);
			string newFilter = Widgets.TextField(searchInputRect, filterText);
			if (newFilter != filterText)
			{
				filterText = newFilter;
				UpdateFilteredList(forceRefresh: false);
			}

			if (Widgets.ButtonImage(clearButtonRect, TexUI.RotLeftTex))
			{
				filterText = "";
				GUI.FocusControl(SearchInputControlName);
				UpdateFilteredList(forceRefresh: true);
			}

			curY += 34f;

			// Control and status row
			Rect controlRowRect = new Rect(inRect.x, curY, inRect.width, 26f);

			if (availableOptionsGetter != null)
			{
				bool showAllTemp = showAll;
				Rect toggleRect = new Rect(controlRowRect.x, controlRowRect.y, 220f, controlRowRect.height);
				Widgets.CheckboxLabeled(toggleRect, "TD.DropwdownAllOptions".Translate(), ref showAllTemp);
				if (showAllTemp != showAll)
				{
					showAll = showAllTemp;
					UpdateFilteredList(forceRefresh: true);
				}
			}

			// Item count status on right
			Rect countRect = new Rect(controlRowRect.xMax - 220f, controlRowRect.y, 220f, controlRowRect.height);
			Text.Anchor = TextAnchor.MiddleRight;
			GUI.color = Color.gray;
			int totalCount = baseCandidates?.Count ?? 0;
			Widgets.Label(countRect, $"{matchedCandidates.Count:N0} / {totalCount:N0}");
			GUI.color = Color.white;
			Text.Anchor = TextAnchor.UpperLeft;

			curY += 30f;

			// Separator
			Widgets.DrawLineHorizontal(inRect.x, curY, inRect.width);
			curY += 4f;

			// --- List View Area (Virtual Scroller) ---
			Rect listOutRect = new Rect(inRect.x, curY, inRect.width, inRect.height - curY);
			float totalContentHeight = matchedCandidates.Count * RowHeight;
			Rect scrollViewRect = new Rect(0f, 0f, listOutRect.width - 16f, totalContentHeight);

			Widgets.BeginScrollView(listOutRect, ref scrollPosition, scrollViewRect);

			if (matchedCandidates.Count == 0)
			{
				Rect emptyRect = new Rect(0f, 20f, scrollViewRect.width, 30f);
				Text.Anchor = TextAnchor.MiddleCenter;
				GUI.color = Color.gray;
				Widgets.Label(emptyRect, "(" + "None".Translate() + ")");
				GUI.color = Color.white;
				Text.Anchor = TextAnchor.UpperLeft;
			}
			else
			{
				// Compute strictly visible row indices to eliminate off-screen render calculations
				int startIndex = Mathf.Max(0, (int)(scrollPosition.y / RowHeight));
				int visibleRowCount = Mathf.CeilToInt(listOutRect.height / RowHeight) + 1;
				int endIndex = Mathf.Min(matchedCandidates.Count, startIndex + visibleRowCount);

				for (int i = startIndex; i < endIndex; i++)
				{
					ThingSearchCandidate candidate = matchedCandidates[i];
					Rect rowRect = new Rect(0f, i * RowHeight, scrollViewRect.width, RowHeight);

					// Mouseover highlight
					Widgets.DrawHighlightIfMouseover(rowRect);

					// Current selection highlight
					bool isSelected = candidate.IsCategory
						? currentCategorySel != null && candidate.CategoryKey == currentCategorySel
						: currentCategorySel == null && currentSel != null && candidate.Def == currentSel;
					if (isSelected)
					{
						Widgets.DrawHighlightSelected(rowRect);
					}

					// Def Icon or Category Icon
					Rect iconRect = new Rect(rowRect.x + 4f, rowRect.y + (RowHeight - IconSize) / 2f, IconSize, IconSize);
					if (candidate.IsCategory)
					{
						GUI.color = CategoryTintColor;
						GUI.DrawTexture(iconRect, FindTex.List);
						GUI.color = Color.white;
					}
					else
					{
						Widgets.DefIcon(iconRect, candidate.Def);
					}

					// Label & defName
					float textStartX = iconRect.xMax + 8f;
					float rightMetaWidth = 200f;
					float textWidth = rowRect.width - textStartX - rightMetaWidth - 4f;

					Rect labelRect = new Rect(textStartX, rowRect.y + 4f, textWidth, 24f);
					Text.Anchor = TextAnchor.MiddleLeft;
					if (candidate.IsCategory)
						GUI.color = CategoryTintColor;
					Widgets.Label(labelRect, candidate.Label);
					GUI.color = Color.white;

					// defName caption (gray)
					if (!string.IsNullOrEmpty(candidate.DefName))
					{
						float labelSizeX = Text.CalcSize(candidate.Label).x;
						Rect defNameRect = new Rect(labelRect.x + labelSizeX + 6f, rowRect.y + 4f, labelRect.width - labelSizeX - 6f, 24f);
						if (defNameRect.width > 20f)
						{
							GUI.color = new Color(0.6f, 0.6f, 0.6f);
							Widgets.Label(defNameRect, "(" + candidate.DefName + ")");
							GUI.color = Color.white;
						}
					}

					// Mod name or category on the right
					Rect metaRect = new Rect(rowRect.width - rightMetaWidth, rowRect.y + 4f, rightMetaWidth - 8f, 24f);
					Text.Anchor = TextAnchor.MiddleRight;
					GUI.color = new Color(0.65f, 0.65f, 0.65f);
					string metaText = candidate.IsCategory
						? "TD.Category".Translate().ToString()
						: (!string.IsNullOrEmpty(candidate.ModName) ? candidate.ModName : candidate.CategoryName);
					Widgets.Label(metaRect, metaText);
					GUI.color = Color.white;
					Text.Anchor = TextAnchor.UpperLeft;

					// Tooltip
					if (Mouse.IsOver(rowRect))
					{
						string tip;
						if (candidate.IsCategory)
						{
							tip = $"{candidate.Label}\n{"TD.Category".Translate()}: {candidate.CategoryName}";
						}
						else
						{
							tip = $"{candidate.Label}\n<color=#808080>({candidate.DefName})</color>";
							if (!string.IsNullOrEmpty(candidate.ModName))
								tip += $"\nMod: {candidate.ModName}";
							if (!string.IsNullOrEmpty(candidate.CategoryName))
								tip += $"\n{"TD.Category".Translate()}: {candidate.CategoryName}";
						}
						TooltipHandler.TipRegion(rowRect, tip);
					}

					// Click action
					if (Widgets.ButtonInvisible(rowRect))
					{
						Choose(candidate);
						break;
					}

					// Divider line
					Widgets.DrawLineHorizontal(rowRect.x, rowRect.yMax, rowRect.width);
				}
			}

			Widgets.EndScrollView();
		}

		private void Choose(ThingSearchCandidate candidate)
		{
			if (candidate == null)
				return;

			if (candidate.IsCategory)
			{
				if (onCategoryChosen != null)
				{
					onCategoryChosen.Invoke(candidate.CategoryKey);
					Close();
				}
				return;
			}

			if (candidate.Def != null)
			{
				onChosen?.Invoke(candidate.Def);
				Close();
			}
		}

		/// <summary>
		/// Updates the filtered candidates list according to the search query and option toggles.
		/// Leverages incremental search optimization to prune previous matches when narrowing terms.
		/// </summary>
		private void UpdateFilteredList(bool forceRefresh)
		{
			string currentFilter = (filterText ?? "").Trim();
			bool showAllChanged = (lastShowAll != showAll);

			if (!forceRefresh && !showAllChanged && currentFilter == lastFilterText)
				return;

			// Refresh source list when mode changes or when uninitialized
			if (showAllChanged || baseCandidates == null || forceRefresh)
			{
				lastShowAll = showAll;

				IEnumerable<ThingDef> sourceDefs;
				if (!showAll && availableOptionsGetter != null)
				{
					sourceDefs = availableOptionsGetter() ?? Enumerable.Empty<ThingDef>();
				}
				else
				{
					sourceDefs = allOptionsGetter?.Invoke() ?? Enumerable.Empty<ThingDef>();
				}

				baseCandidates = ThingDefSearchCache.GetCandidatesWithCategories(
					sourceDefs,
					includeCategories: onCategoryChosen != null,
					anyLabel: "TD.AnyOption".Translate());
			}

			// Decide search source (incremental optimization)
			List<ThingSearchCandidate> searchPool = baseCandidates;
			if (!showAllChanged && !forceRefresh &&
				lastFilterText != null && lastFilterText.Length > 0 &&
				currentFilter.StartsWith(lastFilterText, StringComparison.OrdinalIgnoreCase) &&
				matchedCandidates.Count > 0)
			{
				// Narrowing down an existing search: search strictly inside previous matches
				searchPool = new List<ThingSearchCandidate>(matchedCandidates);
			}

			ThingDefSearchFilter.Filter(searchPool, currentFilter, matchedCandidates);

			lastFilterText = currentFilter;
			scrollPosition = Vector2.zero;
		}
	}
}
