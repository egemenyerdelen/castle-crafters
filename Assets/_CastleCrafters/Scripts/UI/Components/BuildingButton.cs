using UnityEngine;
using UnityEngine.UI;
using TMPro;
using _CastleCrafters.Scripts.Data.Buildings;
using _CastleCrafters.Scripts.Core.Managers;
using _CastleCrafters.Scripts.Events.GameEvents;

namespace _CastleCrafters.Scripts.UI.Components
{
    /// <summary>
    /// UI component for individual building selection buttons
    /// </summary>
    public class BuildingButton : MonoBehaviour
    {
        [Header("UI Components")]
        [SerializeField] private Button button;
        [SerializeField] private Image buildingIcon;
        [SerializeField] private TextMeshProUGUI buildingNameText;
        [SerializeField] private TextMeshProUGUI costText;
        [SerializeField] private GameObject insufficientResourcesIndicator;
        
        [Header("Visual States")]
        [SerializeField] private Color affordableColor = Color.white;
        [SerializeField] private Color unaffordableColor = Color.gray;
        
        private BuildingData _buildingData;
        private System.Action<BuildingData> _onBuildingSelected;
        
        private void Awake()
        {
            // Auto-assign components if not set
            if (button == null)
                button = GetComponent<Button>();
            if (buildingIcon == null)
                buildingIcon = GetComponentInChildren<Image>();
            if (buildingNameText == null)
                buildingNameText = GetComponentInChildren<TextMeshProUGUI>();
        }
        
        private void Start()
        {
            // Setup button click
            if (button != null)
            {
                button.onClick.AddListener(OnButtonClick);
            }
        }
        
        private void OnDestroy()
        {
            // Cleanup
            if (button != null)
            {
                button.onClick.RemoveListener(OnButtonClick);
            }
        }
        
        /// <summary>
        /// Initialize the building button with data and callback
        /// </summary>
        public void Initialize(BuildingData buildingData, System.Action<BuildingData> onBuildingSelected)
        {
            this._buildingData = buildingData;
            this._onBuildingSelected = onBuildingSelected;
            
            UpdateDisplay();
        }
        
        /// <summary>
        /// Update the button display based on current building data and affordability
        /// </summary>
        public void UpdateDisplay()
        {
            if (_buildingData == null)
                return;
            
            // Update building icon
            if (buildingIcon != null && _buildingData.BuildingIcon != null)
            {
                buildingIcon.sprite = _buildingData.BuildingIcon;
            }
            
            // Update building name
            if (buildingNameText != null)
            {
                buildingNameText.text = _buildingData.DisplayName;
            }
            
            // Update cost display
            if (costText != null)
            {
                var cost = _buildingData.GetUpgradeCost(0); // Level 0->1 is building cost
                if (cost != null)
                {
                    costText.text = $"{cost.GoldCost}G";
                    
                    // Add resource costs
                    if (cost.ResourceCosts != null)
                    {
                        foreach (var resourceCost in cost.ResourceCosts)
                        {
                            string shortName = GetResourceShortName(resourceCost.ResourceType);
                            costText.text += $" {resourceCost.Amount}{shortName}";
                        }
                    }
                }
                else
                {
                    costText.text = "Free";
                }
            }
            
            // Update affordability visual state
            UpdateAffordabilityState();
        }
        
        /// <summary>
        /// Update the visual state based on whether the player can afford this building
        /// </summary>
        private void UpdateAffordabilityState()
        {
            if (_buildingData == null)
                return;
            
            bool canAfford = CanAffordBuilding();
            
            // Update button interactable state
            if (button != null)
            {
                button.interactable = canAfford;
            }
            
            // Update visual color
            if (buildingIcon != null)
            {
                buildingIcon.color = canAfford ? affordableColor : unaffordableColor;
            }
            
            // Update insufficient resources indicator
            if (insufficientResourcesIndicator != null)
            {
                insufficientResourcesIndicator.SetActive(!canAfford);
            }
        }
        
        /// <summary>
        /// Check if the player can afford this building
        /// </summary>
        private bool CanAffordBuilding()
        {
            var cost = _buildingData?.GetUpgradeCost(0); // Level 0->1 is building cost
            if (cost == null)
                return true; // Free building
            
            var tokenInventory = TokenInventory.Instance;
            if (tokenInventory == null)
                return false;
            
            // Check gold cost
            if (cost.GoldCost > 0 && tokenInventory.GetTokenAmount(ResourceType.Gold) < cost.GoldCost)
                return false;
            
            // Check resource costs
            if (cost.ResourceCosts != null)
            {
                foreach (var resourceCost in cost.ResourceCosts)
                {
                    if (tokenInventory.GetTokenAmount(resourceCost.ResourceType) < resourceCost.Amount)
                        return false;
                }
            }
            
            return true;
        }
        
        /// <summary>
        /// Handle button click
        /// </summary>
        private void OnButtonClick()
        {
            if (_buildingData != null && _onBuildingSelected != null)
            {
                _onBuildingSelected.Invoke(_buildingData);
            }
        }
        
        /// <summary>
        /// Refresh the button display (called when resources change)
        /// </summary>
        public void RefreshDisplay()
        {
            UpdateAffordabilityState();
        }
        
        /// <summary>
        /// Get short name for resource type (for UI display)
        /// </summary>
        private string GetResourceShortName(ResourceType resourceType)
        {
            switch (resourceType)
            {
                case ResourceType.Wood: return "W";
                case ResourceType.Stone: return "S";
                case ResourceType.Gold: return "G";
                case ResourceType.Gems: return "💎";
                case ResourceType.Experience: return "XP";
                default: return resourceType.ToString().Substring(0, 1);
            }
        }
    }
} 