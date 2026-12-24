using System;
using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    // The buttons over a pack or chest opening. The whole screen is one button there (Update looks for the finger by itself), so these are
    // found by hand as well: back and OPEN 1 / OPEN ALL while the packs are closed, SKIP while the cards turn over, DONE / OPEN NEXT at
    // the end. All of it is laid out 1080 wide, like the menu, and in the places the menu has its buttons in.
    public sealed partial class RewardOpening
    {
        sealed class Key
        {
            public RectTransform root;
            public Action tap;
            /// <summary>How far beside it a finger still counts, and how long ago it was pressed.</summary>
            public float around = 14, pressed = 10;
        }
        readonly List<Key> keys = new();
        /// <summary>The upper left corner, the foot of the screen, and its lower right corner.</summary>
        RectTransform corner, buttons, aside;

        void BuildKeys()
        {
            var board = Box(hud, "Keys", 1080, 1920);
            board.localScale = Vector3.one / 1.5f;
            corner = Box(board, "Corner", 1, 1);
            buttons = Box(board, "Buttons", 1, 1);
            aside = Box(board, "Aside", 1, 1);
        }

        Key Press(Transform parent, string label, Sprite sprite, float x, float w, float h, float size, Action tap)
        {
            var b = Art(parent, label, sprite, w, h, x, 0, Color.white);
            if (label.Length > 0) Letters(b.transform, label, size, 0, h * .045f, w - 30, Color.white);
            var key = new Key { root = b.rectTransform, tap = tap };
            keys.Add(key);
            return key;
        }

        /// <summary>The buttons of this moment.</summary>
        void DealKeys()
        {
            foreach (var part in new[] { corner, buttons, aside })
                foreach (Transform child in part) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            keys.Clear();
            if (preview) return;
            if (phase == Phase.Ready && (pack || FixedChest))
            {
                // where the menu has its way back
                var back = Press(corner, "", skin.blue, 0, 120, 112, 0, Leave);
                Art(back.root, "Arrow", skin.back, 56, 52, 0, 5, Color.white);
                back.around = 40;
                if (!pack || packsHere < 2) return;
                Press(buttons, "OPEN 1", skin.blue, -342, 348, 176, 66, () => Open(1));
                Press(buttons, "OPEN ALL  (" + packsHere + ")", skin.yellow, 184, 664, 176, 76, () => Open(packsHere));
            }
            else if (phase == Phase.Reveal && index < drops.Count - 1)
                Press(aside, "SKIP", skin.quiet, 0, 178, 96, 40, () => { if (age > .1f) Summary(); }).around = 24;
            else if (phase == Phase.Summary)
            {
                // in the same places as INVITE and PLAY on the home screen
                if (packsLeft > 0)
                {
                    Press(buttons, "DONE", skin.blue, -342, 348, 176, 66, () => Close(false));
                    Press(buttons, "OPEN NEXT  (" + packsLeft + ")", skin.yellow, 184, 664, 176, 76, () => Close(true));
                }
                else Press(buttons, "CONTINUE", skin.green, 0, 664, 176, 84, () => Close(false));
            }
        }

        void Close(bool again)
        {
            Again = again;
            Tap();
        }

        /// <summary>The button under the finger. 'p' in the 720 canvas.</summary>
        Key KeyAt(Vector2 p)
        {
            p *= 1.5f;
            foreach (var key in keys)
            {
                var off = p - ((RectTransform)key.root.parent).anchoredPosition - key.root.anchoredPosition;
                var half = key.root.sizeDelta / 2 + Vector2.one * key.around;
                if (Mathf.Abs(off.x) < half.x && Mathf.Abs(off.y) < half.y) return key;
            }
            return null;
        }

        void AnimateKeys()
        {
            corner.anchoredPosition = new Vector2(-Half * lens.aspect + 84, TopEdge - 86);
            buttons.anchoredPosition = new Vector2(0, LowEdge + 150);
            aside.anchoredPosition = new Vector2(Mathf.Min(540, Half * lens.aspect) - 113, LowEdge + 114);
            // at the end they wait for the cards
            float show = phase == Phase.Summary ? (age - .1f * summary.Count - .1f) / .3f : phase == Phase.Ready ? age / .35f : 1;
            buttons.localScale = Vector3.one * Mathf.Max(.001f, Bounce(show));
            foreach (var key in keys)
            {
                key.pressed += Time.unscaledDeltaTime;
                key.root.localScale = Vector3.one * (1 - .07f * Mathf.Clamp01(1 - key.pressed / .14f));
            }
        }
    }
}
