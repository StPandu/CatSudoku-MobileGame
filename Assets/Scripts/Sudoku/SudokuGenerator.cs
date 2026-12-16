using System;
using UnityEngine;

public class SudokuGenerator
{
    private int[,] board = new int[9, 9];
    private System.Random rand;

    public SudokuGenerator(int seed = 0)
    {
        rand = seed == 0 ? new System.Random() : new System.Random(seed);
    }

    public int[,] GenerateFullPuzzle()
    {
        board = new int[9, 9];
        FillBoard();
        return (int[,])board.Clone();
    }

    /// <summary>
    /// Turns a solved board into a puzzle by blanking cells, one at a time, in random order.
    /// A cell is only blanked if the puzzle still has exactly ONE solution, so the player can
    /// never end up with a valid answer the game doesn't recognise.
    /// If the puzzle can't be pushed all the way to 'blanks' without becoming ambiguous,
    /// it simply returns the hardest unique puzzle it reached.
    /// </summary>
    public int[,] CreatePuzzle(int[,] solution, int blanks)
    {
        int[,] puzzle = (int[,])solution.Clone();

        // every cell index 0..80 in random order (Fisher-Yates)
        int[] order = new int[81];
        for (int i = 0; i < 81; i++) order[i] = i;
        for (int i = 80; i > 0; i--)
        {
            int j = rand.Next(i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }

        int removed = 0;
        foreach (int index in order)
        {
            if (removed >= blanks) break;

            int row = index / 9;
            int col = index % 9;
            int backup = puzzle[row, col];

            puzzle[row, col] = 0;

            if (CountSolutions(puzzle, 2) == 1)
                removed++;                 // still unique, keep it blank
            else
                puzzle[row, col] = backup; // would become ambiguous, put it back
        }

        return puzzle;
    }

    private bool FillBoard()
    {
        for (int row = 0; row < 9; row++)
        {
            for (int col = 0; col < 9; col++)
            {
                if (board[row, col] == 0)
                {
                    int[] numbers = ShuffleNumbers();
                    foreach (int num in numbers)
                    {
                        if (IsSafe(row, col, num))
                        {
                            board[row, col] = num;
                            if (FillBoard()) return true;
                            board[row, col] = 0;
                        }
                    }
                    return false;
                }
            }
        }
        return true;
    }

    private bool IsSafe(int row, int col, int num)
    {
        for (int i = 0; i < 9; i++)
            if (board[row, i] == num || board[i, col] == num)
                return false;

        int boxRow = (row / 3) * 3;
        int boxCol = (col / 3) * 3;
        for (int r = 0; r < 3; r++)
            for (int c = 0; c < 3; c++)
                if (board[boxRow + r, boxCol + c] == num)
                    return false;

        return true;
    }

    private int[] ShuffleNumbers()
    {
        int[] nums = { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
        for (int i = 0; i < nums.Length; i++)
        {
            int j = rand.Next(i, nums.Length);
            (nums[i], nums[j]) = (nums[j], nums[i]);
        }
        return nums;
    }

    // ---------------------------------------------------------------------------------
    // Solution counter. Uses bitmasks (bit n set = digit n already used in that row/col/box)
    // and always branches on the empty cell with the fewest candidates, which keeps it fast.
    // The grid is modified while searching but is always restored before returning.
    // ---------------------------------------------------------------------------------

    private int CountSolutions(int[,] grid, int limit)
    {
        int[] rows = new int[9];
        int[] cols = new int[9];
        int[] boxes = new int[9];

        for (int r = 0; r < 9; r++)
        {
            for (int c = 0; c < 9; c++)
            {
                int v = grid[r, c];
                if (v == 0) continue;

                int bit = 1 << v;
                rows[r] |= bit;
                cols[c] |= bit;
                boxes[(r / 3) * 3 + c / 3] |= bit;
            }
        }

        return Solve(grid, rows, cols, boxes, limit);
    }

    private int Solve(int[,] g, int[] rows, int[] cols, int[] boxes, int limit)
    {
        int bestR = -1, bestC = -1, bestCands = 0, bestCount = 10;

        for (int r = 0; r < 9 && bestCount > 1; r++)
        {
            for (int c = 0; c < 9; c++)
            {
                if (g[r, c] != 0) continue;

                int cands = ~(rows[r] | cols[c] | boxes[(r / 3) * 3 + c / 3]) & 0x3FE; // bits 1..9
                int count = CountBits(cands);

                if (count == 0) return 0; // dead end, no digit fits here

                if (count < bestCount)
                {
                    bestCount = count;
                    bestR = r;
                    bestC = c;
                    bestCands = cands;
                    if (count == 1) break;
                }
            }
        }

        if (bestR == -1) return 1; // no empty cells left: one complete solution

        int solutions = 0;
        int box = (bestR / 3) * 3 + bestC / 3;

        for (int v = 1; v <= 9; v++)
        {
            int bit = 1 << v;
            if ((bestCands & bit) == 0) continue;

            g[bestR, bestC] = v;
            rows[bestR] |= bit;
            cols[bestC] |= bit;
            boxes[box] |= bit;

            solutions += Solve(g, rows, cols, boxes, limit);

            g[bestR, bestC] = 0;
            rows[bestR] &= ~bit;
            cols[bestC] &= ~bit;
            boxes[box] &= ~bit;

            if (solutions >= limit) break; // we only care whether there's 0, 1 or "more than one"
        }

        return solutions;
    }

    private static int CountBits(int v)
    {
        int n = 0;
        while (v != 0)
        {
            v &= v - 1;
            n++;
        }
        return n;
    }

    public int[,] GetBoard()
    {
        return (int[,])board.Clone();
    }
}
