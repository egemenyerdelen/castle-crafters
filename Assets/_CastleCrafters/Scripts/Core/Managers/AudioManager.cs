using UnityEngine;
using _CastleCrafters.Scripts.Core;
using _CastleCrafters.Scripts.Events;
using _CastleCrafters.Scripts.Events.GameEvents;

namespace _CastleCrafters.Scripts.Core.Managers
{
    /// <summary>
    /// Central audio management system for all game sounds
    /// </summary>
    public class AudioManager : Singleton<AudioManager>
    {
        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource uiSource;
        
        [Header("Tile Match Sounds")]
        [SerializeField] private AudioClip normalMatchSound;
        [SerializeField] private AudioClip specialMatchSound;
        [SerializeField] private AudioClip comboMatchSound;
        
        [Header("UI Sounds")]
        [SerializeField] private AudioClip buttonClickSound;
        [SerializeField] private AudioClip levelCompleteSound;
        [SerializeField] private AudioClip levelFailSound;
        
        [Header("Volume Settings")]
        [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.7f;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float uiVolume = 0.8f;
        
        [Header("Debug")]
        [SerializeField] private bool debugMode = false;
        
        // Save keys for volume settings
        private const string MASTER_VOLUME_KEY = "Audio_MasterVolume";
        private const string MUSIC_VOLUME_KEY = "Audio_MusicVolume";
        private const string SFX_VOLUME_KEY = "Audio_SFXVolume";
        private const string UI_VOLUME_KEY = "Audio_UIVolume";
        
        #region Unity Lifecycle
        
        protected override void Awake()
        {
            base.Awake();
            InitializeAudioSources();
            LoadVolumeSettings();
        }
        
        private void Start()
        {
            SubscribeToEvents();
            
            if (debugMode)
                Debug.Log("[AudioManager] Initialized and subscribed to events");
        }
        
        protected override void OnDestroy()
        {
            UnsubscribeFromEvents();
            base.OnDestroy();
        }
        
        #endregion
        
        #region Initialization
        
        private void InitializeAudioSources()
        {
            // Create audio sources if they don't exist
            if (musicSource == null)
            {
                GameObject musicGO = new GameObject("Music Source");
                musicGO.transform.SetParent(transform);
                musicSource = musicGO.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
            }
            
            if (sfxSource == null)
            {
                GameObject sfxGO = new GameObject("SFX Source");
                sfxGO.transform.SetParent(transform);
                sfxSource = sfxGO.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }
            
            if (uiSource == null)
            {
                GameObject uiGO = new GameObject("UI Source");
                uiGO.transform.SetParent(transform);
                uiSource = uiGO.AddComponent<AudioSource>();
                uiSource.playOnAwake = false;
            }
        }
        
        private void LoadVolumeSettings()
        {
            masterVolume = PlayerPrefs.GetFloat(MASTER_VOLUME_KEY, 1f);
            musicVolume = PlayerPrefs.GetFloat(MUSIC_VOLUME_KEY, 0.7f);
            sfxVolume = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1f);
            uiVolume = PlayerPrefs.GetFloat(UI_VOLUME_KEY, 0.8f);
            
            ApplyVolumeSettings();
        }
        
        #endregion
        
        #region Event Subscription
        
        private void SubscribeToEvents()
        {
            EventBus.Instance?.Subscribe<MatchMadeEvent>(OnMatchMade);
            EventBus.Instance?.Subscribe<PuzzleLevelCompletedEvent>(OnLevelCompleted);
        }
        
        private void UnsubscribeFromEvents()
        {
            EventBus.Instance?.Unsubscribe<MatchMadeEvent>(OnMatchMade);
            EventBus.Instance?.Unsubscribe<PuzzleLevelCompletedEvent>(OnLevelCompleted);
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnMatchMade(MatchMadeEvent matchEvent)
        {
            // Choose sound based on match type
            AudioClip soundToPlay = null;
            
            if (matchEvent.IsSpecialMatch)
            {
                soundToPlay = specialMatchSound;
                if (debugMode)
                    Debug.Log($"[AudioManager] Playing special match sound for {matchEvent.TileCount} tiles");
            }
            else
            {
                soundToPlay = normalMatchSound;
                if (debugMode)
                    Debug.Log($"[AudioManager] Playing normal match sound for {matchEvent.TileCount} tiles");
            }
            
            // Play the sound
            PlaySFX(soundToPlay);
        }
        
        private void OnLevelCompleted(PuzzleLevelCompletedEvent levelEvent)
        {
            PlaySFX(levelCompleteSound);
            
            if (debugMode)
                Debug.Log($"[AudioManager] Playing level complete sound for level {levelEvent.LevelId}");
        }
        
        #endregion
        
        #region Public Audio Methods
        
        /// <summary>
        /// Play a sound effect
        /// </summary>
        public void PlaySFX(AudioClip clip, float volumeMultiplier = 1f)
        {
            if (clip == null || sfxSource == null) return;
            
            sfxSource.PlayOneShot(clip, volumeMultiplier);
        }
        
        /// <summary>
        /// Play a UI sound
        /// </summary>
        public void PlayUISound(AudioClip clip, float volumeMultiplier = 1f)
        {
            if (clip == null || uiSource == null) return;
            
            uiSource.PlayOneShot(clip, volumeMultiplier);
        }
        
        /// <summary>
        /// Play background music
        /// </summary>
        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (clip == null || musicSource == null) return;
            
            musicSource.clip = clip;
            musicSource.loop = loop;
            musicSource.Play();
        }
        
        /// <summary>
        /// Stop all audio
        /// </summary>
        public void StopAll()
        {
            musicSource?.Stop();
            sfxSource?.Stop();
            uiSource?.Stop();
        }
        
        #endregion
        
        #region Volume Control
        
        public void SetMasterVolume(float volume)
        {
            masterVolume = Mathf.Clamp01(volume);
            ApplyVolumeSettings();
            PlayerPrefs.SetFloat(MASTER_VOLUME_KEY, masterVolume);
        }
        
        public void SetMusicVolume(float volume)
        {
            musicVolume = Mathf.Clamp01(volume);
            ApplyVolumeSettings();
            PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, musicVolume);
        }
        
        public void SetSFXVolume(float volume)
        {
            sfxVolume = Mathf.Clamp01(volume);
            ApplyVolumeSettings();
            PlayerPrefs.SetFloat(SFX_VOLUME_KEY, sfxVolume);
        }
        
        public void SetUIVolume(float volume)
        {
            uiVolume = Mathf.Clamp01(volume);
            ApplyVolumeSettings();
            PlayerPrefs.SetFloat(UI_VOLUME_KEY, uiVolume);
        }
        
        private void ApplyVolumeSettings()
        {
            if (musicSource != null)
                musicSource.volume = masterVolume * musicVolume;
            
            if (sfxSource != null)
                sfxSource.volume = masterVolume * sfxVolume;
            
            if (uiSource != null)
                uiSource.volume = masterVolume * uiVolume;
        }
        
        #endregion
        
        #region Properties
        
        public float MasterVolume => masterVolume;
        public float MusicVolume => musicVolume;
        public float SFXVolume => sfxVolume;
        public float UIVolume => uiVolume;
        
        #endregion
    }
} 