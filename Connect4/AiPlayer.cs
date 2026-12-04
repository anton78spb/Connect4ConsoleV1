namespace Connect4;

public enum Difficulty
{
    Easy,     // случайные ходы + мгновенная победа/блокировка одного хода
    Medium,   // минимакс, глубина 4
    Hard,     // минимакс, глубина 7
}

/// <summary>
/// Компьютерный игрок: минимакс с альфа-бета отсечением и эвристической оценкой позиции.
/// </summary>
public class AiPlayer
{
    private const int WinScore = 1_000_000;

    private static readonly int[] MoveOrder = { 3, 2, 4, 1, 5, 0, 6 }; // центр раньше

    private readonly Random _rng = new();
    public Difficulty Difficulty { get; set; } = Difficulty.Medium;

    /// <summary>Выбирает колонку для хода компьютера.</summary>
    public int ChooseColumn(Board board, Board.Cell ai)
    {
        Board.Cell human = Opposite(ai);

        // 1. Немедленная победа.
        foreach (int c in MoveOrder)
            if (!board.IsColumnFull(c) && board.WouldWin(c, ai))
                return c;

        // 2. Обязательная блокировка угрозы соперника.
        foreach (int c in MoveOrder)
            if (!board.IsColumnFull(c) && board.WouldWin(c, human))
                return c;

        // 3. Лёгкий уровень — иначе случайный допустимый ход.
        if (Difficulty == Difficulty.Easy)
            return RandomMove(board);

        int depth = Difficulty == Difficulty.Medium ? 4 : 7;
        return AlphaBetaSearch(board, ai, human, depth);
    }

    private int RandomMove(Board board)
    {
        var moves = new List<int>();
        for (int c = 0; c < Board.Columns; c++)
            if (!board.IsColumnFull(c)) moves.Add(c);
        return moves[_rng.Next(moves.Count)];
    }

    private int AlphaBetaSearch(Board board, Board.Cell ai, Board.Cell human, int maxDepth)
    {
        int bestScore = int.MinValue;
        int bestCol = -1;
        var candidates = new List<int>();

        foreach (int c in MoveOrder)
        {
            if (board.IsColumnFull(c)) continue;

            board.PlayMove(c, ai);
            int score = MinValue(board, ai, human, maxDepth - 1, int.MinValue, int.MaxValue);
            board.UndoMove();

            if (score > bestScore)
            {
                bestScore = score;
                candidates.Clear();
                candidates.Add(c);
            }
            else if (score == bestScore)
            {
                candidates.Add(c);
            }
        }

        if (bestCol < 0 && candidates.Count > 0)
            bestCol = candidates[_rng.Next(candidates.Count)];
        if (bestCol < 0)
            bestCol = RandomMove(board); // поле почти заполнено
        return bestCol;
    }

    // Ходит компьютер (максимизирующая сторона уже сделала ход, теперь ходит человек).
    private int MinValue(Board board, Board.Cell ai, Board.Cell human, int depth, int alpha, int beta)
    {
        if (board.DidLastMoveWin()) return WinScore + depth;      // ai выиграл
        if (board.IsFull) return 0;
        if (depth <= 0) return Evaluate(board, ai, human);

        int value = int.MaxValue;
        foreach (int c in MoveOrder)
        {
            if (board.IsColumnFull(c)) continue;
            board.PlayMove(c, human);
            value = Math.Min(value, MaxValue(board, ai, human, depth - 1, alpha, beta));
            board.UndoMove();
            if (value <= alpha) break;
            beta = Math.Min(beta, value);
        }
        return value;
    }

    private int MaxValue(Board board, Board.Cell ai, Board.Cell human, int depth, int alpha, int beta)
    {
        if (board.DidLastMoveWin()) return -(WinScore + depth);   // human выиграл
        if (board.IsFull) return 0;
        if (depth <= 0) return Evaluate(board, ai, human);

        int value = int.MinValue;
        foreach (int c in MoveOrder)
        {
            if (board.IsColumnFull(c)) continue;
            board.PlayMove(c, ai);
            value = Math.Max(value, MinValue(board, ai, human, depth - 1, alpha, beta));
            board.UndoMove();
            if (value >= beta) break;
            alpha = Math.Max(alpha, value);
        }
        return value;
    }

    /// <summary>Эвристика: сумма оценок всех окон длиной 4.</summary>
    private static int Evaluate(Board board, Board.Cell ai, Board.Cell human)
    {
        int score = 0;
        (int dr, int dc)[] dirs = { (0, 1), (1, 0), (1, 1), (1, -1) };

        for (int r = 0; r < Board.Rows; r++)
        {
            for (int c = 0; c < Board.Columns; c++)
            {
                foreach (var (dr, dc) in dirs)
                {
                    int er = r + (Board.WinLength - 1) * dr;
                    int ec = c + (Board.WinLength - 1) * dc;
                    if (er < 0 || er >= Board.Rows || ec < 0 || ec >= Board.Columns)
                        continue;

                    int mine = 0, theirs = 0;
                    for (int i = 0; i < Board.WinLength; i++)
                    {
                        var cell = board[r + i * dr, c + i * dc];
                        if (cell == ai) mine++;
                        else if (cell == human) theirs++;
                    }

                    if (mine > 0 && theirs == 0) score += WindowScore(mine);
                    else if (theirs > 0 && mine == 0) score -= WindowScore(theirs);
                }
            }
        }

        // Небольшое поощрение контроля центра.
        for (int r = 0; r < Board.Rows; r++)
        {
            if (board[r, 3] == ai) score += 3;
            else if (board[r, 3] == human) score -= 3;
        }
        return score;
    }

    private static int WindowScore(int count) => count switch
    {
        1 => 1,
        2 => 10,
        3 => 100,
        _ => 1000,
    };

    private static Board.Cell Opposite(Board.Cell c) =>
        c == Board.Cell.Player1 ? Board.Cell.Player2 : Board.Cell.Player1;
}
