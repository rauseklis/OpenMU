// <copyright file="CherryBlossomRewards.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.DataModel.Configuration.Items;

/// <summary>
/// Configures single-branch Play-Box drops and the three Noria exchanges.
/// </summary>
public sealed class CherryBlossomRewards(IContext context, GameConfiguration configuration) : InitializerBase(context, configuration)
{
    private const byte BranchGroup = 14;
    private const short SpiritNumber = 450;
    private const byte KundunOneWrapperLevel = 8;
    private const byte KundunThreeWrapperLevel = 10;

    /// <inheritdoc />
    public override void Initialize()
    {
        this.EnsureBranch(88, "White Cherry Blossom Branch", 10);
        this.EnsureBranch(89, "Red Cherry Blossom Branch", 30);
        this.EnsureBranch(90, "Golden Cherry Blossom Branch", 255);
        this.ConfigurePlayBox();
        this.ConfigureExchanges();
    }

    /// <summary>
    /// Replaces only the three Noria exchanges, leaving Play-Box drops and shops untouched.
    /// </summary>
    public void ConfigureExchanges()
    {
        var spirit = this.GameConfiguration.Monsters.Single(monster => monster.Number == SpiritNumber);
        foreach (var oldRecipe in spirit.ItemCraftings.Where(recipe => recipe.Number is 41 or 42 or 43).ToArray())
        {
            spirit.ItemCraftings.Remove(oldRecipe);
        }

        this.AddExchange(spirit, 42, 88, 10, [(14, 13, 0, 1), (12, 15, 0, 1), (14, 16, 0, 1), (14, 14, 0, 1), (13, 48, 0, 1), (13, 65, 0, 1)]);
        this.AddExchange(spirit, 43, 89, 30, [(14, 11, KundunOneWrapperLevel, 150), (14, 11, 2, 150), (12, 33, 0, 150), (13, 46, 0, 150), (13, 47, 0, 150), (13, 106, 0, 74), (13, 123, 0, 47), (13, 80, 0, 29)]);
        // Golden x255 (weights of 600): BC and DS ticket (10 uses), Bless and Soul pack and Box of Kundun +3 16.67% each,
        // Box of Luck 8.33%, Silver Box 6.33%, Loch's Feather 1%, Crest of Monarch 1%.
        this.AddExchange(spirit, 41, 90, 255, [(13, 47, 0, 100), (13, 46, 0, 100), (12, 30, 0, 100), (12, 31, 0, 100), (14, 11, KundunThreeWrapperLevel, 100), (14, 124, 0, 38), (14, 11, 0, 50), (13, 14, 0, 6), (13, 14, 1, 6)]);
    }

    private void EnsureBranch(short number, string name, byte capacity)
    {
        var branch = this.GameConfiguration.Items.SingleOrDefault(item => item.Group == BranchGroup && item.Number == number);
        if (branch is null)
        {
            branch = this.Context.CreateNew<ItemDefinition>();
            branch.Group = BranchGroup;
            branch.Number = number;
            branch.Name = name;
            branch.SetGuid(BranchGroup, number);
            this.GameConfiguration.Items.Add(branch);
        }

        branch.Width = 1;
        branch.Height = 2;
        branch.Durability = capacity;
        branch.IsRepairable = false;
    }

    private void ConfigurePlayBox()
    {
        var box = this.Item(14, 84);
        foreach (var old in box.DropItems.Where(group => group.SourceItemLevel == 0).ToArray())
        {
            box.DropItems.Remove(old);
        }

        var group = this.Context.CreateNew<ItemDropItemGroup>();
        group.Description = "Cherry Blossom Play-Box";
        group.ItemType = SpecialItemType.RandomItem;
        group.Chance = 1;
        group.DropEffect = ItemDropEffect.Swirl;
        foreach (var number in new short[] { 85, 86, 87, 88, 89, 90 })
        {
            group.PossibleItems.Add(this.Item(14, number));
        }

        box.DropItems.Add(group);
    }

    private void AddExchange(MonsterDefinition spirit, byte recipeNumber, short branchNumber, byte count, (byte Group, short Number, byte Level, int Weight)[] rewards)
    {
        var recipe = this.Context.CreateNew<ItemCrafting>();
        recipe.Number = recipeNumber;
        recipe.Name = $"Cherry Blossom {count} Branch Exchange";
        var settings = this.Context.CreateNew<SimpleCraftingSettings>();
        settings.SuccessPercent = 100;
        settings.ResultItemSelect = ResultItemSelection.Any;
        var input = this.Context.CreateNew<ItemCraftingRequiredItem>();
        input.PossibleItems.Add(this.Item(BranchGroup, branchNumber));
        input.MinimumAmount = input.MaximumAmount = count;
        input.SuccessResult = MixResult.Disappear;
        input.FailResult = MixResult.StaysAsIs;
        settings.RequiredItems.Add(input);
        foreach (var reward in rewards)
        {
            // Any selects one uniform slot. Repeated slots encode exact rational chances.
            for (var slot = 0; slot < reward.Weight; slot++)
            {
                this.AddResult(settings, (reward.Group, reward.Number), branchNumber == 90 ? (byte)10 : (byte)1, reward.Level);
            }
        }

        recipe.SimpleCraftingSettings = settings;
        spirit.ItemCraftings.Add(recipe);
    }

    private void AddResult(SimpleCraftingSettings settings, (byte Group, short Number) reward, byte ticketUses, byte level)
    {
        var result = this.Context.CreateNew<ItemCraftingResultItem>();
        result.ItemDefinition = this.Item(reward.Group, reward.Number);
        result.RandomMinimumLevel = result.RandomMaximumLevel = level;
        if (reward.Group == 13 && reward.Number is >= 46 and <= 48)
        {
            result.Durability = ticketUses;
        }

        settings.ResultItems.Add(result);
    }

    private ItemDefinition Item(byte group, short number) => this.GameConfiguration.Items.Single(item => item.Group == group && item.Number == number);
}
