using UnityEngine;

namespace Apocalypse.Audio
{
    /// <summary>
    /// Manages 3D single-source distributed playback of CustomAudio/zombie_sound (ZOMBIES SONIDO.mp3):
    /// - ONLY ONE zombie emits ZOMBIES SONIDO.mp3 at a time so the sound comes cleanly from ONE 3D location!
    /// - Distributes different time slices & subtle pitch variations across different zombies
    ///   so NO two zombies sound identical.
    /// - True 3D spatialization (spatialBlend = 1.0, logarithmic distance rolloff) for VR & headphones!
    /// </summary>
    public static class ZombieSpatialAudioDirector
    {
        private static AudioClip _zombieMasterClip;
        private static bool _loaded;

        private static AudioSource _activeSource;
        private static Component _activeOwner;
        private static float _stopAtTime;
        private static float _nextAllowedStartTime;
        private static int _sliceIndex;

        public static AudioClip GetZombieMasterClip()
        {
            if (!_loaded)
            {
                _loaded = true;
                _zombieMasterClip = Resources.Load<AudioClip>("CustomAudio/zombie_sound");
            }
            return _zombieMasterClip;
        }

        /// <summary>
        /// Attempts to play a unique 3D segment of ZOMBIES SONIDO.mp3 from THIS zombie's exact 3D position.
        /// Succeeds ONLY if no other zombie is currently playing it (single 3D source rule!).
        /// </summary>
        public static bool TryPlayUnique3DSegment(Component owner, AudioSource src, float volume = 0.85f)
        {
            if (owner == null || src == null) return false;

            // Stop expired active segment if finished
            if (_activeSource != null && (Time.time >= _stopAtTime || !_activeSource.isPlaying || _activeOwner == null))
            {
                StopCurrent();
            }

            // Enforce single 3D location at a time + brief eerie breathing gap between speakers
            if (_activeSource != null || Time.time < _nextAllowedStartTime)
                return false;

            var clip = GetZombieMasterClip();
            if (clip == null || clip.length < 0.5f)
                return false;

            // Configure strict 3D point-source spatialization on this zombie's AudioSource
            src.spatialBlend = 1.0f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 2.5f;
            src.maxDistance = 32f;
            src.spread = 15f;
            src.dopplerLevel = 0.35f;
            src.loop = false;

            // Distribute distinct slices across the full ZOMBIES SONIDO.mp3 track so zombies sound varied!
            float segmentLen = Mathf.Clamp(Random.Range(3.2f, 5.4f), 1.5f, clip.length * 0.9f);
            int numSlices = Mathf.Max(1, Mathf.FloorToInt(clip.length / 4.5f));
            _sliceIndex = (_sliceIndex + Random.Range(1, Mathf.Max(2, numSlices / 3))) % numSlices;
            float maxStart = Mathf.Max(0f, clip.length - segmentLen - 0.1f);
            float startSec = Mathf.Clamp(_sliceIndex * 4.5f + Random.Range(0f, 1.2f), 0f, maxStart);

            src.clip = clip;
            src.time = startSec;
            src.pitch = Random.Range(0.84f, 1.15f);
            src.volume = volume;
            src.Play();

            _activeSource = src;
            _activeOwner = owner;
            _stopAtTime = Time.time + segmentLen;
            _nextAllowedStartTime = _stopAtTime + Random.Range(0.8f, 2.0f);
            return true;
        }

        public static void TickOwner(Component owner)
        {
            if (_activeOwner != owner) return;
            if (_activeSource == null || Time.time >= _stopAtTime || !_activeSource.isPlaying)
                StopCurrent();
        }

        public static void ReleaseOwner(Component owner)
        {
            if (_activeOwner == owner)
                StopCurrent();
        }

        private static void StopCurrent()
        {
            if (_activeSource != null)
                _activeSource.Stop();
            _activeSource = null;
            _activeOwner = null;
            _stopAtTime = 0f;
        }
    }
}
