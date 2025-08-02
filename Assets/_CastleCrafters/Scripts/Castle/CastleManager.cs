using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using _CastleCrafters.Scripts.Core;
using _CastleCrafters.Scripts.Core.Managers;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;
using _CastleCrafters.Scripts.Data.Buildings;

namespace _CastleCrafters.Scripts.Castle
{
    /// <summary>
    /// Manages the castle building system, placement, and progression
    /// </summary>
    public class CastleManager : Singleton<CastleManager>
    {
        [Header("Castle Configuration")]
        [SerializeField] private Vector2Int castleGridSize = new Vector2Int(20, 20);
        [SerializeField] private float cellSize = 1f;
        [SerializeField] private Transform castleParent;
        
        [Header("Building Data")]
        [SerializeField] private BuildingData[] availableBuildings;
        [SerializeField] private BuildingData[] starterBuildings;
        
        [Header("Visual Settings")]
        [SerializeField] private Material placementPreviewMaterial;
        [SerializeField] private Color validPlacementColor = Color.green;
        [SerializeField] private Color invalidPlacementColor = Color.red;
        
        // Castle state
        private CastleGrid _castleGrid;
        private Dictionary<string, PlacedBuilding> _placedBuildings;
        private Dictionary<string, BuildingData> _buildingDataLookup;
        private TokenInventory _tokenInventory;
        
        // Building placement state
        private BuildingData _currentBuildingToPlace;
        private GameObject _placementPreview;
        private bool _isInBuildingMode = false;
        private Vector2Int _currentPreviewPosition = Vector2Int.zero;
        
        #region Properties
        
        public Vector2Int CastleGridSize => castleGridSize;
        public float CellSize => cellSize;
        public bool IsInBuildingMode => _isInBuildingMode;
        public CastleGrid CastleGrid => _castleGrid;
        public IReadOnlyDictionary<string, PlacedBuilding> PlacedBuildings => _placedBuildings;
        public Vector2Int CurrentPreviewPosition => _currentPreviewPosition;
        public BuildingData[] AvailableBuildings => availableBuildings;
        
        #endregion
        
        #region Unity Lifecycle
        
        protected override void Awake()
        {
            base.Awake();
            
            // Initialize systems
            _castleGrid = new CastleGrid(castleGridSize, cellSize);
            _placedBuildings = new Dictionary<string, PlacedBuilding>();
            _buildingDataLookup = new Dictionary<string, BuildingData>();
            
            // Setup building data lookup
            if (availableBuildings != null)
            {
                foreach (var building in availableBuildings)
                {
                    if (building != null)
                        _buildingDataLookup[building.BuildingId] = building;
                }
            }
        }
        
        private void Start()
        {
            // Get token inventory reference
            _tokenInventory = TokenInventory.Instance;
            
            // Subscribe to events
            EventBus.Instance?.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            
            // Load castle state
            LoadCastleState();
            
            // Place starter buildings if this is a new game
            if (_placedBuildings.Count == 0)
            {
                PlaceStarterBuildings();
            }
        }
        
        protected override void OnDestroy()
        {
            base.OnDestroy();
            
            // Unsubscribe from events
            if (EventBus.Instance != null)
            {
                EventBus.Instance.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            }
        }
        
        #endregion
        
        #region Building Placement
        
