using System;

namespace ZeroApp

{
    public class Game
    {
        public char[,] Board { get; private set; }

        public Game()
        {
            Board = new char[3, 3];
            Reset();
        }

        
        public void Reset()
        {
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    Board[i, j] = ' ';
        }

        public void SetBoard(char[,] newBoard)
        {
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    Board[i, j] = newBoard[i, j];
        }

        public bool MakeMove(int row, int col, char player)
        {
            if (Board[row, col] != ' ')
                return false;

            Board[row, col] = player;
            return true;
        }

        
        public bool CheckWin(char player)
        {
            for (int i = 0; i < 3; i++)
            {
                if (Board[i, 0] == player && Board[i, 1] == player && Board[i, 2] == player)
                    return true;

                if (Board[0, i] == player && Board[1, i] == player && Board[2, i] == player)
                    return true;
            }

            if (Board[0, 0] == player && Board[1, 1] == player && Board[2, 2] == player)
                return true;

            if (Board[0, 2] == player && Board[1, 1] == player && Board[2, 0] == player)
                return true;

            return false;
        }

        
       
        public bool IsDraw()
        {
            foreach (char cell in Board)
            {
                if (cell == ' ')
                    return false;
            }
            return true;
        }
    }
}
