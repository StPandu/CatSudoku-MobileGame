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

    public int[,] GetBoard()
    {
        return (int[,])board.Clone();
    }
}
