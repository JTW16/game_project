using System.Collections;
using UnityEngine;

namespace ParryRL.Survivor
{
    /// <summary>
    /// 사흉수 (큰 귀문의 귀문지기 · 중간 보스, 6S15) — 저마다의 기술 둘 + 패링되는 근접 공격(<see cref="SvEliteAttack"/>).
    /// 근접 공격만 패링되고, 기술은 바닥 경고(SvWarn, 보이는 테두리 = 맞는 테두리)를 보고 피한다. 수치는 모두 가안.
    ///   도올: 외고집 돌진(길 경고 세 번, 매번 다시 겨눔) · 꼬리 내리찍기(쫓아오는 원 세 번)
    ///   혼돈: 혼돈의 소용돌이(빨아들이다 안쪽 원이 터짐) · 춤추는 혼돈(빙글 도는 넋 구슬)
    ///   궁기: 하늘 덮치기(날아올라 쫓아오는 원 → 내리꽂힘) · 날개 돌풍(바람 칼 부채 세 번 + 밀어내는 바람)
    ///   도철: 들이켜기(앞의 몹과 퇴마사를 빨아들이다 콱 묾) · 뼈 토하기(먹은 만큼 뼛조각이 늘어남)
    /// </summary>
    [RequireComponent(typeof(SvEnemy))]
    public class SvSahyung : MonoBehaviour
    {
        /// <summary>지금 살아 있는 사흉수 (HUD 체력 막대).</summary>
        public static SvSahyung Current { get; private set; }

        public static string NameOf(SvEnemyKind k) => k switch
        {
            SvEnemyKind.Doool => "도올", SvEnemyKind.Hondon => "혼돈", SvEnemyKind.Gunggi => "궁기", _ => "도철",
        };

        [SerializeField] private Vector2 specialGap = new(3.6f, 5.2f);
        [SerializeField] private float specialRange = 13f;

        public SvEnemy Enemy => _e;
        /// <summary>뼈대가 읽는 동작 이름 · 칸 · 시작 시각 (빈 이름 = 걷기·쉬기).</summary>
        public string Clip { get; private set; } = "";
        public int ClipIdx { get; private set; }
        public float ClipT => Time.time - _clipAt;
        /// <summary>궁기가 날아오른 높이 (그림만 뜬다).</summary>
        public float Lift { get; private set; }
        /// <summary>지금 쓰는 기술 (없으면 빈 이름) · 지금까지 쓴 기술 수 — 테스트·캡처용.</summary>
        public string Pattern { get; private set; } = "";
        public int PatternCount { get; private set; }
        /// <summary>도철이 삼킨 몹 수 (뼈 토하기에서 쓴다).</summary>
        public int Eaten { get; private set; }
        /// <summary>찍기 · 시험: 스스로 기술을 쓰지 않는다 (<see cref="Begin"/>으로만).</summary>
        public bool Manual { get; set; }

        private SvEnemy _e;
        private SvEliteAttack _melee;
        private SvWarn _warn;
        private float _clipAt, _nextSpecial;
        private int _turn;
        private Coroutine _run;
        private Vector2 _dir = Vector2.right;

        private void Awake()
        {
            _e = GetComponent<SvEnemy>();
            _melee = GetComponent<SvEliteAttack>();
            _warn = SvWarn.Create(transform);
        }

        private void Start() => ConfigureMelee();

        private void ConfigureMelee()
        {
            if (_melee == null) return;
            // 근접 (패링 가능): 범위 · 준비 · 반지름 · 각 · 피해 · 패링 기절 · 간격 — 가안
            switch (_e.Kind)
            {
                case SvEnemyKind.Doool: _melee.Configure(4.8f, 1.0f, 4.2f, 100f, 30, 2.4f, new Vector2(2.4f, 3.6f)); break;   // 엄니 들이받기
                case SvEnemyKind.Hondon: _melee.Configure(5f, 1.1f, 4.5f, 140f, 28, 2.4f, new Vector2(2.6f, 3.8f)); break;  // 몸통 덮치기
                case SvEnemyKind.Gunggi: _melee.Configure(4.6f, 0.9f, 4.1f, 120f, 30, 2.2f, new Vector2(2.2f, 3.4f)); break; // 앞발 할퀴기
                default: _melee.Configure(4.8f, 1.0f, 4.4f, 90f, 34, 2.4f, new Vector2(2.4f, 3.6f)); break;                  // 물어뜯기
            }
        }

