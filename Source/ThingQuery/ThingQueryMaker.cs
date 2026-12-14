using System;
using System.Collections.Concurrent;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;
using TD_Find_Lib.Compat;
using TDFindLib_Biotech;
using TDFindLib_Ideology;
using TDFindLib_Odyssey;
using TDFindLib_Royalty;

namespace TD_Find_Lib
{
	// Create a ThingQuery in code with ThingQueryMaker.MakeQuery<ThingQueryWhatever>();

	[StaticConstructorOnStartup]
	public static class ThingQueryMaker
	{
		// Construct a ThingQuery subclass, automatically assigning the appropriate Def
		// (This mod doesn't use it but other mods will)
		// The result ThingQuery is to be added to a IQueryHolder with Add()
		// (Probably a QuerySearch or a ThingQueryAndOrGroup)
		private static readonly Dictionary<Type, ThingQueryDef> queryDefForType = new();

		/// <summary>
		/// Reflection-free factory registry for all built-in <see cref="ThingQuery"/> concrete subclasses.
		/// Unknown third-party modded subclasses fall back to <see cref="Activator.CreateInstance(Type)"/>.
		/// </summary>
		private static readonly Dictionary<Type, Func<ThingQuery>> s_builtInFactories = new()
		{
			// Core & group queries
			[typeof(ThingQueryAndOrGroup)] = static () => new ThingQueryAndOrGroup(),
			[typeof(ThingQueryInventory)] = static () => new ThingQueryInventory(),
			[typeof(ThingQueryEquipment)] = static () => new ThingQueryEquipment(),
			[typeof(ThingQueryNearby)] = static () => new ThingQueryNearby(),
			[typeof(ThingQueryCustom)] = static () => new ThingQueryCustom(),

			// Dev queries
			[typeof(ThingQueryClassType)] = static () => new ThingQueryClassType(),
			[typeof(ThingQueryDrawerType)] = static () => new ThingQueryDrawerType(),
			[typeof(ThingQueryFogged)] = static () => new ThingQueryFogged(),

			// General queries
			[typeof(ThingQueryName)] = static () => new ThingQueryName(),
			[typeof(ThingQueryForbidden)] = static () => new ThingQueryForbidden(),
			[typeof(ThingQueryAccessibleCategory)] = static () => new ThingQueryAccessibleCategory(),
			[typeof(ThingQueryAccessible)] = static () => new ThingQueryAccessible(),
			[typeof(ThingQueryDesignation)] = static () => new ThingQueryDesignation(),
			[typeof(ThingQueryCanDesignate)] = static () => new ThingQueryCanDesignate(),
			[typeof(ThingQueryFreshness)] = static () => new ThingQueryFreshness(),
			[typeof(ThingQueryTimeToRot)] = static () => new ThingQueryTimeToRot(),
			[typeof(ThingQueryGrowth)] = static () => new ThingQueryGrowth(),
			[typeof(ThingQueryGrowthRate)] = static () => new ThingQueryGrowthRate(),
			[typeof(ThingQueryPlantHarvest)] = static () => new ThingQueryPlantHarvest(),
			[typeof(ThingQueryPlantHarvestable)] = static () => new ThingQueryPlantHarvestable(),
			[typeof(ThingQueryPlantCrop)] = static () => new ThingQueryPlantCrop(),
			[typeof(ThingQueryPlantDies)] = static () => new ThingQueryPlantDies(),
			[typeof(ThingQueryPlantBlighted)] = static () => new ThingQueryPlantBlighted(),
			[typeof(ThingQueryFaction)] = static () => new ThingQueryFaction(),
			[typeof(ThingQueryCategory)] = static () => new ThingQueryCategory(),
			[typeof(ThingQueryItemCategory)] = static () => new ThingQueryItemCategory(),
			[typeof(ThingQuerySpecialFilter)] = static () => new ThingQuerySpecialFilter(),
			[typeof(ThingQueryApparelLayer)] = static () => new ThingQueryApparelLayer(),
			[typeof(ThingQueryApparelCoverage)] = static () => new ThingQueryApparelCoverage(),
			[typeof(ThingQueryMineable)] = static () => new ThingQueryMineable(),
			[typeof(ThingQueryMineableDef)] = static () => new ThingQueryMineableDef(),
			[typeof(ThingQueryHP)] = static () => new ThingQueryHP(),
			[typeof(ThingQueryQuality)] = static () => new ThingQueryQuality(),
			[typeof(ThingQueryStuff)] = static () => new ThingQueryStuff(),
			[typeof(ThingQueryMissingBodyPart)] = static () => new ThingQueryMissingBodyPart(),
			[typeof(ThingQueryArea)] = static () => new ThingQueryArea(),
			[typeof(ThingQueryZone)] = static () => new ThingQueryZone(),
			[typeof(ThingQueryDeterioration)] = static () => new ThingQueryDeterioration(),
			[typeof(ThingQueryDoorOpen)] = static () => new ThingQueryDoorOpen(),
			[typeof(ThingQueryThingDefCategory)] = static () => new ThingQueryThingDefCategory(),
			[typeof(ThingQueryThingDef)] = static () => new ThingQueryThingDef(),
			[typeof(ThingQueryFoodIngredientCategory)] = static () => new ThingQueryFoodIngredientCategory(),
			[typeof(ThingQueryFoodIngredient)] = static () => new ThingQueryFoodIngredient(),
			[typeof(ThingQueryModded)] = static () => new ThingQueryModded(),
			[typeof(ThingQueryOnScreen)] = static () => new ThingQueryOnScreen(),
			[typeof(ThingQuerySelectable)] = static () => new ThingQuerySelectable(),
			[typeof(ThingQueryStat)] = static () => new ThingQueryStat(),
			[typeof(ThingQueryBuildingCategory)] = static () => new ThingQueryBuildingCategory(),
			[typeof(ThingQueryReserved)] = static () => new ThingQueryReserved(),
			[typeof(ThingQueryArt)] = static () => new ThingQueryArt(),

			// Pawn queries
			[typeof(ThingQueryBasicProperty)] = static () => new ThingQueryBasicProperty(),
			[typeof(ThingQueryDying)] = static () => new ThingQueryDying(),
			[typeof(ThingQuerySkill)] = static () => new ThingQuerySkill(),
			[typeof(ThingQueryTrait)] = static () => new ThingQueryTrait(),
			[typeof(ThingQueryThought)] = static () => new ThingQueryThought(),
			[typeof(ThingQueryNeed)] = static () => new ThingQueryNeed(),
			[typeof(ThingQueryHealthCategory)] = static () => new ThingQueryHealthCategory(),
			[typeof(ThingQueryHealth)] = static () => new ThingQueryHealth(),
			[typeof(ThingQueryIncapable)] = static () => new ThingQueryIncapable(),
			[typeof(ThingQueryTemp)] = static () => new ThingQueryTemp(),
			[typeof(ThingQueryComfyTemp)] = static () => new ThingQueryComfyTemp(),
			[typeof(ThingQueryRestricted)] = static () => new ThingQueryRestricted(),
			[typeof(ThingQueryMentalState)] = static () => new ThingQueryMentalState(),
			[typeof(ThingQueryPrisoner)] = static () => new ThingQueryPrisoner(),
			[typeof(ThingQueryQuest)] = static () => new ThingQueryQuest(),
			[typeof(ThingQueryDrafted)] = static () => new ThingQueryDrafted(),
			[typeof(ThingQueryJob)] = static () => new ThingQueryJob(),
			[typeof(ThingQueryGuestStatus)] = static () => new ThingQueryGuestStatus(),
			[typeof(ThingQueryGender)] = static () => new ThingQueryGender(),
			[typeof(ThingQueryDevelopmentalStage)] = static () => new ThingQueryDevelopmentalStage(),
			[typeof(ThingQueryInspiration)] = static () => new ThingQueryInspiration(),
			[typeof(ThingQueryCapacity)] = static () => new ThingQueryCapacity(),
			[typeof(ThingQueryOutfit)] = static () => new ThingQueryOutfit(),
			[typeof(ThingQueryFoodRestriction)] = static () => new ThingQueryFoodRestriction(),
			[typeof(ThingQueryDrugPolicy)] = static () => new ThingQueryDrugPolicy(),
			[typeof(ThingQueryOutfitThing)] = static () => new ThingQueryOutfitThing(),
			[typeof(ThingQueryFoodRestrictionThing)] = static () => new ThingQueryFoodRestrictionThing(),
			[typeof(ThingQueryDrugPolicyThing)] = static () => new ThingQueryDrugPolicyThing(),
			[typeof(ThingQueryKeepInInventoryThing)] = static () => new ThingQueryKeepInInventoryThing(),
			[typeof(ThingQueryWork)] = static () => new ThingQueryWork(),
			[typeof(ThingQueryAbiltyCategory)] = static () => new ThingQueryAbiltyCategory(),
			[typeof(ThingQueryAbility)] = static () => new ThingQueryAbility(),
			[typeof(ThingQueryAge)] = static () => new ThingQueryAge(),
			[typeof(ThingQueryRelation)] = static () => new ThingQueryRelation(),
			[typeof(ThingQueryRecordTime)] = static () => new ThingQueryRecordTime(),
			[typeof(ThingQuerySchedule)] = static () => new ThingQuerySchedule(),

			// Animal queries
			[typeof(ThingQueryRaceProps)] = static () => new ThingQueryRaceProps(),
			[typeof(ThingQueryMeat)] = static () => new ThingQueryMeat(),
			[typeof(ThingQueryLeather)] = static () => new ThingQueryLeather(),
			[typeof(ThingQueryEgg)] = static () => new ThingQueryEgg(),
			[typeof(ThingQueryMilk)] = static () => new ThingQueryMilk(),
			[typeof(ThingQueryWool)] = static () => new ThingQueryWool(),
			[typeof(ThingQueryProductProgress)] = static () => new ThingQueryProductProgress(),
			[typeof(ThingQueryTrained)] = static () => new ThingQueryTrained(),
			[typeof(ThingQueryBonded)] = static () => new ThingQueryBonded(),

			// Expansion Compat queries
			[typeof(ThingQueryMechanitorBandwidth)] = static () => new ThingQueryMechanitorBandwidth(),
			[typeof(ThingQueryMechOverseer)] = static () => new ThingQueryMechOverseer(),
			[typeof(ThingQueryMechWeightClass)] = static () => new ThingQueryMechWeightClass(),
			[typeof(ThingQueryMechBandwidthCost)] = static () => new ThingQueryMechBandwidthCost(),
			[typeof(ThingQueryMechWorkMode)] = static () => new ThingQueryMechWorkMode(),
			[typeof(ThingQueryMechFeral)] = static () => new ThingQueryMechFeral(),
			[typeof(ThingQueryXenotype)] = static () => new ThingQueryXenotype(),
			[typeof(ThingQueryGene)] = static () => new ThingQueryGene(),
			[typeof(ThingQueryGene.ThingQueryGeneCategory)] = static () => new ThingQueryGene.ThingQueryGeneCategory(),

			[typeof(ThingQueryStyleCategory)] = static () => new ThingQueryStyleCategory(),
			[typeof(ThingQueryThingStyle)] = static () => new ThingQueryThingStyle(),
			[typeof(ThingQueryIdeoligion)] = static () => new ThingQueryIdeoligion(),
			[typeof(ThingQueryMeme)] = static () => new ThingQueryMeme(),
			[typeof(ThingQueryPrecept)] = static () => new ThingQueryPrecept(),
			[typeof(ThingQueryRole)] = static () => new ThingQueryRole(),
			[typeof(ThingQueryWeaponClass)] = static () => new ThingQueryWeaponClass(),
			[typeof(ThingQueryWeaponDisposition)] = static () => new ThingQueryWeaponDisposition(),
			[typeof(ThingQueryVeneratedAnimal)] = static () => new ThingQueryVeneratedAnimal(),
			[typeof(ThingQueryIdeoXenotype)] = static () => new ThingQueryIdeoXenotype(),
			[typeof(ThingQueryGauranlen)] = static () => new ThingQueryGauranlen(),

			[typeof(ThingQueryIsUnique)] = static () => new ThingQueryIsUnique(),
			[typeof(ThingQueryPercentFuel)] = static () => new ThingQueryPercentFuel(),
			[typeof(ThingQueryPercentCapacity)] = static () => new ThingQueryPercentCapacity(),
			[typeof(ThingQueryIsOnCooldown)] = static () => new ThingQueryIsOnCooldown(),

			[typeof(ThingQueryRoyalTitle)] = static () => new ThingQueryRoyalTitle(),
			[typeof(ThingQueryRoyalTitleRange)] = static () => new ThingQueryRoyalTitleRange(),
			[typeof(ThingQueryRoyalTitleRequirementUnmet)] = static () => new ThingQueryRoyalTitleRequirementUnmet(),
			[typeof(ThingQueryHonor)] = static () => new ThingQueryHonor(),
			[typeof(ThingQueryPsyfocus)] = static () => new ThingQueryPsyfocus(),
			[typeof(ThingQueryEntropyValue)] = static () => new ThingQueryEntropyValue(),
			[typeof(ThingQueryPermit)] = static () => new ThingQueryPermit(),
			[typeof(ThingQueryPermitPoints)] = static () => new ThingQueryPermitPoints(),
		};

