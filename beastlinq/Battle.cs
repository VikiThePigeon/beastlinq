using System;
using System.Collections.Generic;

public class Battle
{
    //характеристики битви
    public Player Player { get; private set; }
    public Creature Enemy { get; private set; }
    public bool Caught { get; private set; }
    private readonly Random rnd = new Random();
    private readonly IInputSource input;   // звідки беремо команди (консоль або файл)

    public Battle(Player player, Creature enemy, IInputSource input)
    {
        if (player == null)
            throw new ArgumentNullException("player");
        if (enemy == null)
            throw new ArgumentNullException("enemy");
        if (input == null)
            throw new ArgumentNullException("input");
        Player = player;
        Enemy = enemy;
        this.input = input;
    }
    //метод старту і цикл битви
    public void Start()
    {
        Console.WriteLine("Battle started!");
        Logger.Info("Battle started: " + Player.Name + " vs wild " + Enemy.Name);
        while (!Enemy.IsDead && !Player.AllDead())
        {
            Creature me = Player.GetActive();
            me.Show();
            Enemy.Show();
            Console.WriteLine("1 - Attack, 2 - Catch, 3 - Flee");
            string choice = input.ReadLine();

            if (choice == null)
            {
                // файл з командами закінчився - вважаємо, що гравець втік
                Console.WriteLine("Input ended. You fled!");
                Logger.Warn("Input ended during battle, treated as flee");
                return;
            }
            if (choice == "1")
            {
                if (!PlayerAttack(me))
                    continue;   // неправильний вибір ходу - хід не витрачається
            }
            else if (choice == "2")
            {
                if (TryCatch())
                    return;
            }
            else if (choice == "3")
            {
                Console.WriteLine("You fled!");
                Logger.Info("Player fled from " + Enemy.Name);
                return;
            }
            else
            {
                Console.WriteLine("Invalid choice.");
                Logger.Warn("Invalid battle choice: " + choice);
                continue;
            }
            if (Enemy.IsDead)
            {
                Console.WriteLine("You won!");
                Logger.Info("Player defeated " + Enemy.Name);
                return;
            }
            EnemyAttack(me);
        }
        if (Player.AllDead())
            Logger.Info("All player creatures fainted in battle with " + Enemy.Name);
    }
    //метод атаки якщо хиба то не правильний хід і не витрачається
    private bool PlayerAttack(Creature me)
    {
        for (int i = 0; i < me.Moves.Count; i++)
        {
            Console.Write((i + 1) + ". ");
            me.Moves[i].Show();
        }
        int n;
        if (!int.TryParse(input.ReadLine(), out n) || n < 1 || n > me.Moves.Count)
        {
            Console.WriteLine("Invalid choice.");
            Logger.Warn("Invalid move choice");
            return false;
        }
        me.Moves[n - 1].Use(me, Enemy);
        return true;
    }
    //метод атаки ворога
    private void EnemyAttack(Creature me)
    {
        Move m = Enemy.Moves[rnd.Next(Enemy.Moves.Count)];
        m.Use(Enemy, me);
    }
    //метод спроби піймати
    private bool TryCatch()
    {
        int chance = 30 + (Enemy.MaxHP - Enemy.HP);
        if (rnd.Next(100) < chance)
        {
            Enemy.Heal();
            Player.AddCreature(Enemy);
            Caught = true;
            Console.WriteLine("You caught tha THING!");
            Logger.Info("Caught " + Enemy.Name);
            return true;
        }
        Console.WriteLine("You failed to catch tha THING!");
        Logger.Info("Failed to catch " + Enemy.Name);
        return false;
    }
}