        /// <summary>
        /// Start building placement mode
        /// </summary>
        public void StartBuildingPlacement(string buildingId)
        {
            Debug.Log($"[CastleManager] StartBuildingPlacement called for: {buildingId}");
            
            if (!_buildingDataLookup.TryGetValue(buildingId, out var buildingData))
            {
                Debug.LogError($"[CastleManager] Building data not found for ID: {buildingId}");
                Debug.LogError($"[CastleManager] Available building IDs: {string.Join(", ", _buildingDataLookup.Keys)}");
                return;
            }
            
            Debug.Log($"[CastleManager] Found building data for: {buildingData.DisplayName}");
            
            if (!CanAffordBuilding(buildingData))
            {
                Debug.LogWarning($"[CastleManager] Cannot afford building: {buildingId}");
                LogAffordabilityDetails(buildingData);
                EventBus.Instance?.Publish(new ShowUIEvent("InsufficientResources", buildingData));
                return;
            }
            
            Debug.Log($"[CastleManager] Player can afford building: {buildingData.DisplayName}");
            
            // If already in building mode, cancel the previous one
            if (_isInBuildingMode)
            {
                Debug.Log($"[CastleManager] Cancelling previous building placement");
                CancelBuildingPlacement();
            }
            
            _currentBuildingToPlace = buildingData;
            _isInBuildingMode = true;
            
            CreatePlacementPreview();
            
            Debug.Log($"[CastleManager] Successfully started placement mode for: {buildingData.DisplayName}");
        }
        
        /// <summary>
        /// Log detailed affordability information for debugging
        /// </summary>
        private void LogAffordabilityDetails(BuildingData buildingData)
        {
            if (_tokenInventory == null)
            {
                Debug.LogError("[CastleManager] TokenInventory is null!");
                return;
            }
            
            var cost = buildingData.GetUpgradeCost(0); // Level 0->1 is building cost
            if (cost == null)
            {
                Debug.Log($"[CastleManager] {buildingData.DisplayName} has no cost (should be free)");
                return;
            }
            
            Debug.Log($"[CastleManager] Affordability check for {buildingData.DisplayName}:");
            
            // Check gold
            var currentGold = _tokenInventory.GetTokenAmount(ResourceType.Gold);
            var requiredGold = cost.GoldCost;
            bool canAffordGold = currentGold >= requiredGold;
            Debug.Log($"  Gold: {currentGold}/{requiredGold} - {(canAffordGold ? "✅" : "❌")}");
            
            // Check resources
            foreach (var resourceCost in cost.ResourceCosts)
            {
                var currentAmount = _tokenInventory.GetTokenAmount(resourceCost.ResourceType);
                var requiredAmount = resourceCost.Amount;
                bool canAffordResource = currentAmount >= requiredAmount;
                Debug.Log($"  {resourceCost.ResourceType}: {currentAmount}/{requiredAmount} - {(canAffordResource ? "✅" : "❌")}");
            }
        }
        
        /// <summary>
        /// Cancel building placement mode
        /// </summary>
        public void CancelBuildingPlacement()
        {
            _isInBuildingMode = false;
            _currentBuildingToPlace = null;
            _currentPreviewPosition = Vector2Int.zero;
            
            if (_placementPreview != null)
            {
                Destroy(_placementPreview);
                _placementPreview = null;
            }
            
            Debug.Log("Cancelled building placement");
        }
        
        /// <summary>
        /// Attempt to place the current building at the specified grid position
        /// </summary>
        public bool TryPlaceBuilding(Vector2Int gridPosition)
        {
            if (!_isInBuildingMode || _currentBuildingToPlace == null)
                return false;
                
            if (!CanPlaceBuildingAt(_currentBuildingToPlace, gridPosition))
                return false;
                
            // Store building name for debug log before nulling it
            string buildingName = _currentBuildingToPlace.DisplayName;
                
            // Deduct resources
            if (!DeductBuildingCost(_currentBuildingToPlace))
            {
                Debug.LogError("Failed to deduct building cost");
                return false;
            }
            
            // Create and place the building
            var placedBuilding = CreatePlacedBuilding(_currentBuildingToPlace, gridPosition);
            _placedBuildings[placedBuilding.UniqueId] = placedBuilding;
            
            // Mark grid cells as occupied
            _castleGrid.OccupyCells(gridPosition, _currentBuildingToPlace.GridSize, placedBuilding.UniqueId);
            
            // Fire events
            EventBus.Instance?.Publish(new BuildingPlacedEvent(_currentBuildingToPlace.BuildingId, 1));
            
            // Play audio and effects
            PlayBuildingPlacementEffects(_currentBuildingToPlace, gridPosition);
            
            // End placement mode
            CancelBuildingPlacement();
            
            // Save castle state
            SaveCastleState();
            
            Debug.Log($"Successfully placed {buildingName} at {gridPosition}");
            return true;
        }
        
