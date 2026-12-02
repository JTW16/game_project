using UnityEngine;
using UnityEngine.UI;

namespace ParryRL.Survivor
{
    /// <summary>
    /// 조작법 (2026-12-01 출시 퀄리티 기준: 시작 화면에 조작 설명 문단을 두지 않는다).
    /// 처음 "시작"을 누를 때 한 번 보여 주고(아무 키나 누르면 시작), 그 뒤로는 설정에서 연다.
    /// </summary>
    public partial class SvMenus
    {
        private const string ControlsSeenKey = "sv_controls_seen";
        private RectTransform _controls;
        private System.Action _controlsThen;
        private float _controlsAt;
        private Text _controlsFoot;

        public bool ControlsShown => _controls != null && _controls.gameObject.activeSelf;
        public static bool ControlsSeen => PlayerPrefs.GetInt(ControlsSeenKey, 0) == 1;

        private static readonly (string Key, string Action)[] ControlRows =
        {
            ("← ↑ ↓ →", "이동"),
            ("Space", "경공 · 공중에서 한 번 더"),
            ("Shift", "보법 · 무적 돌진"),
            ("A", "내려찍기 · 공중이면 급강하"),
            ("S", "긴 봉"),
            ("D", "귀문봉인"),
            ("Q", "패링 · 빨간 예고에 맞춰"),
            ("W  E", "조력자 · 산군 · 무녀"),
            ("Esc", "일시 정지"),
        };

        private void BuildControls()
        {
            _controls = Screen("Controls", 0.9f);
            Label(_controls, "조작법", 72, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(800f, 110f), TextAnchor.MiddleCenter, Color.white);
            const float rowH = 62f, top = -250f;
            for (int i = 0; i < ControlRows.Length; i++)
            {
                float y = top - i * rowH;
                var chip = UiKit.Image("Key", _controls, new Color(0.9f, 0.86f, 0.76f, 0.95f));
                // 2026-12-02 코덱스 키 그림: 0 한 칸 · 1 Shift 폭 · 3 Space 폭 (글자는 얹는다), 방향키는 ↑←↓→ 한 벌
                var keySprite = KeyCapFor(ControlRows[i].Key);
                if (keySprite != null)
                {
                    // 칸 크기를 그림 비율에 맞춘다 (preserveAspect로 줄이면 글자가 키 밖으로 밀렸다)
                    chip.sprite = keySprite; chip.type = Image.Type.Simple; chip.color = Color.white;
                }
                UiKit.Place(chip.rectTransform, new Vector2(0.5f, 1f), new Vector2(-150f, y), new Vector2(170f, 46f));
                if (keySprite != null) chip.rectTransform.sizeDelta = new Vector2(52f * keySprite.rect.width / keySprite.rect.height, 52f);
                chip.rectTransform.pivot = new Vector2(1f, 1f);
                chip.rectTransform.anchoredPosition = new Vector2(-100f, y); // 키 + 설명 한 덩어리가 화면 가운데에
                bool arrows = ControlRows[i].Key.Contains("←") && _art != null && SurvivorArt.Ok(_art.keycaps) && _art.keycaps.Length >= 7;
                if (arrows)
                {
                    // 방향키는 글자 대신 화살표 키 그림 넷 (← ↑ ↓ →) — 한 칸에 글자 넷을 넣으면 양끝이 잘렸다 (2026-12-03)
                    chip.color = Color.clear;
                    int[] order = { 4, 2, 5, 6 };
                    for (int a = 0; a < 4; a++)
                    {
                        var key = UiKit.Image("Arrow", chip.rectTransform, Color.white);
                        key.sprite = _art.keycaps[order[a]];
                        key.preserveAspect = true;
                        key.raycastTarget = false;
                        key.rectTransform.anchorMin = key.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                        key.rectTransform.pivot = new Vector2(1f, 0.5f);
                        key.rectTransform.sizeDelta = new Vector2(48f, 48f);
                        key.rectTransform.anchoredPosition = new Vector2(-(3 - a) * 50f, 0f);
                    }
                }
                else
                {
                    // 키 글자는 테두리 없이 (어두운 글자에 검은 테두리가 번져 깨져 보였다 — 2026-12-03)
                    var k = Label(chip.rectTransform, ControlRows[i].Key, 22, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(chip.rectTransform.sizeDelta.x, 46f), TextAnchor.MiddleCenter, new Color(0.12f, 0.09f, 0.07f));
                    k.fontStyle = FontStyle.Bold;
                    foreach (var o in k.GetComponents<Outline>()) Object.Destroy(o);
                    foreach (var o in k.GetComponents<Shadow>()) Object.Destroy(o);
                }
                Label(_controls, ControlRows[i].Action, 28, new Vector2(0.5f, 1f), new Vector2(170f, y), new Vector2(480f, 46f), TextAnchor.MiddleLeft, new Color(0.92f, 0.9f, 0.84f));
            }
            _controlsFoot = Label(_controls, "아무 키나 누르세요", 24, new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(800f, 40f), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.6f));
            SvFonts.Apply(_controls);
        }

        private Sprite KeyCapFor(string key)
        {
            if (_art == null || !SurvivorArt.Ok(_art.keycaps) || _art.keycaps.Length < 4) return null;
            return key == "Space" ? _art.keycaps[3] : key == "Shift" || key == "Esc" || key.Length > 3 ? _art.keycaps[1] : _art.keycaps[0];
        }

        /// <summary>조작법을 띄운다. 닫히면 then (처음 시작이면 판을 연다).</summary>
        public void ShowControls(System.Action then)
        {
            _controlsThen = then;
            _controlsAt = Time.unscaledTime;
            _main.gameObject.SetActive(false);
            _settings.gameObject.SetActive(false);
            _controls.gameObject.SetActive(true);
        }

        public void CloseControls()
        {
            PlayerPrefs.SetInt(ControlsSeenKey, 1);
            PlayerPrefs.Save();
            _controls.gameObject.SetActive(false);
            var then = _controlsThen;
            _controlsThen = null;
            then?.Invoke();
        }

        private void HandleControlsKeys()
        {
            if (_controlsFoot != null) _controlsFoot.color = new Color(1f, 1f, 1f, 0.35f + 0.3f * Mathf.Sin((Time.unscaledTime - _controlsAt) * 3f));
            // 막 연 순간의 키(시작 버튼을 누른 Enter)로 바로 닫히지 않게
            if (Time.unscaledTime - _controlsAt < 0.4f) return;
            if (Input.anyKeyDown) { Sfx.Play(SfxId.UiMove); CloseControls(); }
        }

        /// <summary>시작 버튼: 처음이면 조작법을 먼저 보여 준다.</summary>
        private void StartFromMenu()
        {
            if (!ControlsSeen) ShowControls(() => ShowLoading(() => Game?.StartRun()));
            else ShowLoading(() => Game?.StartRun());
        }
    }
}
