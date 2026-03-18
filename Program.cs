using System;
namespace ZeroApp
{
    class Program
    {
        private static Game game = null!;
        private static Bot bot = null!;
        private static Difficulty difficulty;
        private static bool isPlayerVsPlayer;
        private static char currentPlayer;
        private static bool isNetworkGame = false;

        static void Main(string[] args)
        {
            game = new Game();
            bot = new Bot();
            isPlayerVsPlayer = false;
            currentPlayer = 'X';
            difficulty = Difficulty.Easy;
            SelectGameMode();
            if (isNetworkGame)
                return;
            while (true)
            {
                PlayGame();
                Console.WriteLine("\nНажмите любую клавишу для новой игры или 'Q' для выхода...");
                var key = Console.ReadKey().Key;
                if (key == ConsoleKey.Q)
                    break;
                ResetGame();
            }
        }

        private static void SelectDifficulty()
        {
            Console.WriteLine("Выберите уровень сложности:");
            Console.WriteLine("1. Easy");
            Console.WriteLine("2. Medium");
            Console.WriteLine("3. Hard");
            // Исправлено: убран лишний int.Parse + второй ReadLine, был двойной ввод
            while (true)
            {
                string? input = Console.ReadLine();
                if (input == "1") { difficulty = Difficulty.Easy; break; }
                if (input == "2") { difficulty = Difficulty.Medium; break; }
                if (input == "3") { difficulty = Difficulty.Hard; break; }
                Console.WriteLine("Неверный ввод. Введите 1, 2 или 3.");
            }
        }

        private static void SelectGameMode()
        {
            Console.WriteLine("Выберите режим игры:");
            Console.WriteLine("1. Игрок против бота");
            Console.WriteLine("2. Игрок против игрока");
            Console.WriteLine("3. Игрок против игрока по сети");
            while (true)
            {
                string? input = Console.ReadLine();
                if (input == "1")
                {
                    isPlayerVsPlayer = false;
                    SelectDifficulty();
                    break;
                }
                else if (input == "2")
                {
                    isPlayerVsPlayer = true;
                    break;
                }
                else if (input == "3")
                {
                    isNetworkGame = true;
                    SetupNetworkGame();
                    break;
                }
                else
                {
                    Console.WriteLine("Неверный ввод. Выберите 1, 2 или 3.");
                }
            }
        }

        static void SetupNetworkGame()
        {
            Console.WriteLine("Вы хотите быть сервером или клиентом?");
            Console.WriteLine("1 - сервер, 2 - клиент");
            while (true)
            {
                string? input = Console.ReadLine();
                if (input == "1")
                {
                    GameServer.StartServer(game);
                    break;
                }
                else if (input == "2")
                {
                    GameClient.StartClient(game);
                    break;
                }
                else
                {
                    Console.WriteLine("Неверный ввод. Введите 1 или 2.");
                }
            }
        }

        static void PlayGame()
        {
            Console.Clear();
            while (true)
            {
                DrawBoard();

                if (isPlayerVsPlayer)
                    Console.WriteLine($"\nХод игрока: {currentPlayer}");
                else
                    Console.WriteLine("\nВаш ход (X)");

                if (!MakePlayerMove())
                    continue;

                DrawBoard();

                char playerSymbol = isPlayerVsPlayer ? currentPlayer : 'X';
                if (game.CheckWin(playerSymbol))
                {
                    Console.WriteLine(isPlayerVsPlayer
                        ? $"\nИгрок {playerSymbol} победил!"
                        : "\nВы победили!");
                    break;
                }

                if (game.IsDraw())
                {
                    Console.WriteLine("\nНичья!");
                    break;
                }

                if (isPlayerVsPlayer)
                {
                    currentPlayer = currentPlayer == 'X' ? 'O' : 'X';
                }
                else
                {
                    Console.WriteLine("\nХод бота...");
                    MakeBotMove();
                    DrawBoard();

                    if (game.CheckWin('O'))
                    {
                        Console.WriteLine("\nБот победил!");
                        break;
                    }
                    if (game.IsDraw())
                    {
                        Console.WriteLine("\nНичья!");
                        break;
                    }
                }
            }
        }

        static bool MakePlayerMove()
        {
            Console.Write("Введите координаты (строка столбец, например: 1 2): ");
            string? input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input)) return false;

            string[] parts = input.Split(new[] { ' ', ',', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2)
            {
                Console.WriteLine("❌ Неверный формат! Пример: 1 2");
                return false;
            }
            if (!int.TryParse(parts[0], out int row) || !int.TryParse(parts[1], out int col))
            {
                Console.WriteLine("❌ Координаты должны быть числами!");
                return false;
            }
            row--; col--;
            if (row < 0 || row > 2 || col < 0 || col > 2)
            {
                Console.WriteLine("❌ Координаты от 1 до 3!");
                return false;
            }
            char playerSymbol = isPlayerVsPlayer ? currentPlayer : 'X';
            if (!game.MakeMove(row, col, playerSymbol))
            {
                Console.WriteLine("❌ Эта ячейка уже занята!");
                return false;
            }
            return true;
        }

        static void MakeBotMove()
        {
            var (row, col) = bot.GetMove(game, difficulty);
            game.MakeMove(row, col, 'O');
        }

        static void DrawBoard()
        {
            Console.WriteLine("    1   2   3");
            Console.WriteLine("  ╔═══╦═══╦═══╗");
            for (int i = 0; i < 3; i++)
            {
                Console.Write($"{i + 1} ║");
                for (int j = 0; j < 3; j++)
                    Console.Write($" {game.Board[i, j]} ║");
                Console.WriteLine();
                if (i < 2)
                    Console.WriteLine("  ╠═══╬═══╬═══╣");
            }
            Console.WriteLine("  ╚═══╩═══╩═══╝");
        }

        static void ResetGame()
        {
            game.Reset();
            currentPlayer = 'X';
        }
    }
}