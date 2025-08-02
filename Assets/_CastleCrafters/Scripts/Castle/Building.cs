using UnityEngine;
using _CastleCrafters.Scripts.Data.Buildings;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;

namespace _CastleCrafters.Scripts.Castle
{
    /// <summary>
    /// MonoBehaviour component for individual buildings in the castle
    /// Handles interaction, visualization, and animations
    /// </summary>
    public class Building : MonoBehaviour
    {
        [Header("Visual Components")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private GameObject selectionIndicator;
        [SerializeField] private GameObject upgradeIndicator;
        
        [Header("Animation Settings")]
        [SerializeField] private float animationDuration = 0.3f;
        [SerializeField] private AnimationCurve placementCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField] private AnimationCurve upgradeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        
        // Building data
        private PlacedBuilding placedBuilding;
        private BuildingData buildingData;
        private bool isSelected = false;
        private bool isAnimating = false;
        
        // Original scale for animations
        private Vector3 originalScale;
        
        #region Properties
        
        public PlacedBuilding PlacedBuilding => placedBuilding;
        public BuildingData BuildingData => buildingData;
        public bool IsSelected => isSelected;
        public bool IsAnimating => isAnimating;
        
        #endregion
        
        #region Unity Lifecycle
        
        private void Awake()
        {
            // Find components if not assigned
            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();
                
            originalScale = transform.localScale;
        }
        
        private void Start()
        {
            // Play placement animation
            PlayPlacementAnimation();
        }
        
        private void OnMouseDown()
        {
            if (CastleManager.Instance.IsInBuildingMode)
                return;
                
            OnBuildingClicked();
        }
        
        private void OnDestroy()
        {
            // Clean up any running animations
            StopAllCoroutines();
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// Initialize the building with its data
        /// </summary>
        public void Initialize(PlacedBuilding placedBuilding, BuildingData buildingData)
        {
            this.placedBuilding = placedBuilding;
            this.buildingData = buildingData;
            
            UpdateVisual();
            UpdateUpgradeIndicator();
        }
        
        /// <summary>
        /// Update the building's visual representation
        /// </summary>
        public void UpdateVisual()
        {
            if (buildingData == null || placedBuilding == null)
                return;
                
            // Update sprite based on level
            var sprite = buildingData.GetSpriteForLevel(placedBuilding.Level);
            if (spriteRenderer != null && sprite != null)
            {
                spriteRenderer.sprite = sprite;
            }
            
            // Update name
            gameObject.name = $"{buildingData.DisplayName} (Level {placedBuilding.Level})";
        }
        
        /// <summary>
        /// Select this building
        /// </summary>
        public void SelectBuilding()
        {
            if (isSelected)
                return;
                
            isSelected = true;
            
            if (selectionIndicator != null)
                selectionIndicator.SetActive(true);
                
            // Fire event
            EventBus.Instance?.Publish(new ShowUIEvent("BuildingInfo", placedBuilding));
        }
        
        /// <summary>
        /// Deselect this building
        /// </summary>
        public void DeselectBuilding()
        {
            if (!isSelected)
                return;
                
            isSelected = false;
            
            if (selectionIndicator != null)
                selectionIndicator.SetActive(false);
        }
        
        /// <summary>
        /// Attempt to upgrade this building
        /// </summary>
        public void UpgradeBuilding()
        {
            if (CastleManager.Instance == null)
                return;
                
            bool success = CastleManager.Instance.UpgradeBuilding(placedBuilding.UniqueId);
            
            if (success)
            {
                PlayUpgradeAnimation();
                UpdateVisual();
                UpdateUpgradeIndicator();
            }
        }
        
        /// <summary>
        /// Check if this building can be upgraded
        /// </summary>
        public bool CanUpgrade()
        {
            if (buildingData == null || placedBuilding == null)
                return false;
                
            return buildingData.CanUpgrade(placedBuilding.Level);
        }
        
        #endregion
        
        #region Animation Methods
        
        /// <summary>
        /// Play the placement animation when building is first placed
        /// </summary>
        private void PlayPlacementAnimation()
        {
            if (isAnimating)
                return;
                
            StartCoroutine(PlayPlacementAnimationCoroutine());
        }
        
        /// <summary>
        /// Play the upgrade animation when building is upgraded
        /// </summary>
        private void PlayUpgradeAnimation()
        {
            if (isAnimating)
                return;
                
            StartCoroutine(PlayUpgradeAnimationCoroutine());
        }
        
        private System.Collections.IEnumerator PlayPlacementAnimationCoroutine()
        {
            isAnimating = true;
            
            // Start from small scale
            transform.localScale = Vector3.zero;
            
            float elapsed = 0f;
            while (elapsed < animationDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / animationDuration;
                float curveValue = placementCurve.Evaluate(t);
                
                transform.localScale = Vector3.Lerp(Vector3.zero, originalScale, curveValue);
                
                yield return null;
            }
            
            transform.localScale = originalScale;
            isAnimating = false;
        }
        
        private System.Collections.IEnumerator PlayUpgradeAnimationCoroutine()
        {
            isAnimating = true;
            
            float elapsed = 0f;
            Vector3 bounceScale = originalScale * 1.2f;
            
            // Scale up then back down
            while (elapsed < animationDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / animationDuration;
                float curveValue = upgradeCurve.Evaluate(t);
                
                if (t < 0.5f)
                {
                    // Scale up
                    transform.localScale = Vector3.Lerp(originalScale, bounceScale, curveValue * 2f);
                }
                else
                {
                    // Scale back down
                    transform.localScale = Vector3.Lerp(bounceScale, originalScale, (curveValue - 0.5f) * 2f);
                }
                
                yield return null;
            }
            
            transform.localScale = originalScale;
            isAnimating = false;
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnBuildingClicked()
        {
            // Deselect other buildings first
            var allBuildings = FindObjectsByType<Building>(FindObjectsSortMode.None);
            foreach (var building in allBuildings)
            {
                if (building != this)
                    building.DeselectBuilding();
            }
            
            // Select this building
            SelectBuilding();
            
            Debug.Log($"Selected building: {buildingData?.DisplayName} (Level {placedBuilding?.Level})");
        }
        
        #endregion
        
        #region Helper Methods
        
        private void UpdateUpgradeIndicator()
        {
            if (upgradeIndicator == null)
                return;
                
            bool canUpgrade = CanUpgrade();
            upgradeIndicator.SetActive(canUpgrade);
        }
        
        #endregion
        
        #region Debug
        
        private void OnDrawGizmos()
        {
            if (placedBuilding == null || buildingData == null)
                return;
                
            // Draw grid outline
            Gizmos.color = isSelected ? Color.yellow : Color.white;
            Vector3 center = transform.position;
            Vector3 size = new Vector3(
                buildingData.GridSize.x * CastleManager.Instance.CellSize,
                0.1f,
                buildingData.GridSize.y * CastleManager.Instance.CellSize
            );
            
            Gizmos.DrawWireCube(center + size * 0.5f, size);
        }
        
        #endregion
    }
} 