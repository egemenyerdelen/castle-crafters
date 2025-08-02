using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;
using _CastleCrafters.Scripts.UI.Core;
using _CastleCrafters.Scripts.UI.Components;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using _CastleCrafters.Scripts.Core.Managers;

namespace _CastleCrafters.Scripts.UI.Popups
{
    /// <summary>
    /// Popup displayed when a puzzle level is completed
    /// </summary>
    public class LevelCompletePopup : UIPopup
    {
        [Header("Level Info")]
        [SerializeField] private TextMeshProUGUI levelTitleText;
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI movesLeftText;
        
        [Header("Stars")]
        [SerializeField] private Image[] starImages;
        [SerializeField] private float starAnimationDelay = 0.3f;
        [SerializeField] private AnimationCurve starScaleCurve;
        
        [Header("Rewards")]
        [SerializeField] private Transform rewardContainer;
        [SerializeField] private ResourceDisplay[] rewardDisplays;
        [SerializeField] private TextMeshProUGUI newRecordText;
        
        [Header("Buttons")]
        [SerializeField] private Button retryButton;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button menuButton;
        
        [Header("Animation")]
        [SerializeField] private CanvasGroup contentGroup;
        [SerializeField] private float showDelay = 0.5f;
        [SerializeField] private GameObject confettiEffect;
        
        private int currentLevel;
        private int currentWorld;
        private int starsEarned;
        private int finalScore;
        private bool isNewRecord;
        
        protected override void Awake()
        {
            base.Awake();
            popupName = "LevelCompletePopup";
        }
        
        protected override void Start()
        {
            base.Start();
            SetupButtons();
        }
        
        private void SetupButtons()
        {
            retryButton?.onClick.AddListener(() => {
                EventBus.Instance?.Publish(new ButtonClickEvent("Retry", popupName));
                OnRetryLevel();
            });
            
            nextLevelButton?.onClick.AddListener(() => {
                EventBus.Instance?.Publish(new ButtonClickEvent("NextLevel", popupName));
                OnNextLevel();
            });
            
            menuButton?.onClick.AddListener(() => {
                EventBus.Instance?.Publish(new ButtonClickEvent("Menu", popupName));
                OnBackToMenu();
            });
        }
        
        public void ShowLevelComplete(int level, int world, int score, int starsAwarded, bool newRecord = false)
        {
            currentLevel = level;
            currentWorld = world;
            finalScore = score;
            starsEarned = starsAwarded;
            isNewRecord = newRecord;
            
            UpdateUI();
            Show();
            
            // Start the presentation sequence
            StartCoroutine(PresentationSequence());
        }
        
