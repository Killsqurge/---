using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace ZeroApp
{
    class GameServer
    {
        private const int PingIntervalMs = 23000;
        private const int PongTimeoutMs = 45000;
        private const int SocketReceiveTimeoutMs = 75_000;
        private const int SocketSendTimeoutMs = 8_000;

        private static volatile bool clientConnected = true;
        private static volatile bool pongReceived = false;

        // Оригинальный метод — для игры человека
        public static void StartServer(Game game) =>
            StartServer(game, bot: null, Difficulty.Easy);

        // Новая перегрузка — bot != null означает режим бот-vs-бот
        public static void StartServer(Game game, Bot? bot, Difficulty difficulty)
        {
            clientConnected = true;

            char serverSymbol = bot != null ? 'X' : ChooseSymbol();
            char clientSymbol = serverSymbol == 'X' ? 'O' : 'X';

            TcpListener server = new TcpListener(IPAddress.Any, 5000);
            server.Start();
            Console.WriteLine("Сервер запущен на порту 5000. Ожидание клиента...");

            TcpClient client = server.AcceptTcpClient();
            client.ReceiveTimeout = SocketReceiveTimeoutMs;
            client.SendTimeout = SocketSendTimeoutMs;

            NetworkStream stream = client.GetStream();
            Console.WriteLine("Клиент подключился!\n");

            if (!SendMessage(stream, "SYMBOL:" + clientSymbol))
            {
                Console.WriteLine("Не удалось отправить символ клиенту.");
                Cleanup(client, server);
                return;
            }

            char currentPlayer = 'X';
            if (!SendBoard(stream, game, currentPlayer, clientSymbol))
            {
                Console.WriteLine("Клиент отключился при старте.");
                Cleanup(client, server);
                return;
            }

            // Heartbeat-поток (без изменений)
            Thread heartbeat = new Thread(() =>
            {
                while (clientConnected)
                {
                    Thread.Sleep(PingIntervalMs);
                    if (!clientConnected) break;

                    pongReceived = false;
                    if (!SendMessage(stream, "PING")) { clientConnected = false; break; }

                    int waited = 0;
                    while (!pongReceived && clientConnected && waited < PongTimeoutMs)
                    {
                        Thread.Sleep(100);
                        waited += 100;
                    }
                    if (!pongReceived)
                    {
                        Console.WriteLine("\n[!] Клиент не ответил на PING — соединение потеряно.");
                        clientConnected = false;
                    }
                }
            });
            heartbeat.IsBackground = true;
            heartbeat.Start();

            while (clientConnected)
            {
                DrawBoard(game, serverSymbol);

                if (currentPlayer == serverSymbol)
                {
                    // --- Ход сервера: человек ИЛИ бот ---
                    if (bot != null)
                    {
                        // Бот-режим: без паузы, просто считаем ход
                        var (r, c) = bot.GetMove(game, difficulty);
                        game.MakeMove(r, c, serverSymbol);
                        Console.WriteLine($"Бот-сервер ({serverSymbol}) ходит: {r + 1} {c + 1}");
                        Thread.Sleep(300); // небольшая пауза для читаемости лога
                    }
                    else
                    {
                        // Режим человека — оригинальный код
                        Console.WriteLine($"Ваш ход ({serverSymbol}).");
                        while (clientConnected)
                        {
                            Console.Write("Введите координаты (строка столбец, например: 1 2): ");
                            string? move = Console.ReadLine();
                            if (TryApplyMove(game, move, currentPlayer)) break;
                            Console.WriteLine("Неверный ход, попробуйте снова.");
                        }
                        if (!clientConnected) break;
                    }
                }
                else
                {
                    // Ход клиента — ждём сообщение по сети (одинаково для обоих режимов)
                    Console.WriteLine($"Ожидание хода клиента ({clientSymbol})...");
                    string? move = null;
                    while (clientConnected)
                    {
                        move = ReceiveMessage(stream);
                        if (move == null) { clientConnected = false; break; }
                        if (move == "PONG") { pongReceived = true; continue; }
                        break;
                    }

                    if (!clientConnected || move == null)
                    {
                        Console.WriteLine("\n[!] Клиент отключился.");
                        break;
                    }

                    if (!TryApplyMoveZeroBased(game, move, currentPlayer))
                    {
                        if (!SendMessage(stream, "INVALID")) { clientConnected = false; break; }
                        continue;
                    }
                }

                if (game.CheckWin(currentPlayer))
                {
                    DrawBoard(game, serverSymbol);
                    Console.WriteLine($"\nИгрок {currentPlayer} выиграл!");
                    SendBoard(stream, game, ' ', clientSymbol);
                    SendMessage(stream, currentPlayer == clientSymbol ? "END:WIN" : "END:LOSE");
                    break;
                }
                if (game.IsDraw())
                {
                    DrawBoard(game, serverSymbol);
                    Console.WriteLine("\nНичья!");
                    SendBoard(stream, game, ' ', clientSymbol);
                    SendMessage(stream, "END:DRAW");
                    break;
                }

                currentPlayer = currentPlayer == 'O' ? 'X' : 'O';
                if (!SendBoard(stream, game, currentPlayer, clientSymbol))
                {
                    clientConnected = false;
                    Console.WriteLine("\n[!] Не удалось отправить доску — клиент отключился.");
                    break;
                }
            }

            clientConnected = false;
            Console.WriteLine("\nНажмите любую клавишу для выхода...");
            Console.ReadKey();
            Cleanup(client, server);
        }

        // Все вспомогательные методы без изменений
        static char ChooseSymbol()
        {
            while (true)
            {
                Console.Write("Выберите ваш символ (X / O): ");
                string? input = Console.ReadLine()?.Trim().ToUpper();
                if (input == "X") return 'X';
                if (input == "O") return 'O';
                Console.WriteLine("Введите X или O.");
            }
        }

        static bool SendBoard(NetworkStream stream, Game game, char currentPlayer, char clientSymbol)
        {
            string turn = currentPlayer == clientSymbol ? "YOUR_TURN"
                        : currentPlayer == ' ' ? "NONE"
                        : "WAIT";
            return SendMessage(stream, "BOARD|" + SerializeBoard(game) + "|" + turn);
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

        static string SerializeBoard(Game game)
        {
            var sb = new StringBuilder();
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

        static bool TryApplyMoveZeroBased(Game game, string move, char player)
        {
            string[] parts = move.Trim().Split(' ');
            if (parts.Length != 2) return false;
            if (!int.TryParse(parts[0], out int row) || !int.TryParse(parts[1], out int col)) return false;
            if (row < 0 || row > 2 || col < 0 || col > 2) return false;
            return game.MakeMove(row, col, player);
        }

        static void DrawBoard(Game game, char serverSymbol)
        {
            Console.WriteLine($"\n  [Вы: {serverSymbol}]");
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

        static void Cleanup(TcpClient client, TcpListener server)
        {
            try { client.Close(); } catch { }
            try { server.Stop(); } catch { }
        }
    }
}