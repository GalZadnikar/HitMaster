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
        }

        public Stage[] stages;
        public Renderer water;
        public Button previous, next;
        public Text caption;
        public int Current { get; private set; }

        void Awake()
        {
            previous.onClick.AddListener(() => Select((Current + stages.Length - 1) % stages.Length));
            next.onClick.AddListener(() => Select((Current + 1) % stages.Length));
            Select(0);
        }

        public void Select(int index)
        {
            if (index < 0 || index >= stages.Length) return;
            Current = index;
            for (int i = 0; i < stages.Length; i++)
                foreach (var part in stages[i].scenery) part.SetActive(i == index);

            var stage = stages[index];
            GetComponent<Arena>().Shape = stage.shape;
            water.sharedMaterial = stage.surface;
            caption.text = stage.title;
        }
    }
}
