using System;
using System.Collections.Generic;
using System.Text;

class Program
{
    private const string SavePath = "save.txt";

    static void Main(string[] args)
    {
        Logger.Info("Game started");
        try
        {
            IInputSource input = CreateInput(args);
            Run(input);
        }
        catch (GameDataException ex)
        {
            Logger.Error("Game data error", ex);
            Console.WriteLine("Error: " + ex.Message);
            Environment.ExitCode = 1;
        }
        catch (Exception ex)
        {
            Logger.Error("Unexpected error", ex);
            Console.WriteLine("Unexpected error (details in " + Logger.FilePath + "): " + ex.Message);
            Environment.ExitCode = 2;
        }
        Logger.Info("Game ended");
    }

    // "--input commands.txt" - команди з файлу, інакше з консолі
    static IInputSource CreateInput(string[] args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--input")
            {
                if (i + 1 >= args.Length)
                    throw new GameDataException("--input needs a file name.");
                return new FileInput(args[i + 1]);
            }
        }
        return new ConsoleInput();
    }

    static void Run(IInputSource input)
    {
        GameWorld world = GameWorld.CreateDefault();
        Player player = new Player("Evo", world.Start);
        player.AddCreature(new FireCreature("Flaminny", 45, 12, new AttackMove("Tackle", 10), new AttackMove("Ember", 20)));//fire snail

        Console.WriteLine("Catch a creature!");

        while (player.Party.Count < 3)
        {
            //гравець вибирає куди йти
            player.Current.Show();
            Console.WriteLine("b - back, s - save, l - load, 0 - exit");
            string cmd = input.ReadLine();

            if (cmd == null || cmd == "0")
            {
                Logger.Info("Player exited");
                return;
            }
            if (cmd == "s")
            {
                TrySave(player);
                continue;
            }
            if (cmd == "l")
            {
                player = TryLoad(player, world);
                continue;
            }
            if (cmd == "b")
            {
                if (!player.GoBack())
                {
                    Console.WriteLine("No way back.");
                    continue;
                }
            }
            else
            {
                int n;
                if (!int.TryParse(cmd, out n) || n < 1 || n > player.Current.Neighbours.Count)
                {
                    Console.WriteLine("Invalid choice.");
                    Logger.Warn("Invalid menu choice: " + cmd);
                    continue;
                }
                player.MoveTo(player.Current.Neighbours[n - 1]);
            }
            //поліморфізм: у місті лікує, в інших локаціях нічого не робить
            player.Current.OnEnter(player);

            //гравець зустрічає дикого
            Creature wild = player.Current.GetWild();
            if (wild != null)
            {
                Battle battle = new Battle(player, wild, input);
                battle.Start();

                //не піймали - вертається в чергу, інакше вони закінчаться
                if (!battle.Caught)
                {
                    wild.Heal();
                    player.Current.AddWild(wild);
                }
                if (player.AllDead())
                {
                    Console.WriteLine("All your creatures have fainted. You are back in the city.");
                    player.Respawn(world.Start);
                }
            }
        }
        Console.WriteLine("You won! You have 3 creatures.");
        Logger.Info("Player won the game");
    }

    // помилки збереження/завантаження не завершують гру, а лише показуються гравцеві
    static void TrySave(Player player)
    {
        try
        {
            SaveManager.Save(player, SavePath);
            Console.WriteLine("Game saved.");
        }
        catch (GameDataException ex)
        {
            Console.WriteLine("Save failed: " + ex.Message);
        }
    }

    static Player TryLoad(Player current, GameWorld world)
    {
        try
        {
            Player loaded = SaveManager.Load(SavePath, world);
            Console.WriteLine("Game loaded.");
            return loaded;
        }
        catch (GameDataException ex)
        {
            Console.WriteLine("Load failed: " + ex.Message);
            return current;
        }
    }
}
