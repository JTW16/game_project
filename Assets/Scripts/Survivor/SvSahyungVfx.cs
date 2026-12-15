using UnityEngine;

namespace ParryRL.Survivor
{
    /// <summary>
    /// 사흉수의 이펙트 (판정·피해는 <see cref="SvSahyung"/>). 짐승마다 제 빛깔: 도올 = 묵은 황토 · 혼돈 = 뒤엉킨 보라 ·
    /// 궁기 = 폭풍의 푸른 잿빛 · 도철 = 청동 녹빛. 빨강은 바닥 경고에만 (설계서 5장). 수치는 모두 가안.
    /// </summary>
    public static class SvSahyungVfx
    {
        private static Color Hdr(Color c, float k, float a = 1f) => SvSkillVfx.Hdr(c.r, c.g, c.b, k, a);
        private static Color Core(SvEnemy e) => Hdr(Color.Lerp(Color.white, SvEnemy.SahyungColors(e.Kind).light, 0.35f), 1.6f);
        private static Color Edge(SvEnemy e) => Hdr(SvEnemy.SahyungColors(e.Kind).dark, 1.6f);
        private static Color Light(SvEnemy e) => SvEnemy.SahyungColors(e.Kind).light;
        private static Color Dark(SvEnemy e) => SvEnemy.SahyungColors(e.Kind).dark;
        private static Color InkOf(SvEnemy e) { var d = Dark(e); return new Color(d.r * 0.35f, d.g * 0.35f, d.b * 0.35f, 0.9f); }
        private static readonly Color Dust = new(0.82f, 0.74f, 0.66f, 0.65f);
        private static Vector3 Flat(Vector2 d) => new(d.x, d.y, 0f);
        /// <summary>
        /// 그림 위 자리 (몸 높이 배율, 오른쪽을 볼 때 기준 — base 그림에서 잰 값). 동작 그림마다 조금씩 다르지만 이펙트 출발점으로 충분하다.
        /// head = 아가리(혼돈은 몸 한가운데) · tail = 꼬리 끝 · wingN/wingF = 날개 끝 · eye = 빛나는 눈.
        /// </summary>
        public static Vector3 Part(SvEnemy e, string part)
        {
            Vector2 o = (e.Kind, part) switch
            {
                (SvEnemyKind.Doool, "head") => new(0.42f, 0.6f),
                (SvEnemyKind.Doool, "eye") => new(0.4f, 0.7f),
                (SvEnemyKind.Doool, "tail") => new(-0.02f, 0.9f),
                (SvEnemyKind.Hondon, "head" or "eye") => new(0.05f, 0.52f),
                (SvEnemyKind.Hondon, "wingN") => new(-0.65f, 0.95f),
                (SvEnemyKind.Hondon, "wingF") => new(0.62f, 0.95f),
                (SvEnemyKind.Gunggi, "head") => new(0.44f, 0.58f),
                (SvEnemyKind.Gunggi, "eye") => new(0.4f, 0.7f),
                (SvEnemyKind.Gunggi, "wingN") => new(-0.45f, 0.92f),
                (SvEnemyKind.Gunggi, "wingF") => new(0.22f, 0.95f),
                (SvEnemyKind.Gunggi, "tail") => new(-0.62f, 0.35f),
                (SvEnemyKind.Docheol, "head") => new(0.46f, 0.64f),
                (SvEnemyKind.Docheol, "eye") => new(0.2f, 0.47f),
                (SvEnemyKind.Docheol, "tail") => new(-0.6f, 0.4f),
                _ => new(0.3f, 0.6f),
            };
            float h = e.MobArt != null ? e.MobArt.height : 3.4f, face = e.Art != null && e.Art.FacingLeft ? -1f : 1f;
            float lift = e.Sahyung != null ? e.Sahyung.Lift : 0f;
            return SvVfx.P(e.Position + new Vector2(o.x * h * face, 0f), o.y * h + lift);
        }

        private static Vector3 Head(SvEnemy e, float t = 0.7f) => Part(e, "head");
        private static void Shock(Vector3 at, float r, float k, float t) { if (SvPost.Instance != null) SvPost.Instance.AddShock(at, r, k, t); }

        // ---------- 근접 (패링 가능) ----------

        /// <summary>준비: 짐승 빛이 머리(아가리 · 엄니)로 빨려 든다.</summary>
        public static void MeleeWindup(SvEnemy e, Vector2 dir, float t, bool hot, float dt)
        {
            if (!SvVfx.Ready) return;
            Vector3 head = Head(e);
            int n = Mathf.RoundToInt(dt * (hot ? 90f : 40f + 50f * t) + Random.value * 0.6f);
            for (int i = 0; i < n; i++)
            {
                float life = Random.Range(0.18f, 0.32f);
                Vector3 a = head + SvView.Rotation * (Vector3)(Random.insideUnitCircle.normalized * Random.Range(0.8f, 2f));
                SvVfx.Emit(i % 3 == 0 ? SvP.Spark : SvP.Ember, a, (head - a) / life, i % 3 == 0 ? 0.32f : Random.Range(0.14f, 0.26f), life, i % 2 == 0 ? Light(e) : Color.Lerp(Light(e), Color.white, 0.5f));
            }
            if (Random.value < dt * 20f) SvVfx.Emit(SvP.Smoke, SvVfx.P(e.Position + Random.insideUnitCircle * 1.4f, 0.1f), SvView.Up * Random.Range(0.6f, 1.4f), Random.Range(0.8f, 1.3f), 0.7f, InkOf(e));
            if (Random.value < dt * 14f) SvVfx.Emit(SvP.Stone, SvVfx.P(e.Position + Random.insideUnitCircle * 1.6f, 0.05f), SvView.Up * Random.Range(1.2f, 3f), 0.26f, 0.8f, Color.white);
            if (hot && Random.value < dt * 24f) SvVfx.Emit(SvP.Fork, head, Vector3.zero, Random.Range(0.8f, 1.3f), 0.12f, Color.Lerp(Light(e), Color.white, 0.6f));
        }

        /// <summary>근접 내지름: 짐승마다 다른 자국 — 도올 엄니 · 혼돈 몸통 · 궁기 발톱 · 도철 이빨.</summary>
        public static void Strike(SvEnemy e, Vector2 from, Vector2 dir, float r, float angle)
        {
            if (!SvVfx.Ready) return;
            float ang = SvGeom.AngleOf(dir), face = dir.x < 0f ? -1f : 1f;
            Vector2 mid = from + dir * r * 0.55f;
            var q = SvVfx.P(mid, 1.1f);
            Color core = Core(e), edge = Edge(e);
            SvVfx.Shape(3, SvVfx.P(mid, 0.8f), SvView.Rotation, Vector2.one * 1.4f, Vector2.one * 6f, 0.18f, Hdr(Color.white, 2.2f, 0f), edge, SvOrder.Overhead + 9, p => { p.Cut1 = 0.75f; p.Ink = 0f; });
            switch (e.Kind)
            {
                case SvEnemyKind.Doool:
                {
                    // 가안: 아래 간격·폭·수명·세기는 엄니 두 개가 부채꼴 빛에 묻히지 않도록 조절한다.
                    Vector2 side = new(-dir.y, dir.x);
                    Color bone = Color.Lerp(Light(e), Color.white, 0.45f);
                    Color tusk = Hdr(bone, 1.55f), earth = Hdr(Light(e), 1.45f), rockEdge = Hdr(Dark(e), 1.25f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector2 root = from + side * (s * r * 0.24f);
                        Vector2 tip = root + dir * r * 0.9f;
                        SvVfx.Shape(5, SvVfx.P(root + dir * r * 0.55f, 0.9f), SvView.Rotation * Quaternion.Euler(0f, 0f, ang - s * 16f),
                            new Vector2(r * 1.05f, s * r * 0.4f), new Vector2(r * 1.55f, s * r * 0.62f), 0.3f, tusk, rockEdge, SvOrder.Overhead + 10,
                            p => { p.Ink = 1f; p.Reveal0 = 0.1f; p.Reveal1 = 2.2f; p.Cut0 = -0.05f; p.Cut1 = 0.65f; p.Pop = 0.6f; });
                        SvSkillVfx.BrushLine(root + dir * r * 0.55f, ang, new Vector2(r, 0.65f), new Vector2(r * 1.1f, 0.5f), 1.6f, InkOf(e), InkOf(e),
                            p => { p.Ink = 1f; p.Pop = 0f; p.Cut1 = 0.65f; p.FadeFrom = 0.3f; });
                        SvVfx.Erupt(tip, new Vector2(0.45f, 0.5f), new Vector2(0.9f, 1.9f), 0.36f, earth, rockEdge,
                            p => { p.Ink = 1f; p.Cut0 = -0.08f; p.Cut1 = 0.7f; p.Pop = 1f; }, SvOrder.Overhead + 6);
                        SvVfx.Burst(SvP.Stone, SvVfx.P(tip, 0.3f), 7, 6f, 6f, 0.42f, 0.65f, bone, dir + side * (s * 0.5f), 65f);
                    }
                    break;
                }
                case SvEnemyKind.Gunggi:
                    // 세 갈래 발톱이 두 번 엇갈린다
                    for (int i = 0; i < 2; i++) { int k = i; SvVfx.Claws(q, face < 0f ? 180f - (k == 0 ? -10f : 60f) : (k == 0 ? -10f : 60f), new Vector2(r * 1.6f, r * 0.8f * face), 0.42f, core, edge, SvOrder.Overhead + 7, p => { p.Delay = 0.07f * k; p.Cut0 = -0.05f; p.Cut1 = 0.95f; p.Ink = 1f; p.Pop = 1.25f; p.Reveal0 = -0.1f; p.Reveal1 = 3f; }); }
                    break;
                case SvEnemyKind.Docheol:
                    // 위아래 이빨이 콱 — 부채꼴 끝에서 마주 닫히는 두 호
                    for (int s = -1; s <= 1; s += 2) SvSkillVfx.Arc(from, r * 0.7f, r * 0.95f, ang + s * angle * 0.12f, angle * 0.8f, s * face, 0.3f, core, edge, 0f, 0.1f, 0.95f);
                    SvVfx.Burst(SvP.Stone, q, 12, 8f, 4f, 0.32f, 0.8f, new Color(0.95f, 0.92f, 0.82f), dir, angle);
                    break;
                default:
                    // 엄니 · 몸통으로 쓸어 내는 굵은 호 셋
                    for (int i = 0; i < 3; i++) SvSkillVfx.Arc(from, r * (0.55f + 0.18f * i), r * (0.7f + 0.18f * i), ang, angle, face, 0.4f, core, edge, 0.03f * i, 0.1f, 0.95f);
                    break;
            }
            // 땅이 갈라지며 짐승 빛 기둥이 줄지어 터진다
            int rays = e.Kind == SvEnemyKind.Hondon ? 7 : 5;
            for (int i = 0; i < rays; i++)
            {
                float a = ang + Mathf.Lerp(-0.45f, 0.45f, i / (rays - 1f)) * angle, len = r * Random.Range(0.85f, 1f);
                Vector2 d = SvGeom.FromAngle(a);
                // 자국을 굵게 (2026-12-15 "근접 자국이 작다"): 빛 획 + 오래 남는 먹 흉터
                SvSkillVfx.BrushLine(from + d * len * 0.6f, a, new Vector2(len * 1.1f, 1f), new Vector2(len * 1.15f, 0.75f), 0.75f, core, edge, p => { p.Reveal1 = 2.6f; p.Cut1 = 0.95f; p.Ink = 1f; });
                SvSkillVfx.BrushLine(from + d * len * 0.6f, a, new Vector2(len * 1.1f, 0.95f), new Vector2(len * 1.1f, 0.85f), 3f, InkOf(e), InkOf(e), p => { p.Cut0 = 0.1f; p.Cut1 = 0.5f; p.Ink = 0.6f; p.Delay = 0.06f; p.FadeFrom = 0.5f; p.Pop = 0f; });
                Vector2 p0 = from + d * len * 0.75f;
                SvVfx.After(0.05f + 0.02f * i, () =>
                {
                    SvVfx.Erupt(p0, new Vector2(0.6f, 0.5f), new Vector2(1.5f, 2.4f), 0.42f, core, edge, p => { p.Cut1 = 1.05f; p.Pop = 1.7f; });
                    SvVfx.Burst(SvP.Stone, SvVfx.P(p0, 0.1f), 2, 3f, 7f, 0.36f, 0.9f, Color.white, dir, 80f);
                });
            }
            SvVfx.Burst(SvP.Spark, q, 30, 12f, 6f, 0.42f, 0.36f, Color.Lerp(Light(e), Color.white, 0.5f), dir, angle);
            SvVfx.Burst(SvP.Ember, q, 26, 6f, 6f, 0.24f, 1f, Light(e), dir, angle);
            SvVfx.Burst(SvP.Ink, q, 14, 9f, 6f, 0.6f, 0.6f, InkOf(e), dir, angle);
            SvVfx.Burst(SvP.Dust, SvVfx.P(mid, 0.05f), 18, 10f, 0.5f, 1.5f, 0.55f, Dust, dir, angle);
            SvVfx.Emit(SvP.Blast, q, Vector3.zero, r * 1.1f, 0.42f, Hdr(Light(e), 1f));
            for (int i = 0; i < 4; i++)
            {
                Vector2 d = SvGeom.FromAngle(ang + Mathf.Lerp(-0.4f, 0.4f, i / 3f) * angle);
                SvVfx.Emit(SvP.Puff, SvVfx.P(from + d * r * 0.8f, 0.3f), Flat(d * 5f), 2.2f, 0.9f, Smoky(InkOf(e), 0.5f));
            }
            SvVfx.Light(mid, r, Hdr(Light(e), 1.6f), 0.45f);
            Shock(SvVfx.P(mid), r * 1.3f, 1.1f, 0.45f);
            SvGame.Instance?.Shake(0.38f, 0.26f);
        }