        /// <summary>
        /// Check if a building can be placed at the specified position
        /// </summary>
        public bool CanPlaceBuildingAt(BuildingData buildingData, Vector2Int gridPosition)
        {
            if (buildingData == null)
                return false;
                
            return _castleGrid.CanPlaceBuilding(gridPosition, buildingData.GridSize);
        }
        
        /// <summary>
        /// Update the placement preview position to a specific grid position
        /// </summary>
        public void UpdatePlacementPreviewPosition(Vector2Int gridPosition)
        {
            if (!_isInBuildingMode || _placementPreview == null)
                return;
                
            _currentPreviewPosition = gridPosition;
            
            // Update the visual position
            var worldPosition = GridToWorldPosition(gridPosition);
            _placementPreview.transform.position = worldPosition;
            
            // Update the preview material based on placement validity
            UpdatePlacementPreviewAppearance(gridPosition);
        }
        
        /// <summary>
        /// Move the placement preview to a specific grid position (public method for UI/external calls)
        /// </summary>
        public void MovePlacementPreviewTo(Vector2Int gridPosition)
        {
            if (!_isInBuildingMode)
            {
                Debug.LogWarning("Cannot move placement preview - not in building mode");
                return;
            }
                
            // Ensure the position is within grid bounds
            gridPosition.x = Mathf.Clamp(gridPosition.x, 0, castleGridSize.x - 1);
            gridPosition.y = Mathf.Clamp(gridPosition.y, 0, castleGridSize.y - 1);
            
            UpdatePlacementPreviewPosition(gridPosition);
            
            Debug.Log($"Moved placement preview to {gridPosition}");
        }
        