        public void ResetState()
        {
            Stop();
            Manual = false;
            Eaten = 0;
            PatternCount = 0;
            _turn = Random.Range(0, 2);
            _nextSpecial = Time.time + 2.4f;
            Current = this;
        }

        /// <summary>기절(패링 · 묶기)하면 하던 기술을 멈춘다.</summary>
        public void Interrupt()
        {
            if (_run == null) return;
            Stop();
            _nextSpecial = Time.time + specialGap.x;
        }

        private void Stop()
        {
            if (_run != null) StopCoroutine(_run);
            _run = null;
            Pattern = "";
            Lift = 0f;
            if (_e != null)
            {
                ClearPose();
                _e.ForcedVelocity = null;
                _e.Holding = false;
                _e.Invulnerable = false;
                _e.Art.Height = 0f;
            }
            if (_melee != null) _melee.Blocked = false;
            _warn?.Hide(false);
            SetClip("");
        }

        private void OnDisable()
        {
            Stop();
            if (Current == this) Current = null;
        }

        private bool _posing;

        /// <summary>특기 동작 그림 (그림 4장씩 — 동작 이름 · 단계 · 지난 시간으로 고른다). 근접 공격 자세는 SvEliteAttack이 맡는다.</summary>
        private void Pose()
        {
            var art = _e.MobArt;
            Sprite[] a = art?.skillA, b = art?.skillB;
            float t = ClipT;
            bool alt(float fps) => (int)(t * fps) % 2 == 0;
            int f = Clip switch
            {
                "charge" => ClipIdx == 0 ? 0 : ClipIdx == 1 ? (alt(9f) ? 1 : 2) : 3,
                "tail" => ClipIdx == 0 ? (t < 0.3f ? 0 : 1) : (t < 0.25f ? 2 : 3),
                "vortex" => ClipIdx == 0 ? (t < 0.3f ? 0 : alt(8f) ? 1 : 2) : 3,
                "dance" => ClipIdx == 0 ? (alt(3.5f) ? 0 : 1) : (t < 0.2f ? 2 : 3),
                "dive" => ClipIdx == 0 ? (t < 0.25f ? 0 : 1) : ClipIdx,
                "gale" => ClipIdx == 0 ? 0 : ClipIdx == 1 ? (t < 0.08f ? 1 : 2) : 3,
                "devour" => ClipIdx == 0 ? (t < 0.3f ? 0 : 1) : (t < 0.25f ? 2 : 3),
                "spit" => ClipIdx == 0 ? 0 : ClipIdx == 1 ? (t < 0.08f ? 1 : 2) : 3,
                _ => -1,
            };
            var set = Clip is "charge" or "vortex" or "dive" or "devour" ? a : b;
            if (f >= 0 && SurvivorArt.Ok(set))
            {
                _e.PoseOverride = set[Mathf.Min(f, set.Length - 1)];
                _posing = true;
            }
            else if (_posing)
            {
                if (Clip != "attack") _e.PoseOverride = null;
                _posing = false;
            }
        }

        private void ClearPose()
        {
            if (_posing) _e.PoseOverride = null;
            _posing = false;
        }

        private void SetClip(string clip, int idx = 0)
        {
            if (clip == Clip && idx == ClipIdx) return;
            Clip = clip;
            ClipIdx = idx;
            _clipAt = Time.time;
        }

        /// <summary>테스트 · 캡처: 기술 하나를 바로 쓴다 (0 = 첫째, 1 = 둘째).</summary>
        public void Begin(int which)
        {
            Stop();
            _melee?.Cancel();
            _run = StartCoroutine(Wrap(which));
        }

        private void Update()
        {
            var player = SvPlayer.Instance;
            if (_e.Hp <= 0) return;
            Pose();
            if (_run == null)
            {
                // 근접 공격 자세 (준비 0 · 빨간 경고 1 · 내지름 2~4 · 회복 5)
                float since = Time.time - _melee.LastStrikeAt;
                if (_melee.WindingUp) SetClip("attack", _melee.CueRed ? 1 : 0);
                else if (since < 0.62f) SetClip("attack", since < 0.06f ? 2 : since < 0.14f ? 3 : since < 0.34f ? 4 : 5);
                else SetClip("");
                if (player == null || player.Dead || _e.Stunned || _melee.Busy) return;
                if (Manual || Time.time < _nextSpecial || (player.Position - _e.Position).magnitude > specialRange) return;
                _run = StartCoroutine(Wrap(_turn++ % 2));
            }
        }

