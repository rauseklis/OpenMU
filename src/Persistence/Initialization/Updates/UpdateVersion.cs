// <copyright file="UpdateVersion.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

/// <summary>
/// Enum which keeps track of the <see cref="IConfigurationUpdatePlugIn.Version"/>,
/// so that it's easier to know which number is next.
/// </summary>
public enum UpdateVersion
{
    /// <summary>
    /// Undefined version.
    /// </summary>
    Undefined = 0,

    /// <summary>
    /// The version of the <see cref="ChaosCastleDataUpdatePlugIn"/>.
    /// </summary>
    ChaosCastleDataUpdate = 1,

    /// <summary>
    /// The version of the <see cref="SystemConfigurationAddedPlugInSeason6"/>.
    /// </summary>
    SystemConfigurationAddedSeason6 = 2,

    /// <summary>
    /// The version of the <see cref="SystemConfigurationAddedPlugIn095d"/>.
    /// </summary>
    SystemConfigurationAdded095d = 3,

    /// <summary>
    /// The version of the <see cref="SystemConfigurationAddedPlugIn075"/>.
    /// </summary>
    SystemConfigurationAdded075 = 4,

    /// <summary>
    /// The version of the <see cref="SpawnFixesUpdatePlugIn"/>.
    /// </summary>
    SpawnFixesUpdate = 5,

    /// <summary>
    /// The version of the <see cref="FixLevelDiv20ExcOptionUpdatePlugIn"/>.
    /// </summary>
    FixLevelDiv20ExcOptionUpdate = 6,

    /// <summary>
    /// The version of the <see cref="FixSetBonusesPlugIn.Season6"/>.
    /// </summary>
    FixSetBonusesSeason6 = 7,

    /// <summary>
    /// The version of the <see cref="FixSetBonusesPlugIn.V095d"/>.
    /// </summary>
    FixSetBonuses095d = 8,

    /// <summary>
    /// The version of the <see cref="FixSetBonusesPlugIn.V075"/>.
    /// </summary>
    FixSetBonuses075 = 9,

    /// <summary>
    /// The version of the <see cref="FixWarpLevelUpdatePlugIn"/>.
    /// </summary>
    FixWarpLevelUpdate = 10,

    /// <summary>
    /// The version of the <see cref="AddQuestItemLimitPlugIn"/>.
    /// </summary>
    AddQuestItemLimit = 11,

    /// <summary>
    /// The version of the <see cref="AddGuardsDataPlugIn"/>.
    /// </summary>
    AddGuardsData = 12,

    /// <summary>
    /// The version of the <see cref="FixWarriorMorningStarPlugIn"/>.
    /// </summary>
    FixWarriorMorningStar = 13,

    /// <summary>
    /// The version of the <see cref="InfinityArrowSkillOnQuestCompletionPlugIn"/>.
    /// </summary>
    InfinityArrowSkillOnQuestCompletion = 15,

    /// <summary>
    /// The version of the <see cref="AddPointsPerResetAttributePlugIn"/>.
    /// </summary>
    AddPointsPerResetByClassAttribute = 16,

    /// <summary>
    /// The version of the <see cref="AddKalimaPlugIn"/>.
    /// </summary>
    AddKalima = 17,

    /// <summary>
    /// The version of the <see cref="AddDuelConfigurationPlugIn"/>.
    /// </summary>
    AddDuelConfiguration = 18,

    /// <summary>
    /// The version of the <see cref="ChainLightningUpdatePlugIn"/>.
    /// </summary>
    ChainLightningUpdate = 19,

    /// <summary>
    /// The version of the <see cref="WizEnhanceAndRagefighterSkillsUpdatePlugIn"/>.
    /// </summary>
    WizEnhanceAndRagefighterSkills = 20,

    /// <summary>
    /// The version of the <see cref="FixIgnoreDefenseSkillUpdatePlugIn"/>.
    /// </summary>
    FixIgnoreDefenseSkill = 21,

    /// <summary>
    /// The version of the <see cref="FixWingsAndCapesCraftingsUpdatePlugIn"/>.
    /// </summary>
    FixWingsAndCapesCraftings = 22,

    /// <summary>
    /// The version of the <see cref="FixDamageAbsorbItemsUpdatePlugIn"/>.
    /// </summary>
    FixDamageAbsorbItems = 23,

    /// <summary>
    /// The version of the <see cref="FixSocketSeedCraftingUpdatePlugIn"/>.
    /// </summary>
    FixSocketSeedCrafting = 24,

    /// <summary>
    /// The version of the <see cref="FixLifeSwellEffectUpdatePlugIn"/>.
    /// </summary>
    FixLifeSwellEffect = 25,

    /// <summary>
    /// The version of the <see cref="FixAncientDiscriminatorsUpdatePlugIn"/>.
    /// </summary>
    FixAncientDiscriminators = 26,

    /// <summary>
    /// The version of the <see cref="FixDrainLifeSkillUpdate"/>.
    /// </summary>
    FixDrainLifeSkill = 27,

    /// <summary>
    /// The version of the <see cref="AddItemDropGroupForJewelsUpdate075"/>.
    /// </summary>
    AddItemDropGroupForJewels075 = 28,

    /// <summary>
    /// The version of the <see cref="AddItemDropGroupForJewelsUpdate095D"/>.
    /// </summary>
    AddItemDropGroupForJewels095d = 29,

