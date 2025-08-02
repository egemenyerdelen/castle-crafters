using System.Collections.Generic;
using UnityEngine;
using _CastleCrafters.Scripts.Data.Levels;
using _CastleCrafters.Scripts.Puzzle.Core;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;

namespace _CastleCrafters.Scripts.Puzzle.Board
{
    /// <summary>
    /// Manages the puzzle board grid and tile operations
    /// </summary>
    public class PuzzleBoard : MonoBehaviour
    {
        [Header("Board Setup")]
        [SerializeField] private GameObject tilePrefab;
        [SerializeField] private Transform tilesParent;
        [SerializeField] private float tileSpacing = 1.1f;
        [SerializeField] private Vector3 boardOffset = Vector3.zero;
        
        [Header("Animation")]
        [SerializeField] private float fallSpeed = 8f;
        [SerializeField] private float matchDelay = 0.5f;
        [SerializeField] private float refillDelay = 0.3f;
        
        [Header("Debug")]
        [SerializeField] private bool debugMode = false;
        [SerializeField] private bool showGridGizmos = false;
        
        // Board data
        private PuzzleLevelData currentLevelData;
        private PuzzleTile[,] tiles;
        private int boardWidth;
        private int boardHeight;
        
        // State tracking
        private bool isProcessingMatches = false;
        private List<Vector2Int> lastMatchedTiles = new List<Vector2Int>();
        
        #region Properties
        
        public int BoardWidth => boardWidth;
        public int BoardHeight => boardHeight;
        public bool IsProcessing => isProcessingMatches;
        public PuzzleTile[,] Tiles => tiles;
        
        #endregion
        
        #region Unity Lifecycle
        
        private void Awake()
        {
            if (tilesParent == null)
                tilesParent = transform;
        }
        
        #endregion
        
        #region Public Interface
        
        /// <summary>
        /// Initialize the board with level data
        /// </summary>
        public void InitializeBoard(PuzzleLevelData levelData)
        {
            currentLevelData = levelData;
            boardWidth = levelData.BoardWidth;
            boardHeight = levelData.BoardHeight;
            
            // Clear existing board
            ClearBoard();
            
            // Create new board
            CreateBoard();
            
            // Fill with initial tiles
            FillBoard();
            
            // Remove any initial matches
            StartCoroutine(RemoveInitialMatches());
            
            if (debugMode)
                Debug.Log($"[PuzzleBoard] Initialized {boardWidth}x{boardHeight} board");
        }
        
        /// <summary>
        /// Swap two tiles and check for matches
        /// </summary>
        public bool SwapTiles(Vector2Int pos1, Vector2Int pos2)
        {
            if (!IsValidPosition(pos1) || !IsValidPosition(pos2))
            {
                if (debugMode)
                    Debug.Log($"[PuzzleBoard] Invalid positions for swap: {pos1}, {pos2}");
                return false;
            }
                
            if (isProcessingMatches)
            {
                if (debugMode)
                    Debug.Log("[PuzzleBoard] Cannot swap while processing matches");
                return false;
            }
            
            PuzzleTile tile1 = tiles[pos1.x, pos1.y];
            PuzzleTile tile2 = tiles[pos2.x, pos2.y];
            
            if (tile1 == null || tile2 == null)
            {
                if (debugMode)
                    Debug.Log($"[PuzzleBoard] Cannot swap - one or both tiles are null at positions {pos1}, {pos2}");
                return false;
            }
            
            if (!tile1.CanSwapWith(tile2))
            {
                if (debugMode)
                    Debug.Log($"[PuzzleBoard] Tiles cannot be swapped: {pos1} <-> {pos2}");
                return false;
            }
            
            // Perform the swap
            PerformSwap(tile1, tile2);
            
            // Check for matches after swap
            StartCoroutine(ProcessMatchesAfterSwap(pos1, pos2));
            
            return true;
        }
        
        /// <summary>
        /// Get tile at specific grid position
        /// </summary>
        public PuzzleTile GetTile(Vector2Int position)
        {
            if (!IsValidPosition(position))
                return null;
                
            return tiles[position.x, position.y];
        }
        
        /// <summary>
        /// Get tile at specific grid coordinates
        /// </summary>
        public PuzzleTile GetTile(int x, int y)
        {
            return GetTile(new Vector2Int(x, y));
        }
        
        /// <summary>
        /// Convert world position to grid position
        /// </summary>
        public Vector2Int WorldToGrid(Vector3 worldPos)
        {
            Vector3 localPos = worldPos - boardOffset - transform.position;
            int x = Mathf.RoundToInt(localPos.x / tileSpacing);
            int y = Mathf.RoundToInt(localPos.y / tileSpacing);
            return new Vector2Int(x, y);
        }
        
        /// <summary>
        /// Convert grid position to world position
        /// </summary>
        public Vector3 GridToWorld(Vector2Int gridPos)
        {
            return new Vector3(
                gridPos.x * tileSpacing,
                gridPos.y * tileSpacing,
                0f
            ) + boardOffset + transform.position;
        }
        
