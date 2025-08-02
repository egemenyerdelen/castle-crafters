using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.UI.Core;

namespace _CastleCrafters.Scripts.UI.Components
{
    public class LevelButton : MonoBehaviour
    {
        [Header("UI Components")]
        [SerializeField] private Button button;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private Image[] starImages;
        [SerializeField] private GameObject lockOverlay;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image progressRing; // Optional progress indicator
        
        [Header("Visual States")]
        [SerializeField] private Color completedColor = Color.green;
        [SerializeField] private Color availableColor = Color.white;
        [SerializeField] private Color lockedColor = Color.gray;
        
        [Header("Animation")]
        [SerializeField] private float scaleAnimationDuration = 0.2f;
        [SerializeField] private AnimationCurve scaleAnimation = AnimationCurve.EaseInOut(0, 1, 1, 1.1f);
        [SerializeField] private bool enableHoverEffect = true;
        
        [Header("Audio")]
        [SerializeField] private AudioClip clickSound;
        [SerializeField] private AudioClip lockedSound;
        
        public event Action<int, int> OnLevelSelected;
        
        private int levelNumber;
        private int worldNumber;
        private bool isUnlocked;
        private int starsEarned;
        private Vector3 originalScale;
        private Coroutine animationCoroutine;
        
        public int LevelNumber => levelNumber;
        public int WorldNumber => worldNumber;
        public bool IsUnlocked => isUnlocked;
        public int StarsEarned => starsEarned;
        
        private void Awake()
        {
            originalScale = transform.localScale;
        }
        
        public void Initialize(int level, int world)
        {
            levelNumber = level;
            worldNumber = world;
            
            if (UnityEngine.Application.isEditor)
                Debug.Log($"[LevelButton] Initializing Level {level} in World {world}");
            
            // Check if level is unlocked and get progress data
            isUnlocked = CheckIfUnlocked();
            starsEarned = GetStarsEarned();
            
            UpdateVisuals();
            SetupButton();
        }
        
        private void SetupButton()
        {
            if (button != null)
            {
                // Ensure the button is active and visible
                button.gameObject.SetActive(true);
                button.onClick.AddListener(OnButtonClick);
                button.interactable = isUnlocked;
                
                if (UnityEngine.Application.isEditor)
                    Debug.Log($"[LevelButton] Button setup complete for Level {levelNumber} - Interactable: {isUnlocked}");
                
                // Add hover effects if enabled
                if (enableHoverEffect)
                {
                    var trigger = button.gameObject.GetComponent<UnityEngine.EventSystems.EventTrigger>();
                    if (trigger == null)
                        trigger = button.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
                    
                    // Add pointer enter event
                    var enterEntry = new UnityEngine.EventSystems.EventTrigger.Entry();
                    enterEntry.eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter;
                    enterEntry.callback.AddListener((data) => { OnPointerEnter(); });
                    trigger.triggers.Add(enterEntry);
                    
                    // Add pointer exit event
                    var exitEntry = new UnityEngine.EventSystems.EventTrigger.Entry();
                    exitEntry.eventID = UnityEngine.EventSystems.EventTriggerType.PointerExit;
                    exitEntry.callback.AddListener((data) => { OnPointerExit(); });
                    trigger.triggers.Add(exitEntry);
                }
            }
        }
        
        private void UpdateVisuals()
        {
            if (UnityEngine.Application.isEditor)
                Debug.Log($"[LevelButton] Updating visuals for Level {levelNumber} - Unlocked: {isUnlocked}, Stars: {starsEarned}");
            
            // Update level text
            if (levelText != null)
                levelText.text = levelNumber.ToString();
            
            // Update lock overlay
            if (lockOverlay != null)
                lockOverlay.SetActive(!isUnlocked);
            
            // Update button color
            UpdateButtonColors();
            
            // Update stars
            UpdateStarDisplay();
            
            // Update progress ring if available
            UpdateProgressRing();
        }
        
        private void UpdateButtonColors()
        {
            Color targetColor;
            
            if (!isUnlocked)
                targetColor = lockedColor;
            else if (starsEarned > 0)
                targetColor = completedColor;
            else
                targetColor = availableColor;
            
            if (UnityEngine.Application.isEditor)
                Debug.Log($"[LevelButton] Setting color for Level {levelNumber}: {targetColor} (Unlocked: {isUnlocked})");
            
            if (button != null)
            {
                // Ensure the button's target graphic is visible
                if (button.targetGraphic != null)
                {
                    button.targetGraphic.gameObject.SetActive(true);
                    button.targetGraphic.color = targetColor;
                }
                
                var colors = button.colors;
                colors.normalColor = targetColor;
                colors.highlightedColor = targetColor * 1.2f;
                colors.selectedColor = targetColor * 0.9f;
                colors.disabledColor = targetColor * 0.5f;
                button.colors = colors;
            }
            
            if (backgroundImage != null)
            {
                backgroundImage.gameObject.SetActive(true);
                backgroundImage.color = targetColor;
            }
        }
        
