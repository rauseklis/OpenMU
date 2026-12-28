// <copyright file="LandOfTrials.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Skills;

/// <summary>
/// The initialization for the Land of Trials map.
/// </summary>
internal class LandOfTrials : BaseMapInitializer
{
    /// <summary>
    /// The Number of the Map.
    /// </summary>
    internal const byte Number = 31;

    /// <summary>
    /// The Name of the Map.
    /// </summary>
    internal const string Name = "Land_of_Trials";

    /// <summary>
    /// Initializes a new instance of the <see cref="LandOfTrials"/> class.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    public LandOfTrials(IContext context, GameConfiguration gameConfiguration)
        : base(context, gameConfiguration)
    {
    }

    /// <inheritdoc/>
    protected override byte MapNumber => Number;

    /// <inheritdoc/>
    protected override string MapName => Name;

    /// <inheritdoc/>
    protected override IEnumerable<MonsterSpawnArea> CreateMonsterSpawns()
    {
        // Single-point monsters (reduced to ~50% of the original count per kind):
        yield return this.CreateMonsterSpawn(100, this.NpcDictionary[290], 069, 103); // Lizard Warrior
        yield return this.CreateMonsterSpawn(101, this.NpcDictionary[290], 077, 102); // Lizard Warrior
        yield return this.CreateMonsterSpawn(102, this.NpcDictionary[290], 067, 085); // Lizard Warrior
        yield return this.CreateMonsterSpawn(103, this.NpcDictionary[290], 069, 075); // Lizard Warrior
        yield return this.CreateMonsterSpawn(104, this.NpcDictionary[290], 070, 065); // Lizard Warrior
        yield return this.CreateMonsterSpawn(105, this.NpcDictionary[290], 233, 036); // Lizard Warrior
        yield return this.CreateMonsterSpawn(106, this.NpcDictionary[290], 228, 109); // Lizard Warrior
        yield return this.CreateMonsterSpawn(107, this.NpcDictionary[290], 212, 022); // Lizard Warrior
        yield return this.CreateMonsterSpawn(108, this.NpcDictionary[290], 204, 061); // Lizard Warrior
        yield return this.CreateMonsterSpawn(109, this.NpcDictionary[290], 209, 067); // Lizard Warrior
        yield return this.CreateMonsterSpawn(110, this.NpcDictionary[290], 218, 065); // Lizard Warrior
        yield return this.CreateMonsterSpawn(111, this.NpcDictionary[290], 234, 075); // Lizard Warrior
        yield return this.CreateMonsterSpawn(112, this.NpcDictionary[290], 234, 066); // Lizard Warrior
        yield return this.CreateMonsterSpawn(113, this.NpcDictionary[290], 234, 055); // Lizard Warrior
        yield return this.CreateMonsterSpawn(114, this.NpcDictionary[290], 231, 095); // Lizard Warrior
        yield return this.CreateMonsterSpawn(115, this.NpcDictionary[290], 222, 087); // Lizard Warrior
        yield return this.CreateMonsterSpawn(116, this.NpcDictionary[290], 226, 063); // Lizard Warrior
        yield return this.CreateMonsterSpawn(117, this.NpcDictionary[290], 214, 053); // Lizard Warrior
        yield return this.CreateMonsterSpawn(118, this.NpcDictionary[290], 223, 039); // Lizard Warrior
        yield return this.CreateMonsterSpawn(119, this.NpcDictionary[290], 191, 021); // Lizard Warrior
        yield return this.CreateMonsterSpawn(120, this.NpcDictionary[290], 050, 060); // Lizard Warrior

        yield return this.CreateMonsterSpawn(200, this.NpcDictionary[291], 105, 190); // Fire Golem
        yield return this.CreateMonsterSpawn(201, this.NpcDictionary[291], 088, 183); // Fire Golem
        yield return this.CreateMonsterSpawn(202, this.NpcDictionary[291], 225, 141); // Fire Golem
        yield return this.CreateMonsterSpawn(203, this.NpcDictionary[291], 064, 213); // Fire Golem
        yield return this.CreateMonsterSpawn(204, this.NpcDictionary[291], 048, 207); // Fire Golem
        yield return this.CreateMonsterSpawn(205, this.NpcDictionary[291], 018, 173); // Fire Golem
        yield return this.CreateMonsterSpawn(206, this.NpcDictionary[291], 038, 172); // Fire Golem
        yield return this.CreateMonsterSpawn(207, this.NpcDictionary[291], 028, 185); // Fire Golem
        yield return this.CreateMonsterSpawn(208, this.NpcDictionary[291], 031, 209); // Fire Golem
        yield return this.CreateMonsterSpawn(209, this.NpcDictionary[291], 040, 231); // Fire Golem
        yield return this.CreateMonsterSpawn(210, this.NpcDictionary[291], 056, 227); // Fire Golem
        yield return this.CreateMonsterSpawn(211, this.NpcDictionary[291], 081, 221); // Fire Golem
        yield return this.CreateMonsterSpawn(212, this.NpcDictionary[291], 080, 234); // Fire Golem
        yield return this.CreateMonsterSpawn(213, this.NpcDictionary[291], 138, 173); // Fire Golem
        yield return this.CreateMonsterSpawn(214, this.NpcDictionary[291], 134, 229); // Fire Golem

        yield return this.CreateMonsterSpawn(300, this.NpcDictionary[292], 098, 175); // Queen Bee
        yield return this.CreateMonsterSpawn(301, this.NpcDictionary[292], 224, 147); // Queen Bee
        yield return this.CreateMonsterSpawn(302, this.NpcDictionary[292], 037, 222); // Queen Bee
        yield return this.CreateMonsterSpawn(303, this.NpcDictionary[292], 048, 221); // Queen Bee
        yield return this.CreateMonsterSpawn(304, this.NpcDictionary[292], 072, 232); // Queen Bee
        yield return this.CreateMonsterSpawn(305, this.NpcDictionary[292], 075, 204); // Queen Bee
        yield return this.CreateMonsterSpawn(306, this.NpcDictionary[292], 027, 174); // Queen Bee
        yield return this.CreateMonsterSpawn(307, this.NpcDictionary[292], 041, 185); // Queen Bee
        yield return this.CreateMonsterSpawn(308, this.NpcDictionary[292], 071, 194); // Queen Bee
        yield return this.CreateMonsterSpawn(309, this.NpcDictionary[292], 092, 225); // Queen Bee
        yield return this.CreateMonsterSpawn(310, this.NpcDictionary[292], 097, 200); // Queen Bee
        yield return this.CreateMonsterSpawn(311, this.NpcDictionary[292], 187, 159); // Queen Bee
        yield return this.CreateMonsterSpawn(312, this.NpcDictionary[292], 229, 227); // Queen Bee
        yield return this.CreateMonsterSpawn(313, this.NpcDictionary[292], 182, 177); // Queen Bee
        yield return this.CreateMonsterSpawn(314, this.NpcDictionary[292], 191, 182); // Queen Bee
        yield return this.CreateMonsterSpawn(315, this.NpcDictionary[292], 196, 173); // Queen Bee
        yield return this.CreateMonsterSpawn(316, this.NpcDictionary[292], 198, 151); // Queen Bee
        yield return this.CreateMonsterSpawn(317, this.NpcDictionary[292], 183, 140); // Queen Bee
        yield return this.CreateMonsterSpawn(318, this.NpcDictionary[292], 175, 127); // Queen Bee
        yield return this.CreateMonsterSpawn(319, this.NpcDictionary[292], 191, 120); // Queen Bee

        yield return this.CreateMonsterSpawn(400, this.NpcDictionary[293], 225, 132); // Poison Golem
        yield return this.CreateMonsterSpawn(401, this.NpcDictionary[293], 224, 124); // Poison Golem
        yield return this.CreateMonsterSpawn(402, this.NpcDictionary[293], 218, 110); // Poison Golem
        yield return this.CreateMonsterSpawn(403, this.NpcDictionary[293], 219, 119); // Poison Golem
        yield return this.CreateMonsterSpawn(404, this.NpcDictionary[293], 227, 116); // Poison Golem
        yield return this.CreateMonsterSpawn(405, this.NpcDictionary[293], 230, 102); // Poison Golem
        yield return this.CreateMonsterSpawn(406, this.NpcDictionary[293], 222, 098); // Poison Golem
        yield return this.CreateMonsterSpawn(407, this.NpcDictionary[293], 230, 086); // Poison Golem
        yield return this.CreateMonsterSpawn(408, this.NpcDictionary[293], 220, 074); // Poison Golem
        yield return this.CreateMonsterSpawn(409, this.NpcDictionary[293], 227, 077); // Poison Golem
        yield return this.CreateMonsterSpawn(410, this.NpcDictionary[293], 063, 134); // Poison Golem
        yield return this.CreateMonsterSpawn(411, this.NpcDictionary[293], 076, 140); // Poison Golem
        yield return this.CreateMonsterSpawn(412, this.NpcDictionary[293], 070, 149); // Poison Golem
        yield return this.CreateMonsterSpawn(413, this.NpcDictionary[293], 081, 150); // Poison Golem
        yield return this.CreateMonsterSpawn(414, this.NpcDictionary[293], 058, 124); // Poison Golem
        yield return this.CreateMonsterSpawn(415, this.NpcDictionary[293], 066, 120); // Poison Golem
        yield return this.CreateMonsterSpawn(416, this.NpcDictionary[293], 071, 113); // Poison Golem
        yield return this.CreateMonsterSpawn(417, this.NpcDictionary[293], 080, 111); // Poison Golem
        yield return this.CreateMonsterSpawn(418, this.NpcDictionary[293], 114, 088); // Poison Golem
        yield return this.CreateMonsterSpawn(419, this.NpcDictionary[293], 124, 088); // Poison Golem

        yield return this.CreateMonsterSpawn(500, this.NpcDictionary[294], 228, 042); // Ax Warrior
        yield return this.CreateMonsterSpawn(501, this.NpcDictionary[294], 182, 031); // Ax Warrior
        yield return this.CreateMonsterSpawn(502, this.NpcDictionary[294], 185, 015); // Ax Warrior
        yield return this.CreateMonsterSpawn(503, this.NpcDictionary[294], 193, 012); // Ax Warrior
        yield return this.CreateMonsterSpawn(504, this.NpcDictionary[294], 196, 026); // Ax Warrior
        yield return this.CreateMonsterSpawn(505, this.NpcDictionary[294], 202, 012); // Ax Warrior
        yield return this.CreateMonsterSpawn(506, this.NpcDictionary[294], 214, 014); // Ax Warrior
        yield return this.CreateMonsterSpawn(507, this.NpcDictionary[294], 202, 020); // Ax Warrior
        yield return this.CreateMonsterSpawn(508, this.NpcDictionary[294], 206, 028); // Ax Warrior
        yield return this.CreateMonsterSpawn(509, this.NpcDictionary[294], 221, 017); // Ax Warrior
        yield return this.CreateMonsterSpawn(510, this.NpcDictionary[294], 224, 025); // Ax Warrior
        yield return this.CreateMonsterSpawn(511, this.NpcDictionary[294], 228, 031); // Ax Warrior
        yield return this.CreateMonsterSpawn(512, this.NpcDictionary[294], 218, 031); // Ax Warrior
        yield return this.CreateMonsterSpawn(513, this.NpcDictionary[294], 211, 039); // Ax Warrior
        yield return this.CreateMonsterSpawn(514, this.NpcDictionary[294], 235, 045); // Ax Warrior
        yield return this.CreateMonsterSpawn(515, this.NpcDictionary[294], 223, 054); // Ax Warrior
        yield return this.CreateMonsterSpawn(516, this.NpcDictionary[294], 057, 012); // Ax Warrior
        yield return this.CreateMonsterSpawn(517, this.NpcDictionary[294], 062, 011); // Ax Warrior
        yield return this.CreateMonsterSpawn(518, this.NpcDictionary[294], 058, 019); // Ax Warrior
        yield return this.CreateMonsterSpawn(519, this.NpcDictionary[294], 067, 017); // Ax Warrior
        yield return this.CreateMonsterSpawn(520, this.NpcDictionary[294], 038, 035); // Ax Warrior
        yield return this.CreateMonsterSpawn(521, this.NpcDictionary[294], 059, 040); // Ax Warrior
        yield return this.CreateMonsterSpawn(522, this.NpcDictionary[294], 041, 041); // Ax Warrior
        yield return this.CreateMonsterSpawn(523, this.NpcDictionary[294], 050, 037); // Ax Warrior

        // New grouped camps: each monster scatters within a ~4-tile area (centre +/- 2) around the given point.
        yield return this.CreateMonsterSpawn(700, this.NpcDictionary[294], 047, 051, 048, 052, 5); // Ax Warrior camp (49,50) x5
        yield return this.CreateMonsterSpawn(701, this.NpcDictionary[294], 094, 098, 092, 096, 4); // Ax Warrior camp (96,94) x4
        yield return this.CreateMonsterSpawn(702, this.NpcDictionary[290], 094, 098, 092, 096, 1); // Lizard Warrior camp (96,94) x1
        yield return this.CreateMonsterSpawn(703, this.NpcDictionary[290], 214, 218, 022, 026, 4); // Lizard Warrior camp (216,24) x4
        yield return this.CreateMonsterSpawn(704, this.NpcDictionary[294], 214, 218, 022, 026, 1); // Ax Warrior camp (216,24) x1
        yield return this.CreateMonsterSpawn(705, this.NpcDictionary[290], 131, 135, 044, 048, 5); // Lizard Warrior camp (133,46) x5
        yield return this.CreateMonsterSpawn(706, this.NpcDictionary[293], 222, 226, 082, 086, 5); // Poison Golem camp (224,84) x5
        yield return this.CreateMonsterSpawn(707, this.NpcDictionary[293], 151, 155, 072, 076, 5); // Poison Golem camp (153,74) x5
        yield return this.CreateMonsterSpawn(708, this.NpcDictionary[292], 202, 206, 208, 212, 5); // Queen Bee camp (204,210) x5
        yield return this.CreateMonsterSpawn(709, this.NpcDictionary[292], 187, 191, 175, 179, 5); // Queen Bee camp (189,177) x5
        yield return this.CreateMonsterSpawn(710, this.NpcDictionary[292], 115, 119, 138, 142, 2); // Queen Bee camp (117,140) x2
        yield return this.CreateMonsterSpawn(711, this.NpcDictionary[293], 115, 119, 138, 142, 2); // Poison Golem camp (117,140) x2
        yield return this.CreateMonsterSpawn(712, this.NpcDictionary[291], 115, 119, 138, 142, 1); // Fire Golem camp (117,140) x1
        yield return this.CreateMonsterSpawn(713, this.NpcDictionary[292], 143, 147, 210, 214, 3); // Queen Bee camp (145,212) x3
        yield return this.CreateMonsterSpawn(714, this.NpcDictionary[291], 143, 147, 210, 214, 2); // Fire Golem camp (145,212) x2
        yield return this.CreateMonsterSpawn(715, this.NpcDictionary[292], 096, 100, 195, 199, 1); // Queen Bee camp (98,197) x1
        yield return this.CreateMonsterSpawn(716, this.NpcDictionary[291], 096, 100, 195, 199, 4); // Fire Golem camp (98,197) x4
        yield return this.CreateMonsterSpawn(717, this.NpcDictionary[291], 028, 032, 176, 180, 5); // Fire Golem camp (30,178) x5

        yield return this.CreateMonsterSpawn(600, this.NpcDictionary[295], 220, 211); // Erohim
    }