        private IEnumerator Wrap(int which)
        {
            _melee.Blocked = true;
            _e.Holding = true;
            PatternCount++;
            IEnumerator body = (_e.Kind, which) switch
            {
                (SvEnemyKind.Doool, 0) => DooolCharge(),
                (SvEnemyKind.Doool, _) => DooolTail(),
                (SvEnemyKind.Hondon, 0) => HondonVortex(),
                (SvEnemyKind.Hondon, _) => HondonDance(),
                (SvEnemyKind.Gunggi, 0) => GunggiDive(),
                (SvEnemyKind.Gunggi, _) => GunggiGale(),
                (_, 0) => DocheolDevour(),
                _ => DocheolSpit(),
            };
            yield return body;
            _run = null;
            Pattern = "";
            _e.Holding = false;
            _e.ForcedVelocity = null;
            _melee.Blocked = false;
            SetClip("");
            ClearPose();
            _nextSpecial = Time.time + Random.Range(specialGap.x, specialGap.y);
        }

        // ---------- 공통 ----------

        private static SvPlayer P => SvPlayer.Instance;
        private Vector2 ToPlayer() { var p = P; Vector2 d = p != null ? p.Position - _e.Position : Vector2.right; return d.sqrMagnitude > 0.001f ? d.normalized : _dir; }
        private void Face(Vector2 d) { if (Mathf.Abs(d.x) > 0.05f) _e.Art.FacingLeft = d.x < 0f; }

        private IEnumerator Wait(float s)
        {
            float end = Time.time + s;
            while (Time.time < end) yield return null;
        }

        /// <summary>특기 원 판정 — 닿았으면 true (패링으로 받아쳐도 닿은 것으로 친다, 그때 피해는 없다).</summary>
        public static bool HitCircle(Vector2 at, float r, int dmg, SvEnemy source = null)
        {
            var p = P;
            if (p == null || p.Dead || p.Invulnerable) return false;
            if ((p.Position - at).magnitude > r + p.HurtRadius) return false;
            if (!p.TryParrySpecial(source)) p.TakeDamage(dmg);
            return true;
        }

        // ---------- 도올 ----------

        /// <summary>외고집 돌진: 길 경고 → 곧장 들이받기, 멈추면 다시 겨눠 세 번. 도올은 꺾이지 않는다.</summary>
        private IEnumerator DooolCharge()
        {
            Pattern = "charge";
            const float speed = 15f, len = 13f, width = 2.6f;
            for (int k = 0; k < 3; k++)
            {
                _dir = ToPlayer();
                Face(_dir);
                float windup = k == 0 ? 1.0f : 0.6f, t0 = Time.time;
                SetClip("charge", 0);
                SvSahyungVfx.ChargeAim(_e, _dir, k);
                while (Time.time - t0 < windup)
                {
                    float t = (Time.time - t0) / windup;
                    if (t < 0.55f) { _dir = Vector2.Lerp(_dir, ToPlayer(), Time.deltaTime * 6f).normalized; Face(_dir); }
                    _warn.Show(SvWarnShape.Lane, _e.Position, _dir, len, 0f, width, t, t > 0.7f, 1);
                    SvSahyungVfx.ChargeWindup(_e, _dir, t, Time.deltaTime);
                    yield return null;
                }
                _warn.Hide(true);
                SetClip("charge", 1);
                SvSahyungVfx.ChargeStart(_e, _dir);
                Sfx.Play(SfxId.BossSlam, 0.7f);
                bool hit = false;
                float run = len / speed, r0 = Time.time;
                Vector2 start = _e.Position;
                while (Time.time - r0 < run && (_e.Position - start).magnitude < len && SvBounds.Inside(_e.Position + _dir, 1f))
                {
                    _e.ForcedVelocity = _dir * speed;
                    if (!hit) hit = HitCircle(_e.Position + _dir * 0.6f, _e.Radius * 0.9f, 28, _e);
                    SvSahyungVfx.Charging(_e, _dir, Time.deltaTime);
                    yield return null;
                }
                _e.ForcedVelocity = Vector2.zero;
                SetClip("charge", 2);
                SvSahyungVfx.ChargeEnd(_e, _dir);
                yield return Wait(k == 2 ? 0.7f : 0.22f);
            }
            _e.ForcedVelocity = null;
        }

