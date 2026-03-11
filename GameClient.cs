using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace ZeroApp
{
    class GameClient
    {

        private static volatile bool myTurn = false;
        private static volatile bool gameOver = false;
        private static readonly object boardLock = new object();

        public static void StartClient(Game game)
        {
            Console.WriteLine("Подключение к серверу 127.0.0.1:5000...");
            TcpClient client;
            try
            {
                client = new TcpClient("127.0.0.1", 5000);
            }
            catch
            {
                Console.WriteLine("Не удалось подключиться к серверу.");
                return;
            }

            NetworkStream stream = client.GetStream();
            Console.WriteLine("Подключено! Вы играете за X.\n");

            
            Thread receiveThread = new Thread(() =>
            {
                while (!gameOver)
                {
                    string? message = ReceiveMessage(stream);
                    if (message == null)
                    {
                        Console.WriteLine("\nСервер отключился.");
                        gameOver = true;
                        break;
                    }

                    if (message.StartsWith("BOARD:"))
                    {
                        string boardData = message.Substring(6);
                        char[,] newBoard = DeserializeBoard(boardData);
                        lock (boardLock)
                        {
                            game.SetBoard(newBoard);
                        }
                        DrawBoard(game);
                        
                        myTurn = true;
                    }
                    else if (message.StartsWith("END:"))
                    {
                        string result = message.Substring(4);
                        gameOver = true;
                        myTurn = false;

                        Console.WriteLine();
                        if (result == "WIN_X")
                            Console.WriteLine("🎉 Вы победили!");
                        else if (result == "WIN_O")
                            Console.WriteLine("😞 Сервер победил.");
                        else if (result == "DRAW")
                            Console.WriteLine("🤝 Ничья!");
                    }
                }
            });
            receiveThread.IsBackground = true;
            receiveThread.Start();

            
            while (!gameOver)
            {
                
                while (!myTurn && !gameOver)
                    Thread.Sleep(50);

                if (gameOver) break;

                
                Console.Write("Ваш ход (строка столбец, например: 1 2): ");
                string? input = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(input)) continue;

                string[] parts = input.Trim().Split(' ');
                if (parts.Length != 2)
                {
                    Console.WriteLine("Неверный формат. Используйте: строка столбец (например: 1 2)");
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
                    Console.WriteLine("Координаты должны быть от 1 до 3.");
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

               
                string moveMsg = $"{row} {col}";
                if (!SendMessage(stream, moveMsg))
                {
                    Console.WriteLine("Не удалось отправить ход.");
                    break;
                }

                myTurn = false; 
            }

            Console.WriteLine("\nНажмите любую клавишу для выхода...");
            Console.ReadKey();
            client.Close();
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
            catch
            {
                return false;
            }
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
            catch
            {
                return null;
            }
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
                Console.WriteLine("\n    1   2   3");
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