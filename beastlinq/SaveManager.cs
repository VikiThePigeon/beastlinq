using System;
using System.Collections.Generic;
using System.IO;

// Збереження / завантаження гри в текстовий файл.
// Формат:
//   player=Evo
//   location=Field
//   creature=Fire|Flaminny|45|30|12|A:Tackle:10;A:Ember:20     (стихія|ім'я|maxHP|HP|атака|ходи)
public static class SaveManager
{
    private static readonly char[] Forbidden = { '|', ';', ':' };

    public static void Save(Player player, string path)
    {
        if (player == null)
            throw new ArgumentNullException("player");

        List<string> lines = new List<string>();
        lines.Add("player=" + Check(player.Name));
        lines.Add("location=" + Check(player.Current.Name));
        foreach (Creature c in player.Party)
        {
            List<string> moves = new List<string>();
            foreach (Move m in c.Moves)
            {
                moves.Add(CreatureFactory.KindOf(m) + ":" + Check(m.Name) + ":" + m.Power);
            }
            lines.Add("creature=" + c.Element + "|" + Check(c.Name) + "|" + c.MaxHP + "|" + c.HP + "|" + c.Attack + "|" + string.Join(";", moves));
        }

        try
        {
            File.WriteAllLines(path, lines);
            Logger.Info("Game saved to " + path);
        }
        catch (IOException ex)
        {
            Logger.Error("Save failed: " + path, ex);
            throw new GameDataException("Cannot save game to '" + path + "': " + ex.Message, ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            Logger.Error("Save failed (access): " + path, ex);
            throw new GameDataException("No access to save file '" + path + "'.", ex);
        }
    }

    public static Player Load(string path, GameWorld world)
    {
        string[] lines;
        try
        {
            lines = File.ReadAllLines(path);
        }
        catch (IOException ex)
        {
            Logger.Error("Load failed: " + path, ex);
            throw new GameDataException("Cannot read save file '" + path + "': " + ex.Message, ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            Logger.Error("Load failed (access): " + path, ex);
            throw new GameDataException("No access to save file '" + path + "'.", ex);
        }

        string name = null;
        Location location = null;
        List<Creature> party = new List<Creature>();

        try
        {
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0)
                    continue;

                int eq = line.IndexOf('=');
                if (eq < 0)
                    throw new FormatException("Line without '=': " + line);

                string key = line.Substring(0, eq);
                string value = line.Substring(eq + 1);
                switch (key)
                {
                    case "player": name = value; break;
                    case "location": location = world.Get(value); break;
                    case "creature": party.Add(ParseCreature(value)); break;
                    default: throw new FormatException("Unknown key: " + key);
                }
            }
        }
        catch (Exception ex) when (ex is FormatException || ex is OverflowException || ex is ArgumentException)
        {
            Logger.Error("Save file is corrupted: " + path, ex);
            throw new GameDataException("Save file is corrupted: " + ex.Message, ex);
        }

        if (name == null || location == null)
            throw new GameDataException("Save file is incomplete (needs player and location).");

        Player player = new Player(name, location);
        foreach (Creature c in party)
        {
            player.AddCreature(c);
        }
        Logger.Info("Game loaded from " + path);
        return player;
    }

    private static Creature ParseCreature(string value)
    {
        string[] p = value.Split('|');
        if (p.Length != 6)
            throw new FormatException("Creature needs 6 fields: " + value);

        int maxHp = int.Parse(p[2]);
        int hp = int.Parse(p[3]);
        int attack = int.Parse(p[4]);
        if (hp < 0 || hp > maxHp)
            throw new FormatException("HP out of range: " + hp);

        List<Move> moves = new List<Move>();
        foreach (string m in p[5].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string[] mp = m.Split(':');
            if (mp.Length != 3)
                throw new FormatException("Bad move: " + m);
            moves.Add(CreatureFactory.CreateMove(mp[0], mp[1], int.Parse(mp[2])));
        }

        Creature c = CreatureFactory.Create(p[0], p[1], maxHp, attack, moves.ToArray());
        c.TakeDamage(maxHp - hp);   // HP закритий для запису, тому "наносимо" втрачене
        return c;
    }

    // у полях не можна використовувати службові символи формату
    private static string Check(string text)
    {
        if (text.IndexOfAny(Forbidden) >= 0)
            throw new GameDataException("Name contains forbidden characters (| ; :): " + text);
        return text;
    }
}