        /// <summary>꼬리 내리찍기: 가시 꼬리가 퇴마사를 쫓아 세 번 땅을 찍는다.</summary>
        private IEnumerator DooolTail()
        {
            Pattern = "tail";
            const float r = 2.5f;
            for (int k = 0; k < 3; k++)
            {
                var p = P;
                Vector2 at = p != null ? p.Position : _e.Position + _dir * 4f;
                float windup = k == 0 ? 0.9f : 0.6f, t0 = Time.time;
                SetClip("tail", 0);
                Face(at - _e.Position);
                while (Time.time - t0 < windup)
                {
                    float t = (Time.time - t0) / windup;
                    // 앞 절반은 쫓아오다 멈춘다 (멈춘 뒤엔 피할 수 있게)
                    if (t < 0.5f && P != null) at = Vector2.MoveTowards(at, P.Position, Time.deltaTime * 6f);
                    _warn.Show(SvWarnShape.Circle, at, Vector2.right, r, 360f, 0f, t, t > 0.72f, 1);
                    SvSahyungVfx.TailWindup(_e, at, r, t, Time.deltaTime);
                    yield return null;
                }
                _warn.Hide(true);
                SetClip("tail", 1);
                HitCircle(at, r, 26, _e);
                SvSahyungVfx.TailSlam(_e, at, r);
                Sfx.Play(SfxId.BossSlam, 0.8f);
                yield return Wait(0.18f);
            }
            yield return Wait(0.5f);
        }

        // ---------- 혼돈 ----------

        /// <summary>혼돈의 소용돌이: 둘레를 빨아들이다(걸어서 버틸 수 있는 세기) 안쪽 원이 터진다.</summary>
        private IEnumerator HondonVortex()
        {
            Pattern = "vortex";
            const float pullR = 10f, pull = 3f, r = 3.4f, time = 2.4f;
            SetClip("vortex", 0);
            float t0 = Time.time;
            while (Time.time - t0 < time)
            {
                float t = (Time.time - t0) / time;
                Vector2 c = _e.Position;
                _warn.Show(SvWarnShape.Circle, c, Vector2.right, r, 360f, 0f, t, t > 0.8f, 1);
                var p = P;
                if (p != null && !p.Dead)
                {
                    Vector2 to = c - p.Position;
                    float d = to.magnitude;
                    if (d < pullR && d > 0.3f) p.Pull(to / d * pull * Mathf.Lerp(0.6f, 1.15f, t) * Mathf.Clamp01(1.3f - d / pullR));
                }
                SvSahyungVfx.Vortex(_e, pullR, r, t, Time.deltaTime);
                yield return null;
            }
            _warn.Hide(true);
            SetClip("vortex", 1);
            HitCircle(_e.Position, r, 32, _e);
            SvSahyungVfx.VortexBurst(_e, r);
            Sfx.Play(SfxId.BossSlam, 0.9f);
            yield return Wait(0.8f);
        }

        /// <summary>춤추는 혼돈: 제자리에서 빙글 돌며 넋 구슬을 나선으로 흩뿌린다 (세 겹).</summary>
        private IEnumerator HondonDance()
        {
            Pattern = "dance";
            SetClip("dance", 0);
            float t0 = Time.time;
            while (Time.time - t0 < 0.7f) { SvSahyungVfx.DanceWindup(_e, (Time.time - t0) / 0.7f, Time.deltaTime); yield return null; }
            float aim = SvGeom.AngleOf(ToPlayer());
            for (int w = 0; w < 3; w++)
            {
                SetClip("dance", 1 + w % 2);
                const int n = 12;
                float off = aim + w * 15f;
                for (int i = 0; i < n; i++) SvEnemyShot.Fire(_e.Position, SvGeom.FromAngle(off + 360f / n * i), 5.5f, 13f, 14, SvShotStyle.Chaos);
                SvSahyungVfx.DanceBurst(_e, off);
                Sfx.Play(SfxId.HeavyCue, 0.5f);
                yield return Wait(0.55f);
            }
            yield return Wait(0.4f);
        }

        // ---------- 궁기 ----------

