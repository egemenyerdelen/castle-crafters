using _CastleCrafters.Scripts.Core.Managers;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;
using _CastleCrafters.Scripts.UI.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RefreshUIEvent = _CastleCrafters.Scripts.UI.Core.RefreshUIEvent;

namespace _CastleCrafters.Scripts.UI.Components
{
    /// <summary>
    /// UI component for displaying a specific resource amount
    /// </summary>
    public class ResourceDisplay : MonoBehaviour, IRefreshable
    {
        [Header("Resource Settings")]
        [SerializeField] private ResourceType resourceType;
        [SerializeField] private bool animateChanges = true;
        [SerializeField] private float animationDuration = 0.5f;
        
        [Header("UI Components")]
        [SerializeField] private TextMeshProUGUI amountText;
        [SerializeField] private Image resourceIcon;
        [SerializeField] private Button resourceButton; // Optional, for clicking on resource
        
        [Header("Animation")]
        [SerializeField] private AnimationCurve scaleCurve = AnimationCurve.EaseInOut(0, 1, 1, 1.2f);
        [SerializeField] private Color positiveChangeColor = Color.green;
        [SerializeField] private Color negativeChangeColor = Color.red;
        
        private TokenInventory tokenInventory;
        private int currentAmount;
        private int displayedAmount;
        private Coroutine animationCoroutine;
        
        public ResourceType ResourceType => resourceType;
        public int CurrentAmount => currentAmount;
        
        private void Awake()
        {
            // Subscribe to resource change events
            EventBus.Instance?.Subscribe<ResourceChangedEvent>(OnResourceChanged);
            EventBus.Instance?.Subscribe<RefreshUIEvent>(OnRefreshUI);
        }
        
        private void Start()
        {
            // Debug logging to track initialization
            Debug.Log($"[ResourceDisplay] Start() called for {resourceType}");
            
            // Get token inventory reference with retry logic
            TryGetTokenInventory();
            
            // Setup button if present
            if (resourceButton != null)
            {
                resourceButton.onClick.AddListener(OnResourceButtonClick);
            }
            
            // Initial update with delay to ensure TokenInventory is ready
            StartCoroutine(DelayedInitialRefresh());
        }
        
        private void TryGetTokenInventory()
        {
            tokenInventory = TokenInventory.Instance;
            if (tokenInventory == null)
            {
                Debug.LogWarning($"[ResourceDisplay] TokenInventory.Instance is null for {resourceType} - will retry in RefreshUI");
            }
            else
            {
                Debug.Log($"[ResourceDisplay] Successfully got TokenInventory for {resourceType}");
            }
        }
        
        private System.Collections.IEnumerator DelayedInitialRefresh()
        {
            // Wait a frame to ensure all singletons are initialized
            yield return null;
            
            // Try to get TokenInventory again if we don't have it
            if (tokenInventory == null)
            {
                TryGetTokenInventory();
            }
            
            // Initial refresh
            RefreshUI();
        }
        
        private void OnDestroy()
        {
            // Unsubscribe from events
            EventBus.Instance?.Unsubscribe<ResourceChangedEvent>(OnResourceChanged);
            EventBus.Instance?.Unsubscribe<RefreshUIEvent>(OnRefreshUI);
            
            // Remove button listener
            if (resourceButton != null)
            {
                resourceButton.onClick.RemoveListener(OnResourceButtonClick);
            }
        }
        
        #region Event Handlers
        
        private void OnResourceChanged(ResourceChangedEvent evt)
        {
            if (evt.ResourceType == resourceType)
            {
                UpdateDisplay(evt.NewAmount);
            }
        }
        
