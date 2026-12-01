using Lab5.Characters;
using Lab5.Characters.Core;
using Lab5.Characters.Interfaces;
using Moq;
using Xunit;

namespace Lab5.Tests;

public class CoreBusinessLogicTests
{
    [Fact]
    public void DamageCalculator_ComputesPhysicalAndMagicFormulas()
    {
        int phys = DamageCalculator.CalculatePhysicalDamage(30, 10, 0.25);
        Assert.Equal(15, phys);

        int blocked = DamageCalculator.CalculatePhysicalDamage(10, 15, 0.0);
        Assert.Equal(0, blocked);

        CombatModifiers mods = new(
            Resist: 0.30,
            ResistPenetration: 0.10,
            FlatBonus: 10,
            ProficiencyBonus: 0.20,
            DebuffReduction: 0.0);
        int magic = DamageCalculator.CalculateMagicDamage(50, mods);
        Assert.Equal(60, magic);
    }

    [Fact]
    public void TurnBasedEngine_OrdersBySpeedAndLogsTurnHistory()
    {
        Mock<IDisplayer> displayer = new();
        Game game = new(displayer.Object);
        TurnBasedBattleEngine engine = new(game);

        engine.RegisterFromProfile(
            new CharacterProfile("Tank", 200, 10, 20, Speed: 100, Resist: 0.0));
        engine.RegisterFromProfile(
            new CharacterProfile("Assassin", 100, 2, 25, Speed: 200, Resist: 0.0));

        List<TurnActionRecord> logs = engine.ExecuteNextTurn();

        Assert.Equal(3, logs.Count);
        Assert.Equal("Assassin", logs[0].ActorName);
        Assert.Equal("Assassin", logs[1].ActorName);
        Assert.Equal("Tank", logs[2].ActorName);
        Assert.Equal(3, engine.History.Count);
    }
}
