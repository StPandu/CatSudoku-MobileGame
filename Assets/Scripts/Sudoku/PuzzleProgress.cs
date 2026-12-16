using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>
/// A snapshot of a level in progress: the board, which cells are locked, the timer, the
/// hint/undo flags and the undo history. Turns it into a single string for PlayerPrefs and back.
///
/// Format (8 parts joined with '|'):
///   version | 81 puzzle digits | 81 board digits | 81 mask chars | time | usedHint | usedUndo | undo moves
/// puzzle: the puzzle exactly as it was generated (the level's starting cats)
/// board:  the board as the player left it
/// mask:   '1' = player can still edit the cell, '0' = locked (a given cat, or one placed by a hint)
/// undo moves: 3 digits per move (x, y, previous value), oldest first
///
/// TryParse checks the save against the freshly generated puzzle. A corrupted save, or one made
/// for a different puzzle (e.g. after the difficulty table changed), is rejected instead of being
/// loaded into a level it doesn't belong to.
/// </summary>
public class PuzzleProgress
{
    private const string Version = "1";
    private const float MaxSaneTime = 360000f; // 100 hours

    public int[,] board = new int[9, 9];
    public bool[,] editable = new bool[9, 9];
    public float time;
    public bool usedHint;
    public bool usedUndo;
    public List<(int x, int y, int prev)> undoMoves = new List<(int x, int y, int prev)>(); // oldest first

    public static string Serialize(int[,] puzzle, int[,] board, bool[,] editable, float time,
                                   bool usedHint, bool usedUndo,
                                   IList<(int x, int y, int prev)> undoMovesOldestFirst)
    {
        StringBuilder sb = new StringBuilder(384);

        sb.Append(Version).Append('|');
        sb.Append(GridToString(puzzle)).Append('|');
        sb.Append(GridToString(board)).Append('|');

        for (int r = 0; r < 9; r++)
            for (int c = 0; c < 9; c++)
                sb.Append(editable[r, c] ? '1' : '0');
        sb.Append('|');

        sb.Append(time.ToString("F2", CultureInfo.InvariantCulture)).Append('|');
        sb.Append(usedHint ? '1' : '0').Append('|');
        sb.Append(usedUndo ? '1' : '0').Append('|');

        for (int i = 0; i < undoMovesOldestFirst.Count; i++)
        {
            var m = undoMovesOldestFirst[i];
            sb.Append((char)('0' + m.x)).Append((char)('0' + m.y)).Append((char)('0' + m.prev));
        }

        return sb.ToString();
    }

    /// <param name="generated">the puzzle exactly as generated for this level (givens + blanks)</param>
    /// <param name="solution">the level's solution</param>
    public static bool TryParse(string data, int[,] generated, int[,] solution, out PuzzleProgress result)
    {
        result = null;
        if (string.IsNullOrEmpty(data)) return false;

        string[] parts = data.Split('|');
        if (parts.Length != 8 || parts[0] != Version) return false;

        string puzzleStr = parts[1];
        string boardStr = parts[2];
        string maskStr = parts[3];

        // this save must be for exactly this puzzle
        if (puzzleStr != GridToString(generated)) return false;
        if (boardStr.Length != 81 || maskStr.Length != 81) return false;

        PuzzleProgress p = new PuzzleProgress();

        for (int i = 0; i < 81; i++)
        {
            int r = i / 9;
            int c = i % 9;
            int v = boardStr[i] - '0';
            char mask = maskStr[i];

            if (v < 0 || v > 9) return false;
            if (mask != '0' && mask != '1') return false;

            if (generated[r, c] != 0)
            {
                // a given cat must be untouched and locked
                if (v != generated[r, c] || mask != '0') return false;
            }
            else if (mask == '0')
            {
                // a blank that is locked must have been filled by a hint, so it must be correct
                if (v != solution[r, c]) return false;
            }

            p.board[r, c] = v;
            p.editable[r, c] = mask == '1';
        }

        float time;
        if (!float.TryParse(parts[4], NumberStyles.Float, CultureInfo.InvariantCulture, out time)) return false;
        if (float.IsNaN(time) || float.IsInfinity(time) || time < 0f || time > MaxSaneTime) return false;
        p.time = time;

        if (parts[5] != "0" && parts[5] != "1") return false;
        if (parts[6] != "0" && parts[6] != "1") return false;
        p.usedHint = parts[5] == "1";
        p.usedUndo = parts[6] == "1";

        string moves = parts[7];
        if (moves.Length % 3 != 0) return false;

        for (int i = 0; i < moves.Length; i += 3)
        {
            int x = moves[i] - '0';
            int y = moves[i + 1] - '0';
            int prev = moves[i + 2] - '0';

            if (x < 0 || x > 8 || y < 0 || y > 8 || prev < 0 || prev > 9) return false;
            if (generated[y, x] != 0) return false; // moves only ever touch blank cells

            p.undoMoves.Add((x, y, prev));
        }

        result = p;
        return true;
    }

    private static string GridToString(int[,] grid)
    {
        char[] chars = new char[81];
        for (int r = 0; r < 9; r++)
            for (int c = 0; c < 9; c++)
                chars[r * 9 + c] = (char)('0' + grid[r, c]);
        return new string(chars);
    }
}