    /// <inheritdoc/>
    protected override void CreateMonsters()
    {
        {
            var monster = this.Context.CreateNew<MonsterDefinition>();
            this.GameConfiguration.Monsters.Add(monster);
            monster.Number = 290;
            monster.Designation = "Lizard Warrior";
            monster.MoveRange = 3;
            monster.AttackRange = 1;
            monster.ViewRange = 5;
            monster.MoveDelay = new TimeSpan(400 * TimeSpan.TicksPerMillisecond);
            monster.AttackDelay = new TimeSpan(1400 * TimeSpan.TicksPerMillisecond);
            monster.RespawnDelay = new TimeSpan(10 * TimeSpan.TicksPerSecond);
            monster.Attribute = 2;
            monster.NumberOfMaximumItemDrops = 1;
            var attributes = new Dictionary<AttributeDefinition, float>
            {
                { Stats.Level, 78 },
                { Stats.MaximumHealth, 15000 },
                { Stats.MinimumPhysBaseDmg, 270 },
                { Stats.MaximumPhysBaseDmg, 320 },
                { Stats.DefenseBase, 210 },
                { Stats.AttackRatePvm, 430 },
                { Stats.DefenseRatePvm, 140 },
                { Stats.PoisonResistance, 26f / 255 },
                { Stats.IceResistance, 26f / 255 },
                { Stats.LightningResistance, 26f / 255 },
                { Stats.FireResistance, 26f / 255 },
            };

            monster.AddAttributes(attributes, this.Context, this.GameConfiguration);
            monster.SetGuid(monster.Number);
        }

        {
            var monster = this.Context.CreateNew<MonsterDefinition>();
            this.GameConfiguration.Monsters.Add(monster);
            monster.Number = 291;
            monster.Designation = "Fire Golem";
            monster.MoveRange = 3;
            monster.AttackRange = 1;
            monster.ViewRange = 7;
            monster.MoveDelay = new TimeSpan(500 * TimeSpan.TicksPerMillisecond);
            monster.AttackDelay = new TimeSpan(1600 * TimeSpan.TicksPerMillisecond);
            monster.RespawnDelay = new TimeSpan(10 * TimeSpan.TicksPerSecond);
            monster.Attribute = 2;
            monster.NumberOfMaximumItemDrops = 1;
            var attributes = new Dictionary<AttributeDefinition, float>
            {
                { Stats.Level, 102 },
                { Stats.MaximumHealth, 55000 },
                { Stats.MinimumPhysBaseDmg, 560 },
                { Stats.MaximumPhysBaseDmg, 600 },
                { Stats.DefenseBase, 550 },
                { Stats.AttackRatePvm, 870 },
                { Stats.DefenseRatePvm, 310 },
                { Stats.PoisonResistance, 29f / 255 },
                { Stats.IceResistance, 29f / 255 },
                { Stats.LightningResistance, 29f / 255 },
                { Stats.FireResistance, 29f / 255 },
            };

            monster.AddAttributes(attributes, this.Context, this.GameConfiguration);
            monster.SetGuid(monster.Number);
        }

        {
            var monster = this.Context.CreateNew<MonsterDefinition>();
            this.GameConfiguration.Monsters.Add(monster);
            monster.Number = 292;
            monster.Designation = "Queen Bee";
            monster.MoveRange = 3;
            monster.AttackRange = 5;
            monster.ViewRange = 5;
            monster.MoveDelay = new TimeSpan(500 * TimeSpan.TicksPerMillisecond);
            monster.AttackDelay = new TimeSpan(2000 * TimeSpan.TicksPerMillisecond);
            monster.RespawnDelay = new TimeSpan(10 * TimeSpan.TicksPerSecond);
            monster.Attribute = 2;
            monster.NumberOfMaximumItemDrops = 1;
            monster.AttackSkill = this.GameConfiguration.Skills.FirstOrDefault(s => s.Number == (short)SkillNumber.Lightning);
            var attributes = new Dictionary<AttributeDefinition, float>
            {
                { Stats.Level, 92 },
                { Stats.MaximumHealth, 34500 },
                { Stats.MinimumPhysBaseDmg, 489 },
                { Stats.MaximumPhysBaseDmg, 540 },
                { Stats.DefenseBase, 360 },
                { Stats.AttackRatePvm, 620 },
                { Stats.DefenseRatePvm, 240 },
                { Stats.PoisonResistance, 28f / 255 },
                { Stats.IceResistance, 28f / 255 },
                { Stats.LightningResistance, 28f / 255 },
                { Stats.FireResistance, 28f / 255 },
            };

            monster.AddAttributes(attributes, this.Context, this.GameConfiguration);
            monster.SetGuid(monster.Number);
        }

        {
            var monster = this.Context.CreateNew<MonsterDefinition>();
            this.GameConfiguration.Monsters.Add(monster);
            monster.Number = 293;
            monster.Designation = "Poison Golem";
            monster.MoveRange = 3;
            monster.AttackRange = 4;
            monster.ViewRange = 6;
            monster.MoveDelay = new TimeSpan(500 * TimeSpan.TicksPerMillisecond);
            monster.AttackDelay = new TimeSpan(2000 * TimeSpan.TicksPerMillisecond);
            monster.RespawnDelay = new TimeSpan(10 * TimeSpan.TicksPerSecond);
            monster.Attribute = 2;
            monster.NumberOfMaximumItemDrops = 1;
            monster.AttackSkill = this.GameConfiguration.Skills.FirstOrDefault(s => s.Number == (short)SkillNumber.EnergyBall);
            var attributes = new Dictionary<AttributeDefinition, float>
            {
                { Stats.Level, 84 },
                { Stats.MaximumHealth, 25000 },
                { Stats.MinimumPhysBaseDmg, 375 },
                { Stats.MaximumPhysBaseDmg, 425 },
                { Stats.DefenseBase, 275 },
                { Stats.AttackRatePvm, 530 },
                { Stats.DefenseRatePvm, 190 },
                { Stats.PoisonResistance, 27f / 255 },
                { Stats.IceResistance, 27f / 255 },
                { Stats.LightningResistance, 27f / 255 },
                { Stats.FireResistance, 27f / 255 },
            };

            monster.AddAttributes(attributes, this.Context, this.GameConfiguration);
            monster.SetGuid(monster.Number);
        }

        {
            var monster = this.Context.CreateNew<MonsterDefinition>();
            this.GameConfiguration.Monsters.Add(monster);
            monster.Number = 294;
            monster.Designation = "Axe Warrior";
            monster.MoveRange = 3;
            monster.AttackRange = 1;
            monster.ViewRange = 5;
            monster.MoveDelay = new TimeSpan(500 * TimeSpan.TicksPerMillisecond);
            monster.AttackDelay = new TimeSpan(2000 * TimeSpan.TicksPerMillisecond);
            monster.RespawnDelay = new TimeSpan(10 * TimeSpan.TicksPerSecond);
            monster.Attribute = 2;
            monster.NumberOfMaximumItemDrops = 1;
            var attributes = new Dictionary<AttributeDefinition, float>
            {
                { Stats.Level, 75 },
                { Stats.MaximumHealth, 11500 },
                { Stats.MinimumPhysBaseDmg, 255 },
                { Stats.MaximumPhysBaseDmg, 290 },
                { Stats.DefenseBase, 195 },
                { Stats.AttackRatePvm, 385 },
                { Stats.DefenseRatePvm, 125 },
                { Stats.PoisonResistance, 25f / 255 },
                { Stats.IceResistance, 25f / 255 },
                { Stats.LightningResistance, 25f / 255 },
                { Stats.FireResistance, 25f / 255 },
            };

            monster.AddAttributes(attributes, this.Context, this.GameConfiguration);
            monster.SetGuid(monster.Number);
        }

        {
            var monster = this.Context.CreateNew<MonsterDefinition>();
            this.GameConfiguration.Monsters.Add(monster);
            monster.Number = 295;
            monster.Designation = "Erohim";
            monster.MoveRange = 3;
            monster.AttackRange = 6;
            monster.ViewRange = 8;
            monster.MoveDelay = new TimeSpan(650 * TimeSpan.TicksPerMillisecond);
            monster.AttackDelay = new TimeSpan(1600 * TimeSpan.TicksPerMillisecond);
            monster.RespawnDelay = new TimeSpan(43200 * TimeSpan.TicksPerSecond);
            monster.Attribute = 2;
            monster.NumberOfMaximumItemDrops = 2;
            monster.AttackSkill = this.GameConfiguration.Skills.FirstOrDefault(s => s.Number == (short)SkillNumber.MonsterSkill);
            var attributes = new Dictionary<AttributeDefinition, float>
            {
                { Stats.Level, 128 },
                { Stats.MaximumHealth, 3000000 },
                { Stats.MinimumPhysBaseDmg, 1500 },
                { Stats.MaximumPhysBaseDmg, 2000 },
                { Stats.DefenseBase, 1000 },
                { Stats.AttackRatePvm, 1500 },
                { Stats.DefenseRatePvm, 800 },
                { Stats.PoisonResistance, 254f / 255 },
                { Stats.IceResistance, 100f / 255 },
                { Stats.LightningResistance, 100f / 255 },
                { Stats.FireResistance, 100f / 255 },
            };

            monster.AddAttributes(attributes, this.Context, this.GameConfiguration);
            monster.SetGuid(monster.Number);

            // Erohim drops exactly two excellent items per kill, from the Box of Kundun+4/+5 pool.
            this.AddErohimExcellentDrops(monster);
        }
    }

