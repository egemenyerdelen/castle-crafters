using System.Collections;
using System.Collections.Generic;
using _CastleCrafters.Scripts.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _CastleCrafters.Scripts.UI.Core
{
    /// <summary>
    /// Manages display of temporary notification messages
    /// </summary>
    public class UINotificationPanel : MonoBehaviour
    {
        [Header("Notification Settings")]
        [SerializeField] private Transform notificationContainer;
        [SerializeField] private GameObject notificationPrefab;
        [SerializeField] private float defaultDuration = 3f;
        [SerializeField] private int maxNotifications = 5;
        
        [Header("Animation")]
        [SerializeField] private float slideInDuration = 0.3f;
        [SerializeField] private float slideOutDuration = 0.2f;
        [SerializeField] private AnimationCurve slideInCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField] private AnimationCurve slideOutCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);
        
        [Header("Colors")]
        [SerializeField] private Color infoColor = Color.blue;
        [SerializeField] private Color successColor = Color.green;
        [SerializeField] private Color warningColor = Color.yellow;
        [SerializeField] private Color errorColor = Color.red;
        
        private Queue<UINotificationItem> notificationQueue = new Queue<UINotificationItem>();
        private List<UINotificationItem> activeNotifications = new List<UINotificationItem>();
        
        private void Awake()
        {
            // Subscribe to notification events
            EventBus.Instance?.Subscribe<ShowNotificationEvent>(OnShowNotificationEvent);
        }
        
        private void OnDestroy()
        {
            // Unsubscribe from events
            EventBus.Instance?.Unsubscribe<ShowNotificationEvent>(OnShowNotificationEvent);
        }
        
        #region Event Handlers
        
        private void OnShowNotificationEvent(ShowNotificationEvent evt)
        {
            ShowNotification(evt.Message, evt.Type, evt.Duration);
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// Show a notification message
        /// </summary>
        public void ShowNotification(string message, NotificationType type = NotificationType.Info, float duration = -1f)
        {
            if (string.IsNullOrEmpty(message))
                return;
            
            if (duration < 0)
                duration = defaultDuration;
            
            // Create notification item
            UINotificationItem notification = CreateNotificationItem(message, type, duration);
            
            if (notification != null)
            {
                // Add to queue if we have too many active notifications
                if (activeNotifications.Count >= maxNotifications)
                {
                    notificationQueue.Enqueue(notification);
                    notification.gameObject.SetActive(false);
                }
                else
                {
                    ShowNotificationItem(notification);
                }
            }
        }
        
        /// <summary>
        /// Clear all notifications
        /// </summary>
        public void ClearAllNotifications()
        {
            // Clear queue
            while (notificationQueue.Count > 0)
            {
                var notification = notificationQueue.Dequeue();
                if (notification != null && notification.gameObject != null)
                {
                    Destroy(notification.gameObject);
                }
            }
            
            // Clear active notifications
            for (int i = activeNotifications.Count - 1; i >= 0; i--)
            {
                if (activeNotifications[i] != null)
                {
                    HideNotificationItem(activeNotifications[i], true);
                }
            }
        }
        
        #endregion
        
        #region Private Methods
        
        private UINotificationItem CreateNotificationItem(string message, NotificationType type, float duration)
        {
            if (notificationPrefab == null || notificationContainer == null)
            {
                Debug.LogWarning("UINotificationPanel: Missing prefab or container!");
                return null;
            }
            
            GameObject notificationObj = Instantiate(notificationPrefab, notificationContainer);
            UINotificationItem notification = notificationObj.GetComponent<UINotificationItem>();
            
            if (notification == null)
            {
                notification = notificationObj.AddComponent<UINotificationItem>();
            }
            
            // Setup notification
            notification.Initialize(message, type, duration, GetColorForType(type));
            notification.OnNotificationComplete += OnNotificationComplete;
            
            return notification;
        }
        
        private void ShowNotificationItem(UINotificationItem notification)
        {
            if (notification == null)
                return;
            
            activeNotifications.Add(notification);
            notification.gameObject.SetActive(true);
            
            // Start animation
            StartCoroutine(AnimateNotificationIn(notification));
        }
        
        private void HideNotificationItem(UINotificationItem notification, bool immediate = false)
        {
            if (notification == null)
                return;
            
            if (immediate)
            {
                OnNotificationComplete(notification);
            }
            else
            {
                StartCoroutine(AnimateNotificationOut(notification));
            }
        }
        
        private void OnNotificationComplete(UINotificationItem notification)
        {
            if (notification == null)
                return;
            
            // Remove from active list
            activeNotifications.Remove(notification);
            
            // Destroy the notification
            if (notification.gameObject != null)
            {
                Destroy(notification.gameObject);
            }
            
            // Show next notification from queue
            if (notificationQueue.Count > 0 && activeNotifications.Count < maxNotifications)
            {
                var nextNotification = notificationQueue.Dequeue();
                if (nextNotification != null)
                {
                    ShowNotificationItem(nextNotification);
                }
            }
        }
        
        private Color GetColorForType(NotificationType type)
        {
            switch (type)
            {
                case NotificationType.Info:
                    return infoColor;
                case NotificationType.Success:
                    return successColor;
                case NotificationType.Warning:
                    return warningColor;
                case NotificationType.Error:
                    return errorColor;
                default:
                    return infoColor;
            }
        }
        
        #endregion
        
        #region Animation
        
        private IEnumerator AnimateNotificationIn(UINotificationItem notification)
        {
            if (notification == null)
                yield break;
            
            RectTransform rectTransform = notification.GetComponent<RectTransform>();
            if (rectTransform == null)
                yield break;
            
            // Start from off-screen (right side)
            Vector3 startPosition = rectTransform.anchoredPosition;
            Vector3 targetPosition = startPosition;
            startPosition.x = Screen.width; // Off-screen to the right
            
            rectTransform.anchoredPosition = startPosition;
            
            float elapsedTime = 0f;
            
            while (elapsedTime < slideInDuration)
            {
                elapsedTime += Time.unscaledDeltaTime;
                float progress = elapsedTime / slideInDuration;
                float curveValue = slideInCurve.Evaluate(progress);
                
                rectTransform.anchoredPosition = Vector3.Lerp(startPosition, targetPosition, curveValue);
                
                yield return null;
            }
            
            // Ensure final position
            rectTransform.anchoredPosition = targetPosition;
            
            // Start the notification timer
            notification.StartTimer();
        }
        
        private IEnumerator AnimateNotificationOut(UINotificationItem notification)
        {
            if (notification == null)
                yield break;
            
            RectTransform rectTransform = notification.GetComponent<RectTransform>();
            if (rectTransform == null)
            {
                OnNotificationComplete(notification);
                yield break;
            }
            
            Vector3 startPosition = rectTransform.anchoredPosition;
            Vector3 targetPosition = startPosition;
            targetPosition.x = Screen.width; // Off-screen to the right
            
            float elapsedTime = 0f;
            
            while (elapsedTime < slideOutDuration)
            {
                elapsedTime += Time.unscaledDeltaTime;
                float progress = elapsedTime / slideOutDuration;
                float curveValue = slideOutCurve.Evaluate(progress);
                
                rectTransform.anchoredPosition = Vector3.Lerp(startPosition, targetPosition, curveValue);
                
                yield return null;
            }
            
            // Complete the notification
            OnNotificationComplete(notification);
        }
        
        #endregion
    }
    
    /// <summary>
    /// Individual notification item component
    /// </summary>
    public class UINotificationItem : MonoBehaviour
    {
        [Header("UI Components")]
        [SerializeField] private TextMeshProUGUI messageText;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Button closeButton;
        
        private float duration;
        private Coroutine timerCoroutine;
        
        public System.Action<UINotificationItem> OnNotificationComplete;
        
        private void Awake()
        {
            // Auto-find components if not assigned
            if (messageText == null)
                messageText = GetComponentInChildren<TextMeshProUGUI>();
            
            if (backgroundImage == null)
                backgroundImage = GetComponent<Image>();
            
            if (closeButton == null)
                closeButton = GetComponentInChildren<Button>();
            
            // Setup close button
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(OnCloseButtonClick);
            }
        }
        
        public void Initialize(string message, NotificationType type, float duration, Color backgroundColor)
        {
            this.duration = duration;
            
            // Set message
            if (messageText != null)
            {
                messageText.text = message;
            }
            
            // Set background color
            if (backgroundImage != null)
            {
                backgroundImage.color = backgroundColor;
            }
        }
        
        public void StartTimer()
        {
            if (duration > 0)
            {
                timerCoroutine = StartCoroutine(TimerCoroutine());
            }
        }
        
        private IEnumerator TimerCoroutine()
        {
            yield return new WaitForSecondsRealtime(duration);
            OnNotificationComplete?.Invoke(this);
        }
        
        private void OnCloseButtonClick()
        {
            if (timerCoroutine != null)
            {
                StopCoroutine(timerCoroutine);
            }
            
            OnNotificationComplete?.Invoke(this);
        }
        
        private void OnDestroy()
        {
            if (timerCoroutine != null)
            {
                StopCoroutine(timerCoroutine);
            }
            
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(OnCloseButtonClick);
            }
        }
    }
} 