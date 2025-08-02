using System.Collections.Generic;
using UnityEngine;

namespace _CastleCrafters.Scripts.Castle
{
    /// <summary>
    /// Manages the grid system for castle building placement
    /// </summary>
    public class CastleGrid
    {
        private Vector2Int gridSize;
        private float cellSize;
        private string[,] occupiedCells; // Stores the unique ID of the building occupying each cell
        
        public Vector2Int GridSize => gridSize;
        public float CellSize => cellSize;
        
        public CastleGrid(Vector2Int size, float cellSize)
        {
            this.gridSize = size;
            this.cellSize = cellSize;
            this.occupiedCells = new string[size.x, size.y];
        }
        
        /// <summary>
        /// Check if a building can be placed at the specified position
        /// </summary>
        public bool CanPlaceBuilding(Vector2Int position, Vector2Int buildingSize)
        {
            // Check bounds
            if (position.x < 0 || position.y < 0 || 
                position.x + buildingSize.x > gridSize.x || 
                position.y + buildingSize.y > gridSize.y)
            {
                return false;
            }
            
            // Check if any cells are occupied
            for (int x = 0; x < buildingSize.x; x++)
            {
                for (int y = 0; y < buildingSize.y; y++)
                {
                    if (!string.IsNullOrEmpty(occupiedCells[position.x + x, position.y + y]))
                    {
                        return false;
                    }
                }
            }
            
            return true;
        }
        
        /// <summary>
        /// Mark cells as occupied by a building
        /// </summary>
        public void OccupyCells(Vector2Int position, Vector2Int buildingSize, string buildingId)
        {
            for (int x = 0; x < buildingSize.x; x++)
            {
                for (int y = 0; y < buildingSize.y; y++)
                {
                    occupiedCells[position.x + x, position.y + y] = buildingId;
                }
            }
        }
        
        /// <summary>
        /// Clear cells occupied by a building
        /// </summary>
        public void ClearCells(Vector2Int position, Vector2Int buildingSize)
        {
            for (int x = 0; x < buildingSize.x; x++)
            {
                for (int y = 0; y < buildingSize.y; y++)
                {
                    if (position.x + x < gridSize.x && position.y + y < gridSize.y)
                    {
                        occupiedCells[position.x + x, position.y + y] = null;
                    }
                }
            }
        }
        
        /// <summary>
        /// Get the building ID occupying a specific cell
        /// </summary>
        public string GetCellOccupant(Vector2Int position)
        {
            if (position.x < 0 || position.x >= gridSize.x || 
                position.y < 0 || position.y >= gridSize.y)
            {
                return null;
            }
            
            return occupiedCells[position.x, position.y];
        }
        
        /// <summary>
        /// Check if a specific cell is occupied
        /// </summary>
        public bool IsCellOccupied(Vector2Int position)
        {
            return !string.IsNullOrEmpty(GetCellOccupant(position));
        }
        
        /// <summary>
        /// Get all occupied cells
        /// </summary>
        public List<Vector2Int> GetOccupiedCells()
        {
            var occupiedPositions = new List<Vector2Int>();
            
            for (int x = 0; x < gridSize.x; x++)
            {
                for (int y = 0; y < gridSize.y; y++)
                {
                    if (!string.IsNullOrEmpty(occupiedCells[x, y]))
                    {
                        occupiedPositions.Add(new Vector2Int(x, y));
                    }
                }
            }
            
            return occupiedPositions;
        }
        
        /// <summary>
        /// Find empty cells that can fit a building of the specified size
        /// </summary>
        public List<Vector2Int> FindValidPlacementPositions(Vector2Int buildingSize)
        {
            var validPositions = new List<Vector2Int>();
            
            for (int x = 0; x <= gridSize.x - buildingSize.x; x++)
            {
                for (int y = 0; y <= gridSize.y - buildingSize.y; y++)
                {
                    var position = new Vector2Int(x, y);
                    if (CanPlaceBuilding(position, buildingSize))
                    {
                        validPositions.Add(position);
                    }
                }
            }
            
            return validPositions;
        }
        
        /// <summary>
        /// Get the world position of a grid cell (2D: X,Y coordinates)
        /// </summary>
        public Vector3 GridToWorldPosition(Vector2Int gridPosition)
        {
            return new Vector3(
                gridPosition.x * cellSize,
                gridPosition.y * cellSize,
                0
            );
        }
        
        /// <summary>
        /// Convert world position to grid position (2D: X,Y coordinates)
        /// </summary>
        public Vector2Int WorldToGridPosition(Vector3 worldPosition)
        {
            return new Vector2Int(
                Mathf.RoundToInt(worldPosition.x / cellSize),
                Mathf.RoundToInt(worldPosition.y / cellSize)
            );
        }
        
        /// <summary>
        /// Clear the entire grid
        /// </summary>
        public void ClearGrid()
        {
            for (int x = 0; x < gridSize.x; x++)
            {
                for (int y = 0; y < gridSize.y; y++)
                {
                    occupiedCells[x, y] = null;
                }
            }
        }
    }
} 