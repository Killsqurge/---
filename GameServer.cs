using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
namespace ZeroApp
{
    class GameServer
    {
        public static void StartServer(Game game)
        {
            TcpListener server = new TcpListener(IPAddress.Any, 5000);
            server.Start();
            Console.WriteLine("Сервер запущен. Ожидание клиентов...");

            TcpClient client = server.AcceptTcpClient();
            Console.WriteLine("Игрок подключился!");
            NetworkStream stream = client.GetStream();

            while (true)
            {
                try
                {
                    // Отправляем доску клиенту
                    string data = SerializeBoard(game);
                    byte[] buffer = Encoding.UTF8.GetBytes(data);
                    stream.Write(buffer, 0, buffer.Length);

                    // Получаем ход от клиента
                    if (stream.DataAvailable)
                    {
                        byte[] moveBuffer = new byte[1024];
                        int bytesRead = stream.Read(moveBuffer, 0, moveBuffer.Length);
                        string move = Encoding.UTF8.GetString(moveBuffer, 0, bytesRead);
                        ApplyMove(game, move);
                    }

                    Thread.Sleep(100);
                }
                catch
                {
                    Console.WriteLine("Игрок отключился");
                    break;
                }
            }
        }

        static string SerializeBoard(Game game)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                    sb.Append(game.Board[i, j] + ",");
                sb.AppendLine();
            }
            return sb.ToString();
        }

        static void ApplyMove(Game game, string move)
        {
            string[] parts = move.Split(' ');
            if (parts.Length != 3) return;
            char symbol = parts[0][0];
            int row = int.Parse(parts[1]);
            int col = int.Parse(parts[2]);
            game.MakeMove(row, col, symbol);
        }
    }
}