        private void UpdateUI()
        {
            // Update level info
            if (levelTitleText != null)
                levelTitleText.text = $"Level {currentLevel} Complete!";
            
            if (scoreText != null)
                scoreText.text = $"Score: {finalScore:N0}";
            
            // Update new record indicator
            if (newRecordText != null)
            {
                newRecordText.gameObject.SetActive(isNewRecord);
                if (isNewRecord)
                    newRecordText.text = "NEW RECORD!";
            }
            
            // Initially hide stars
            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] != null)
                {
                    starImages[i].gameObject.SetActive(false);
                }
            }
            
            // Update next level button availability
            if (nextLevelButton != null)
            {
                bool hasNextLevel = CheckIfNextLevelExists();
                nextLevelButton.interactable = hasNextLevel;
                
                if (!hasNextLevel)
                {
                    var buttonText = nextLevelButton.GetComponentInChildren<TextMeshProUGUI>();
                    if (buttonText != null)
                        buttonText.text = "All Levels Complete!";
                }
            }
        }
        
        private IEnumerator PresentationSequence()
        {
            // Initial setup
            if (contentGroup != null)
                contentGroup.alpha = 0f;
            
            // Wait for show delay
            yield return new WaitForSecondsRealtime(showDelay);
            
            // Fade in content
            if (contentGroup != null)
            {
                float elapsedTime = 0f;
                float fadeInDuration = 0.5f;
                
                while (elapsedTime < fadeInDuration)
                {
                    elapsedTime += Time.unscaledDeltaTime;
                    contentGroup.alpha = Mathf.Lerp(0f, 1f, elapsedTime / fadeInDuration);
                    yield return null;
                }
                contentGroup.alpha = 1f;
            }
            
            // Show confetti for good performance
            if (starsEarned >= 2 && confettiEffect != null)
            {
                confettiEffect.SetActive(true);
            }
            
            // Animate stars one by one
            for (int i = 0; i < starsEarned && i < starImages.Length; i++)
            {
                yield return new WaitForSecondsRealtime(starAnimationDelay);
                
                if (starImages[i] != null)
                {
                    StartCoroutine(AnimateStar(starImages[i]));
                }
            }
            
            // Show rewards after stars
            yield return new WaitForSecondsRealtime(0.5f);
            ShowRewards();
        }
        
        private IEnumerator AnimateStar(Image starImage)
        {
            starImage.gameObject.SetActive(true);
            starImage.transform.localScale = Vector3.zero;
            
            float animationDuration = 0.6f;
            float elapsedTime = 0f;
            
            while (elapsedTime < animationDuration)
            {
                elapsedTime += Time.unscaledDeltaTime;
                float progress = elapsedTime / animationDuration;
                
                if (starScaleCurve != null && starScaleCurve.length > 0)
                {
                    float scale = starScaleCurve.Evaluate(progress);
                    starImage.transform.localScale = Vector3.one * scale;
                }
                else
                {
                    // Default bounce animation
                    float scale = Mathf.Lerp(0f, 1f, progress);
                    if (progress > 0.7f)
                    {
                        scale += Mathf.Sin((progress - 0.7f) * Mathf.PI * 4) * 0.1f;
                    }
                    starImage.transform.localScale = Vector3.one * scale;
                }
                
                yield return null;
            }
            
            starImage.transform.localScale = Vector3.one;
        }
        
        private void ShowRewards()
        {
            // Animate reward displays
            for (int i = 0; i < rewardDisplays.Length; i++)
            {
                if (rewardDisplays[i] != null)
                {
                    rewardDisplays[i].RefreshUI();
                    
                    // Add bounce animation to reward
                    StartCoroutine(AnimateReward(rewardDisplays[i].transform, i * 0.1f));
                }
            }
        }
        
        private IEnumerator AnimateReward(Transform rewardTransform, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            
            Vector3 originalScale = rewardTransform.localScale;
            rewardTransform.localScale = Vector3.zero;
            
            float animationDuration = 0.4f;
            float elapsedTime = 0f;
            
            while (elapsedTime < animationDuration)
            {
                elapsedTime += Time.unscaledDeltaTime;
                float progress = elapsedTime / animationDuration;
                float scale = Mathf.Lerp(0f, 1f, progress);
                
                rewardTransform.localScale = originalScale * scale;
                yield return null;
            }
            
            rewardTransform.localScale = originalScale;
        }
        
        private void OnRetryLevel()
        {
            Hide();
            
            // Restart the current level
            string levelName = $"Level_{currentWorld:D3}_{currentLevel:D3}";
            EventBus.Instance?.Publish(new LoadLevelEvent(levelName, currentLevel));
        }
        
        private void OnNextLevel()
        {
            if (!CheckIfNextLevelExists())
                return;
                
            Hide();
            
            // Load next level
            int nextLevel = currentLevel + 1;
            string levelName = $"Level_{currentWorld:D3}_{nextLevel:D3}";
            EventBus.Instance?.Publish(new LoadLevelEvent(levelName, nextLevel));
        }
        
        private void OnBackToMenu()
        {
            Hide();
            
            // Return to level select or main menu
            EventBus.Instance?.Publish(new GameStateChangedEvent(GameState.Playing, GameState.MainMenu));
            EventBus.Instance?.Publish(new ShowScreenEvent("LevelSelect"));
        }
        
        private bool CheckIfNextLevelExists()
        {
            // Check if next level exists (implement based on your level structure)
            int maxLevelsPerWorld = 20; // This could be configurable
            return currentLevel < maxLevelsPerWorld;
        }
        
        protected override void OnShowComplete()
        {
            base.OnShowComplete();
            
            // Save level completion data
            SaveLevelCompletion();
        }
        
        private void SaveLevelCompletion()
        {
            string levelKey = $"Level_{currentWorld}_{currentLevel}_Completed";
            string starsKey = $"Level_{currentWorld}_{currentLevel}_Stars";
            string scoreKey = $"Level_{currentWorld}_{currentLevel}_BestScore";
            
            // Save completion
            PlayerPrefs.SetInt(levelKey, 1);
            
            // Save stars (only if better than previous)
            int previousStars = PlayerPrefs.GetInt(starsKey, 0);
            if (starsEarned > previousStars)
            {
                PlayerPrefs.SetInt(starsKey, starsEarned);
            }
            
            // Save score (only if better than previous)
            int previousScore = PlayerPrefs.GetInt(scoreKey, 0);
            if (finalScore > previousScore)
            {
                PlayerPrefs.SetInt(scoreKey, finalScore);
            }
            
            PlayerPrefs.Save();
        }
        
        protected override void OnDestroy()
        {
            retryButton?.onClick.RemoveAllListeners();
            nextLevelButton?.onClick.RemoveAllListeners();
            menuButton?.onClick.RemoveAllListeners();
            
            base.OnDestroy();
        }

        protected override void OnDataReceived(object data)
        {
            base.OnDataReceived(data);
            
            if (data is LevelCompleteData levelData)
            {
                ShowLevelComplete(levelData.Level, levelData.World, levelData.Score, levelData.Stars, levelData.IsNewRecord);
            }
        }
    }
} 