    /// <inheritdoc/>
    protected override void InitializeDropItemGroups()
    {
        base.InitializeDropItemGroups();

        var jewelsDropItemGroup = this.Context.CreateNew<DropItemGroup>();
        jewelsDropItemGroup.SetGuid(this.MapNumber, 1);
        jewelsDropItemGroup.Chance = 0.001;
        jewelsDropItemGroup.ItemType = SpecialItemType.Jewel;
        jewelsDropItemGroup.Description = "Jewel of Guardian";

        var jewelOfGuardian = this.GameConfiguration.Items.First(y => y.Group == 14 && y.Number == 31);
        jewelsDropItemGroup.PossibleItems.Add(jewelOfGuardian);

        this.MapDefinition!.DropItemGroups.Add(jewelsDropItemGroup);
        this.GameConfiguration.DropItemGroups.Add(jewelsDropItemGroup);

        // Bonus: Land of Trials drops each of the five fruits at 1.2% (6% total), above the usual 1% on the other fruit maps.
        var fruit = this.GameConfiguration.Items.First(item => item.Group == 13 && item.Number == 15);
        for (byte level = 0; level < 5; level++)
        {
            var fruitGroup = this.Context.CreateNew<DropItemGroup>();
            fruitGroup.SetGuid(this.MapNumber, (byte)(10 + level));
            fruitGroup.Chance = 0.012;
            fruitGroup.ItemLevel = level;
            fruitGroup.Description = "Land of Trials fruit bonus";
            fruitGroup.PossibleItems.Add(fruit);
            this.MapDefinition!.DropItemGroups.Add(fruitGroup);
            this.GameConfiguration.DropItemGroups.Add(fruitGroup);
        }
    }

    /// <summary>
    /// Makes Erohim drop exactly two excellent items per kill, picked from the same item pool as
    /// Box of Kundun+4 and +5 (the Box of Luck +11 and +12 tiers). Two guaranteed groups fill both
    /// of Erohim's item-drop slots, so the map's other drops do not take their place.
    /// </summary>
    private void AddErohimExcellentDrops(MonsterDefinition monster)
    {
        var box = this.GameConfiguration.Items.First(item => item.Group == 14 && item.Number == 11);
        var pool = box.DropItems
            .Where(dropGroup => dropGroup.SourceItemLevel is 11 or 12)
            .SelectMany(dropGroup => dropGroup.PossibleItems)
            .Distinct()
            .ToList();

        for (var i = 0; i < 2; i++)
        {
            var group = this.Context.CreateNew<DropItemGroup>();
            group.Description = "Erohim: excellent item (Box of Kundun+4/+5 pool)";
            group.Chance = 1.0;
            group.ItemType = SpecialItemType.Excellent;
            group.Monster = monster;
            foreach (var item in pool)
            {
                group.PossibleItems.Add(item);
            }

            monster.DropItemGroups.Add(group);
            this.GameConfiguration.DropItemGroups.Add(group);
        }
    }
}
