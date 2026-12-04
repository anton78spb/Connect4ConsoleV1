namespace Connect4;

/// <summary>
/// Игровое поле «Четыре в ряд» (7 колонок x 6 строк).
/// cells[row, col], row 0 — нижняя строка (фишки падают вниз).
/// </summary>
public class Board
{
    public const int Columns = 7;
    public const int Rows = 6;
    public const int WinLength = 4;

    public enum Cell : byte
    {
        Empty = 0,
        Player1 = 1, // человек (X)
        Player2 = 2, // компьютер (O)
    }

    private readonly Cell[,] _cells = new Cell[Rows, Columns];
    private readonly List<(int Col, int Row)> _moveStack = new();

    /// <summary>Количество занятых клеток в колонке (= индекс следующей свободной строки).</summary>
    public int[] HeightByColumn { get; private set; } = new int[Columns];

    public int MoveCount => _moveStack.Count;

    /// <summary>Последний ход (колонка, строка) или null.</summary>
    public (int Col, int Row)? LastMove =>
        _moveStack.Count > 0 ? _moveStack[^1] : null;

    public Cell this[int row, int col] => _cells[row, col];

    /// <summary>Очистка поля для новой игры.</summary>
    public void Clear()
    {
        Array.Clear(_cells, 0, _cells.Length);
        Array.Clear(HeightByColumn, 0, HeightByColumn.Length);
        _moveStack.Clear();
    }

    public bool IsColumnFull(int col) =>
        (uint)col >= Columns || HeightByColumn[col] >= Rows;

    public bool IsEmptyColumn(int col) =>
        (uint)col < Columns && HeightByColumn[col] == 0;

    public bool IsFull
    {
        get
        {
            for (int c = 0; c < Columns; c++)
                if (!IsColumnFull(c)) return false;
            return true;
        }
    }

    public bool HasAnyMove() => !IsFull;

    /// <summary>Ход: бросить фишку в колонку. Возвращает номер строки либо null, если ход невозможен.</summary>
    public int? PlayMove(int col, Cell cell)
    {
        if (cell == Cell.Empty || IsColumnFull(col))
            return null;

        int row = HeightByColumn[col];
        _cells[row, col] = cell;
        HeightByColumn[col] = row + 1;
        _moveStack.Add((col, row));
        return row;
    }

    /// <summary>Отмена последнего хода (для поиска с отсечением).</summary>
    public void UndoMove()
    {
        if (_moveStack.Count == 0)
            throw new InvalidOperationException("Нет хода для отмены.");
        var (col, row) = _moveStack[^1];
        _moveStack.RemoveAt(_moveStack.Count - 1);
        _cells[row, col] = Cell.Empty;
        HeightByColumn[col]--;
    }

    /// <summary>Выигрывает ли игрок, чей ход был последним (проверка через последний ход).</summary>
    public bool DidLastMoveWin()
    {
        if (LastMove is not { } m) return false;
        return CheckWinAt(m.Row, m.Col);
    }

    /// <summary>Есть ли линия из 4+ одного цвета, проходящая через клетку (row, col).</summary>
    public bool CheckWinAt(int row, int col)
    {
        Cell p = _cells[row, col];
        if (p == Cell.Empty) return false;

        return CountDirection(row, col, 0, 1, p) >= WinLength   // горизонталь
            || CountDirection(row, col, 1, 0, p) >= WinLength   // вертикаль
            || CountDirection(row, col, 1, 1, p) >= WinLength   // диагональ \
            || CountDirection(row, col, 1, -1, p) >= WinLength; // диагональ /
    }

    private int CountDirection(int row, int col, int dr, int dc, Cell p)
    {
        int count = 1;
        for (int r = row + dr, c = col + dc; InBounds(r, c) && _cells[r, c] == p; r += dr, c += dc)
            count++;
        for (int r = row - dr, c = col - dc; InBounds(r, c) && _cells[r, c] == p; r -= dr, c -= dc)
            count++;
        return count;
    }

    private static bool InBounds(int row, int col) =>
        (uint)row < Rows && (uint)col < Columns;

    /// <summary>Приведёт ли ход в колонку к победе игрока (эмуляция хода без изменения стека).</summary>
    public bool WouldWin(int col, Cell player)
    {
        if (IsColumnFull(col)) return false;
        int row = HeightByColumn[col];
        _cells[row, col] = player;
        bool win = CheckWinAt(row, col);
        _cells[row, col] = Cell.Empty;
        return win;
    }

    /// <summary>Победная линия (4+ клетки), проходящая через последний ход, или null.</summary>
    public IReadOnlyList<(int Row, int Col)>? GetWinningLine()
    {
        if (LastMove is not { } m) return null;
        Cell p = _cells[m.Row, m.Col];
        if (p == Cell.Empty) return null;

        (int dr, int dc)[] dirs = { (0, 1), (1, 0), (1, 1), (1, -1) };
        foreach (var (dr, dc) in dirs)
        {
            var line = new List<(int, int)> { (m.Row, m.Col) };
            for (int r = m.Row + dr, c = m.Col + dc; InBounds(r, c) && _cells[r, c] == p; r += dr, c += dc)
                line.Add((r, c));
            for (int r = m.Row - dr, c = m.Col - dc; InBounds(r, c) && _cells[r, c] == p; r -= dr, c -= dc)
                line.Insert(0, (r, c));
            if (line.Count >= WinLength)
                return line;
        }
        return null;
    }

    public override string ToString()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("  1 2 3 4 5 6 7");
        for (int r = Rows - 1; r >= 0; r--)
        {
            sb.Append(r + 1).Append(' ');
            for (int c = 0; c < Columns; c++)
            {
                char ch = _cells[r, c] switch
                {
                    Cell.Player1 => 'X',
                    Cell.Player2 => 'O',
                    _ => '.',
                };
                sb.Append(ch).Append(' ');
            }
            sb.Append('|');
            sb.AppendLine();
        }
        sb.AppendLine(" -------------");
        return sb.ToString();
    }
}
