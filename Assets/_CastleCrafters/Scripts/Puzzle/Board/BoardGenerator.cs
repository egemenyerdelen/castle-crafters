using System.Collections.Generic;
using UnityEngine;
using _CastleCrafters.Scripts.Data.Levels;
using _CastleCrafters.Scripts.Puzzle.Core;

namespace _CastleCrafters.Scripts.Puzzle.Board
{
    /// <summary>
    /// Generates puzzle boards with specific patterns and ensures solvability
    /// </summary>
    public class BoardGenerator : MonoBehaviour
    {
        [Header("Generation Settings")]
        [SerializeField] private int maxGenerationAttempts = 100;
        [SerializeField] private bool ensureNoInitialMatches = true;
        [SerializeField] private bool guaranteeSolvability = true;
        
        [Header("Debug")]
        [SerializeField] private bool debugMode = false;
        
        /// <summary>
        /// Generate a new board layout
        /// </summary>
        public TileType[,] GenerateBoard(PuzzleLevelData levelData)
        {
            int width = levelData.BoardWidth;
            int height = levelData.BoardHeight;
            TileType[] availableTypes = levelData.AvailableTileTypes;
            
            TileType[,] board = new TileType[width, height];
            
            int attempts = 0;
            bool validBoard = false;
            
            while (!validBoard && attempts < maxGenerationAttempts)
            {
                // Fill board with random tiles
                FillBoardRandomly(board, width, height, availableTypes);
                
                // Check if board meets criteria
                validBoard = IsBoardValid(board, width, height, levelData);
                attempts++;
            }
            
            if (!validBoard)
            {
                Debug.LogWarning($"[BoardGenerator] Could not generate valid board after {maxGenerationAttempts} attempts");
            }
            else if (debugMode)
            {
                Debug.Log($"[BoardGenerator] Generated valid board in {attempts} attempts");
            }
            
            return board;
        }
        
        /// <summary>
        /// Check if a board has possible moves
        /// </summary>
        public bool HasPossibleMoves(TileType[,] board, int width, int height)
        {
            // Create temporary tile array for match validator
            PuzzleTile[,] tempTiles = new PuzzleTile[width, height];
            
            // We'll just check the logic without actual tile objects
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Vector2Int currentPos = new Vector2Int(x, y);
                    
                    // Check adjacent swaps
                    Vector2Int[] adjacentOffsets = { Vector2Int.right, Vector2Int.up };
                    
                    foreach (var offset in adjacentOffsets)
                    {
                        Vector2Int adjacentPos = currentPos + offset;
                        
                        if (IsValidPosition(adjacentPos, width, height))
                        {
                            if (WouldCreateMatch(board, width, height, currentPos, adjacentPos))
                            {
                                return true;
                            }
                        }
                    }
                }
            }
            