    /// <summary>
    /// The version of the <see cref="AddItemDropGroupForJewelsUpdateSeason6"/>.
    /// </summary>
    AddItemDropGroupForJewelsSeason6 = 30,

    /// <summary>
    /// The version of the <see cref="FixMaxManaAndAbilityJewelryOptionsUpdateSeason6"/>.
    /// </summary>
    FixMaxManaAndAbilityJewelryOptionsSeason6 = 31,

    /// <summary>
    /// The version of the <see cref="FixWingsDmgRatesUpdatePlugIn075"/>.
    /// </summary>
    FixWingsDmgRatesPlugIn075 = 32,

    /// <summary>
    /// The version of the <see cref="FixWingsDmgRatesUpdatePlugIn095D"/>.
    /// </summary>
    FixWingsDmgRatesPlugIn095d = 33,

    /// <summary>
    /// The version of the <see cref="FixWingsDmgRatesUpdatePlugInSeason6"/>.
    /// </summary>
    FixWingsDmgRatesPlugInSeason6 = 34,

    /// <summary>
    /// The version of the <see cref="AddHarmonyOptionWeightsUpdateSeason6"/>.
    /// </summary>
    AddHarmonyOptionWeightsSeason6 = 35,

    /// <summary>
    /// The version of the <see cref="FixDuelArenaSafezoneMapUpdate"/>.
    /// </summary>
    FixDuelArenaSafezoneMap = 36,

    /// <summary>
    /// The version of the <see cref="FixAttackSpeedCalculationUpdate"/>.
    /// </summary>
    FixAttackSpeedCalculation = 37,

    /// <summary>
    /// The version of the <see cref="AddAreaSkillSettingsUpdatePlugIn"/>.
    /// </summary>
    AddAreaSkillSettings = 38,

    /// <summary>
    /// The version of the <see cref="FixItemRequirementsPlugIn"/>.
    /// </summary>
    FixItemRequirements = 39,

    /// <summary>
    /// The version of the <see cref="FixWingsDmgRatesUpdatePlugIn075"/>.
    /// </summary>
    FixWeaponRisePercentage075 = 40,

    /// <summary>
    /// The version of the <see cref="FixWingsDmgRatesUpdatePlugIn095D"/>.
    /// </summary>
    FixWeaponRisePercentage095d = 41,

    /// <summary>
    /// The version of the <see cref="FixWingsDmgRatesUpdatePlugInSeason6"/>.
    /// </summary>
    FixWeaponRisePercentageSeason6 = 42,

    /// <summary>
    /// The version of the <see cref="FixChaosMixesUpdatePlugIn075"/>.
    /// </summary>
    FixChaosMixes075 = 43,

    /// <summary>
    /// The version of the <see cref="FixChaosMixesPlugIn095D"/>.
    /// </summary>
    FixChaosMixes095d = 44,

    /// <summary>
    /// The version of the <see cref="FixChaosMixesPlugInSeason6"/>.
    /// </summary>
    FixChaosMixesSeason6 = 45,

    /// <summary>
    /// The version of the <see cref="FixItemOptionsAndAttackSpeedPlugIn075"/>.
    /// </summary>
    FixItemOptionsAndAttackSpeed075 = 46,

    /// <summary>
    /// The version of the <see cref="FixItemOptionsAndAttackSpeedPlugIn095D"/>.
    /// </summary>
    FixItemOptionsAndAttackSpeed095d = 47,

    /// <summary>
    /// The version of the <see cref="FixItemOptionsAndAttackSpeedPlugInSeason6"/>.
    /// </summary>
    FixItemOptionsAndAttackSpeedSeason6 = 48,

    /// <summary>
    /// The version of the <see cref="Updates.FixHorseFenrirOptionsSoulBarrierPlugIn"/>.
    /// </summary>
    FixHorseFenrirOptionsSoulBarrierPlugIn = 49,

    /// <summary>
    /// The version of the <see cref="FixCharStatsForceWavePlugIn075"/>.
    /// </summary>
    FixCharStatsForceWave075 = 50,

    /// <summary>
    /// The version of the <see cref="FixCharStatsForceWavePlugIn095D"/>.
    /// </summary>
    FixCharStatsForceWave095d = 51,

    /// <summary>
    /// The version of the <see cref="FixCharStatsForceWavePlugInSeason6"/>.
    /// </summary>
    FixCharStatsForceWaveSeason6 = 52,

    /// <summary>
    /// The version of the <see cref="FixDefenseCalcsPlugIn075"/>.
    /// </summary>
    FixDefenseCalcs075 = 53,

    /// <summary>
    /// The version of the <see cref="FixDefenseCalcsPlugIn095D"/>.
    /// </summary>
    FixDefenseCalcs095d = 54,

    /// <summary>
    /// The version of the <see cref="FixDefenseCalcsPlugInSeason6"/>.
    /// </summary>
    FixDefenseCalcsSeason6 = 55,

    /// <summary>
    /// The version of the <see cref="FixDamageCalcsPlugIn075"/>.
    /// </summary>
    FixDamageCalcs075 = 56,

    /// <summary>
    /// The version of the <see cref="FixDamageCalcsPlugIn095D"/>.
    /// </summary>
    FixDamageCalcs095d = 57,

    /// <summary>
    /// The version of the <see cref="FixDamageCalcsPlugInSeason6"/>.
    /// </summary>
    FixDamageCalcsSeason6 = 58,

