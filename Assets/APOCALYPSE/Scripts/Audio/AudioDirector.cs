using System.Collections;
using Apocalypse.Core;
using Apocalypse.SaveSystem;
using UnityEngine;

namespace Apocalypse.Audio
{
    /// <summary>
    /// Plays the user's custom horror background music (CustomAudio/bgm_horror -> MUSICA DE FONDO.mp3)
    /// and custom wave-transition music (CustomAudio/next_wave -> SIGUIENTE OLEADA.mp3):
    /// - When a wave finishes / resets, smoothly fades DOWN the background music,
    ///   plays SIGUIENTE OLEADA.mp3 completely, and once it ends smoothly fades the background music back UP!
    /// </summary>
    public class AudioDirector : MonoBehaviour
    {
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioClip menuMusic;
        [SerializeField] private AudioClip waveMusic;
        [SerializeField] private AudioClip bossMusic;
        [SerializeField] private AudioClip gameOverStinger;

        private AudioSource _waveTransitionSource;
        private AudioClip _customBgm;
        private AudioClip _customNextWave;
        private float _targetMusicVol = 0.58f;
        private bool _isDuckingForWaveMusic;
        private Coroutine _waveDuckCoroutine;

        private void Awake()
        {
            menuMusic = null;
            waveMusic = null;
            bossMusic = null;

            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
                musicSource.spatialBlend = 0f;
            }

            _waveTransitionSource = gameObject.AddComponent<AudioSource>();
            _waveTransitionSource.loop = false;
            _waveTransitionSource.playOnAwake = false;
            _waveTransitionSource.spatialBlend = 0f;

            _customBgm = Resources.Load<AudioClip>("CustomAudio/bgm_horror");
            _customNextWave = Resources.Load<AudioClip>("CustomAudio/next_wave");

            SilenceLegacyDrumSources();
            ApplyVolumes();
            StartBackgroundMusic();
        }

        private void OnEnable()
        {
            GameEvents.StateChanged += OnState;
            GameEvents.BossSpawned += OnBoss;
            GameEvents.WaveStarted += OnWaveStarted;
            GameEvents.WaveCleared += OnWaveCleared;
        }

        private void OnDisable()
        {
            GameEvents.StateChanged -= OnState;
            GameEvents.BossSpawned -= OnBoss;
            GameEvents.WaveStarted -= OnWaveStarted;
            GameEvents.WaveCleared -= OnWaveCleared;
        }

        public void ApplyVolumes()
        {
            var s = SaveService.Instance != null ? SaveService.Instance.Data.Settings : null;
            float master = s != null ? s.MasterVolume : 1f;
            float music = s != null ? s.MusicVolume : 0.78f;
            AudioListener.volume = master;
            _targetMusicVol = music * 0.65f;

            if (musicSource != null && !_isDuckingForWaveMusic)
                musicSource.volume = _targetMusicVol;
            if (_waveTransitionSource != null)
                _waveTransitionSource.volume = Mathf.Clamp01(music * 1.1f);
        }

        private void SilenceLegacyDrumSources()
        {
            foreach (var src in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (src == musicSource || src == _waveTransitionSource || src.clip == null) continue;
                string cn = src.clip.name.ToLowerInvariant();
                if (cn.Contains("music") || cn.Contains("drum") || cn.Contains("beat") || cn.Contains("loop"))
                {
                    src.Stop();
                    src.clip = null;
                }
            }
        }

        private void OnState(GameState prev, GameState next)
        {
            SilenceLegacyDrumSources();
            if (!_isDuckingForWaveMusic)
                StartBackgroundMusic();
        }

        private void OnBoss()
        {
            // Subtle accent without interrupting wave transition
        }

        private void OnWaveStarted(int wave)
        {
            // Wave 1 starts with background music; waves 2+ already triggered SIGUIENTE OLEADA on WaveCleared!
            if (wave == 1 && !_isDuckingForWaveMusic)
                StartBackgroundMusic();
        }

        private void OnWaveCleared(int wave)
        {
            // Every time a wave finishes / resets:
            // 1) Fade DOWN background music
            // 2) Play SIGUIENTE OLEADA.mp3 completely
            // 3) Once finished, fade background music right back UP!
            if (_waveDuckCoroutine != null)
                StopCoroutine(_waveDuckCoroutine);
            _waveDuckCoroutine = StartCoroutine(PlayWaveTransitionAndRestoreBgm());
        }

        private IEnumerator PlayWaveTransitionAndRestoreBgm()
        {
            _isDuckingForWaveMusic = true;

            if (_customNextWave == null)
                _customNextWave = Resources.Load<AudioClip>("CustomAudio/next_wave");

            // 1) Smoothly fade DOWN background music
            if (musicSource != null && musicSource.isPlaying)
            {
                float startVol = musicSource.volume;
                float duckVol = _targetMusicVol * 0.06f;
                float t = 0f;
                while (t < 0.65f)
                {
                    t += Time.unscaledDeltaTime;
                    musicSource.volume = Mathf.Lerp(startVol, duckVol, t / 0.65f);
                    yield return null;
                }
                musicSource.volume = duckVol;
            }

            // 2) Play SIGUIENTE OLEADA.mp3 in full
            if (_customNextWave != null && _waveTransitionSource != null)
            {
                _waveTransitionSource.Stop();
                _waveTransitionSource.clip = _customNextWave;
                _waveTransitionSource.Play();

                // Wait until SIGUIENTE OLEADA.mp3 finishes playing completely
                float maxWait = Mathf.Max(1f, _customNextWave.length + 0.35f);
                float elapsed = 0f;
                while (elapsed < maxWait && _waveTransitionSource != null && _waveTransitionSource.isPlaying)
                {
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSecondsRealtime(2.5f);
            }

            // 3) Smoothly bring MUSICA DE FONDO.mp3 back up!
            StartBackgroundMusic();
            if (musicSource != null)
            {
                float fromVol = musicSource.volume;
                float t = 0f;
                while (t < 1.25f)
                {
                    t += Time.unscaledDeltaTime;
                    musicSource.volume = Mathf.Lerp(fromVol, _targetMusicVol, t / 1.25f);
                    yield return null;
                }
                musicSource.volume = _targetMusicVol;
            }

            _isDuckingForWaveMusic = false;
            _waveDuckCoroutine = null;
        }

        private void StartBackgroundMusic()
        {
            if (musicSource == null) return;
            if (_customBgm == null)
                _customBgm = Resources.Load<AudioClip>("CustomAudio/bgm_horror");

            if (_customBgm == null) return;

            if (musicSource.clip == _customBgm && musicSource.isPlaying)
            {
                if (!_isDuckingForWaveMusic)
                    musicSource.volume = _targetMusicVol;
                return;
            }

            musicSource.loop = true;
            musicSource.clip = _customBgm;
            musicSource.volume = _isDuckingForWaveMusic ? _targetMusicVol * 0.06f : _targetMusicVol;
            musicSource.Play();
        }
    }
}
