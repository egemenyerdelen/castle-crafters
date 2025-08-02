using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.UI.Core;
using _CastleCrafters.Scripts.UI.Components;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

namespace _CastleCrafters.Scripts.UI.Screens
{
    public class LevelSelectScreen : UIScreen, IRefreshable
    {
        [Header("Navigation")]
        [SerializeField] private Button backButton;
        
        [Header("Level Grid")]
        [SerializeField] private ScrollRect levelScrollRect;
        [SerializeField] private Transform levelContainer;
        [SerializeField] private GameObject levelButtonPrefab;
        
        [Header("World Selection")]
        [SerializeField] private Button[] worldButtons;
        [SerializeField] private TextMeshProUGUI worldTitleText;
        [SerializeField] private int currentWorld = 1;
        [SerializeField] private int levelsPerWorld = 20;
        
        [Header("Progress Info")]
        [SerializeField] private TextMeshProUGUI progressText;
        [SerializeField] private Slider worldProgressSlider;
        
        private List<LevelButton> levelButtons = new List<LevelButton>();
        
        protected override void Awake()
        {
            base.Awake();
            screenName = "LevelSelect";
        }
        
        protected override void Start()
        {
            base.Start();
            SetupButtons();
            RefreshUI();
        }
        
        protected override void OnDestroy()
        {
            // Clean up button listeners
            if (backButton != null)
                backButton.onClick.RemoveAllListeners();
                
            for (int i = 0; i < worldButtons.Length; i++)
            {
                if (worldButtons[i] != null)
                    worldButtons[i].onClick.RemoveAllListeners();
            }
            
            base.OnDestroy();
        }
        
        private void SetupButtons()
        {
            if (backButton != null)
            {
                backButton.onClick.AddListener(() => {
                    EventBus.Instance?.Publish(new ButtonClickEvent("Back", screenName));
                    EventBus.Instance?.Publish(new ShowScreenEvent("MainMenu"));
                });
            }
            
            // Setup world selection buttons
            for (int i = 0; i < worldButtons.Length; i++)
            {
                if (worldButtons[i] != null)
                {
                    int worldIndex = i + 1; // Worlds are 1-indexed
                    worldButtons[i].onClick.AddListener(() => {
                        SelectWorld(worldIndex);
                    });
                }
            }
        }
        
        public void RefreshUI()
        {
            UpdateWorldTitle();
            UpdateWorldProgress();
            PopulateLevels();
            UpdateWorldButtons();
        }
        
        private void SelectWorld(int worldNumber)
        {
            if (currentWorld != worldNumber)
            {
                currentWorld = worldNumber;
                EventBus.Instance?.Publish(new ButtonClickEvent($"World_{worldNumber}", screenName));
                RefreshUI();
            }
        }
        
        private void UpdateWorldTitle()
        {
            if (worldTitleText != null)
            {
                worldTitleText.text = $"World {currentWorld}";
            }
        }
        
        private void UpdateWorldProgress()
        {
            if (progressText != null || worldProgressSlider != null)
            {
                int completedLevels = GetCompletedLevelsCount(currentWorld);
                
                if (progressText != null)
                {
                    progressText.text = $"{completedLevels}/{levelsPerWorld}";
                }
                
                if (worldProgressSlider != null)
                {
                    worldProgressSlider.value = (float)completedLevels / levelsPerWorld;
                }
            }
        }
        
        private void UpdateWorldButtons()
        {
            for (int i = 0; i < worldButtons.Length; i++)
            {
                if (worldButtons[i] != null)
                {
                    int worldIndex = i + 1;
                    bool isUnlocked = IsWorldUnlocked(worldIndex);
                    bool isCurrentWorld = worldIndex == currentWorld;
                    
                    worldButtons[i].interactable = isUnlocked;
                    
                    // Visual feedback for current world
                    var colors = worldButtons[i].colors;
                    colors.normalColor = isCurrentWorld ? Color.green : Color.white;
                    worldButtons[i].colors = colors;
                }
            }
        }
        
        private void PopulateLevels()
        {
            // Clear existing buttons
            foreach (var button in levelButtons)
            {
                if (button != null)
                    Destroy(button.gameObject);
            }
            levelButtons.Clear();
            
            // Create level buttons for current world
            for (int i = 1; i <= levelsPerWorld; i++)
            {
                CreateLevelButton(i);
            }
        }
        
        private void CreateLevelButton(int levelNumber)
        {
            if (levelButtonPrefab == null || levelContainer == null)
            {
                Debug.LogWarning("LevelSelectScreen: Missing level button prefab or container");
                return;
            }
            
            GameObject buttonObj = Instantiate(levelButtonPrefab, levelContainer);
            
            // Ensure the button object is active
            buttonObj.SetActive(true);
            
            LevelButton levelButton = buttonObj.GetComponent<LevelButton>();
            
            if (levelButton != null)
            {
                levelButton.Initialize(levelNumber, currentWorld);
                levelButton.OnLevelSelected += OnLevelSelected;
                levelButtons.Add(levelButton);
                
                if (UnityEngine.Application.isEditor)
                    Debug.Log($"[LevelSelectScreen] Created level button {levelNumber} successfully");
            }
            else
            {
                Debug.LogError($"LevelSelectScreen: LevelButton component not found on prefab for level {levelNumber}");
            }
        }
        
        private void OnLevelSelected(int levelNumber, int world)
        {
            EventBus.Instance?.Publish(new ButtonClickEvent($"Level_{levelNumber}", screenName));
            
            // Load the selected level
            string levelName = $"Level_{world:D3}_{levelNumber:D3}";
            EventBus.Instance?.Publish(new LoadLevelEvent(levelName, levelNumber));
            EventBus.Instance?.Publish(new ShowScreenEvent("GameHUD")); // Changed to GameHUD
        }
        
        private int GetCompletedLevelsCount(int world)
        {
            int count = 0;
            for (int i = 1; i <= levelsPerWorld; i++)
            {
                if (PlayerPrefs.GetInt($"Level_{world}_{i}_Completed", 0) == 1)
                {
                    count++;
                }
            }
            return count;
        }
        
        private bool IsWorldUnlocked(int world)
        {
            if (world == 1) return true; // First world is always unlocked
            
            // Unlock next world when previous world is completed
            int previousWorldCompletedLevels = GetCompletedLevelsCount(world - 1);
            return previousWorldCompletedLevels >= levelsPerWorld;
        }
        
        protected override void OnShowComplete()
        {
            base.OnShowComplete();
            RefreshUI();
        }
    }
}