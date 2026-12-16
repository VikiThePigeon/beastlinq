// Створює істот і ходи за текстовими назвами (потрібно для завантаження збережень)
public static class CreatureFactory
{
    public static Creature Create(string element, string name, int hp, int attack, params Move[] moves)
    {
        switch (element)
        {
            case "Fire": return new FireCreature(name, hp, attack, moves);
            case "Water": return new WaterCreature(name, hp, attack, moves);
            case "Grass": return new GrassCreature(name, hp, attack, moves);
            case "Dark": return new DarkCreature(name, hp, attack, moves);
            case "Light": return new LightCreature(name, hp, attack, moves);
            default: throw new GameDataException("Unknown creature element: " + element);
        }
    }

    public static Move CreateMove(string kind, string name, int power)
    {
        switch (kind)
        {
            case "A": return new AttackMove(name, power);
            case "H": return new HealMove(name, power);
            default: throw new GameDataException("Unknown move kind: " + kind);
        }
    }

    public static string KindOf(Move move)
    {
        return move is HealMove ? "H" : "A";
    }
}