        /// <summary>
        /// 귀문이 무너진 자리에서 사흉수가 솟는다 (2026-12-15 "급하게 만든 티" → 세 박자): ① 모임 — 화면이 어두워지고 땅이 짐승 빛으로 갈라지며
        /// 사방의 기운이 몸으로 감겨 든다 · ② 터짐 — 빛기둥 · 얇은 충격파 하나 · 짐승마다 다른 터짐 · ③ 남음 — 불티 · 넋이 한동안 피어오른다.
        /// 예전 통짜 고리 셋(색만 바꾼 같은 그림)은 뺐다. 수치는 가안.
        /// </summary>
        public static void Arrive(SvEnemy e)
        {
            if (!SvVfx.Ready) return;
            Vector2 at = e.Position;
            var kind = e.Kind;
            Color core = Core(e), edge = Edge(e), light = Light(e), ink = InkOf(e);
            float h = e.MobArt != null ? e.MobArt.height : 3.4f;
            const float Hit = 0.5f;

            // ① 모임
            SvVfx.Dim(at, 0.5f, 2f);
            SvVfx.Light(at, 3.2f, Hdr(light, 1.3f), Hit + 0.15f);
            Color seam = Hdr(light, 1.1f, 0.8f);
            for (int i = 0; i < 5; i++)
            {
                float ang = i * 72f + Random.Range(-14f, 14f), d = 0.06f * i;
                Vector2 c = at + SvGeom.FromAngle(ang) * Random.Range(1.3f, 2.4f);
                SvVfx.Crack(c, ang, Random.Range(2.4f, 3.6f), 2.6f, seam, edge, p => { p.Delay = d; p.FadeFrom = 0.5f; });
            }
            SvVfx.Erupt(at, new Vector2(0.5f, 2f), new Vector2(1.1f, 12f), Hit + 0.2f, core, edge, p => { p.Pop = 2.2f; p.Cut1 = 1.02f; }, SvOrder.Overhead - 12);
            Vector3 sink = kind == SvEnemyKind.Docheol ? Part(e, "head") : SvVfx.P(at, h * 0.45f);
            SvVfx.During(Hit, (k, dt) =>
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(dt * 200f));
                for (int j = 0; j < n; j++)
                {
                    Vector2 d = SvGeom.FromAngle(Random.value * 360f);
                    float r = Random.Range(3.5f, 6.5f);
                    var from = SvVfx.P(at + d * r, Random.Range(0.1f, 1.6f));
                    Vector3 to = sink - from, side = Flat(new Vector2(-d.y, d.x)) * r * 0.9f;
                    SvVfx.Emit(Random.value < 0.6f ? SvP.Ember : SvP.Wisp, from, to * 2.6f + side, Random.Range(0.28f, 0.55f), 0.38f, Random.value < 0.7f ? Hdr(light, 1.5f) : Color.white);
                }
            });

            // ② 터짐
            SvVfx.After(Hit, () =>
            {
                var q = SvVfx.P(at, h * 0.4f);
                SvGame.Instance?.Shake(0.55f, 0.5f);
                SvView.Instance?.Punch(0.05f, 0.45f);
                SvVfx.Light(at, 8.5f, Hdr(light, 2.3f), 1.3f);
                Shock(q, 8f, 1.6f, 0.75f);
                // 충격파는 화면 일그러짐 + 바닥을 쓸고 가는 먼지 고리로 (붓 고리는 너무 굵고 하얘서 뺌)
                SvVfx.Burst(SvP.Dust, SvVfx.P(at, 0.15f), 34, 10f, 0.6f, 1.2f, 1f, Dust);
                SvVfx.Erupt(at, new Vector2(2.2f, 2.5f), new Vector2(4.2f, 10f), 0.75f, core, edge, p => { p.Pop = 1.8f; p.Cut1 = 1.04f; }, SvOrder.Overhead - 10);
                for (int i = 0; i < 6; i++)
                {
                    float d = 0.03f * i;
                    SvVfx.Erupt(at + SvGeom.FromAngle(i * 60f + 30f) * 1.5f, new Vector2(0.7f, 1f), new Vector2(1.5f, 4.6f), 0.6f, core, edge, p => { p.Delay = d; p.Cut1 = 1.05f; p.Pop = 1.6f; });
                }
                SvVfx.Burst(SvP.Ember, q, 70, 9f, 10f, 0.28f, 1.4f, light);
                SvVfx.Burst(SvP.Ink, q, 20, 10f, 7f, 0.6f, 0.8f, ink);
                // 폭발 플립북: 몸 가운데 큰 한 방 + 둘레에 늦게 터지는 작은 것들
                SvVfx.Emit(SvP.Blast, q, Vector3.zero, 6f, 0.6f, Hdr(light, 1.2f));
                SvVfx.Emit(SvP.Blast, q, Vector3.zero, 3.2f, 0.45f, Hdr(Color.Lerp(light, Color.white, 0.4f), 1.1f));
                for (int i = 0; i < 4; i++)
                {
                    Vector2 o = at + SvGeom.FromAngle(i * 90f + 45f + Random.Range(-20f, 20f)) * Random.Range(2.6f, 3.4f);
                    SvVfx.After(0.08f + 0.06f * i, () => SvVfx.Emit(SvP.Blast, SvVfx.P(o, Random.Range(0.4f, 1f)), Vector3.zero, Random.Range(2f, 2.6f), 0.45f, Hdr(light, 1f)));
                }
                // 먹 연기 플립북: 발밑에서 바깥으로 말려 나간다 (몸을 가리지 않게 둘레에서 시작)
                PuffRing(at, 14, 2.2f, 6f, 3.2f, 1.5f, Smoky(ink, 0.6f));
                Signature(e, at, q, core, edge, light, ink);
            });

