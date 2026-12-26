using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The first time something is drawn, a phone prepares its material and the picture stands still for a moment: at the first throw,
    /// the first hit, the first trap. So all of that is drawn once behind the opening screen (OpeningScreen), where nobody sees it.
    /// Only the looks are there: no script of these copies runs, nothing hits or counts.
    /// </summary>
    public static class WarmUp
    {
        const int AtOnce = 4, Frames = 2;

        /// <summary>'progress' hears how far it is, 0 to 1. 'canvas' = where the glowing button materials are drawn, behind everything else.</summary>
        public static IEnumerator Run(MatchManager match, Transform canvas, Action<float> progress)
        {
            var cam = Camera.main;
            if (cam == null || match == null) yield break;
            var things = Things(match);
            var plates = Plates(canvas);
            for (int i = 0; i < things.Count;)
            {
                // copies are made in the dark: nothing in them wakes up before its scripts are off
                var stand = new GameObject("Warm up");
                stand.SetActive(false);
                for (int k = 0; k < AtOnce && i < things.Count; k++, i++)
                {
                    var copy = Object.Instantiate(things[i], stand.transform);
                    copy.transform.SetLocalPositionAndRotation(new Vector3((k - (AtOnce - 1) * 0.5f) * 1.1f, 0f, 0f), Quaternion.identity);
                    copy.SetActive(true);
                    foreach (var script in copy.GetComponentsInChildren<MonoBehaviour>(true)) script.enabled = false;
                    foreach (var sound in copy.GetComponentsInChildren<AudioSource>(true)) sound.enabled = false;
                }
                stand.transform.position = cam.transform.position + cam.transform.forward * 6f;
                stand.SetActive(true);
                foreach (var dust in stand.GetComponentsInChildren<ParticleSystem>()) dust.Emit(1);
                foreach (var trail in stand.GetComponentsInChildren<TrailRenderer>())
                    for (int p = 0; p < 4; p++) trail.AddPosition(trail.transform.position + new Vector3(0.2f * p, 0.05f * p, 0f));
                progress?.Invoke(i / (float)things.Count);
                for (int f = 0; f < Frames; f++) yield return null;
                Object.Destroy(stand);
            }
            foreach (var plate in plates) Object.Destroy(plate);
            if (GameFeel.Instance != null) GameFeel.Instance.Prepare(6);
        }

        /// <summary>Everything that can appear during a fight, each once.</summary>
        static List<GameObject> Things(MatchManager match)
        {
            var list = new List<GameObject>();
            var known = new HashSet<GameObject>();
            void Add(GameObject thing) { if (thing != null && known.Add(thing)) list.Add(thing); }
            void Shot(Projectile p)
            {
                if (p == null || known.Contains(p.gameObject)) return;
                Add(p.gameObject);
                Add(p.impactVfx);
                Add(p.landVfx);
                Add(p.blastVfx);
                if (p.freezeTime > 0f && IceBlock.Prefab != null) { Add(IceBlock.Prefab.gameObject); Add(IceBlock.Prefab.breakVfx); Add(IceBlock.Prefab.meltVfx); }
                Add(p.guardGoneVfx);
                if (p.firePatchPrefab != null) Add(p.firePatchPrefab.gameObject);
                if (p.holePrefab != null) { Add(p.holePrefab.gameObject); Add(p.holePrefab.closeVfx); }
                if (p.leavesTrap != null) Add(p.leavesTrap.gameObject);
            }

            for (int i = 0; i < Champions.Count; i++)
            {
                if (!Champions.Visible(i)) continue;
                var def = Champions.Get(i);
                Shot(def.projectile);
                Shot(def.projectileEnemy);
                Shot(def.childProjectile);
                Shot(def.ultiProjectile);
                Shot(def.ultiSecond);
            }
            var feel = GameFeel.Instance;
            if (feel != null)
            {
                foreach (var fx in new[] { feel.throwVfx, feel.hitVfx, feel.koVfx, feel.missVfx, feel.splashVfx, feel.burstVfx, feel.explosionVfx, feel.hopVfx, feel.healVfx, feel.blockerLandVfx, feel.blockerBreakVfx, feel.boxBreakVfx }) Add(fx);
                foreach (var fx in feel.hazardVfx) Add(fx);
                if (feel.gasClouds != null) Add(feel.gasClouds.gameObject);
                if (feel.stormClouds != null) Add(feel.stormClouds.gameObject);
            }
            var director = match.director;
            if (director != null)
            {
                if (director.trapPrefab != null) Add(director.trapPrefab.gameObject);
                foreach (var hazard in director.hazards) if (hazard.prefab != null) Add(hazard.prefab.gameObject);
                if (director.boxPrefab != null) Add(director.boxPrefab.gameObject);
                if (director.blockerPrefab != null) Add(director.blockerPrefab.gameObject);
            }
            return list;
        }

        /// <summary>The materials of the match's own buttons and frames (the ulti's glow, the fire of a streak ...), as small squares behind the opening picture.</summary>
        static List<GameObject> Plates(Transform canvas)
        {
            var list = new List<GameObject>();
            if (canvas == null) return list;
            var known = new HashSet<Material>();
            foreach (var graphic in Object.FindObjectsByType<Graphic>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!(graphic is Image || graphic is RawImage) || graphic.transform.IsChildOf(canvas)) continue;
                var material = graphic.material;
                if (material == null || material == graphic.defaultMaterial || !known.Add(material)) continue;
                var go = new GameObject("Warm up", typeof(RectTransform));
                go.transform.SetParent(canvas, false);
                go.transform.SetAsFirstSibling();
                ((RectTransform)go.transform).sizeDelta = new Vector2(16f, 16f);
                var plate = go.AddComponent<RawImage>();
                plate.material = material;
                plate.texture = graphic.mainTexture;
                plate.raycastTarget = false;
                list.Add(go);
            }
            return list;
        }
    }
}
