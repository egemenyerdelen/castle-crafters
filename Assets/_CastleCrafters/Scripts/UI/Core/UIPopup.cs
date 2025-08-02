using System.Collections;
using _CastleCrafters.Scripts.Events;
using UnityEngine;

namespace _CastleCrafters.Scripts.UI.Core
{
    /// <summary>
    /// Base class for all UI popups in the game
    /// </summary>
    public abstract class UIPopup : MonoBehaviour
    {
        [Header("Popup Settings")]
        [SerializeField] protected string popupName;
        [SerializeField] protected bool blockInput = true;
        [SerializeField] protected bool closeOnBackgroundClick = true;
        
        [Header("Animation Settings")]
        [SerializeField] protected float animationDuration = 0.25f;
        [SerializeField] protected AnimationCurve animationCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        
        [Header("Components")]
        [SerializeField] protected CanvasGroup canvasGroup;
        [SerializeField] protected Canvas canvas;
        [SerializeField] protected GameObject backgroundBlocker;
        
        protected bool isVisible = false;
        protected bool isAnimating = false;
        protected Coroutine currentAnimation;
        
        public string PopupName => popupName;
        public bool IsVisible => isVisible;
        public bool IsAnimating => isAnimating;
        public bool BlockInput => blockInput;
        
        protected virtual void Awake()
        {
            // Auto-assign components if not set
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
            if (canvas == null)
                canvas = GetComponent<Canvas>();
                
            // Set initial state
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
            
            gameObject.SetActive(false);
            isVisible = false;
            
            // Subscribe to events
            EventBus.Instance?.Subscribe<ShowPopupEvent>(OnShowPopupEvent);
            EventBus.Instance?.Subscribe<HidePopupEvent>(OnHidePopupEvent);
        }
        
        protected virtual void Start()
        {
            // Override in derived classes for initialization
        }
        
        protected virtual void OnDestroy()
        {
            // Unsubscribe from events
            EventBus.Instance?.Unsubscribe<ShowPopupEvent>(OnShowPopupEvent);
            EventBus.Instance?.Unsubscribe<HidePopupEvent>(OnHidePopupEvent);
        }
        
        #region Event Handlers
        
        protected virtual void OnShowPopupEvent(ShowPopupEvent evt)
        {
            if (evt.PopupName == popupName)
            {
                Show(evt.Data, evt.BlockInput);
            }
        }
        
        protected virtual void OnHidePopupEvent(HidePopupEvent evt)
        {
            if (evt.PopupName == popupName)
            {
                Hide();
            }
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// Show the popup with optional data
        /// </summary>
        public virtual void Show(object data = null, bool blockInput = true)
        {
            if (isVisible || isAnimating)
                return;

            if (UnityEngine.Application.isEditor)
                Debug.Log($"[UIPopup] Showing popup: {popupName}");
                
            gameObject.SetActive(true);
            this.blockInput = blockInput;
            
            // Process any data passed to the popup
            OnDataReceived(data);
            
            // Setup background blocker
            if (backgroundBlocker != null)
            {
                backgroundBlocker.SetActive(this.blockInput);
            }
            
            // Start show animation
            if (currentAnimation != null)
                StopCoroutine(currentAnimation);
                
            currentAnimation = StartCoroutine(AnimateShow());
        }
        
        /// <summary>
        /// Hide the popup
        /// </summary>
        public virtual void Hide()
        {
            if (!isVisible || isAnimating)
                return;
                
            // Start hide animation
            if (currentAnimation != null)
                StopCoroutine(currentAnimation);
                
            currentAnimation = StartCoroutine(AnimateHide());
        }
        
        /// <summary>
        /// Instantly show the popup without animation
        /// </summary>
        public virtual void ShowInstant(object data = null, bool blockInput = true)
        {
            if (currentAnimation != null)
                StopCoroutine(currentAnimation);
                
            gameObject.SetActive(true);
            this.blockInput = blockInput;
            
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = this.blockInput;
            }
            
            if (backgroundBlocker != null)
            {
                backgroundBlocker.SetActive(this.blockInput);
            }
            
            isVisible = true;
            isAnimating = false;
            
            OnDataReceived(data);
            OnShowComplete();
        }
        
