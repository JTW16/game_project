using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace ParryRL.Survivor
{
    /// <summary>
    /// 메뉴 화면 (게임 UI 위 캔버스): 메인 · 일시 정지(지금 빌드 보기) · 설정 · 결과(무기별 피해).
    /// 조작은 <see cref="SvMenuList"/> — 키보드와 마우스 둘 다.
    /// </summary>
    public partial class SvMenus : MonoBehaviour
    {
        public bool MainShown => _main.gameObject.activeSelf;
        public bool PauseShown => _pause.gameObject.activeSelf;
        public bool SettingsShown => _settings.gameObject.activeSelf;
        public bool ResultShown => _result.gameObject.activeSelf;
        public bool AnyShown => MainShown || PauseShown || SettingsShown || ResultShown || CodexShown || ControlsShown;
        public string ResultTitle => _resultTitle != null ? _resultTitle.text : "";
        public SvMenuList MainList => _mainList;
        public SvMenuList PauseList => _pauseList;
        public SvMenuList SettingsList => _settingsList;
        public SvMenuList ResultList => _resultList;

        private RectTransform _root, _main, _pause, _settings, _result;
        private SvMenuList _mainList, _pauseList, _settingsList, _resultList;
        private RectTransform _buildRoot;
        private Text _resultTitle;
        private RectTransform _resultStatsRoot, _resultDamageRoot;

        /// <summary>결과 화면 상자 하나: 어두운 바탕 · 왼쪽 색 막대 제목 · 안쪽 여백을 둔 내용 칸(반환).</summary>
        private RectTransform ResultBox(string title, Vector2 pos, Vector2 size)
        {
            var box = UiKit.Image("ResultBox", _result, new Color(0f, 0f, 0f, 0.45f));
            UiKit.Place(box.rectTransform, new Vector2(0.5f, 1f), pos, size);
            Tile(box);
            var bar = UiKit.Image("Accent", box.rectTransform, new Color(Teal.r, Teal.g, Teal.b, 0.85f));
            bar.sprite = SvSprites.White;
            UiKit.Place(bar.rectTransform, new Vector2(0f, 1f), new Vector2(28f, -26f), new Vector2(6f, 28f));
            Label(box.rectTransform, title, 28, new Vector2(0f, 1f), new Vector2(44f, -22f), new Vector2(size.x - 60f, 36f), TextAnchor.UpperLeft, Teal);
            var root = new GameObject("Rows", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(box.rectTransform, false);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
            root.offsetMin = new Vector2(28f, 24f); root.offsetMax = new Vector2(-28f, -76f);
            return root;
        }

        /// <summary>2026-12-02 코덱스 목록 칸(한지 판 + 나무 테두리, 9칸)을 입힌다 — 어둡게 눌러 글자가 읽히게.</summary>
        private void Tile(Image img, float dark = 0.55f)
        {
            if (_art == null || _art.codexTile == null) return;
            img.sprite = _art.codexTile;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 2f;
            img.color = new Color(dark, dark * 0.95f, dark * 0.9f, 0.96f);
        }

        private static void Clear(RectTransform rt)
        {
            for (int i = rt.childCount - 1; i >= 0; i--) Destroy(rt.GetChild(i).gameObject);
        }
        private Image _resultEmblem;
        private SurvivorArt _art;
        private System.Action _settingsBack;

        private static readonly Color Teal = new(0.55f, 0.92f, 0.86f);

        public static SvMenus Create(SurvivorArt art)
        {
            var go = new GameObject("Menus", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 110;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var m = go.AddComponent<SvMenus>();
            m._art = art;
            m._root = (RectTransform)go.transform;
            m.BuildMain();
            m.BuildPause();
            m.BuildSettings();
            m.BuildResult();
            m.BuildCodex();
            m.BuildControls();
            m.BuildLoading();
            return m;
        }

        private RectTransform Screen(string name, float dim)
        {
            var img = UiKit.Image(name, _root, new Color(0.02f, 0.02f, 0.03f, dim));
            img.raycastTarget = true;
            UiKit.Stretch(img.rectTransform);
            SvFadeIn.Add(img.gameObject);
            img.gameObject.SetActive(false);
            return img.rectTransform;
        }

        private static Text Label(RectTransform parent, string text, int size, Vector2 anchor, Vector2 pos, Vector2 box, TextAnchor align, Color color)
        {
            var t = UiKit.Text("Text", parent, size, align);
            UiKit.Place(t.rectTransform, anchor, pos, box);
            t.text = text;
            t.color = color;
            return t;
        }

        private static SvGame Game => SvGame.Instance;

        // ---------- 메인 ----------

        private void BuildMain()
        {
            _main = Screen("Main", 0.94f);
            bool keyArt = _art != null && _art.menuBg != null;
            Vector2 menuAt = new(170f, 0f);
            if (keyArt)
            {
                // 메인 그림(S3): 화면을 덮고, 글자가 놓일 왼쪽을 어둡게 눌러 준다
                var bg = UiKit.Image("KeyArt", _main, Color.white);
                bg.sprite = _art.menuBg;
                bg.preserveAspect = false;
                UiKit.Stretch(bg.rectTransform);
                var shade = UiKit.Image("Shade", _main, new Color(0f, 0f, 0f, 0.7f));
                shade.sprite = FadeRight();
                shade.rectTransform.anchorMin = new Vector2(0f, 0f);
                shade.rectTransform.anchorMax = new Vector2(0.55f, 1f);
                shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
                shade.rectTransform.localRotation = Quaternion.identity;
                menuAt = new Vector2(-520f, 0f);
            }
            else if (_art != null && _art.heroIdle != null)
            {
                var hero = UiKit.Image("Hero", _main, Color.white);
                hero.sprite = _art.heroIdle;
                hero.preserveAspect = true;
                UiKit.Place(hero.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-480f, -30f), new Vector2(560f, 680f));
            }
            if (!keyArt && _art != null && _art.bossP1 != null && _art.bossP1.idle != null)
            {
                // 뒤편에 어렴풋한 불가살이 (마지막 상대 예고)
                var boss = UiKit.Image("Boss", _main, new Color(0.25f, 0.28f, 0.4f, 0.55f));
                boss.sprite = _art.bossP1.idle;
                boss.preserveAspect = true;
                UiKit.Place(boss.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(520f, 120f), new Vector2(900f, 600f));
            }
            // S9 귀문 그림(글자 없음): 제목 위에 반쯤 열린 문, 제목은 문 아래 디딤돌에 걸치게
            bool emblem = _art != null && _art.titleEmblem != null;
            Vector2 drop = emblem ? new Vector2(0f, -70f) : Vector2.zero;
            if (emblem)
            {
                var gate = UiKit.Image("Emblem", _main, Color.white);
                gate.sprite = _art.titleEmblem;
                gate.preserveAspect = true;
                UiKit.Place(gate.rectTransform, new Vector2(0.5f, 0.5f), menuAt + new Vector2(0f, 345f), new Vector2(500f, 250f));
            }
            if (_art != null && _art.logo != null)
            {
                // 2026-12-02 코덱스 붓글씨 로고 (글꼴로 쓴 제목을 대신)
                var logo = UiKit.Image("Logo", _main, Color.white);
                logo.sprite = _art.logo; logo.preserveAspect = true; logo.raycastTarget = false;
                UiKit.Place(logo.rectTransform, new Vector2(0.5f, 0.5f), menuAt + new Vector2(0f, 270f) + drop, new Vector2(460f, 235f));
            }
            else Label(_main, "귀문", 170, new Vector2(0.5f, 0.5f), menuAt + new Vector2(0f, 290f) + drop, new Vector2(900f, 210f), TextAnchor.MiddleCenter, new Color(0.86f, 0.95f, 0.9f));
            Label(_main, "시험판", 26, new Vector2(0.5f, 0.5f), menuAt + new Vector2(0f, 165f) + drop, new Vector2(900f, 44f), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.6f));
            _mainList = new SvMenuList(_main, new Vector2(0.5f, 0.5f), menuAt + new Vector2(0f, 80f) + drop, 440f);
            _mainList.AddButton("시작", StartFromMenu);
            _mainList.AddButton("강화 목록", () => OpenCodex(() => ShowMain(true)));
            _mainList.AddButton("설정", () => OpenSettings(() => ShowMain(true)));
            _mainList.AddButton("끝내기", () => SvGame.Quit());
            // 조작 설명 · 줄거리 문단은 두지 않는다 (2026-12-01 출시 퀄리티 기준) — 조작법은 처음 시작할 때 한 번 + 설정
        }

        private static Sprite _fadeRight, _fadeUp;

        /// <summary>아래는 짙고 위로 갈수록 투명해지는 띠.</summary>
        private static Sprite FadeUp()
        {
            if (_fadeUp != null) return _fadeUp;
            const int n = 64;
            var tex = new Texture2D(1, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
            {
                float k = 1f - y / (n - 1f);
                tex.SetPixel(0, y, new Color(1f, 1f, 1f, k * k * (3f - 2f * k)));
            }
            tex.Apply();
            return _fadeUp = Sprite.Create(tex, new Rect(0, 0, 1, n), new Vector2(0.5f, 0.5f), 1f);
        }

        /// <summary>왼쪽은 짙고 오른쪽으로 갈수록 투명해지는 띠 (메인 그림 위 글자 자리).</summary>
        private static Sprite FadeRight()
        {
            if (_fadeRight != null) return _fadeRight;
            const int n = 64;
            var tex = new Texture2D(n, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < n; x++)
            {
                float k = 1f - x / (n - 1f);
                tex.SetPixel(x, 0, new Color(1f, 1f, 1f, k * k * (3f - 2f * k)));
            }
            tex.Apply();
            return _fadeRight = Sprite.Create(tex, new Rect(0, 0, n, 1), new Vector2(0.5f, 0.5f), 1f);
        }

        public void ShowMain(bool on)
        {
            _main.gameObject.SetActive(on);
            if (on) _mainList.Select(0);
        }

        // ---------- 일시 정지 ----------

        private void BuildPause()
        {
            _pause = Screen("Pause", 0.78f);
            Label(_pause, "일시 정지", 72, new Vector2(0.5f, 0.5f), new Vector2(-480f, 300f), new Vector2(700f, 100f), TextAnchor.MiddleCenter, Color.white);
            _pauseList = new SvMenuList(_pause, new Vector2(0.5f, 0.5f), new Vector2(-480f, 190f), 440f);
            _pauseList.AddButton("계속", () => Game?.SetPaused(false));
            _pauseList.AddButton("설정", () => OpenSettings(() => ShowPause(true)));
            _pauseList.AddButton("처음 화면으로", () => Game?.ToMain());
            _pauseList.AddButton("끝내기", () => SvGame.Quit());

            var panel = UiKit.Image("Build", _pause, new Color(0.06f, 0.05f, 0.05f, 0.85f));
            if (_art != null && _art.panel != null)
            {
                // 한지 패널 그림(S3)을 어둡게 눌러 글자가 잘 보이게. 9분할로 늘려 나무 틀 두께가 일정하게
                panel.sprite = Sliced(_art.panel);
                panel.type = Image.Type.Sliced;
                panel.pixelsPerUnitMultiplier = FrameScale;
                panel.color = new Color(0.3f, 0.27f, 0.25f, 0.97f);
            }
            UiKit.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(330f, 0f), new Vector2(BuildW + 2f * BuildPad, BuildH + 2f * BuildPad));
            // 모든 내용은 나무 틀 안쪽(inner)에만 놓는다 (2026-12-01 "액자 밖으로 삐져나감")
            var inner = new GameObject("Inner", typeof(RectTransform)).GetComponent<RectTransform>();
            inner.SetParent(panel.rectTransform, false);
            UiKit.Stretch(inner, BuildPad);
            _buildRoot = new GameObject("BuildRoot", typeof(RectTransform)).GetComponent<RectTransform>();
            _buildRoot.SetParent(inner, false);
            UiKit.Stretch(_buildRoot);
        }

        public void ShowPause(bool on)
        {
            _pause.gameObject.SetActive(on);
            if (!on) return;
            _pauseList.Select(0);
            RebuildBuild();
        }

        /// <summary>무기·비급 한 줄 수치 (일시 정지 빌드 화면·마우스 설명이 같이 쓴다).</summary>
        public static string StatLine(string id)
        {
            var g = Game;
            if (g == null) return "";
            var w = g.Weapons;
            var item = SvItems.Get(id);
            int lv = g.Progress.LevelOf(id);
            return id switch
            {
                SvItems.Staff => $"피해 {w.SwingDamage} · 범위 {w.SwingRadius:0.0} · 간격 {w.SwingCooldown:0.00}초{(w.SwingBack ? " · 앞뒤" : "")}",
                SvItems.Talisman => $"피해 {w.TalismanDamage} · {w.TalismanCount}장 · 꿰뚫음 {w.TalismanPierce} · 간격 {w.TalismanCooldown:0.00}초",
                SvItems.Orbit => $"피해 {w.OrbitDamage} · {w.OrbitCount}장 · 반경 {w.OrbitRadius:0.0}",
                SvItems.Bell => $"피해 {w.BellDamage} · 범위 {w.BellRadius:0.0} · 간격 {w.BellInterval:0.0}초",
                SvItems.Giant => $"피해 {w.GiantDamage} · 길이 {w.GiantLength:0.0} · 폭 {w.GiantWidth:0.0} · 간격 {w.GiantCooldown:0.0}초{(w.GiantBoth ? " · 앞뒤" : "")}",
                SvItems.Eye => $"치명타 확률 {SvWeapons.CritChance:P0} · 치명타 피해 ×{SvWeapons.CritMul:0.#}",
                _ when item != null && item.Kind == SvItemKind.Skill => $"{SvSkills.Stage(lv)}단계 — 다음: {(lv < item.MaxLevel ? item.DescFor(lv + 1) : "최대")}",
                _ => item != null && lv > 0 ? $"{item.Levels[0]} × {lv}" : "",
            };
        }

        /// <summary>마우스 설명: 이름 · 종류 · 단계 · 지금 수치 · 다음 단계.</summary>
        public static string Describe(string id)
        {
            var g = Game;
            var item = SvItems.Get(id);
            if (g == null || item == null) return "";
            int lv = g.Progress.LevelOf(id);
            bool weapon = item.Kind == SvItemKind.Weapon, skill = item.Kind == SvItemKind.Skill;
            var sb = new StringBuilder();
            sb.Append($"<size=28><b>{item.Name}</b></size>   <color={(weapon ? "#f0b860" : skill ? "#9fb0ff" : "#7fd6c0")}>{(weapon ? "무기" : skill ? "기술 수련" : "비급")}</color>   {(skill ? $"{SvSkills.Stage(lv)}단계/{SvSkills.MaxLevel}" : $"Lv {lv}/{item.MaxLevel}")}\n");
            // 기술 수련은 이미 쓰는 기술을 키우는 카드라 첫 줄은 설명, 단계별 내용은 아래 "다음 단계"
            sb.Append($"<color=#d8d0c0>{(skill ? "이미 쓰는 기술을 한 단계씩 키운다 (4 · 8단계는 동작이 바뀐다)" : item.Levels[0])}</color>\n");
            string stat = StatLine(id);
            if (stat.Length > 0) sb.Append($"<color=#9fd8c8>지금: {stat}</color>");
            if (SvWeapons.DamageBy.TryGetValue(id, out int d)) sb.Append($"\n<color=#9fd8c8>준 피해 {d:N0}</color>");
            if (lv < item.MaxLevel) sb.Append($"\n<color=#b0a898>다음 단계: {item.DescFor(lv + 1)}</color>");
            var core = SvItems.CoreTaken(g.Progress, id);
            if (core != null) sb.Append($"\n<color=#eb8ad9>핵심 비급 · {core.Name}: {core.Levels[0]}</color>");
            return sb.ToString();
        }

        // ---------- 일시 정지: 빌드 칸 (사용자 피드백 2026-11-10 "글만 잔뜩 — 알잘딱하게") ----------

        // 빌드 칸: 안쪽 폭·높이와 틀 두께(그림 140px 테두리를 FrameScale로 줄여 그림 · 안쪽 판자 끝 ≈ 64) + 여백
        private const float BuildW = 820f, BuildH = 676f, BuildPad = 88f, FrameScale = 1.33f;
        private static Sprite _sliced;

        /// <summary>나무 틀 그림을 9분할 스프라이트로 (가져오기 설정을 건드리지 않고 런타임에 테두리만 준다).</summary>
        private static Sprite Sliced(Sprite s)
        {
            if (_sliced != null && _sliced.texture == s.texture) return _sliced;
            const float b = 140f; // 모서리 금속 장식이 다 들어가는 두께
            return _sliced = Sprite.Create(s.texture, s.rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        private static readonly Color WeaponCol = new(0.93f, 0.66f, 0.22f);
        private static readonly Color PassiveCol = new(0.3f, 0.72f, 0.62f);
        private static readonly Color SkillCol = new(0.6f, 0.68f, 1f);

        /// <summary>
        /// 무기 = 큰 줄 (그림 · 이름 · 단계 구슬 · 지금 수치 · 준 피해 막대), 비급 = 작은 칸 (그림 · 이름 · 단계 구슬).
        /// 칸에 마우스를 올리면 자세한 설명.
        /// </summary>
        private void RebuildBuild()
        {
            for (int i = _buildRoot.childCount - 1; i >= 0; i--) Destroy(_buildRoot.GetChild(i).gameObject);
            var g = Game;
            if (g == null) return;
            var weapons = new List<SvItem>();
            var passives = new List<SvItem>();
            var skills = new List<SvItem>();
            foreach (var id in g.Progress.Owned)
            {
                var it = SvItems.Get(id);
                if (it == null) continue;
                if (it.Kind == SvItemKind.Core) continue; // 핵심 비급은 그 무기 줄에 함께 적는다
                if (it.Kind == SvItemKind.Skill) { skills.Add(it); continue; }
                (it.Kind == SvItemKind.Weapon ? weapons : passives).Add(it);
            }
            int maxDmg = 1;
            foreach (var it in weapons) if (SvWeapons.DamageBy.TryGetValue(it.Id, out int d)) maxDmg = Mathf.Max(maxDmg, d);

            // 무기 4줄 · 기술 수련 한 줄(공용 칸이라 최대 6) · 비급 4칸 (2026-11-25 기술 수련 줄을 넣으며 줄 높이를 줄임)
            // 2026-12-06 교수 피드백 "Esc 화면에 한눈에 볼 정보가 부족": 멈춘 화면이라 이름 · 단계 · 능력치 이름을 글자로 바로 보인다
            // (플레이 중 HUD는 그대로 아이콘만). 종류는 칸 테두리 색(무기 금 · 기술 남 · 비급 옥).
            for (int i = 0; i < SvItems.WeaponSlots; i++)
                WeaponRow(i < weapons.Count ? weapons[i] : null, -i * 76f, maxDmg);
            float sk = SvItems.SharedSlots > 1 ? (BuildW - 128f) / (SvItems.SharedSlots - 1) : 0f;
            for (int i = 0; i < SvItems.SharedSlots; i++)
                SkillTile(i < skills.Count ? skills[i] : null, new Vector2(i * sk, -314f));
            float ps = SvItems.PassiveSlots > 1 ? (BuildW - 194f) / (SvItems.PassiveSlots - 1) : 0f;
            for (int i = 0; i < SvItems.PassiveSlots; i++)
                PassiveTile(i < passives.Count ? passives[i] : null, new Vector2(i * ps, -428f));
            StatRow(g, -530f);
            SvFonts.Apply(_buildRoot);
        }

        private void WeaponRow(SvItem item, float y, int maxDmg)
        {
            var g = Game;
            var row = UiKit.Image("Weapon", _buildRoot, new Color(0f, 0f, 0f, item != null ? 0.42f : 0.1f));
            UiKit.Place(row.rectTransform, new Vector2(0f, 1f), new Vector2(0f, y), new Vector2(BuildW, 70f));
            if (item == null)
            {
                // 빈 무기 칸은 왼쪽 아이콘 자리만 흐린 틀로 (줄 전체가 큰 빈 띠로 보였다 — 2026-12-03)
                var slot = UiKit.Image("EmptySlot", row.rectTransform, new Color(1f, 1f, 1f, 0.06f));
                UiKit.Place(slot.rectTransform, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(64f, 64f));
                return;
            }
            int lv = g.Progress.LevelOf(item.Id);
            Icon(row.rectTransform, item, new Vector2(8f, 0f), 60f, WeaponCol);
            NameAndLevel(row.rectTransform, item, lv, new Vector2(84f, -8f), 26, TextAnchor.UpperLeft, 360f);
            Pips(row.rectTransform, lv, item.MaxLevel, new Vector2(86f, -46f), 12f, WeaponCol);
            // 고른 핵심 비급도 이름으로 (2026-12-06 — 한눈에 보이게)
            var core = SvItems.CoreTaken(g.Progress, item.Id);
            if (core != null)
            {
                var ct = Label(row.rectTransform, $"核 {core.Name}", 22, new Vector2(0f, 1f), new Vector2(330f, -10f), new Vector2(260f, 30f), TextAnchor.UpperLeft, new Color(0.95f, 0.72f, 0.95f));
                ct.raycastTarget = false;
            }
            // 오른쪽: 준 피해 막대 (가장 많이 준 무기 기준)
            int dmg = SvWeapons.DamageBy.TryGetValue(item.Id, out int d) ? d : 0;
            if (dmg <= 0) { SvHover.Attach(row, () => Describe(item.Id)); return; } // 아직 준 피해가 없으면 막대 · 0 없이
            var back = UiKit.Image("DmgBack", row.rectTransform, new Color(1f, 1f, 1f, 0.08f));
            UiKit.Place(back.rectTransform, new Vector2(1f, 0.5f), new Vector2(-16f, -12f), new Vector2(220f, 12f));
            var fill = UiKit.Image("DmgFill", back.rectTransform, WeaponCol);
            fill.sprite = SvSprites.White;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = dmg / (float)maxDmg;
            UiKit.Stretch(fill.rectTransform);
            Label(row.rectTransform, $"{dmg:N0}", 22, new Vector2(1f, 0.5f), new Vector2(-16f, 14f), new Vector2(240f, 30f), TextAnchor.MiddleRight, new Color(1f, 0.9f, 0.7f));
            SvHover.Attach(row, () => Describe(item.Id));
        }

        private void PassiveTile(SvItem item, Vector2 pos)
        {
            var g = Game;
            var tile = UiKit.Image("Passive", _buildRoot, new Color(0f, 0f, 0f, item != null ? 0.42f : 0.18f));
            UiKit.Place(tile.rectTransform, new Vector2(0f, 1f), pos, new Vector2(194f, 86f));
            if (item == null)
            {
                return;
            }
            int lv = g.Progress.LevelOf(item.Id);
            Icon(tile.rectTransform, item, new Vector2(8f, 0f), 54f, PassiveCol);
            NameAndLevel(tile.rectTransform, item, lv, new Vector2(70f, -12f), 23, TextAnchor.UpperLeft, 120f);
            SvHover.Attach(tile, () => Describe(item.Id));
        }

        /// <summary>기술 수련 한 칸: 아이콘 · 이름 · 8단계 구슬 (일시 정지 화면).</summary>
        private void SkillTile(SvItem item, Vector2 pos)
        {
            var g = Game;
            var tile = UiKit.Image("Skill", _buildRoot, new Color(0.02f, 0.03f, 0.08f, item != null ? 0.5f : 0.18f));
            UiKit.Place(tile.rectTransform, new Vector2(0f, 1f), pos, new Vector2(128f, 104f));
            if (item == null)
            {
                return;
            }
            int lv = g.Progress.LevelOf(item.Id);
            Icon(tile.rectTransform, item, new Vector2((128f - 42f) * 0.5f, 5f), 42f, SkillCol, top: true);
            NameAndLevel(tile.rectTransform, item, lv, new Vector2(4f, -50f), 20, TextAnchor.UpperCenter, 124f);
            SvHover.Attach(tile, () => Describe(item.Id));
        }

        private static void Icon(RectTransform parent, SvItem item, Vector2 pos, float size, Color col, bool top = false)
        {
            var frame = UiKit.Image("IconBg", parent, new Color(0.12f, 0.1f, 0.09f, 1f));
            UiKit.Place(frame.rectTransform, top ? new Vector2(0f, 1f) : new Vector2(0f, 0.5f), top ? new Vector2(pos.x, -pos.y) : pos, new Vector2(size, size));
            var edge = frame.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(col.r, col.g, col.b, 0.9f);
            edge.effectDistance = new Vector2(2f, -2f);
            var s = SvHud.IconFor(item);
            if (s != null)
            {
                var icon = UiKit.Image("Icon", frame.rectTransform, Color.white);
                icon.sprite = s;
                icon.preserveAspect = true;
                UiKit.Stretch(icon.rectTransform, 3f);
            }
            else
            {
                var glyph = UiKit.Text("Glyph", frame.rectTransform, Mathf.RoundToInt(size * 0.55f), TextAnchor.MiddleCenter);
                UiKit.Stretch(glyph.rectTransform);
                glyph.text = item.Glyph ?? item.Name.Substring(0, 1);
                glyph.color = new Color(0.95f, 0.88f, 0.7f);
            }
        }

        private static float PipsStart(float w, int n, float size) => (w - (n * (size + 5f) - 5f)) * 0.5f;

        /// <summary>
        /// 아래 능력치 줄: 아이콘 + 숫자 (글 이름 없음 — 2026-12-01 스팀 스크린샷 확인: Ravenswatch · HoloCure · Halls of Torment 오른쪽 줄).
        /// 아이콘은 그 능력치를 올리는 비급 그림을 그대로 쓴다. 마우스를 올리면 이름.
        /// </summary>
        /// <summary>빌드창 칸의 이름 + "Lv 현재/최대" 글자 (이름은 흰 글씨, 단계는 금빛 작은 글씨).</summary>
        private void NameAndLevel(RectTransform parent, SvItem item, int lv, Vector2 pos, int size, TextAnchor align, float width)
        {
            bool center = align == TextAnchor.UpperCenter;
            var anchor = center ? new Vector2(0.5f, 1f) : new Vector2(0f, 1f);
            if (center) pos.x = 0f;
            var n = Label(parent, item.Name, size, anchor, pos, new Vector2(width, size + 6f), align, new Color(0.95f, 0.93f, 0.88f));
            n.horizontalOverflow = HorizontalWrapMode.Overflow;
            n.raycastTarget = false;
            string lvText = lv >= item.MaxLevel ? "<color=#ffd77a>최대</color>" : $"Lv {lv}<color=#9a8f7c>/{item.MaxLevel}</color>";
            var l = Label(parent, lvText, Mathf.RoundToInt(size * 0.85f), anchor, pos + new Vector2(0f, -(size + 4f)), new Vector2(width, size), align, new Color(1f, 0.86f, 0.55f));
            l.raycastTarget = false;
            if (!center)
            {
                // 무기 줄은 이름 오른쪽에 단계를 붙여 한 줄로
                if (size >= 24)
                {
                    float nw = n.preferredWidth;
                    l.rectTransform.anchoredPosition = pos + new Vector2(nw + 12f, -4f);
                    l.alignment = TextAnchor.UpperLeft;
                }
            }
        }

        private void StatRow(SvGame g, float y)
        {
            var p = g.Player;
            int t = Mathf.FloorToInt(SvGame.Elapsed);
            var hud = g.Hud;
            Sprite Of(string id) => SvHud.IconFor(SvItems.Get(id));
            // 2026-12-02 코덱스 능력치 아이콘 한 벌 — 없으면 비급 그림을 빌려 쓴다
            bool own = _art != null && SurvivorArt.Ok(_art.statIcons) && _art.statIcons.Length >= 7;
            Sprite St(int i, Sprite fallback) => own ? _art.statIcons[i] : fallback;
            var stats = new (Sprite Icon, string Glyph, string Value, string Tip)[]
            {
                (St(5, null), "", $"{t / 60:00}:{t % 60:00}", "버틴 시간"),
                (St(6, null), "", $"{g.Progress.Level}", "레벨"),
                (_art != null ? _art.iconKills : null, "", $"{g.Kills:N0}", "처치"),
                (St(0, Of(SvItems.Vital)), "", $"{p.Hp}/{p.MaxHp}", "체력"),
                (St(1, Of(SvItems.Move)), "", $"{p.MoveSpeed:0.0}", "이동 속도"),
                (St(2, Of(SvItems.Magnet)), "", $"{g.Progress.MagnetRadius:0.0}", "줍는 범위"),
                (St(3, Of(SvItems.Eye)), "眼", $"{SvWeapons.CritChance:P0}", "치명타 확률"),
                (St(4, hud != null ? hud.IconSprite(1) : null), "", $"{g.Weapons.SlamDamage}", "내려찍기 피해"),
            };
            const int perRow = 4; // 두 줄 (한 줄이면 숫자끼리 붙었다)
            float w = BuildW / perRow;
            for (int i = 0; i < stats.Length; i++)
            {
                var s = stats[i];
                var cell = UiKit.Image("Stat", _buildRoot, new Color(0f, 0f, 0f, 0.001f));
                UiKit.Place(cell.rectTransform, new Vector2(0f, 1f), new Vector2(i % perRow * w, y - i / perRow * 60f), new Vector2(w - 6f, 54f));
                bool icon = s.Icon != null;
                if (icon)
                {
                    var im = UiKit.Image("Icon", cell.rectTransform, Color.white);
                    im.sprite = s.Icon;
                    im.preserveAspect = true;
                    im.raycastTarget = false;
                    UiKit.Place(im.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(38f, 38f));
                }
                // 능력치 이름을 값 위에 작게 (마우스를 올리지 않아도 "버틴 시간"인지 보이게 — 2026-12-06 교수 피드백)
                var nm = Label(cell.rectTransform, s.Tip, 19, new Vector2(0f, 1f), new Vector2(icon ? 46f : 0f, -1f), new Vector2(w - (icon ? 48f : 4f), 24f), TextAnchor.UpperLeft, new Color(0.84f, 0.8f, 0.72f));
                nm.raycastTarget = false;
                var v = Label(cell.rectTransform, s.Value, 24, new Vector2(0f, 0f), new Vector2(icon ? 46f : 0f, 2f), new Vector2(w - (icon ? 48f : 4f), 30f), TextAnchor.LowerLeft, new Color(0.95f, 0.92f, 0.85f));
                v.raycastTarget = false;
                string tip = s.Tip;
                SvHover.Attach(cell, () => tip);
            }
        }

        /// <summary>단계 구슬: 찬 것 = 종류 색, 빈 것 = 어두운 칸.</summary>
        private static void Pips(RectTransform parent, int lv, int max, Vector2 pos, float size, Color col)
        {
            for (int i = 0; i < max; i++)
            {
                var pip = UiKit.Image("Pip", parent, i < lv ? col : new Color(1f, 1f, 1f, 0.12f));
                pip.sprite = SvSprites.Circle;
                UiKit.Place(pip.rectTransform, new Vector2(0f, 1f), new Vector2(pos.x + i * (size + 5f), pos.y), new Vector2(size, size));
            }
        }

        // ---------- 설정 ----------

        private void BuildSettings()
        {
            _settings = Screen("Settings", 0.88f);
            Label(_settings, "설정", 64, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(800f, 90f), TextAnchor.MiddleCenter, Color.white);
            // 2026-12-02 다시 짬: 어두운 판 위 납작한 줄 · 화면/소리/게임 묶음 · 음량은 막대 · 단추는 따로 (버튼 그림 끝 장식이 삐져나가고 고른 줄이 튀었다)
            var panel = UiKit.Image("SettingsPanel", _settings, new Color(0.05f, 0.045f, 0.04f, 0.9f));
            UiKit.Place(panel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(860f, 760f));
            if (_art != null && _art.codexTile != null)
            {
                panel.sprite = _art.codexTile; panel.type = Image.Type.Sliced; panel.pixelsPerUnitMultiplier = 2f;
                panel.color = new Color(0.32f, 0.3f, 0.28f, 0.97f);
            }
            _settingsList = new SvMenuList(_settings, new Vector2(0.5f, 1f), new Vector2(0f, -172f), 780f, 46f, 4f, 26);
            var list = _settingsList;
            list.UseFlatStyle();
            list.AddHeader("화면");
            list.AddOption("화면 모드", () => SvSettings.Fullscreen ? "전체 화면" : "창 모드", _ => { SvSettings.Fullscreen = !SvSettings.Fullscreen; SvSettings.ApplyDisplay(); });
            // 해상도는 창 모드에서만 (전체 화면은 늘 모니터 크기 — 바꿔도 보이는 게 없었다). "모니터 크기"도 고를 수 있게 한 바퀴에 넣는다
            list.AddOption("해상도", ResolutionText, d =>
            {
                int n = SvSettings.Resolutions().Count;
                int cur = SvSettings.Resolution < 0 || SvSettings.Resolution >= n ? n : SvSettings.Resolution; // n = 모니터 크기
                int next = (cur + d + n + 1) % (n + 1);
                SvSettings.Resolution = next == n ? -1 : next;
                SvSettings.ApplyDisplay();
            }, () => !SvSettings.Fullscreen);
            list.AddOption("수직 동기", () => SvSettings.VSync ? "켬" : "끔", _ => { SvSettings.VSync = !SvSettings.VSync; SvSettings.ApplyDisplay(); });
            list.AddOption("프레임 제한", () => SvSettings.VSync ? "모니터에 맞춤" : SvSettings.FpsValues[SvSettings.FpsCap] < 0 ? "제한 없음" : $"{SvSettings.FpsValues[SvSettings.FpsCap]}",
                d => { SvSettings.FpsCap = (SvSettings.FpsCap + d + SvSettings.FpsValues.Length) % SvSettings.FpsValues.Length; SvSettings.ApplyDisplay(); }, () => !SvSettings.VSync);
            list.AddHeader("소리");
            list.AddSlider("전체 음량", () => SvSettings.MasterVolume, 10, d => { SvSettings.MasterVolume = Mathf.Clamp(SvSettings.MasterVolume + d, 0, 10); SvSettings.ApplyAudio(); });
            list.AddSlider("효과음", () => SvSettings.SfxVolume, 10, d => { SvSettings.SfxVolume = Mathf.Clamp(SvSettings.SfxVolume + d, 0, 10); SvSettings.ApplyAudio(); });
            list.AddSlider("음악", () => SvSettings.MusicVolume, 10, d => SvSettings.MusicVolume = Mathf.Clamp(SvSettings.MusicVolume + d, 0, 10));
            list.AddHeader("게임");
            list.AddOption("화면 흔들림", () => SvSettings.Shake switch { 0 => "끔", 1 => "약하게", _ => "보통" }, d => SvSettings.Shake = (SvSettings.Shake + d + 3) % 3);
            list.AddOption("피해 숫자", () => SvSettings.DamageNumbers ? "켬" : "끔", _ => SvSettings.DamageNumbers = !SvSettings.DamageNumbers);
            list.AddOption("번쩍임 줄이기", () => SvSettings.ReduceFlash ? "켬" : "끔", _ => SvSettings.ReduceFlash = !SvSettings.ReduceFlash);
            list.AddGap(22f);
            list.AddButton("조작법", () => { var back = _settingsBack; _settingsBack = null; ShowControls(() => OpenSettings(back)); });
            list.AddButton("돌아가기", CloseSettings);
            panel.rectTransform.sizeDelta = new Vector2(860f, list.Root.sizeDelta.y + 60f);
        }

        private static string ResolutionText()
        {
            var res = SvSettings.Resolutions();
            if (SvSettings.Fullscreen) return "모니터 크기";
            if (SvSettings.Resolution < 0 || SvSettings.Resolution >= res.Count) return "모니터 크기";
            var r = res[SvSettings.Resolution];
            return $"{r.x} × {r.y}";
        }

        public void OpenSettings(System.Action back)
        {
            _settingsBack = back;
            _main.gameObject.SetActive(false);
            _pause.gameObject.SetActive(false);
            _settings.gameObject.SetActive(true);
            _settingsList.Select(0);
        }

        public void CloseSettings()
        {
            SvSettings.Save();
            _settings.gameObject.SetActive(false);
            var back = _settingsBack;
            _settingsBack = null;
            back?.Invoke();
        }

        // ---------- 결과 ----------

        private void BuildResult()
        {
            _result = Screen("Result", 0.85f);
            // 승리 = 먹 원 안의 해와 봉 / 패배 = 먹 번짐 위에 떨어진 갓 (S6 result, 글자 없음)
            _resultEmblem = UiKit.Image("Emblem", _result, Color.white);
            _resultEmblem.preserveAspect = true;
            UiKit.Place(_resultEmblem.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(230f, 230f));
            _resultTitle = Label(_result, "", 84, new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(1400f, 120f), TextAnchor.MiddleCenter, Color.white); // 아래 기록 상자에 글자 끝이 살짝 가렸다 — 위로 (12-03)
            // 기록 · 무기별 피해: 가운데를 기준으로 나란한 두 상자 (글 덩어리가 왼쪽에 몰려 있었다)
            _resultStatsRoot = ResultBox("이번 판", new Vector2(-325f, -370f), new Vector2(560f, 420f));
            _resultDamageRoot = ResultBox("무기별 준 피해", new Vector2(325f, -370f), new Vector2(640f, 420f));
            _resultList = new SvMenuList(_result, new Vector2(0.5f, 0f), new Vector2(0f, 270f), 440f);
            _resultList.AddButton("다시 하기", () => ShowLoading(() => Game?.Restart()));
            _resultList.AddButton("처음 화면으로", () => Game?.ToMain());
            _resultList.AddButton("끝내기", () => SvGame.Quit());
        }

        public void ShowResult(bool won)
        {
            var g = Game;
            _result.gameObject.SetActive(true);
            _resultList.Select(0);
            _resultTitle.text = won ? "<color=#8fe8d0>불가살이를 물리쳤다!</color>" : "<color=#cccccc>쓰러졌다</color>";
            var art = Game != null ? Game.Art : null;
            _resultEmblem.sprite = art == null ? null : won ? art.resultWin : art.resultLose;
            _resultEmblem.enabled = _resultEmblem.sprite != null;
            if (g == null) return;
            int t = Mathf.FloorToInt(SvGame.Elapsed);
            var w = SvNight.Watches[Mathf.Clamp(SvNight.Phase, 0, SvNight.Watches.Length - 1)];
            Clear(_resultStatsRoot);
            Clear(_resultDamageRoot);
            var stats = new List<(string, string)>
            {
                ("버틴 시간", $"{t / 60:00}:{t % 60:00}"),
                ("도달한 경", $"{w.Name}"),
                ("처치", $"{g.Kills:N0}"),
                ("레벨", $"{g.Progress.Level}"),
                ("패링", $"{g.Player.ParrySuccesses}"),
                ("받은 피해", $"{g.Player.DamageTaken:N0}"),
            };
            if (!won && g.Boss != null && g.Boss.Hp > 0)
                stats.Add(("불가살이 남은 체력", $"<color=#ffb070>{Mathf.CeilToInt(100f * g.Boss.Hp / g.Boss.MaxHp)}%</color>"));
            for (int i = 0; i < stats.Count; i++)
            {
                float y = -i * 46f; // 최대 7줄(진 판의 보스 남은 체력까지)이 상자 안에
                Label(_resultStatsRoot, stats[i].Item1, 26, new Vector2(0f, 1f), new Vector2(0f, y), new Vector2(260f, 44f), TextAnchor.MiddleLeft, new Color(0.82f, 0.8f, 0.74f));
                var v = Label(_resultStatsRoot, stats[i].Item2, 30, new Vector2(1f, 1f), new Vector2(0f, y), new Vector2(220f, 44f), TextAnchor.MiddleRight, Color.white);
                v.fontStyle = FontStyle.Bold;
                if (i < stats.Count - 1)
                {
                    var line = UiKit.Image("Line", _resultStatsRoot, new Color(1f, 1f, 1f, 0.07f));
                    UiKit.Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y - 44f), new Vector2(_resultStatsRoot.rect.width, 1f));
                }
            }

            // 무기별 준 피해 (많은 순, 막대로)
            var rows = new List<KeyValuePair<string, int>>(SvWeapons.DamageBy);
            rows.Sort((a, b) => b.Value.CompareTo(a.Value));
            int max = rows.Count > 0 ? Mathf.Max(1, rows[0].Value) : 1;
            // 준 피해 기록이 없으면(곧바로 끝난 판) 그 상자는 숨기고 기록 상자만 가운데에
            bool anyDamage = rows.Count > 0;
            _resultDamageRoot.parent.gameObject.SetActive(anyDamage);
            ((RectTransform)_resultStatsRoot.parent).anchoredPosition = new Vector2(anyDamage ? -325f : 0f, -370f);
            float bw = _resultDamageRoot.rect.width;
            for (int i = 0; i < rows.Count && i < 6; i++)
            {
                var kv = rows[i];
                string name = kv.Key switch { "slam" => "내려찍기", "counter" => "패링 반격", "ultimate" => "귀문봉인", "tiger" => "산군", "shaman" => "무녀", SvPickup.Source => "벽력부", SvItems.Giant => "긴 봉 내리찍기", _ => SvItems.Get(kv.Key)?.Name ?? kv.Key };
                float y = -i * 52f;
                Label(_resultDamageRoot, name, 24, new Vector2(0f, 1f), new Vector2(0f, y), new Vector2(bw - 160f, 32f), TextAnchor.MiddleLeft, Color.white);
                Label(_resultDamageRoot, $"{kv.Value:N0}", 22, new Vector2(1f, 1f), new Vector2(0f, y), new Vector2(160f, 32f), TextAnchor.MiddleRight, new Color(0.75f, 0.72f, 0.66f));
                var back = UiKit.Image("BarBack", _resultDamageRoot, new Color(1f, 1f, 1f, 0.08f));
                UiKit.Place(back.rectTransform, new Vector2(0f, 1f), new Vector2(0f, y - 34f), new Vector2(bw, 9f));
                var fill = UiKit.Image("Bar", back.rectTransform, new Color(0.5f, 0.78f, 0.72f));
                fill.sprite = SvSprites.White;
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillAmount = kv.Value / (float)max;
                UiKit.Stretch(fill.rectTransform);
            }
            SvFonts.Apply(_result);
        }

        // ---------- 입력 ----------

        /// <summary>열린 메뉴의 키 입력. Esc는 설정이면 돌아가기.</summary>
        public void HandleKeys()
        {
            if (CodexShown) { HandleCodexKeys(); return; }
            if (ControlsShown) { HandleControlsKeys(); return; }
            if (SettingsShown)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) { Sfx.Play(SfxId.UiMove); CloseSettings(); return; }
                _settingsList.HandleKeys();
            }
            else if (MainShown) _mainList.HandleKeys();
            else if (PauseShown) _pauseList.HandleKeys();
            else if (ResultShown) _resultList.HandleKeys();
        }
    }
}
