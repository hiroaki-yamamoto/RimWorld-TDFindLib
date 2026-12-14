using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RimWorld;
using TD_Find_Lib;
using Verse;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit tests for <see cref="ThingQueryFoodIngredient"/>, <see cref="ThingQueryFoodIngredientCategory"/>,
	/// and the <c>Query_FoodIngredient</c> definition in <c>1.7/Defs/ThingQueries.xml</c>.
	/// </summary>
	[TestClass]
	public class ThingQueryFoodIngredientTests
	{
		[TestInitialize]
		public void Setup()
		{
			ThingQueryFoodIngredient.ClearIngredientCache();
			ThingDefSearchCache.ClearCache();
		}

		[TestCleanup]
		public void Cleanup()
		{
			ThingQueryFoodIngredient.ClearIngredientCache();
			ThingDefSearchCache.ClearCache();
		}

		private static ThingDef CreateItemDef(
			string defName,
			string label,
			ThingCategoryDef category = null,
			FoodTypeFlags foodType = FoodTypeFlags.None,
			bool hasCompIngredients = false,
			DrawerType drawerType = DrawerType.MapMeshOnly)
		{
			ThingDef def = new()
			{
				defName = defName,
				label = label,
				category = ThingCategory.Item,
				thingClass = typeof(ThingWithComps),
				drawerType = drawerType,
				comps = new List<CompProperties>()
			};

			if (category != null)
			{
				def.thingCategories = new List<ThingCategoryDef> { category };
			}

			if (foodType != FoodTypeFlags.None)
			{
				def.ingestible = new IngestibleProperties
				{
					parent = def,
					foodType = foodType
				};
			}

			if (hasCompIngredients)
			{
				def.comps.Add(new CompProperties_Ingredients());
			}

			return def;
		}

		private static ThingWithComps CreateFoodThing(ThingDef def, params ThingDef[] ingredients)
		{
			ThingWithComps thing = new() { def = def };
			thing.InitializeComps();

			if (ingredients != null && ingredients.Length > 0)
			{
				CompIngredients comp = thing.TryGetComp<CompIngredients>();
				Assert.IsNotNull(comp, "Expected CompIngredients on initialized food thing.");
				comp.ingredients.AddRange(ingredients);
			}

			return thing;
		}

		private static RecipeDef CreateRecipe(ThingDef product, ThingFilter fixedFilter, params ThingFilter[] slotFilters)
		{
			RecipeDef recipe = new()
			{
				defName = $"Recipe_{product?.defName ?? "None"}",
				products = product != null
					? new List<ThingDefCountClass> { new ThingDefCountClass(product, 1) }
					: new List<ThingDefCountClass>(),
				fixedIngredientFilter = fixedFilter,
				ingredients = new List<IngredientCount>()
			};

			if (slotFilters != null)
			{
				foreach (ThingFilter filter in slotFilters)
				{
					recipe.ingredients.Add(new IngredientCount { filter = filter });
				}
			}

			return recipe;
		}

		#region IsMealOrBabyFood Tests

		[TestMethod]
		public void IsMealOrBabyFood_IdentifiesMealsAndBabyFoodOnly()
		{
			ThingDef meal = CreateItemDef("MealSimple", "Simple meal", foodType: FoodTypeFlags.Meal, hasCompIngredients: true);
			ThingDef babyFood = CreateItemDef("BabyFood", "Baby food", foodType: FoodTypeFlags.Meal, hasCompIngredients: true);
			ThingDef kibble = CreateItemDef("Kibble", "Kibble", foodType: FoodTypeFlags.Kibble, hasCompIngredients: true);
			ThingDef ingredientlessMeal = CreateItemDef("MealSurvivalNoComp", "MRE", foodType: FoodTypeFlags.Meal, hasCompIngredients: false);
			ThingDef rawPotato = CreateItemDef("RawPotatoes", "Potatoes", foodType: FoodTypeFlags.VegetableOrFruit);

			Assert.IsTrue(ThingQueryFoodIngredient.IsMealOrBabyFood(meal));
			Assert.IsTrue(ThingQueryFoodIngredient.IsMealOrBabyFood(babyFood));
			Assert.IsFalse(ThingQueryFoodIngredient.IsMealOrBabyFood(kibble));
			Assert.IsFalse(ThingQueryFoodIngredient.IsMealOrBabyFood(ingredientlessMeal));
			Assert.IsFalse(ThingQueryFoodIngredient.IsMealOrBabyFood(rawPotato));
			Assert.IsFalse(ThingQueryFoodIngredient.IsMealOrBabyFood(null));
		}

		#endregion

		#region CollectFoodIngredientDefs Tests

		[TestMethod]
		public void CollectFoodIngredientDefs_CollectsMealAndBabyFoodIngredientsAndExcludesNonFood()
		{
			ThingCategoryDef vegCat = new() { defName = "PlantFoodRaw", label = "vegetarian" };
			ThingCategoryDef meatCat = new() { defName = "MeatRaw", label = "meat" };
			ThingCategoryDef animalProdCat = new() { defName = "AnimalProductRaw", label = "animal products" };
			ThingCategoryDef weaponsCat = new() { defName = "Weapons", label = "weapons" };

			ThingDef potatoes = CreateItemDef("RawPotatoes", "Potatoes", vegCat, FoodTypeFlags.VegetableOrFruit);
			ThingDef rice = CreateItemDef("RawRice", "Rice", vegCat, FoodTypeFlags.VegetableOrFruit);
			ThingDef muffaloMeat = CreateItemDef("Meat_Muffalo", "Muffalo meat", meatCat, FoodTypeFlags.Meat);
			ThingDef milk = CreateItemDef("Milk", "Milk", animalProdCat, FoodTypeFlags.AnimalProduct);
			ThingDef hay = CreateItemDef("Hay", "Hay", null, FoodTypeFlags.Plant);
			ThingDef rifle = CreateItemDef("Gun_AssaultRifle", "Assault rifle", weaponsCat);
			ThingDef hiddenDef = CreateItemDef("HiddenFood", "Hidden", vegCat, FoodTypeFlags.VegetableOrFruit, drawerType: DrawerType.None);

			ThingDef mealSimple = CreateItemDef("MealSimple", "Simple meal", foodType: FoodTypeFlags.Meal, hasCompIngredients: true);
			ThingDef babyFood = CreateItemDef("BabyFood", "Baby food", foodType: FoodTypeFlags.Meal, hasCompIngredients: true);
			ThingDef kibble = CreateItemDef("Kibble", "Kibble", foodType: FoodTypeFlags.Kibble, hasCompIngredients: true);

			ThingFilter mealFixed = new();
			mealFixed.SetAllow(potatoes, true);
			mealFixed.SetAllow(rice, true);
			mealFixed.SetAllow(muffaloMeat, true);
			mealFixed.SetAllow(milk, true);
			mealFixed.SetAllow(hiddenDef, true);

			ThingFilter mealSlot = new();
			mealSlot.SetAllow(potatoes, true);
			mealSlot.SetAllow(rice, true);
			mealSlot.SetAllow(muffaloMeat, true);
			mealSlot.SetAllow(hiddenDef, true);

			ThingFilter babyFixed = new();
			babyFixed.SetAllow(potatoes, true);
			babyFixed.SetAllow(milk, true);

			ThingFilter babySlot = new();
			babySlot.SetAllow(potatoes, true);
			babySlot.SetAllow(milk, true);
			babySlot.SetAllow(muffaloMeat, true); // Disallowed by babyFixed

			ThingFilter kibbleFilter = new();
			kibbleFilter.SetAllow(hay, true);
			kibbleFilter.SetAllow(muffaloMeat, true);

			ThingFilter weaponFilter = new();
			weaponFilter.SetAllow(rifle, true);

			RecipeDef cookSimple = CreateRecipe(mealSimple, mealFixed, mealSlot);
			RecipeDef makeBabyFood = CreateRecipe(babyFood, babyFixed, babySlot);
			RecipeDef makeKibble = CreateRecipe(kibble, kibbleFilter, kibbleFilter);
			RecipeDef makeRifle = CreateRecipe(rifle, weaponFilter, weaponFilter);

			HashSet<ThingDef> ingredients = ThingQueryFoodIngredient.CollectFoodIngredientDefs(
				new[] { cookSimple, makeBabyFood, makeKibble, makeRifle });

			Assert.IsTrue(ingredients.Contains(potatoes));
			Assert.IsTrue(ingredients.Contains(rice));
			Assert.IsTrue(ingredients.Contains(muffaloMeat));
			Assert.IsTrue(ingredients.Contains(milk));
			Assert.IsFalse(ingredients.Contains(hay), "Kibble-only ingredient Hay must not be included.");
			Assert.IsFalse(ingredients.Contains(rifle), "Non-food item must not be included.");
			Assert.IsFalse(ingredients.Contains(hiddenDef), "Invalid DrawerType.None def must not be included.");
		}

		[TestMethod]
		public void CollectFoodIngredientDefs_IntegratesWithSearchCacheCategories()
		{
			ThingCategoryDef vegCat = new() { defName = "PlantFoodRaw", label = "vegetarian" };
			ThingCategoryDef meatCat = new() { defName = "MeatRaw", label = "meat" };
			ThingCategoryDef weaponsCat = new() { defName = "Weapons", label = "weapons" };

			ThingDef rice = CreateItemDef("RawRice", "Rice", vegCat, FoodTypeFlags.VegetableOrFruit);
			ThingDef pork = CreateItemDef("Meat_Pig", "Pork", meatCat, FoodTypeFlags.Meat);
			ThingDef sword = CreateItemDef("Melee_Sword", "Longsword", weaponsCat);

			ThingDef meal = CreateItemDef("MealSimple", "Simple meal", foodType: FoodTypeFlags.Meal, hasCompIngredients: true);
			ThingFilter mealFilter = new();
			mealFilter.SetAllow(rice, true);
			mealFilter.SetAllow(pork, true);

			RecipeDef cookMeal = CreateRecipe(meal, mealFilter, mealFilter);
			HashSet<ThingDef> allowed = ThingQueryFoodIngredient.CollectFoodIngredientDefs(new[] { cookMeal });

			List<ThingSearchCandidate> candidates = ThingDefSearchCache.GetCandidatesWithCategories(
				allowed,
				includeCategories: true,
				anyLabel: "Any");

			List<string> labels = candidates.Select(c => c.Label).ToList();
			CollectionAssert.Contains(labels, "Vegetarian (Any)");
			CollectionAssert.Contains(labels, "Meat (Any)");
			CollectionAssert.Contains(labels, "Rice");
			CollectionAssert.Contains(labels, "Pork");
			CollectionAssert.DoesNotContain(labels, "Weapons (Any)");
			CollectionAssert.DoesNotContain(labels, "Longsword");
			Assert.IsFalse(allowed.Contains(sword));
		}

		#endregion

		#region Matching Tests

		[TestMethod]
		public void MatchesIngredient_MatchesSpecificDefInCompIngredients()
		{
			ThingDef potatoes = CreateItemDef("RawPotatoes", "Potatoes");
			ThingDef rice = CreateItemDef("RawRice", "Rice");
			ThingDef mealDef = CreateItemDef("MealSimple", "Simple meal", foodType: FoodTypeFlags.Meal, hasCompIngredients: true);
			ThingDef babyFoodDef = CreateItemDef("BabyFood", "Baby food", foodType: FoodTypeFlags.Meal, hasCompIngredients: true);
			ThingDef plainItemDef = CreateItemDef("WoodLog", "Wood log");

			ThingWithComps potatoMeal = CreateFoodThing(mealDef, potatoes);
			ThingWithComps mixedBabyFood = CreateFoodThing(babyFoodDef, potatoes, rice);
			ThingWithComps emptyMeal = CreateFoodThing(mealDef);
			ThingWithComps plainItem = CreateFoodThing(plainItemDef);

			Assert.IsTrue(ThingQueryFoodIngredient.MatchesIngredient(potatoMeal, potatoes));
			Assert.IsFalse(ThingQueryFoodIngredient.MatchesIngredient(potatoMeal, rice));
			Assert.IsTrue(ThingQueryFoodIngredient.MatchesIngredient(mixedBabyFood, rice));
			Assert.IsFalse(ThingQueryFoodIngredient.MatchesIngredient(emptyMeal, potatoes));
			Assert.IsFalse(ThingQueryFoodIngredient.MatchesIngredient(plainItem, potatoes));
			Assert.IsFalse(ThingQueryFoodIngredient.MatchesIngredient(null, potatoes));
			Assert.IsFalse(ThingQueryFoodIngredient.MatchesIngredient(potatoMeal, null));
		}

		[TestMethod]
		public void MatchesCategory_MatchesIngredientCategoryInCompIngredients()
		{
			ThingCategoryDef vegCat = new() { defName = "PlantFoodRaw", label = "vegetarian" };
			ThingCategoryDef meatCat = new() { defName = "MeatRaw", label = "meat" };

			ThingDef rice = CreateItemDef("RawRice", "Rice", vegCat);
			ThingDef beef = CreateItemDef("Meat_Cow", "Beef", meatCat);

			ThingDef mealDef = CreateItemDef("MealFine", "Fine meal", foodType: FoodTypeFlags.Meal, hasCompIngredients: true);
			ThingDef babyFoodDef = CreateItemDef("BabyFood", "Baby food", foodType: FoodTypeFlags.Meal, hasCompIngredients: true);

			ThingWithComps fineMeal = CreateFoodThing(mealDef, rice, beef);
			ThingWithComps babyFood = CreateFoodThing(babyFoodDef, rice);
			ThingWithComps emptyMeal = CreateFoodThing(mealDef);

			Assert.IsTrue(ThingQueryFoodIngredientCategory.MatchesCategory(fineMeal, "Vegetarian"));
			Assert.IsTrue(ThingQueryFoodIngredientCategory.MatchesCategory(fineMeal, "Meat"));
			Assert.IsTrue(ThingQueryFoodIngredientCategory.MatchesCategory(babyFood, "Vegetarian"));
			Assert.IsFalse(ThingQueryFoodIngredientCategory.MatchesCategory(babyFood, "Meat"));
			Assert.IsFalse(ThingQueryFoodIngredientCategory.MatchesCategory(emptyMeal, "Vegetarian"));
			Assert.IsFalse(ThingQueryFoodIngredientCategory.MatchesCategory(fineMeal, null));
			Assert.IsFalse(ThingQueryFoodIngredientCategory.MatchesCategory(null, "Vegetarian"));
		}

		#endregion

		#region XML Def Verification

		[TestMethod]
		public void ThingQueriesXml_RegistersFoodIngredientInItemInfoCategory()
		{
			string repoRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
			string xmlPath = System.IO.Path.Combine(repoRoot, "1.7", "Defs", "ThingQueries.xml");
			Assert.IsTrue(System.IO.File.Exists(xmlPath), $"Expected ThingQueries.xml at {xmlPath}");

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

		#endregion
	}
}
