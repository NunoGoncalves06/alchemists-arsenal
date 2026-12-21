using UnityEngine;
using UnityEngine.UI;
using TMPro;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Combat;
using AlchemistsArsenal.Data;

namespace AlchemistsArsenal.UI
{
    /// <summary>
    /// The guardian's board at the foot of a boss fight: its face in a brass ring, its life, the blow
    /// it is winding up (named, with a bar that is full when it lands), and on a slip above, the state
    /// it is in, with that state's emblem. Everything that moves here is read off the fight itself, and
    /// what has to be read (the name of a blow, the life just lost) holds in real time, so the board
    /// says the same thing at any fight speed.
    /// </summary>
    internal sealed class GuardianPlaque : MonoBehaviour
    {
        private const float NameHold = 0.7f;    // real seconds a blow's name stays after it is thrown
        private const float LostHold = 0.45f;   // real seconds lost life stays lit before it drains

        private static readonly string[] Emblems = { "st_calm", "st_rage", "st_shield", "st_rest" };

        private BossPhaseManager _boss;
        private CombatantBody _body;
        private Image _life, _lost, _blow, _emblem, _element;
        private RectTransform _face;
        private TextMeshProUGUI _hp, _blowName, _state;
        private int _phase = -1, _shownHp = -1;
        private float _lostWait, _nameUntil, _pulse;

        public static GuardianPlaque Create(Transform parent)
        {
            var root = UIFactory.Root(parent, "GuardianPlaque");
            UIFactory.Place(root, 0.22f, 0.012f, 0.78f, 0.205f);
            var p = root.gameObject.AddComponent<GuardianPlaque>();

            // Boxes below are in parts of the board's picture (1088 x 152).
            RectTransform board = LookParts.Picture(root, "hud_boss", 0f, 0f, 1f, 0.72f).rectTransform;
            p._lost = Tube(board, 0.449f, 0.803f, 0.1565f, new Color(0.62f, 0.37f, 0.11f));   // dark enough for the number over it
            p._life = Tube(board, 0.449f, 0.803f, 0.1565f, new Color(0.80f, 0.17f, 0.13f));
            p._hp = LookParts.Text(board, "", UITheme.SizeSmall, UITheme.TextHi, TextAlignmentOptions.Right, 0.7f, 0.449f, 0.945f, 0.803f);
            p._blowName = LookParts.Text(board, "", UITheme.SizeSmall, UITheme.TextLow, TextAlignmentOptions.Left, 0.168f, 0.14f, 0.43f, 0.35f);
            p._blow = Tube(board, 0.163f, 0.332f, 0.44f, UITheme.Candle);
            p._face = UIFactory.Root(board, "Face");
            UIFactory.Place(p._face, 0.046f, 0.2f, 0.121f, 0.82f);

            Image slip = UIFactory.Panel(root, UITheme.Parchment, "State");
            UIFactory.Place(slip.rectTransform, 0.135f, 0.74f, 0.965f, 1f);
            p._state = UIFactory.Label(slip.transform, "", UITheme.SizeSmall, UITheme.TextMid, TextAlignmentOptions.Left);
            UIFactory.Place(p._state.rectTransform, 0.075f, 0f, 0.99f, 1f);
            p._emblem = LookParts.Icon(root, null, 0.095f, 0.68f, 0.175f, 1.06f);
            p._element = LookParts.Icon(p._emblem.transform, null, 0.28f, 0.28f, 0.72f, 0.72f);
            root.gameObject.SetActive(false);
            return p;
        }

        private static Image Tube(Transform board, float y0, float y1, float x0, Color color)
        {
            Image fill = LookParts.Picture(board, "hp_fill", x0, y0, 0.9565f, y1);
            fill.color = color;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            return fill;
        }