        #endregion
        
        #region Private Methods
        
        private void ClearBoard()
        {
            if (tiles != null)
            {
                for (int x = 0; x < boardWidth; x++)
                {
                    for (int y = 0; y < boardHeight; y++)
                    {
                        if (tiles[x, y] != null)
                        {
                            DestroyImmediate(tiles[x, y].gameObject);
                        }
                    }
                }
            }
            
            // Clear any remaining children
            foreach (Transform child in tilesParent)
            {
                DestroyImmediate(child.gameObject);
            }
        }
        
        private void CreateBoard()
        {
            tiles = new PuzzleTile[boardWidth, boardHeight];
        }
        
        private void FillBoard()
        {
            for (int x = 0; x < boardWidth; x++)
            {
                for (int y = 0; y < boardHeight; y++)
                {
                    CreateTile(x, y);
                }
            }
        }
        
        private void CreateTile(int x, int y)
        {
            if (tilePrefab == null)
            {
                Debug.LogError("[PuzzleBoard] Tile prefab is not assigned!");
                return;
            }
            
            Vector2Int gridPos = new Vector2Int(x, y);
            Vector3 worldPos = GridToWorld(gridPos);
            
            GameObject tileObj = Instantiate(tilePrefab, worldPos, Quaternion.identity, tilesParent);
            PuzzleTile tile = tileObj.GetComponent<PuzzleTile>();
            
            if (tile == null)
            {
                Debug.LogError("[PuzzleBoard] Tile prefab doesn't have PuzzleTile component!");
                DestroyImmediate(tileObj);
                return;
            }
            
            // Choose random tile type from available types
            TileType randomType = GetRandomTileType();
            tile.Initialize(randomType, gridPos, worldPos);
            
            tiles[x, y] = tile;
            
            if (debugMode)
                Debug.Log($"[PuzzleBoard] Created tile at ({x}, {y}) with type {randomType}");
        }
        
        private TileType GetRandomTileType()
        {
            if (currentLevelData?.AvailableTileTypes == null || currentLevelData.AvailableTileTypes.Length == 0)
            {
                return TileType.Wood; // Default fallback
            }
            
            int randomIndex = Random.Range(0, currentLevelData.AvailableTileTypes.Length);
            return currentLevelData.AvailableTileTypes[randomIndex];
        }
        
        private bool IsValidPosition(Vector2Int position)
        {
            return position.x >= 0 && position.x < boardWidth &&
                   position.y >= 0 && position.y < boardHeight;
        }
        
        private void PerformSwap(PuzzleTile tile1, PuzzleTile tile2)
        {
            if (tile1 == null || tile2 == null)
            {
                Debug.LogError("[PuzzleBoard] Cannot perform swap - one or both tiles are null!");
                return;
            }
            
            Vector2Int pos1 = tile1.GridPosition;
            Vector2Int pos2 = tile2.GridPosition;
            Vector3 worldPos1 = GridToWorld(pos1);
            Vector3 worldPos2 = GridToWorld(pos2);
            
            // Update tile positions
            tile1.MoveTo(pos2, worldPos2);
            tile2.MoveTo(pos1, worldPos1);
            
            // Update grid array
            tiles[pos1.x, pos1.y] = tile2;
            tiles[pos2.x, pos2.y] = tile1;
            
            if (debugMode)
                Debug.Log($"[PuzzleBoard] Swapped tiles: ({pos1.x}, {pos1.y}) <-> ({pos2.x}, {pos2.y})");
        }
        
        #endregion
        
        #region Match Processing
        
        private System.Collections.IEnumerator RemoveInitialMatches()
        {
            isProcessingMatches = true; // Set processing flag to prevent premature game end
            
            yield return new WaitForSeconds(0.5f); // Let tiles settle
            
            while (HasMatches())
            {
                var matches = FindAllMatches();
                ProcessMatches(matches); // Changed from RemoveMatches to ProcessMatches to award score
                yield return new WaitForSeconds(matchDelay);
                DropTiles();
                yield return new WaitForSeconds(refillDelay);
                RefillBoard();
                yield return new WaitForSeconds(refillDelay);
            }
            
            isProcessingMatches = false; // Clear processing flag when done
        }
        
