using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace ZeroApp
{
    class GameClient
    {
        private const int SocketReceiveTimeoutMs = 90_000;
        private const int SocketSendTimeoutMs = 10_000;

        private static volatile bool myTurn = false;
        private static volatile bool gameOver = false;
        private static volatile bool serverAlive = true;
        private static readonly object boardLock = new object();
        private static char mySymbol = '?';

        
        public static void StartClient(Game game) =>
            StartClient(game, bot: null, Difficulty.Easy);

       
        public static void StartClient(Game game, Bot? bot, Difficulty difficulty)
        {
            gameOver = false;
            serverAlive = true;
            myTurn = false;

            Console.Write("Введите IP сервера (Enter = 127.0.0.1): ");
            string? ipInput = Console.ReadLine()?.Trim();
            string ip = string.IsNullOrEmpty(ipInput) ? "127.0.0.1" : ipInput;

            Console.WriteLine($"Подключение к серверу {ip}:5000...");
            TcpClient client;
            try
            {
                client = new TcpClient();
                if (!client.ConnectAsync(ip, 5000).Wait(5000))
                {
                    Console.WriteLine("Не удалось подключиться: сервер не отвечает (таймаут 5 сек).");
                    return;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Не удалось подключиться: {ex.Message}");
                return;
            }

            client.ReceiveTimeout = SocketReceiveTimeoutMs;
            client.SendTimeout = SocketSendTimeoutMs;

            NetworkStream stream = client.GetStream();

            string? symbolMsg = ReceiveMessage(stream);
            if (symbolMsg == null || !symbolMsg.StartsWith("SYMBOL:"))
            {
                Console.WriteLine("Ошибка: не получен символ от сервера.");
                client.Close();
                return;
            }
            mySymbol = symbolMsg[7];
            Console.WriteLine($"Подключено! {(bot != null ? "Бот играет" : "Вы играете")} за {mySymbol}.\n");

            
            Thread receiveThread = new Thread(() =>
            {
                while (!gameOver && serverAlive)
                {
                    string? message = ReceiveMessage(stream);

                    if (message == null)
                    {
                        if (!gameOver)
                        {
                            serverAlive = false;
                            Console.WriteLine("\n[!] Соединение с сервером потеряно.");
                            myTurn = false;
                        }
                        break;
                    }

                    if (message == "PING")
                    {
                        SendMessage(stream, "PONG");
                        continue;
                    }

                    if (message.StartsWith("BOARD|"))
                    {
                        string[] parts = message.Split('|');
                        if (parts.Length < 3) continue;

                        char[,] newBoard = DeserializeBoard(parts[1]);
                        lock (boardLock)
                            game.SetBoard(newBoard);

                        DrawBoard(game);

                        string turnFlag = parts[2];
                        myTurn = turnFlag == "YOUR_TURN";

                        if (myTurn)
                            Console.WriteLine(bot != null ? ">>> Ход бота-клиента <<<" : ">>> Ваш ход! <<<");
                        else if (turnFlag == "WAIT")
                            Console.WriteLine("Ожидание хода противника...");
                    }
                    else if (message == "INVALID")
                    {
                        Console.WriteLine("❌ Неверный ход. Повтор.");
                        myTurn = true;
                    }
                    else if (message.StartsWith("END:"))
                    {
                        string result = message.Substring(4);
                        gameOver = true;
                        myTurn = false;
                        Console.WriteLine();
                        switch (result)
                        {
                            case "WIN": Console.WriteLine(bot != null ? $"Бот-клиент ({mySymbol}) победил!" : "🎉 Вы победили!"); break;
                            case "LOSE": Console.WriteLine(bot != null ? $"Бот-клиент ({mySymbol}) проиграл." : "😞 Противник победил."); break;
                            case "DRAW": Console.WriteLine("🤝 Ничья!"); break;
                        }
                    }
                }
            });
            receiveThread.IsBackground = true;
            receiveThread.Start();

          
            while (!gameOver && serverAlive)
            {
                while (!myTurn && !gameOver && serverAlive)
                    Thread.Sleep(50);

                if (gameOver || !serverAlive) break;

                if (bot != null)
                {
                    
                    Thread.Sleep(300); 

                    (int row, int col) move;
                    lock (boardLock)
                        move = bot.GetMove(game, difficulty);

                    Console.WriteLine($"Бот-клиент ({mySymbol}) ходит: {move.row + 1} {move.col + 1}");

                    if (!SendMessage(stream, $"{move.row} {move.col}"))
                    {
                        Console.WriteLine("\n[!] Не удалось отправить ход.");
                        serverAlive = false;
                        break;
                    }
                    myTurn = false;
                }
                else
                {
                    
                    Console.Write($"Ваш ход [{mySymbol}] (строка столбец, например: 1 2): ");
                    string? input = Console.ReadLine();

                    if (!serverAlive) break;
                    if (string.IsNullOrWhiteSpace(input)) continue;

                    string[] parts = input.Trim().Split(' ');
                    if (parts.Length != 2)
                    {
                        Console.WriteLine("Неверный формат. Пример: 1 2");
                        continue;
                    }
                    if (!int.TryParse(parts[0], out int row) || !int.TryParse(parts[1], out int col))
                    {
                        Console.WriteLine("Координаты должны быть числами.");
                        continue;
                    }

                    row--; col--;
                    if (row < 0 || row > 2 || col < 0 || col > 2)
                    {
                        Console.WriteLine("Координаты от 1 до 3.");
                        continue;
                    }

                    lock (boardLock)
                    {
                        if (game.Board[row, col] != ' ')
                        {
                            Console.WriteLine("Эта клетка уже занята!");
                            continue;
                        }
                    }

                    if (!SendMessage(stream, $"{row} {col}"))
                    {
                        Console.WriteLine("\n[!] Не удалось отправить ход — соединение потеряно.");
                        serverAlive = false;
                        break;
                    }
                    myTurn = false;
                }
            }

            if (!serverAlive && !gameOver)
                Console.WriteLine("Игра завершена из-за потери соединения.");

            Console.WriteLine("\nНажмите любую клавишу для выхода...");
            Console.ReadKey();
            try { client.Close(); } catch { }
        }

        
        static bool SendMessage(NetworkStream stream, string message)
        {
            try
            {
                byte[] data = Encoding.UTF8.GetBytes(message);
                byte[] lenBytes = BitConverter.GetBytes(data.Length);
                stream.Write(lenBytes, 0, 4);
                stream.Write(data, 0, data.Length);
                return true;
            }
            catch { return false; }
        }

        static string? ReceiveMessage(NetworkStream stream)
        {
            try
            {
                byte[] lenBytes = new byte[4];
                int read = 0;
                while (read < 4)
                {
                    int r = stream.Read(lenBytes, read, 4 - read);
                    if (r == 0) return null;
                    read += r;
                }
                int len = BitConverter.ToInt32(lenBytes, 0);
                if (len <= 0 || len > 4096) return null;
                byte[] data = new byte[len];
                read = 0;
                while (read < len)
                {
                    int r = stream.Read(data, read, len - read);
                    if (r == 0) return null;
                    read += r;
                }
                return Encoding.UTF8.GetString(data);
            }
            catch (System.IO.IOException) { return null; }
            catch { return null; }
        }

        static char[,] DeserializeBoard(string data)
        {
            char[,] board = new char[3, 3];
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    board[i, j] = data[i * 3 + j] == '_' ? ' ' : data[i * 3 + j];
            return board;
        }

        static void DrawBoard(Game game)
        {
            lock (boardLock)
            {
                Console.WriteLine($"\n  [Бот/Игрок: {mySymbol}]");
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
                Console.WriteLine("  ╚═══╩═══╩═══╝\n");
            }
        }
    }
}