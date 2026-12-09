using UnityEngine;

namespace Apocalypse.Monsters
{
    /// <summary>
    /// Stores imported glTFast AnimationClips and scale/offset metadata directly on each zombie prefab
    /// so WebGL builds include all animations cleanly and EnemyAnimDriver can play them via PlayableGraph.
    /// </summary>
    public class ZombieGlbClipSet : MonoBehaviour
    {
        public string variantName;
        public bool isCrawler;
        public bool isStaticMesh;
        public float yOffset;
        public float colliderHeight = 1.8f;
        public float colliderRadius = 0.42f;

        public AnimationClip idleClip;
        public AnimationClip walkClip;
        public AnimationClip runClip;
        public AnimationClip crawlClip;
        public AnimationClip attackClip;
        public AnimationClip biteClip;
        public AnimationClip hitClip;
        public AnimationClip deathClip;
        public AnimationClip screamClip;

        public bool HasAnyClip =>
            idleClip != null || walkClip != null || runClip != null || crawlClip != null || deathClip != null;
    }
}
