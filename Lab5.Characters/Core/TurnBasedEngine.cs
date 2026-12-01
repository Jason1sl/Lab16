using Lab5.Characters.Interfaces;
using Lab5.Characters.Models;

namespace Lab5.Characters.Core;

public record CharacterProfile(
    string Name,
    int Health,
    int Armor,
    int AttackPower,
    int Speed = 100,
    double Resist = 0.1);

public record TurnActionRecord(
    int TurnNumber,
    string ActorName,
    string TargetName,
    string ActionType,
    int DamageOrHeal,
    int TargetRemainingHp);

public class TurnBasedBattleEngine
{
    private readonly Game _game;
    private readonly Dictionary<string, int> _speeds = new();
    private readonly Dictionary<string, double> _resists = new();
    private readonly List<TurnActionRecord> _history = new();
    private int _turnCounter;

    public IReadOnlyList<TurnActionRecord> History => _history;
    public int CurrentTurn => _turnCounter;

    public TurnBasedBattleEngine(Game game)
    {
        _game = game;
    }

    public Character RegisterFromProfile(CharacterProfile profile)
    {
        Character c = _game.CreateCharacter(
            profile.Name, profile.Health, profile.Armor, profile.AttackPower);
        _speeds[c.Id] = Math.Max(10, profile.Speed);
        _resists[c.Id] = Math.Clamp(profile.Resist, 0.0, 0.9);
        return c;
    }

    public int GetSpeed(Character c) =>
        _speeds.TryGetValue(c.Id, out int spd) ? spd : 100;

    public double GetResist(Character c) =>
        _resists.TryGetValue(c.Id, out double res) ? res : 0.0;

    public List<Character> BuildTurnOrder()
    {
        List<Character> queue = new();
        List<Character> alive = _game.Characters
            .Where(c => c.CurrentHealth > 0)
            .OrderByDescending(GetSpeed)
            .ToList();

        foreach (Character c in alive)
        {
            int actions = Math.Max(1, GetSpeed(c) / 100);
            for (int i = 0; i < actions; i++)
            {
                queue.Add(c);
            }
        }

        return queue;
    }

    public List<TurnActionRecord> ExecuteNextTurn()
    {
        _turnCounter++;
        List<TurnActionRecord> turnLogs = new();
        List<Character> order = BuildTurnOrder();

        foreach (Character actor in order)
        {
            if (actor.CurrentHealth <= 0)
            {
                continue;
            }

            Character? target = _game.Characters
                .FirstOrDefault(c => c.Id != actor.Id && c.CurrentHealth > 0);
            if (target == null)
            {
                break;
            }

            IAbility? ability = _game.GetCharacterAbilities(actor)
                .FirstOrDefault();

            int dealt;
            string kind;
            if (ability != null && ability.AbilityType == "Damage")
            {
                CombatModifiers mods = new(Resist: GetResist(target));
                dealt = DamageCalculator.CalculateMagicDamage(
                    ability.Value, mods);
                target.TakeDamage(dealt);
                kind = $"Magic:{ability.Name}";
            }
            else
            {
                dealt = DamageCalculator.CalculatePhysicalDamage(
                    actor.TotalStats.AttackPower,
                    target.TotalStats.Armor,
                    GetResist(target));
                target.TakeDamage(dealt);
                kind = "PhysicalAttack";
            }

            TurnActionRecord rec = new(
                _turnCounter, actor.Name, target.Name,
                kind, dealt, target.CurrentHealth);
            _history.Add(rec);
            turnLogs.Add(rec);
        }

        return turnLogs;
    }
}