            return false;
        }
        
        /// <summary>
        /// Shuffle the board while maintaining no initial matches
        /// </summary>
        public void ShuffleBoard(TileType[,] board, int width, int height, TileType[] availableTypes)
        {
            int attempts = 0;
            
            do
            {
                // Randomly shuffle positions
                for (int i = 0; i < width * height; i++)
                {
                    int x1 = Random.Range(0, width);
                    int y1 = Random.Range(0, height);
                    int x2 = Random.Range(0, width);
                    int y2 = Random.Range(0, height);
                    
                    // Swap tiles
                    TileType temp = board[x1, y1];
                    board[x1, y1] = board[x2, y2];
                    board[x2, y2] = temp;
                }
                
                attempts++;
            } while (HasInitialMatches(board, width, height) && attempts < maxGenerationAttempts);
            
            if (debugMode)
            {
                Debug.Log($"[BoardGenerator] Shuffled board in {attempts} attempts");
            }
        }
        
        #region Private Methods
        
        private void FillBoardRandomly(TileType[,] board, int width, int height, TileType[] availableTypes)
        {
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    TileType tileType;
                    
                    if (ensureNoInitialMatches)
                    {
                        tileType = GetSafeTileType(board, x, y, availableTypes);
                    }
                    else
                    {
                        tileType = availableTypes[Random.Range(0, availableTypes.Length)];
                    }
                    
                    board[x, y] = tileType;
                }
            }
        }
        
        private TileType GetSafeTileType(TileType[,] board, int x, int y, TileType[] availableTypes)
        {
            List<TileType> safeTiles = new List<TileType>(availableTypes);
            
            // Remove tile types that would create immediate matches
            for (int i = safeTiles.Count - 1; i >= 0; i--)
            {
                TileType testType = safeTiles[i];
                
                if (WouldCreateMatchAt(board, x, y, testType))
                {
                    safeTiles.RemoveAt(i);
                }
            }
            
            // If no safe tiles, return random (fallback)
            if (safeTiles.Count == 0)
            {
                return availableTypes[Random.Range(0, availableTypes.Length)];
            }
            
            return safeTiles[Random.Range(0, safeTiles.Count)];
        }
        
        private bool WouldCreateMatchAt(TileType[,] board, int x, int y, TileType tileType)
        {
            // Check horizontal match
            int horizontalCount = 1;
            
            // Count left
            for (int i = x - 1; i >= 0 && board[i, y] == tileType; i--)
            {
                horizontalCount++;
            }
            
            // Count right
            for (int i = x + 1; i < board.GetLength(0) && board[i, y] == tileType; i++)
            {
                horizontalCount++;
            }
            
            if (horizontalCount >= 3)
                return true;
            
            // Check vertical match
            int verticalCount = 1;
            
            // Count down
            for (int i = y - 1; i >= 0 && board[x, i] == tileType; i--)
            {
                verticalCount++;
            }
            
            // Count up
            for (int i = y + 1; i < board.GetLength(1) && board[x, i] == tileType; i++)
            {
                verticalCount++;
            }
            
            return verticalCount >= 3;
        }
        
        private bool IsBoardValid(TileType[,] board, int width, int height, PuzzleLevelData levelData)
        {
            // Check no initial matches
            if (ensureNoInitialMatches && HasInitialMatches(board, width, height))
            {
                return false;
            }
            
            // Check solvability
            if (guaranteeSolvability && !HasPossibleMoves(board, width, height))
            {
                return false;
            }
            
            return true;
        }
        
        private bool HasInitialMatches(TileType[,] board, int width, int height)
        {
            // Check horizontal matches
            for (int y = 0; y < height; y++)
            {
                int count = 1;
                TileType currentType = board[0, y];
                
                for (int x = 1; x < width; x++)
                {
                    if (board[x, y] == currentType)
                    {
                        count++;
                        if (count >= 3)
                            return true;
                    }
                    else
                    {
                        count = 1;
                        currentType = board[x, y];
                    }
                }
            }
            
            // Check vertical matches
            for (int x = 0; x < width; x++)
            {
                int count = 1;
                TileType currentType = board[x, 0];
                
                for (int y = 1; y < height; y++)
                {
                    if (board[x, y] == currentType)
                    {
                        count++;
                        if (count >= 3)
                            return true;
                    }
                    else
                    {
                        count = 1;
                        currentType = board[x, y];
                    }
                }
            }
            
            return false;
        }
        
        private bool WouldCreateMatch(TileType[,] board, int width, int height, Vector2Int pos1, Vector2Int pos2)
        {
            // Temporarily swap
            TileType temp = board[pos1.x, pos1.y];
            board[pos1.x, pos1.y] = board[pos2.x, pos2.y];
            board[pos2.x, pos2.y] = temp;
            
            // Check for matches at both positions
            bool hasMatch = WouldCreateMatchAt(board, pos1.x, pos1.y, board[pos1.x, pos1.y]) ||
                           WouldCreateMatchAt(board, pos2.x, pos2.y, board[pos2.x, pos2.y]);
            
            // Swap back
            temp = board[pos1.x, pos1.y];
            board[pos1.x, pos1.y] = board[pos2.x, pos2.y];
            board[pos2.x, pos2.y] = temp;
            
            return hasMatch;
        }
        
        private bool IsValidPosition(Vector2Int position, int width, int height)
        {
            return position.x >= 0 && position.x < width &&
                   position.y >= 0 && position.y < height;
        }
        
        #endregion
    }
}