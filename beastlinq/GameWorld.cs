using System.Collections.Generic;

// Світ гри: словник локацій за назвою
public class GameWorld
{
    private readonly Dictionary<string, Location> locations = new Dictionary<string, Location>();

    public Location Start
    {
        get { return Get("City"); }
    }

    public Location Get(string name)
    {
        Location location;
        if (name == null || !locations.TryGetValue(name, out location))
            throw new GameDataException("Unknown location: " + name);
        return location;
    }

    private void Add(Location location)
    {
        locations[location.Name] = location;
    }

    public static GameWorld CreateDefault()
    {
        GameWorld w = new GameWorld();
        w.Add(new CityLocation("City"));
        w.Add(new Location("Field"));
        w.Add(new Location("Forest"));
        w.Add(new Location("Lake"));

        w.Get("City").Connect(w.Get("Field"));
        w.Get("Field").Connect(w.Get("Forest"));
        w.Get("Forest").Connect(w.Get("Lake"));
        w.Get("Lake").Connect(w.Get("City"));

        w.Get("Field").AddWild(new DarkCreature("Shorat", 25, 7, new AttackMove("Bite", 12), new AttackMove("Scratch", 8)));
        w.Get("Forest").AddWild(new LightCreature("Mappy", 40, 10, new AttackMove("Slam", 15), new AttackMove("Light Beam", 10), new AttackMove("Bark", 5)));
        w.Get("Forest").AddWild(new GrassCreature("Skalie", 35, 11, new AttackMove("Vine Whip", 10), new AttackMove("Seed Bomb", 12)));
        w.Get("Lake").AddWild(new WaterCreature("Lumi", 38, 9, new AttackMove("Splash", 14), new HealMove("Healing slime", 10)));
        return w;
    }
}
