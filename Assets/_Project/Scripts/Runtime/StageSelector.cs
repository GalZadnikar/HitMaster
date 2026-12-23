using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>Stages share the same fighter spawns, cameras and match lifecycle.</summary>
    [RequireComponent(typeof(Arena))]
    public class StageSelector : MonoBehaviour
    {
        [System.Serializable]
        public class Stage
        {
            public string title;
            public CourtShape shape;
            public Material surface;
            public GameObject[] scenery;
            [Tooltip("Picture for the loading screen (HitMaster > Art > Photograph stages).")]
            public Sprite preview;
            [Tooltip("Belongs to an event: never picked by RANDOM or the arrows, and duels only (see GameEvent).")]
            public bool eventOnly;
            [Tooltip("Warp gates: how far they are from the middle, and half their width. 0 = none.")]
            public float gate, gateHalf;
            [Tooltip("How far the ground around the islands lies below its usual place.")]
            public float drop;
        }

        public Stage[] stages;
        public Renderer water;
        [Tooltip("The plane under the water; hidden in arenas that float.")]
        public GameObject seabed;
        public Button previous, next;
        public Text caption;
        public int Current { get; private set; }

        // A random lobby preference is never sent over the wire. Only the host rolls.
        const int RandomStage = -1;
        int _choice = RandomStage;
        float _waterHome = float.NaN;

        /// <summary>The event is what will be played next (chosen in the menu).</summary>
        public bool EventOn { get; private set; }
        /// <summary>The arena on the screen belongs to the event.</summary>
        public bool InEvent => Current < stages.Length && stages[Current].eventOnly;
        int EventStage => System.Array.FindIndex(stages, s => s.eventOnly);

        void Awake()
        {
            previous.onClick.AddListener(() => Step(-1));
            next.onClick.AddListener(() => Step(1));
            ShowPreview();
        }

        /// <summary>The arrows: RANDOM and all arenas that are always open, in a circle.</summary>
        void Step(int by)
        {
            if (EventOn) return;
            var open = new System.Collections.Generic.List<int> { RandomStage };
            for (int i = 0; i < stages.Length; i++) if (!stages[i].eventOnly) open.Add(i);
            Select(open[(Mathf.Max(0, open.IndexOf(_choice)) + by + open.Count) % open.Count]);
        }

        /// <summary>The menu: the next match is the event's (or an ordinary one again).</summary>
        public void SetEvent(bool on)
        {
            on &= EventStage >= 0;
            if (EventOn == on) return;
            EventOn = on;
            ShowPreview();
        }

        int AnyOpen()
        {
            int open = 0;
            foreach (var s in stages) if (!s.eventOnly) open++;
            int pick = Random.Range(0, open);
            for (int i = 0; i < stages.Length; i++) if (!stages[i].eventOnly && pick-- == 0) return i;
            return 0;
        }

        public void Select(int index)
        {
            if (index < RandomStage || index >= stages.Length) return;
            _choice = index;
            ShowPreview();
        }

        public void ShowPreview()
        {
            int shown = EventOn ? EventStage : _choice;
            Apply(shown != RandomStage ? shown : InEvent ? 0 : Current);
            caption.text = shown == RandomStage ? "RANDOM" : stages[shown].title;
        }

        /// <summary>'teams' = a 2v2: it never takes place in an event arena.</summary>
        public int BeginMatch(bool teams = false)
        {
            int pick = EventOn ? EventStage : _choice;
            Apply(pick == RandomStage || (teams && stages[pick].eventOnly) ? AnyOpen() : pick);
            return Current;
        }

        public void Apply(int index)
        {
            if (index < 0 || index >= stages.Length) return;
            Current = index;
            for (int i = 0; i < stages.Length; i++)
                foreach (var part in stages[i].scenery) part.SetActive(i == index);

            var stage = stages[index];
            var arena = GetComponent<Arena>();
            arena.Shape = stage.shape;
            arena.Gate = stage.gate;
            arena.GateHalf = stage.gateHalf;
            water.sharedMaterial = stage.surface;
            var sea = water.transform;
            if (float.IsNaN(_waterHome)) _waterHome = sea.localPosition.y;
            sea.localPosition = new Vector3(sea.localPosition.x, _waterHome - stage.drop, sea.localPosition.z);
            if (seabed != null && seabed.activeSelf != (stage.drop <= 0f)) seabed.SetActive(stage.drop <= 0f);
        }
    }
}