    /// <summary>
    /// The version of the <see cref="FixEventItemsDropFromMonstersUpdatePlugInSeason6"/>.
    /// </summary>
    FixEventItemsDropFromMonstersSeason6 = 59,

    /// <summary>
    /// The version of the <see cref="FixEventItemsDropFromMonstersUpdatePlugIn095d"/>.
    /// </summary>
    FixEventItemsDropFromMonsters095d = 60,

    /// <summary>
    /// The version of the <see cref="FixItemRequirementsPlugIn2"/>.
    /// </summary>
    FixItemRequirements2 = 61,

    /// <summary>
    /// The version of the <see cref="FixJeweleryPetsDamageCalcsPlugIn075"/>.
    /// </summary>
    FixJeweleryPetsDamageCalcs075 = 62,

    /// <summary>
    /// The version of the <see cref="FixJeweleryPetsDamageCalcsPlugIn095D"/>.
    /// </summary>
    FixJeweleryPetsDamageCalcs095d = 63,

    /// <summary>
    /// The version of the <see cref="FixJeweleryPetsDamageCalcsPlugInSeason6"/>.
    /// </summary>
    FixJeweleryPetsDamageCalcsSeason6 = 64,

    /// <summary>
    /// The version of the <see cref="FixSkillMultipliersPlugIn"/>.
    /// </summary>
    FixSkillMultipliers = 65,

    /// <summary>
    /// The version of the <see cref="AddSummonerBuffSkillsPlugIn"/>.
    /// </summary>
    AddSummonerBuffSkills = 66,

    /// <summary>
    /// The version of the <see cref="AddProjectileCountToTripleShotUpdatePlugIn"/>.
    /// </summary>
    AddProjectileCountToTripleShot = 67,

    /// <summary>
    /// The version of the <see cref="RemoveJewelDropLevelGapPlugIn075"/>.
    /// </summary>
    RemoveJewelDropLevelGap075 = 68,

    /// <summary>
    /// The version of the <see cref="RemoveJewelDropLevelGapPlugIn095D"/>.
    /// </summary>
    RemoveJewelDropLevelGap095d = 69,

    /// <summary>
    /// The version of the <see cref="RemoveJewelDropLevelGapPlugInSeason6"/>.
    /// </summary>
    RemoveJewelDropLevelGapSeason6 = 70,

    /// <summary>
    /// The version of the <see cref="FixRageFighterMultipleHitSkillsPlugIn"/>.
    /// </summary>
    FixRageFighterMultipleHitSkills = 71,

    /// <summary>
    /// The version of the <see cref="AddCrestOfMonarchDropGroupUpdateSeason6"/>.
    /// </summary>
    AddCrestOfMonarchDropGroupSeason6 = 72,

    /// <summary>
    /// The version of the <see cref="AddGlobalMoneyAmountRateAttributePlugIn075"/>.
    /// </summary>
    AddGlobalMoneyAmountRateAttribute075 = 73,

    /// <summary>
    /// The version of the <see cref="AddGlobalMoneyAmountRateAttributePlugIn095d"/>.
    /// </summary>
    AddGlobalMoneyAmountRateAttribute095d = 74,

    /// <summary>
    /// The version of the <see cref="AddGlobalMoneyAmountRateAttributePlugInSeason6"/>.
    /// </summary>
    AddGlobalMoneyAmountRateAttributeSeason6 = 75,

    /// <summary>
    /// The version of the <see cref="AddMaximumAllianceSizeUpdatePlugInSeason6"/>.
    /// </summary>
    AddMaximumAllianceSizeSeason6 = 76,

    /// <summary>
    /// The version of the <see cref="FixSummonerCurseSkillsPlugIn"/>.
    /// </summary>
    FixSummonerCurseSkills = 77,

    /// <summary>
    /// The version of the <see cref="FixAreaSkillsUpdatePlugIn"/>.
    /// </summary>
    FixAreaSkills = 78,

    /// <summary>
    /// The version of the <see cref="FinishDarkLordMasterTreePlugIn"/>.
    /// </summary>
    FinishDarkLordMasterTree = 79,

    /// <summary>
    /// The version of the <see cref="FixBloodCastleMonsterAttributesUpdatePlugIn"/>.
    /// </summary>
    FixBloodCastleMonsterAttributes = 80,

    /// <summary>
    /// The version of the <see cref="AddRandomExperienceConfigAttributesPlugIn075"/>.
    /// </summary>
    AddRandomExperienceConfigAttributes075 = 81,

    /// <summary>
    /// The version of the <see cref="AddRandomExperienceConfigAttributesPlugIn095d"/>.
    /// </summary>
    AddRandomExperienceConfigAttributes095d = 82,

    /// <summary>
    /// The version of the <see cref="AddRandomExperienceConfigAttributesPlugInSeason6"/>.
    /// </summary>
    AddRandomExperienceConfigAttributesSeason6 = 83,

    /// <summary>
    /// The version of the <see cref="AddMovementSpeedAttributesPlugIn075"/>.
    /// </summary>
    AddMovementSpeedAttributes075 = 84,

    /// <summary>
    /// The version of the <see cref="AddMovementSpeedAttributesPlugIn095D"/>.
    /// </summary>
    AddMovementSpeedAttributes095d = 85,

