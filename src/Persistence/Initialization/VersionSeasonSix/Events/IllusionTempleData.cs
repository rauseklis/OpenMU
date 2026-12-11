// <copyright file="IllusionTempleData.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Events;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Attributes;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Skills;

/// <summary>
/// The data of the illusion temple event, which a new database and the update of an existing database
/// (see <see cref="Updates.AddIllusionTempleDataUpdatePlugIn"/>) both need. Every method only adds what is
/// still missing, so it can run on any database.
/// Ported from MUnique/OpenMU (#974 and its fixes up to 2026-11-27).
/// </summary>
internal static class IllusionTempleData
{
    /// <summary>
    /// The chance with which a ticket part (Old Scroll, Illusion Sorcerer Covenant) drops: 0.2%.
    /// </summary>
    internal const double TicketPartDropChance = 0.002;

    /// <summary>
    /// The number of the Illusion Sorcerer NPC, which opens the illusion temple dialog.
    /// </summary>
    internal const short EntranceNpcNumber = 405;

    /// <summary>
    /// The item group of the sacred relic ("Cursed Castle Water").
    /// </summary>
    internal const byte RelicItemGroup = 14;

    /// <summary>
    /// The item number of the sacred relic ("Cursed Castle Water").
    /// </summary>
    internal const short RelicItemNumber = 64;

    /// <summary>
    /// The "Illusion Sorc. Spirit" monsters (386-403) which roam the arena of the six temples - killing them
    /// grants skill points for the event's special skills. Each temple uses three increasingly stronger variants.
    /// </summary>
    private static readonly (short Number, int Level, int Hp, int MinDmg, int MaxDmg, int Defense, int AttackRate, int DefenseRate, byte AttackRange, short ViewRange, int MoveDelayMs, int AttackDelayMs)[] ArenaMonsterStats =
    {
        (386, 65, 7150, 195, 245, 150, 340, 98, 4, 4, 800, 1600),
        (387, 65, 7150, 215, 265, 170, 380, 110, 4, 4, 800, 1600),
        (388, 67, 7370, 235, 285, 190, 440, 130, 1, 6, 1600, 2000),
        (389, 70, 8680, 280, 330, 210, 500, 150, 4, 4, 800, 1600),
        (390, 70, 8680, 300, 350, 230, 560, 170, 4, 4, 800, 1600),
        (391, 72, 8928, 320, 370, 250, 640, 200, 1, 6, 1600, 2000),
        (392, 75, 15000, 375, 395, 280, 460, 150, 4, 4, 800, 1600),
        (393, 75, 15000, 395, 415, 300, 520, 160, 4, 4, 800, 1600),
        (394, 77, 15400, 415, 435, 320, 580, 195, 1, 6, 1600, 2000),
        (395, 80, 19200, 480, 500, 360, 660, 230, 4, 4, 800, 1600),
        (396, 80, 19200, 500, 520, 380, 720, 260, 4, 4, 800, 1600),
        (397, 82, 19680, 520, 540, 400, 840, 280, 1, 6, 1600, 2000),
        (398, 85, 25500, 595, 615, 450, 760, 275, 4, 4, 800, 1600),
        (399, 85, 25500, 615, 635, 470, 820, 303, 4, 4, 800, 1600),
        (400, 87, 26100, 635, 655, 490, 900, 335, 1, 6, 1600, 2000),
        (401, 112, 36000, 720, 740, 550, 1015, 405, 4, 4, 800, 1600),
        (402, 112, 36000, 740, 760, 570, 1080, 440, 4, 4, 800, 1600),
        (403, 114, 36800, 760, 780, 590, 1190, 485, 1, 6, 1600, 2000),
    };

