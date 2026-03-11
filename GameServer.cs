using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace ZeroApp
{
    class GameServer
    {
        

        public static void StartServer(Game game)
        {
            TcpListener server = new TcpListener(IPAddress.Any, 5000);
            server.Start();
            Console.WriteLine("Сервер запущен на порту 5000. Ожидание клиента...");

            TcpClient client = server.AcceptTcpClient();
            Console.WriteLine("Клиент подключился!\n");

            NetworkStream stream = client.GetStream();

            
            char currentPlayer = 'X';

            
            SendBoard(stream, game);

            while (true)
            {
                DrawBoard(game);

                if (currentPlayer == 'O')
                {
                    
                    Console.WriteLine("Ваш ход (O).");
                    string? move = null;
                    while (true)
                    {
                        Console.Write("Введите координаты (строка столбец, например: 1 2): ");
                        move = Console.ReadLine();
                        if (TryApplyMove(game, move, currentPlayer))
                            break;
                        Console.WriteLine("Неверный ход, попробуйте снова.");
                    }
                }
                else
                {
                    
                    Console.WriteLine("Ожидание хода клиента (X)...");
                    string? move = ReceiveMessage(stream);
                    if (move == null)
                    {
                        Console.WriteLine("Клиент отключился.");
                        break;
                    }
                    
                    ApplyMoveZeroBased(game, move, currentPlayer);
                }

                
                SendBoard(stream, game);

                
                if (game.CheckWin(currentPlayer))
                {
                    DrawBoard(game);
                    Console.WriteLine($"\nИгрок {currentPlayer} выиграл!");
                    string endMsg = currentPlayer == 'O' ? "END:WIN_O" : "END:WIN_X";
                    SendMessage(stream, endMsg);
                    break;
                }

                
                if (game.IsDraw())
                {
                    DrawBoard(game);
                    Console.WriteLine("\nНичья!");
                    SendMessage(stream, "END:DRAW");
                    break;
                }

                
                currentPlayer = currentPlayer == 'O' ? 'X' : 'O';
            }

            client.Close();
            server.Stop();
        }

        static void SendBoard(NetworkStream stream, Game game)
        {
            string boardData = "BOARD:" + SerializeBoard(game);
            SendMessage(stream, boardData);
        }

        static void SendMessage(NetworkStream stream, string message)
        {
            byte[] data = Encoding.UTF8.GetBytes(message);
            
            byte[] lenBytes = BitConverter.GetBytes(data.Length);
            stream.Write(lenBytes, 0, 4);
            stream.Write(data, 0, data.Length);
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

        static string SerializeBoard(Game game)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    sb.Append(game.Board[i, j] == ' ' ? '_' : game.Board[i, j]);
            return sb.ToString(); 
        }

        static bool TryApplyMove(Game game, string? move, char player)
        {
            if (move == null) return false;
            string[] parts = move.Trim().Split(' ');
            if (parts.Length != 2) return false;
            if (!int.TryParse(parts[0], out int row) || !int.TryParse(parts[1], out int col)) return false;
            row--; col--;
            if (row < 0 || row > 2 || col < 0 || col > 2) return false;
            return game.MakeMove(row, col, player);
        }

        
        static void ApplyMoveZeroBased(Game game, string move, char player)
        {
            string[] parts = move.Trim().Split(' ');
            if (parts.Length != 2) return;
            if (!int.TryParse(parts[0], out int row) || !int.TryParse(parts[1], out int col)) return;
            game.MakeMove(row, col, player);
        }

        static void DrawBoard(Game game)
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