		private static readonly ConcurrentDictionary<(Type QueryType, string Key), Action<ThingQuery, string>> s_fallbackPreselectSetters = new();

		public static ThingQueryDef QueryDefForType(Type t) =>
			queryDefForType[t];

		public static T MakeQuery<T>() where T : ThingQuery =>
			(T)MakeQuery(QueryDefForType(typeof(T)));

		public static ThingQuery MakeQuery(ThingQueryDef def)
		{
			if (def.queryClass == typeof(ThingQueryCustom))
			{
				TutorialNotificationService.CheckAndShowCustomQueryWarning();
			}

			ThingQuery query = s_builtInFactories.TryGetValue(def.queryClass, out Func<ThingQuery> factory)
				? factory()
				: (ThingQuery)Activator.CreateInstance(def.queryClass);
			query.def = def;
			return query;
		}

		public static ThingQuery MakeQuery(ThingQueryPreselectDef preDef)
		{
			ThingQuery query = MakeQuery(preDef.queryDef);

			Log.Message($"Making Prequery {preDef}");
			foreach ((string key, string value) in preDef.defaultValues.values)
			{
				Log.Message($" Setting {key} = {value}");
				if (query.TryApplyDefaultValue(key, value))
					continue;

				Action<ThingQuery, string> setter = s_fallbackPreselectSetters.GetOrAdd(
					(preDef.queryDef.queryClass, key),
					static k => BuildFallbackSetter(k.QueryType, k.Key));

				if (setter != null)
				{
					setter(query, value);
					continue;
				}

				Verse.Log.Error($"ThingQueryPreselectDef '{preDef}' Couldn't find how to set {preDef.queryDef.queryClass}.{key}");
			}

			return query;
		}