            // ③ 남음
            SvVfx.During(1.8f, (k, dt) =>
            {
                if (Random.value > dt * 34f) return;
                Vector2 o = Random.insideUnitCircle * 2.8f;
                var p0 = SvVfx.P(at + new Vector2(o.x, o.y * 0.6f), Random.Range(0f, 0.6f));
                if (Random.value < 0.7f) SvVfx.Emit(SvP.Ember, p0, SvView.Up * Random.Range(1.5f, 3.5f), Random.Range(0.14f, 0.26f), Random.Range(0.8f, 1.3f), light);
                else SvVfx.Emit(SvP.Wisp, p0, SvView.Up * Random.Range(1f, 2f), Random.Range(0.4f, 0.7f), Random.Range(0.8f, 1.2f), Color.Lerp(light, Color.white, 0.4f));
            }, Hit + 0.2f);
        }

        /// <summary>어두운 바닥에서도 읽히는 연기 빛: 짐승 먹빛을 잿빛 쪽으로 밝힌다.</summary>
        private static Color Smoky(Color ink, float a) { var c = Color.Lerp(ink, new Color(0.62f, 0.58f, 0.54f), 0.7f); c.a = a; return c; }

        /// <summary>발밑 둘레에서 바깥으로 말려 나가는 먹 연기 (플립북).</summary>
        private static void PuffRing(Vector2 at, int n, float r, float speed, float size, float life, Color c)
        {
            for (int i = 0; i < n; i++)
            {
                Vector2 d = SvGeom.FromAngle(i * 360f / n + Random.Range(-12f, 12f));
                SvVfx.Emit(SvP.Puff, SvVfx.P(at + new Vector2(d.x, d.y * 0.6f) * r, Random.Range(0.2f, 0.6f)), Flat(d * speed * Random.Range(0.7f, 1.1f)) + SvView.Up * Random.Range(0.3f, 1f),
                    size * Random.Range(0.8f, 1.2f), life * Random.Range(0.85f, 1.15f), c);
            }
        }

        /// <summary>등장 터짐의 짐승별 몫: 도올 = 흙벽 · 바위 · 궁기 = 벼락 · 바람 · 깃털 · 혼돈 = 먹 회오리 · 도철 = 뼛조각 · 토해 낸 넋.</summary>
        private static void Signature(SvEnemy e, Vector2 at, Vector3 q, Color core, Color edge, Color light, Color ink)
        {
            switch (e.Kind)
            {
                case SvEnemyKind.Doool:
                {
                    // 가안: 아래 반경·시차·높이·색 혼합은 몸 중앙을 비우고 바깥 암반이 먼저 읽히도록 조절한다.
                    const int Rocks = 10;
                    const float Radius = 2.8f, Step = 0.035f, ScarLife = 1.3f; // 균열이 근접 공격까지 번개처럼 남아 가려서 짧게 (Claude 손질)
                    Color bone = Color.Lerp(light, Color.white, 0.35f);
                    Color earth = Hdr(bone, 1.55f), rim = Hdr(light, 1.4f), rockEdge = Hdr(Dark(e), 1.3f);
                    Color sand = Color.Lerp(light, Color.white, 0.4f); sand.a = 0.62f;
                    for (int i = 0; i < Rocks; i++)
                    {
                        float a = i * 360f / Rocks + Random.Range(-6f, 6f), delay = Step * i;
                        Vector2 d = SvGeom.FromAngle(a), rock = at + d * (Radius + (i % 2) * 0.7f);
                        float height = Random.Range(3.2f, 4.6f);
                        SvVfx.Crack(at + d * Radius * 0.85f, a, 3.6f, ScarLife, Hdr(light, 1.1f, 0.85f), rockEdge,
                            p => { p.Delay = delay; p.Ink = 1f; p.Pop = 0.4f; p.Cut1 = 0.24f; p.FadeFrom = 0.25f; });
                        SvVfx.Erupt(rock, new Vector2(0.8f, 0.8f), new Vector2(1.6f, height), 0.72f, earth, rockEdge,
                            p => { p.Delay = delay; p.Ink = 1f; p.Pop = 1.3f; p.Cut0 = -0.08f; p.Cut1 = 0.7f; p.Vel = Flat(d * 3.2f); }, SvOrder.Actor - 1);
                        SvVfx.After(delay, () =>
                        {
                            SvVfx.Burst(SvP.Stone, SvVfx.P(rock, 0.35f), 5, 7f, 9f, 0.55f, 1f, bone, d, 65f);
                            SvVfx.Emit(SvP.Puff, SvVfx.P(rock, 0.2f), Flat(d * 5f), 2.3f, 0.85f, sand);
                        });
                    }
                    SvVfx.Ring(at, Radius * 0.9f, Radius * 2.2f, 0.55f, earth, rim,
                        p => { p.Ink = 1f; p.Cut0 = 0.4f; p.Cut1 = 0.65f; p.Grain = new Vector2(30f, 3f); p.Pop = 0.6f; });
                    SvVfx.Burst(SvP.Stone, SvVfx.P(at, 0.25f), 18, 9f, 10f, 0.55f, 1f, bone);
                    break;
                }
                case SvEnemyKind.Hondon:
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * 30f, d = 0.025f * i;
                        var pos = SvVfx.P(at + SvGeom.FromAngle(a) * 2.3f, 0.5f + 0.18f * i);
                        SvVfx.Wind(pos, a + 90f, new Vector2(3.6f, 1f), 0.6f, core, edge, SvOrder.Overhead, Flat(SvGeom.FromAngle(a + 70f)) * 5f, p => { p.Delay = d; });
                    }
                    SvVfx.Burst(SvP.Ink, q, 36, 12f, 6f, 0.75f, 1f, ink);
                    SvVfx.Burst(SvP.Wisp, q, 18, 7f, 3f, 0.6f, 1.2f, light);
                    break;
                case SvEnemyKind.Gunggi:
                    for (int i = 0; i < 7; i++)
                    {
                        Vector2 o = at + Random.insideUnitCircle * 3.6f;
                        SvVfx.After(0.05f * i, () =>
                        {
                            SvVfx.Emit(SvP.Fork, SvVfx.P(o, 2.2f), Vector3.zero, 3.4f, 0.18f, Hdr(Color.Lerp(Color.white, Light(e), 0.4f), 1.6f), 90f + Random.Range(-15f, 15f));
                            SvVfx.Light(o, 2.2f, Hdr(Light(e), 1.8f), 0.25f);
                            SvVfx.Burst(SvP.Spark, SvVfx.P(o, 0.1f), 8, 6f, 4f, 0.2f, 0.35f, Color.white);
                        });
                    }
                    for (int i = 0; i < 14; i++)
                    {
                        float a = i * 25.7f;
                        SvVfx.Wind(SvVfx.P(at + SvGeom.FromAngle(a) * 1.8f, Random.Range(0.4f, 2f)), a, new Vector2(3.2f, 0.8f), 0.5f, core, edge, SvOrder.Overhead, Flat(SvGeom.FromAngle(a)) * 9f);
                    }
                    SvVfx.Burst(SvP.Wisp, q, 20, 9f, 6f, 0.4f, 1.2f, new Color(0.85f, 0.92f, 1f)); // 부적 종이는 금빛이라 궁기와 안 맞음
                    break;
                case SvEnemyKind.Docheol:
                    SvVfx.Burst(SvP.Stone, q, 30, 10f, 10f, 0.45f, 1.4f, new Color(0.92f, 0.9f, 0.8f));
                    SvVfx.Burst(SvP.Mist, SvVfx.P(at, 0.6f), 6, 3f, 0.6f, 3.2f, 1.4f, new Color(ink.r, ink.g, ink.b, 0.55f));
                    var mouth = Part(e, "head");
                    float face = e.Art != null && e.Art.FacingLeft ? -1f : 1f;
                    SvVfx.Burst(SvP.Wisp, mouth, 22, 8f, 3f, 0.55f, 1.3f, Color.Lerp(light, Color.white, 0.3f), new Vector2(face, 0f), 80f);
                    break;
            }
        }

        /// <summary>
        /// 사흉수가 쓰러진다 (2026-12-15): 번쩍 · 멈칫 → 몸에서 빛살이 갈라져 터져 나옴 → 넋 기둥이 하늘로 빠져나감 → 불티 · 부적 조각이 내려앉음.
        /// 쓰러지는 그림(<see cref="SvEnemy"/>의 death)은 그대로 위에서 재생된다. 수치는 가안.
        /// </summary>
        public static void Fall(SvEnemy e, Vector2 dir)
        {
            if (!SvVfx.Ready) return;
            Vector2 at = e.Position;
            float h = e.MobArt != null ? e.MobArt.height : 3.4f;
            Color core = Core(e), edge = Edge(e), light = Light(e), ink = InkOf(e);
            var q = SvVfx.P(at, h * 0.42f);
            SvGame.Instance?.HitStop(0.12f);
            SvGame.Instance?.Shake(0.5f, 0.45f);
            SvView.Instance?.Punch(0.06f, 0.5f);
            SvVfx.Dim(at, 0.42f, 1.8f);
            SvVfx.Light(at, 6.5f, Hdr(Color.Lerp(Color.white, light, 0.35f), 2.6f), 0.6f);
            Shock(q, 6.5f, 1.5f, 0.6f);
            SvVfx.Emit(SvP.Blast, q, Vector3.zero, 4.6f, 0.55f, Hdr(Color.Lerp(light, Color.white, 0.25f), 1.15f));
            SvVfx.Burst(SvP.Spark, q, 34, 15f, 4f, 0.32f, 0.45f, light);
            SvVfx.Burst(SvP.Ink, q, 26, 9f, 5f, 0.6f, 0.75f, ink, dir, 220f);
            // 빛살: 몸이 금 가며 안에서 빛이 새어 나온다
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f + Random.Range(-12f, 12f), d = 0.045f * i;
                var o = q + SvView.Rotation * (Vector3)(SvGeom.FromAngle(a) * Random.Range(0.1f, 0.5f));
                SvVfx.Shape(0, o, SvView.Rotation * Quaternion.Euler(0f, 0f, a - 90f), new Vector2(0.8f, 2f), new Vector2(1.4f, Random.Range(6f, 9f)), 0.55f, Hdr(Color.white, 1.6f), Hdr(light, 1.8f), SvOrder.Overhead + 8, p => { p.Delay = d; p.Grain = new Vector2(7f, 7f); p.Cut1 = 1.25f; p.Ink = 0.2f; p.Pop = 1.6f; });
            }
            // 넋 기둥 · 바닥 충격파
            SvVfx.After(0.38f, () =>
            {
                SvGame.Instance?.Shake(0.35f, 0.4f);
                SvVfx.Light(at, 7.5f, Hdr(light, 2f), 1.4f);
                SvVfx.Erupt(at, new Vector2(1.2f, 3f), new Vector2(2.6f, 15f), 1.2f, core, edge, p => { p.Pop = 1.6f; p.Cut1 = 1.03f; }, SvOrder.Overhead - 10);
                SvVfx.Erupt(at, new Vector2(0.4f, 3f), new Vector2(0.9f, 16f), 0.9f, Hdr(Color.white, 1.8f), core, p => { p.Pop = 2f; p.Cut1 = 1.02f; }, SvOrder.Overhead - 9);
                SvVfx.Burst(SvP.Dust, SvVfx.P(at, 0.15f), 28, 8f, 0.6f, 1.1f, 1f, Dust);
                PuffRing(at, 12, 1.8f, 5f, 2.8f, 1.4f, Smoky(ink, 0.55f));
                SvVfx.Burst(SvP.Stone, SvVfx.P(at, 0.4f), 16, 7f, 8f, 0.45f, 1.1f, Color.white);
                SvVfx.Burst(SvP.Paper, SvVfx.P(at, h * 0.6f), 18, 6f, 7f, 0.4f, 2f, Color.white);
                for (int i = 0; i < 4; i++) SvVfx.Crack(at + SvGeom.FromAngle(i * 90f + 15f) * 1.8f, i * 90f, 3f, 2.2f, Hdr(light, 1.1f, 0.8f), edge);
            });
            SvVfx.During(1.5f, (k, dt) =>
            {
                int n = Mathf.RoundToInt(dt * Mathf.Lerp(70f, 12f, k));
                for (int j = 0; j < n; j++)
                {
                    Vector2 o = Random.insideUnitCircle * 1.2f;
                    var p0 = SvVfx.P(at + new Vector2(o.x, o.y * 0.5f), Random.Range(0.2f, h * 0.7f));
                    if (Random.value < 0.55f) SvVfx.Emit(SvP.Wisp, p0, SvView.Up * Random.Range(3f, 6.5f), Random.Range(0.45f, 0.85f), Random.Range(0.8f, 1.3f), Color.Lerp(light, Color.white, Random.value * 0.6f));
                    else SvVfx.Emit(SvP.Ember, p0, SvView.Up * Random.Range(2f, 5f) + Flat(Random.insideUnitCircle) * 1.5f, Random.Range(0.16f, 0.3f), Random.Range(0.9f, 1.5f), light);
                }
            }, 0.3f);
        }

        // ---------- 도올 ----------

        /// <summary>가안: 엄니·황토·먹의 대비로 돌진 방향을 읽히게 한다. 아래 수치와 색 혼합 비율은 조절용이다.</summary>
        public static void ChargeAim(SvEnemy e, Vector2 dir, int k)
        {
            if (!SvVfx.Ready) return;
            Vector2 side = new(-dir.y, dir.x);
            Vector3 head = Part(e, "head");
            Color bone = Color.Lerp(Light(e), Color.white, 0.4f), rim = Hdr(bone, 1.5f);
            Color sand = bone; sand.a = 0.55f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 tusk = head + Flat(side * (s * 0.5f));
                SvVfx.Shape(0, tusk, SvView.Rotation * Quaternion.Euler(0f, 0f, SvGeom.AngleOf(dir)),
                    new Vector2(0.9f, 0.16f), new Vector2(1.5f, 0.28f), 0.24f, rim, Hdr(Dark(e), 1.25f), SvOrder.Overhead + 7,
                    p => { p.Ink = 1f; p.Cut1 = 0.65f; p.Pop = 0f; });
                SvVfx.Burst(SvP.Stone, SvVfx.P(e.Position + side * s, 0.1f), 4 + Mathf.Clamp(k, 0, 2), 3f, 3.5f, 0.34f, 0.55f, bone, -dir, 80f);
            }
            SvVfx.Burst(SvP.Dust, SvVfx.P(e.Position, 0.05f), 8, 3f, 0.3f, 0.9f, 0.4f, sand, -dir, 100f);
            Shock(head, 1.8f, 0.35f, 0.18f);
        }

        /// <summary>가안: 발 구르기가 후반에 거세져 출발 시점을 읽히게 한다. 아래 수치와 색 혼합 비율은 조절용이다.</summary>
        public static void ChargeWindup(SvEnemy e, Vector2 dir, float t, float dt)
        {
            if (!SvVfx.Ready || dt <= 0f) return;
            const float ScrapeRate0 = 14f, ScrapeRateGain = 42f, BreathRate = 10f;
            float build = Mathf.Clamp01(t); build *= build;
            Vector2 side = new(-dir.y, dir.x);
            Color bone = Color.Lerp(Light(e), Color.white, 0.4f), sand = bone; sand.a = 0.6f;
            int n = Mathf.FloorToInt(dt * (ScrapeRate0 + ScrapeRateGain * build) + Random.value);
            // 한 사건에 두 입자만 써서 낮은 프레임에서도 준비 동작의 양과 비용을 일정하게 한다.
            for (int i = 0; i < n; i++)
            {
                float s = Random.value < 0.5f ? -1f : 1f;
                Vector2 foot = e.Position + dir * 0.65f + side * (s * Random.Range(0.65f, 1f));
                SvVfx.Emit(SvP.Dust, SvVfx.P(foot, 0.06f), Flat(-dir * (2f + 4f * build) + side * s) + SvView.Up * 0.4f,
                    0.8f + 0.5f * build, 0.4f, sand);
                SvVfx.Emit(SvP.Stone, SvVfx.P(foot, 0.1f), Flat(-dir * Random.Range(2f, 4f)) + SvView.Up * (2f + 3f * build),
                    Random.Range(0.26f, 0.44f), 0.55f, bone);
            }
            int breaths = Mathf.FloorToInt(dt * BreathRate + Random.value);
            for (int i = 0; i < breaths; i++)
                SvVfx.Emit(SvP.Smoke, Part(e, "head") + Flat(dir * 0.4f), Flat(dir * 2f), 0.4f + 0.25f * build, 0.28f, sand);
        }

        /// <summary>가안: 뒤로 터지는 발구름과 앞으로 파고드는 엄니를 분리한다. 아래 수치와 색 혼합 비율은 조절용이다.</summary>
        public static void ChargeStart(SvEnemy e, Vector2 dir)
        {
            if (!SvVfx.Ready) return;
            _chargeAcc = 0f;
            Vector2 side = new(-dir.y, dir.x), at = e.Position;
            Color bone = Color.Lerp(Light(e), Color.white, 0.35f), earth = Hdr(bone, 1.5f), edge = Hdr(Dark(e), 1.3f);
            Color sand = bone; sand.a = 0.62f;
            float ang = SvGeom.AngleOf(dir);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 foot = at + side * (s * 0.85f);
                SvSkillVfx.BrushLine(foot - dir * 0.6f, ang, new Vector2(1.8f, 0.9f), new Vector2(2.6f, 0.7f), 1.8f, InkOf(e), InkOf(e),
                    p => { p.Ink = 1f; p.Cut1 = 0.65f; p.Pop = 0f; p.FadeFrom = 0.3f; });
                SvSkillVfx.BrushLine(foot - dir * 0.6f + side * (s * 0.3f), ang, new Vector2(1.8f, 0.55f), new Vector2(2.6f, 0.42f), 0.7f, earth, Hdr(Light(e), 1.1f),
                    p => { p.Ink = 1f; p.Cut1 = 0.45f; p.Pop = 0f; p.FadeFrom = 0.5f; });
                SvVfx.Erupt(foot + dir * 1.5f, new Vector2(0.65f, 0.6f), new Vector2(1.2f, 2.2f), 0.32f, earth, edge,
                    p => { p.Ink = 1f; p.Cut0 = -0.08f; p.Cut1 = 0.65f; p.Pop = 1.2f; }, SvOrder.Overhead + 2);
                SvVfx.Emit(SvP.Puff, SvVfx.P(foot - dir, 0.15f), Flat(-dir * 7f + side * (s * 2f)), 2.4f, 0.7f, sand);
            }
            SvVfx.Burst(SvP.Dust, SvVfx.P(at, 0.06f), 18, 10f, 0.6f, 1.2f, 0.5f, sand, -dir, 100f);
            SvVfx.Burst(SvP.Stone, SvVfx.P(at, 0.15f), 14, 7f, 7f, 0.46f, 0.85f, bone, -dir, 110f);
            Shock(SvVfx.P(at, 0.3f), 3.5f, 0.7f, 0.25f);
            SvGame.Instance?.Shake(0.32f, 0.2f);
        }

        private static float _chargeAcc;

        /// <summary>가안: 굵은 고랑과 옆으로 밀리는 토석으로 질량을 읽힌다. 아래 수치와 색 혼합 비율은 조절용이다.</summary>
        public static void Charging(SvEnemy e, Vector2 dir, float dt)
        {
            if (!SvVfx.Ready || dt <= 0f) return;
            const float ParticleRate = 140f, StrokeInterval = 0.1f, TuskSpacing = 0.9f;
            Vector2 side = new(-dir.y, dir.x);
            Color bone = Color.Lerp(Light(e), Color.white, 0.35f), earth = Hdr(bone, 1.55f), rim = Hdr(Light(e), 1.7f), ink = InkOf(e);
            Color edge = Hdr(Dark(e), 1.3f), streakEdge = Hdr(Light(e), 1.1f), sand = bone; sand.a = 0.6f;
            int n = Mathf.FloorToInt(dt * ParticleRate + Random.value);
            for (int i = 0; i < n; i++)
            {
                float s = Random.value < 0.5f ? -1f : 1f;
                Vector2 front = e.Position + dir * Random.Range(1.5f, 2.2f) + side * (s * Random.Range(0.85f, 1.35f));
                Vector3 vel = Flat(side * (s * Random.Range(5f, 9f)) - dir * Random.Range(2f, 4f));
                float pick = Random.value;
                if (pick < 0.5f)
                    SvVfx.Emit(SvP.Stone, SvVfx.P(front, 0.25f), vel + SvView.Up * Random.Range(4f, 8f), Random.Range(0.4f, 0.68f), 0.7f, bone);
                else if (pick < 0.9f)
                    SvVfx.Emit(SvP.Dust, SvVfx.P(front, 0.15f), vel, Random.Range(1f, 1.6f), 0.4f, sand);
                else
                    SvVfx.Emit(SvP.Brush, SvVfx.P(front, 0.4f), Flat(-dir * 12f + side * s), 0.32f, 0.18f, Hdr(Light(e), 1.25f, 0.7f));
            }
            _chargeAcc += dt;
            if (_chargeAcc < StrokeInterval) return;
            _chargeAcc %= StrokeInterval;
            float ang = SvGeom.AngleOf(dir);
            // 중앙을 비우고 양옆에만 잔상을 두어 호랑이 실루엣과 경고선을 살린다.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 groove = e.Position + side * (s * TuskSpacing) - dir * 0.25f;
                SvSkillVfx.BrushLine(groove, ang, new Vector2(2.8f, 0.85f), new Vector2(3f, 0.7f), 1.5f, ink, ink,
                    p => { p.Cut0 = 0.08f; p.Cut1 = 0.65f; p.Ink = 1f; p.Pop = 0f; p.FadeFrom = 0.25f; });
                Vector2 rimAt = groove + side * (s * 0.28f);
                SvVfx.Shape(4, SvVfx.P(rimAt, 0.03f), Quaternion.Euler(0f, 0f, ang), new Vector2(3.2f, 0.6f), new Vector2(3.4f, 0.45f), 0.75f, rim, streakEdge, SvOrder.FlatFx + 21,
                    p => { p.Cell = new Vector4(0.004f, 0.178f, 0.242f, 0.144f); p.Grain = new Vector2(9f, 5f); p.Cut0 = 0.02f; p.Cut1 = 0.45f; p.Ink = 1f; p.Pop = 0f; p.FadeFrom = 0.45f; });
                Vector2 bow = e.Position + dir * 2f + side * (s * 0.95f);
                SvVfx.Erupt(bow, new Vector2(0.9f, 1f), new Vector2(1.4f, 2.4f), 0.18f, earth, edge,
                    p => { p.Ink = 1f; p.Cut0 = -0.08f; p.Cut1 = 0.6f; p.Pop = 1.2f; }, SvOrder.Overhead + 1);
                SvVfx.Wind(SvVfx.P(e.Position - dir * 0.7f + side * (s * 1.65f), 0.85f), SvGeom.AngleOf(new Vector2(dir.x, dir.y * 0.77f)) - s * 8f,
                    new Vector2(5.6f, 0.75f), 0.24f, earth, streakEdge, SvOrder.Overhead + 2, Flat(-dir * 10f),
                    p => { p.Ink = 1f; p.Cut1 = 0.55f; p.Reveal1 = 2.2f; });
                // 앞 먼지는 옆으로 밀고 뒤 먼지는 꼬리 뒤에 남겨 몸 중앙을 가리지 않는다.
                SvVfx.Emit(SvP.Puff, SvVfx.P(bow + side * (s * 0.3f), 0.2f), Flat(side * (s * 6f) + dir * 3f), 2.1f, 0.4f, sand);
                SvVfx.Emit(SvP.Puff, SvVfx.P(e.Position - dir * 1.8f + side * (s * 0.8f), 0.15f), Flat(-dir * 3f + side * (s * 2.5f)), 2.4f, 0.7f, sand);
            }
            SvGame.Instance?.Shake(0.09f, 0.08f);
        }

        /// <summary>가안: 제동 때 앞으로 밀린 암반이 잠깐 남아 무게를 전달한다. 아래 수치와 색 혼합 비율은 조절용이다.</summary>
        public static void ChargeEnd(SvEnemy e, Vector2 dir)
        {
            if (!SvVfx.Ready) return;
            Vector2 at = e.Position + dir * 1.5f, side = new(-dir.y, dir.x);
            Color bone = Color.Lerp(Light(e), Color.white, 0.35f), earth = Hdr(bone, 1.55f), edge = Hdr(Dark(e), 1.3f);
            Color sand = bone; sand.a = 0.6f;
            for (int i = -2; i <= 2; i++)
            {
                Vector2 rock = at + side * (i * 0.65f) - dir * (Mathf.Abs(i) * 0.22f);
                float height = i == 0 ? 2.5f : 1.9f;
                SvVfx.Erupt(rock, new Vector2(0.6f, 0.6f), new Vector2(1.05f, height), 0.5f, earth, edge,
                    p => { p.Cut0 = -0.08f; p.Cut1 = 0.65f; p.Ink = 1f; p.Pop = 0.8f; }, SvOrder.Overhead + 1);
                SvVfx.Emit(SvP.Puff, SvVfx.P(rock, 0.15f), Flat(dir * 4f + side * i), 2f, 0.65f, sand);
            }
            SvVfx.Crack(at, SvGeom.AngleOf(dir), 3.5f, 2.4f, earth, edge, p => { p.Ink = 1f; p.Cut1 = 0.24f; p.FadeFrom = 0.5f; });
            SvVfx.Burst(SvP.Stone, SvVfx.P(at, 0.15f), 18, 7f, 7f, 0.52f, 0.8f, bone, dir, 125f);
            SvVfx.Burst(SvP.Dust, SvVfx.P(at, 0.1f), 18, 9f, 0.5f, 1.35f, 0.5f, sand, dir, 140f);
            Shock(SvVfx.P(at, 0.2f), 3.2f, 0.7f, 0.3f);
            SvGame.Instance?.Shake(0.36f, 0.26f);
        }

        /// <summary>가안: 꼬리 가시에 모이는 흙과 위로 뜨는 돌로 낙하를 예고한다. 아래 수치와 색 혼합 비율은 조절용이다.</summary>
        public static void TailWindup(SvEnemy e, Vector2 at, float r, float t, float dt)
        {
            if (!SvVfx.Ready || dt <= 0f) return;
            const float GatherRate0 = 18f, GatherRateGain = 54f, RimRate = 28f, SpineRate = 24f;
            float build = Mathf.Clamp01(t); build *= build;
            Vector3 tip = Part(e, "tail");
            Color bone = Color.Lerp(Light(e), Color.white, 0.4f);
            int n = Mathf.FloorToInt(dt * (GatherRate0 + GatherRateGain * build) + Random.value);
            for (int i = 0; i < n; i++)
            {
                float life = Random.Range(0.16f, 0.24f);
                Vector3 a = tip + SvView.Rotation * (Vector3)(Random.insideUnitCircle.normalized * Random.Range(0.7f, 1.5f));
                SvVfx.Emit(SvP.Stone, a, (tip - a) / life, Random.Range(0.22f, 0.34f), life, bone);
            }
            int spines = Mathf.FloorToInt(dt * SpineRate * build + Random.value);
            for (int i = 0; i < spines; i++)
            {
                Vector2 d = SvGeom.FromAngle(Random.Range(0, 5) * 72f);
                SvVfx.Emit(SvP.Brush, tip + SvView.Rotation * (Vector3)(d * 0.38f), SvView.Rotation * (Vector3)(d * 0.7f),
                    0.36f + 0.18f * build, 0.16f, Hdr(Light(e), 1.3f, 0.7f), SvGeom.AngleOf(d));
            }
            // 원 안을 채우지 않아 빨간 경고 면적을 그대로 읽을 수 있게 한다.
            int rim = Mathf.FloorToInt(dt * RimRate * build + Random.value);
            for (int i = 0; i < rim; i++)
            {
                Vector2 d = SvGeom.FromAngle(Random.value * 360f);
                SvVfx.Emit(SvP.Stone, SvVfx.P(at + d * r * Random.Range(0.85f, 1f), 0.12f), SvView.Up * (1.8f + build),
                    Random.Range(0.28f, 0.42f), 0.35f, bone);
            }
        }

        /// <summary>가안: 꼬리의 낙하와 바위가시를 경고 원 위에 보여 충격을 읽힌다. 아래 수치와 색 혼합 비율은 조절용이다.</summary>
        public static void TailSlam(SvEnemy e, Vector2 at, float r)
        {
            if (!SvVfx.Ready) return;
            const int Spikes = 8;
            const float FallLife = 0.18f, ScarLife = 2.8f, RippleLife = 0.5f;
            Color bone = Color.Lerp(Light(e), Color.white, 0.4f), earth = Hdr(bone, 1.65f), rim = Hdr(Light(e), 1.5f), ink = InkOf(e);
            Color edge = Hdr(Dark(e), 1.3f), ringEdge = Hdr(Light(e), 1.15f), sand = bone; sand.a = 0.62f;
            Vector3 hit = SvVfx.P(at, 0.3f), tail = Part(e, "tail");
            Vector3 delta = Quaternion.Inverse(SvView.Rotation) * (hit - tail);
            float length = new Vector2(delta.x, delta.y).magnitude;
            float ang = SvGeom.AngleOf(new Vector2(delta.x, delta.y));
            // 실제 타격 시점에 궤적 끝을 먼저 보여 피해 판정과 시각적 접촉이 어긋나지 않게 한다.
            SvVfx.Shape(4, (tail + hit) * 0.5f, SvView.Rotation * Quaternion.Euler(0f, 0f, ang),
                new Vector2(Mathf.Max(0.8f, length), 1f), new Vector2(Mathf.Max(0.8f, length), 0.45f), FallLife, earth, ringEdge, SvOrder.Overhead + 10,
                p => { p.Cell = new Vector4(0.004f, 0.178f, 0.242f, 0.144f); p.Ink = 1f; p.Pop = 0f; p.Cut1 = 0.6f; p.Tail0 = -0.5f; p.Tail1 = 1.1f; });
            SvVfx.Shape(3, hit + SvView.Up * 0.5f, SvView.Rotation, new Vector2(1.4f, 1.7f), new Vector2(1.7f, 0.9f), FallLife,
                earth, edge, SvOrder.Overhead + 11, p => { p.Ink = 1f; p.Cut1 = 0.5f; p.Vel = -SvView.Up * 3f; p.Pop = 0f; });
            for (int i = 0; i < 5; i++)
            {
                float a = 18f + i * 72f;
                Vector2 d = SvGeom.FromAngle(a);
                SvVfx.Shape(0, hit + SvView.Up * 0.5f + SvView.Rotation * (Vector3)(d * 0.6f), SvView.Rotation * Quaternion.Euler(0f, 0f, a),
                    new Vector2(1f, 0.34f), new Vector2(0.55f, 0.24f), FallLife, earth, edge, SvOrder.Overhead + 12,
                    p => { p.Ink = 1f; p.Cut1 = 0.6f; p.Pop = 0f; p.Vel = -SvView.Up * 3f; });
            }
            for (int i = 0; i < Spikes; i++)
            {
                float a = i * 360f / Spikes + 22f, delay = 0.018f * i;
                Vector2 d = SvGeom.FromAngle(a), rock = at + d * r * Random.Range(0.55f, 0.8f);
                float height = Random.Range(2.5f, 3.5f), width = Random.Range(0.7f, 0.9f);
                SvVfx.Erupt(rock, new Vector2(0.5f, 0.8f), new Vector2(width, height), 0.62f, earth, edge,
                    p => { p.Delay = delay; p.Ink = 1f; p.Cut0 = -0.08f; p.Cut1 = 0.65f; p.Pop = 1.4f; p.Lift = 0.25f; }, SvOrder.Overhead + 6);
                // 오래 남는 금은 경고보다 위, 몸보다 아래에 두어 후속 동작을 가리지 않는다.
                if (i % 2 == 0)
                    SvVfx.Crack(at + d * r * 0.45f, a, r * 1.15f, ScarLife, rim, edge,
                        p => { p.Delay = delay; p.Ink = 1f; p.Pop = 0f; p.Cut1 = 0.22f; p.FadeFrom = 0.55f; }, SvOrder.FlatFx + 21);
            }
            // 바닥 고리의 기본 정렬은 경고 아래이므로 얇은 충격파만 위에 올린다.
            SvVfx.Ring(at, r * 0.4f, r * 1.35f, RippleLife, earth, ringEdge,
                p => { p.Lift = 0.15f; p.Ink = 1f; p.Cut0 = 0.4f; p.Cut1 = 0.6f; p.Pop = 0.7f; p.Grain = new Vector2(28f, 3f); }, SvOrder.Overhead + 4);
            // 넓게 하얗게 번지지 않도록 착탄점만 짧은 황토색 폭발로 강조한다.
            SvVfx.Emit(SvP.Blast, hit, Vector3.zero, r * 1.3f, 0.36f, Hdr(Light(e), 1.35f, 0.9f));
            PuffRing(at, 14, r * 0.8f, 6f, 2.1f, 0.85f, sand);
            SvVfx.Burst(SvP.Stone, hit, 28, 8f, 10f, 0.55f, 1f, bone);
            SvVfx.Burst(SvP.Dust, SvVfx.P(at, 0.15f), 22, 9f, 0.5f, 1.3f, 0.55f, sand);
            SvVfx.Burst(SvP.Ink, hit, 8, 5f, 2f, 0.35f, 0.35f, ink);
            SvVfx.Light(at, r * 1.2f, Hdr(Light(e), 1.25f, 0.65f), 0.22f);
            Shock(hit, r * 1.5f, 0.85f, 0.3f);
            SvGame.Instance?.Shake(0.4f, 0.24f);
        }

        // ---------- 혼돈 ----------

        /// <summary>소용돌이 (매 프레임): 바깥 고리에서 넋과 먹이 나선을 그리며 몸으로 빨려 든다.</summary>
        public static void Vortex(SvEnemy e, float pullR, float r, float t, float dt)
        {
            if (!SvVfx.Ready) return;
            Vector2 c = e.Position;
            int n = Mathf.RoundToInt(dt * (70f + 120f * t));
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * 360f, d = Random.Range(r, pullR), life = Random.Range(0.35f, 0.6f);
                Vector2 off = SvGeom.FromAngle(a) * d;
                // 안쪽으로 + 옆으로 (나선)
                Vector2 v = (-off.normalized * d * 0.9f + new Vector2(-off.y, off.x).normalized * d * 1.1f) / life;
                SvVfx.Emit(i % 4 == 0 ? SvP.Wisp : i % 4 == 1 ? SvP.Ink : SvP.Ember, SvVfx.P(c + off, Random.Range(0.1f, 1.4f)), Flat(v), i % 4 == 0 ? 0.5f : Random.Range(0.16f, 0.3f), life, i % 4 == 1 ? InkOf(e) : i % 2 == 0 ? Light(e) : new Color(1f, 0.85f, 0.6f));
            }
            if (Random.value < dt * 10f)
                SvVfx.Ring(c, pullR * 0.95f, r, 0.6f, Hdr(Light(e), 1.1f, 0.7f), Edge(e), p => { p.Grain = new Vector2(30f, 3f); p.Cut0 = 0.3f; p.Cut1 = 1.1f; p.Ink = 0.8f; p.Pop = 0.6f; });
            if (Random.value < dt * 12f * t) SvVfx.Emit(SvP.Fork, SvVfx.P(c + Random.insideUnitCircle * r, Random.Range(0.4f, 2f)), Vector3.zero, Random.Range(0.6f, 1.2f), 0.12f, Color.Lerp(Light(e), Color.white, 0.6f));
            if (Random.value < dt * 6f) SvGame.Instance?.Shake(0.05f + 0.1f * t, 0.1f);
        }

        public static void VortexBurst(SvEnemy e, float r)
        {
            if (!SvVfx.Ready) return;
            Vector2 c = e.Position;
            Color core = Core(e), edge = Edge(e);
            for (int i = 0; i < 3; i++) { int k = i; SvVfx.Ring(c, 0.8f, r * (1.4f - 0.25f * k), 0.6f, core, edge, p => { p.Delay = 0.06f * k; p.Grain = new Vector2(34f, 3f); p.Cut0 = 0.2f; p.Cut1 = 1.1f; p.Pop = 1.4f; p.Ink = 1f; }); }
            for (int i = 0; i < 3; i++) { int k = i; SvVfx.Erupt(c, new Vector2(1.4f, 1.4f), new Vector2(4f - 0.7f * k, 6.5f - k), 0.6f, core, edge, p => { p.Delay = 0.03f * k; p.Cut1 = 1.04f; p.Pop = 1.8f; p.Cell = new Vector4(k * 0.25f, 0f, 0.25f, 1f); }, SvOrder.Overhead - 10 + k); }
            var q = SvVfx.P(c, 1f);
            SvVfx.Burst(SvP.Wisp, q, 18, 8f, 4f, 0.7f, 0.8f, Light(e));
            SvVfx.Burst(SvP.Spark, q, 40, 14f, 6f, 0.44f, 0.42f, Color.Lerp(Light(e), Color.white, 0.5f));
            SvVfx.Burst(SvP.Ink, q, 20, 10f, 6f, 0.7f, 0.7f, InkOf(e));
            SvVfx.Burst(SvP.Ember, q, 40, 7f, 8f, 0.26f, 1.2f, Light(e));
            SvVfx.Light(c, r * 2f, Hdr(Light(e), 2f), 0.6f);
            Shock(q, r * 2.2f, 1.4f, 0.6f);
            SvGame.Instance?.Shake(0.45f, 0.3f);
            SvView.Instance?.Punch(0.05f, 0.25f);
        }

        /// <summary>
        /// 춤 준비 (2026-12-15 "작은 불꽃뿐, 예고가 없다"): 넋 구슬 열둘이 몸 둘레를 점점 빠르게 돌며 부풀고,
        /// 발밑에 먹 연기가 휘감긴다 — 곧 사방으로 흩뿌린다는 예고.
        /// </summary>
        public static void DanceWindup(SvEnemy e, float t, float dt)
        {
            if (!SvVfx.Ready) return;
            Vector3 c = SvVfx.P(e.Position, 1.6f);
            int n = Mathf.RoundToInt(dt * (50f + 80f * t));
            for (int i = 0; i < n; i++)
            {
                float life = Random.Range(0.25f, 0.4f);
                Vector3 a = c + SvView.Rotation * (Vector3)(SvGeom.FromAngle(Random.value * 360f) * Random.Range(2f, 3.6f));
                SvVfx.Emit(i % 3 == 0 ? SvP.Wisp : SvP.Ember, a, (c - a) / life, i % 3 == 0 ? 0.45f : 0.22f, life, Light(e));
            }
            // 도는 구슬: 짧게 살아 매 프레임 새로 찍으니 제자리에 떠 있는 것처럼 보인다
            float spin = Time.time * (120f + 360f * t), rad = Mathf.Lerp(3f, 2.2f, t);
            for (int i = 0; i < 12; i++)
            {
                Vector2 d = SvGeom.FromAngle(spin + 30f * i);
                var o = SvVfx.P(e.Position + new Vector2(d.x, d.y * 0.6f) * rad, 1.2f + 0.25f * Mathf.Sin(spin * 0.05f + i));
                SvVfx.Emit(SvP.Wisp, o, Vector3.zero, Mathf.Lerp(0.35f, 0.8f, t), 0.06f, Hdr(Color.Lerp(Light(e), Color.white, 0.3f), 1.1f), 0f);
                if (Random.value < dt * 30f) SvVfx.Emit(SvP.Ember, o, Flat(new Vector2(-d.y, d.x) * 3f), 0.18f, 0.3f, Light(e));
            }
            if (Random.value < dt * 14f)
            {
                Vector2 d = SvGeom.FromAngle(Random.value * 360f);
                SvVfx.Emit(SvP.Puff, SvVfx.P(e.Position + d * 2f, 0.2f), Flat(new Vector2(-d.y, d.x) * 5f - d * 1.5f), Random.Range(2f, 2.8f), 0.9f, Smoky(InkOf(e), 0.45f));
            }
        }

        public static void DanceBurst(SvEnemy e, float aim)
        {
            if (!SvVfx.Ready) return;
            Vector2 c = e.Position;
            SvVfx.Ring(c, 0.8f, 3.4f, 0.4f, Core(e), Edge(e), p => { p.Grain = new Vector2(30f, 3f); p.Cut0 = 0.2f; p.Cut1 = 1.1f; p.Pop = 1.3f; p.Ink = 1f; });
            var q = SvVfx.P(c, 1.4f);
            SvVfx.Emit(SvP.Blast, q, Vector3.zero, 4.4f, 0.45f, Hdr(Light(e), 1.1f));
            // 구슬이 날아가는 열두 갈래 그대로 굵은 붓 바람이 뻗는다
            for (int i = 0; i < 12; i++)
            {
                Vector2 d = SvGeom.FromAngle(aim + 30f * i);
                SvVfx.Wind(SvVfx.P(c + d * 2.2f, 1.2f), SvGeom.AngleOf(new Vector2(d.x, d.y * 0.77f)), new Vector2(4.4f, 1.3f), 0.34f, Core(e), Edge(e), SvOrder.Overhead + 2, Flat(d * 9f), p => { p.Ink = 0.7f; p.Reveal1 = 3f; });
                if (i % 2 == 0) SvVfx.Emit(SvP.Puff, SvVfx.P(c + d * 1.8f, 0.4f), Flat(d * 6f), 2.2f, 0.9f, Smoky(InkOf(e), 0.5f));
            }
            SvVfx.Burst(SvP.Spark, q, 30, 11f, 3f, 0.4f, 0.4f, Color.Lerp(Light(e), Color.white, 0.5f));
            SvVfx.Burst(SvP.Ember, q, 24, 7f, 4f, 0.24f, 0.8f, Light(e));
            SvVfx.Light(c, 4f, Hdr(Light(e), 1.6f), 0.35f);
            Shock(SvVfx.P(c, 1f), 4f, 1f, 0.35f);
            SvGame.Instance?.Shake(0.18f, 0.14f);
        }

        // ---------- 궁기 ----------

        public static void Takeoff(SvEnemy e)
        {
            if (!SvVfx.Ready) return;
            Vector2 at = e.Position;
            SvVfx.Emit(SvP.Blast, SvVfx.P(at, 0.8f), Vector3.zero, 4f, 0.4f, Hdr(Light(e), 1f));
            PuffRing(at, 12, 1.6f, 9f, 2.6f, 1f, Smoky(Dust, 0.55f));
            SvVfx.Ring(at, 1f, 5.5f, 0.55f, Core(e), Edge(e), p => { p.Grain = new Vector2(34f, 3f); p.Cut0 = 0.2f; p.Cut1 = 1.1f; p.Pop = 1.2f; p.Ink = 1f; });
            SvVfx.Burst(SvP.Dust, SvVfx.P(at, 0.05f), 28, 12f, 0.6f, 1.8f, 0.7f, Dust);
            SvVfx.Burst(SvP.Leaf, SvVfx.P(at, 0.3f), 14, 9f, 6f, 0.4f, 1.2f, new Color(0.7f, 0.75f, 0.6f));
            for (int i = 0; i < 8; i++)
            {
                Vector2 d = SvGeom.FromAngle(45f * i);
                SvVfx.Wind(SvVfx.P(at + d * 1.6f, 0.4f), SvGeom.AngleOf(new Vector2(d.x, d.y * 0.77f)), new Vector2(3f, 0.5f), 0.3f, Core(e), Edge(e), SvOrder.Overhead + 1, Flat(d * 8f), p => { p.Ink = 0.6f; });
            }
            Shock(SvVfx.P(at, 0.5f), 5f, 1f, 0.45f);
            SvGame.Instance?.Shake(0.25f, 0.2f);
        }

        /// <summary>하늘에서 겨누는 동안: 원 둘레로 바람이 휘돌고, 몸에서 깃털 · 먹이 떨어진다.</summary>
        public static void Soaring(SvEnemy e, Vector2 at, float r, float t, float dt)
        {
            if (!SvVfx.Ready) return;
            // 하늘 높이 올라가 화면 밖으로 나가므로, 경고 원 위에 몸 그림자를 따로 깐다 (몸 그림자는 경고 원 밑에 깔려 안 보임)
            SoarShadow.Show(e.Position, Mathf.Lerp(3.6f, 5.4f, t), Mathf.Lerp(0.6f, 0.92f, t));
            if (Random.value < dt * 12f) SvVfx.Emit(SvP.Leaf, SvVfx.P(e.Position + Random.insideUnitCircle * 1.5f, Random.Range(3f, 5f)), SvView.Up * -3f, 0.34f, 1.2f, new Color(0.7f, 0.75f, 0.8f));
            int n = Mathf.RoundToInt(dt * (30f + 70f * t));
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * 360f;
                Vector2 off = SvGeom.FromAngle(a) * r * Random.Range(0.9f, 1.3f);
                SvVfx.Emit(i % 2 == 0 ? SvP.Dust : SvP.Leaf, SvVfx.P(at + off, 0.1f), Flat(new Vector2(-off.y, off.x).normalized * 5f - off.normalized * 2f) + SvView.Up * 0.6f, i % 2 == 0 ? Random.Range(0.7f, 1.1f) : 0.3f, 0.5f, i % 2 == 0 ? Dust : new Color(0.7f, 0.75f, 0.8f));
            }
            if (Random.value < dt * 16f) SvVfx.Emit(SvP.Ink, Vector3.Lerp(Part(e, "eye"), Part(e, Random.value < 0.5f ? "wingN" : "wingF"), Random.Range(0.4f, 1f)), SvView.Up * -1.5f, Random.Range(0.4f, 0.7f), 0.7f, InkOf(e));
            if (Random.value < dt * 9f) SvVfx.Wind(SvVfx.P(at + SvGeom.FromAngle(Random.value * 360f) * r, 0.4f), Random.value * 360f, new Vector2(2.4f, 0.4f), 0.3f, Hdr(Light(e), 1.2f, 0.8f), Edge(e), SvOrder.Overhead + 1, Vector3.zero, p => { p.Ink = 0.6f; });
        }

        public static void DiveImpact(SvEnemy e, Vector2 at, float r)
        {
            SoarShadow.Hide();
            if (!SvVfx.Ready) return;
            SvVfx.Emit(SvP.Blast, SvVfx.P(at, 0.8f), Vector3.zero, r * 2f, 0.55f, Hdr(Light(e), 1.1f));
            PuffRing(at, 14, r * 0.8f, 9f, 3f, 1.3f, Smoky(Dust, 0.6f));
            Color core = Core(e), edge = Edge(e);
            SvVfx.Shape(3, SvVfx.P(at, 0.8f), SvView.Rotation, Vector2.one * 2f, Vector2.one * 9f, 0.2f, Hdr(Color.white, 2.4f, 0f), edge, SvOrder.Overhead + 9, p => { p.Cut1 = 0.75f; p.Ink = 0f; });
            for (int i = 0; i < 3; i++) { int k = i; SvVfx.Ring(at, 0.8f, r * (2.2f - 0.45f * k), 0.7f, core, edge, p => { p.Delay = 0.07f * k; p.Grain = new Vector2(38f, 3f); p.Cut0 = 0.2f; p.Cut1 = 1.1f; p.Pop = 1.3f; p.Ink = 1f; }); }
            for (int i = 0; i < 8; i++)
            {
                float a = 45f * i + Random.Range(-10f, 10f);
                Vector2 d = SvGeom.FromAngle(a);
                SvSkillVfx.BrushLine(at + d * r * 0.6f, a, new Vector2(r * 1.1f, 0.6f), new Vector2(r * 1.2f, 0.4f), 0.7f, core, edge, p => { p.Reveal1 = 2.6f; p.Cut1 = 0.95f; p.Ink = 1f; });
                SvSkillVfx.BrushLine(at + d * r * 0.6f, a, new Vector2(r * 1.1f, 0.55f), new Vector2(r * 1.1f, 0.5f), 2.8f, InkOf(e), InkOf(e), p => { p.Cut0 = 0.1f; p.Cut1 = 0.5f; p.Ink = 0.6f; p.Delay = 0.06f; p.FadeFrom = 0.5f; p.Pop = 0f; });
                Vector2 p0 = at + d * r * 0.9f;
                SvVfx.After(0.04f + 0.015f * i, () => SvVfx.Erupt(p0, new Vector2(0.6f, 0.5f), new Vector2(1.5f, 2.6f), 0.45f, core, edge, p => { p.Cut1 = 1.05f; p.Pop = 1.7f; }));
            }
            for (int i = 0; i < 3; i++) { int k = i; SvVfx.Erupt(at, new Vector2(1.6f, 1.6f), new Vector2(4.6f - 0.8f * k, 7f - k), 0.6f, core, edge, p => { p.Delay = 0.03f * k; p.Cut1 = 1.04f; p.Pop = 1.8f; p.Cell = new Vector4(k * 0.25f, 0f, 0.25f, 1f); }, SvOrder.Overhead - 10 + k); }
            var q = SvVfx.P(at, 0.6f);
            SvVfx.Burst(SvP.Stone, q, 26, 9f, 11f, 0.52f, 1.2f, Color.white);
            SvVfx.Burst(SvP.Dust, SvVfx.P(at, 0.05f), 30, 13f, 0.6f, 1.9f, 0.8f, Dust);
            SvVfx.Burst(SvP.Spark, q, 40, 14f, 8f, 0.46f, 0.42f, Color.Lerp(Light(e), Color.white, 0.5f));
            SvVfx.Burst(SvP.Leaf, q, 16, 8f, 8f, 0.36f, 1.4f, new Color(0.7f, 0.75f, 0.8f));
            SvVfx.Light(at, r * 2f, Hdr(Light(e), 2f), 0.7f);
            Shock(q, r * 2.4f, 1.5f, 0.6f);
            SvGame.Instance?.Shake(0.55f, 0.35f);
            SvView.Instance?.Punch(0.06f, 0.3f);
        }

        public static void GaleWindup(SvEnemy e, Vector2 dir, float t, float dt)
        {
            if (!SvVfx.Ready) return;
            foreach (var wing in new[] { "wingN", "wingF" })
            {
                Vector3 tip = Part(e, wing);
                int n = Mathf.RoundToInt(dt * (24f + 40f * t) + Random.value * 0.5f);
                for (int i = 0; i < n; i++)
                {
                    float life = Random.Range(0.2f, 0.34f);
                    Vector3 a = tip + SvView.Rotation * (Vector3)(Random.insideUnitCircle.normalized * Random.Range(0.8f, 1.8f));
                    SvVfx.Emit(i % 3 == 0 ? SvP.Spark : SvP.Mist, a, (tip - a) / life, i % 3 == 0 ? 0.3f : 0.6f, life, Light(e));
                }
            }
        }

        public static void GaleFlap(SvEnemy e, Vector2 dir)
        {
            if (!SvVfx.Ready) return;
            Vector2 at = e.Position + dir * 1.4f;
            float ang = SvGeom.AngleOf(dir);
            // 바람 칼이 나가는 부채꼴을 굵은 바람 붓 · 휘말린 먼지 연기로 채운다 (2026-12-15 "가는 선뿐")
            for (int i = -3; i <= 3; i++)
            {
                Vector2 d = SvGeom.FromAngle(ang + i * 12f);
                float w = i == 0 ? 1.5f : 1.1f;
                SvVfx.Wind(SvVfx.P(at + d * 1.6f, Random.Range(0.6f, 1.5f)), SvGeom.AngleOf(new Vector2(d.x, d.y * 0.77f)), new Vector2(6f, w), 0.38f, Core(e), Edge(e), SvOrder.Overhead + 2, Flat(d * 14f), p => { p.Ink = 0.7f; p.Reveal1 = 3f; });
                SvVfx.Emit(SvP.Puff, SvVfx.P(at + d * Random.Range(0.5f, 4f), 0.4f), Flat(d * Random.Range(9f, 13f)), Random.Range(2.2f, 3f), 0.8f, Smoky(Dust, 0.45f));
            }
            foreach (var wing in new[] { "wingN", "wingF" })
                SvVfx.Emit(SvP.Blast, Part(e, wing), Vector3.zero, 2.4f, 0.35f, Hdr(Light(e), 1f));
            SvVfx.Burst(SvP.Mist, SvVfx.P(at, 0.8f), 4, 9f, 0.5f, 2.6f, 0.7f, new Color(0.85f, 0.92f, 1f, 0.5f), dir, 50f);
            SvSkillVfx.Arc(e.Position, 2.4f, 3.4f, ang, 110f, dir.x < 0f ? -1f : 1f, 0.3f, Core(e), Edge(e), 0f, 0.1f, 0.95f);
            SvVfx.Burst(SvP.Dust, SvVfx.P(at, 0.05f), 18, 12f, 0.5f, 1.6f, 0.6f, Dust, dir, 80f);
            SvVfx.Burst(SvP.Leaf, SvVfx.P(at, 0.5f), 10, 10f, 3f, 0.34f, 1f, new Color(0.7f, 0.75f, 0.8f), dir, 70f);
            Shock(SvVfx.P(at, 0.8f), 3.4f, 0.8f, 0.3f);
            SvGame.Instance?.Shake(0.2f, 0.15f);
        }

        // ---------- 도철 ----------

        /// <summary>들이켜기 (매 프레임): 아가리 앞 부채꼴에서 바람 · 먹 · 넋이 아가리로 빨려 든다.</summary>
        public static void Devour(SvEnemy e, Vector2 dir, float pullR, float pullAng, float t, float dt)
        {
            if (!SvVfx.Ready) return;
            Vector3 mouth = Head(e, 0.95f);
            float ang = SvGeom.AngleOf(dir);
            int n = Mathf.RoundToInt(dt * (80f + 140f * t));
            for (int i = 0; i < n; i++)
            {
                float a = ang + Random.Range(-0.5f, 0.5f) * pullAng, d = Random.Range(2f, pullR), life = Random.Range(0.3f, 0.55f);
                Vector3 from = SvVfx.P(e.Position + SvGeom.FromAngle(a) * d, Random.Range(0.1f, 2.2f));
                int k = i % 5;
                SvVfx.Emit(k == 0 ? SvP.Wisp : k == 1 ? SvP.Dust : k == 2 ? SvP.Ink : k == 3 ? SvP.Leaf : SvP.Ember, from, (mouth - from) / life,
                    k == 0 ? 0.5f : k == 1 ? Random.Range(0.6f, 1f) : Random.Range(0.18f, 0.32f), life,
                    k == 1 ? Dust : k == 2 ? InkOf(e) : k == 3 ? new Color(0.6f, 0.65f, 0.5f) : Light(e));
            }
            // 빨려 드는 바람 붓을 굵고 많게 + 먹 연기가 아가리로 감겨 든다 (2026-12-15 "가늘다")
            if (Random.value < dt * (14f + 16f * t))
            {
                float a = ang + Random.Range(-0.45f, 0.45f) * pullAng;
                Vector2 d = SvGeom.FromAngle(a);
                SvVfx.Wind(SvVfx.P(e.Position + d * Random.Range(3f, pullR), Random.Range(0.3f, 1.8f)), SvGeom.AngleOf(new Vector2(-d.x, -d.y * 0.77f)), new Vector2(Random.Range(4.5f, 6f), Random.Range(0.8f, 1.2f)), 0.38f, Hdr(Light(e), 1.2f, 0.85f), Edge(e), SvOrder.Overhead + 1, Flat(-d * 11f), p => { p.Ink = 0.6f; });
            }
            if (Random.value < dt * (8f + 10f * t))
            {
                float a = ang + Random.Range(-0.4f, 0.4f) * pullAng, life = 0.7f;
                Vector3 from = SvVfx.P(e.Position + SvGeom.FromAngle(a) * Random.Range(4f, pullR * 0.9f), Random.Range(0.2f, 1.2f));
                SvVfx.Emit(SvP.Puff, from, (mouth - from) / life, Random.Range(2.2f, 3f), life, Smoky(InkOf(e), 0.45f));
            }
            if (Random.value < dt * 8f) SvGame.Instance?.Shake(0.05f + 0.08f * t, 0.1f);
        }

        /// <summary>몹 하나를 삼켰다.</summary>
        public static void Gulp(SvEnemy e, Vector2 at)
        {
            if (!SvVfx.Ready) return;
            Vector3 mouth = Head(e, 0.95f);
            SvVfx.Emit(SvP.Blast, mouth, Vector3.zero, 2.4f, 0.35f, Hdr(Light(e), 1f));
            SvVfx.Burst(SvP.Ink, mouth, 10, 5f, 2f, 0.55f, 0.5f, InkOf(e));
            SvVfx.Burst(SvP.Stone, mouth, 6, 5f, 3f, 0.26f, 0.7f, new Color(0.95f, 0.92f, 0.82f));
            SvVfx.Burst(SvP.Wisp, mouth, 4, 3f, 2f, 0.55f, 0.6f, Light(e));
            SvGame.Instance?.Shake(0.12f, 0.1f);
        }

        public static void Chomp(SvEnemy e, Vector2 dir, float r, float ang)
        {
            if (!SvVfx.Ready) return;
            float a0 = SvGeom.AngleOf(dir), face = dir.x < 0f ? -1f : 1f;
            Vector2 mid = e.Position + dir * r * 0.6f;
            Color core = Core(e), edge = Edge(e);
            // 위아래 턱이 맞물리는 두 겹의 큰 호 + 이빨 자국
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 2; i++)
                    SvSkillVfx.Arc(e.Position, r * (0.6f + 0.2f * i), r * (0.8f + 0.2f * i), a0 + s * ang * 0.18f, ang * 0.75f, s * face, 0.35f, core, edge, 0.03f * i, 0.1f, 0.95f);
            for (int i = 0; i < 6; i++)
            {
                float a = a0 + Mathf.Lerp(-0.4f, 0.4f, i / 5f) * ang;
                Vector2 p0 = e.Position + SvGeom.FromAngle(a) * r * 0.82f;
                SvVfx.After(0.02f * i, () => SvVfx.Erupt(p0, new Vector2(0.4f, 0.4f), new Vector2(0.8f, 2f), 0.35f, core, edge, p => { p.Cut1 = 1.05f; p.Pop = 1.6f; }));
            }
            var q = SvVfx.P(mid, 1f);
            SvVfx.Emit(SvP.Blast, q, Vector3.zero, r * 1.4f, 0.5f, Hdr(Light(e), 1.1f));
            for (int i = 0; i < 5; i++)
            {
                Vector2 d = SvGeom.FromAngle(a0 + Mathf.Lerp(-0.4f, 0.4f, i / 4f) * ang);
                SvVfx.Emit(SvP.Puff, SvVfx.P(e.Position + d * r * 0.7f, 0.3f), Flat(d * 6f), 2.6f, 1f, Smoky(InkOf(e), 0.55f));
            }
            SvVfx.Burst(SvP.Spark, q, 36, 13f, 6f, 0.44f, 0.4f, Color.Lerp(Light(e), Color.white, 0.5f), dir, ang);
            SvVfx.Burst(SvP.Ink, q, 18, 9f, 6f, 0.65f, 0.65f, InkOf(e), dir, ang);
            SvVfx.Burst(SvP.Stone, q, 16, 8f, 8f, 0.42f, 1f, new Color(0.95f, 0.92f, 0.82f), dir, ang);
            SvVfx.Burst(SvP.Dust, SvVfx.P(mid, 0.05f), 20, 10f, 0.5f, 1.6f, 0.6f, Dust, dir, ang);
            SvVfx.Light(mid, r * 1.4f, Hdr(Light(e), 1.8f), 0.5f);
            Shock(q, r * 1.8f, 1.3f, 0.5f);
            SvGame.Instance?.Shake(0.5f, 0.3f);
            SvView.Instance?.Punch(0.05f, 0.25f);
        }

        public static void SpitWindup(SvEnemy e, Vector2 dir, float t, float dt)
        {
            if (!SvVfx.Ready) return;
            Vector3 mouth = Head(e, 0.95f);
            int n = Mathf.RoundToInt(dt * (30f + 60f * t) + Random.value * 0.5f);
            for (int i = 0; i < n; i++)
            {
                float life = Random.Range(0.18f, 0.3f);
                Vector3 a = mouth + SvView.Rotation * (Vector3)(Random.insideUnitCircle.normalized * Random.Range(0.8f, 1.8f));
                SvVfx.Emit(i % 3 == 0 ? SvP.Stone : SvP.Ember, a, (mouth - a) / life, i % 3 == 0 ? 0.2f : 0.2f, life, i % 3 == 0 ? new Color(0.95f, 0.92f, 0.82f) : Light(e));
            }
            if (Random.value < dt * 14f) SvVfx.Emit(SvP.Smoke, mouth, Flat(dir * 1.2f) + SvView.Up * 0.4f, 0.6f, 0.5f, InkOf(e));
        }

        public static void SpitBurst(SvEnemy e, Vector2 dir, int n)
        {
            if (!SvVfx.Ready) return;
            Vector3 mouth = Head(e, 0.95f);
            SvVfx.Burst(SvP.Ink, mouth, 14, 9f, 3f, 0.6f, 0.6f, InkOf(e), dir, 80f);
            SvVfx.Burst(SvP.Stone, mouth, 10 + n, 10f, 3f, 0.3f, 0.8f, new Color(0.95f, 0.92f, 0.82f), dir, 70f);
            SvVfx.Burst(SvP.Smoke, mouth, 6, 4f, 1f, 1f, 0.6f, InkOf(e), dir, 70f);
            SvVfx.Wind(mouth, SvGeom.AngleOf(new Vector2(dir.x, dir.y * 0.77f)), new Vector2(3.6f, 1f), 0.25f, Core(e), Edge(e), SvOrder.Overhead + 2, Flat(dir * 8f), p => { p.Ink = 0.8f; });
            Shock(mouth, 2.6f, 0.9f, 0.3f);
            SvGame.Instance?.Shake(0.2f, 0.15f);
        }

        /// <summary>궁기가 하늘에 떠 있는 동안 경고 원 위에 까는 그림자 하나 (한 마리만 날아오르니 하나로 돌려 씀).</summary>
        private static class SoarShadow
        {
            private static SpriteRenderer _sr;

            public static void Show(Vector2 at, float width, float alpha)
            {
                if (_sr == null)
                {
                    var go = new GameObject("SoarShadow", typeof(SpriteRenderer), typeof(SoarShadowAuto));
                    _sr = go.GetComponent<SpriteRenderer>();
                    _sr.sprite = SvSprites.Shadow;
                    _sr.sortingOrder = SvOrder.Actor - 2; // 경고 원보다 위, 캐릭터보다 아래
                }
                _sr.gameObject.SetActive(true);
                _sr.transform.position = new Vector3(at.x, at.y, -0.03f);
                _sr.transform.localScale = new Vector3(width, width * 0.55f, 1f);
                _sr.color = new Color(0f, 0f, 0.02f, alpha);
                _sr.GetComponent<SoarShadowAuto>().Last = Time.time;
            }

            public static void Hide() { if (_sr != null) _sr.gameObject.SetActive(false); }
        }

        // ---------- 탄 ----------

        private static readonly Color ChaosA = new(0.95f, 0.62f, 1f), WindA = new(0.82f, 0.94f, 1f), BoneA = new(0.96f, 0.92f, 0.8f);

        /// <summary>사흉수 탄의 몸 + 꼬리 (매 프레임). 그림 대신 입자 — 넋 구슬 · 바람 칼 · 뼛조각.</summary>
        public static void Shot(SvShotStyle style, Vector2 pos, Vector2 dir, float h, float age, float dt)
        {
            if (!SvVfx.Ready) return;
            var at = SvVfx.P(pos, h);
            switch (style)
            {
                case SvShotStyle.Chaos:
                    // 넋 구슬을 크게 + 보랏빛 꼬리 (2026-12-15 "작은 불꽃뿐")
                    SvVfx.Emit(SvP.Wisp, at, Vector3.zero, 1.1f + 0.12f * Mathf.Sin(age * 20f), 0.05f, Hdr(ChaosA, 1.25f));
                    SvVfx.Emit(SvP.Spark, at, Vector3.zero, 0.55f, 0.04f, Color.white);
                    if (Random.value < dt * 40f) SvVfx.Emit(SvP.Wisp, at - Flat(dir * 0.3f), Flat(-dir * 2.2f), 0.7f, 0.22f, new Color(ChaosA.r, ChaosA.g, ChaosA.b, 0.55f));
                    if (Random.value < dt * 30f) SvVfx.Emit(SvP.Ember, at + SvView.Rotation * (Vector3)(Random.insideUnitCircle * 0.25f), Flat(-dir * 1.2f) + SvView.Up * 0.4f, Random.Range(0.12f, 0.2f), 0.45f, ChaosA);
                    if (Random.value < dt * 10f) SvVfx.Emit(SvP.Ink, at, Flat(-dir * 1f), 0.4f, 0.4f, new Color(0.18f, 0.06f, 0.26f, 0.8f));
                    break;
                case SvShotStyle.Wind:
                    if (Random.value < dt * 40f)
                        SvVfx.Wind(at, SvGeom.AngleOf(new Vector2(dir.x, dir.y * 0.77f)), new Vector2(2.4f, 0.8f), 0.14f, SvSkillVfx.Hdr(1f, 1f, 1f, 1.6f, 0.9f), SvSkillVfx.Hdr(0.3f, 0.5f, 0.85f, 1.2f, 0.9f), SvOrder.Overhead - 3, Flat(dir * 9f));
                    SvVfx.Emit(SvP.Spark, at, Vector3.zero, 0.36f, 0.04f, WindA);
                    if (Random.value < dt * 24f) SvVfx.Emit(SvP.Mist, at - Flat(dir * 0.5f), Flat(-dir * 1.5f), 0.9f, 0.35f, new Color(0.8f, 0.9f, 1f, 0.5f));
                    break;
                default:
                    // 어두운 바닥에서 묻히지 않게 옥빛 후광 위에 뼛조각, 뒤로 빛 꼬리
                    SvVfx.Emit(SvP.Wisp, at, Vector3.zero, 0.7f, 0.05f, new Color(0.45f, 1f, 0.62f, 0.55f));
                    SvVfx.Emit(SvP.Stone, at, Vector3.zero, 0.62f, 0.04f, BoneA, age * 900f % 360f);
                    SvVfx.Emit(SvP.Spark, at, Vector3.zero, 0.3f, 0.04f, Color.white);
                    if (Random.value < dt * 30f) SvVfx.Emit(SvP.Wisp, at - Flat(dir * 0.35f), Flat(-dir * 2f), 0.4f, 0.22f, new Color(0.45f, 1f, 0.62f, 0.45f));
                    if (Random.value < dt * 22f) SvVfx.Emit(SvP.Ember, at - Flat(dir * 0.3f), Flat(-dir * 1.2f) + SvView.Up * 0.3f, 0.15f, 0.4f, new Color(0.7f, 1f, 0.76f));
                    if (Random.value < dt * 10f) SvVfx.Emit(SvP.Ink, at, Flat(-dir), 0.36f, 0.35f, new Color(0.08f, 0.16f, 0.1f, 0.8f));
                    break;
            }
        }
    }

    /// <summary>그림자를 끄는 쪽이 불리지 못하고 끝나도(사흉수가 공중에서 죽는 등) 저절로 사라지게.</summary>
    public class SoarShadowAuto : MonoBehaviour
    {
        public float Last;
        private void LateUpdate() { if (Time.time - Last > 0.15f) gameObject.SetActive(false); }
    }
}
