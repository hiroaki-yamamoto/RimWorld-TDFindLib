using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;

namespace TD_Find_Lib.Core.Tests
{
	[TestClass]
	public class FoodIngredientAnalyzerTests
	{
		private static FoodItemMetadata<string> MakeItem(
			string key,
			bool hasCompIngredients = false,
			bool isMealFoodType = false,
			bool isInMealCategory = false,
			bool isBabyFood = false,
			bool isInRawFoodCategory = false,
			bool isPlantFoodType = false,
			bool isValid = true,
			bool isCorpse = false) =>
			new()
			{
				Key = key,
				IsValid = isValid,
				IsCorpse = isCorpse,
				HasCompIngredients = hasCompIngredients,
				IsMealFoodType = isMealFoodType,
				IsInMealCategory = isInMealCategory,
				IsBabyFood = isBabyFood,
				IsInRawFoodCategory = isInRawFoodCategory,
				IsPlantFoodType = isPlantFoodType
			};

		[TestMethod]
		public void IsMealOrBabyFood_IdentifiesMealsAndBabyFoodOnly()
		{
			Assert.IsTrue(FoodIngredientAnalyzer.IsMealOrBabyFood(MakeItem("MealSimple", hasCompIngredients: true, isMealFoodType: true)));
			Assert.IsTrue(FoodIngredientAnalyzer.IsMealOrBabyFood(MakeItem("BabyFood", hasCompIngredients: true, isBabyFood: true)));
			Assert.IsTrue(FoodIngredientAnalyzer.IsMealOrBabyFood(MakeItem("CategorizedMeal", hasCompIngredients: true, isInMealCategory: true)));
			Assert.IsFalse(FoodIngredientAnalyzer.IsMealOrBabyFood(MakeItem("Kibble", hasCompIngredients: true)));
			Assert.IsFalse(FoodIngredientAnalyzer.IsMealOrBabyFood(MakeItem("MealNoComp", hasCompIngredients: false, isMealFoodType: true)));
			Assert.IsFalse(FoodIngredientAnalyzer.IsMealOrBabyFood<string>(null));
		}

		[TestMethod]
		public void CollectFoodIngredientKeys_CollectsMealIngredientsAndExcludesNonFood()
		{
			var items = new Dictionary<string, FoodItemMetadata<string>>
			{
				["RawPotatoes"] = MakeItem("RawPotatoes", isInRawFoodCategory: true),
				["RawRice"] = MakeItem("RawRice", isInRawFoodCategory: true),
				["Meat_Muffalo"] = MakeItem("Meat_Muffalo", isInRawFoodCategory: true),
				["Milk"] = MakeItem("Milk", isInRawFoodCategory: true),
				["Hay"] = MakeItem("Hay", isPlantFoodType: true),
				["Gun_AssaultRifle"] = MakeItem("Gun_AssaultRifle"),
				["HiddenFood"] = MakeItem("HiddenFood", isValid: false),
				["MealSimple"] = MakeItem("MealSimple", hasCompIngredients: true, isMealFoodType: true),
				["BabyFood"] = MakeItem("BabyFood", hasCompIngredients: true, isMealFoodType: true, isBabyFood: true),
				["Kibble"] = MakeItem("Kibble", hasCompIngredients: true)
			};

			var recipes = new[]
			{
				new FoodRecipeMetadata<string>
				{
					Products = new[] { "MealSimple" },
					FixedAllowed = new[] { "RawPotatoes", "RawRice", "Meat_Muffalo", "Milk", "HiddenFood" },
					IngredientSlots = new[] { new[] { "RawPotatoes", "RawRice", "Meat_Muffalo", "HiddenFood" } }
				},
				new FoodRecipeMetadata<string>
				{
					Products = new[] { "BabyFood" },
					FixedAllowed = new[] { "RawPotatoes", "Milk" },
					IngredientSlots = new[] { new[] { "RawPotatoes", "Milk", "Meat_Muffalo" } }
				},
				new FoodRecipeMetadata<string>
				{
					Products = new[] { "Kibble" },
					FixedAllowed = new[] { "Hay", "Meat_Muffalo" },
					IngredientSlots = new[] { new[] { "Hay", "Meat_Muffalo" } }
				},
				new FoodRecipeMetadata<string>
				{
					Products = new[] { "Gun_AssaultRifle" },
					FixedAllowed = new[] { "Gun_AssaultRifle" },
					IngredientSlots = new[] { new[] { "Gun_AssaultRifle" } }
				}
			};

			HashSet<string> ingredients = FoodIngredientAnalyzer.CollectFoodIngredientKeys(recipes, items);

			Assert.IsTrue(ingredients.Contains("RawPotatoes"));
			Assert.IsTrue(ingredients.Contains("RawRice"));
			Assert.IsTrue(ingredients.Contains("Meat_Muffalo"));
			Assert.IsTrue(ingredients.Contains("Milk"));
			Assert.IsFalse(ingredients.Contains("Hay"));
			Assert.IsFalse(ingredients.Contains("Gun_AssaultRifle"));
			Assert.IsFalse(ingredients.Contains("HiddenFood"));
		}