    /// <summary>
    /// The version of the <see cref="AddMovementSpeedAttributesPlugInSeason6"/>.
    /// </summary>
    AddMovementSpeedAttributesSeason6 = 86,

    /// <summary>
    /// The version of the <see cref="AddMissingMerchantStoresPlugIn"/>.
    /// </summary>
    AddMissingMerchantStores = 87,

    /// <summary>
    /// The version of the <see cref="FinishDarkKnightMasterTreePlugIn075"/>.
    /// </summary>
    FinishDarkKnightMasterTree075 = 88,

    /// <summary>
    /// The version of the <see cref="FinishDarkKnightMasterTreePlugIn095D"/>.
    /// </summary>
    FinishDarkKnightMasterTree095d = 89,

    /// <summary>
    /// The version of the <see cref="FinishDarkKnightMasterTreePlugInSeason6"/>.
    /// </summary>
    FinishDarkKnightMasterTreeSeason6 = 90,

    /// <summary>
    /// The version of the <see cref="AddWhiteWizardInvasionMobsUpdatePlugIn"/>.
    /// </summary>
    AddWhiteWizardInvasionMobs = 91,

    /// <summary>
    /// The version of the <see cref="LimitWhiteWizardDropsUpdatePlugIn"/>.
    /// </summary>
    LimitWhiteWizardDrops = 92,

    /// <summary>
    /// The version of the <see cref="AddLorenMarketJuliaWarpPlugIn"/>.
    /// </summary>
    AddLorenMarketJuliaWarp = 93,

    /// <summary>
    /// The version of the <see cref="AddIsQuestItemFlagPlugIn"/>.
    /// </summary>
    AddIsQuestItemFlag = 94,

    /// <summary>
    /// The version of the <see cref="AddElfSoldierBuffPlugIn"/>.
    /// </summary>
    AddElfSoldierBuff = 95,

    /// <summary>
    /// The version of the <see cref="FinishDarkWizardMasterTreePlugIn"/>.
    /// </summary>
    FinishDarkWizardMasterTree = 96,

    /// <summary>
    /// The version of the <see cref="FinishElfMasterTreePlugIn"/>.
    /// </summary>
    FinishElfMasterTree = 97,

    /// <summary>
    /// The version of the <see cref="AddItemRegistrationAttributesUpdatePlugIn"/>.
    /// </summary>
    AddItemRegistrationAttributes = 98,

    /// <summary>
    /// The version of the <see cref="AddRenaItemUpdatePlugIn"/>.
    /// </summary>
    AddRenaItem = 99,

    /// <summary>
    /// The version of the <see cref="AddCastleSiegeDataUpdatePlugIn"/>.
    /// </summary>
    AddCastleSiegeData = 100,

    /// <summary>
    /// The version of the <see cref="FinishSummonerMasterTreePlugIn"/>.
    /// </summary>
    FinishSummonerMasterTree = 101,

    /// <summary>
    /// The version of the <see cref="ConfigureCastleSiegeRegistrationUpdatePlugIn"/>.
    /// </summary>
    ConfigureCastleSiegeRegistration = 102,

    /// <summary>
    /// The version of the <see cref="FinishRageFighterMasterTreePlugIn"/>.
    /// </summary>
    FinishRageFighterMasterTree = 103,

    /// <summary>
    /// The version of the <see cref="ConfigureCastleSiegeParticipationUpdatePlugIn"/>.
    /// </summary>
    ConfigureCastleSiegeParticipation = 104,

    /// <summary>
    /// The version of the <see cref="RegenerationsRefactorPlugIn075"/>.
    /// </summary>
    RegenerationsRefactor075 = 105,

    /// <summary>
    /// The version of the <see cref="RegenerationsRefactorPlugIn095D"/>.
    /// </summary>
    RegenerationsRefactor095d = 106,

    /// <summary>
    /// The version of the <see cref="RegenerationsRefactorPlugInSeason6"/>.
    /// </summary>
    RegenerationsRefactorSeason6 = 107,

    /// <summary>
    /// The version of the <see cref="ConfigureCastleSiegeEconomyUpdatePlugIn"/>.
    /// </summary>
    ConfigureCastleSiegeEconomy = 108,

    /// <summary>
    /// The version of the <see cref="RemoveDuplicateStatAttributesPlugIn075"/>.
    /// </summary>
    RemoveDuplicateStatAttributes075 = 109,

    /// <summary>
    /// The version of the <see cref="RemoveDuplicateStatAttributesPlugIn095D"/>.
    /// </summary>
    RemoveDuplicateStatAttributes095d = 110,

    /// <summary>
    /// The version of the <see cref="RemoveDuplicateStatAttributesPlugInSeason6"/>.
    /// </summary>
    RemoveDuplicateStatAttributesSeason6 = 111,

    /// <summary>
    /// The version of the <see cref="ConfigureCastleSiegeLifeStoneUpdatePlugIn"/>.
    /// </summary>
    ConfigureCastleSiegeLifeStone = 112,

    /// <summary>
    /// The version of the <see cref="AddKanturuDataUpdatePlugIn"/>.
    /// </summary>
    AddKanturuData = 113,

    /// <summary>
    /// The version of the <see cref="AddKanturuMapContentUpdatePlugIn"/>.
    /// </summary>
    AddKanturuMapContent = 114,

    /// <summary>
    /// The version of the <see cref="AddDoppelgangerDataUpdatePlugIn"/>.
    /// </summary>
    AddDoppelgangerData = 115,