    /// <summary>
    /// Adds the arena monster definitions (386 to 403) which don't exist yet.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void AddArenaMonsters(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var spirit in ArenaMonsterStats)
        {
            if (gameConfiguration.Monsters.Any(monster => monster.Number == spirit.Number))
            {
                continue;
            }

            var def = context.CreateNew<MonsterDefinition>();
            def.Number = spirit.Number;
            def.Designation = "Illusion Sorc. Spirit";
            def.MoveRange = 3;
            def.AttackRange = spirit.AttackRange;
            def.ViewRange = spirit.ViewRange;
            def.MoveDelay = TimeSpan.FromMilliseconds(spirit.MoveDelayMs);
            def.AttackDelay = TimeSpan.FromMilliseconds(spirit.AttackDelayMs);
            def.RespawnDelay = TimeSpan.FromSeconds(10);
            def.Attribute = 2;
            def.NumberOfMaximumItemDrops = 1;
            var attributes = new Dictionary<AttributeDefinition, float>
            {
                { Stats.Level, spirit.Level },
                { Stats.MaximumHealth, spirit.Hp },
                { Stats.MinimumPhysBaseDmg, spirit.MinDmg },
                { Stats.MaximumPhysBaseDmg, spirit.MaxDmg },
                { Stats.DefenseBase, spirit.Defense },
                { Stats.AttackRatePvm, spirit.AttackRate },
                { Stats.DefenseRatePvm, spirit.DefenseRate },
            };
            def.AddAttributes(attributes, context, gameConfiguration);
            gameConfiguration.Monsters.Add(def);
            def.SetGuid(def.Number);
        }
    }

    /// <summary>
    /// Adds the sacred relic item ("Cursed Castle Water", 14/64), if it doesn't exist yet.
    /// The event looks it up by its group and number.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void AddRelicItem(IContext context, GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.Items.Any(item => item.Group == RelicItemGroup && item.Number == RelicItemNumber))
        {
            return;
        }

        var relic = context.CreateNew<ItemDefinition>();
        gameConfiguration.Items.Add(relic);
        relic.Group = RelicItemGroup;
        relic.Number = RelicItemNumber;
        relic.Name = "Cursed Castle Water";
        relic.Width = 1;
        relic.Height = 1;
        relic.Durability = 1;
        relic.DropsFromMonsters = false;
        relic.SetGuid(relic.Group, relic.Number);
    }

    /// <summary>
    /// Adds the two magic effects of the event's special skills (210 - Order of Protection and 211 - Restraint),
    /// if they don't exist yet. The other two special skills (212 - Tracking and 213 - Weaken) act instantly.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void AddSpecialSkillEffects(IContext context, GameConfiguration gameConfiguration)
    {
        if (!gameConfiguration.MagicEffects.Any(effect => effect.Number == (short)MagicEffectNumber.IllusionTempleProtection))
        {
            var protection = context.CreateNew<MagicEffectDefinition>();
            gameConfiguration.MagicEffects.Add(protection);
            protection.Number = (short)MagicEffectNumber.IllusionTempleProtection;
            protection.Name = "Order of Protection";
            protection.InformObservers = true;
            protection.StopByDeath = true;
            protection.Duration = context.CreateNew<PowerUpDefinitionValue>();
            protection.Duration.ConstantValue!.Value = 15; // 15 seconds

            var protectionPowerUp = context.CreateNew<PowerUpDefinition>();
            protection.PowerUpDefinitions.Add(protectionPowerUp);
            protectionPowerUp.TargetAttribute = Stats.DamageReceiveDecrement.GetPersistent(gameConfiguration);
            protectionPowerUp.Boost = context.CreateNew<PowerUpDefinitionValue>();
            protectionPowerUp.Boost.ConstantValue.Value = 0.50f; // 50 % damage reduction
            protectionPowerUp.Boost.ConstantValue.AggregateType = AggregateType.Multiplicate;
        }

        if (!gameConfiguration.MagicEffects.Any(effect => effect.Number == (short)MagicEffectNumber.IllusionTempleRestraint))
        {
            var restraint = context.CreateNew<MagicEffectDefinition>();
            gameConfiguration.MagicEffects.Add(restraint);
            restraint.Number = (short)MagicEffectNumber.IllusionTempleRestraint;
            restraint.Name = "Restraint";
            restraint.InformObservers = true;
            restraint.StopByDeath = true;
            restraint.Duration = context.CreateNew<PowerUpDefinitionValue>();
            restraint.Duration.ConstantValue!.Value = 15; // 15 seconds

            var restraintPowerUp = context.CreateNew<PowerUpDefinition>();
            restraint.PowerUpDefinitions.Add(restraintPowerUp);
            restraintPowerUp.TargetAttribute = Stats.IsFrozen.GetPersistent(gameConfiguration);
            restraintPowerUp.Boost = context.CreateNew<PowerUpDefinitionValue>();
            restraintPowerUp.Boost.ConstantValue.Value = 1;
        }
    }

    /// <summary>
    /// Sets the drop chance of the ticket parts (Old Scroll 13/49 and Illusion Sorcerer Covenant 13/50) to
    /// <see cref="TicketPartDropChance"/>.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void SetTicketPartDropChance(GameConfiguration gameConfiguration)
    {
        foreach (var group in gameConfiguration.DropItemGroups.Where(IsTicketPartGroup))
        {
            group.Chance = TicketPartDropChance;
        }
    }

    /// <summary>
    /// Lets the Illusion Sorcerer open the illusion temple dialog.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void ConfigureEntranceNpc(GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.Monsters.FirstOrDefault(monster => monster.Number == EntranceNpcNumber) is { } sorcerer)
        {
            sorcerer.NpcWindow = NpcWindow.IllusionTemple;
        }
    }

    /// <summary>
    /// Determines whether the drop item group is one of the ticket part groups, which only contain the Old Scroll
    /// or the Illusion Sorcerer Covenant.
    /// </summary>
    /// <param name="group">The drop item group.</param>
    /// <returns><c>true</c>, if it's a ticket part group.</returns>
    internal static bool IsTicketPartGroup(DropItemGroup group)
        => group.PossibleItems.Count > 0
           && group.PossibleItems.All(item => item.Group == 13 && item.Number is 49 or 50);
}