        private void UpdateStarDisplay()
        {
            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] != null)
                {
                    bool shouldShow = i < starsEarned;
                    starImages[i].gameObject.SetActive(shouldShow);
                    
                    // Animate star appearance
                    if (shouldShow)
                    {
                        starImages[i].color = Color.yellow;
                    }
                }
            }
        }
        
        private void UpdateProgressRing()
        {
            if (progressRing != null && isUnlocked)
            {
                // Show progress based on best score or completion percentage
                float progress = starsEarned > 0 ? (float)starsEarned / starImages.Length : 0f;
                progressRing.fillAmount = progress;
                progressRing.gameObject.SetActive(progress > 0);
            }
        }
        
        private void OnPointerEnter()
        {
            if (isUnlocked && animationCoroutine == null)
            {
                animationCoroutine = StartCoroutine(AnimateScale(originalScale * 1.1f));
            }
        }
        
        private void OnPointerExit()
        {
            if (animationCoroutine != null)
            {
                StopCoroutine(animationCoroutine);
                animationCoroutine = null;
            }
            animationCoroutine = StartCoroutine(AnimateScale(originalScale));
        }
        
        private IEnumerator AnimateScale(Vector3 targetScale)
        {
            Vector3 startScale = transform.localScale;
            float elapsedTime = 0f;
            
            while (elapsedTime < scaleAnimationDuration)
            {
                elapsedTime += Time.unscaledDeltaTime;
                float progress = elapsedTime / scaleAnimationDuration;
                float curveValue = scaleAnimation.Evaluate(progress);
                
                transform.localScale = Vector3.Lerp(startScale, targetScale, curveValue);
                yield return null;
            }
            
            transform.localScale = targetScale;
            animationCoroutine = null;
        }
        
        private void OnButtonClick()
        {
            if (isUnlocked)
            {
                // Play click sound
                PlayClickSound();
                
                // Button press animation
                StartCoroutine(ButtonPressAnimation());
                
                // Fire the level selected event
                OnLevelSelected?.Invoke(levelNumber, worldNumber);
                
                // Publish button click event for analytics
                EventBus.Instance?.Publish(new ButtonClickEvent($"Level_{levelNumber}", $"World_{worldNumber}"));
            }
            else
            {
                // Play locked sound and show feedback
                PlayLockedSound();
                StartCoroutine(LockedFeedbackAnimation());
            }
        }
        
        private IEnumerator ButtonPressAnimation()
        {
            Vector3 pressedScale = originalScale * 0.95f;
            yield return AnimateScale(pressedScale);
            yield return new WaitForSecondsRealtime(0.1f);
            yield return AnimateScale(originalScale);
        }
        
        private IEnumerator LockedFeedbackAnimation()
        {
            // Shake animation for locked levels
            Vector3 originalPos = transform.localPosition;
            float shakeIntensity = 5f;
            float shakeDuration = 0.3f;
            float elapsedTime = 0f;
            
            while (elapsedTime < shakeDuration)
            {
                elapsedTime += Time.unscaledDeltaTime;
                float offsetX = UnityEngine.Random.Range(-shakeIntensity, shakeIntensity);
                transform.localPosition = originalPos + new Vector3(offsetX, 0, 0);
                yield return null;
            }
            
            transform.localPosition = originalPos;
        }
        
        private void PlayClickSound()
        {
            if (clickSound != null)
            {
                // Would play through audio manager in a complete implementation
                AudioSource.PlayClipAtPoint(clickSound, Camera.main.transform.position);
            }
        }
        
        private void PlayLockedSound()
        {
            if (lockedSound != null)
            {
                AudioSource.PlayClipAtPoint(lockedSound, Camera.main.transform.position);
            }
        }
        
        private bool CheckIfUnlocked()
        {
            // Level 1 is always unlocked
            if (levelNumber == 1) return true;
            
            // Check if previous level is completed
            string previousLevelKey = $"Level_{worldNumber}_{levelNumber-1}_Completed";
            return PlayerPrefs.GetInt(previousLevelKey, 0) == 1;
        }
        
        private int GetStarsEarned()
        {
            string levelKey = $"Level_{worldNumber}_{levelNumber}_Stars";
            return PlayerPrefs.GetInt(levelKey, 0);
        }
        
        /// <summary>
        /// Mark this level as completed with the given star rating
        /// </summary>
        public void SetCompleted(int stars)
        {
            stars = Mathf.Clamp(stars, 0, starImages.Length);
            
            string levelKey = $"Level_{worldNumber}_{levelNumber}_Completed";
            string starsKey = $"Level_{worldNumber}_{levelNumber}_Stars";
            
            PlayerPrefs.SetInt(levelKey, 1);
            PlayerPrefs.SetInt(starsKey, stars);
            PlayerPrefs.Save();
            
            starsEarned = stars;
            UpdateVisuals();
        }
        
        /// <summary>
        /// Refresh the button's state and visuals
        /// </summary>
        public void RefreshState()
        {
            isUnlocked = CheckIfUnlocked();
            starsEarned = GetStarsEarned();
            UpdateVisuals();
            
            if (button != null)
            {
                button.interactable = isUnlocked;
            }
        }
        
        private void OnDestroy()
        {
            if (animationCoroutine != null)
            {
                StopCoroutine(animationCoroutine);
            }
        }
    }
}