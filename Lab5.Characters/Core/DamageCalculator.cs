namespace Lab5.Characters.Core;

public record CombatModifiers(
    double Resist = 0.15,
    double ResistPenetration = 0.0,
    int FlatBonus = 0,
    double ProficiencyBonus = 0.0,
    double DebuffReduction = 0.0);

public static class DamageCalculator
{
    public static int CalculatePhysicalDamage(
        int attackPower, int targetArmor, double targetResist = 0.0)
    {
        int afterArmor = Math.Max(0, attackPower - targetArmor);
        if (afterArmor == 0)
        {
            return 0;
        }

        double resistFactor = Math.Clamp(1.0 - targetResist, 0.0, 1.0);
        return (int)Math.Round(afterArmor * resistFactor);
    }

    public static int CalculateMagicDamage(
        int flatDamage, CombatModifiers mods)
    {
        double effResist = Math.Max(
            0.0, 1.0 - mods.Resist + mods.ResistPenetration);
        double basePart = flatDamage * effResist + mods.FlatBonus;
        double multPart = Math.Max(
            0.0, 1.0 + mods.ProficiencyBonus - mods.DebuffReduction);

        return Math.Max(0, (int)Math.Round(basePart * multPart));
    }
}