    /// <summary>
    /// The version of the <see cref="AddItemRuleFlagsPlugIn"/>.
    /// </summary>
    AddItemRuleFlags = 116,

    /// <summary>
    /// The version of the <see cref="AddDarkHorseCanFlyPlugIn"/>.
    /// </summary>
    AddDarkHorseCanFly = 117,

    /// <summary>
    /// The version of the <see cref="AddRaklionEventUpdatePlugIn"/>.
    /// </summary>
    AddRaklionEvent = 118,

    /// <summary>
    /// The version of the <see cref="AddSelupanFallSkillUpdatePlugIn"/>.
    /// </summary>
    AddSelupanFallSkill = 120,

    /// <summary>
    /// The version of the <see cref="AddLostMapsToLumenStorePlugIn"/>.
    /// </summary>
    AddLostMapsToLumenStore = 121,
    AddPremiumBuffs = 122,
    AddKingMaces = 123,
    KingMaceRequirements = 124,
    RenameRoyalMace = 125,
    LorenciaMarketFountain = 126,
    AddFruitDrops = 127,
    CrustRespawnDelay = 128,
    LowerFruitDropChance = 129,
    AncientTierBoxes = 130,
    TierOneAncientStats = 131,
    TierTwoAncientStats = 132,
    ArgoSpiritTierTwo = 133,

    /// <summary>
    /// Adds ribbon boxes to Lumen's shop.
    /// </summary>
    RibbonBoxShop = 134,

    /// <summary>
    /// Configures the approved ribbon box contents.
    /// </summary>
    RibbonBoxRewards = 135,
    PetsAndQuestItemsNotDroppable = 136,

    /// <summary>
    /// Corrects ribbon opening odds and Blood Castle completion payouts.
    /// </summary>
    RibbonOpeningOddsAndBloodCastle = 137,

    /// <summary>
    /// Configures the reviewed Devil Square Zen and EXP completion rewards.
    /// </summary>
    DevilSquareCompletionRewards = 138,

    /// <summary>
    /// Applies the final Devil Square EXP table and removes completion item rewards.
    /// </summary>
    DevilSquareZenAndExperienceOnly = 139,

    /// <summary>
    /// Sets DS seven completion EXP to 60, 55, 50 and 45 million.
    /// </summary>
    DevilSquareSevenExperience = 140,

    /// <summary>
    /// Adds configurable reusable BC, DS and Kalima tickets and Lumen test listings.
    /// </summary>
    ReusableEventTickets = 141,

    /// <summary>
    /// Installs single-branch Play-Box drops and Noria reward exchanges.
    /// </summary>
    CherryBlossomRewards = 142,

    /// <summary>
    /// Installs the reviewed ordinary bonus and Star progression.
    /// </summary>
    BonusProgression = 143,

    /// <summary>
    /// The version of the <see cref="AddCrywolfEventUpdatePlugIn"/>.
    /// </summary>
    AddCrywolfEvent = 144,

    /// <summary>
    /// Balances fixed Blood Castle experience and restores missing Ribbon payouts.
    /// </summary>
    BloodCastleRewardBalance = 145,

    /// <summary>
    /// Adds missing bonus test stock and empties Red/Blue Chocolate rewards.
    /// </summary>
    ChocolateBonusStock = 146,

    /// <summary>
    /// Arranges Lumen's bonus stock into horizontal progression rows.
    /// </summary>
    LorenciaShopLayout = 147,

    /// <summary>
    /// Installs ordinary Chocolate endgame rewards and disables socket functionality safely.
    /// </summary>
    ChocolateEndgame = 148,

    /// <summary>
    /// Rebuilds only Kundun +1 through +5 as pre-Pink Excellent equipment.
    /// </summary>
    KundunProgression = 149,

    /// <summary>
    /// Gives each leaf exchange six equal outcomes with reviewed Kundun box rewards.
    /// </summary>
    CherryExchangeRevision = 150,

    /// <summary>
    /// Uses absolute monster bonus chances, early Silver and fruit-free Heaven rewards.
    /// </summary>
    AbsoluteBonusProgression = 151,

    /// <summary>
    /// Sets the attack speed of the Divine Archangel weapons and the Absolute Scepter to 50.
    /// </summary>
    ArchangelWeaponSpeed = 152,

    /// <summary>
    /// Installs weighted Red pets and the Golden Silver/Luck split.
    /// </summary>
    CherryWeightedExchanges = 153,

    /// <summary>
    /// Removes duplicate class-route contributions from global equipment reward weights.
    /// </summary>
    UniqueRewardWeights = 154,

    /// <summary>
    /// Scales equipment categories toward armor without changing normalized internal weights.
    /// </summary>
    RewardCategoryRatios = 155,

    /// <summary>
    /// Installs the approved Chaos Castle Ancient box rewards on both worlds.
    /// </summary>
    ChaosCastleBoxRewards = 156,

    /// <summary>
    /// Restores Scroll of Flame's original 1.5-tile target radius.
    /// </summary>
    FlameAreaRadius = 157,

    /// <summary>Matches ordinary bonus drops across worlds without changing EXP or player storage.</summary>
    WorldGameplayParity = 158,

    /// <summary>
    /// Guarantees Scroll of Flame one hit attempt per target before distance falloff applies.
    /// </summary>
    FlameMinimumHit = 159,

