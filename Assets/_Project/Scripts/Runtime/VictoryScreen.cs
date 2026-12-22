using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Result screen: who won, the score, and a few numbers from the match counting up side by side.
    /// Sits on an always-active object; 'root' is the panel that is shown and hidden.
    /// </summary>
    public class VictoryScreen : MonoBehaviour
    {
        public GameObject root;
        [Tooltip("The screen in the menu's style (HitMaster > Build Match Screens). Everything below is the old one.")]
        public ResultView view;
        public Text title;
        public Text score;
        public Image playerPortrait, enemyPortrait;
        Image _partner, _rival;
        public Image crest;
        public Sprite winCrest, loseCrest;
        public Text playerName;
        public Text enemyName;
        [Tooltip("Rows in this order: damage, hits, accuracy, boosters, denies, traps hit.")]
        public Text[] playerValues = new Text[0];
        public Text[] enemyValues = new Text[0];
        public Button playAgain;
        public Button menu;
        [Tooltip("Optional: the player's rank, counting from before the match to after it.")]
        public RankBadge rank;
        [Tooltip("Optional: what the match paid out. Hidden for matches that pay nothing.")]
        public GameObject rewards;
        public Text rewardCoins, rewardXp, rewardPack;
        public Color winColor = new Color(1f, 0.85f, 0.2f);
        public Color loseColor = new Color(1f, 0.38f, 0.32f);
        public Color betterColor = new Color(1f, 0.9f, 0.35f);
        public Color normalColor = Color.white;
        public float countTime = 0.9f;

        public bool Visible => root != null && root.activeSelf;

        void Awake()
        {
            if (root != null) root.SetActive(false);
        }

        public void Hide()
        {
            StopAllCoroutines();
            if (root != null) root.SetActive(false);
        }

        public void Show(bool playerWon, int playerScore, int enemyScore, MatchStats stats, ChampionDef playerChampion, ChampionDef enemyChampion, TeamCourt teams = null,
                         bool ranked = false, int rankBefore = 0, int rankDelta = 0, MatchReward reward = default)
        {
            if (root == null) return;
            root.SetActive(true);
            if (view != null)
            {
                view.Show(playerWon, playerScore, enemyScore, stats, playerChampion, enemyChampion, teams, ranked, rankBefore, rankDelta, reward);
                return;
            }
            if (rank != null)
            {
                if (ranked) rank.Animate(rankBefore, rankBefore + rankDelta);
                else rank.ShowFriendly(PlayerRank.Trophies);
            }
            if (rewards != null)
            {
                rewards.SetActive(reward.granted);
                if (rewardCoins != null) rewardCoins.text = "+" + reward.coins;
                if (rewardXp != null) rewardXp.text = "+" + reward.xp + " XP";
                if (rewardPack != null)
                    rewardPack.text = reward.packsEarned > 0 || (reward.goals ?? "").Contains("pack")
                        ? "PACK READY!"
                        : "PACK " + reward.packProgress + " / " + PlayerProfile.PackEvery;
            }
            if (crest != null) crest.sprite = playerWon ? winCrest : loseCrest;
            SetPortrait(playerPortrait, playerChampion);
            SetPortrait(enemyPortrait, enemyChampion);
            if (title != null)
            {
                title.text = playerWon ? "VICTORY!" : "DEFEAT";
                title.color = playerWon ? winColor : loseColor;
            }
            if (score != null) score.text = playerScore + " : " + enemyScore;
            if (playerName != null) playerName.text = "YOU" + (playerChampion != null ? "\n<size=30>" + playerChampion.displayName.ToUpperInvariant() + "</size>" : "");
            if (enemyName != null) enemyName.text = "ENEMY" + (enemyChampion != null ? "\n<size=30>" + enemyChampion.displayName.ToUpperInvariant() + "</size>" : "");

            if (playerPortrait && enemyPortrait)
            {
                TeamPortrait(playerPortrait,ref _partner,teams ? teams.ally.Champion : null,-1);
                TeamPortrait(enemyPortrait,ref _rival,teams ? teams.rival.Champion : null,1);
            }
            if (teams)
            {
                playerName.text = "BLUE TEAM";
                enemyName.text = "RED TEAM";
            }
            var p = stats != null ? stats.player : new MatchStats.Side();
            var e = stats != null ? stats.enemy : new MatchStats.Side();
            float[] pv = { p.damage, p.hits, p.Accuracy, p.boosters, p.denies, p.stuns };
            float[] ev = { e.damage, e.hits, e.Accuracy, e.boosters, e.denies, e.stuns };
            StopAllCoroutines();
            StartCoroutine(CountUp(pv, ev));
        }

        // A second medallion shares the same clipped portrait frame as its lead.
        static void TeamPortrait(Image face,ref Image mate,ChampionDef def,int side)
        {
            if (def == null && !mate) return;
            var frame = (RectTransform)face.transform.parent.parent;
            if (!mate)
            {
                var copy = Instantiate(frame,frame.parent);
                mate = copy.Find("Inset/Face").GetComponent<Image>();
            }
            var other = (RectTransform)mate.transform.parent.parent;
            bool pair = def != null;
            other.gameObject.SetActive(pair);
            frame.localScale = Vector3.one * (pair ? .81f : 1);
            frame.anchoredPosition = new Vector2(side * (pair ? 392 : 326),366);
            if (!pair) return;
            other.localScale = frame.localScale;
            other.anchoredPosition = new Vector2(side * 256,366);
            SetPortrait(mate,def);
        }

        static void SetPortrait(Image image, ChampionDef champion)
        {
            if (image == null) return;
            image.sprite = champion?.portrait;
            image.enabled = image.sprite != null;
        }

        IEnumerator CountUp(float[] pv, float[] ev)
        {
            float t = 0f;
            while (true)
            {
                t += Time.unscaledDeltaTime;
                float n = Mathf.Clamp01(t / Mathf.Max(0.05f, countTime));
                float eased = 1f - (1f - n) * (1f - n);
                for (int i = 0; i < pv.Length; i++)
                {
                    // fewer traps is better; for everything else more is better
                    bool lowerWins = i == 5;
                    bool playerBetter = n >= 1f && pv[i] != ev[i] && (pv[i] > ev[i]) != lowerWins;
                    bool enemyBetter = n >= 1f && pv[i] != ev[i] && (ev[i] > pv[i]) != lowerWins;
                    Set(playerValues, i, pv[i] * eased, i == 2, playerBetter);
                    Set(enemyValues, i, ev[i] * eased, i == 2, enemyBetter);
                }
                if (n >= 1f) yield break;
                yield return null;
            }
        }

        void Set(Text[] texts, int i, float value, bool percent, bool better)
        {
            if (i >= texts.Length || texts[i] == null) return;
            texts[i].text = Mathf.RoundToInt(value) + (percent ? "%" : "");
            texts[i].color = better ? betterColor : normalColor;
        }
    }
}
