using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Shown while the player is down: a countdown and the roster, so they can come back as another champion.
    /// Sits on an always-active object; 'root' is the panel that is shown and hidden.
    /// </summary>
    public class RespawnPicker : MonoBehaviour
    {
        public GameObject root;
        [Tooltip("The picker in the menu's style (HitMaster > Build Match Screens). The fields below are the old one's.")]
        public KnockoutView view;
        public Text countdown;
        public Text description;
        [Tooltip("One per champion, in roster order.")]
        public Button[] cards = new Button[0];
        [Tooltip("Highlight shown on the chosen card, one per card.")]
        public GameObject[] selections = new GameObject[0];

        /// <summary>The champion the player will come back as.</summary>
        public int Choice { get; private set; }
        /// <summary>The player pressed READY: no need to wait for the clock.</summary>
        public bool Decided => _decidedAt > 0f && Time.unscaledTime >= _decidedAt;
        float _decidedAt;

        public Image progress;
        float _until, _duration;

        void Awake()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                HeroBackdrop.Style(cards[i], i);
                if (cards[i] != null) cards[i].onClick.AddListener(() => Pick(index));
            }
            if (root != null) root.SetActive(false);
        }

        public void Show(float seconds, int current)
        {
            Choice = current;
            _decidedAt = 0f;
            _duration = Mathf.Max(.01f, seconds);
            _until = Time.unscaledTime + seconds;
            if (root != null) root.SetActive(true);
            if (view != null) view.Show(seconds, current, Pick, Ready);
            Refresh();
        }

        public void Hide()
        {
            if (root != null) root.SetActive(false);
        }

        public void Pick(int index)
        {
            if (index < 0 || index >= Champions.Count || _decidedAt > 0f) return;
            Choice = index;
            if (view == null) Ready(); // the old picker has no READY: there a tap is all
            Refresh();
        }

        /// <summary>Back into the fight as the hero that is picked now.</summary>
        public void Ready()
        {
            if (_decidedAt <= 0f) _decidedAt = Time.unscaledTime + 0.12f; // long enough to see the key give way
        }

        void Update()
        {
            if (root == null || !root.activeSelf || countdown == null) return;
            int left = Mathf.Max(0, Mathf.CeilToInt(_until - Time.unscaledTime));
            countdown.text = "BACK IN " + left;
            if (progress != null) progress.fillAmount = Mathf.Clamp01((_until - Time.unscaledTime) / _duration);
        }

        void Refresh()
        {
            for (int i = 0; i < selections.Length; i++)
                if (selections[i] != null) selections[i].SetActive(i == Choice);
            var def = Champions.Get(Choice);
            if (description != null && def != null) description.text = "<b>" + def.displayName.ToUpperInvariant() + "</b>  " + def.tagline;
        }
    }
}
