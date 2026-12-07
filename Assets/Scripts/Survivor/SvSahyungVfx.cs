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
                SvSkillVfx.BrushLine(from + d * len * 0.55f, a, new Vector2(len * 0.95f, 0.55f), new Vector2(len, 0.4f), 0.7f, core, edge, p => { p.Reveal1 = 2.6f; p.Cut1 = 0.95f; p.Ink = 1f; });
                SvSkillVfx.BrushLine(from + d * len * 0.55f, a, new Vector2(len * 0.95f, 0.5f), new Vector2(len * 0.95f, 0.45f), 2.6f, InkOf(e), InkOf(e), p => { p.Cut0 = 0.1f; p.Cut1 = 0.5f; p.Ink = 0.6f; p.Delay = 0.06f; p.FadeFrom = 0.5f; p.Pop = 0f; });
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
            SvVfx.Light(mid, r, Hdr(Light(e), 1.6f), 0.45f);
            Shock(SvVfx.P(mid), r * 1.3f, 1.1f, 0.45f);
            SvGame.Instance?.Shake(0.38f, 0.26f);
        }

        /// <summary>귀문이 무너진 자리에서 사흉수가 솟는다.</summary>
        public static void Arrive(SvEnemy e)
        {
            if (!SvVfx.Ready) return;
            Vector2 at = e.Position;
            Color core = Core(e), edge = Edge(e);
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                SvVfx.Erupt(at, new Vector2(1.8f, 2f), new Vector2(5f - 0.8f * k, 8.5f - 1.2f * k), 0.85f - 0.1f * k, core, edge, p => { p.Delay = 0.04f * k; p.Cut1 = 1.04f; p.Pop = 1.8f; p.Cell = new Vector4(k * 0.25f, 0f, 0.25f, 1f); }, SvOrder.Overhead - 12 + k);
            }
            for (int i = 0; i < 3; i++) { int k = i; SvVfx.Ring(at, 1f, 7.5f - 1.6f * k, 0.8f, core, edge, p => { p.Delay = 0.1f * k; p.Grain = new Vector2(38f, 3f); p.Cut0 = 0.2f; p.Cut1 = 1.1f; p.Pop = 1.2f; p.Ink = 1f; }); }
            for (int i = 0; i < 14; i++)
            {
                Vector2 p0 = at + SvGeom.FromAngle(137.5f * i) * (1.8f + 0.25f * i);
                SvVfx.After(0.06f + 0.025f * i, () => SvVfx.Erupt(p0, new Vector2(0.6f, 0.6f), new Vector2(1.6f, 2.8f), 0.5f, core, edge, p => { p.Cut1 = 1.05f; p.Pop = 1.7f; }));
            }
            var q = SvVfx.P(at, 1.2f);
            SvVfx.Burst(SvP.Smoke, q, 16, 5f, 2f, 1.8f, 1f, InkOf(e));
            SvVfx.Burst(SvP.Ink, q, 22, 10f, 8f, 0.65f, 0.8f, InkOf(e));
            SvVfx.Burst(SvP.Ember, q, 50, 7f, 9f, 0.26f, 1.3f, Light(e));
            SvVfx.Burst(SvP.Stone, q, 18, 8f, 10f, 0.5f, 1.2f, Color.white);
            SvVfx.Burst(SvP.Paper, q, 12, 5f, 8f, 0.42f, 1.4f, Color.white);
            SvVfx.Light(at, 7f, Hdr(Light(e), 1.8f), 1f);
            Shock(q, 7f, 1.3f, 0.7f);
        }

        // ---------- 도올 ----------

        public static void ChargeAim(SvEnemy e, Vector2 dir, int k)
        {
            if (!SvVfx.Ready) return;
            var head = Head(e, 0.9f);
            SvVfx.Burst(SvP.Spark, head, 10 + 4 * k, 7f, 3f, 0.34f, 0.3f, Color.Lerp(Light(e), Color.white, 0.5f));
            SvVfx.Burst(SvP.Smoke, head, 4, 2f, 1f, 0.8f, 0.6f, new Color(0.9f, 0.86f, 0.8f, 0.6f), dir, 60f);
            Shock(head, 2.2f, 0.8f, 0.3f);
        }

        public static void ChargeWindup(SvEnemy e, Vector2 dir, float t, float dt)
        {
            if (!SvVfx.Ready) return;
            if (Random.value < dt * (30f + 30f * t))
            {
                // 앞발로 긁어 뒤로 튀는 흙과 돌
                Vector2 p0 = e.Position + dir * 0.6f + new Vector2(-dir.y, dir.x) * Random.Range(-0.9f, 0.9f);
                SvVfx.Emit(SvP.Dust, SvVfx.P(p0, 0.05f), Flat(-dir * Random.Range(3f, 7f)) + SvView.Up * 0.6f, Random.Range(0.9f, 1.5f), 0.5f, Dust);
                SvVfx.Emit(SvP.Stone, SvVfx.P(p0, 0.1f), Flat(-dir * Random.Range(3f, 6f)) + SvView.Up * Random.Range(2f, 5f), 0.3f, 0.8f, Color.white);
            }
            if (Random.value < dt * 50f * t) SvVfx.Emit(SvP.Ember, SvVfx.P(e.Position + Random.insideUnitCircle * 1.5f, Random.Range(0.2f, 2f)), SvView.Up * 2f, 0.2f, 0.5f, Light(e));
            if (Random.value < dt * 18f) SvVfx.Emit(SvP.Smoke, Head(e, 0.95f), Flat(dir * 1.8f) + SvView.Up * 0.4f, Random.Range(0.5f, 0.8f), 0.5f, new Color(0.9f, 0.86f, 0.8f, 0.55f));
        }

        public static void ChargeStart(SvEnemy e, Vector2 dir)
        {
            if (!SvVfx.Ready) return;
            SvSkillVfx.BrushRing(e.Position, 0.8f, 4.2f, 0.45f, Core(e), Edge(e), p => { p.Cut0 = 0.25f; p.Cut1 = 1.2f; p.Pop = 1.5f; p.Ink = 1f; });
            SvVfx.Burst(SvP.Dust, SvVfx.P(e.Position, 0.05f), 22, 11f, 0.8f, 1.7f, 0.65f, Dust, -dir, 130f);
            SvVfx.Burst(SvP.Stone, SvVfx.P(e.Position, 0.1f), 12, 6f, 8f, 0.42f, 1f, Color.white, -dir, 120f);
            Shock(SvVfx.P(e.Position, 0.6f), 4f, 1f, 0.4f);
            SvGame.Instance?.Shake(0.3f, 0.22f);
        }

        private static float _chargeAcc;

        public static void Charging(SvEnemy e, Vector2 dir, float dt)
        {
            if (!SvVfx.Ready) return;
            Vector2 side = new(-dir.y, dir.x);
            int n = Mathf.Max(2, Mathf.RoundToInt(dt * 150f));
            for (int i = 0; i < n; i++)
            {
                float s = Random.value < 0.5f ? -1f : 1f;
                Vector2 p0 = e.Position + side * (s * Random.Range(0.6f, 1.3f)) - dir * Random.Range(-0.4f, 1.2f);
                SvVfx.Emit(SvP.Ember, SvVfx.P(p0, Random.Range(0.1f, 1.2f)), Flat(side * (s * Random.Range(1f, 4f)) - dir * 2f) + SvView.Up * Random.Range(1f, 3f), Random.Range(0.16f, 0.3f), Random.Range(0.5f, 0.9f), Light(e));
                if (i % 2 == 0) SvVfx.Emit(SvP.Dust, SvVfx.P(p0, 0.05f), Flat(side * (s * 4f) - dir * 2f), Random.Range(1f, 1.6f), 0.5f, Dust);
                if (i % 3 == 0) SvVfx.Emit(SvP.Stone, SvVfx.P(p0, 0.1f), Flat(side * (s * Random.Range(2f, 5f))) + SvView.Up * Random.Range(3f, 6f), Random.Range(0.22f, 0.4f), 0.9f, Color.white);
            }
            _chargeAcc += dt;
            if (_chargeAcc < 0.045f) return;
            _chargeAcc = 0f;
            float ang = SvGeom.AngleOf(dir);
            // 엄니가 땅을 갈아엎은 두 줄 + 몸 앞의 바람 쐐기
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 p0 = e.Position + side * (s * 0.8f) - dir * 0.5f;
                SvSkillVfx.BrushLine(p0, ang, new Vector2(2.1f, 0.6f), new Vector2(2.2f, 0.45f), 0.7f, Core(e), Edge(e), p => { p.Cut1 = 1f; p.Ink = 1f; });
                SvSkillVfx.BrushLine(p0, ang, new Vector2(2.1f, 0.6f), new Vector2(2.1f, 0.55f), 2.4f, InkOf(e), InkOf(e), p => { p.Cut0 = 0.12f; p.Cut1 = 0.5f; p.Ink = 0.5f; p.Delay = 0.05f; p.FadeFrom = 0.5f; p.Pop = 0f; });
            }
            SvVfx.Wind(SvVfx.P(e.Position + dir * 1.2f + side * Random.Range(-1f, 1f), Random.Range(0.4f, 1.8f)), SvGeom.AngleOf(new Vector2(dir.x, dir.y * 0.77f)), new Vector2(4f, 0.6f), 0.24f, Core(e), Edge(e), SvOrder.Overhead + 2, Flat(dir * 10f), p => { p.Ink = 0.6f; });
            SvGame.Instance?.Shake(0.1f, 0.08f);
        }

        public static void ChargeEnd(SvEnemy e, Vector2 dir)
        {
            if (!SvVfx.Ready) return;
            Vector2 at = e.Position + dir * 1.2f;
            SvVfx.Burst(SvP.Dust, SvVfx.P(at, 0.05f), 22, 10f, 0.8f, 1.8f, 0.7f, Dust, dir, 140f);
            SvVfx.Burst(SvP.Stone, SvVfx.P(at, 0.1f), 16, 7f, 8f, 0.46f, 1.1f, Color.white, dir, 120f);
            SvVfx.Burst(SvP.Ember, SvVfx.P(at, 0.3f), 20, 6f, 6f, 0.24f, 1f, Light(e), dir, 130f);
            SvSkillVfx.BrushRing(at, 0.6f, 3.2f, 0.4f, Core(e), Edge(e), p => { p.Cut0 = 0.25f; p.Cut1 = 1.2f; p.Pop = 1.4f; p.Ink = 1f; });
            Shock(SvVfx.P(at), 3.4f, 0.9f, 0.4f);
            SvGame.Instance?.Shake(0.36f, 0.26f);
        }

        /// <summary>꼬리 준비: 가시 꼬리 끝에 빛이 모이고, 겨눈 원 둘레에 흙먼지가 인다.</summary>
        public static void TailWindup(SvEnemy e, Vector2 at, float r, float t, float dt)
        {
            if (!SvVfx.Ready) return;
            Vector3 tip = Part(e, "tail");
            int n = Mathf.RoundToInt(dt * (30f + 60f * t) + Random.value * 0.5f);
            for (int i = 0; i < n; i++)
            {
                float life = Random.Range(0.18f, 0.3f);
                Vector3 a = tip + SvView.Rotation * (Vector3)(Random.insideUnitCircle.normalized * Random.Range(0.5f, 1.4f));
                SvVfx.Emit(i % 3 == 0 ? SvP.Spark : SvP.Ember, a, (tip - a) / life, Random.Range(0.14f, 0.26f), life, Light(e));
            }
            if (Random.value < dt * 30f * t) SvVfx.Emit(SvP.Dust, SvVfx.P(at + SvGeom.FromAngle(Random.value * 360f) * r * Random.Range(0.6f, 1f), 0.05f), SvView.Up * 0.8f, Random.Range(0.6f, 1f), 0.5f, Dust);
        }

        /// <summary>꼬리 찍기: 원 안에서 뼈가시가 솟고 땅이 별 모양으로 갈라진다.</summary>
        public static void TailSlam(SvEnemy e, Vector2 at, float r)
        {
            if (!SvVfx.Ready) return;
            Color core = Core(e), edge = Edge(e);
            for (int i = 0; i < 6; i++)
            {
                float a = 60f * i + Random.Range(-15f, 15f);
                SvSkillVfx.BrushLine(at + SvGeom.FromAngle(a) * r * 0.5f, a, new Vector2(r * 0.9f, 0.5f), new Vector2(r, 0.35f), 0.6f, core, edge, p => { p.Reveal1 = 2.6f; p.Cut1 = 0.95f; p.Ink = 1f; });
                SvSkillVfx.BrushLine(at + SvGeom.FromAngle(a) * r * 0.5f, a, new Vector2(r * 0.9f, 0.45f), new Vector2(r * 0.9f, 0.4f), 2.4f, InkOf(e), InkOf(e), p => { p.Cut0 = 0.1f; p.Cut1 = 0.5f; p.Ink = 0.6f; p.Delay = 0.05f; p.FadeFrom = 0.5f; p.Pop = 0f; });
            }
            SvVfx.Erupt(at, new Vector2(1f, 1f), new Vector2(2.8f, 4.4f), 0.5f, core, edge, p => { p.Cut1 = 1.04f; p.Pop = 1.8f; });
            for (int i = 0; i < 7; i++)
            {
                Vector2 p0 = at + SvGeom.FromAngle(51.4f * i + 20f) * r * Random.Range(0.45f, 0.85f);
                SvVfx.After(0.03f * i, () => SvVfx.Erupt(p0, new Vector2(0.4f, 0.4f), new Vector2(0.9f, 2.2f), 0.4f, core, edge, p => { p.Cut1 = 1.05f; p.Pop = 1.6f; }));
            }
            SvSkillVfx.BrushRing(at, 0.6f, r * 1.1f, 0.4f, core, edge, p => { p.Cut0 = 0.25f; p.Cut1 = 1.2f; p.Pop = 1.4f; p.Ink = 1f; });
            var q = SvVfx.P(at, 0.4f);
            SvVfx.Burst(SvP.Stone, q, 16, 7f, 9f, 0.46f, 1.1f, Color.white);
            SvVfx.Burst(SvP.Dust, SvVfx.P(at, 0.05f), 20, 9f, 0.5f, 1.6f, 0.6f, Dust);
            SvVfx.Burst(SvP.Ember, q, 20, 5f, 7f, 0.24f, 1f, Light(e));
            SvVfx.Light(at, r * 1.4f, Hdr(Light(e), 1.4f), 0.4f);
            Shock(q, r * 1.6f, 1f, 0.4f);
            SvGame.Instance?.Shake(0.32f, 0.22f);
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
        }

        public static void DanceBurst(SvEnemy e, float aim)
        {
            if (!SvVfx.Ready) return;
            Vector2 c = e.Position;
            SvVfx.Ring(c, 0.8f, 3.4f, 0.4f, Core(e), Edge(e), p => { p.Grain = new Vector2(30f, 3f); p.Cut0 = 0.2f; p.Cut1 = 1.1f; p.Pop = 1.3f; p.Ink = 1f; });
            for (int i = 0; i < 6; i++)
            {
                Vector2 d = SvGeom.FromAngle(aim + 60f * i);
                SvVfx.Wind(SvVfx.P(c + d * 1.6f, 1.2f), SvGeom.AngleOf(new Vector2(d.x, d.y * 0.77f)) + 40f, new Vector2(2.6f, 0.5f), 0.3f, Core(e), Edge(e), SvOrder.Overhead + 2, Flat(new Vector2(-d.y, d.x) * 4f), p => { p.Ink = 0.7f; });
            }
            SvVfx.Burst(SvP.Spark, SvVfx.P(c, 1.4f), 20, 9f, 3f, 0.36f, 0.35f, Color.Lerp(Light(e), Color.white, 0.5f));
            Shock(SvVfx.P(c, 1f), 3.4f, 0.8f, 0.35f);
        }

        // ---------- 궁기 ----------

        public static void Takeoff(SvEnemy e)
        {
            if (!SvVfx.Ready) return;
            Vector2 at = e.Position;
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
            if (!SvVfx.Ready) return;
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
            for (int i = -2; i <= 2; i++)
            {
                Vector2 d = SvGeom.FromAngle(ang + i * 14f);
                SvVfx.Wind(SvVfx.P(at + d * 1.4f, 0.9f), SvGeom.AngleOf(new Vector2(d.x, d.y * 0.77f)), new Vector2(4.4f, 0.7f), 0.32f, Core(e), Edge(e), SvOrder.Overhead + 2, Flat(d * 12f), p => { p.Ink = 0.7f; p.Reveal1 = 3f; });
            }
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
            if (Random.value < dt * 10f)
            {
                float a = ang + Random.Range(-0.45f, 0.45f) * pullAng;
                Vector2 d = SvGeom.FromAngle(a);
                SvVfx.Wind(SvVfx.P(e.Position + d * Random.Range(3f, pullR), Random.Range(0.3f, 1.5f)), SvGeom.AngleOf(new Vector2(-d.x, -d.y * 0.77f)), new Vector2(3.4f, 0.5f), 0.35f, Hdr(Light(e), 1.2f, 0.8f), Edge(e), SvOrder.Overhead + 1, Flat(-d * 9f), p => { p.Ink = 0.6f; });
            }
            if (Random.value < dt * 8f) SvGame.Instance?.Shake(0.05f + 0.08f * t, 0.1f);
        }

        /// <summary>몹 하나를 삼켰다.</summary>
        public static void Gulp(SvEnemy e, Vector2 at)
        {
            if (!SvVfx.Ready) return;
            Vector3 mouth = Head(e, 0.95f);
            SvVfx.Burst(SvP.Ink, mouth, 6, 4f, 2f, 0.5f, 0.45f, InkOf(e));
            SvVfx.Burst(SvP.Wisp, mouth, 2, 2f, 2f, 0.5f, 0.5f, Light(e));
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
            SvVfx.Shape(3, q, SvView.Rotation, Vector2.one * 1.6f, Vector2.one * 7f, 0.18f, Hdr(Color.white, 2.2f, 0f), edge, SvOrder.Overhead + 9, p => { p.Cut1 = 0.75f; p.Ink = 0f; });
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
                    SvVfx.Emit(SvP.Wisp, at, Vector3.zero, 0.75f + 0.1f * Mathf.Sin(age * 20f), 0.05f, ChaosA);
                    SvVfx.Emit(SvP.Spark, at, Vector3.zero, 0.42f, 0.04f, Color.white);
                    if (Random.value < dt * 30f) SvVfx.Emit(SvP.Ember, at + SvView.Rotation * (Vector3)(Random.insideUnitCircle * 0.25f), Flat(-dir * 1.2f) + SvView.Up * 0.4f, Random.Range(0.12f, 0.2f), 0.45f, ChaosA);
                    if (Random.value < dt * 10f) SvVfx.Emit(SvP.Ink, at, Flat(-dir * 1f), 0.4f, 0.4f, new Color(0.18f, 0.06f, 0.26f, 0.8f));
                    break;
                case SvShotStyle.Wind:
                    if (Random.value < dt * 40f)
                        SvVfx.Wind(at, SvGeom.AngleOf(new Vector2(dir.x, dir.y * 0.77f)), new Vector2(1.6f, 0.45f), 0.12f, SvSkillVfx.Hdr(1f, 1f, 1f, 1.6f, 0.9f), SvSkillVfx.Hdr(0.3f, 0.5f, 0.85f, 1.2f, 0.9f), SvOrder.Overhead - 3, Flat(dir * 9f));
                    SvVfx.Emit(SvP.Spark, at, Vector3.zero, 0.36f, 0.04f, WindA);
                    if (Random.value < dt * 24f) SvVfx.Emit(SvP.Mist, at - Flat(dir * 0.5f), Flat(-dir * 1.5f), 0.5f, 0.3f, new Color(0.8f, 0.9f, 1f, 0.5f));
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
}