        /// <summary>Shows <paramref name="boss"/>, or puts the board away when there is none.</summary>
        public void Show(GameObject boss)
        {
            if (gameObject.activeSelf != (boss != null)) gameObject.SetActive(boss != null);
            if (boss == null) { _boss = null; _body = null; return; }
            if (_body == null || _body.gameObject != boss) Meet(boss);
            if (_boss == null || _body == null) return;

            float life = _body.MaxHP > 0 ? Mathf.Clamp01((float)_body.CurrentHP / _body.MaxHP) : 0f;
            if (_body.CurrentHP != _shownHp)
            {
                _shownHp = _body.CurrentHP;
                _life.fillAmount = life;
                _hp.text = $"{Mathf.Max(0, _shownHp)} / {_body.MaxHP}";
                _lostWait = LostHold;
            }
            else if ((_lostWait -= Time.unscaledDeltaTime) <= 0f)
                _lost.fillAmount = Mathf.MoveTowards(_lost.fillAmount, life, Time.unscaledDeltaTime * 0.6f);

            ShowBlow();

            int phase = (int)_boss.CurrentPhase;
            if (phase != _phase)
            {
                _phase = phase;
                _emblem.sprite = Look.Sprite(Emblems[Mathf.Clamp(phase, 0, Emblems.Length - 1)]);
                _emblem.enabled = _emblem.sprite != null;
                _element.enabled = _boss.CurrentPhase == BossPhase.ElementalWard;
                if (_element.enabled) _element.sprite = PixelSprites.ElementIcon(_boss.WardElement);
                _state.text = Describe(_boss);
                _pulse = 1f;
            }
            _pulse = Mathf.MoveTowards(_pulse, 0f, Time.unscaledDeltaTime * 3f);
            _emblem.rectTransform.localScale = Vector3.one * (1f + 0.45f * _pulse * _pulse);
        }

        private void ShowBlow()
        {
            bool winding = _boss.ActionState == BossBehaviourRunner.State.Telegraph && _boss.PendingAttack != null;
            if (winding)
            {
                _blowName.text = _boss.PendingAttack.DisplayName;
                _blowName.color = UITheme.CandleHot;
                _nameUntil = Time.unscaledTime + NameHold;
                _blow.fillAmount = _boss.Windup01;
                _blow.color = Color.Lerp(UITheme.Candle, Vfx.TelegraphDecal.Danger, _boss.Windup01);
                return;
            }
            _blow.fillAmount = Mathf.MoveTowards(_blow.fillAmount, 0f, Time.unscaledDeltaTime * 4f);
            if (Time.unscaledTime < _nameUntil) return;
            _blowName.text = "Watching";
            _blowName.color = UITheme.TextLow;
        }

        private void Meet(GameObject boss)
        {
            _body = boss.GetComponent<CombatantBody>();
            _boss = boss.GetComponent<BossPhaseManager>();
            _phase = _shownHp = -1;
            _lost.fillAmount = 1f;
            _blow.fillAmount = 0f;
            _nameUntil = 0f;
            foreach (Transform c in _face) Destroy(c.gameObject);
            bool woodwose = _boss != null && _boss.Definition != null && _boss.Definition.VisualId == Vfx.BossVisual.Woodwose;
            LookParts.Icon(_face, woodwose ? BossArt.WoodwoseHead() : BossArt.MatriarchHead(), 0f, 0f, 1f, 1f);
        }

        /// <summary>What the guardian's state actually does to you, in one line.</summary>
        private static string Describe(BossPhaseManager boss) => boss.CurrentPhase switch
        {
            BossPhase.Enraged => "<b>Enraged.</b> Hurt, and hitting faster for it. Keep your distance.",
            BossPhase.ElementalWard => $"<b>Warded.</b> Shrugs off {boss.WardElement} (x{boss.WardMultiplier:0.00} damage). Throw something else.",
            BossPhase.Recovering => "<b>Recovering.</b> The ward just dropped. This is the window.",
            _ => "<b>Calm.</b> Measured blows, nothing resisted.",
        };
    }
}
