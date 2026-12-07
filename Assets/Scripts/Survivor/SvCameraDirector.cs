using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace ParryRL.Survivor
{
    /// <summary>카메라 연출 종류 (2026-12-07 시험 — 고른 것만 남긴다).</summary>
    public enum SvShot
    {
        RunStart, LevelUp, Ultimate, EliteKill, BossEntrance, BossTransform,
        BossKill, Death, GateOpen, Night, LeapTilt, LookAhead,
    }

    /// <summary>
    /// 카메라 연출 감독. 연출("샷")마다 시간에 따라 초점 · 거리 · 기울기 · 둘러보기 · 화면 기울이기 · 게임 속도를 바꾸고,
    /// SvView는 그 값을 기본 카메라 위에 더하기만 한다 — 연출이 없으면 카메라는 예전과 똑같다.
    /// 값은 전부 가안 (2026-12-07 시험 브랜치 jtw/camera-shots).
    /// </summary>
    public class SvCameraDirector : MonoBehaviour
    {
        public static readonly string[] Names =
        {
            "판 시작 — 위에서 내려오기", "레벨업 — 다가가기", "궁극기 — 낮게 돌기", "정예 처치 — 느린 화면",
            "보스 등장 — 올려다보며 돌기", "보스 변신 — 화면 기울이기", "보스 처치 — 느리게 돌며 오르기", "쓰러짐 — 내려다보기",
            "귀문 열림 — 비추고 오기", "밤이 됨 — 물러나기", "2단 점프 — 더 위에서", "이동 — 가는 쪽 보여 주기",
        };

        /// <summary>연출마다 켜짐 (개발용 — Shift + 숫자키로 끄고 켠다).</summary>
        public static readonly bool[] On = { true, true, true, true, true, true, true, true, true, true, true, true };
        public static bool IsOn(SvShot s) => On[(int)s];

        public static SvCameraDirector Instance { get; private set; }

        // ---- SvView가 읽는 결과 ----
        public static Vector3 Focus { get; private set; }
        /// <summary>0이면 퇴마사를 따라가고, 1이면 Focus를 본다.</summary>
        public static float FocusWeight { get; private set; }
        /// <summary>거리 배율 (1 = 그대로, 0.8 = 20% 가까이).</summary>
        public static float Zoom { get; private set; } = 1f;
        /// <summary>기울기에 더할 각도 (+ = 낮게 옆에서, − = 위에서 내려다보게).</summary>
        public static float Tilt { get; private set; }
        /// <summary>땅을 축으로 둘러보는 각도.</summary>
        public static float Yaw { get; private set; }
        /// <summary>화면 기울이기 (카메라만 — 세운 그림은 똑바로 선다).</summary>
        public static float Roll { get; private set; }
        /// <summary>게임 속도 배율 (느린 화면).</summary>
        public static float Speed { get; private set; } = 1f;

        private class Running
        {
            public SvShot Id;
            public float Start, Len, Mark, Side;
            public Vector3 At;
            public Transform Follow;
            /// <summary>끝나도 마지막 모습으로 머문다 (쓰러짐).</summary>
            public bool Hold;
        }

        private static readonly List<Running> Shots = new List<Running>();
        public static bool Busy => Shots.Count > 0;
        public static bool Playing(SvShot id)
        {
            foreach (var r in Shots) if (r.Id == id) return true;
            return false;
        }

        /// <summary>연출을 건다. at = 비출 곳, follow = 따라 비출 대상, mark = 연출 안의 박자(궁극기 터지는 때 등).</summary>
        public static void Play(SvShot id, Vector2? at = null, Transform follow = null, float mark = 0f, bool force = false)
        {
            if (!force && !IsOn(id)) return;
            Cancel(id);
            var hero = SvPlayer.Instance;
            Vector2 p = at ?? (hero != null ? hero.Position : Vector2.zero);
            // 귀문은 멀리 있을 수 있다 — 바닥은 퇴마사 둘레만 그려지므로 그쪽으로 고개만 돌리듯 일정 거리까지만 간다
            if (id == SvShot.GateOpen && hero != null) p = hero.Position + Vector2.ClampMagnitude(p - hero.Position, GatePeek);
            float side = hero != null && hero.Facing.x < 0f ? -1f : 1f;
            var r = new Running { Id = id, Start = Time.unscaledTime, Mark = mark, Side = side, At = new Vector3(p.x, p.y, 0f), Follow = follow };
            r.Len = id switch
            {
                SvShot.RunStart => 2.6f,
                SvShot.LevelUp => 1.3f,
                SvShot.Ultimate => mark + 1.3f,
                SvShot.EliteKill => 1.0f,
                SvShot.BossEntrance => 4.0f,
                SvShot.BossTransform => mark + 0.6f,
                SvShot.BossKill => 2.6f,
                SvShot.Death => 1.6f,
                SvShot.GateOpen => 2.4f,
                SvShot.Night => 3.2f,
                _ => 0f,
            };
            r.Hold = id == SvShot.Death;
            if (r.Len > 0f) Shots.Add(r);
        }

        public static void Cancel(SvShot id) => Shots.RemoveAll(r => r.Id == id);

        /// <summary>모든 연출을 걷는다 (새 판 · 테스트).</summary>
        public static void StopAll()
        {
            Shots.Clear();
            Focus = Vector3.zero;
            FocusWeight = Tilt = Yaw = Roll = 0f;
            Zoom = Speed = 1f;
        }

        /// <summary>귀문 쪽으로 화면이 가는 최대 거리 (가안).</summary>
        public const float GatePeek = 9f;

        private static float S(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));
        /// <summary>a초에 걸쳐 차오르고, 끝나기 r초 전부터 빠진다.</summary>
        private static float Env(float s, float len, float a, float r) => Mathf.Min(S(s / a), S((len - s) / r));

        private struct Pose
        {
            public float FocusW, Zoom, Tilt, Yaw, Roll, Speed;
            public static Pose Rest => new Pose { Zoom = 1f, Speed = 1f };
        }

        /// <summary>SvView.LateUpdate가 매 프레임 부른다.</summary>
        public static void Tick()
        {
            float zoom = 1f, tilt = 0f, yaw = 0f, roll = 0f, speed = 1f, bestW = 0f;
            Vector3 focus = Focus;
            float now = Time.unscaledTime;
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                var r = Shots[i];
                float s = now - r.Start;
                if (s >= r.Len && !r.Hold) { Shots.RemoveAt(i); continue; }
                var p = Eval(r, Mathf.Min(s, r.Len));
                zoom *= p.Zoom;
                tilt += p.Tilt;
                yaw += p.Yaw;
                roll += p.Roll;
                speed = Mathf.Min(speed, p.Speed);
                if (p.FocusW > bestW)
                {
                    bestW = p.FocusW;
                    if (r.Follow != null) r.At = r.Follow.position;
                    focus = r.At;
                }
            }
            // 흔들림을 줄인 사람에겐 둘러보기 · 기울이기도 약하게 (멀미)
            float calm = Mathf.Max(0.3f, SvSettings.ShakeScale);
            Zoom = zoom;
            Tilt = tilt;
            Yaw = yaw * calm;
            Roll = roll * calm;
            Speed = speed;
            FocusWeight = bestW;
            Focus = focus;
        }

        private static Pose Eval(Running r, float s)
        {
            var p = Pose.Rest;
            float L = r.Len, m = r.Mark;
            switch (r.Id)
            {
                case SvShot.RunStart:
                {
                    // 높은 곳(거의 바로 위)에서 넓게 보다가 플레이 각도로 내려앉는다
                    float k = 1f - S(s / L);
                    k *= k;
                    p.Zoom = 1f + 1.0f * k;
                    p.Tilt = -26f * k;
                    p.Yaw = -12f * k;
                    break;
                }
                case SvShot.LevelUp:
                {
                    float e = Env(s, L, 0.3f, 0.6f);
                    p.Zoom = 1f - 0.16f * e;
                    p.Tilt = 6f * e;
                    p.Roll = 2f * e * r.Side;
                    break;
                }
                case SvShot.Ultimate:
                {
                    // 기를 모으는 동안 낮게 다가가며 옆으로 돌고 → 터지는 순간 확 물러나며 제자리로
                    if (s < m)
                    {
                        float g = S(s / Mathf.Max(0.05f, m));
                        p.Zoom = 1f - 0.24f * g;
                        p.Tilt = 14f * g;
                        p.Yaw = 20f * g * r.Side;
                    }
                    else
                    {
                        float u = s - m, rest = Mathf.Max(0.2f, L - m);
                        float snap = S(u / 0.12f);
                        float fade = 1f - S((u - 0.12f) / (rest - 0.12f));
                        p.Zoom = Mathf.Lerp(0.76f, 1f + 0.2f * fade, snap);
                        p.Tilt = Mathf.Lerp(14f, -5f * fade, snap);
                        p.Yaw = 20f * r.Side * (1f - S(u / 0.5f));
                    }
                    break;
                }
                case SvShot.EliteKill:
                {
                    float e = Env(s, L, 0.08f, 0.6f);
                    p.Speed = s < 0.35f ? 0.25f : Mathf.Lerp(0.25f, 1f, S((s - 0.35f) / 0.4f));
                    p.FocusW = 0.4f * e;
                    p.Zoom = 1f - 0.15f * e;
                    p.Roll = 3f * e * r.Side;
                    break;
                }
                case SvShot.BossEntrance:
                {
                    // 컷신(SvCinematic)이 보스 자리로 옮겨 다가가는 위에, 낮은 각도 + 천천히 돌기를 더한다. 포효(mark)에 한 번 물러남
                    float e = Env(s, L, 0.8f, 0.6f);
                    p.Tilt = 16f * e;
                    p.Yaw = Mathf.Lerp(-24f, 10f, S(s / L)) * e;
                    if (m > 0f && s > m) p.Zoom = 1f + 0.12f * Env(s - m, 1.2f, 0.12f, 0.9f);
                    break;
                }
                case SvShot.BossTransform:
                {
                    float e = Env(s, L, 0.5f, 0.6f);
                    p.Roll = 5f * e * r.Side;
                    p.Zoom = 1f - 0.12f * e;
                    p.FocusW = 0.5f * e;
                    break;
                }
                case SvShot.BossKill:
                {
                    // 느린 화면으로 쓰러지는 보스를 비추고 → 퇴마사 쪽으로 돌아오며 둘레를 돌고 위로 오른다
                    float e = Env(s, L, 0.2f, 0.8f);
                    p.Speed = s < 1f ? 0.3f : Mathf.Lerp(0.3f, 1f, S((s - 1f) / 0.6f));
                    p.FocusW = 0.5f * (1f - S(s / 1.6f));
                    p.Yaw = 30f * S(s / 1.8f) * e * r.Side;
                    p.Tilt = 8f * e - 14f * S((s - 1f) / 1.6f) * e;
                    p.Zoom = 1f - 0.18f * e + 0.3f * S((s - 1f) / 1.6f) * e;
                    break;
                }
                case SvShot.Death:
                {
                    // 천천히 다가가며 바로 위에서 내려다보는 쪽으로 (끝난 모습으로 결과 화면 뒤에 머문다)
                    float k = S(s / 1.4f);
                    p.Speed = 0.3f;
                    p.Zoom = 1f - 0.28f * k;
                    p.Tilt = -20f * k;
                    p.Roll = 4f * k * r.Side;
                    break;
                }
                case SvShot.GateOpen:
                {
                    // 귀문 쪽으로 갔다 온다 — 화면이 떠나 있는 동안은 세상을 느리게 (그동안 맞지 않게)
                    float e = Env(s, L, 0.5f, 0.6f);
                    p.FocusW = e;
                    p.Zoom = 1f + 0.1f * e;
                    p.Speed = Mathf.Lerp(1f, 0.35f, e);
                    break;
                }
                case SvShot.Night:
                {
                    float e = Env(s, L, 1.0f, 1.6f);
                    p.Zoom = 1f + 0.22f * e;
                    p.Tilt = -6f * e;
                    break;
                }
            }
            return p;
        }

        // ---------- 개발용: 숫자키로 틀어 보기 · 끄고 켜기 ----------

        private static readonly KeyCode[] Keys =
        {
            KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6,
            KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9, KeyCode.Alpha0, KeyCode.Minus, KeyCode.Equals,
        };
        private static readonly string[] KeyNames = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=" };

        private Text _list;
        private CanvasGroup _listGroup;
        private float _listUntil;
        private bool _listPinned;

        public static SvCameraDirector Create()
        {
            StopAll();
            var go = new GameObject("CameraDirector", typeof(Canvas), typeof(CanvasScaler));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var d = go.AddComponent<SvCameraDirector>();
            var root = (RectTransform)go.transform;
            var bg = UiKit.Image("DevShots", root, new Color(0f, 0f, 0f, 0.72f));
            bg.raycastTarget = false;
            UiKit.Place(bg.rectTransform, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(470f, 560f));
            bg.rectTransform.pivot = new Vector2(1f, 0.5f);
            d._listGroup = bg.gameObject.AddComponent<CanvasGroup>();
            d._listGroup.alpha = 0f;
            d._listGroup.blocksRaycasts = false;
            d._list = UiKit.Text("List", bg.rectTransform, 21, TextAnchor.UpperLeft, outline: false);
            d._list.supportRichText = true;
            UiKit.Stretch(d._list.rectTransform, 18f);
            SvFonts.Apply(d._list);
            return d;
        }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            StopAll();
        }

        private void Update()
        {
            var game = SvGame.Instance;
            if (game == null || game.OnTitle) { _listGroup.alpha = 0f; return; }
            if (Input.GetKeyDown(KeyCode.BackQuote)) { _listPinned = !_listPinned; Refresh(); }
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            for (int i = 0; i < Keys.Length; i++)
            {
                if (!Input.GetKeyDown(Keys[i])) continue;
                // 레벨업 카드는 1·2·3으로 고른다 — 카드가 떠 있을 땐 손대지 않는다
                if (game.Hud != null && game.Hud.CardsShown) continue;
                if (shift) On[i] = !On[i];
                else Preview((SvShot)i);
                _listUntil = Time.unscaledTime + 3f;
                Refresh();
            }
            float goal = _listPinned || Time.unscaledTime < _listUntil || game.Paused ? 1f : 0f;
            _listGroup.alpha = Mathf.MoveTowards(_listGroup.alpha, goal, Time.unscaledDeltaTime * 6f);
            if (goal > 0f && Time.frameCount % 10 == 0) Refresh();
        }

        /// <summary>틀어 보기: 실제 상황이 없어도 그 연출을 카메라만 돌려 본다.</summary>
        public static void Preview(SvShot id)
        {
            var hero = SvPlayer.Instance;
            Vector2 at = hero != null ? hero.Position : Vector2.zero;
            Vector2 ahead = at + (hero != null ? hero.Facing : Vector2.right) * 6f;
            var near = Nearest(at, out var nearT);
            switch (id)
            {
                case SvShot.Ultimate: Play(id, mark: 0.55f, force: true); break;
                case SvShot.EliteKill: Play(id, near ?? ahead, nearT, force: true); break;
                case SvShot.BossEntrance: Play(id, ahead, mark: 1.8f, force: true); break;
                case SvShot.BossTransform: Play(id, near ?? ahead, nearT, mark: 1.8f, force: true); break;
                case SvShot.BossKill: Play(id, near ?? ahead, nearT, force: true); break;
                case SvShot.Death:
                    Play(id, force: true);
                    // 미리 보기는 1.6초 뒤 풀어 준다
                    foreach (var r in Shots) if (r.Id == SvShot.Death) r.Hold = false;
                    break;
                case SvShot.GateOpen:
                {
                    Vector2 g = ahead + (hero != null ? hero.Facing : Vector2.right) * 10f;
                    float best = float.MaxValue;
                    foreach (var p in SvGates.All) { float d = (p - at).sqrMagnitude; if (d < best) { best = d; g = p; } }
                    Play(id, g, force: true);
                    break;
                }
                case SvShot.LeapTilt:
                case SvShot.LookAhead:
                    On[(int)id] = !On[(int)id]; // 늘 도는 연출은 틀어 보기 = 끄고 켜기
                    break;
                default: Play(id, force: true); break;
            }
        }

        private static Vector2? Nearest(Vector2 at, out Transform t)
        {
            t = null;
            Vector2? best = null;
            float bd = float.MaxValue;
            foreach (var e in SvEnemy.Active)
            {
                if (e == null || e.IsGate) continue;
                float d = (e.Position - at).sqrMagnitude;
                if (d < bd) { bd = d; best = e.Position; t = e.transform; }
            }
            return best;
        }

        private readonly StringBuilder _sb = new StringBuilder();

        private void Refresh()
        {
            _sb.Clear();
            _sb.Append("<b>카메라 연출 (개발용)</b>\n<size=16><color=#b8ad98>숫자 = 틀어 보기 · Shift+숫자 = 끄고 켜기 · ` = 늘 보기</color></size>\n\n");
            for (int i = 0; i < Names.Length; i++)
            {
                bool playing = Playing((SvShot)i);
                _sb.Append(On[i] ? "<color=#9fe8c8>●</color> " : "<color=#6b6358>○</color> ");
                _sb.Append("<color=#ffd77a>").Append(KeyNames[i]).Append("</color>  ");
                _sb.Append(On[i] ? (playing ? "<color=#ffffff><b>" : "<color=#e8e2d6>") : "<color=#7d7569>");
                _sb.Append(Names[i]);
                _sb.Append(On[i] && playing ? "</b></color>\n" : "</color>\n");
            }
            _list.text = _sb.ToString();
        }
    }
}
