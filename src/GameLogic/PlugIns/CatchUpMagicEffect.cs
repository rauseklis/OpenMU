// <copyright file="CatchUpMagicEffect.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns;

using System.Threading;
using MUnique.OpenMU.DataModel.Attributes;
using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// The buff which shows a player that the catch-up experience is active. It only displays the bonus:
/// it has no power-ups, so it never changes the experience formula (and not the master experience).
/// </summary>
internal sealed class CatchUpMagicEffect : MagicEffect
{
    /// <summary>
    /// The effect number, which is also the buff id of the game client.
    /// </summary>
    public const short EffectNumber = 188;

    private static readonly MagicEffectDefinition EffectDefinition = new DisplayDefinition();

    /// <summary>
    /// Initializes a new instance of the <see cref="CatchUpMagicEffect"/> class.
    /// </summary>
    /// <param name="multiplier">The experience multiplier which is shown.</param>
    public CatchUpMagicEffect(float multiplier)
        : base(Timeout.InfiniteTimeSpan, EffectDefinition)
    {
        this.Multiplier = multiplier;
    }

    /// <summary>
    /// Gets the experience multiplier which is shown in the tooltip.
    /// </summary>
    public float Multiplier { get; }

    private sealed class DisplayDefinition : MagicEffectDefinition
    {
        public DisplayDefinition()
        {
            this.Number = EffectNumber;
            this.Name = "Catch-up EXP";
            this.InformObservers = false;
            this.StopByDeath = false;
            this.SendDuration = false;
            this.PowerUpDefinitions = new List<PowerUpDefinition>();
        }
    }
}