        /// <summary>하늘 덮치기: 날아올라 퇴마사를 쫓는 원 → 멈춘 원으로 내리꽂힌다. 공중에선 맞지 않는다.</summary>
        private IEnumerator GunggiDive()
        {
            Pattern = "dive";
            const float r = 3.3f, top = 6.5f;
            SetClip("dive", 0);
            SvSahyungVfx.Takeoff(_e);
            float t0 = Time.time;
            while (Time.time - t0 < 0.5f)
            {
                Lift = top * Mathf.SmoothStep(0f, 1f, (Time.time - t0) / 0.5f);
                _e.Art.Height = Lift;
                yield return null;
            }
            _e.Invulnerable = true;
            var p = P;
            Vector2 at = p != null ? p.Position : _e.Position;
            const float track = 1.3f, lockT = 0.45f;
            t0 = Time.time;
            SetClip("dive", 1);
            while (Time.time - t0 < track + lockT)
            {
                float el = Time.time - t0, t = el / (track + lockT);
                if (el < track && P != null) at = Vector2.MoveTowards(at, P.Position, Time.deltaTime * 7.5f);
                // 몸은 원 위로 날아간다 (그림자가 원으로 미끄러져 들어감)
                Vector2 to = at - _e.Position;
                _e.ForcedVelocity = to * 4f;
                Face(to);
                Lift = top + 0.3f * Mathf.Sin(el * 9f);
                _e.Art.Height = Lift;
                _warn.Show(SvWarnShape.Circle, at, Vector2.right, r, 360f, 0f, t, el > track, 1);
                SvSahyungVfx.Soaring(_e, at, r, t, Time.deltaTime);
                yield return null;
            }
            SetClip("dive", 2);
            float f0 = Time.time, from = Lift;
            while (Time.time - f0 < 0.12f)
            {
                _e.ForcedVelocity = (at - _e.Position) / 0.1f;
                Lift = Mathf.Lerp(from, 0f, (Time.time - f0) / 0.12f);
                _e.Art.Height = Lift;
                yield return null;
            }
            Lift = 0f;
            _e.Art.Height = 0f;
            _e.ForcedVelocity = Vector2.zero;
            _e.Invulnerable = false;
            _warn.Hide(true);
            SetClip("dive", 3);
            HitCircle(at, r, 34, _e);
            SvSahyungVfx.DiveImpact(_e, at, r);
            Sfx.Play(SfxId.BossLand, 0.9f);
            yield return Wait(0.8f);
            _e.ForcedVelocity = null;
        }

        /// <summary>날개 돌풍: 날개를 펴 바람 칼을 부채꼴로 세 번, 그동안 바람이 퇴마사를 밀어낸다.</summary>
        private IEnumerator GunggiGale()
        {
            Pattern = "gale";
            SetClip("gale", 0);
            _dir = ToPlayer();
            Face(_dir);
            float t0 = Time.time;
            while (Time.time - t0 < 0.7f) { SvSahyungVfx.GaleWindup(_e, _dir, (Time.time - t0) / 0.7f, Time.deltaTime); yield return null; }
            for (int w = 0; w < 3; w++)
            {
                SetClip("gale", 1);
                _dir = ToPlayer();
                Face(_dir);
                float aim = SvGeom.AngleOf(_dir) + (w == 1 ? 7f : -7f) * (w > 0 ? 1f : 0f);
                for (int i = 0; i < 5; i++) SvEnemyShot.Fire(_e.Position + _dir * 1.2f, SvGeom.FromAngle(aim + (i - 2) * 12f), 9f, 14f, 16, SvShotStyle.Wind);
                SvSahyungVfx.GaleFlap(_e, _dir);
                Sfx.Play(SfxId.HeavyCue, 0.5f);
                float g0 = Time.time;
                while (Time.time - g0 < 0.42f)
                {
                    // 날갯짓 바람: 가까울수록 세게 밀려난다 (걸어서 버틸 수 있음)
                    var p = P;
                    if (p != null) { Vector2 d = p.Position - _e.Position; float m = d.magnitude; if (m < 9f && m > 0.1f) p.Pull(d / m * 2.6f * (1f - m / 9f)); }
                    if (Time.time - g0 > 0.2f) SetClip("gale", 2);
                    yield return null;
                }
            }
            yield return Wait(0.4f);
        }

        // ---------- 도철 ----------

