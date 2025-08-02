using System.Collections;
using _CastleCrafters.Scripts.Events;
using UnityEngine;

namespace _CastleCrafters.Scripts.UI.Core
{
    /// <summary>
    /// Base class for all UI screens in the game
    /// </summary>
    public abstract class UIScreen : MonoBehaviour
    {
        [Header("Screen Settings")]
        [SerializeField] protected string screenName;
        [SerializeField] protected bool startActive = false;
        [SerializeField] protected bool blockInput = true;
        
        [Header("Animation Settings")]
        [SerializeField] protected float animationDuration = 0.3f;
        [SerializeField] protected AnimationCurve animationCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        
        [Header("Components")]
        [SerializeField] protected CanvasGroup canvasGroup;
        [SerializeField] protected Canvas canvas;
        
        protected bool isVisible = false;
        protected bool isAnimating = false;
        protected Coroutine currentAnimation;
        
        public string ScreenName => screenName;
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
                canvasGroup.alpha = startActive ? 1f : 0f;
                canvasGroup.interactable = startActive;
                canvasGroup.blocksRaycasts = startActive;
            }
            
            gameObject.SetActive(startActive);
            isVisible = startActive;
            
            // Subscribe to events
            EventBus.Instance?.Subscribe<ShowScreenEvent>(OnShowScreenEvent);
            EventBus.Instance?.Subscribe<HideScreenEvent>(OnHideScreenEvent);
        }
        
        protected virtual void Start()
        {
            // Override in derived classes for initialization
        }
        
        protected virtual void OnDestroy()
        {
            // Unsubscribe from events
            EventBus.Instance?.Unsubscribe<ShowScreenEvent>(OnShowScreenEvent);
            EventBus.Instance?.Unsubscribe<HideScreenEvent>(OnHideScreenEvent);
        }
        
        #region Event Handlers
        
        protected virtual void OnShowScreenEvent(ShowScreenEvent evt)
        {
            if (evt.ScreenName == screenName)
            {
                Show(evt.Data);
            }
        }
        
        protected virtual void OnHideScreenEvent(HideScreenEvent evt)
        {
            if (evt.ScreenName == screenName)
            {
                Hide();
            }
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// Show the screen with optional data
        /// </summary>
        public virtual void Show(object data = null)
        {
            if (isVisible || isAnimating)
                return;
                
            gameObject.SetActive(true);
            
            // Process any data passed to the screen
            OnDataReceived(data);
            
            // Start show animation
            if (currentAnimation != null)
                StopCoroutine(currentAnimation);
                
            currentAnimation = StartCoroutine(AnimateShow());
        }
        
        /// <summary>
        /// Hide the screen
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
        /// Instantly show the screen without animation
        /// </summary>
        public virtual void ShowInstant(object data = null)
        {
            if (currentAnimation != null)
                StopCoroutine(currentAnimation);
                
            gameObject.SetActive(true);
            
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = blockInput;
            }
            
            isVisible = true;
            isAnimating = false;
            
            OnDataReceived(data);
            OnShowComplete();
        }
        
        /// <summary>
        /// Instantly hide the screen without animation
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
            
            // Publish transition start event
            EventBus.Instance?.Publish(new ScreenTransitionStartEvent(null, screenName));
            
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
            
            // Publish transition complete event
            EventBus.Instance?.Publish(new ScreenTransitionCompleteEvent(screenName));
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
            
            isVisible = false;
            isAnimating = false;
            currentAnimation = null;
            
            gameObject.SetActive(false);
            OnHideComplete();
        }
        
        #endregion
        
        #region Virtual Methods for Override
        
        /// <summary>
        /// Called when data is passed to the screen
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
        }
        
        /// <summary>
        /// Called during hide animation (0-1 progress)
        /// </summary>
        protected virtual void OnHideAnimation(float progress)
        {
            // Override in derived classes for custom animation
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