		private static Action<ThingQuery, string> BuildFallbackSetter(Type queryType, string key)
		{
			if (XmlToObjectUtils.DirectGetFieldByName(queryType, key, null) is FieldInfo field)
			{
				return (q, raw) =>
				{
					object obj = ConvertHelper.Convert(raw, field.FieldType);
					field.SetValue(q, obj);
				};
			}

			if (queryType.GetProperty(key, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetProperty) is PropertyInfo prop &&
				prop.SetMethod != null)
			{
				return (q, raw) =>
				{
					object obj = ConvertHelper.Convert(raw, prop.PropertyType);
					prop.SetMethod.Invoke(q, new object[] { obj });
				};
			}

			return null;
		}

		// Categories, and Queries that aren't grouped under a Category
		private static readonly List<ThingQuerySelectableDef> rootSelectableQueries;

		// moddedQueiries was gonna be used to smart save them. But that never happened.
		public static readonly List<ThingQueryDef> moddedQueries;
		internal static readonly HashSet<ThingQueryDef> moddedQueriesSet;

		public static void EnsureStaticInit() { }
		static ThingQueryMaker()
		{
			rootSelectableQueries = DefDatabase<ThingQuerySelectableDef>.AllDefs.ToList();

			// Remove any query that's in a subcategory from the main menu in O(N + M)
			HashSet<ThingQuerySelectableDef> nonTopLevelSubQueries = new();
			foreach (var listDef in DefDatabase<ThingQueryCategoryDef>.AllDefs)
				foreach (ThingQuerySelectableDef subDef in listDef.subQueries)
					if (!subDef.topLevelSelectable)
						nonTopLevelSubQueries.Add(subDef);

			if (nonTopLevelSubQueries.Count > 0)
				rootSelectableQueries.RemoveAll(nonTopLevelSubQueries.Contains);


			// Find modded queries
			var basePack = LoadedModManager.GetMod<Mod>().Content;
			List<ThingQuerySelectableDef> moddedSelections = rootSelectableQueries.FindAll(
				def => def.modContentPack != basePack || def.mod != null);


			// Queries that depend on other mods (not expansions that are included here)
			bool FromMod(ThingQuerySelectableDef sDef)
			{
				if (sDef is not ThingQueryDef) return false;

				// Eventually someone will make a mod that defines a ThingQueryDef
				if (sDef.modContentPack != basePack) return true;

				// Until then, queries that depend on mods are defined with the string mod field
				if(sDef.mod != null)
				{
					// But skip expansions: their code is in vanilla DLL, whether installed or not
					// (They might not load into a game because of missing defs, but at least they can be saved to library)
					return !ModContentPack.ProductPackageIDs.Contains(sDef.mod);
				}

				return false;
			}
			moddedQueries = moddedSelections.Where(FromMod).Cast<ThingQueryDef>().ToList();
			moddedQueriesSet = new HashSet<ThingQueryDef>(moddedQueries);


			// Remove the mod category if there's no modded filters
			if (moddedSelections.Count == 0)
				rootSelectableQueries.Remove(ThingQueryDefOf.Category_Mod);
			else
			{
				// Move Query_Mod, and all queries from mods, into Category_Mod in O(N + M)
				HashSet<ThingQuerySelectableDef> toRemove = new(moddedSelections) { ThingQueryDefOf.Query_Mod };
				rootSelectableQueries.RemoveAll(toRemove.Contains);

				Dictionary<string, List<ThingQuerySelectableDef>> modGroups = new();
				foreach(var def in moddedSelections)
				{
					string packageId = def.mod ?? def.modContentPack.PackageId;
					if(modGroups.TryGetValue(packageId, out var defs))
					{
						defs.Add(def);
					}
					else
					{
						modGroups[packageId] = new List<ThingQuerySelectableDef>() { def };
					}
				}

				List<ThingQuerySelectableDef> modMenu = new() { ThingQueryDefOf.Query_Mod };
				foreach ((string packageId, var defs) in modGroups)
				{
					if (defs.Count == 1)
						modMenu.AddRange(defs);
					else
					{
						ThingQueryCategoryDef catMenuSelectable = new();
						//catMenuSelectable.modContentPack = Other mods potentially, no big deal to omit this
						catMenuSelectable.mod = packageId;
						catMenuSelectable.label = ModLister.AllInstalledMods.FirstOrDefault(mod => mod.PackageId == packageId)?.Name ?? packageId;
						catMenuSelectable.subQueries.AddRange(defs);

						modMenu.Add(catMenuSelectable);

						DefDatabase<ThingQuerySelectableDef>.Add(catMenuSelectable);
						DefDatabase<ThingQueryCategoryDef>.Add(catMenuSelectable);// for good measure.
					}
				}

				ThingQueryDefOf.Category_Mod.subQueries = modMenu;

				// Also insert where requested. The filter can end up in two places (as we already do for things like Stuff)
				foreach (var def in moddedSelections)
				{
					if (def.insertCategory != null)
						def.insertCategory.subQueries.Add(def);

					if (def.insertCategories != null)
						foreach(var cat in def.insertCategories)
							cat.subQueries.Add(def);
				}
			}


			// Construct the Def=>Query class dictionary so we can create Queries from MakeQuery<T> above
			foreach (var queryDef in DefDatabase<ThingQueryDef>.AllDefsListForReading)
				queryDefForType[queryDef.queryClass] = queryDef;

			// Make dummy defs for All ThingQueryCategorizedDropdownHelper
			// so they don't trigger warning below, but aren't included as selectable
			var modContentPack = LoadedModManager.GetMod<Mod>().Content;
			
			// GenTypes.AllSubclassesNonAbstract doesnt check generics properly so:
			foreach (Type helperType in (from x in GenTypes.AllTypes
																	 where !x.IsAbstract && x.IsSubclassOfRawGeneric(typeof(ThingQueryCategorizedDropdownHelper<,,,>))
																	 select x).ToList())
			{
				ThingQueryDef dummyDef = new();
				dummyDef.defName = "ThingQueryHelper_" + helperType.Name;
				dummyDef.queryClass = helperType;
				dummyDef.modContentPack = modContentPack;

				queryDefForType[helperType] = dummyDef;

				DefGenerator.AddImpliedDef(dummyDef);
			}


			// Config Error check
			foreach (var queryType in GenTypes.AllSubclassesNonAbstract(typeof(ThingQuery)))
				if (!queryDefForType.ContainsKey(queryType) && queryType.GetCustomAttribute<IgnoreMissingAttribute>() == null)
					Verse.Log.Warning($"TDFindLib here, uhhh, there is no ThingQueryDef for {queryType}, thought you should know.");
		}

		public static IEnumerable<ThingQuerySelectableDef> RootQueries => rootSelectableQueries;


		// am I dabblin so far into the arcane I need this helper?
		static bool IsSubclassOfRawGeneric(this Type toCheck, Type generic)
		{
			while (toCheck != null && toCheck != typeof(object))
			{
				var cur = toCheck.IsGenericType ? toCheck.GetGenericTypeDefinition() : toCheck;
				if (generic == cur)
				{
					return true;
				}
				toCheck = toCheck.BaseType;
			}
			return false;
		}
	}

	[DefOf]
	public static class ThingQueryDefOf
	{
		public static ThingQueryCategoryDef Category_Mod;
		public static ThingQueryDef Query_Mod;
		public static ThingQueryDef Query_Ability;
	}
}
