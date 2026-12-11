// <copyright file="Program.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent;

/// <summary>
/// Entry point of the quest content tool.
/// </summary>
public static class Program
{
    /// <summary>
    /// Runs the tool.
    /// </summary>
    /// <param name="args">The command line arguments.</param>
    /// <returns>The exit code.</returns>
    public static int Main(string[] args)
    {
        Console.WriteLine("Usage: catalog | generate --chapter <n>");
        return args.Length == 0 ? 0 : 1;
    }
}