        /// <summary>
        /// Update the appearance of the placement preview based on placement validity
        /// </summary>
        private void UpdatePlacementPreviewAppearance(Vector2Int gridPosition)
        {
            if (_placementPreview == null || _currentBuildingToPlace == null)
                return;
                
            bool canPlace = CanPlaceBuildingAt(_currentBuildingToPlace, gridPosition);
            Color previewColor = canPlace ? validPlacementColor : invalidPlacementColor;
            
            var renderers = _placementPreview.GetComponentsInChildren<Renderer>();
            foreach (var renderer in renderers)
            {
                var materials = renderer.materials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] != null)
                    {
                        materials[i].color = previewColor;
                    }
                }
                renderer.materials = materials;
            }
        }
        
        #endregion
        
        #region Building Management
        
        /// <summary>
        /// Upgrade a building by its unique ID
        /// </summary>
        public bool UpgradeBuilding(string uniqueBuildingId)
        {
            if (!_placedBuildings.TryGetValue(uniqueBuildingId, out var placedBuilding))
            {
                Debug.LogError($"Building not found: {uniqueBuildingId}");
                return false;
            }
            
            var buildingData = _buildingDataLookup[placedBuilding.BuildingId];
            
            if (!buildingData.CanUpgrade(placedBuilding.Level))
            {
                Debug.Log($"Building {uniqueBuildingId} is already at max level");
                return false;
            }
            
            var upgradeCost = buildingData.GetUpgradeCost(placedBuilding.Level);
            if (!CanAffordUpgrade(upgradeCost))
            {
                Debug.Log($"Cannot afford upgrade for building: {uniqueBuildingId}");
                EventBus.Instance?.Publish(new ShowUIEvent("InsufficientResources", upgradeCost));
                return false;
            }
            
            // Deduct upgrade cost
            if (!DeductUpgradeCost(upgradeCost))
            {
                Debug.LogError("Failed to deduct upgrade cost");
                return false;
            }
            
            // Upgrade the building
            int previousLevel = placedBuilding.Level;
            placedBuilding.Level++;
            
            // Update visual representation
            UpdateBuildingVisual(placedBuilding);
            
            // Give level rewards
            var reward = buildingData.GetLevelReward(placedBuilding.Level);
            if (reward != null)
            {
                GiveBuildingReward(reward);
            }
            
            // Fire events
            EventBus.Instance?.Publish(new BuildingUpgradedEvent(placedBuilding.BuildingId, previousLevel, placedBuilding.Level));
            
            // Play audio and effects
            PlayBuildingUpgradeEffects(buildingData, placedBuilding.GridPosition);
            
            // Save castle state
            SaveCastleState();
            
            Debug.Log($"Successfully upgraded {buildingData.DisplayName} to level {placedBuilding.Level}");
            return true;
        }
        
        /// <summary>
        /// Get building information by unique ID
        /// </summary>
        public PlacedBuilding GetPlacedBuilding(string uniqueBuildingId)
        {
            _placedBuildings.TryGetValue(uniqueBuildingId, out var building);
            return building;
        }
        
        /// <summary>
        /// Get all buildings of a specific type
        /// </summary>
        public List<PlacedBuilding> GetBuildingsOfType(string buildingId)
        {
            return _placedBuildings.Values.Where(b => b.BuildingId == buildingId).ToList();
        }
        
        /// <summary>
        /// Get the building data for a specific building ID
        /// </summary>
        public BuildingData GetBuildingData(string buildingId)
        {
            return _buildingDataLookup.TryGetValue(buildingId, out var buildingData) ? buildingData : null;
        }
        
        #endregion
        
        #region Resource Management
        
        private bool CanAffordBuilding(BuildingData buildingData)
        {
            var baseCost = buildingData.GetUpgradeCost(0); // Level 0 to 1 is building cost
            if (baseCost == null)
                return true; // Free building
                
            return CanAffordUpgrade(baseCost);
        }
        
        private bool CanAffordUpgrade(BuildingCost cost)
        {
            if (cost == null)
                return true;
                
            if (_tokenInventory == null)
            {
                Debug.LogWarning("TokenInventory is null - cannot check affordability");
                return false;
            }
                
            // Check gold cost
            if (cost.GoldCost > 0 && _tokenInventory.GetTokenAmount(ResourceType.Gold) < cost.GoldCost)
                return false;
                
            // Check resource costs
            foreach (var resourceCost in cost.ResourceCosts)
            {
                if (_tokenInventory.GetTokenAmount(resourceCost.ResourceType) < resourceCost.Amount)
                    return false;
            }
            
            return true;
        }
        
        private bool DeductBuildingCost(BuildingData buildingData)
        {
            var baseCost = buildingData.GetUpgradeCost(0);
            if (baseCost == null)
                return true; // Free building
                
            return DeductUpgradeCost(baseCost);
        }
        
        private bool DeductUpgradeCost(BuildingCost cost)
        {
            if (cost == null)
                return true;
                
            if (_tokenInventory == null)
            {
                Debug.LogWarning("TokenInventory is null - cannot deduct cost");
                return false;
            }
                
            // Deduct gold
            if (cost.GoldCost > 0)
            {
                if (!_tokenInventory.SpendTokens(ResourceType.Gold, cost.GoldCost))
                    return false;
            }
            
            // Deduct resources
            foreach (var resourceCost in cost.ResourceCosts)
            {
                if (!_tokenInventory.SpendTokens(resourceCost.ResourceType, resourceCost.Amount))
                {
                    // Rollback previous deductions if this fails
                    // TODO: Implement proper transaction system
                    Debug.LogError("Failed to deduct resource cost - transaction system needed");
                    return false;
                }
            }
            
            return true;
        }
        
        private void GiveBuildingReward(BuildingReward reward)
        {
            // Give experience
            if (reward.ExperienceReward > 0)
            {
                _tokenInventory.AddTokens(ResourceType.Experience, reward.ExperienceReward);
            }
            
            // Give resource rewards
            if (reward.ResourceRewards != null)
            {
                foreach (var resourceReward in reward.ResourceRewards)
                {
                    _tokenInventory.AddTokens(resourceReward.ResourceType, resourceReward.Amount);
                }
            }
        }
        
        #endregion
        
        #region Visual Management
        
        private void CreatePlacementPreview()
        {
            if (_currentBuildingToPlace?.BuildingPrefab == null)
                return;
                
            _placementPreview = Instantiate(_currentBuildingToPlace.BuildingPrefab, castleParent);
            
            // Make it semi-transparent
            var renderers = _placementPreview.GetComponentsInChildren<Renderer>();
            foreach (var tempRenderer in renderers)
            {
                var materials = tempRenderer.materials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (placementPreviewMaterial != null)
                    {
                        materials[i] = placementPreviewMaterial;
                    }
                    else
                    {
                        // Fallback: make semi-transparent
                        var color = materials[i].color;
                        color.a = 0.5f;
                        materials[i].color = color;
                    }
                }
                tempRenderer.materials = materials;
            }
            
            // Disable colliders
            var colliders = _placementPreview.GetComponentsInChildren<Collider>();
            foreach (var tempCollider in colliders)
            {
                tempCollider.enabled = false;
            }
            
            // Set initial position at center of grid
            _currentPreviewPosition = new Vector2Int(castleGridSize.x / 2, castleGridSize.y / 2);
            UpdatePlacementPreviewPosition(_currentPreviewPosition);
        }
        
        private PlacedBuilding CreatePlacedBuilding(BuildingData buildingData, Vector2Int gridPosition)
        {
            var uniqueId = System.Guid.NewGuid().ToString();
            
            var placedBuilding = new PlacedBuilding
            {
                UniqueId = uniqueId,
                BuildingId = buildingData.BuildingId,
                GridPosition = gridPosition,
                Level = 1,
                PlacementTime = System.DateTime.Now
            };
            
            // Create the visual GameObject
            if (buildingData.BuildingPrefab != null)
            {
                var buildingObject = Instantiate(buildingData.BuildingPrefab, castleParent);
                buildingObject.name = $"{buildingData.DisplayName} ({uniqueId})";
                
                // Position it correctly
                var worldPosition = GridToWorldPosition(gridPosition);
                buildingObject.transform.position = worldPosition;
                
                // Store reference
                placedBuilding.BuildingObject = buildingObject;
                
                // Add BuildingComponent for interaction
                var buildingComponent = buildingObject.GetComponent<Building>();
                if (buildingComponent == null)
                {
                    buildingComponent = buildingObject.AddComponent<Building>();
                }
                buildingComponent.Initialize(placedBuilding, buildingData);
            }
            
            return placedBuilding;
        }
        
        private void UpdateBuildingVisual(PlacedBuilding placedBuilding)
        {
            if (placedBuilding.BuildingObject == null)
                return;
                
            var buildingData = _buildingDataLookup[placedBuilding.BuildingId];
            var sprite = buildingData.GetSpriteForLevel(placedBuilding.Level);
            
            var spriteRenderer = placedBuilding.BuildingObject.GetComponent<SpriteRenderer>();
            if (spriteRenderer != null && sprite != null)
            {
                spriteRenderer.sprite = sprite;
            }
        }
        
        #endregion
        
        #region Audio & Effects
        
        private void PlayBuildingPlacementEffects(BuildingData buildingData, Vector2Int gridPosition)
        {
            var worldPosition = GridToWorldPosition(gridPosition);
            
            // Play audio
            if (buildingData.PlacementSound != null)
            {
                AudioSource.PlayClipAtPoint(buildingData.PlacementSound, worldPosition);
            }
            
            // Play visual effect
            if (buildingData.PlacementEffect != null)
            {
                var effect = Instantiate(buildingData.PlacementEffect, castleParent);
                effect.transform.position = worldPosition;
            }
        }
        
        private void PlayBuildingUpgradeEffects(BuildingData buildingData, Vector2Int gridPosition)
        {
            var worldPosition = GridToWorldPosition(gridPosition);
            
            // Play audio
            if (buildingData.UpgradeSound != null)
            {
                AudioSource.PlayClipAtPoint(buildingData.UpgradeSound, worldPosition);
            }
            
            // Play visual effect
            if (buildingData.UpgradeEffect != null)
            {
                var effect = Instantiate(buildingData.UpgradeEffect, castleParent);
                effect.transform.position = worldPosition;
            }
        }
        
        #endregion
        
        #region Utility Methods
        
        public Vector3 GridToWorldPosition(Vector2Int gridPosition)
        {
            return new Vector3(
                gridPosition.x * cellSize,
                gridPosition.y * cellSize,
                0
            );
        }
        
        public Vector2Int WorldToGridPosition(Vector3 worldPosition)
        {
            // Convert world position to grid position with proper rounding (2D: X,Y instead of X,Z)
            int gridX = Mathf.FloorToInt((worldPosition.x + cellSize * 0.5f) / cellSize);
            int gridY = Mathf.FloorToInt((worldPosition.y + cellSize * 0.5f) / cellSize);
            
            // Clamp to grid bounds
            gridX = Mathf.Clamp(gridX, 0, castleGridSize.x - 1);
            gridY = Mathf.Clamp(gridY, 0, castleGridSize.y - 1);
            
            return new Vector2Int(gridX, gridY);
        }
        
        #endregion
        
        #region Initialization
        
        private void PlaceStarterBuildings()
        {
            if (starterBuildings == null || starterBuildings.Length == 0)
                return;
                
            // Place starter buildings at predefined positions
            var positions = new Vector2Int[]
            {
                new Vector2Int(5, 5),
                new Vector2Int(8, 5),
                new Vector2Int(5, 8)
            };
            
            for (int i = 0; i < Mathf.Min(starterBuildings.Length, positions.Length); i++)
            {
                var buildingData = starterBuildings[i];
                if (buildingData != null && CanPlaceBuildingAt(buildingData, positions[i]))
                {
                    var placedBuilding = CreatePlacedBuilding(buildingData, positions[i]);
                    _placedBuildings[placedBuilding.UniqueId] = placedBuilding;
                    _castleGrid.OccupyCells(positions[i], buildingData.GridSize, placedBuilding.UniqueId);
                    
                    Debug.Log($"Placed starter building: {buildingData.DisplayName}");
                }
            }
            
            SaveCastleState();
        }
        
        #endregion
        
        #region Save/Load
        
        private void SaveCastleState()
        {
            try
            {
                var castleData = new CastleSaveData
                {
                    buildings = new List<PlacedBuildingData>()
                };
                
                foreach (var building in _placedBuildings.Values)
                {
                    castleData.buildings.Add(building.ToSaveData());
                }
                
                string json = JsonUtility.ToJson(castleData, true);
                PlayerPrefs.SetString("CastleSaveData", json);
                PlayerPrefs.Save();
                
                Debug.Log($"Castle state saved with {castleData.buildings.Count} buildings");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to save castle state: {e.Message}");
            }
        }
        
        private void LoadCastleState()
        {
            try
            {
                string json = PlayerPrefs.GetString("CastleSaveData", "");
                if (string.IsNullOrEmpty(json))
                {
                    Debug.Log("No castle save data found");
                    return;
                }
                
                var castleData = JsonUtility.FromJson<CastleSaveData>(json);
                if (castleData?.buildings == null)
                {
                    Debug.Log("Invalid castle save data");
                    return;
                }
                
                foreach (var buildingData in castleData.buildings)
                {
                    // Check if building data exists for this building ID
                    if (!_buildingDataLookup.TryGetValue(buildingData.buildingId, out var buildingDataAsset))
                    {
                        Debug.LogWarning($"Building data not found for ID: {buildingData.buildingId}. Skipping building.");
                        continue;
                    }
                    
                    var placedBuilding = PlacedBuilding.FromSaveData(buildingData);
                    
                    // Create the visual GameObject
                    if (buildingDataAsset.BuildingPrefab != null)
                    {
                        var buildingObject = Instantiate(buildingDataAsset.BuildingPrefab, castleParent);
                        buildingObject.name = $"{buildingDataAsset.DisplayName} ({placedBuilding.UniqueId})";
                        
                        // Position it correctly
                        var worldPosition = GridToWorldPosition(placedBuilding.GridPosition);
                        buildingObject.transform.position = worldPosition;
                        
                        // Store reference
                        placedBuilding.BuildingObject = buildingObject;
                        
                        // Add BuildingComponent for interaction
                        var buildingComponent = buildingObject.GetComponent<Building>();
                        if (buildingComponent == null)
                        {
                            buildingComponent = buildingObject.AddComponent<Building>();
                        }
                        buildingComponent.Initialize(placedBuilding, buildingDataAsset);
                        
                        // Update the visual sprite to match the building level
                        UpdateBuildingVisual(placedBuilding);
                    }
                    
                    _placedBuildings[placedBuilding.UniqueId] = placedBuilding;
                    _castleGrid.OccupyCells(placedBuilding.GridPosition, buildingDataAsset.GridSize, placedBuilding.UniqueId);
                }
                
                Debug.Log($"Castle state loaded with {castleData.buildings.Count} buildings");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to load castle state: {e.Message}");
            }
        }
        
        #endregion
        
        #region Progress Management
        
        /// <summary>
        /// Clear all placed buildings and reset castle state
        /// </summary>
        public void ResetCastleProgress()
        {
            // Destroy all existing building GameObjects
            foreach (var placedBuilding in _placedBuildings.Values)
            {
                if (placedBuilding.BuildingObject != null)
                {
                    Destroy(placedBuilding.BuildingObject);
                }
            }
            
            // Clear dictionaries
            _placedBuildings.Clear();
            _castleGrid.ClearGrid();
            
            // Clear save data
            PlayerPrefs.DeleteKey("CastleSaveData");
            PlayerPrefs.Save();
            
            // Place starter buildings
            PlaceStarterBuildings();
            
            Debug.Log("[CastleManager] Castle progress has been reset");
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnGameStateChanged(GameStateChangedEvent eventData)
        {
            // Handle game state changes if needed
            if (eventData.NewState == GameState.Building)
            {
                // Entering building mode
            }
            else if (eventData.PreviousState == GameState.Building)
            {
                // Exiting building mode
                CancelBuildingPlacement();
            }
        }
        
        #endregion
        
        #region Debug Helpers
        
        /// <summary>
        /// Debug method to check for null variables that commonly cause issues
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public void DebugCheckNullVariables()
        {
            Debug.Log("=== CastleManager Debug Check ===");
            Debug.Log($"_castleGrid: {(_castleGrid == null ? "NULL" : "OK")}");
            Debug.Log($"_placedBuildings: {(_placedBuildings == null ? "NULL" : "OK")}");
            Debug.Log($"_buildingDataLookup: {(_buildingDataLookup == null ? "NULL" : "OK")}");
            Debug.Log($"_tokenInventory: {(_tokenInventory == null ? "NULL" : "OK")}");
            Debug.Log($"_currentBuildingToPlace: {(_currentBuildingToPlace == null ? "NULL" : "OK")}");
            Debug.Log($"_placementPreview: {(_placementPreview == null ? "NULL" : "OK")}");
            Debug.Log($"castleParent: {(castleParent == null ? "NULL" : "OK")}");
            Debug.Log($"_isInBuildingMode: {_isInBuildingMode}");
            Debug.Log($"_currentPreviewPosition: {_currentPreviewPosition}");
            
            if (_tokenInventory == null)
            {
                Debug.LogWarning("TokenInventory.Instance is null - this will cause resource-related errors");
            }
            
            if (_currentBuildingToPlace == null && _isInBuildingMode)
            {
                Debug.LogError("In building mode but _currentBuildingToPlace is null!");
            }
            
            if (_placementPreview == null && _isInBuildingMode)
            {
                Debug.LogError("In building mode but _placementPreview is null!");
            }
        }
        
        #endregion
    }
    
    /// <summary>
    /// Serializable data structure for saving castle state
    /// </summary>
    [System.Serializable]
    public class CastleSaveData
    {
        public List<PlacedBuildingData> buildings;
    }
} 