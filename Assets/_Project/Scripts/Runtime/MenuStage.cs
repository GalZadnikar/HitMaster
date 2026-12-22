using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The clean stage behind the hero in the main menu (it covers the arena while the menu is open).
    /// Its spot light takes the colour of the selected hero. Made by HitMaster > Build Main Menu.
    /// </summary>
    public class MenuStage : MonoBehaviour
    {
        public Renderer wall, floor;
        [Tooltip("Seconds the spot light takes to change colour.")]
        public float fade = 0.25f;
        [Tooltip("Hero page: this much more light on the hero than in a match, because the page around him is bright.")]
        [Range(0f, 0.6f)] public float heroLight = 0.42f;
        [Tooltip("The same on the home screen.")]
        [Range(0f, 0.6f)] public float homeLight = 0.36f;
        [Tooltip("A lamp from the camera's side, only in the menu: lifts the shade and puts a bright light on face and chest. 0 = the light of a match.")]
        [Range(0f, 1f)] public float lamp = 1f;

        static readonly int TintId = Shader.PropertyToID("_Tint"), HallId = Shader.PropertyToID("_Hall"), HeroLightId = Shader.PropertyToID("_HeroLight"), LampId = Shader.PropertyToID("_HeroLamp"), CosmicId = Shader.PropertyToID("_Cosmic");
        /// <summary>The hero page has its own look: a sunburst in the hero's colour instead of the blue home stage.</summary>
        public bool HeroPage { get; set; }
        float _hall, _cosmic, _wanted;
        MaterialPropertyBlock _block;
        Color _now, _target;

        void OnEnable()
        {
            _now = _target;
            _hall = HeroPage ? 1f : 0f;
            _cosmic = _wanted;
            Apply();
        }

        static StageSelector Arenas => Arena.Instance != null && Arena.Instance.TryGetComponent<StageSelector>(out var s) ? s : null;

        // the arena's palms and rocks would stick out in front of the wall
        void LateUpdate()
        {
            var arenas = Arenas;
            if (arenas == null || arenas.stages == null || arenas.stages.Length == 0) return;
            foreach (var part in arenas.stages[arenas.Current].scenery)
                if (part != null && part.activeSelf) part.SetActive(false);
        }

        void OnDisable()
        {
            Shader.SetGlobalFloat(HeroLightId, 0f);     // matches keep their own light
            Shader.SetGlobalFloat(LampId, 0f);
            var arenas = Arenas;
            if (arenas == null || arenas.stages == null || arenas.stages.Length == 0) return;
            foreach (var part in arenas.stages[arenas.Current].scenery)
                if (part != null) part.SetActive(true);
        }

        /// <summary>A hero, or a hero in a skin (see Skins): the light takes its colour.</summary>
        public void SetHero(int hero)
        {
            _target = HeroBackdrop.ColorOf(hero);
            _wanted = Champions.Get(hero) != null && Champions.Get(hero).rarity == Rarity.Legendary ? 1f : 0f;
            if (_now.a <= 0f) { _now = _target; _cosmic = _wanted; Apply(); }
        }

        void Update()
        {
            float hall = HeroPage ? 1f : 0f;
            if (_now == _target && _hall == hall && _cosmic == _wanted) return;
            _cosmic = Mathf.MoveTowards(_cosmic, _wanted, Time.unscaledDeltaTime / 0.3f);
            _hall = Mathf.MoveTowards(_hall, hall, Time.unscaledDeltaTime / 0.16f);
            _now = Vector4.MoveTowards(_now, _target, Time.unscaledDeltaTime / Mathf.Max(0.01f, fade));
            Apply();
        }

        void Apply()
        {
            if (_block == null) _block = new MaterialPropertyBlock();
            _block.SetColor(TintId, _now);
            _block.SetFloat(HallId, _hall);
            _block.SetFloat(CosmicId, _cosmic);
            Shader.SetGlobalFloat(HeroLightId, Mathf.Lerp(homeLight, heroLight, _hall));
            Shader.SetGlobalFloat(LampId, lamp);
            if (wall != null) wall.SetPropertyBlock(_block);
            if (floor != null) floor.SetPropertyBlock(_block);
        }
    }
}