        /// <summary>
        /// Instantly hide the popup without animation
        /// </summary>
        public virtual void HideInstant()
        {
            if (currentAnimation != null)
                StopCoroutine(currentAnimation);
                
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
            
            if (backgroundBlocker != null)
            {
                backgroundBlocker.SetActive(false);
            }
            
            isVisible = false;
            isAnimating = false;
            
            gameObject.SetActive(false);
            OnHideComplete();
        }
        
        #endregion
        
        #region Animation Methods
        
        protected virtual IEnumerator AnimateShow()
        {
            isAnimating = true;
            
            float elapsedTime = 0f;
            float startAlpha = canvasGroup != null ? canvasGroup.alpha : 0f;
            
            while (elapsedTime < animationDuration)
            {
                elapsedTime += Time.unscaledDeltaTime;
                float progress = elapsedTime / animationDuration;
                float curveValue = animationCurve.Evaluate(progress);
                
                if (canvasGroup != null)
                {
                    canvasGroup.alpha = Mathf.Lerp(startAlpha, 1f, curveValue);
                }
                
                // Custom animation logic in derived classes
                OnShowAnimation(curveValue);
                
                yield return null;
            }
            
            // Ensure final state
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = blockInput;
            }
            
            isVisible = true;
            isAnimating = false;
            currentAnimation = null;
            
            OnShowComplete();
        }
        
        protected virtual IEnumerator AnimateHide()
        {
            isAnimating = true;
            
            // Disable interaction immediately
            if (canvasGroup != null)
            {
                canvasGroup.interactable = false;
            }
            
            float elapsedTime = 0f;
            float startAlpha = canvasGroup != null ? canvasGroup.alpha : 1f;
            
            while (elapsedTime < animationDuration)
            {
                elapsedTime += Time.unscaledDeltaTime;
                float progress = elapsedTime / animationDuration;
                float curveValue = animationCurve.Evaluate(progress);
                
                if (canvasGroup != null)
                {
                    canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, curveValue);
                }
                
                // Custom animation logic in derived classes
                OnHideAnimation(curveValue);
                
                yield return null;
            }
            
            // Ensure final state
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
            }
            
            if (backgroundBlocker != null)
            {
                backgroundBlocker.SetActive(false);
            }
            
            isVisible = false;
            isAnimating = false;
            currentAnimation = null;
            
            gameObject.SetActive(false);
            OnHideComplete();
        }
        
        #endregion
        
        #region Button Handlers
        
        /// <summary>
        /// Handle background click (for closing popup)
        /// </summary>
        public virtual void OnBackgroundClick()
        {
            if (closeOnBackgroundClick && !isAnimating)
            {
                Hide();
            }
        }
        
        /// <summary>
        /// Handle close button click
        /// </summary>
        public virtual void OnCloseButtonClick()
        {
            Hide();
        }
        
        #endregion
        
        #region Virtual Methods for Override
        
        /// <summary>
        /// Called when data is passed to the popup
        /// </summary>
        protected virtual void OnDataReceived(object data)
        {
            // Override in derived classes to handle data
        }
        
        /// <summary>
        /// Called during show animation (0-1 progress)
        /// </summary>
        protected virtual void OnShowAnimation(float progress)
        {
            // Override in derived classes for custom animation
            // Default: scale from 0.8 to 1.0
            if (transform != null)
            {
                float scale = Mathf.Lerp(0.8f, 1f, progress);
                transform.localScale = Vector3.one * scale;
            }
        }
        
        /// <summary>
        /// Called during hide animation (0-1 progress)
        /// </summary>
        protected virtual void OnHideAnimation(float progress)
        {
            // Override in derived classes for custom animation
            // Default: scale from 1.0 to 0.8
            if (transform != null)
            {
                float scale = Mathf.Lerp(1f, 0.8f, progress);
                transform.localScale = Vector3.one * scale;
            }
        }
        
        /// <summary>
        /// Called when show animation completes
        /// </summary>
        protected virtual void OnShowComplete()
        {
            // Override in derived classes
        }
        
        /// <summary>
        /// Called when hide animation completes
        /// </summary>
        protected virtual void OnHideComplete()
        {
            // Override in derived classes
        }
        
        #endregion
    }
} 