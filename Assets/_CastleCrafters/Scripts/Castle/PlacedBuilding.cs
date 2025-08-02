using System;
using UnityEngine;

namespace _CastleCrafters.Scripts.Castle
{
    /// <summary>
    /// Represents a building that has been placed in the castle
    /// </summary>
    [System.Serializable]
    public class PlacedBuilding
    {
        [SerializeField] private string uniqueId;
        [SerializeField] private string buildingId;
        [SerializeField] private Vector2Int gridPosition;
        [SerializeField] private int level = 1;
        [SerializeField] private DateTime placementTime;
        [SerializeField] private bool isActive = true;
        
        // Runtime reference (not serialized)
        private GameObject buildingObject;
        
        #region Properties
        
        public string UniqueId
        {
            get => uniqueId;
            set => uniqueId = value;
        }
        
        public string BuildingId
        {
            get => buildingId;
            set => buildingId = value;
        }
        
        public Vector2Int GridPosition
        {
            get => gridPosition;
            set => gridPosition = value;
        }
        
        public int Level
        {
            get => level;
            set => level = Mathf.Max(1, value);
        }
        
        public DateTime PlacementTime
        {
            get => placementTime;
            set => placementTime = value;
        }
        
        public bool IsActive
        {
            get => isActive;
            set => isActive = value;
        }
        
        public GameObject BuildingObject
        {
            get => buildingObject;
            set => buildingObject = value;
        }
        
        #endregion
        
        #region Constructors
        
        public PlacedBuilding()
        {
            uniqueId = Guid.NewGuid().ToString();
            placementTime = DateTime.Now;
        }
        
        public PlacedBuilding(string buildingId, Vector2Int gridPosition)
        {
            this.uniqueId = Guid.NewGuid().ToString();
            this.buildingId = buildingId;
            this.gridPosition = gridPosition;
            this.placementTime = DateTime.Now;
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// Get the time since this building was placed
        /// </summary>
        public TimeSpan GetTimeSincePlacement()
        {
            return DateTime.Now - placementTime;
        }
        
        /// <summary>
        /// Check if this building matches the given building ID
        /// </summary>
        public bool IsOfType(string buildingId)
        {
            return this.buildingId == buildingId;
        }
        
        /// <summary>
        /// Get a string representation of this building
        /// </summary>
        public override string ToString()
        {
            return $"PlacedBuilding[{uniqueId}]: {buildingId} at {gridPosition}, Level {level}";
        }
        
        #endregion
        
        #region Serialization Support
        
        /// <summary>
        /// Convert to a serializable format for saving
        /// </summary>
        public PlacedBuildingData ToSaveData()
        {
            return new PlacedBuildingData
            {
                uniqueId = this.uniqueId,
                buildingId = this.buildingId,
                gridPosition = this.gridPosition,
                level = this.level,
                placementTime = this.placementTime.ToBinary(),
                isActive = this.isActive
            };
        }
        
        /// <summary>
        /// Create from saved data
        /// </summary>
        public static PlacedBuilding FromSaveData(PlacedBuildingData data)
        {
            return new PlacedBuilding
            {
                uniqueId = data.uniqueId,
                buildingId = data.buildingId,
                gridPosition = data.gridPosition,
                level = data.level,
                placementTime = DateTime.FromBinary(data.placementTime),
                isActive = data.isActive
            };
        }
        
        #endregion
    }
    
    /// <summary>
    /// Serializable data structure for saving/loading placed buildings
    /// </summary>
    [System.Serializable]
    public struct PlacedBuildingData
    {
        public string uniqueId;
        public string buildingId;
        public Vector2Int gridPosition;
        public int level;
        public long placementTime; // DateTime as binary
        public bool isActive;
    }
} 