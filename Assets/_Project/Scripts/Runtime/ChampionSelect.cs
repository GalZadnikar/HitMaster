using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Champion selection screen in the menu. Shows the player's own fighter up close (a second camera) wearing
    /// the chosen champion, with its name, what its shot does and its numbers.
    /// </summary>
    public class ChampionSelect : MonoBehaviour
    {
        [Tooltip("The player's fighter in the scene: used as the live preview.")]
        public Fighter preview;
        [Tooltip("Close-up camera, switched on while this screen is open.")]
        public GameObject previewCamera;
        [Tooltip("One per champion, in roster order.")]
        public Button[] cards = new Button[0];
        [Tooltip("Highlight shown on the chosen card, one per card.")]
        public GameObject[] selections = new GameObject[0];
        public Text nameText;
        public Text taglineText;
        public Text descriptionText;
        public Text statsText;
        public Text ammoValue, damageValue, reloadValue;
        public Image specialIcon;
        public Text specialName;
        public Text comparison;
        public Text[] differences;
        public GameObject opponentVisual;

        bool _opponentWasVisible;
        public Button confirm;

        public int Current { get; private set; }

        Coroutine _pose;

        void Awake()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                HeroBackdrop.Style(cards[i], i);
                if (cards[i] != null) cards[i].onClick.AddListener(() => Select(index));
            }
        }

        void OnEnable()
        {
            if (opponentVisual != null)
            {
                _opponentWasVisible = opponentVisual.activeSelf;
                opponentVisual.SetActive(false);
            }
            if (previewCamera != null) previewCamera.SetActive(true);
            Select(Champions.Selected);
        }

        void OnDisable()
        {
            if (previewCamera != null) previewCamera.SetActive(false);
            if (opponentVisual != null) opponentVisual.SetActive(_opponentWasVisible);
            if (preview != null)
            {
                preview.AimOverride = null;
                if (Current != Champions.Selected) preview.SetChampion(Champions.Selected);
                if (preview.animator != null && preview.IsAlive) preview.animator.CrossFadeInFixedTime("Locomotion", 0.15f, 0);
            }
            _pose = null;
        }

        void Update()
        {
            // turn the fighter round so the camera sees its face
            if (preview != null) preview.AimOverride = Arena.Forward(preview.team) * -1f;
        }

        public void Select(int index)
        {
            if (Champions.Count == 0) return;
            index = Mathf.Clamp(index, 0, Champions.Count - 1);
            Current = index;

            var def = Champions.Get(index);

            for (int i = 0; i < selections.Length; i++)
                if (selections[i] != null) selections[i].SetActive(i == index);
            if (nameText != null) { nameText.text = def.displayName.ToUpperInvariant(); nameText.color = def.color; }
            bool compact = comparison != null;
            if (taglineText != null) taglineText.text = compact ? def.shotHint : def.tagline;
            if (descriptionText != null) descriptionText.text = compact ? $"<color=#FFCF33>POWER-UP  ·  {def.specialLabel}</color>   {def.specialHint}" : def.description;
            if (compact)
            {
                // Keep the move glyph beside the title even for short names.
                float halfWidth = nameText.preferredWidth * .5f;
                specialIcon.rectTransform.anchoredPosition = new Vector2(-halfWidth - 14, 819);
                var current = Champions.Get(Champions.Selected);
                bool same = current == def;
                comparison.text = same ? "EQUIPPED" : "VS " + current.displayName.ToUpperInvariant();
                Difference(0, def.maxAmmo - current.maxAmmo, same, false);
                Difference(1, def.damage - current.damage, same, false);
                Difference(2, def.reloadTime - current.reloadTime, same, true);
            }
            if (ammoValue != null) ammoValue.text = def.maxAmmo.ToString();
            if (damageValue != null) damageValue.text = Mathf.RoundToInt(def.damage).ToString();
            if (reloadValue != null) reloadValue.text = def.reloadTime.ToString("0.0") + "s";
            if (specialIcon != null) specialIcon.sprite = def.specialIcon;
            if (specialName != null) specialName.text = def.specialLabel;
            if (statsText != null)
                statsText.text = "AMMO <b>" + def.maxAmmo + "</b>     DAMAGE <b>" + Mathf.RoundToInt(def.damage) + "</b>     RELOAD <b>" + def.reloadTime.ToString("0.0") + "s</b>";

            if (preview != null)
            {
                preview.SetChampion(index);
                preview.Punch(0.22f, 0.4f);
                if (isActiveAndEnabled)
                {
                    if (_pose != null) StopCoroutine(_pose);
                    _pose = StartCoroutine(Pose());
                }
            }
        }

        void Difference(int slot, float delta, bool same, bool seconds)
        {
            var label = differences[slot];
            bool equal = same || Mathf.Abs(delta) < .01f;
            var value = slot == 0 ? ammoValue : slot == 1 ? damageValue : reloadValue;
            value.rectTransform.anchoredPosition = new Vector2(equal ? 0 : -55, -15);
            if (equal)
            {
                label.text = "";
                return;
            }
            bool better = seconds ? delta < 0 : delta > 0;
            label.color = better ? new Color(.43f, 1f, .65f) : new Color(1f, .59f, .49f);
            label.text = (delta > 0 ? "+" : "") + delta.ToString(seconds ? "0.0" : "0") + (seconds ? "s" : "");
        }

        IEnumerator Pose()
        {
            var animator = preview.animator;
            if (animator != null) animator.CrossFadeInFixedTime("Victory", 0.1f, 0, 0f);
            yield return new WaitForSecondsRealtime(1.5f);
            if (animator != null && preview.IsAlive) animator.CrossFadeInFixedTime("Locomotion", 0.2f, 0);
            _pose = null;
        }
    }
}