    /// <summary>
    /// Enlarges Scroll of Flame's target area and guarantees both attack rounds.
    /// </summary>
    FlameRangeAndCadence = 160,

    /// <summary>Installs the approved shared item upgrade probabilities and Luck bonus.</summary>
    ChaosItemUpgradeRates = 161,

    /// <summary>
    /// Moves Wandering Merchant Zyro's Lorencia spawn point.
    /// </summary>
    ZyroLorenciaSpot = 162,

    /// <summary>
    /// Enables the single-word stat commands, narrows Scroll of Flame to a 1-tile radius and limits Loch's Feather to Dark Phoenix.
    /// </summary>
    ReportedFixes = 163,

    /// <summary>
    /// Sets Scroll of Flame to a 1.5-tile target radius.
    /// </summary>
    FlameRadiusOnePointFive = 164,

    /// <summary>
    /// Removes jewels, boxes and other valuables from every merchant store.
    /// </summary>
    RemoveShopValuables = 165,

    /// <summary>
    /// Adds the Arena Warrior monsters 1100-1110 (definitions only).
    /// </summary>
    AddArenaWarriorMonsters = 166,

    /// <summary>
    /// Adds the Invisible set (Helm, Armor, Pants, Gloves and Boots number 74).
    /// </summary>
    AddInvisibleSet = 167,

    /// <summary>
    /// Sets the duration of the Elf Soldier buff to 2 hours 30 minutes.
    /// </summary>
    ElfSoldierBuffDuration = 168,

    /// <summary>
    /// Sets the approved opening chances of the small monster bonuses and Box of Heaven.
    /// </summary>
    BonusOpeningRedistribution = 169,

    /// <summary>
    /// Makes the small bonuses drop by monster level on every map.
    /// </summary>
    BonusLevelSources = 170,

    /// <summary>
    /// Sets the dropped item duration to 30 seconds and scales the monsters of server 1 (+50% attack rate, +20% health).
    /// </summary>
    InfernoMonsterScalingAndDropTime = 171,

    /// <summary>
    /// Lets potions stack to 50 and limits shop potions to level +0 in amounts of 1, 10 and 25.
    /// </summary>
    ShopPotionStacks = 172,

    /// <summary>
    /// Raises the monster attack rate increase of server 1 (internal id 0) to 150%.
    /// </summary>
    InfernoAttackRate150 = 173,

    /// <summary>
    /// Makes the items of the class quests much rarer.
    /// </summary>
    QuestItemDropRates = 174,

    /// <summary>
    /// The x5 server gets its own monster scaling, common drop chances halved, no excellent rings or pendants from drops.
    /// </summary>
    MonsterBalance = 175,

    /// <summary>
    /// Lays the potions of all shops out in aligned rows (one column per potion type; 1, 10 and 25 pieces).
    /// </summary>
    ShopPotionLayout = 176,

    /// <summary>
    /// The Imp (Satan), the Demon and the wings of the 1st, 2nd and 3rd class take health from the wearer with every hit.
    /// </summary>
    HealthLossPerHit = 177,

    /// <summary>
    /// Lumen the Barmaid (Lorencia bar) sells the Invisible set and the Mace of King.
    /// </summary>
        LorenciaBarCustomItems = 178,

    /// <summary>
    /// The fruit costs of the resets (Jewel Bank) become fixed amounts per reset range: 25, 50, 75, 100 and 150.
    /// </summary>
    ResetFruitTiers = 179,

    /// <summary>
    /// Boosts the Golden monsters on server 1 (internal id 0): defense, attack rate, defense rate and health x10, damage x2.
    /// </summary>
    InfernoGoldenMonsters = 180,

    /// <summary>
    /// Adds the dark skeletons (Dark Skeleton 1111, Dark Reaper 1112) and one of each in Devias (221/81 and 222/85).
    /// </summary>
    AddDarkSkeletonMonsters = 181,

    /// <summary>
    /// The dark skeletons drop one box per kill: Box of Heaven 90%, Pink (Dark Skeleton) or Blue (Dark Reaper) Chocolate Box 10%.
    /// </summary>
    AddDarkSkeletonDrops = 182,

    /// <summary>
    /// The dark skeletons get new values (Dark Skeleton 25 000 health; Dark Reaper 50 000 health, 300 damage/defense,
    /// 1000 rates) and new drops: Box of Heaven 45%, Firecracker (Dark Skeleton) or Star of the Sacred Birth
    /// (Dark Reaper) 45%, Pink or Blue Chocolate Box 10%.
    /// </summary>
    ChangeDarkSkeletonValues = 183,

    /// <summary>
    /// Adds the Dark Mage (1113, Skull Staff, Flame) with its drops and one in Devias (223/83).
    /// </summary>
    AddDarkMage = 184,

    /// <summary>
    /// The Dark Skeleton invasion also runs on game server 1 (Ember 5x), with monsters at half strength there.
    /// </summary>
    DarkInvasionBothServers = 185,

    /// <summary>
    /// The Dark Reaper (1112) hits once every 5 seconds instead of every 2 seconds.
    /// </summary>
    ChangeDarkReaperAttackDelay = 186,

    /// <summary>
    /// The version of the <see cref="AddFallenGuardsPlugIn"/>.
    /// </summary>
    AddFallenGuards = 187,

