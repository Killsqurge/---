using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
namespace ZeroApp
{
class GameClient
{
    public static void StartClient(Game game)
    {
        TcpClient client = new TcpClient("127.0.0.1", 5000);
        NetworkStream stream = client.GetStream();

        Thread receiveThread = new Thread(() =>
        {
            byte[] buffer = new byte[1024];
            while (true)
            {
                int bytesRead = stream.Read(buffer, 0, buffer.Length);
                string data = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                game.SetBoard(DeserializeBoard(data));
                DrawBoard(game);
            }
        });
        receiveThread.Start();

        char playerSymbol = 'O'; 
        while (true)
        {
            Console.Write("Введите координаты (строка столбец): ");
            string input = Console.ReadLine()!;
            string message = $"{playerSymbol} {input}";
            byte[] buffer = Encoding.UTF8.GetBytes(message);
            stream.Write(buffer, 0, buffer.Length);
        }
    }

    static char[,] DeserializeBoard(string data)
    {
        string[] rows = data.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        char[,] board = new char[3, 3];
        for (int i = 0; i < 3; i++)
        {
            string[] cols = rows[i].Split(',', StringSplitOptions.RemoveEmptyEntries);
            for (int j = 0; j < 3; j++)
                board[i, j] = cols[j][0];
        }
        return board;
    }

    static void DrawBoard(Game game)
    {
        Console.Clear();
        Console.WriteLine("    1   2   3");
        Console.WriteLine("  ╔═══╦═══╦═══╗");
        for (int i = 0; i < 3; i++)
        {
            Console.Write($"{i + 1} ║");
            for (int j = 0; j < 3; j++)
                Console.Write($" {game.Board[i, j]} ║");
            Console.WriteLine(i < 2 ? "\n  ╠═══╬═══╬═══╣" : "\n  ╚═══╩═══╩═══╝");
        }
    }
}
}