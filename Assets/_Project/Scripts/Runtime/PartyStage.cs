using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Puts the player's hero and the heroes of friends in the party on the menu stage, one to four of them.
    /// The player's hero is the real fighter; friends are copies of it without controls, made when needed and
    /// switched off outside the menu. MetaMenu moves the camera back to fit them.
    /// </summary>
    public class PartyStage : MonoBehaviour
    {
        /// <summary>Where the heroes stand (x sideways, y towards the back), yours first.</summary>
        static readonly Vector2[][] Spots =
        {
            new[] { Vector2.zero },
            new[] { new Vector2(-1.02f, 0f), new Vector2(1.02f, 0f) },
            new[] { new Vector2(0f, -0.55f), new Vector2(-1.75f, 0.75f), new Vector2(1.75f, 0.75f) },
            new[] { new Vector2(-0.95f, -0.45f), new Vector2(0.95f, -0.45f), new Vector2(-2.25f, 1.15f), new Vector2(2.25f, 1.15f) },
        };
        /// <summary>Camera distance for one to four heroes.</summary>
        static readonly float[] Distances = { 6.25f, 9.6f, 11.6f, 13.6f };

        public int Count { get; private set; } = 1;
        public float Distance => Distances[Count - 1];

        readonly List<Fighter> _friends = new List<Fighter>();
        Fighter _hero;
        Vector3 _home;

        /// <summary>Everyone on the stage, the player first. Friends' heroes follow in the order of the party.</summary>
        public Fighter At(int index) => index == 0 ? _hero : index - 1 < _friends.Count ? _friends[index - 1] : null;

        public bool InFront(int index) => Spots[Count - 1][Mathf.Min(index, Count - 1)].y <= 0f;

        public void Open(Fighter hero, Vector3 home)
        {
            _hero = hero;
            _home = home;
            Show(new int[0]);
            Place(true);
        }

        public void Close()
        {
            foreach (var f in _friends) if (f != null) f.gameObject.SetActive(false);
            if (_hero != null) _hero.transform.position = _home;
            Count = 1;
        }

        /// <summary>Heroes of the friends to show (with their skins, see Skins), in party order.</summary>
        public void Show(IList<int> friends)
        {
            int n = Mathf.Min(friends.Count, Spots.Length - 1);
            Count = n + 1;
            for (int i = 0; i < Mathf.Max(n, _friends.Count); i++)
            {
                if (i >= _friends.Count) _friends.Add(Copy(_hero, transform, "Party hero " + (_friends.Count + 1)));
                var f = _friends[i];
                if (f == null) continue;
                bool on = i < n;
                bool arrives = on && !f.gameObject.activeSelf;
                if (f.gameObject.activeSelf != on) f.gameObject.SetActive(on);
                if (!on) continue;
                if (arrives || f.Look != friends[i] || f.Champion == null)
                {
                    f.SetChampion(friends[i]);
                    f.Punch(0.3f, 0.45f);
                }
                if (!arrives) continue;
                f.transform.position = Spot(i + 1);
                if (GameFeel.Instance != null) GameFeel.Instance.PlayRespawn(f);
            }
        }

        /// <summary>A hero without controls, made from the player's fighter. It is switched off until somebody needs it.</summary>
        public static Fighter Copy(Fighter original, Transform parent, string name)
        {
            // made under an inactive parent, so nothing on it runs before the player's controls are gone
            var shelf = new GameObject("shelf");
            shelf.SetActive(false);
            var copy = Instantiate(original.gameObject, shelf.transform);
            copy.name = name;
            foreach (var part in copy.GetComponents<MonoBehaviour>())
                if (!(part is Fighter)) DestroyImmediate(part);
            for (int i = copy.transform.childCount - 1; i >= 0; i--)
                if (copy.transform.GetChild(i).name == "HeldWeapon") DestroyImmediate(copy.transform.GetChild(i).gameObject);
            var f = copy.GetComponent<Fighter>();
            f.KnowModelFrom(original);
            f.opponent = null;
            f.controlLocked = true;
            copy.SetActive(false);
            copy.transform.SetParent(parent, false);
            Destroy(shelf);
            return f;
        }

        Vector3 Spot(int index)
        {
            var spot = Spots[Count - 1][Mathf.Min(index, Count - 1)];
            return _home + new Vector3(spot.x, 0f, spot.y);
        }

        void LateUpdate() => Place(false);

        void Place(bool now)
        {
            if (_hero == null) return;
            float blend = now ? 1f : 1f - Mathf.Exp(-9f * Time.unscaledDeltaTime);
            for (int i = 0; i < Count; i++)
            {
                var f = At(i);
                if (f == null) continue;
                f.controlLocked = true;
                f.transform.position = Vector3.Lerp(f.transform.position, Spot(i), blend);
                if (i > 0) f.AimOverride = Vector3.back;
            }
        }
    }
}