        private void OnRefreshUI(RefreshUIEvent evt)
        {
            RefreshUI();
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// Refresh the display to match current inventory
        /// </summary>
        public void RefreshUI()
        {
            Debug.Log($"[ResourceDisplay] RefreshUI() called for {resourceType}");
            
            if (tokenInventory == null)
            {
                Debug.LogWarning($"[ResourceDisplay] TokenInventory is null, attempting to get instance for {resourceType}");
                tokenInventory = TokenInventory.Instance;
                if (tokenInventory == null)
                {
                    Debug.LogError($"[ResourceDisplay] TokenInventory not found for {resourceType} - cannot display resource amount");
                    
                    // Show error state in UI
                    if (amountText != null)
                    {
                        amountText.text = "?";
                        amountText.color = Color.red;
                    }
                    return;
                }
            }
            
            int newAmount = tokenInventory.GetTokenAmount(resourceType);
            Debug.Log($"[ResourceDisplay] Got amount {newAmount} for {resourceType}");
            
            UpdateDisplay(newAmount, false); // Don't animate on refresh
            
            // Update icon if we have TokenData
            UpdateResourceIcon();
        }
        
        /// <summary>
        /// Set the resource type and refresh
        /// </summary>
        public void SetResourceType(ResourceType newResourceType)
        {
            resourceType = newResourceType;
            RefreshUI();
        }
        
        /// <summary>
        /// Force update the display with a specific amount
        /// </summary>
        public void SetAmount(int amount, bool animate = false)
        {
            UpdateDisplay(amount, animate);
        }
        
        #endregion
        
        #region Private Methods
        
        private void UpdateDisplay(int newAmount, bool animate = true)
        {
            int previousAmount = currentAmount;
            currentAmount = newAmount;
            
            if (animate && animateChanges && gameObject.activeInHierarchy && amountText != null)
            {
                // Stop any existing animation
                if (animationCoroutine != null)
                {
                    StopCoroutine(animationCoroutine);
                }
                
                // Start new animation
                animationCoroutine = StartCoroutine(AnimateAmountChange(previousAmount, newAmount));
            }
            else
            {
                // Update immediately
                displayedAmount = newAmount;
                UpdateText();
            }
        }
        
        private System.Collections.IEnumerator AnimateAmountChange(int fromAmount, int toAmount)
        {
            // Safety check - if amountText is null, just update immediately
            if (amountText == null)
            {
                displayedAmount = toAmount;
                UpdateText();
                animationCoroutine = null;
                yield break;
            }
            
            float elapsedTime = 0f;
            bool isIncrease = toAmount > fromAmount;
            
            // Color flash effect
            Color originalColor = amountText.color;
            Color flashColor = isIncrease ? positiveChangeColor : negativeChangeColor;
            
            while (elapsedTime < animationDuration)
            {
                elapsedTime += Time.unscaledDeltaTime;
                float progress = elapsedTime / animationDuration;
                
                // Animate number
                displayedAmount = Mathf.RoundToInt(Mathf.Lerp(fromAmount, toAmount, progress));
                
                // Animate scale
                float scaleMultiplier = scaleCurve.Evaluate(progress);
                transform.localScale = Vector3.one * scaleMultiplier;
                
                // Animate color (with null check)
                if (amountText != null)
                {
                    if (progress < 0.3f)
                    {
                        float colorProgress = progress / 0.3f;
                        amountText.color = Color.Lerp(originalColor, flashColor, colorProgress);
                    }
                    else if (progress > 0.7f)
                    {
                        float colorProgress = (progress - 0.7f) / 0.3f;
                        amountText.color = Color.Lerp(flashColor, originalColor, colorProgress);
                    }
                }
                
                UpdateText();
                yield return null;
            }
            
            // Ensure final state
            displayedAmount = toAmount;
            transform.localScale = Vector3.one;
            if (amountText != null)
            {
                amountText.color = originalColor;
            }
            UpdateText();
            
            animationCoroutine = null;
        }
        
        private void UpdateText()
        {
            if (amountText != null)
            {
                amountText.text = FormatAmount(displayedAmount);
            }
        }
        
        private string FormatAmount(int amount)
        {
            // Format large numbers nicely
            if (amount >= 1000000)
            {
                return $"{amount / 1000000f:F1}M";
            }
            else if (amount >= 1000)
            {
                return $"{amount / 1000f:F1}K";
            }
            else
            {
                return amount.ToString();
            }
        }
        
        private void OnResourceButtonClick()
        {
            // Publish button click event for analytics/sound
            EventBus.Instance?.Publish(new ButtonClickEvent($"Resource_{resourceType}", gameObject.name));
            
            // You can add more functionality here, like opening a resource info popup
            Debug.Log($"Clicked on {resourceType} display - Current amount: {currentAmount}");
        }
        
        private void UpdateResourceIcon()
        {
            if (resourceIcon != null && tokenInventory != null)
            {
                var tokenData = tokenInventory.GetTokenData(resourceType);
                if (tokenData != null && tokenData.Icon != null)
                {
                    resourceIcon.sprite = tokenData.Icon;
                    resourceIcon.color = tokenData.IconColor;
                    Debug.Log($"[ResourceDisplay] Updated icon for {resourceType}");
                }
                else
                {
                    Debug.LogWarning($"[ResourceDisplay] No icon found for {resourceType}");
                }
            }
        }
        
        #endregion
        
        #region Editor Helpers
        
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private void OnValidate()
        {
            // Auto-find components in editor
            if (amountText == null)
                amountText = GetComponentInChildren<TextMeshProUGUI>();
            
            if (resourceIcon == null)
                resourceIcon = GetComponentInChildren<Image>();
                
            if (resourceButton == null)
                resourceButton = GetComponent<Button>();
        }
        
        #endregion
    }
} 