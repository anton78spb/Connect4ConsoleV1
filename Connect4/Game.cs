namespace Connect4;

/// <summary>
/// Игровой цикл: человек против компьютера.
/// </summary>
public class Game
{
    private readonly Board _board = new();
    private readonly AiPlayer _ai = new();

    public void Run()
    {
        Console.WriteLine("======================================");
        Console.WriteLine("      CONNECT 4  (Четыре в ряд)       ");
        Console.WriteLine("======================================");
        Console.WriteLine("Поле: 7 колонок x 6 строк.");
        Console.WriteLine("Вы играете за X, компьютер — за O.");
        Console.WriteLine("Введите номер колонки 1..7, 'new' — новая игра, 'exit' — выход.");
        Console.WriteLine();

        while (true)
        {
            try
            {
                StartRound();
            }
            catch (NewGameRequested)
            {
                Console.WriteLine("Начинаем новую игру.");
                continue;
            }

            if (!AskYes("Хотите сыграть ещё раз? (y/n): ", defaultYes: false))
                break;
        }

        Console.WriteLine("Спасибо за игру!");
    }

    private void StartRound()
    {
        _board.Clear();
        PrintDifficultyMenu();

        // Кто ходит первым: человек или компьютер.
        bool humanFirst = AskYes("Вы ходите первым? (y/n): ", defaultYes: true);
        var human = Board.Cell.Player1;
        var ai = Board.Cell.Player2;

        Console.WriteLine();
        Console.WriteLine(_board);

        Board.Cell current = humanFirst ? human : ai;

        while (true)
        {
            if (current == human)
            {
                int col = ReadHumanColumn();
                _board.PlayMove(col, human);
            }
            else
            {
                Console.WriteLine("Компьютер думает...");
                int col = _ai.ChooseColumn(_board, ai); // 0-based
                _board.PlayMove(col, ai);
                Console.WriteLine($"Компьютер выбрал колонку {col + 1}.");
            }

            Console.WriteLine();
            Console.WriteLine(_board);

            if (_board.DidLastMoveWin())
            {
                PrintWinningLine();
                Console.WriteLine(current == human
                    ? "*** ПОБЕДА! Вы выиграли! ***"
                    : "*** Компьютер выиграл. ***");
                return;
            }

            if (!_board.HasAnyMove())
            {
                Console.WriteLine("Ничья — поле заполнено.");
                return;
            }

            current = current == human ? ai : human;
        }
    }

    private void PrintDifficultyMenu()
    {
        Console.WriteLine();
        Console.WriteLine("Выберите сложность:");
        Console.WriteLine("  1 — Легко");
        Console.WriteLine("  2 — Средне");
        Console.WriteLine("  3 — Сложно");
        while (true)
        {
            Console.Write("Сложность [1-3] (по умолчанию 2): ");
            string? s = ReadLine()?.Trim();
            if (string.IsNullOrEmpty(s)) { _ai.Difficulty = Difficulty.Medium; return; }
            switch (s)
            {
                case "1": _ai.Difficulty = Difficulty.Easy; return;
                case "2": _ai.Difficulty = Difficulty.Medium; return;
                case "3": _ai.Difficulty = Difficulty.Hard; return;
                default:
                    Console.WriteLine("Некорректный ввод, попробуйте ещё раз.");
                    break;
            }
        }
    }

    private int ReadHumanColumn()
    {
        while (true)
        {
            Console.Write("Ваш ход, введите колонку (1-7): ");
            string? input = ReadLine()?.Trim();
            if (input is null)
                Environment.Exit(0);

            string low = input.ToLowerInvariant();
            if (low is "exit" or "quit" or "выход")
                Environment.Exit(0);
            if (low is "new" or "новая")
                throw new NewGameRequested();

            if (!int.TryParse(low, out int col) || col < 1 || col > Board.Columns)
            {
                Console.WriteLine("Введите число от 1 до 7 (или 'exit'/'new').");
                continue;
            }
            if (_board.IsColumnFull(col - 1))
            {
                Console.WriteLine($"Колонка {col} заполнена, выберите другую.");
                continue;
            }
            return col - 1;
        }
    }

    private void PrintWinningLine()
    {
        var line = _board.GetWinningLine();
        if (line is null) return;
        var cells = string.Join(", ",
            line.Select(p => $"(колонка {p.Col + 1}, строка {p.Row + 1})"));
        Console.WriteLine($"Победная линия: {cells}");
    }

    private bool AskYes(string prompt, bool defaultYes)
    {
        while (true)
        {
            Console.Write(prompt);
            string? s = ReadLine()?.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(s)) return defaultYes;
            if (s is "y" or "yes" or "д" or "да") return true;
            if (s is "n" or "no" or "н" or "нет") return false;
            Console.WriteLine("Введите y или n.");
        }
    }

    private static string? ReadLine()
    {
        try
        {
            return Console.ReadLine();
        }
        catch (IOException)
        {
            return null; // поток ввода закрыт (например, при запуске без консоли)
        }
    }

    private sealed class NewGameRequested : Exception;
}
