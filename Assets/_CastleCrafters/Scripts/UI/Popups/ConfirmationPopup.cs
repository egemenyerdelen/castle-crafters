using System;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.UI.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace _CastleCrafters.Scripts.UI.Popups
{
    /// <summary>
    /// Reusable confirmation popup for yes/no decisions
    /// </summary>
    public class ConfirmationPopup : UIPopup
    {
        [Header("UI Components")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI messageText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;
        [SerializeField] private TextMeshProUGUI confirmButtonText;
        [SerializeField] private TextMeshProUGUI cancelButtonText;
        
        [Header("Default Texts")]
        [SerializeField] private string defaultTitle = "Confirmation";
        [SerializeField] private string defaultConfirmText = "Confirm";
        [SerializeField] private string defaultCancelText = "Cancel";
        
        private Action onConfirm;
        private Action onCancel;
        private ConfirmationData currentData;
        
        protected override void Awake()
        {
            base.Awake();
            
            // Set popup name
            popupName = "ConfirmationPopup";
            
            // Don't close on background click by default
            closeOnBackgroundClick = false;
        }
        
        protected override void Start()
        {
            base.Start();
            
            // Setup button listeners
            SetupButtons();
        }
        
        protected override void OnDestroy()
        {
            CleanupButtons();
            base.OnDestroy();
        }
        
        #region Button Setup
        
        private void SetupButtons()
        {
            if (confirmButton != null)
                confirmButton.onClick.AddListener(OnConfirmButtonClick);
                
            if (cancelButton != null)
                cancelButton.onClick.AddListener(OnCancelButtonClick);
        }
        
        private void CleanupButtons()
        {
            if (confirmButton != null)
                confirmButton.onClick.RemoveListener(OnConfirmButtonClick);
                
            if (cancelButton != null)
                cancelButton.onClick.RemoveListener(OnCancelButtonClick);
        }
        
        #endregion
        
        #region Button Handlers
        
        private void OnConfirmButtonClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("Confirm", popupName));
            
            // Execute confirm action
            onConfirm?.Invoke();
            
            // Hide popup
            Hide();
        }
        
        private void OnCancelButtonClick()
        {
            EventBus.Instance?.Publish(new ButtonClickEvent("Cancel", popupName));
            
            // Execute cancel action
            onCancel?.Invoke();
            
            // Hide popup
            Hide();
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// Show confirmation popup with custom data
        /// </summary>
        public void ShowConfirmation(ConfirmationData data)
        {
            currentData = data;
            onConfirm = data.onConfirm;
            onCancel = data.onCancel;
            
            UpdateUI();
            Show();
        }
        
        /// <summary>
        /// Show confirmation popup with simple parameters
        /// </summary>
        public void ShowConfirmation(string message, Action onConfirm, Action onCancel = null, 
                                   string title = null, string confirmText = null, string cancelText = null)
        {
            var data = new ConfirmationData
            {
                title = title ?? defaultTitle,
                message = message,
                confirmButtonText = confirmText ?? defaultConfirmText,
                cancelButtonText = cancelText ?? defaultCancelText,
                onConfirm = onConfirm,
                onCancel = onCancel
            };
            
            ShowConfirmation(data);
        }
        
        #endregion
        
        #region Private Methods
        
        private void UpdateUI()
        {
            if (currentData == null)
                return;
            
            // Update title
            if (titleText != null)
            {
                titleText.text = !string.IsNullOrEmpty(currentData.title) ? currentData.title : defaultTitle;
            }
            
            // Update message
            if (messageText != null)
            {
                messageText.text = currentData.message ?? "";
            }
            
            // Update button texts
            if (confirmButtonText != null)
            {
                confirmButtonText.text = !string.IsNullOrEmpty(currentData.confirmButtonText) ? 
                                       currentData.confirmButtonText : defaultConfirmText;
            }
            
            if (cancelButtonText != null)
            {
                cancelButtonText.text = !string.IsNullOrEmpty(currentData.cancelButtonText) ? 
                                      currentData.cancelButtonText : defaultCancelText;
            }
            
            // Update button colors if specified
            if (currentData.confirmButtonColor.HasValue && confirmButton != null)
            {
                var colors = confirmButton.colors;
                colors.normalColor = currentData.confirmButtonColor.Value;
                confirmButton.colors = colors;
            }
            
            if (currentData.cancelButtonColor.HasValue && cancelButton != null)
            {
                var colors = cancelButton.colors;
                colors.normalColor = currentData.cancelButtonColor.Value;
                cancelButton.colors = colors;
            }
            
            // Show/hide cancel button if needed
            if (cancelButton != null)
            {
                cancelButton.gameObject.SetActive(currentData.showCancelButton);
            }
        }
        
        #endregion
        
        #region Popup Overrides
        
        protected override void OnDataReceived(object data)
        {
            base.OnDataReceived(data);
            
            if (data is ConfirmationData confirmationData)
            {
                ShowConfirmation(confirmationData);
            }
            else if (data is string message)
            {
                ShowConfirmation(message, null);
            }
        }
        
        protected override void OnHideComplete()
        {
            base.OnHideComplete();
            
            // Clear references to prevent memory leaks
            onConfirm = null;
            onCancel = null;
            currentData = null;
        }
        
        #endregion
        
        #region Input Handling
        
        private void Update()
        {
            if (IsVisible)
            {
                // Handle keyboard shortcuts using new Input System
                var keyboard = Keyboard.current;
                if (keyboard != null)
                {
                    if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                    {
                        OnConfirmButtonClick();
                    }
                    else if (keyboard.escapeKey.wasPressedThisFrame)
                    {
                        OnCancelButtonClick();
                    }
                }
            }
        }
        
        #endregion
    }
    
    /// <summary>
    /// Data structure for confirmation popup configuration
    /// </summary>
    [System.Serializable]
    public class ConfirmationData
    {
        public string title;
        public string message;
        public string confirmButtonText;
        public string cancelButtonText;
        public bool showCancelButton = true;
        public Color? confirmButtonColor;
        public Color? cancelButtonColor;
        public Action onConfirm;
        public Action onCancel;
    }
    
    /// <summary>
    /// Static utility class for easy confirmation popup usage
    /// </summary>
    public static class ConfirmationPopupHelper
    {
        /// <summary>
        /// Show a simple yes/no confirmation
        /// </summary>
        public static void ShowYesNo(string message, Action onYes, Action onNo = null, string title = "Confirmation")
        {
            EventBus.Instance?.Publish(new ShowPopupEvent("ConfirmationPopup", new ConfirmationData
            {
                title = title,
                message = message,
                confirmButtonText = "Yes",
                cancelButtonText = "No",
                onConfirm = onYes,
                onCancel = onNo
            }));
        }
        
        /// <summary>
        /// Show a delete confirmation (red confirm button)
        /// </summary>
        public static void ShowDeleteConfirmation(string itemName, Action onDelete, Action onCancel = null)
        {
            EventBus.Instance?.Publish(new ShowPopupEvent("ConfirmationPopup", new ConfirmationData
            {
                title = "Delete Confirmation",
                message = $"Are you sure you want to delete {itemName}? This action cannot be undone.",
                confirmButtonText = "Delete",
                cancelButtonText = "Cancel",
                confirmButtonColor = Color.red,
                onConfirm = onDelete,
                onCancel = onCancel
            }));
        }
        
        /// <summary>
        /// Show a quit game confirmation
        /// </summary>
        public static void ShowQuitConfirmation(Action onQuit, Action onCancel = null)
        {
            EventBus.Instance?.Publish(new ShowPopupEvent("ConfirmationPopup", new ConfirmationData
            {
                title = "Quit Game",
                message = "Are you sure you want to quit? Any unsaved progress will be lost.",
                confirmButtonText = "Quit",
                cancelButtonText = "Cancel",
                onConfirm = onQuit,
                onCancel = onCancel
            }));
        }
        
        /// <summary>
        /// Show a purchase confirmation
        /// </summary>
        public static void ShowPurchaseConfirmation(string itemName, int cost, string currency, Action onPurchase, Action onCancel = null)
        {
            EventBus.Instance?.Publish(new ShowPopupEvent("ConfirmationPopup", new ConfirmationData
            {
                title = "Purchase Confirmation",
                message = $"Purchase {itemName} for {cost} {currency}?",
                confirmButtonText = "Purchase",
                cancelButtonText = "Cancel",
                confirmButtonColor = Color.green,
                onConfirm = onPurchase,
                onCancel = onCancel
            }));
        }
    }
} 