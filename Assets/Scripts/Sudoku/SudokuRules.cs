public static class SudokuRules
{

    public static bool[,] FindConflicts(int[,] grid, bool[,] editable)
    {
        bool[,] result = new bool[9, 9];

        for (int r = 0; r < 9; r++)
        {
            for (int c = 0; c < 9; c++)
            {
                int v = grid[r, c];
                if (v == 0 || !editable[r, c]) continue;

                result[r, c] = HasDuplicate(grid, r, c, v);
            }
        }

        return result;
    }

    private static bool HasDuplicate(int[,] g, int row, int col, int value)
    {
        for (int i = 0; i < 9; i++)
        {
            if (i != col && g[row, i] == value) return true; // same row
            if (i != row && g[i, col] == value) return true; // same column
        }

        int boxRow = (row / 3) * 3;
        int boxCol = (col / 3) * 3;
        for (int r = boxRow; r < boxRow + 3; r++)
        {
            for (int c = boxCol; c < boxCol + 3; c++)
            {
                if ((r != row || c != col) && g[r, c] == value) return true; // same 3x3 box
            }
        }

        return false;
    }
}
