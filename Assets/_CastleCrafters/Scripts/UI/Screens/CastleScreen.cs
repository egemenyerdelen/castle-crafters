using System.Collections.Generic;
using _CastleCrafters.Scripts.Castle;
using _CastleCrafters.Scripts.Core.Managers;
using _CastleCrafters.Scripts.Data.Buildings;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;
using _CastleCrafters.Scripts.UI.Components;
using _CastleCrafters.Scripts.UI.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _CastleCrafters.Scripts.UI.Screens
{
    /// <summary>
    /// Castle building and management screen
    /// </summary>
    public class CastleScreen : UIScreen, IRefreshable
    {
        [Header("Navigation")]
        [SerializeField] private Button backButton;
        [SerializeField] private Button playButton;
        
        [Header("Building Panel")]
        [SerializeField] private GameObject buildingPanel;
        [SerializeField] private Button buildingModeButton;
        [SerializeField] private Transform buildingGrid;
        [SerializeField] private GameObject buildingButtonPrefab;
        
        [Header("Castle Info")]
        [SerializeField] private TextMeshProUGUI castleLevelText;
        [SerializeField] private Slider castleProgressSlider;
        [SerializeField] private TextMeshProUGUI populationText;
        
        [Header("Resource Panel")]
        [SerializeField] private ResourceDisplay[] resourceDisplays;
        
        [Header("Selected Building Info")]
        [SerializeField] private GameObject buildingInfoPanel;
        [SerializeField] private TextMeshProUGUI buildingNameText;
        [SerializeField] private TextMeshProUGUI buildingDescriptionText;
        [SerializeField] private Button upgradeBuildingButton;
        [SerializeField] private Button sellBuildingButton;
        
        [Header("Building Placement")]
        [SerializeField] private Button confirmPlacementButton;
        [SerializeField] private Button cancelPlacementButton;
        [SerializeField] private GameObject placementControls;
        
        private CastleManager _castleManager;
        private BuildingData _selectedBuildingToBuild;
        private PlacedBuilding _selectedPlacedBuilding;
        private List<Button> _buildingButtons = new List<Button>();
        
        protected override void Awake()
        {
            base.Awake();
            screenName = "CastleScreen";
        }
        
        protected override void Start()
        {
            base.Start();
            
            // Get castle manager reference
            _castleManager = CastleManager.Instance;
            
            // Setup buttons
            SetupButtons();
            
            // Subscribe to events
            EventBus.Instance?.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Instance?.Subscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Instance?.Subscribe<BuildingUpgradedEvent>(OnBuildingUpgraded);
            
            // Initialize UI
            SetupBuildingButtons();
            RefreshUI();
        }
        
        protected override void OnDestroy()
        {
            CleanupButtons();
            
            EventBus.Instance?.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Instance?.Unsubscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Instance?.Unsubscribe<BuildingUpgradedEvent>(OnBuildingUpgraded);
            
            base.OnDestroy();
        }
        
        #region Button Setup
        
        private void SetupButtons()
        {
            if (backButton != null)
                backButton.onClick.AddListener(OnBackButtonClick);
                
            if (playButton != null)
                playButton.onClick.AddListener(OnPlayButtonClick);
                
            if (buildingModeButton != null)
                buildingModeButton.onClick.AddListener(OnBuildingModeToggle);
                
            if (upgradeBuildingButton != null)
                upgradeBuildingButton.onClick.AddListener(OnUpgradeBuildingClick);
                
            if (sellBuildingButton != null)
                sellBuildingButton.onClick.AddListener(OnSellBuildingClick);
                
            if (confirmPlacementButton != null)
                confirmPlacementButton.onClick.AddListener(OnConfirmPlacementClick);
                
            if (cancelPlacementButton != null)
                cancelPlacementButton.onClick.AddListener(OnCancelPlacementClick);
        }
        
        private void CleanupButtons()
        {
            if (backButton != null)
                backButton.onClick.RemoveListener(OnBackButtonClick);
                
            if (playButton != null)
                playButton.onClick.RemoveListener(OnPlayButtonClick);
                
            if (buildingModeButton != null)
                buildingModeButton.onClick.RemoveListener(OnBuildingModeToggle);
                
            if (upgradeBuildingButton != null)
                upgradeBuildingButton.onClick.RemoveListener(OnUpgradeBuildingClick);
                
            if (sellBuildingButton != null)
                sellBuildingButton.onClick.RemoveListener(OnSellBuildingClick);
                
            if (confirmPlacementButton != null)
                confirmPlacementButton.onClick.RemoveListener(OnConfirmPlacementClick);
                
            if (cancelPlacementButton != null)
                cancelPlacementButton.onClick.RemoveListener(OnCancelPlacementClick);
        }
        
        #endregion
        
        #region Button Handlers
        
        private void OnBackButtonClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("Back", screenName));
            
            // If in building mode, cancel it first
            if (_castleManager?.IsInBuildingMode == true)
            {
                _castleManager.CancelBuildingPlacement();
            }
            
            // Return to main menu
            EventBus.Instance?.Publish(new GameStateChangedEvent(GameState.Building, GameState.MainMenu));
            EventBus.Instance?.Publish(new ShowScreenEvent("MainMenu"));
        }
        
        private void OnPlayButtonClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("Play", screenName));
            
            // Switch to playing mode
            EventBus.Instance?.Publish(new GameStateChangedEvent(GameState.Building, GameState.Playing));
            EventBus.Instance?.Publish(new ShowScreenEvent("GameHUD"));
        }
        
        private void OnBuildingModeToggle()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("BuildingMode", screenName));
            
            bool isVisible = buildingPanel.activeInHierarchy;
            buildingPanel.SetActive(!isVisible);
            
            // Update button text
            var buttonText = buildingModeButton.GetComponentInChildren<TextMeshProUGUI>();
            if (buttonText != null)
            {
                buttonText.text = isVisible ? "Build" : "Close";
            }
        }
        
        private void OnBuildingButtonClick(BuildingData buildingData)
        {
            EventBus.Instance?.Publish(new ButtonClickEvent($"Building_{buildingData.BuildingId}", screenName));
            
            _selectedBuildingToBuild = buildingData;
            
            // Start building placement
            if (_castleManager != null)
            {
                _castleManager.StartBuildingPlacement(buildingData.BuildingId);
                ShowPlacementControls(true);
            }
        }
        
        private void OnUpgradeBuildingClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("UpgradeBuilding", screenName));
            
            if (_selectedPlacedBuilding != null && _castleManager != null)
            {
                bool success = _castleManager.UpgradeBuilding(_selectedPlacedBuilding.UniqueId);
                
                if (!success)
                {
                    // Show insufficient resources popup
                    EventBus.Instance?.Publish(new ShowNotificationEvent("Not enough resources to upgrade!", NotificationType.Warning));
                }
            }
        }
        
        private void OnSellBuildingClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("SellBuilding", screenName));
            
            // Show confirmation popup for selling
            EventBus.Instance?.Publish(new ShowPopupEvent("SellBuildingConfirmPopup", _selectedPlacedBuilding));
        }
        
        private void OnConfirmPlacementClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("ConfirmPlacement", screenName));
            
            if (_castleManager != null && _castleManager.IsInBuildingMode)
            {
                // Try to place building at current preview position
                bool success = _castleManager.TryPlaceBuilding(_castleManager.CurrentPreviewPosition);
                if (success)
                {
                    ShowPlacementControls(false);
                    buildingPanel.SetActive(false);
                }
            }
        }
        
        private void OnCancelPlacementClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("CancelPlacement", screenName));
            
            if (_castleManager != null)
            {
                _castleManager.CancelBuildingPlacement();
                ShowPlacementControls(false);
            }
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            switch (evt.NewState)
            {
                case GameState.Building:
                    RefreshUI();
                    break;
                    
                case GameState.MainMenu:
                case GameState.Playing:
                    Hide();
                    break;
            }
        }
        
        private void OnBuildingPlaced(BuildingPlacedEvent evt)
        {
            RefreshUI();
            ShowPlacementControls(false);
            
            // Get building data to show success notification
            var buildingData = _castleManager.GetBuildingData(evt.BuildingId);
            if (buildingData != null)
            {
                EventBus.Instance?.Publish(new ShowNotificationEvent($"{buildingData.DisplayName} built successfully!", NotificationType.Success));
            }
        }
        
        private void OnBuildingUpgraded(BuildingUpgradedEvent evt)
        {
            RefreshUI();
            
            // Get building data to show success notification
            var buildingData = _castleManager.GetBuildingData(evt.BuildingId);
            if (buildingData != null)
            {
                EventBus.Instance?.Publish(new ShowNotificationEvent($"{buildingData.DisplayName} upgraded!", NotificationType.Success));
            }
        }
        
        #endregion
        
        #region UI Management
        
        public void RefreshUI()
        {
            UpdateCastleInfo();
            UpdateResourceDisplays();
            UpdateBuildingInfoPanel();
            UpdatePlacementControls();
        }
        
        private void UpdateCastleInfo()
        {
            // TODO: Implement castle level system
            if (castleLevelText != null)
            {
                castleLevelText.text = "Castle Level 1";
            }
            
            if (castleProgressSlider != null)
            {
                castleProgressSlider.value = 0.3f; // Placeholder
            }
            
            if (populationText != null)
            {
                // Calculate population from buildings
                int population = CalculatePopulation();
                populationText.text = $"Population: {population}";
            }
        }
        
        private void UpdateResourceDisplays()
        {
            Debug.Log("[CastleScreen] UpdateResourceDisplays() called");
            
            if (resourceDisplays != null)
            {
                Debug.Log($"[CastleScreen] Found {resourceDisplays.Length} resource displays");
                
                foreach (var display in resourceDisplays)
                {
                    if (display != null)
                    {
                        Debug.Log($"[CastleScreen] Refreshing ResourceDisplay for {display.ResourceType}");
                        display.RefreshUI();
                    }
                    else
                    {
                        Debug.LogWarning("[CastleScreen] Found null ResourceDisplay in array");
                    }
                }
            }
            else
            {
                Debug.LogError("[CastleScreen] resourceDisplays array is null");
            }
        }
        
        private void UpdateBuildingInfoPanel()
        {
            bool showPanel = _selectedPlacedBuilding != null;
            
            if (buildingInfoPanel != null)
            {
                buildingInfoPanel.SetActive(showPanel);
            }
            
            if (showPanel && _selectedPlacedBuilding != null)
            {
                var buildingData = _castleManager.GetBuildingData(_selectedPlacedBuilding.BuildingId);
                
                if (buildingNameText != null && buildingData != null)
                    buildingNameText.text = buildingData.DisplayName;
                    
                if (buildingDescriptionText != null && buildingData != null)
                    buildingDescriptionText.text = buildingData.Description;
                
                // Update upgrade button
                if (upgradeBuildingButton != null && buildingData != null)
                {
                    bool canUpgrade = _selectedPlacedBuilding.Level < buildingData.MaxLevel;
                    upgradeBuildingButton.interactable = canUpgrade;
                    
                    var buttonText = upgradeBuildingButton.GetComponentInChildren<TextMeshProUGUI>();
                    if (buttonText != null)
                    {
                        if (canUpgrade)
                        {
                            var upgradeCost = buildingData.GetUpgradeCost(_selectedPlacedBuilding.Level);
                            buttonText.text = $"Upgrade ({upgradeCost?.GoldCost ?? 0} Gold)";
                        }
                        else
                        {
                            buttonText.text = "Max Level";
                        }
                    }
                }
            }
        }
        
        private void UpdatePlacementControls()
        {
            bool inBuildingMode = _castleManager?.IsInBuildingMode == true;
            ShowPlacementControls(inBuildingMode);
        }
        
        #endregion
        
        #region Building Management
        
        private void SetupBuildingButtons()
        {
            if (buildingGrid == null || buildingButtonPrefab == null || _castleManager == null)
                return;
            
            // Clear existing buttons
            ClearBuildingButtons();
            
            // Create buttons for each available building
            foreach (var buildingData in _castleManager.AvailableBuildings)
            {
                if (buildingData != null)
                {
                    CreateBuildingButton(buildingData);
                }
            }
        }
        
        private void CreateBuildingButton(BuildingData buildingData)
        {
            GameObject buttonObj = Instantiate(buildingButtonPrefab, buildingGrid);
            
            // Try to get BuildingButton component first
            var buildingButton = buttonObj.GetComponent<BuildingButton>();
            if (buildingButton != null)
            {
                // Use the new BuildingButton component
                buildingButton.Initialize(buildingData, OnBuildingButtonClick);
            }
            else
            {
                // Fallback to old method if BuildingButton component is not present
                Button button = buttonObj.GetComponent<Button>();
                
                if (button != null)
                {
                    // Setup button appearance
                    var nameText = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
                    if (nameText != null)
                    {
                        nameText.text = buildingData.DisplayName;
                    }
                    
                    var iconImage = buttonObj.GetComponentInChildren<Image>();
                    if (iconImage != null && buildingData.BuildingIcon != null)
                    {
                        iconImage.sprite = buildingData.BuildingIcon;
                    }
                    
                    // Add click listener
                    button.onClick.AddListener(() => OnBuildingButtonClick(buildingData));
                    
                    _buildingButtons.Add(button);
                }
            }
        }
        
        private void ClearBuildingButtons()
        {
            foreach (var button in _buildingButtons)
            {
                if (button != null)
                {
                    Destroy(button.gameObject);
                }
            }
            _buildingButtons.Clear();
        }
        
        private void ShowPlacementControls(bool show)
        {
            if (placementControls != null)
            {
                placementControls.SetActive(show);
            }
        }
        
        #endregion
        
        #region Utility Methods
        
        private int CalculatePopulation()
        {
            int population = 0;
            
            if (_castleManager?.PlacedBuildings != null)
            {
                foreach (var building in _castleManager.PlacedBuildings.Values)
                {
                    var buildingData = _castleManager.GetBuildingData(building.BuildingId);
                    if (buildingData != null)
                    {
                        // Note: BuildingData doesn't have PopulationBonus, using placeholder calculation
                        population += 1 * building.Level; // 1 population per level as placeholder
                    }
                }
            }
            
            return population;
        }
        
        public void SelectBuilding(PlacedBuilding building)
        {
            _selectedPlacedBuilding = building;
            RefreshUI();
        }
        
        #endregion
    }
} 