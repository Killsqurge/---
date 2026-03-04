using System;

namespace ZeroApp

{
    public class Bot
    {
        private Random random = new Random();

       
        public (int, int) GetMove(Game game, Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy:
                    return RandomMove(game);

                case Difficulty.Medium:
                    return MediumMove(game);

                case Difficulty.Hard:
                    return BestMove(game);

                default:
                    return RandomMove(game);
            }
        }

        
        private (int, int) RandomMove(Game game)
        {
            int row, col;
            do
            {
                row = random.Next(0, 3);
                col = random.Next(0, 3);
            }
            while (game.Board[row, col] != ' ');

            return (row, col);
        }

        
        private (int, int) MediumMove(Game game)
        {
            // Попытка выиграть, если есть возможность
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    if (game.Board[i, j] == ' ')
                    {
                        game.Board[i, j] = 'O';
                        if (game.CheckWin('O'))
                        {
                            game.Board[i, j] = ' ';
                            return (i, j);
                        }
                        game.Board[i, j] = ' ';
                    }
                }

            
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    if (game.Board[i, j] == ' ')
                    {
                        game.Board[i, j] = 'X';
                        if (game.CheckWin('X'))
                        {
                            game.Board[i, j] = ' ';
                            return (i, j);
                        }
                        game.Board[i, j] = ' ';
                    }
                }

            return RandomMove(game);
        }

        
        private (int, int) BestMove(Game game)
        {
            int bestScore = int.MinValue;
            int bestRow = 0, bestCol = 0;

            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    if (game.Board[i, j] == ' ')
                    {
                        game.Board[i, j] = 'O';
                        int score = Minimax(game, false);
                        game.Board[i, j] = ' ';

                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestRow = i;
                            bestCol = j;
                        }
                    }
                }

            return (bestRow, bestCol);
        }

        
        private int Minimax(Game game, bool isMaximizing)
        {
            if (game.CheckWin('O')) return 1;
            if (game.CheckWin('X')) return -1;
            if (game.IsDraw()) return 0;

            if (isMaximizing)
            {
                int bestScore = int.MinValue;

                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 3; j++)
                    {
                        if (game.Board[i, j] == ' ')
                        {
                            game.Board[i, j] = 'O';
                            int score = Minimax(game, false);
                            game.Board[i, j] = ' ';
                            bestScore = Math.Max(score, bestScore);
                        }
                    }

                return bestScore;
            }
            else
            {
                int bestScore = int.MaxValue;

                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 3; j++)
                    {
                        if (game.Board[i, j] == ' ')
                        {
                            game.Board[i, j] = 'X';
                            int score = Minimax(game, true);
                            game.Board[i, j] = ' ';
                            bestScore = Math.Min(score, bestScore);
                        }
                    }

                return bestScore;
            }
        }
    }
}