		[TestMethod]
		public void MatchesIngredientAndCategory_EvaluateCorrectly()
		{
			var fineMealIngredients = new[] { "RawRice", "Meat_Cow" };
			var categoryMap = new Dictionary<string, string>
			{
				["RawRice"] = "Vegetarian",
				["Meat_Cow"] = "Meat"
			};

			Assert.IsTrue(FoodIngredientAnalyzer.MatchesIngredient(fineMealIngredients, "RawRice"));
			Assert.IsFalse(FoodIngredientAnalyzer.MatchesIngredient(fineMealIngredients, "RawPotatoes"));
			Assert.IsFalse(FoodIngredientAnalyzer.MatchesIngredient<string>(null, "RawRice"));
			Assert.IsFalse(FoodIngredientAnalyzer.MatchesIngredient(fineMealIngredients, null));

			Assert.IsTrue(FoodIngredientAnalyzer.MatchesCategory(fineMealIngredients, k => categoryMap.GetValueOrDefault(k), "Vegetarian"));
			Assert.IsTrue(FoodIngredientAnalyzer.MatchesCategory(fineMealIngredients, k => categoryMap.GetValueOrDefault(k), "Meat"));
			Assert.IsFalse(FoodIngredientAnalyzer.MatchesCategory(fineMealIngredients, k => categoryMap.GetValueOrDefault(k), "Animal"));
			Assert.IsFalse(FoodIngredientAnalyzer.MatchesCategory(fineMealIngredients, k => categoryMap.GetValueOrDefault(k), null));
			Assert.IsFalse(FoodIngredientAnalyzer.MatchesCategory<string>(null, k => categoryMap.GetValueOrDefault(k), "Vegetarian"));
		}

		[TestMethod]
		public void ThingQueriesXml_RegistersFoodIngredientInItemInfoCategory()
		{
			string repoRoot = FindRepoRoot();
			string xmlPath = Path.Combine(repoRoot, "1.7", "Defs", "ThingQueries.xml");
			Assert.IsTrue(File.Exists(xmlPath), $"Expected ThingQueries.xml at {xmlPath}");

			XDocument doc = XDocument.Load(xmlPath);
			XElement itemInfoCat = doc.Root?
				.Elements("TD_Find_Lib.ThingQueryCategoryDef")
				.FirstOrDefault(e => e.Element("defName")?.Value == "Category_ItemInfo");
			Assert.IsNotNull(itemInfoCat, "Category_ItemInfo must exist in ThingQueries.xml");

			List<string> subQueries = itemInfoCat.Element("subQueries")?
				.Elements("li")
				.Select(li => li.Value)
				.ToList();
			Assert.IsNotNull(subQueries);
			CollectionAssert.Contains(subQueries, "Query_FoodIngredient");

			XElement queryDef = doc.Root?
				.Elements("TD_Find_Lib.ThingQueryDef")
				.FirstOrDefault(e => e.Element("defName")?.Value == "Query_FoodIngredient");
			Assert.IsNotNull(queryDef, "Query_FoodIngredient ThingQueryDef must exist in ThingQueries.xml");
			Assert.AreEqual("Food Ingredient", queryDef.Element("label")?.Value);
			Assert.AreEqual("TD_Find_Lib.ThingQueryFoodIngredient", queryDef.Element("queryClass")?.Value);
		}

		private static string FindRepoRoot()
		{
			DirectoryInfo dir = new(AppContext.BaseDirectory);
			while (dir != null)
			{
				if (File.Exists(Path.Combine(dir.FullName, "TD Find Lib.slnx")))
					return dir.FullName;
				dir = dir.Parent;
			}
			Assert.Fail("Could not locate repository root containing 'TD Find Lib.slnx'.");
			return null;
		}
	}
}
