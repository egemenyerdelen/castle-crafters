using System;
using System.Collections.Generic;
using UnityEngine;
using _CastleCrafters.Scripts.Core;
using _CastleCrafters.Scripts.Events.GameEvents;

namespace _CastleCrafters.Scripts.Events
{
    /// <summary>
    /// Central event system for decoupled communication between game systems.
    /// Allows any system to publish events and any system to subscribe to events.
    /// </summary>
    public class EventBus : Singleton<EventBus>
    {
        // Dictionary to store event handlers by event type
        private readonly Dictionary<Type, List<IEventHandler>> _eventHandlers = new Dictionary<Type, List<IEventHandler>>();
        
        [Header("Debug")]
        [SerializeField] private bool logEvents = false;
        
        #region Event Subscription
        
        /// <summary>
        /// Subscribe to an event type with a handler
        /// </summary>
        /// <typeparam name="T">Event type to subscribe to</typeparam>
        /// <param name="handler">Handler function to call when event is published</param>
        public void Subscribe<T>(Action<T> handler) where T : IGameEvent
        {
            Type eventType = typeof(T);
            
            if (!_eventHandlers.ContainsKey(eventType))
            {
                _eventHandlers[eventType] = new List<IEventHandler>();
            }
            
            _eventHandlers[eventType].Add(new EventHandler<T>(handler));
            
            if (logEvents)
                Debug.Log($"[EventBus] Subscribed to {eventType.Name}. Total handlers: {_eventHandlers[eventType].Count}");
        }
        
        /// <summary>
        /// Unsubscribe from an event type
        /// </summary>
        /// <typeparam name="T">Event type to unsubscribe from</typeparam>
        /// <param name="handler">Handler function to remove</param>
        public void Unsubscribe<T>(Action<T> handler) where T : IGameEvent
        {
            Type eventType = typeof(T);
            
            if (!_eventHandlers.ContainsKey(eventType)) return;
            
            var handlerToRemove = _eventHandlers[eventType].Find(h => 
                h is EventHandler<T> eventHandler && eventHandler.Handler.Equals(handler));
            
            if (handlerToRemove != null)
            {
                _eventHandlers[eventType].Remove(handlerToRemove);
                
                if (_eventHandlers[eventType].Count == 0)
                {
                    _eventHandlers.Remove(eventType);
                }
                
                if (logEvents)
                    Debug.Log($"[EventBus] Unsubscribed from {eventType.Name}");
            }
        }
        
        #endregion
        
        #region Event Publishing
        
        /// <summary>
        /// Publish an event to all subscribers
        /// </summary>
        /// <typeparam name="T">Event type to publish</typeparam>
        /// <param name="eventData">Event data to send</param>
        public void Publish<T>(T eventData) where T : IGameEvent
        {
            Type eventType = typeof(T);
            
            if (!_eventHandlers.ContainsKey(eventType))
            {
                if (logEvents)
                    Debug.Log($"[EventBus] No handlers for event {eventType.Name}");
                return;
            }
            
            if (logEvents)
            {
                Debug.Log($"[EventBus] Publishing {eventType.Name} to {_eventHandlers[eventType].Count} handlers");
            }
            
            // Create a copy of handlers to avoid issues if handlers are modified during iteration
            var handlers = new List<IEventHandler>(_eventHandlers[eventType]);
            
            foreach (var handler in handlers)
            {
                try
                {
                    handler.Handle(eventData);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[EventBus] Error handling {eventType.Name}: {ex.Message}");
                }
            }
        }
        
        #endregion
        
        #region Debug and Utility
        
        /// <summary>
        /// Clear all event handlers (useful for cleanup)
        /// </summary>
        public void ClearAllHandlers()
        {
            _eventHandlers.Clear();
            
            if (logEvents)
                Debug.Log("[EventBus] Cleared all event handlers");
        }
        
        /// <summary>
        /// Get the number of handlers for a specific event type
        /// </summary>
        public int GetHandlerCount<T>() where T : IGameEvent
        {
            Type eventType = typeof(T);
            return _eventHandlers.ContainsKey(eventType) ? _eventHandlers[eventType].Count : 0;
        }
        
        /// <summary>
        /// Get total number of registered event types
        /// </summary>
        public int GetEventTypeCount()
        {
            return _eventHandlers.Count;
        }
        
        #endregion
        
        #region Unity Lifecycle
        
        protected override void OnDestroy()
        {
            ClearAllHandlers();
            base.OnDestroy();
        }
        
        #endregion
        
        #if UNITY_EDITOR
        [UnityEditor.MenuItem("Castle Crafters/Debug/Log Event Bus Status")]
        private static void LogEventBusStatus()
        {
            if (Instance != null)
            {
                Debug.Log($"[EventBus] Event Types: {Instance.GetEventTypeCount()}");
                foreach (var kvp in Instance._eventHandlers)
                {
                    Debug.Log($"  - {kvp.Key.Name}: {kvp.Value.Count} handlers");
                }
            }
            else
            {
                Debug.Log("[EventBus] No EventBus instance found");
            }
        }
        #endif
    }
    
    #region Event Handler Interface and Implementation
    
    /// <summary>
    /// Base interface for event handlers
    /// </summary>
    internal interface IEventHandler
    {
        void Handle(object eventData);
    }
    
    /// <summary>
    /// Generic event handler implementation
    /// </summary>
    internal class EventHandler<T> : IEventHandler where T : IGameEvent
    {
        public Action<T> Handler { get; }
        
        public EventHandler(Action<T> handler)
        {
            Handler = handler;
        }
        
        public void Handle(object eventData)
        {
            if (eventData is T typedEvent)
            {
                Handler?.Invoke(typedEvent);
            }
        }
    }
    
    #endregion
} 