    /// <summary>
    /// The version of the <see cref="FixFallenGuardsSpawnMapPlugIn"/>.
    /// </summary>
    FixFallenGuardsSpawnMap = 188,

    /// <summary>
    /// The version of the <see cref="RemoveFallenGuardsPlugIn"/>.
    /// </summary>
    RemoveFallenGuards = 189,

    /// <summary>
    /// The version of the <see cref="AddFallenAngelsPlugIn"/>.
    /// </summary>
    AddFallenAngels = 190,

    /// <summary>
    /// Retired: the plug-in which added the Blood Castle angel test monsters was deleted, see <see cref="RemoveBloodCastleAngelsPlugIn"/>.
    /// The number stays reserved because databases have it recorded as installed.
    /// </summary>
    AddBloodCastleAngels = 191,

    /// <summary>
    /// The version of the <see cref="SlowFallenAngelAttacksPlugIn"/>.
    /// </summary>
    SlowFallenAngelAttacks = 192,

    /// <summary>
    /// The version of the <see cref="FallenWizardPowerWavePlugIn"/>.
    /// </summary>
    FallenWizardPowerWave = 193,

    /// <summary>
    /// The version of the <see cref="FallenWizardEnergyBallPlugIn"/>.
    /// </summary>
    FallenWizardEnergyBall = 194,

    /// <summary>
    /// The version of the <see cref="RemoveBloodCastleAngelsPlugIn"/>.
    /// </summary>
    RemoveBloodCastleAngels = 195,

    /// <summary>
    /// Moves the Brass armor set from the Silver Medal to the Gold Medal rewards and adds the Bronze set to the Silver Medal.
    /// </summary>
    MoveBrassToGoldMedal = 196,

    /// <summary>
    /// The version of the <see cref="IcarusPhoenixFeatherOnlyPlugIn"/>.
    /// </summary>
    IcarusPhoenixFeatherOnly = 197,

    /// <summary>
    /// The version of the <see cref="RestoreIcarusDarkPhoenixPlugIn"/>.
    /// </summary>
    RestoreIcarusDarkPhoenix = 198,

    /// <summary>
    /// The version of the <see cref="AddAzurePhoenixPlugIn"/>.
    /// </summary>
    AddAzurePhoenix = 199,

    /// <summary>
    /// The version of the <see cref="AzurePhoenixMessagesUpdatePlugIn"/>.
    /// </summary>
    AzurePhoenixMessages = 200,

    /// <summary>
    /// The version of the <see cref="AddSeaWormUpdatePlugIn"/>.
    /// </summary>
    AddSeaWorm = 201,

    /// <summary>
    /// The version of the <see cref="AddGhostAndPouchUpdatePlugIn"/>.
    /// </summary>
    AddGhostAndPouch = 202,

    /// <summary>
    /// The version of the <see cref="CherryPlayBoxUpdatePlugIn"/>.
    /// </summary>
    CherryPlayBox = 203,

    /// <summary>
    /// The version of the <see cref="DoppelgangerChestRewardsUpdatePlugIn"/>.
    /// </summary>
    DoppelgangerChestRewards = 204,

    /// <summary>
    /// The version of the <see cref="AddImperialGuardianDataUpdatePlugIn"/>.
    /// In the original OpenMU it's version 121, which is taken here. Numbers 201 to 204 are taken by other updates and open pull requests.
    /// </summary>
    AddImperialGuardianData = 205,

    /// <summary>
    /// The version of the <see cref="AddIllusionTempleDataUpdatePlugIn"/>.
    /// </summary>
    AddIllusionTempleData = 206,

    /// <summary>
    /// The version of the <see cref="CastleSiegePerServerUpdatePlugIn"/>.
    /// </summary>
    CastleSiegePerServer = 207,

    /// <summary>
    /// The version of the <see cref="RemoveDeviasTestSpawnsPlugIn"/>.
    /// </summary>
    RemoveDeviasTestSpawns = 208,

    /// <summary>
    /// The version of the <see cref="RolandQuestMasterUpdatePlugIn"/>.
    /// </summary>
    RolandQuestMaster = 209,

    /// <summary>
    /// The version of the <see cref="QuestChapterOneUpdatePlugIn"/>.
    /// </summary>
    QuestChapterOne = 211,

    /// <summary>
    /// The version of the <see cref="ElfSoldierQuestsRemovedUpdatePlugIn"/>.
    /// </summary>
    ElfSoldierQuestsRemoved = 212,

    /// <summary>
    /// The version of the <see cref="DeviasYetiSpawnsUpdatePlugIn"/>.
    /// </summary>
    DeviasYetiSpawns = 213,

    /// <summary>
    /// The version of the <see cref="OriginalMonsterSpawnsUpdatePlugIn"/>.
    /// </summary>
    OriginalMonsterSpawns = 214,

    /// <summary>
    /// The version of the <see cref="AddWhiteRabbitUpdatePlugIn"/>.
    /// </summary>
    AddWhiteRabbit = 215,

    /// <summary>
    /// The version of the <see cref="WhiteRabbitBothServersUpdatePlugIn"/>.
    /// </summary>
    WhiteRabbitBothServers = 216,

    /// <summary>
    /// The version of the <see cref="AddDeathKingUpdatePlugIn"/>.
    /// </summary>
    AddDeathKing = 217,

    /// <summary>
    /// The version of the <see cref="IcarusPhoenixBothServersUpdatePlugIn"/>.
    /// </summary>
    IcarusPhoenixBothServers = 218,

