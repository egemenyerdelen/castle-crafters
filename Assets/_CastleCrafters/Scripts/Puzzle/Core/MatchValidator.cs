using System.Collections.Generic;
using UnityEngine;
using _CastleCrafters.Scripts.Data.Levels;
using _CastleCrafters.Scripts.Puzzle.Core;

namespace _CastleCrafters.Scripts.Puzzle.Core
{
    /// <summary>
    /// Handles match detection algorithms for the puzzle board
    /// </summary>
    public class MatchValidator : MonoBehaviour
    {
        [Header("Match Settings")]
        [SerializeField] private int minMatchLength = 3;
        [SerializeField] private bool allowDiagonalMatches = false;
        
        [Header("Debug")]
        [SerializeField] private bool debugMode = false;
        
        /// <summary>
        /// Find all matches on the current board
        /// </summary>
        public List<Vector2Int> FindMatches(PuzzleTile[,] tiles, int width, int height)
        {
            List<Vector2Int> allMatches = new List<Vector2Int>();
            HashSet<Vector2Int> matchedPositions = new HashSet<Vector2Int>();
            
            // Find horizontal matches
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width - minMatchLength + 1; x++)
                {
                    var horizontalMatch = FindHorizontalMatch(tiles, x, y, width);
                    if (horizontalMatch.Count >= minMatchLength)
                    {
                        foreach (var pos in horizontalMatch)
                        {
                            if (!matchedPositions.Contains(pos))
                            {
                                matchedPositions.Add(pos);
                                allMatches.Add(pos);
                            }
                        }
                    }
                }
            }
            
            // Find vertical matches
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height - minMatchLength + 1; y++)
                {
                    var verticalMatch = FindVerticalMatch(tiles, x, y, height);
                    if (verticalMatch.Count >= minMatchLength)
                    {
                        foreach (var pos in verticalMatch)
                        {
                            if (!matchedPositions.Contains(pos))
                            {
                                matchedPositions.Add(pos);
                                allMatches.Add(pos);
                            }
                        }
                    }
                }
            }
            
            if (debugMode && allMatches.Count > 0)
            {
                Debug.Log($"[MatchValidator] Found {allMatches.Count} matched tiles");
            }
            
            return allMatches;
        }
        
        /// <summary>
        /// Check if a specific swap would create matches
        /// </summary>
        public bool WouldCreateMatch(PuzzleTile[,] tiles, int width, int height, Vector2Int pos1, Vector2Int pos2)
        {
            if (!IsValidPosition(pos1, width, height) || !IsValidPosition(pos2, width, height))
                return false;
            
            PuzzleTile tile1 = tiles[pos1.x, pos1.y];
            PuzzleTile tile2 = tiles[pos2.x, pos2.y];
            
            if (tile1 == null || tile2 == null)
                return false;
            
            // Temporarily swap tiles
            tiles[pos1.x, pos1.y] = tile2;
            tiles[pos2.x, pos2.y] = tile1;
            
            // Check for matches at both positions
            bool hasMatch = HasMatchAt(tiles, width, height, pos1) || 
                           HasMatchAt(tiles, width, height, pos2);
            
            // Swap back
            tiles[pos1.x, pos1.y] = tile1;
            tiles[pos2.x, pos2.y] = tile2;
            
            return hasMatch;
        }
        
        /// <summary>
        /// Check if there's a match at a specific position
        /// </summary>
        public bool HasMatchAt(PuzzleTile[,] tiles, int width, int height, Vector2Int position)
        {
            if (!IsValidPosition(position, width, height))
                return false;
            
            PuzzleTile centerTile = tiles[position.x, position.y];
            if (centerTile == null)
                return false;
            
            // Check horizontal match
            int horizontalCount = 1;
            horizontalCount += CountMatchingTiles(tiles, width, height, position, Vector2Int.left, centerTile.TileType);
            horizontalCount += CountMatchingTiles(tiles, width, height, position, Vector2Int.right, centerTile.TileType);
            
            if (horizontalCount >= minMatchLength)
                return true;
            
            // Check vertical match
            int verticalCount = 1;
            verticalCount += CountMatchingTiles(tiles, width, height, position, Vector2Int.down, centerTile.TileType);
            verticalCount += CountMatchingTiles(tiles, width, height, position, Vector2Int.up, centerTile.TileType);
            
            return verticalCount >= minMatchLength;
        }
        
        /// <summary>
        /// Get all possible moves that would create matches
        /// </summary>
        public List<(Vector2Int, Vector2Int)> FindPossibleMoves(PuzzleTile[,] tiles, int width, int height)
        {
            List<(Vector2Int, Vector2Int)> possibleMoves = new List<(Vector2Int, Vector2Int)>();
            
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Vector2Int currentPos = new Vector2Int(x, y);
                    
                    // Check adjacent positions
                    Vector2Int[] adjacentOffsets = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };
                    
                    foreach (var offset in adjacentOffsets)
                    {
                        Vector2Int adjacentPos = currentPos + offset;
                        
                        if (WouldCreateMatch(tiles, width, height, currentPos, adjacentPos))
                        {
                            possibleMoves.Add((currentPos, adjacentPos));
                        }
                    }
                }
            }
            
            if (debugMode)
            {
                Debug.Log($"[MatchValidator] Found {possibleMoves.Count} possible moves");
            }
            
            return possibleMoves;
        }
        
        #region Private Methods
        
        private List<Vector2Int> FindHorizontalMatch(PuzzleTile[,] tiles, int startX, int y, int width)
        {
            List<Vector2Int> match = new List<Vector2Int>();
            
            if (tiles[startX, y] == null)
                return match;
            
            TileType targetType = tiles[startX, y].TileType;
            
            // Count consecutive tiles of same type
            for (int x = startX; x < width; x++)
            {
                if (tiles[x, y] == null || tiles[x, y].TileType != targetType)
                    break;
                    
                match.Add(new Vector2Int(x, y));
            }
            
            return match.Count >= minMatchLength ? match : new List<Vector2Int>();
        }
        
        private List<Vector2Int> FindVerticalMatch(PuzzleTile[,] tiles, int x, int startY, int height)
        {
            List<Vector2Int> match = new List<Vector2Int>();
            
            if (tiles[x, startY] == null)
                return match;
            
            TileType targetType = tiles[x, startY].TileType;
            
            // Count consecutive tiles of same type
            for (int y = startY; y < height; y++)
            {
                if (tiles[x, y] == null || tiles[x, y].TileType != targetType)
                    break;
                    
                match.Add(new Vector2Int(x, y));
            }
            
            return match.Count >= minMatchLength ? match : new List<Vector2Int>();
        }
        
        private int CountMatchingTiles(PuzzleTile[,] tiles, int width, int height, Vector2Int startPos, Vector2Int direction, TileType targetType)
        {
            int count = 0;
            Vector2Int currentPos = startPos + direction;
            
            while (IsValidPosition(currentPos, width, height))
            {
                PuzzleTile tile = tiles[currentPos.x, currentPos.y];
                if (tile == null || tile.TileType != targetType)
                    break;
                
                count++;
                currentPos += direction;
            }
            
            return count;
        }
        
        private bool IsValidPosition(Vector2Int position, int width, int height)
        {
            return position.x >= 0 && position.x < width &&
                   position.y >= 0 && position.y < height;
        }
        
        #endregion
    }
}