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
        }

        public Stage[] stages;
        public Renderer water;
        public Button previous, next;
        public Text caption;
        public int Current { get; private set; }

        // A random lobby preference is never sent over the wire. Only the host rolls.
        const int RandomStage = -1;
        int _choice = RandomStage;

        void Awake()
        {
            previous.onClick.AddListener(() => Select(_choice == RandomStage ? stages.Length - 1 : _choice - 1));
            next.onClick.AddListener(() => Select(_choice == stages.Length - 1 ? RandomStage : _choice + 1));
            ShowPreview();
        }

        public void Select(int index)
        {
            if (index < RandomStage || index >= stages.Length) return;
            _choice = index;
            ShowPreview();
        }

        public void ShowPreview()
        {
            Apply(_choice == RandomStage ? Current : _choice);
            caption.text = _choice == RandomStage ? "RANDOM" : stages[_choice].title;
        }

        public int BeginMatch()
        {
            Apply(_choice == RandomStage ? Random.Range(0, stages.Length) : _choice);
            return Current;
        }

        public void Apply(int index)
        {
            if (index < 0 || index >= stages.Length) return;
            Current = index;
            for (int i = 0; i < stages.Length; i++)
                foreach (var part in stages[i].scenery) part.SetActive(i == index);

            var stage = stages[index];
            GetComponent<Arena>().Shape = stage.shape;
            water.sharedMaterial = stage.surface;

        }
    }
}