    /// <summary>
    /// The version of the <see cref="HuntingSpotsUpdatePlugIn"/>.
    /// </summary>
    HuntingSpots = 219,

    /// <summary>
    /// The version of the <see cref="AddDivineClawsUpdatePlugIn"/>.
    /// </summary>
    AddDivineClaws = 220,

    /// <summary>
    /// The version of the <see cref="DivineClawsSpeedUpdatePlugIn"/>.
    /// </summary>
    DivineClawsSpeed = 221,

    /// <summary>
    /// The version of the <see cref="AddBlessedArchangelWeaponsUpdatePlugIn"/>.
    /// </summary>
    AddBlessedArchangelWeapons = 222,

    /// <summary>
    /// The version of the <see cref="AddPreviewShieldsUpdatePlugIn"/>.
    /// </summary>
    AddPreviewShields = 223,

    /// <summary>
    /// The version of the <see cref="RebalanceArchangelWeaponsUpdatePlugIn"/>.
    /// </summary>
    RebalanceArchangelWeapons = 224,

    /// <summary>
    /// The version of the <see cref="BarShopExpansionUpdatePlugIn"/>.
    /// </summary>
    BarShopExpansion = 225,

    /// <summary>
    /// The version of the <see cref="BattleSetsUpdatePlugIn"/>.
    /// </summary>
    BattleSets = 226,

    /// <summary>
    /// The version of the <see cref="StoryChainUpdatePlugIn"/>.
    /// </summary>
    StoryChain = 227,

    /// <summary>
    /// The version of the <see cref="BattleSetTestShopUpdatePlugIn"/>.
    /// </summary>
    BattleSetTestShop = 228,

    /// <summary>
    /// The version of the <see cref="LandOfTrialsBoloReworkUpdatePlugIn"/>.
    /// </summary>
    LandOfTrialsBoloReworkSeason6 = 229,

    /// <summary>
    /// The version of the <see cref="SilverMedalLevelsUpdatePlugIn"/>.
    /// </summary>
    SilverMedalLevels = 230,

    /// <summary>
    /// The version of the <see cref="GoldenDragonMessagesUpdatePlugIn"/>.
    /// </summary>
    GoldenDragonMessages = 231,

    /// <summary>
    /// The version of the <see cref="DungeonHellSpidersUpdatePlugIn"/>.
    /// </summary>
    DungeonHellSpiders = 232,

    /// <summary>
    /// The version of the <see cref="DungeonSkeletonsUpdatePlugIn"/>.
    /// </summary>
    DungeonSkeletons = 233,

    /// <summary>
    /// The version of the <see cref="JewelDropRateUpdatePlugIn"/>.
    /// </summary>
    JewelDropRate = 234,

    /// <summary>
    /// The version of the <see cref="SkeletonNamesHealthAndElfBuffUpdatePlugIn"/>.
    /// </summary>
    SkeletonNamesHealthAndElfBuff = 235,

    /// <summary>
    /// The version of the <see cref="PetAndSealBalanceUpdatePlugIn"/>.
    /// </summary>
    PetAndSealBalance = 236,

    /// <summary>
    /// The version of the <see cref="EventGoblinPointsUpdatePlugIn"/>.
    /// </summary>
    EventGoblinPoints = 238,

    /// <summary>
    /// The version of the <see cref="LevelAfterResetUpdatePlugIn"/>.
    /// </summary>
    LevelAfterReset = 239, // 236 to 238 are used by open work

    /// <summary>
    /// The version of the <see cref="JewelDropLoweredUpdatePlugIn"/>.
    /// </summary>
    JewelDropLowered = 240,

    /// <summary>
    /// The version of the <see cref="ScrollOfEmperorDropUpdatePlugIn"/>.
    /// </summary>
    ScrollOfEmperorDrop = 241,

    /// <summary>
    /// The version of the <see cref="ClassQuestDropsUpdatePlugIn"/>.
    /// </summary>
    ClassQuestDrops = 242,

    /// <summary>
    /// The version of the <see cref="StoryChapters3To5UpdatePlugIn"/>.
    /// </summary>
    StoryChapters3To5 = 243,

    /// <summary>
    /// The version of the <see cref="GoldenInvasionRewardsUpdatePlugIn"/>.
    /// </summary>
    GoldenInvasionRewards = 244,

    /// <summary>
    /// The version of the <see cref="InfernoHealthAndSeaWormUpdatePlugIn"/>.
    /// </summary>
    InfernoHealthAndSeaWorm = 245,

    /// <summary>
    /// The version of the <see cref="LifeOptionAndSoulRateUpdatePlugIn"/>.
    /// </summary>
    LifeOptionAndSoulRate = 246,

    /// <summary>
    /// The version of the <see cref="SpotSpacingUpdatePlugIn"/>.
    /// </summary>
    SpotSpacing = 247,

    /// <summary>
    /// The version of the <see cref="XShopBalanceUpdatePlugIn"/>.
    /// </summary>
    XShopBalance = 248,

    /// <summary>
    /// The version of the <see cref="StoryRepeatHuntsUpdatePlugIn"/>.
    /// </summary>
    StoryRepeatHunts = 249,

    /// <summary>
    /// The version of the <see cref="SellFruitsUpdatePlugIn"/>.
    /// </summary>
    SellFruits = 250,
}
