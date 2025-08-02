using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.UI.Core;
using _CastleCrafters.Scripts.Core.Managers;
using _CastleCrafters.Scripts.Castle;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace _CastleCrafters.Scripts.UI.Popups
{
    /// <summary>
    /// Settings popup for managing game preferences
    /// </summary>
    public class SettingsPopup : UIPopup
    {
        [Header("Audio Settings")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private Toggle muteToggle;
        
        [Header("Graphics Settings")]
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private TMP_Dropdown qualityDropdown;
        [SerializeField] private Toggle vsyncToggle;
        
        [Header("Gameplay Settings")]
        [SerializeField] private Toggle tutorialToggle;
        [SerializeField] private Toggle hapticsToggle;
        [SerializeField] private Slider gameSpeedSlider;
        
        [Header("Controls")]
        [SerializeField] private Button resetProgressButton;
        [SerializeField] private Button restoreDefaultsButton;
        [SerializeField] private Button closeButton;
        
        [Header("Info")]
        [SerializeField] private TextMeshProUGUI versionText;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button privacyPolicyButton;

        [Header("Popups")] 
        [SerializeField] private ConfirmationPopup confirmationPopup;
        
        private const string MASTER_VOLUME_KEY = "Settings_MasterVolume";
        private const string MUSIC_VOLUME_KEY = "Settings_MusicVolume";
        private const string SFX_VOLUME_KEY = "Settings_SFXVolume";
        private const string MUTE_KEY = "Settings_Mute";
        private const string FULLSCREEN_KEY = "Settings_Fullscreen";
        private const string QUALITY_KEY = "Settings_Quality";
        private const string VSYNC_KEY = "Settings_VSync";
        private const string TUTORIAL_KEY = "Settings_Tutorial";
        private const string HAPTICS_KEY = "Settings_Haptics";
        private const string GAME_SPEED_KEY = "Settings_GameSpeed";
        
        protected override void Awake()
        {
            base.Awake();
            popupName = "SettingsPopup";
        }
        
        protected override void Start()
        {
            base.Start();
            SetupUI();
            LoadSettings();
        }
        
        private void SetupUI()
        {
            // Setup audio sliders
            masterVolumeSlider?.onValueChanged.AddListener(OnMasterVolumeChanged);
            musicVolumeSlider?.onValueChanged.AddListener(OnMusicVolumeChanged);
            sfxVolumeSlider?.onValueChanged.AddListener(OnSFXVolumeChanged);
            muteToggle?.onValueChanged.AddListener(OnMuteToggled);
            
            // Setup graphics toggles
            fullscreenToggle?.onValueChanged.AddListener(OnFullscreenToggled);
            qualityDropdown?.onValueChanged.AddListener(OnQualityChanged);
            vsyncToggle?.onValueChanged.AddListener(OnVSyncToggled);
            
            // Setup gameplay settings
            tutorialToggle?.onValueChanged.AddListener(OnTutorialToggled);
            hapticsToggle?.onValueChanged.AddListener(OnHapticsToggled);
            gameSpeedSlider?.onValueChanged.AddListener(OnGameSpeedChanged);
            
            // Setup buttons
            resetProgressButton?.onClick.AddListener(OnResetProgressClick);
            restoreDefaultsButton?.onClick.AddListener(OnRestoreDefaultsClick);
            closeButton?.onClick.AddListener(OnCloseClick);
            creditsButton?.onClick.AddListener(OnCreditsClick);
            privacyPolicyButton?.onClick.AddListener(OnPrivacyPolicyClick);
            
            // Setup version text
            if (versionText != null)
            {
                versionText.text = $"Version {Application.version}";
            }
            
            // Setup quality dropdown
            if (qualityDropdown != null)
            {
                qualityDropdown.ClearOptions();
                qualityDropdown.AddOptions(new System.Collections.Generic.List<string>(QualitySettings.names));
            }
        }
        
        private void LoadSettings()
        {
            // Load audio settings
            if (masterVolumeSlider != null)
                masterVolumeSlider.value = PlayerPrefs.GetFloat(MASTER_VOLUME_KEY, 1f);
            if (musicVolumeSlider != null)
                musicVolumeSlider.value = PlayerPrefs.GetFloat(MUSIC_VOLUME_KEY, 0.8f);
            if (sfxVolumeSlider != null)
                sfxVolumeSlider.value = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1f);
            if (muteToggle != null)
                muteToggle.isOn = PlayerPrefs.GetInt(MUTE_KEY, 0) == 1;
            
            // Load graphics settings
            if (fullscreenToggle != null)
                fullscreenToggle.isOn = PlayerPrefs.GetInt(FULLSCREEN_KEY, Screen.fullScreen ? 1 : 0) == 1;
            if (qualityDropdown != null)
                qualityDropdown.value = PlayerPrefs.GetInt(QUALITY_KEY, QualitySettings.GetQualityLevel());
            if (vsyncToggle != null)
                vsyncToggle.isOn = PlayerPrefs.GetInt(VSYNC_KEY, QualitySettings.vSyncCount > 0 ? 1 : 0) == 1;
            
            // Load gameplay settings
            if (tutorialToggle != null)
                tutorialToggle.isOn = PlayerPrefs.GetInt(TUTORIAL_KEY, 1) == 1;
            if (hapticsToggle != null)
                hapticsToggle.isOn = PlayerPrefs.GetInt(HAPTICS_KEY, 1) == 1;
            if (gameSpeedSlider != null)
                gameSpeedSlider.value = PlayerPrefs.GetFloat(GAME_SPEED_KEY, 1f);
        }
        
        private void SaveSettings()
        {
            PlayerPrefs.Save();
        }
        
        #region Audio Settings
        
        private void OnMasterVolumeChanged(float value)
        {
            PlayerPrefs.SetFloat(MASTER_VOLUME_KEY, value);
            AudioManager.Instance?.SetMasterVolume(value);
            
            EventBus.Instance?.Publish(new ButtonClickEvent("MasterVolumeChanged", popupName));
        }
        
        private void OnMusicVolumeChanged(float value)
        {
            PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, value);
            AudioManager.Instance?.SetMusicVolume(value);
            
            EventBus.Instance?.Publish(new ButtonClickEvent("MusicVolumeChanged", popupName));
        }
        
        private void OnSFXVolumeChanged(float value)
        {
            PlayerPrefs.SetFloat(SFX_VOLUME_KEY, value);
            AudioManager.Instance?.SetSFXVolume(value);
            
            EventBus.Instance?.Publish(new ButtonClickEvent("SFXVolumeChanged", popupName));
        }
        
        private void OnMuteToggled(bool isMuted)
        {
            PlayerPrefs.SetInt(MUTE_KEY, isMuted ? 1 : 0);
            AudioManager.Instance?.SetMasterVolume(isMuted ? 0f : (masterVolumeSlider?.value ?? 1f));
            
            EventBus.Instance?.Publish(new ButtonClickEvent("MuteToggled", popupName));
        }
        
        #endregion
        
        #region Graphics Settings
        
        private void OnFullscreenToggled(bool isFullscreen)
        {
            PlayerPrefs.SetInt(FULLSCREEN_KEY, isFullscreen ? 1 : 0);
            Screen.fullScreen = isFullscreen;
            
            EventBus.Instance?.Publish(new ButtonClickEvent("FullscreenToggled", popupName));
        }
        
        private void OnQualityChanged(int qualityIndex)
        {
            PlayerPrefs.SetInt(QUALITY_KEY, qualityIndex);
            QualitySettings.SetQualityLevel(qualityIndex);
            
            EventBus.Instance?.Publish(new ButtonClickEvent("QualityChanged", popupName));
        }
        
        private void OnVSyncToggled(bool isVSyncEnabled)
        {
            PlayerPrefs.SetInt(VSYNC_KEY, isVSyncEnabled ? 1 : 0);
            QualitySettings.vSyncCount = isVSyncEnabled ? 1 : 0;
            
            EventBus.Instance?.Publish(new ButtonClickEvent("VSyncToggled", popupName));
        }
        
        #endregion
        
        #region Gameplay Settings
        
        private void OnTutorialToggled(bool showTutorial)
        {
            PlayerPrefs.SetInt(TUTORIAL_KEY, showTutorial ? 1 : 0);
            
            EventBus.Instance?.Publish(new ButtonClickEvent("TutorialToggled", popupName));
        }
        
        private void OnHapticsToggled(bool enableHaptics)
        {
            PlayerPrefs.SetInt(HAPTICS_KEY, enableHaptics ? 1 : 0);
            
            EventBus.Instance?.Publish(new ButtonClickEvent("HapticsToggled", popupName));
        }
        
        private void OnGameSpeedChanged(float speed)
        {
            PlayerPrefs.SetFloat(GAME_SPEED_KEY, speed);
            // TODO: Apply game speed multiplier
            
            EventBus.Instance?.Publish(new ButtonClickEvent("GameSpeedChanged", popupName));
        }
        
        #endregion
        
        #region Button Handlers
        
        private void OnResetProgressClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("ResetProgress", popupName));
            
            // Show confirmation popup with proper reset action
            if (confirmationPopup != null)
            {
                // Ensure the popup GameObject is active before showing
                if (!confirmationPopup.gameObject.activeInHierarchy)
                {
                    confirmationPopup.gameObject.SetActive(true);
                }
                
                confirmationPopup.ShowConfirmation(
                    "Are you sure you want to reset all your progress?\n\nThis will reset all your resources and progress back to the beginning. This action cannot be undone.",
                    onConfirm: ResetGameProgress,
                    onCancel: null,
                    title: "Reset Progress",
                    confirmText: "Reset",
                    cancelText: "Cancel"
                );
            }
        }
        
        private void OnRestoreDefaultsClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("RestoreDefaults", popupName));
            
            // Reset all settings to default values
            RestoreDefaultSettings();
        }
        
        private void OnCloseClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("Close", popupName));
            SaveSettings();
            Hide();
        }
        
        private void OnCreditsClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("Credits", popupName));
            EventBus.Instance?.Publish(new ShowPopupEvent("CreditsPopup"));
        }
        
        private void OnPrivacyPolicyClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("PrivacyPolicy", popupName));
            Application.OpenURL("https://your-privacy-policy-url.com");
        }
        
        private void ResetGameProgress()
        {
            // Reset token inventory/resources
            if (TokenInventory.Instance != null)
            {
                TokenInventory.Instance.ResetToDefaults();
            }
            
            // Reset all level progress, scores, and completion status
            ResetLevelProgress();
            
            // Reset castle progress (buildings, save data, etc.)
            if (CastleManager.Instance != null)
            {
                CastleManager.Instance.ResetCastleProgress();
            }
            
            // Reset any other game progress systems here
            // For example: unlocked buildings, achievements, etc.
            
            // Clear any other saved progress from PlayerPrefs
            PlayerPrefs.DeleteKey("GameProgress");
            PlayerPrefs.DeleteKey("UnlockedBuildings");
            PlayerPrefs.DeleteKey("Achievements");
            PlayerPrefs.Save();
            
            Debug.Log("[SettingsPopup] Game progress has been reset to defaults");
            
            // Publish event to notify other systems
            EventBus.Instance?.Publish(new ButtonClickEvent("ProgressReset", popupName));
        }
        
        private void ResetLevelProgress()
        {
            // Reset level completion, stars, and scores for all levels
            // This covers the pattern used in LevelCompletePopup.cs and LevelButton.cs
            
            // Assuming levels are organized by worlds and level numbers
            // You may need to adjust these ranges based on your actual level structure
            for (int world = 1; world <= 10; world++) // Adjust max world count as needed
            {
                for (int level = 1; level <= 50; level++) // Adjust max level count as needed
                {
                    // Reset level completion
                    PlayerPrefs.DeleteKey($"Level_{world}_{level}_Completed");
                    
                    // Reset stars earned
                    PlayerPrefs.DeleteKey($"Level_{world}_{level}_Stars");
                    
                    // Reset best score
                    PlayerPrefs.DeleteKey($"Level_{world}_{level}_BestScore");
                    
                    // Reset puzzle best score (from PuzzleManager)
                    PlayerPrefs.DeleteKey($"PuzzleBestScore_{world}_{level}");
                }
            }
            
            // Also reset any general level progress keys
            PlayerPrefs.DeleteKey("CurrentLevel");
            PlayerPrefs.DeleteKey("CurrentWorld");
            PlayerPrefs.DeleteKey("HighestUnlockedLevel");
            PlayerPrefs.DeleteKey("HighestUnlockedWorld");
            PlayerPrefs.DeleteKey("TotalStars");
            PlayerPrefs.DeleteKey("TotalScore");
            
            Debug.Log("[SettingsPopup] Level progress has been reset");
        }
        
        #endregion
        
        private void RestoreDefaultSettings()
        {
            // Reset audio settings
            if (masterVolumeSlider != null) masterVolumeSlider.value = 1f;
            if (musicVolumeSlider != null) musicVolumeSlider.value = 0.8f;
            if (sfxVolumeSlider != null) sfxVolumeSlider.value = 1f;
            if (muteToggle != null) muteToggle.isOn = false;
            
            // Reset graphics settings
            if (fullscreenToggle != null) fullscreenToggle.isOn = true;
            if (qualityDropdown != null) qualityDropdown.value = QualitySettings.names.Length - 1; // Highest quality
            if (vsyncToggle != null) vsyncToggle.isOn = true;
            
            // Reset gameplay settings
            if (tutorialToggle != null) tutorialToggle.isOn = true;
            if (hapticsToggle != null) hapticsToggle.isOn = true;
            if (gameSpeedSlider != null) gameSpeedSlider.value = 1f;
            
            SaveSettings();
        }
        
        protected override void OnDestroy()
        {
            // Clean up listeners
            masterVolumeSlider?.onValueChanged.RemoveAllListeners();
            musicVolumeSlider?.onValueChanged.RemoveAllListeners();
            sfxVolumeSlider?.onValueChanged.RemoveAllListeners();
            muteToggle?.onValueChanged.RemoveAllListeners();
            
            fullscreenToggle?.onValueChanged.RemoveAllListeners();
            qualityDropdown?.onValueChanged.RemoveAllListeners();
            vsyncToggle?.onValueChanged.RemoveAllListeners();
            
            tutorialToggle?.onValueChanged.RemoveAllListeners();
            hapticsToggle?.onValueChanged.RemoveAllListeners();
            gameSpeedSlider?.onValueChanged.RemoveAllListeners();
            
            resetProgressButton?.onClick.RemoveAllListeners();
            restoreDefaultsButton?.onClick.RemoveAllListeners();
            closeButton?.onClick.RemoveAllListeners();
            creditsButton?.onClick.RemoveAllListeners();
            privacyPolicyButton?.onClick.RemoveAllListeners();
            
            base.OnDestroy();
        }
    }
} 