        private System.Collections.IEnumerator ProcessMatchesAfterSwap(Vector2Int pos1, Vector2Int pos2)
        {
            isProcessingMatches = true;
            
            yield return new WaitForSeconds(0.2f); // Wait for swap animation
            
            // Check if the swap created any matches
            if (!HasMatches())
            {
                // No matches, swap back
                PuzzleTile tile1 = tiles[pos2.x, pos2.y]; // Note: positions are swapped now
                PuzzleTile tile2 = tiles[pos1.x, pos1.y];
                
                if (tile1 != null && tile2 != null)
                {
                    PerformSwap(tile1, tile2);
                    
                    if (debugMode)
                        Debug.Log("[PuzzleBoard] No matches found, swapping back");
                }
                else
                {
                    Debug.LogWarning("[PuzzleBoard] Cannot swap back - tiles are null. This may indicate a timing issue.");
                }
                    
                isProcessingMatches = false;
                yield break;
            }
            
            // Process cascading matches
            while (HasMatches())
            {
                var matches = FindAllMatches();
                ProcessMatches(matches);
                yield return new WaitForSeconds(matchDelay);
                DropTiles();
                yield return new WaitForSeconds(refillDelay);
                RefillBoard();
                yield return new WaitForSeconds(refillDelay);
            }
            
            isProcessingMatches = false;
        }
        
        private bool HasMatches()
        {
            return FindAllMatches().Count > 0;
        }
        
        private List<Vector2Int> FindAllMatches()
        {
            var matchValidator = GetComponent<MatchValidator>();
            if (matchValidator == null)
            {
                matchValidator = gameObject.AddComponent<MatchValidator>();
            }
            
            return matchValidator.FindMatches(tiles, boardWidth, boardHeight);
        }
        
        private void ProcessMatches(List<Vector2Int> matches)
        {
            if (matches.Count == 0) return;
            
            // Calculate score
            int baseScore = currentLevelData?.BaseMatchScore ?? 100;
            int totalScore = baseScore * matches.Count;
            
            // Broadcast match event
            EventBus.Instance?.Publish(new MatchMadeEvent(matches.Count, totalScore, matches.Count > 3));
            
            // Remove matched tiles
            RemoveMatches(matches);
            
            lastMatchedTiles = new List<Vector2Int>(matches);
            
            if (debugMode)
                Debug.Log($"[PuzzleBoard] Processed match of {matches.Count} tiles for {totalScore} points");
        }
        
        private void RemoveMatches(List<Vector2Int> matches)
        {
            foreach (var pos in matches)
            {
                if (IsValidPosition(pos) && tiles[pos.x, pos.y] != null)
                {
                    tiles[pos.x, pos.y].SetMatched(true);
                    StartCoroutine(DestroyTileAfterAnimation(tiles[pos.x, pos.y]));
                    tiles[pos.x, pos.y] = null;
                }
            }
        }
        
        private System.Collections.IEnumerator DestroyTileAfterAnimation(PuzzleTile tile)
        {
            while (tile != null && tile.IsAnimating)
            {
                yield return null;
            }
            
            if (tile != null)
            {
                Destroy(tile.gameObject);
            }
        }
        
        private void DropTiles()
        {
            for (int x = 0; x < boardWidth; x++)
            {
                // Compact column
                int writeIndex = 0;
                for (int y = 0; y < boardHeight; y++)
                {
                    if (tiles[x, y] != null)
                    {
                        if (writeIndex != y)
                        {
                            tiles[x, writeIndex] = tiles[x, y];
                            tiles[x, y] = null;
                            
                            Vector2Int newGridPos = new Vector2Int(x, writeIndex);
                            Vector3 newWorldPos = GridToWorld(newGridPos);
                            tiles[x, writeIndex].MoveTo(newGridPos, newWorldPos);
                        }
                        writeIndex++;
                    }
                }
            }
        }
        
        private void RefillBoard()
        {
            for (int x = 0; x < boardWidth; x++)
            {
                for (int y = 0; y < boardHeight; y++)
                {
                    if (tiles[x, y] == null)
                    {
                        CreateTile(x, y);
                        
                        // Start tiles above the board for falling animation
                        Vector3 startPos = GridToWorld(new Vector2Int(x, boardHeight + (boardHeight - y)));
                        tiles[x, y].transform.position = startPos;
                        tiles[x, y].MoveTo(new Vector2Int(x, y), GridToWorld(new Vector2Int(x, y)));
                    }
                }
            }
        }
        
        #endregion
        
        #region Debug Visualization
        
        private void OnDrawGizmos()
        {
            if (!showGridGizmos) return;
            
            if (boardWidth > 0 && boardHeight > 0)
            {
                Gizmos.color = Color.white;
                
                for (int x = 0; x <= boardWidth; x++)
                {
                    Vector3 start = GridToWorld(new Vector2Int(x, 0)) - Vector3.right * tileSpacing * 0.5f;
                    Vector3 end = GridToWorld(new Vector2Int(x, boardHeight - 1)) + Vector3.up * tileSpacing * 0.5f;
                    Gizmos.DrawLine(start, end);
                }
                
                for (int y = 0; y <= boardHeight; y++)
                {
                    Vector3 start = GridToWorld(new Vector2Int(0, y)) - Vector3.up * tileSpacing * 0.5f;
                    Vector3 end = GridToWorld(new Vector2Int(boardWidth - 1, y)) + Vector3.right * tileSpacing * 0.5f;
                    Gizmos.DrawLine(start, end);
                }
            }
        }
        
        #endregion
    }
}