        /// <summary>들이켜기: 아가리 앞의 몹을 삼키고 퇴마사를 끌어당기다, 경고한 부채꼴을 콱 문다.</summary>
        private IEnumerator DocheolDevour()
        {
            Pattern = "devour";
            const float time = 2.6f, pullR = 10f, pullAng = 80f, r = 3.8f, ang = 100f;
            _dir = ToPlayer();
            Face(_dir);
            SetClip("devour", 0);
            float t0 = Time.time;
            while (Time.time - t0 < time)
            {
                float t = (Time.time - t0) / time;
                Vector2 c = _e.Position;
                _warn.Show(SvWarnShape.Sector, c, _dir, r, ang, 0f, t, t > 0.82f, 1);
                var p = P;
                if (p != null && !p.Dead)
                {
                    Vector2 to = c - p.Position;
                    float d = to.magnitude;
                    if (d < pullR && d > 0.5f && Vector2.Angle(-to, _dir) < pullAng * 0.5f + 10f) p.Pull(to / d * 3.1f * Mathf.Clamp01(1.25f - d / pullR));
                }
                // 앞의 잡몹도 빨려 들어가 삼켜진다 (먹은 만큼 뼈 토하기가 늘어남)
                for (int i = SvEnemy.Active.Count - 1; i >= 0; i--)
                {
                    var m = SvEnemy.Active[i];
                    if (m == _e || m.IsBig || m.IsGate) continue;
                    Vector2 to = c - m.Position;
                    float d = to.magnitude;
                    if (d > pullR || Vector2.Angle(-to, _dir) > pullAng * 0.5f) continue;
                    // 몸 충돌체에 막혀 가운데까지 못 오니 아가리(몸 앞) 쪽으로 끌고, 거기 닿으면 삼킨다 (2026-12-15: 발밑에서 멈춰 안 삼켜지던 것)
                    Vector2 mouth = c + _dir * _e.Radius;
                    Vector2 toMouth = mouth - m.Position;
                    if (toMouth.magnitude < 1.3f || d < _e.Radius + 1.4f) { SvSahyungVfx.Gulp(_e, m.Position); m.Despawn(); Eaten++; continue; }
                    m.transform.position = (Vector3)(m.Position + toMouth.normalized * Mathf.Min(toMouth.magnitude, 7f * Time.deltaTime));
                    m.GetComponent<Rigidbody2D>().position = m.transform.position;
                }
                SvSahyungVfx.Devour(_e, _dir, pullR, pullAng, t, Time.deltaTime);
                yield return null;
            }
            _warn.Hide(true);
            SetClip("devour", 1);
            if (HitCircleSector(_e.Position, _dir, r, ang, 40, _e)) { }
            SvSahyungVfx.Chomp(_e, _dir, r, ang);
            Sfx.Play(SfxId.BossSlam, 1f);
            yield return Wait(0.8f);
        }

        public static bool HitCircleSector(Vector2 from, Vector2 dir, float r, float ang, int dmg, SvEnemy source = null)
        {
            var p = P;
            if (p == null || p.Dead || p.Invulnerable) return false;
            if (!SvGeom.CircleHitsSector(p.Position, p.HurtRadius, from, dir, r, ang)) return false;
            if (!p.TryParrySpecial(source)) p.TakeDamage(dmg);
            return true;
        }

        /// <summary>뼈 토하기: 삼킨 것을 뼛조각으로 게워 낸다 (두 번, 먹은 만큼 많이).</summary>
        private IEnumerator DocheolSpit()
        {
            Pattern = "spit";
            _dir = ToPlayer();
            Face(_dir);
            SetClip("spit", 0);
            float t0 = Time.time;
            while (Time.time - t0 < 0.65f) { SvSahyungVfx.SpitWindup(_e, _dir, (Time.time - t0) / 0.65f, Time.deltaTime); yield return null; }
            int n = 7 + Mathf.Min(Eaten, 8);
            for (int w = 0; w < 2; w++)
            {
                SetClip("spit", 1);
                _dir = ToPlayer();
                Face(_dir);
                float aim = SvGeom.AngleOf(_dir);
                Vector2 mouth = _e.Position + _dir * 1.4f;
                for (int i = 0; i < n; i++) SvEnemyShot.Fire(mouth, SvGeom.FromAngle(aim + Mathf.Lerp(-36f, 36f, i / (n - 1f)) + Random.Range(-3f, 3f)), Random.Range(7.5f, 9.5f), 13f, 14, SvShotStyle.Bone);
                SvSahyungVfx.SpitBurst(_e, _dir, n);
                Sfx.Play(SfxId.HeavyCue, 0.6f);
                yield return Wait(0.3f);
                SetClip("spit", 2);
                yield return Wait(0.35f);
            }
            Eaten = 0;
            yield return Wait(0.3f);
        }
    }
}
