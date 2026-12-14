using System;
using System.Collections.Generic;

namespace TD_Find_Lib
{
	/// <summary>
	/// Lightweight item metadata used by <see cref="FoodIngredientAnalyzer"/> without RimWorld runtime dependencies.
	/// </summary>
	/// <typeparam name="TKey">The item definition key type.</typeparam>
	public sealed class FoodItemMetadata<TKey>
	{
		/// <summary>Gets or sets the underlying item identifier.</summary>
		public TKey Key { get; init; }

		/// <summary>Gets or sets whether this item passes validity checks.</summary>
		public bool IsValid { get; init; }

		/// <summary>Gets or sets whether this item represents a corpse.</summary>
		public bool IsCorpse { get; init; }

		/// <summary>Gets or sets whether this item tracks ingredients via <c>CompIngredients</c>.</summary>
		public bool HasCompIngredients { get; init; }

		/// <summary>Gets or sets whether this item has meal food type flags.</summary>
		public bool IsMealFoodType { get; init; }

		/// <summary>Gets or sets whether this item belongs to the Meals category.</summary>
		public bool IsInMealCategory { get; init; }

		/// <summary>Gets or sets whether this item is BabyFood.</summary>
		public bool IsBabyFood { get; init; }

		/// <summary>Gets or sets whether this item belongs to the Raw Food category.</summary>
		public bool IsInRawFoodCategory { get; init; }

		/// <summary>Gets or sets whether this item has the Plant food type flag.</summary>
		public bool IsPlantFoodType { get; init; }
	}

	/// <summary>
	/// Lightweight recipe metadata used by <see cref="FoodIngredientAnalyzer"/>.
	/// </summary>
	/// <typeparam name="TKey">The item definition key type.</typeparam>
	public sealed class FoodRecipeMetadata<TKey>
	{
		/// <summary>Gets or sets the recipe product keys.</summary>
		public IReadOnlyList<TKey> Products { get; init; }

		/// <summary>Gets or sets per-slot allowed ingredient key lists.</summary>
		public IReadOnlyList<IReadOnlyList<TKey>> IngredientSlots { get; init; }

		/// <summary>Gets or sets the recipe's fixed allowed ingredient key set, or <c>null</c> if unrestricted.</summary>
		public IReadOnlyCollection<TKey> FixedAllowed { get; init; }
	}

	/// <summary>
	/// Pure domain analyzer for identifying meal/baby-food definitions, collecting valid food ingredients,
	/// and matching item ingredient lists and categories.
	/// </summary>
	public static class FoodIngredientAnalyzer
	{
		/// <summary>
		/// Determines whether <paramref name="item"/> represents a meal or baby food that tracks ingredients.
		/// </summary>
		public static bool IsMealOrBabyFood<TKey>(FoodItemMetadata<TKey> item)
		{
			if (item == null || !item.HasCompIngredients)
				return false;

			return item.IsMealFoodType || item.IsInMealCategory || item.IsBabyFood;
		}

		/// <summary>
		/// Determines whether <paramref name="item"/> is a valid, non-corpse food ingredient candidate.
		/// </summary>
		public static bool IsValidIngredientCandidate<TKey>(FoodItemMetadata<TKey> item) =>
			item != null && !item.IsCorpse && item.IsValid;

		/// <summary>
		/// Collects all valid ingredient keys from meal/baby-food recipes and optional raw-food items.
		/// </summary>
		public static HashSet<TKey> CollectFoodIngredientKeys<TKey>(
			IEnumerable<FoodRecipeMetadata<TKey>> recipes,
			IReadOnlyDictionary<TKey, FoodItemMetadata<TKey>> itemLookup,
			IEnumerable<FoodItemMetadata<TKey>> allItems = null)
		{
			HashSet<TKey> result = new();
			if (itemLookup == null)
				return result;

			if (recipes != null)
			{
				foreach (FoodRecipeMetadata<TKey> recipe in recipes)
				{
					if (recipe == null || !IsMealOrBabyFoodRecipe(recipe, itemLookup))
						continue;

					HashSet<TKey> fixedSet = recipe.FixedAllowed != null
						? (recipe.FixedAllowed as HashSet<TKey> ?? new HashSet<TKey>(recipe.FixedAllowed))
						: null;

					if (recipe.IngredientSlots != null && recipe.IngredientSlots.Count > 0)
					{
						for (int i = 0; i < recipe.IngredientSlots.Count; i++)
						{
							IReadOnlyList<TKey> slot = recipe.IngredientSlots[i];
							if (slot == null)
								continue;

							for (int j = 0; j < slot.Count; j++)
							{
								TKey key = slot[j];
								if (key != null &&
									itemLookup.TryGetValue(key, out FoodItemMetadata<TKey> meta) &&
									IsValidIngredientCandidate(meta) &&
									(fixedSet == null || fixedSet.Contains(key)))
								{
									result.Add(key);
								}
							}
						}
					}
					else if (fixedSet != null)
					{
						foreach (TKey key in fixedSet)
						{
							if (key != null &&
								itemLookup.TryGetValue(key, out FoodItemMetadata<TKey> meta) &&
								IsValidIngredientCandidate(meta))
							{
								result.Add(key);
							}
						}
					}
				}
			}

			if (allItems != null)
			{
				foreach (FoodItemMetadata<TKey> item in allItems)
				{
					if (IsValidIngredientCandidate(item) &&
						item.IsInRawFoodCategory &&
						!item.IsPlantFoodType)
					{
						result.Add(item.Key);
					}
				}
			}

			return result;
		}

		/// <summary>
		/// Determines whether <paramref name="ingredients"/> contains <paramref name="targetKey"/>.
		/// </summary>
		public static bool MatchesIngredient<TKey>(IReadOnlyList<TKey> ingredients, TKey targetKey)
		{
			if (ingredients == null || targetKey == null)
				return false;

			var comparer = EqualityComparer<TKey>.Default;
			for (int i = 0; i < ingredients.Count; i++)
			{
				if (comparer.Equals(ingredients[i], targetKey))
					return true;
			}
			return false;
		}

		/// <summary>
		/// Determines whether any item in <paramref name="ingredients"/> maps to <paramref name="categoryKey"/>.
		/// </summary>
		public static bool MatchesCategory<TKey>(
			IReadOnlyList<TKey> ingredients,
			Func<TKey, string> categoryResolver,
			string categoryKey)
		{
			if (ingredients == null || categoryResolver == null || string.IsNullOrEmpty(categoryKey))
				return false;

			for (int i = 0; i < ingredients.Count; i++)
			{
				TKey ingredient = ingredients[i];
				if (ingredient != null && string.Equals(categoryResolver(ingredient), categoryKey, StringComparison.Ordinal))
					return true;
			}
			return false;
		}

		private static bool IsMealOrBabyFoodRecipe<TKey>(
			FoodRecipeMetadata<TKey> recipe,
			IReadOnlyDictionary<TKey, FoodItemMetadata<TKey>> itemLookup)
		{
			if (recipe.Products == null)
				return false;

			for (int i = 0; i < recipe.Products.Count; i++)
			{
				TKey productKey = recipe.Products[i];
				if (productKey != null &&
					itemLookup.TryGetValue(productKey, out FoodItemMetadata<TKey> meta) &&
					IsMealOrBabyFood(meta))
				{
					return true;
				}
			}

			return false;
		}
	}
}
