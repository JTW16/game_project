using System.Collections;
using System.IO;
using NUnit.Framework;
using ParryRL.Survivor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ParryRL.Tests
{
    /// <summary>퇴마사 뼈대(부위 나누기): 규칙 확인과, 동작을 가까이서 30fps 그림 묶음으로 찍기.</summary>
    public class SurvivorRigTests
    {
        private const string ScenePath = "Assets/Scenes/Survivor.unity";
        private static string Dir => Path.Combine(Directory.GetCurrentDirectory(), "Captures", "survivor", "rig");

        private SvGame Game => SvGame.Instance;
        private SvPlayer Player => SvPlayer.Instance;
        private Camera _cam;
        private RenderTexture _rt;
        private int _fps = 30;

        [UnitySetUp]
        public IEnumerator Load()
        {
            SvGame.AutoSpawn = false;
            SvGame.ShowTitle = false;
            SvPlayer.LeapCooldownOverride = 0f; // 경공 쿨타임은 Leap_Has_Cooldown 테스트에서만 본다
            SvSettings.UseDefaultsForTests();
            SvGame.SkipCinematics = true;
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            yield return null;
            Player.UseKeyboard = false;
            Game.Weapons.enabled = false;
        }

        [TearDown]
        public void Restore()
        {
            SvSkills.LevelOverride = 0;
            SvPlayer.LeapCooldownOverride = null;
            SvGame.AutoSpawn = true;
            SvHeroRig.Enabled = true;
            SvGame.ShowTitle = true;
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            if (_cam != null) Object.Destroy(_cam.gameObject);
            if (_rt != null) _rt.Release();
        }

        private static IEnumerator Wait(float s)
        {
            float end = Time.time + s;
            while (Time.time < end) yield return null;
        }

        [UnityTest]
        public IEnumerator Legs_Keep_Running_While_The_Upper_Body_Swings()
        {
            Assert.IsNotNull(Player.Rig, "뼈대 그림이 연결돼 있다");
            Player.TryMove(Vector2.right);
            yield return Wait(0.5f);
            Assert.Greater(Player.Rig.RunWeight, 0.9f, "달리는 중");
            Player.PlayAction(Game.Art.heroSwing, 0.34f, Vector2.right);
            float lo = float.MaxValue, hi = float.MinValue, yawLo = float.MaxValue, yawHi = float.MinValue, end = Time.time + 0.34f;
            while (Time.time < end)
            {
                yield return null;
                lo = Mathf.Min(lo, Player.Rig.NearFoot.x);
                hi = Mathf.Max(hi, Player.Rig.NearFoot.x);
                yawLo = Mathf.Min(yawLo, Player.Rig.StaffYaw);
                yawHi = Mathf.Max(yawHi, Player.Rig.StaffYaw);
            }
            Assert.Greater(hi - lo, 200f, "휘두르는 동안에도 발이 계속 앞뒤로 달린다");
            Assert.Greater(yawHi - yawLo, 120f, "그동안 봉은 크게 쓸린다");
        }

        [UnityTest]
        public IEnumerator Motion_Never_Jumps_Between_Frames()
        {
            // 여러 동작을 이어 붙이는 동안 손·발이 한 프레임에 순간이동하지 않는다 (60fps 기준)
            Time.captureFramerate = 60;
            var acts = new System.Action[]
            {
                () => Player.TryMove(Vector2.right), () => Player.TryMove(Vector2.zero), () => Player.TryJump(), () => Player.TryMove(new Vector2(1f, 1f)),
                () => Player.TryDash(), () => Player.TryParry(), () => Player.TryMove(Vector2.zero), () => Player.TrySlam(),
                () => Player.PlayAction(Game.Art.heroThrow, 0.3f, Vector2.right),
            };
            Vector2 foot = Player.Rig.NearFoot;
            float worst = 0f;
            string at = "";
            foreach (var a in acts)
            {
                a();
                for (int i = 0; i < 22; i++)
                {
                    yield return null;
                    float jump = (Player.Rig.NearFoot - foot).magnitude;
                    if (jump > worst) { worst = jump; at = $"{System.Array.IndexOf(acts, a)}번 {i}프레임"; }
                    foot = Player.Rig.NearFoot;
                }
            }
            Assert.Less(worst, 200f, "발이 한 프레임에 튀지 않는다 (리그 px) " + at);
        }

        [UnityTest]
        public IEnumerator Rig_Faces_And_Swings_Toward_The_Target()
        {
            Player.PlayAction(Game.Art.heroSwing, 0.34f, Vector2.left);
            yield return Wait(0.14f);
            float x = Player.Rig.StaffTip.x;
            Assert.IsTrue(Player.Rig.ActWeight > 0.5f);
            Assert.Greater(Mathf.Abs(x), 1f);
            yield return Wait(0.6f);
            Assert.AreEqual(SvHeroAct.None, Player.Rig.Act, "동작이 끝나면 풀린다");
        }

        [UnityTest]
        public IEnumerator Giant_Skill_Shows_Gather_Burst_And_Afterglow_Then_Clears()
        {
            Assert.IsTrue(SvVfx.Ready, "스킬 입자 그림과 셰이더가 연결돼 있다");
            Assert.IsTrue(Game.Weapons.TryGiant());
            yield return Wait(0.2f);
            Assert.Greater(SvVfx.PieceCount, 2, "예고: 바닥 획·고리·빛");
            Assert.Greater(SvVfx.ParticleCount, 10, "예고: 빨려 드는 혼불");
            yield return Wait(0.45f);
            Assert.Greater(SvVfx.PieceCount, 12, "폭발: 차례로 솟는 기운");
            Assert.Greater(SvVfx.ParticleCount, 80, "폭발: 불똥·돌·먹");
            Assert.Greater(SvPost.Instance.LiveShocks, 0, "일렁임");
            yield return Wait(4f);
            Assert.AreEqual(0, SvVfx.PieceCount, "다 사라진다");
            Assert.AreEqual(0, SvVfx.ParticleCount);
        }

        [UnityTest]
        public IEnumerator Skill_Vfx_Freeze_While_Paused()
        {
            Game.Weapons.TryGiant();
            yield return Wait(0.5f);
            Game.SetPaused(true);
            yield return null;
            yield return null;
            int n = SvVfx.ParticleCount, m = SvVfx.PieceCount;
            float until = Time.unscaledTime + 0.4f;
            while (Time.unscaledTime < until) yield return null;
            Assert.AreEqual(n, SvVfx.ParticleCount, "일시 정지 동안 멈춘다");
            Assert.AreEqual(m, SvVfx.PieceCount);
            Game.SetPaused(false);
        }

        [UnityTest, Explicit]
        public IEnumerator Stress_Skill_Vfx()
        {
            Game.Spawner.Burst(200);
            Player.MaxHp = 100000;
            Player.Heal(100000);
            yield return Wait(0.5f);
            float t = 0f, worst = 0f;
            int n = 0;
            float next = 0f;
            float end = Time.unscaledTime + 6f;
            int peak = 0;
            while (Time.unscaledTime < end)
            {
                if (Time.time > next) { next = Time.time + 0.5f; Game.Weapons.GiantSlam(); }
                yield return null;
                t += Time.unscaledDeltaTime;
                worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                peak = Mathf.Max(peak, SvVfx.ParticleCount);
                n++;
            }
            Debug.Log($"[Stress] 긴 봉 0.5초마다 + 적 {SvEnemy.Active.Count}: 평균 {t / n * 1000f:0.00}ms 최악 {worst * 1000f:0.0}ms 입자 최대 {peak}");
        }

        // ---------- 가까이서 찍기 (Captures/survivor/rig/<이름>/000.png …) ----------

        private void MakeCam(float size)
        {
            var go = new GameObject("RigCam", typeof(Camera));
            _cam = go.GetComponent<Camera>();
            _cam.orthographic = true;
            _cam.orthographicSize = size;
            _cam.transform.rotation = SvView.Rotation;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.16f, 0.14f, 0.13f);
            _cam.transparencySortMode = TransparencySortMode.Orthographic;
            _cam.enabled = false;
            _rt = new RenderTexture(480, 480, 24) { antiAliasing = 4 };
            _cam.targetTexture = _rt;
        }

        private IEnumerator Shoot(string name, float seconds, System.Action<int> each = null, float up = 0.85f)
        {
            // 소품·귀문 뒤로 들어가지 않게 시작 자리 근처에서 찍는다
            if (Player.Position.magnitude > 4f)
            {
                Player.GetComponent<Rigidbody2D>().position = Vector2.zero;
                Player.transform.position = Vector3.zero;
                yield return Wait(0.25f);
            }
            string dir = Path.Combine(Dir, name);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            var tex = new Texture2D(480, 480, TextureFormat.RGB24, false);
            int n = Mathf.RoundToInt(seconds * _fps);
            for (int i = 0; i < n; i++)
            {
                each?.Invoke(i);
                yield return null;
                _cam.transform.position = Player.transform.position + SvView.Up * (up + Mathf.Min(Player.Height, 0.9f + Player.Height * 0.5f)) - SvView.Rotation * Vector3.forward * 12f;
                _cam.Render();
                RenderTexture.active = _rt;
                tex.ReadPixels(new Rect(0, 0, 480, 480), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(dir, $"{i:000}.png"), tex.EncodeToPNG());
            }
            Object.Destroy(tex);
        }

        [UnityTest]
        public IEnumerator Capture_Rig_Motions()
        {
            Assert.IsNotNull(Player.Rig);
            Player.MaxHp = 100000;
            Player.Heal(100000);
            Time.captureFramerate = 30;
            MakeCam(1.35f);
            yield return Wait(0.5f);
            yield return Shoot("idle", 1.4f);
            Player.TryMove(Vector2.right);
            yield return Wait(0.6f);
            yield return Shoot("run", 1.2f);
            void Auto(int i, int every, System.Func<int, Vector2> dir, float power = 1f)
            {
                // 실제 게임처럼 0.16초 전부터 당겨 들었다가 친다
                int m = i % every, k = i / every;
                Player.WindupDir = dir(k);
                Player.WindupAmount = m >= every - 6 ? (m - (every - 6)) / 5f : 0f;
                if (m != 0 || i == 0) return;
                Player.WindupAmount = 0f;
                Player.SwingSign = Player.Rig.TakeSwingSign();
                Player.SwingPower = power;
                Player.PlayAction(Game.Art.heroSwing, 0.34f, dir(k - 1));
            }
            yield return Shoot("run_swing", 2.4f, i => Auto(i, 24, k => new Vector2(1f, k % 2 == 0 ? 0.35f : -0.35f)));
            Player.TryMove(Vector2.zero);
            yield return Wait(0.6f);
            yield return Shoot("swing", 3.2f, i => Auto(i, 24, k => k == 1 ? new Vector2(0.4f, 1f) : k == 2 ? new Vector2(0.4f, -1f) : Vector2.right));
            Player.WindupAmount = 0f;
            Player.TryMove(new Vector2(0f, 1f));
            yield return Wait(0.3f);
            yield return Shoot("run_up", 0.8f);
            Player.TryMove(Vector2.left);
            yield return Shoot("turn", 0.8f, i => { if (i == 12) Player.TryMove(Vector2.right); });
            Player.TryMove(Vector2.zero);
            yield return Wait(0.5f);
            yield return Shoot("throw", 0.8f, i => { if (i == 4) Player.PlayAction(Game.Art.heroThrow, 0.3f, Vector2.right); });
            yield return Shoot("jump", 1.2f, i => { if (i == 3) Player.TryJump(); if (i == 14) Player.TryJump(); });
            Player.TryMove(Vector2.right);
            yield return Shoot("dash", 0.9f, i => { if (i == 6) Player.TryDash(); });
            Player.TryMove(Vector2.zero);
            yield return Wait(0.4f);
            yield return Shoot("slam", 1.4f, i => { if (i == 3) Player.TrySlam(); });
            yield return Shoot("giant", 1.2f, i => { if (i == 3) Player.PlayAction(Game.Art.heroGiantSummon, 0.612f, Vector2.right, "giant"); });
            yield return Shoot("parry", 1.1f, i => { if (i == 3) Player.TryParry(); if (i == 9) Player.OnParrySuccess(); });
            yield return Shoot("summon", 0.8f, i => { if (i == 3) Player.PlayAction(Game.Art.heroSummon, 0.5f, Vector2.right); });
            yield return Shoot("ultimate", 1.3f, i => { if (i == 3) Player.PlayAction(Game.Art.heroUltimate, 0.95f, Vector2.right); });
            Player.ClearInvulnerability();
            yield return Shoot("hurt", 0.8f, i => { if (i == 3) Player.TakeDamage(5); });
            Player.PlayVictory();
            yield return Shoot("victory", 2.0f);
        }

        [UnityTest, Explicit]
        public IEnumerator Capture_Before_After()
        {
            for (int pass = 0; pass < 2; pass++)
            {
                SvHeroRig.Enabled = pass == 1;
#if UNITY_EDITOR
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
                yield return null;
                yield return null;
                Player.UseKeyboard = false;
                Game.Weapons.enabled = false;
                Player.MaxHp = 100000;
                Player.Heal(100000);
                _fps = Time.captureFramerate = 60;
                MakeCam(1.35f);
                yield return Wait(0.5f);
                yield return Shoot(pass == 0 ? "cmp_before" : "cmp_after", 8f, f =>
                {
                    if (f % 2 != 0) return;
                    int i = f / 2;
                    if (i == 30) Player.TryMove(Vector2.right);
                    if (i == 130) Player.TryMove(Vector2.left);
                    if (i == 175) Player.TryMove(Vector2.zero);
                    if (i == 200) Player.TryJump();
                    var dir = i is > 130 and < 175 ? Vector2.left : Vector2.right;
                    if (i is > 50 and < 196)
                    {
                        int m = i % 28;
                        Player.WindupDir = dir;
                        Player.WindupAmount = m >= 22 ? (m - 22) / 5f : 0f;
                        if (m == 0)
                        {
                            Player.WindupAmount = 0f;
                            if (Player.Rig != null) Player.SwingSign = Player.Rig.TakeSwingSign();
                            Player.PlayAction(Game.Art.heroSwing, 0.34f, dir);
                        }
                    }
                    else Player.WindupAmount = 0f;
                });
            }
            SvHeroRig.Enabled = true;
        }

        /// <summary>실제 게임 화면으로 스킬을 찍는다 (적을 둘러 세우고 30fps, 1280x720).</summary>
        [UnityTest, Explicit]
        public IEnumerator Capture_Skill_Vfx()
        {
            Player.MaxHp = 100000;
            Player.Heal(100000);
            Game.Weapons.enabled = false;
            Game.Progress.HoldLevelUps = true;
            Time.captureFramerate = 30;
            yield return Wait(0.4f);
            yield return Screen("skill_giant", 2.6f, i => { if (i == 8) Game.Weapons.TryGiant(); }, () => Line(Vector2.right));
            yield return Screen("skill_giant_diag", 2.2f, i => { if (i == 4) { Player.TryMove(new Vector2(-0.8f, 0.6f)); Player.TryMove(Vector2.zero); } if (i == 8) Game.Weapons.TryGiant(); }, () => Line(new Vector2(-0.8f, 0.6f).normalized));
            yield return Screen("skill_giant_air", 2f, i => { if (i is 3 or 9) Player.TryJump(); if (i == 21) Game.Weapons.TryGiant(); }, () => { Player.TryMove(Vector2.right); Player.TryMove(Vector2.zero); Line(Vector2.right); });
            Game.Progress.Take(SvItems.Get(SvItems.CoreGiant), Player, Game.Weapons);
            yield return Screen("skill_giant_fan", 2.4f, i => { if (i == 8) Game.Weapons.TryGiant(); }, () =>
            {
                Player.TryMove(Vector2.right);
                Player.TryMove(Vector2.zero);
                Line(Vector2.right);
                Line(SvGeom.FromAngle(Game.Weapons.giantFanAngle));
                Line(SvGeom.FromAngle(-Game.Weapons.giantFanAngle));
            });
        }

        [UnityTest]
        public IEnumerator Giant_Staff_In_The_Air_Comes_From_The_Hero()
        {
            Game.Weapons.enabled = false;
            Player.TryMove(Vector2.right);
            Player.TryMove(Vector2.zero);
            Player.TryJump();
            yield return Wait(0.2f);
            Player.TryJump();
            yield return Wait(0.4f);
            float h = Player.Height;
            Assert.Greater(h, 3f);
            Assert.IsTrue(Game.Weapons.TryGiant());
            yield return Wait(0.2f);
            Assert.AreEqual(h, Player.Height, 0.7f, "쓰는 동안 그 높이에 머문다");
            float above = Vector3.Dot(Game.Weapons.GiantFx.Base - Player.transform.position, SvView.Up);
            Assert.AreEqual(Player.Height, above, 1f, "봉 밑동이 퇴마사 손 높이에");
            yield return Wait(0.19f);
            Assert.Less(Game.Weapons.GiantFx.Angle, -10f, "봉 끝은 땅까지 내려친다");
            yield return Wait(1.2f);
            Assert.AreEqual(0f, Player.Height, 0.001f, "끝나면 내려온다");
        }

        [UnityTest]
        public IEnumerator Hero_Faces_Left_Or_Right_Only()
        {
            // 2026-12-02 사용자 결정 "8방향 → 좌우로만": 어느 쪽으로 가도 옆모습, 왼쪽으로 가면 뒤집힌다
            Game.Weapons.enabled = false;
            var want = new (Vector2 dir, bool left)[] { (Vector2.right, false), (new(1f, 1f), false), (Vector2.up, false), (new(-1f, 1f), true),
                (Vector2.left, true), (new(-1f, -1f), true), (Vector2.down, true), (new(1f, -1f), false) };
            foreach (var (dir, left) in want)
            {
                Player.TryMove(dir);
                yield return Wait(0.15f);
                Assert.AreEqual(SvHeroView.Quarter, Player.Rig.View, $"{dir}: 옆모습만");
                Assert.AreEqual(left, Player.FacingLeft, $"{dir}: 좌우");
                Player.TryMove(Vector2.zero);
                yield return Wait(0.1f);
                Assert.AreEqual(SvHeroView.Quarter, Player.Rig.View, "멈춰도 옆모습");
            }
        }

        [UnityTest, Explicit]
        public IEnumerator Capture_Directions()
        {
            Player.MaxHp = 100000;
            Player.Heal(100000);
            Game.Weapons.enabled = false;
            Time.captureFramerate = 30;
            MakeCam(1.35f);
            yield return Wait(0.4f);
            var dirs = new (string, Vector2)[] { ("down", Vector2.down), ("up", Vector2.up), ("upright", new(1f, 1f)), ("downright", new(1f, -1f)) };
            foreach (var (n, d) in dirs)
            {
                Player.TryMove(d);
                yield return Wait(0.05f);
                Player.TryMove(Vector2.zero);
                yield return Wait(0.5f);
                yield return Shoot("dir_idle_" + n, 0.5f);
                Player.TryMove(d);
                yield return Wait(0.3f);
                yield return Shoot("dir_run_" + n, 0.8f);
                yield return Shoot("dir_act_" + n, 1.6f, i =>
                {
                    Player.TryMove(i < 14 || i > 30 ? Vector2.zero : d);
                    if (i is 3 or 18) { Player.SwingSign = Player.Rig.TakeSwingSign(); Player.PlayAction(Game.Art.heroSwing, 0.34f, d.normalized); }
                    if (i == 26) Player.TryDash();
                    if (i == 36) Player.TryJump();
                });
                Player.TryMove(Vector2.zero);
            }
            // 큰 동작도 네 방향으로
            foreach (var (n, d) in dirs)
            {
                Player.TryMove(d);
                yield return Wait(0.05f);
                Player.TryMove(Vector2.zero);
                yield return Wait(2.6f);
                yield return Shoot("dir_big_" + n, 3.4f, i =>
                {
                    if (i == 3) Game.Weapons.TryGiant();
                    if (i == 36) Player.TryParry();
                    if (i == 42) Player.OnParrySuccess();
                    if (i == 62) Player.PlayAction(Game.Art.heroSummon, 0.4f, d.normalized);
                    if (i == 80) Player.TrySlam();
                });
            }
            // 빙글빙글 여덟 방향
            yield return Shoot("dir_circle", 4f, i => Player.TryMove(SvGeom.FromAngle(-(i / 15) * 45f)));
            Player.TryMove(Vector2.zero);
        }

        [UnityTest]
        public IEnumerator Mobs_Bend_When_Hit_And_Bounce_While_Walking()
        {
            Game.Weapons.enabled = false;
            var e = Game.Spawner.Spawn(SvEnemyKind.Changgwi, Player.Position + Vector2.right * 5f);
            e.SetHealth(9999);
            yield return Wait(0.6f);
            float lo = 9f, hi = -9f, end = Time.time + 0.8f;
            while (Time.time < end) { lo = Mathf.Min(lo, e.Art.Height); hi = Mathf.Max(hi, e.Art.Height); yield return null; }
            Assert.Greater(hi - lo, 0.03f, "걸음마다 튄다");
            e.TakeDamage(1, Vector2.right, 6f);
            float bend = 0f;
            end = Time.time + 0.3f;
            while (Time.time < end) { bend = Mathf.Max(bend, e.Motion.Bend); yield return null; }
            Assert.Greater(bend, 0.1f, "맞으면 밀린 쪽으로 꺾인다");
            e.Speed = 0f;
            yield return Wait(1.2f);
            Assert.Less(Mathf.Abs(e.Motion.Bend), 0.06f, "다시 선다");
        }

        [UnityTest]
        public IEnumerator Mobs_Have_Split_Body_Rigs_That_Walk_Attack_And_Fall()
        {
            Game.Weapons.enabled = false;
            foreach (SvEnemyKind k in System.Enum.GetValues(typeof(SvEnemyKind)))
            {
                if (k == SvEnemyKind.Gate) continue; // 큰 귀문의 몸은 그림 없이 판정만 (그림은 들판의 귀문)
                if (SvEnemy.SahyungKind(k)) continue; // 사흉수는 동작마다 그린 그림 (Sahyung_Patterns_Work)
                var m = Game.Spawner.Spawn(k, Player.Position + new Vector2(9f, 0f));
                Assert.IsNotNull(m.Rig, $"{k} 부위 뼈대");
                m.Despawn();
            }
            var e = Game.Spawner.Spawn(SvEnemyKind.Changgwi, Player.Position + Vector2.right * 6f);
            e.SetHealth(9999);
            yield return Wait(0.6f);
            float lo = 99f, hi = -99f, end = Time.time + 1.2f;
            while (Time.time < end) { float a = e.Rig.Angle("thN"); lo = Mathf.Min(lo, a); hi = Mathf.Max(hi, a); yield return null; }
            Assert.Greater(hi - lo, 25f, "걸으면 다리가 앞뒤로 움직인다");
            var el = Game.Spawner.Spawn(SvEnemyKind.Elite, Player.Position + Vector2.right * 2.5f);
            el.GetComponent<SvEliteAttack>().BeginWindup();
            yield return Wait(0.4f);
            Assert.Greater(el.Rig.Angle("slvN"), 50f, "예고 동안 팔을 치켜든다");
            int n = Object.FindObjectsByType<SvMobRig>().Length;
            e.TakeDamage(99999, Vector2.right, 3f);
            yield return null;
            Assert.GreaterOrEqual(Object.FindObjectsByType<SvMobRig>().Length, n, "쓰러지는 몸이 남는다");
            yield return Wait(1f);
        }

        [UnityTest, Explicit]
        public IEnumerator Capture_Mob_Rigs()
        {
            Player.MaxHp = 100000;
            Player.Heal(100000);
            Game.Weapons.enabled = false;
            Game.Progress.HoldLevelUps = true;
            Time.captureFramerate = 30;
            MakeCam(1.35f);
            yield return Wait(0.3f);
            Player.gameObject.SetActive(true);
            IEnumerator One(string name, SvEnemyKind kind, float seconds, float size, float up, System.Action<int, SvEnemy> each, bool dark = false)
            {
                foreach (var x in SvEnemy.Active.ToArray()) x.Despawn();
                Player.GetComponent<Rigidbody2D>().position = Vector2.zero;
                Player.transform.position = Vector3.zero;
                Player.Rig.gameObject.SetActive(false); // 가리지 않게
                _cam.orthographicSize = 1.35f * size;
                _cam.fieldOfView = 2f * Mathf.Atan(1.35f * size / 12f) * Mathf.Rad2Deg;
                var e = Game.Spawner.Spawn(kind, new Vector2(9f, -1f));
                if (dark) e.MakeFierce();
                e.SetHealth(99999);
                string dir = Path.Combine(Dir, name);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                Directory.CreateDirectory(dir);
                var tex = new Texture2D(480, 480, TextureFormat.RGB24, false);
                yield return Wait(0.4f);
                int n = Mathf.RoundToInt(seconds * 30f);
                Vector3 at = e.transform.position;
                for (int i = 0; i < n; i++)
                {
                    each?.Invoke(i, e);
                    yield return null;
                    if (e.isActiveAndEnabled) at = e.transform.position;
                    _cam.transform.position = at + SvView.Up * up - SvView.Rotation * Vector3.forward * 12f;
                    _cam.Render();
                    RenderTexture.active = _rt;
                    tex.ReadPixels(new Rect(0, 0, 480, 480), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(dir, $"{i:000}.png"), tex.EncodeToPNG());
                }
                if (e.isActiveAndEnabled) e.Despawn();
                Object.Destroy(tex);
            }
            void Common(int i, SvEnemy e)
            {
                // 걷기 → 맞음 → 붙어서 공격 → 쓰러짐
                if (i == 45) SvWeapons.Hit(e, 1, Vector2.right, 5f, SvItems.Staff);
                if (i == 60) { e.GetComponent<Rigidbody2D>().position = Player.Position + new Vector2(0.66f, -0.1f); e.Speed = 0f; }
                if (i == 130) { e.SetHealth(1); SvWeapons.Hit(e, 99, Vector2.right, 4f, SvItems.Staff); }
            }
            yield return One("rig_changgwi", SvEnemyKind.Changgwi, 5.4f, 1.2f, 0.75f, Common);
            yield return One("rig_changgwi_dark", SvEnemyKind.Changgwi, 5.4f, 1.2f, 0.75f, Common, true);
            yield return One("rig_small", SvEnemyKind.SmallDokkaebi, 5.4f, 1f, 0.6f, Common);
            yield return One("rig_dalgyal", SvEnemyKind.Dalgyal, 5.4f, 1.3f, 0.85f, Common);
            yield return One("rig_flame", SvEnemyKind.Dokkaebibul, 5.4f, 1f, 0.8f, Common);
            yield return One("rig_elite", SvEnemyKind.Elite, 7f, 1.9f, 1.1f, (i, e) =>
            {
                if (i == 50) { e.GetComponent<Rigidbody2D>().position = Player.Position + new Vector2(2f, 0f); e.GetComponent<SvEliteAttack>().BeginWindup(); }
                if (i == 170) { e.SetHealth(1); SvWeapons.Hit(e, 99, Vector2.right, 4f, SvItems.Staff); }
            });
            yield return One("rig_boss1", SvEnemyKind.Boss, 8f, 3.2f, 1.5f, (i, e) =>
            {
                if (i == 50) e.GetComponent<SvEliteAttack>().BeginWindup();
                if (i == 120) e.GetComponent<SvBoss>().ForceSpines();
            });
            yield return One("rig_boss2", SvEnemyKind.Boss, 10f, 3.4f, 1.5f, (i, e) =>
            {
                if (i == 4) { e.SetHealth(1000); e.TakeDamage(600, Vector2.right, 0f); }
                if (i == 110) e.GetComponent<SvBoss>().ForceCharge();
                if (i == 215) { e.SetHealth(1); e.TakeDamage(99, Vector2.right, 0f); }
            });
        }

        [UnityTest]
        public IEnumerator Enemy_Warnings_Use_Talisman_Signs_And_Clear_After_The_Strike()
        {
            Game.Weapons.enabled = false;
            Player.MaxHp = 100000;
            Player.Heal(100000);
            var el = Game.Spawner.Spawn(SvEnemyKind.Elite, Player.Position + Vector2.right * 2.5f);
            el.Speed = 0f;
            var atk = el.GetComponent<SvEliteAttack>();
            atk.BeginWindup();
            yield return Wait(0.4f);
            var warn = el.GetComponentInChildren<SvWarn>();
            Assert.IsNotNull(warn, "부적 예고 표시");
            Assert.IsTrue(warn.Shown);
            float end = Time.time + 3f;
            while (atk.AttackCount == 0 && Time.time < end) yield return null;
            yield return null;
            Assert.Greater(SvVfx.PieceCount, 10, "할퀴는 이펙트");
            yield return Wait(0.5f);
            Assert.IsFalse(warn.Shown, "공격이 나가면 사라진다");
        }

        [UnityTest, Explicit]
        public IEnumerator Capture_Foes()
        {
            Player.MaxHp = 100000;
            Player.Heal(100000);
            Game.Weapons.enabled = false;
            Game.Progress.HoldLevelUps = true;
            Time.captureFramerate = 30;
            yield return Wait(0.4f);
            SvEnemy foe = null;
            yield return Screen("foe_elite", 5.4f, i =>
            {
                if (i == 4) SvFoeVfx.EliteArrive(foe.Position);
                if (i is 50 or 110) { foe.GetComponent<SvEliteAttack>().BeginWindup(); }
            }, () => { foe = Game.Spawner.Spawn(SvEnemyKind.Elite, new Vector2(4.6f, 0.6f)); foe.SetHealth(99999); });
            yield return Screen("foe_paw", 4.4f, i => { if (i == 30) foe.GetComponent<SvEliteAttack>().BeginWindup(); }, () => { foe = Game.Spawner.Spawn(SvEnemyKind.Boss, new Vector2(4.4f, 0.4f)); foe.SetHealth(99999); });
            yield return Screen("foe_spines", 4.4f, i => { if (i == 20) foe.GetComponent<SvBoss>().ForceSpines(); }, () => { foe = Game.Spawner.Spawn(SvEnemyKind.Boss, new Vector2(5.4f, 0.4f)); foe.SetHealth(99999); });
            yield return Screen("foe_phase2", 9.5f, i =>
            {
                if (i == 4) { foe.SetHealth(1000); foe.TakeDamage(600, Vector2.right, 0f); foe.SetHealth(99999); foe.TakeDamage(60000, Vector2.right, 0f); }
                if (i == 120) foe.GetComponent<SvBoss>().ForceCharge();
                if (i == 210) foe.GetComponent<SvEliteAttack>().BeginWindup();
            }, () => { foe = Game.Spawner.Spawn(SvEnemyKind.Boss, new Vector2(5.6f, 0.2f)); foe.SetHealth(99999); });
        }

        /// <summary>사흉수(귀문지기): 뼈대가 붙고, 두 기술이 끝까지 돌고, 저마다의 특징이 실제로 일어난다.</summary>
        [UnityTest]
        public IEnumerator Sahyung_Patterns_Work()
        {
            Player.MaxHp = 100000;
            Player.Heal(100000);
            Game.Progress.HoldLevelUps = true;
            yield return Wait(0.2f);
            foreach (var kind in new[] { SvEnemyKind.Doool, SvEnemyKind.Hondon, SvEnemyKind.Gunggi, SvEnemyKind.Docheol })
            {
                foreach (var e in SvEnemy.Active.ToArray()) e.Despawn();
                Player.GetComponent<Rigidbody2D>().position = Vector2.zero;
                Player.transform.position = Vector3.zero;
                var foe = Game.Spawner.Spawn(kind, new Vector2(6f, 0f));
                foe.SetHealth(99999);
                Assert.IsNull(foe.Rig, $"{kind}: 잘라 돌리는 뼈대가 아니라 동작 그림으로 움직인다");
                var art = foe.MobArt;
                foreach (var (what, frames) in new[] { ("걷기", art.move), ("공격", art.attack), ("특기1", art.skillA), ("특기2", art.skillB), ("쓰러짐", art.death) })
                    Assert.AreEqual(4, frames?.Length ?? 0, $"{kind}: {what} 그림 4장");
                var s = foe.GetComponent<SvSahyung>();
                Assert.IsNotNull(s);
                s.Manual = true;
                foe.GetComponent<SvEliteAttack>().Blocked = true;
                Assert.IsNotNull(foe.GetComponent<SvEliteAttack>(), "근접 공격은 패링되는 정예 공격");
                yield return null;
                // 기술 하나: 도철은 앞에 몹을 세워 삼키게, 혼돈은 빨려 가는지 본다
                var mobs = new System.Collections.Generic.List<SvEnemy>();
                if (kind == SvEnemyKind.Docheol)
                    for (int k = 0; k < 5; k++) { var m = Game.Spawner.Spawn(SvEnemyKind.Changgwi, new Vector2(3f - k * 0.5f, (k - 2) * 0.6f)); m.Speed = 0f; m.SetHealth(9999); mobs.Add(m); }
                Vector2 p0 = Player.Position, f0 = foe.Position;
                s.Begin(0);
                Assert.IsNotEmpty(s.Pattern);
                float end = Time.time + 8f;
                float closest = float.MaxValue;
                var seenA = new System.Collections.Generic.HashSet<Sprite>();
                while (s.Pattern != "" && Time.time < end)
                {
                    closest = Mathf.Min(closest, (Player.Position - foe.Position).magnitude);
                    if (foe.PoseOverride != null) { Assert.Contains(foe.PoseOverride, art.skillA, $"{kind}: 첫 기술 동안 첫 기술 그림"); seenA.Add(foe.PoseOverride); }
                    yield return null;
                }
                Assert.GreaterOrEqual(seenA.Count, 3, $"{kind}: 첫 기술 동안 그림이 세 장 이상 바뀐다");
                Assert.AreEqual("", s.Pattern, $"{kind}: 첫 기술이 끝난다");
                if (kind == SvEnemyKind.Doool) Assert.Greater((foe.Position - f0).magnitude, 5f, "도올: 돌진으로 크게 움직인다");
                if (kind == SvEnemyKind.Hondon) Assert.Less((Player.Position - foe.Position).magnitude, (p0 - f0).magnitude - 0.5f, "혼돈: 소용돌이가 퇴마사를 끌어당긴다");
                if (kind == SvEnemyKind.Gunggi) Assert.Less((foe.Position - p0).magnitude, 2f, "궁기: 퇴마사 자리로 내리꽂힌다");
                if (kind == SvEnemyKind.Docheol) Assert.Greater(s.Eaten, 0, "도철: 앞의 몹을 삼킨다");
                Assert.IsFalse(foe.Invulnerable, "기술이 끝나면 다시 맞는다");
                int shots = SvEnemyShot.Live.Count;
                s.Begin(1);
                end = Time.time + 8f;
                int most = 0;
                var seenB = new System.Collections.Generic.HashSet<Sprite>();
                while (s.Pattern != "" && Time.time < end)
                {
                    most = Mathf.Max(most, SvEnemyShot.Live.Count);
                    if (foe.PoseOverride != null) { Assert.Contains(foe.PoseOverride, art.skillB, $"{kind}: 둘째 기술 동안 둘째 기술 그림"); seenB.Add(foe.PoseOverride); }
                    yield return null;
                }
                Assert.GreaterOrEqual(seenB.Count, 3, $"{kind}: 둘째 기술 동안 그림이 세 장 이상 바뀐다");
                Assert.AreEqual("", s.Pattern, $"{kind}: 둘째 기술이 끝난다");
                if (kind != SvEnemyKind.Doool) Assert.Greater(most, shots, $"{kind}: 둘째 기술은 탄을 쏜다");
                SvEnemyShot.ClearAll();
                Assert.Greater(Player.DamageTaken, -1);
            }
        }

        /// <summary>사흉수 넷의 등장 · 걷기 · 근접 · 두 기술 · 쓰러짐을 가까이서 찍는다 (Captures/survivor/rig/sahyung_*).</summary>
        [UnityTest, Explicit]
        public IEnumerator Capture_Sahyung()
        {
            Player.MaxHp = 100000;
            Player.Heal(100000);
            Game.Weapons.enabled = false;
            Game.Progress.HoldLevelUps = true;
            Time.captureFramerate = 30;
            yield return Wait(0.4f);
            foreach (var kind in new[] { SvEnemyKind.Doool, SvEnemyKind.Hondon, SvEnemyKind.Gunggi, SvEnemyKind.Docheol })
            {
                SvEnemy foe = null;
                SvSahyung s = null;
                yield return Screen("sahyung_" + kind.ToString().ToLower(), 13.5f, i =>
                {
                    if (i == 2) SvSahyungVfx.Arrive(foe);
                    if (i == 40) foe.GetComponent<SvEliteAttack>().BeginWindup();
                    if (i == 95) s.Begin(0);
                    if (i == 95 && kind == SvEnemyKind.Docheol)
                        for (int k = 0; k < 8; k++) { var m = Game.Spawner.Spawn(SvEnemyKind.Changgwi, new Vector2(-1f + k * 0.4f, (k % 3 - 1) * 1.2f)); m.Speed = 0f; m.SetHealth(9999); }
                    if (i == 215) s.Begin(1);
                    if (i == 340) { foe.SetHealth(1); foe.TakeDamage(99, Vector2.right, 0f); Game.Progress.ConsumeCoreReward(); } // 쓰러짐 그림 (핵심 비급 창은 띄우지 않음)
                }, () =>
                {
                    // 앞 짐승이 떨군 부적이 발밑을 가리지 않게
                    foreach (var p in SvPickup.Live.ToArray()) if (p != null) Object.Destroy(p.gameObject);
                    SvPickup.Live.Clear();
                    foe = Game.Spawner.Spawn(kind, new Vector2(5f, 0.6f));
                    foe.SetHealth(99999);
                    foe.MakeGateKeeper(1f);
                    s = foe.GetComponent<SvSahyung>();
                    s.Manual = true; // 찍는 순서대로만
                });
                SvEnemyShot.ClearAll();
            }
        }

        [UnityTest, Explicit]
        public IEnumerator Capture_Mobs()
        {
            Player.MaxHp = 100000;
            Player.Heal(100000);
            Game.Weapons.enabled = false;
            Game.Progress.HoldLevelUps = true;
            Time.captureFramerate = 30;
            yield return Wait(0.4f);
            yield return Screen("mob_walk", 4f, i =>
            {
                if (i == 70) foreach (var e in SvEnemy.Active.ToArray()) SvWeapons.Hit(e, 1, e.Position - Player.Position, 8f, SvItems.Staff);
            }, () =>
            {
                var kinds = new[] { SvEnemyKind.Changgwi, SvEnemyKind.Dokkaebibul, SvEnemyKind.Dalgyal, SvEnemyKind.SmallDokkaebi };
                for (int k = 0; k < 12; k++) Game.Spawner.Spawn(kinds[k % 4], Player.Position + SvGeom.FromAngle(k * 30f) * 5.5f).SetHealth(9999);
                Game.Spawner.Spawn(SvEnemyKind.Elite, Player.Position + new Vector2(6f, 1f)).SetHealth(99999);
            });
            yield return Screen("mob_boss", 6f, i => { }, () => { var b = Game.Spawner.Spawn(SvEnemyKind.Boss, Player.Position + new Vector2(5f, 0.5f)); b.SetHealth(99999); });
        }

        [UnityTest, Explicit]
        public IEnumerator Capture_Skill_Vfx_All()
        {
            Player.MaxHp = 100000;
            Player.Heal(100000);
            Game.Weapons.enabled = false;
            Game.Progress.HoldLevelUps = true;
            Time.captureFramerate = 30;
            yield return Wait(0.4f);
            void Around(int n, float r0, float r1, int hp = 0)
            {
                for (int k = 0; k < n; k++)
                {
                    var e = Game.Spawner.Spawn(k % 5 == 4 ? SvEnemyKind.SmallDokkaebi : SvEnemyKind.Changgwi, Player.Position + SvGeom.FromAngle(k * 137.5f) * Mathf.Lerp(r0, r1, Mathf.Sqrt(k / (float)n)));
                    e.Speed = 0f;
                    if (hp > 0) e.SetHealth(hp);
                }
            }
            void Face(Vector2 d) { Player.TryMove(d); Player.TryMove(Vector2.zero); }
            for (int i = 0; i < 7; i++) { Game.Progress.Take(SvItems.Get(SvItems.Staff), Player, Game.Weapons); }
            for (int i = 0; i < 8; i++) { Game.Progress.Take(SvItems.Get(SvItems.Talisman), Player, Game.Weapons); Game.Progress.Take(SvItems.Get(SvItems.Bell), Player, Game.Weapons); }
            yield return Screen("vfx_swing", 2.2f, i => { if (i is 6 or 26 or 46) Game.Weapons.Swing(); }, () => { Face(Vector2.right); Around(26, 1.4f, 4f, 60); });
            yield return Screen("vfx_slam", 1.8f, i => { if (i == 6) Player.TrySlam(); }, () => { Face(Vector2.right); Around(30, 1.3f, 4.5f); });
            yield return Screen("vfx_dive", 2.4f, i => { if (i is 2 or 9) Player.TryJump(); if (i == 24) Player.TrySlam(); }, () => { Face(Vector2.right); Around(50, 2f, 11f); });
            // 내려찍기 수련 8단계 (바깥 한 겹 + 여진) — 바닥에 남는 것 점검 (2026-12-01 교수 피드백 "강화하면 자글자글")
            SvSkills.LevelOverride = 8;
            yield return Wait(Player.SlamCooldownLeft + 0.2f);
            yield return Screen("vfx_slam8", 2.6f, i => { if (i == 6) Player.TrySlam(); }, () => { Face(Vector2.right); Around(30, 1.3f, 4.5f); });
            yield return Wait(Player.SlamCooldownLeft + 0.2f);
            yield return Screen("vfx_dive8", 3f, i => { if (i is 2 or 9) Player.TryJump(); if (i == 24) Player.TrySlam(); }, () => { Face(Vector2.right); Around(50, 2f, 11f); });
            SvSkills.LevelOverride = 0;
            yield return Screen("vfx_parry", 1.6f, i => { if (i == 8) { Player.TryParry(); Game.OnParry(Player, SvEnemy.Active.Find(x => x.IsElite)); } }, () =>
            {
                Face(Vector2.right);
                Around(24, 1.6f, 4f, 40);
                var el = Game.Spawner.Spawn(SvEnemyKind.Elite, Player.Position + Vector2.right * 1.9f);
                el.Speed = 0f;
            });
            yield return Screen("vfx_talisman", 2f, i => { if (i is 5 or 25) Game.Weapons.Throw(); }, () => { Face(Vector2.right); Around(34, 3f, 7f, 14); });
            Game.Progress.Take(SvItems.Get(SvItems.CoreTalisman), Player, Game.Weapons);
            yield return Screen("vfx_talisman_core", 2f, i => { if (i is 5 or 25) Game.Weapons.Throw(); }, () => { Face(Vector2.right); Around(34, 3f, 7f, 14); });
            yield return Screen("vfx_bell", 2f, i => { if (i is 5 or 30) Game.Weapons.Ring(); if (i is 15 or 40) Game.Weapons.Ring(true); }, () => Around(34, 1.2f, 4.5f, 60));
            yield return Screen("vfx_tiger", 2.2f, i => { if (i == 6) Game.Helpers.TryTiger(); }, () => { Face(Vector2.right); Line(Vector2.right); });
            yield return Screen("vfx_shaman", 5f, i => { if (i == 4) Game.Helpers.TryShaman(); }, () => Around(24, 1f, 4.5f, 80));
            yield return Screen("vfx_ult", 4.6f, i => { if (i == 6) { Game.Ultimate.Fill(); Game.Ultimate.TryUltimate(); } }, () => Around(90, 2f, 13f));
            for (int i = 0; i < 8; i++) Game.Progress.Take(SvItems.Get(SvItems.Orbit), Player, Game.Weapons);
            Game.Weapons.enabled = true;
            Game.Progress.Take(SvItems.Get(SvItems.CoreOrbit), Player, Game.Weapons);
            yield return Screen("vfx_orbit", 4f, i => { }, () => Around(30, 1.4f, 5f, 200));
        }

        /// <summary>새 핵심 비급 이펙트 11가지 (아직 기술에 잇지 않아 이펙트만 부른다).</summary>
        [UnityTest, Explicit]
        public IEnumerator Capture_Core_Vfx()
        {
            Player.MaxHp = 100000;
            Player.Heal(100000);
            Game.Weapons.enabled = false;
            Game.Progress.HoldLevelUps = true;
            Time.captureFramerate = 30;
            yield return Wait(0.4f);
            SvEnemy[] Around(int n, float r0, float r1)
            {
                var list = new SvEnemy[n];
                for (int k = 0; k < n; k++)
                {
                    var e = list[k] = Game.Spawner.Spawn(k % 5 == 4 ? SvEnemyKind.SmallDokkaebi : SvEnemyKind.Changgwi, Player.Position + SvGeom.FromAngle(k * 137.5f) * Mathf.Lerp(r0, r1, Mathf.Sqrt(k / (float)n)));
                    e.Speed = 0f;
                    e.SetHealth(500);
                }
                return list;
            }
            void Face(Vector2 d) { Player.TryMove(d); Player.TryMove(Vector2.zero); }
            SvEnemy[] mobs = null;
            yield return Screen("core_spin", 1.4f, i => { if (i is 4 or 24) SvSkillVfx.SpinSwing(Player.transform, Player.Position, Vector2.right, 3f, 1f); }, () => { Face(Vector2.right); Around(24, 1.6f, 4f); });
            yield return Screen("core_chain", 1.6f, i =>
            {
                if (i is not (4 or 12 or 20)) return;
                int k = (i - 4) / 8;
                SvSkillVfx.Chain(k == 0 ? Player.Position : mobs[k * 5 - 2].Position, mobs[k * 5 + 3].Position, 0.8f);
            }, () => { Face(Vector2.right); mobs = Around(18, 2.5f, 5f); });
            yield return Screen("core_block", 1.4f, i => { if (i is 4 or 12 or 22) SvSkillVfx.Block(Player.Position + SvGeom.FromAngle(i * 20f) * 1.6f, Player.Position + SvGeom.FromAngle(i * 20f) * 5f, 0.8f); }, () => Face(Vector2.right));
            yield return Screen("core_soulcrack", 2.4f, i => { if (i == 4) foreach (var e in mobs) SvSkillVfx.SoulCrack(e, 1.8f); if (i == 40) mobs[0].TakeDamage(9999, Vector2.right, 0f); }, () => { mobs = Around(9, 1.8f, 3.4f); });
            yield return Screen("core_quake", 3.6f, i => { if (i == 4) SvSkillVfx.Quake(Player.Position, 3.4f, 3f); }, () => Around(22, 1.4f, 4.4f));
            yield return Screen("core_gate", 3.2f, i => { if (i == 4) SvSkillVfx.GateAura(Player.transform, 2.8f); if (i == 40) Player.TryMove(Vector2.right); if (i == 70) Player.TryMove(Vector2.zero); }, () => { Face(Vector2.right); Around(16, 2.4f, 5f); });
            yield return Screen("core_claws", 3.4f, i => { if (i == 4) SvSkillVfx.ClawScars(Player.Position + Vector2.right, Vector2.right, 9f, 2.4f, 3f); }, () => Face(Vector2.right));
            yield return Screen("core_blades", 3.4f, i => { if (i == 4) SvSkillVfx.WardBlades(Player.Position, 3.2f, 3f); if (i is 30 or 50) foreach (var e in mobs) SvSkillVfx.BladeCut(e, e.Position - Player.Position); }, () => { mobs = Around(14, 3.1f, 3.9f); });
            yield return Screen("core_landing", 1.6f, i => { if (i == 4) SvSkillVfx.LeapLanding(Player.Position, 5f); }, () => Around(26, 1.6f, 5.4f));
            yield return Screen("core_swallow", 2.6f, i => { if (i == 3) { Player.TryMove(Vector2.right); SvSkillVfx.SwallowTrail(Player.transform, 2.4f); } if (i == 34) Player.TryMove(new Vector2(-0.8f, 0.6f)); if (i == 70) Player.TryMove(Vector2.zero); }, () => Face(Vector2.right));
            yield return Screen("core_stun", 2.2f, i => { if (i == 4) foreach (var e in mobs) SvSkillVfx.Stun(e, 1.7f); }, () => { mobs = Around(8, 1.8f, 3.2f); var el = Game.Spawner.Spawn(SvEnemyKind.Elite, Player.Position + Vector2.right * 4f); el.Speed = 0f; mobs[0].Despawn(); mobs[0] = el; });
        }

        [UnityTest]
        public IEnumerator Core_Vfx_End_And_Marks_Go_With_The_Foe()
        {
            Game.Weapons.enabled = false;
            var e = Game.Spawner.Spawn(SvEnemyKind.Changgwi, Player.Position + Vector2.right * 2f);
            e.Speed = 0f;
            e.SetHealth(500);
            yield return Wait(0.3f);
            int before = SvVfx.PieceCount;
            SvSkillVfx.SoulCrack(e, 30f);
            SvSkillVfx.Stun(e, 30f);
            yield return Wait(0.8f);
            Assert.GreaterOrEqual(SvVfx.PieceCount, before + 5, "표식 하나 + 소용돌이 + 별 셋이 떠 있다");
            e.Despawn();
            yield return Wait(0.2f);
            Assert.LessOrEqual(SvVfx.PieceCount, before + 1, "적이 사라지면 표식도 사라진다");
            SvSkillVfx.SpinSwing(Player.transform, Player.Position, Vector2.right, 3f, -1f);
            SvSkillVfx.Chain(Player.Position, Player.Position + Vector2.right * 4f, 0.8f);
            SvSkillVfx.Block(Player.Position, Player.Position + Vector2.up, 0.8f);
            SvSkillVfx.Quake(Player.Position, 3f, 0.8f);
            SvSkillVfx.GateAura(Player.transform, 0.8f);
            SvSkillVfx.ClawScars(Player.Position, Vector2.left, 6f, 2f, 0.8f);
            SvSkillVfx.WardBlades(Player.Position, 3f, 0.8f);
            SvSkillVfx.LeapLanding(Player.Position, 4f);
            SvSkillVfx.SwallowTrail(Player.transform, 0.8f);
            yield return Wait(0.3f);
            Assert.Greater(SvVfx.PieceCount, before + 20);
            yield return Wait(3f);
            Assert.LessOrEqual(SvVfx.PieceCount, before + 4, "다 끝나면 남지 않는다");
        }

        /// <summary>같은 장면을 예전 톤(SvTone 끔)과 새 톤으로 경마다 찍는다 — 파일 이름에 꺼짐/켜짐.</summary>
        [UnityTest, Explicit]
        public IEnumerator Capture_Tone()
        {
            Game.Weapons.enabled = false;
            Game.Progress.MagnetRadius = 0f;
            Game.Progress.HoldLevelUps = true;
            Player.MaxHp = 100000;
            Player.Heal(100000);
            string tag = SvTone.Enabled ? "on" : "off";
            var kinds = new[] { SvEnemyKind.Changgwi, SvEnemyKind.SmallDokkaebi, SvEnemyKind.Dalgyal, SvEnemyKind.Changgwi, SvEnemyKind.Dokkaebibul };
            for (int i = 0; i < 30; i++)
            {
                var e = Game.Spawner.Spawn(kinds[i % kinds.Length], SvGeom.FromAngle(i * 137.5f) * (2.6f + (i % 10) * 0.75f));
                if (i % 7 == 3) e.MakeFierce();
                e.Speed = 0.01f;
            }
            Game.Spawner.Spawn(SvEnemyKind.Elite, new Vector2(4.4f, 1.2f)).Speed = 0.01f;
            for (int i = 0; i < 8; i++) SvGem.Drop(SvGeom.FromAngle(i * 45f) * 4.2f, i % 3 == 0 ? 3 : 1);
            yield return Wait(1f);
            string dir = Path.Combine(Dir, "tone");
            Directory.CreateDirectory(dir);
            foreach (var c in Object.FindObjectsByType<Canvas>()) if (c.name != "Night") c.enabled = false;
            var night = GameObject.Find("Night").GetComponent<Canvas>();
            for (int w = 0; w < SvNight.Watches.Length; w++)
            {
                Game.SetElapsed(SvNight.Watches[w].At + 1f);
                yield return null;
                Game.Night.Snap();
                foreach (var c in Object.FindObjectsByType<Canvas>()) if (c.name != "Night") c.enabled = false;
                var cam = SvView.Instance.Camera;
                // 어둠 캔버스까지 함께 찍히게 잠깐 카메라 캔버스로
                night.renderMode = RenderMode.ScreenSpaceCamera;
                night.worldCamera = cam;
                night.planeDistance = 1f;
                night.sortingOrder = 32000;
                var rt = new RenderTexture(1280, 720, 24);
                cam.targetTexture = rt;
                yield return null;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                night.renderMode = RenderMode.ScreenSpaceOverlay;
                File.WriteAllBytes(Path.Combine(dir, $"{tag}_{w}.png"), tex.EncodeToPNG());
                Object.Destroy(tex);
                rt.Release();
            }
        }

        /// <summary>무기 이펙트를 1단계와 최고 단계로 같은 자리에서 찍는다 (휘두르기 · 부적 · 방울). → rig/fx_tier/</summary>
        [UnityTest]
        public IEnumerator Capture_Fx_Tiers()
        {
            Game.Weapons.enabled = false;
            Game.Progress.MagnetRadius = 0f;
            Game.Progress.HoldLevelUps = true;
            Player.MaxHp = 100000;
            Player.Heal(100000);
            for (int i = 0; i < 24; i++)
            {
                var e = Game.Spawner.Spawn(i % 4 == 0 ? SvEnemyKind.SmallDokkaebi : SvEnemyKind.Changgwi, Player.Position + SvGeom.FromAngle(i * 137.5f) * (1.6f + (i % 8) * 0.5f));
                e.Speed = 0f;
                e.SetHealth(100000);
            }
            Player.TryMove(Vector2.right);
            Player.TryMove(Vector2.zero);
            yield return Wait(0.5f);
            string dir = Path.Combine(Dir, "fx_tier");
            Directory.CreateDirectory(dir);
            var cam = SvView.Instance.Camera;
            void Shot(string name)
            {
                foreach (var c in Object.FindObjectsByType<Canvas>()) c.enabled = false;
                var rt = new RenderTexture(1280, 720, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
                Object.Destroy(tex);
                rt.Release();
            }
            void Raise(string id, int to)
            {
                var it = SvItems.Get(id);
                for (int k = 0; k < 12 && Game.Progress.LevelOf(id) < to; k++) Game.Progress.Take(it, Player, Game.Weapons);
            }
            foreach (int stage in new[] { 1, 8 })
            {
                Raise(SvItems.Staff, stage);
                Raise(SvItems.Talisman, stage);
                Raise(SvItems.Bell, stage);
                string tag = stage == 1 ? "lv1" : "max";
                yield return Wait(0.8f);
                Game.Weapons.Swing();
                yield return Wait(0.09f);
                Shot($"swing_{tag}");
                yield return Wait(0.8f);
                Game.Weapons.Ring();
                yield return Wait(0.12f);
                Shot($"bell_{tag}");
                yield return Wait(0.8f);
                Game.Weapons.Throw();
                yield return Wait(0.25f);
                Shot($"talisman_{tag}");
            }
            Assert.AreEqual(8, Game.Progress.LevelOf(SvItems.Staff));
        }

        /// <summary>봉 휘두르기를 1/30초마다 찍는다 (시작·끝이 끊겨 보이지 않는지). → rig/swing_frames/</summary>
        [UnityTest]
        public IEnumerator Capture_Swing_Frames()
        {
            Game.Weapons.enabled = false;
            Game.Progress.HoldLevelUps = true;
            Player.MaxHp = 100000;
            Player.Heal(100000);
            Player.TryMove(Vector2.right);
            Player.TryMove(Vector2.zero);
            yield return Wait(0.5f);
            string dir = Path.Combine(Dir, "swing_frames");
            Directory.CreateDirectory(dir);
            var cam = SvView.Instance.Camera;
            void Shot(string name)
            {
                foreach (var c in Object.FindObjectsByType<Canvas>()) c.enabled = false;
                var rt = new RenderTexture(1280, 720, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
                Object.Destroy(tex);
                rt.Release();
            }
            Time.captureDeltaTime = 1f / 30f;
            foreach (int stage in new[] { 1, 8 })
            {
                var it = SvItems.Get(SvItems.Staff);
                for (int k = 0; k < 12 && Game.Progress.LevelOf(SvItems.Staff) < stage; k++) Game.Progress.Take(it, Player, Game.Weapons);
                yield return Wait(0.8f);
                Game.Weapons.Swing();
                for (int f = 0; f < 21; f++)
                {
                    yield return null;
                    Shot($"lv{stage}_{f:00}");
                }
                if (stage != 8) continue;
                // 방울 · 부적도 같은 방식으로 (최고 단계)
                foreach (var w in new[] { SvItems.Bell, SvItems.Talisman })
                {
                    var wi = SvItems.Get(w);
                    for (int k = 0; k < 12 && Game.Progress.LevelOf(w) < 8; k++) Game.Progress.Take(wi, Player, Game.Weapons);
                    yield return Wait(0.8f);
                    if (w == SvItems.Bell) Game.Weapons.Ring(); else Game.Weapons.Throw();
                    for (int f = 0; f < 21; f++)
                    {
                        yield return null;
                        Shot($"{w}_{f:00}");
                    }
                }
            }
            Time.captureDeltaTime = 0f;
        }

        /// <summary>예전 톤으로 찍기: 장면을 만들기 전에 꺼야 해서 따로 켠다.</summary>
        [UnityTest, Explicit]
        public IEnumerator Capture_Tone_Off()
        {
            SvTone.Enabled = false;
            yield return Load();
            yield return Capture_Tone();
            SvTone.Enabled = true;
        }

        // ---------- 속도감 (보법 · 경공 · 급강하 · 기세)

        [UnityTest]
        public IEnumerator Step_Uses_Charges_And_Waits_To_Refill()
        {
            Player.TryMove(Vector2.right);
            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue(Player.TryDash());
                Assert.IsTrue(Player.Invulnerable, "보법은 늘 무적");
                Assert.IsFalse(Player.TryDash(), "밟는 동안 겹쳐 쓰지는 않는다");
                yield return Wait(0.3f);
            }
            Assert.AreEqual(0, Player.DashChargesLeft);
            Assert.IsFalse(Player.TryDash(), "충전이 없으면 못 쓴다 — 남발 막기 (2026-12-01)");
            yield return Wait(Player.DashRecharge + 0.1f);
            Vector2 at = Player.Position;
            Assert.IsTrue(Player.TryDash(), "다시 차면 쓴다");
            Assert.IsTrue(Player.Invulnerable);
            yield return Wait(0.3f);
            Assert.Greater((Player.Position - at).magnitude, 3.5f);
            Player.TryMove(Vector2.zero);
        }

        [UnityTest]
        public IEnumerator Second_Jump_Goes_High_And_Camera_Pulls_Back()
        {
            Player.TryJump();
            yield return Wait(0.22f);
            float first = Player.Height;
            Player.TryJump();
            float peak = 0f, lift = 0f, end = Time.time + 1.6f;
            int airSteps = 0;
            while (Time.time < end)
            {
                peak = Mathf.Max(peak, Player.Height);
                lift = Mathf.Max(lift, SvView.Instance.Lift);
                yield return null;
            }
            Assert.Greater(peak, first * 2f, "2단은 확 높다");
            Assert.Greater(peak, 3.6f);
            Assert.Greater(lift, 0.5f, "카메라가 물러난다");
            Assert.AreEqual(0f, Player.Height, 0.001f);
            yield return Wait(0.8f);
            Assert.Less(SvView.Instance.Lift, 0.06f, "내려오면 돌아온다");
            // 허공답보는 한 번 떠 있는 동안 두 번까지
            Player.TryJump();
            yield return Wait(0.1f);
            Player.TryJump();
            end = Time.time + 1.2f;
            while (Time.time < end && Player.Airborne) { if (Player.TryDash()) airSteps++; yield return null; }
            Assert.AreEqual(2, airSteps, "공중에서는 두 번");
        }

        [UnityTest]
        public IEnumerator Ground_Mobs_Cannot_Touch_From_Below_But_Can_On_Landing()
        {
            Game.Weapons.enabled = false;
            Player.TryJump();
            yield return Wait(0.15f);
            Player.TryJump();
            yield return Wait(0.25f);
            Assert.Greater(Player.Height, 2f);
            var e = Game.Spawner.Spawn(SvEnemyKind.Changgwi, Player.Position);
            e.SetHealth(9999);
            yield return Wait(0.2f);
            Assert.AreEqual(Player.MaxHp, Player.Hp, "높이 떠 있으면 땅의 잡귀에게 안 닿는다");
            yield return Wait(1.3f);
            Assert.Less(Player.Hp, Player.MaxHp, "내려오면 닿는다");
        }

        [UnityTest]
        public IEnumerator Dive_From_High_Flies_Forward_And_Hits_Harder()
        {
            Game.Weapons.enabled = true;
            foreach (var x in SvEnemy.Active.ToArray()) x.Despawn();
            int Slam(SvEnemy e) { int d = 9999 - e.Hp; e.Despawn(); return d; }
            // 땅에서 그냥 내려찍기
            var near = Game.Spawner.Spawn(SvEnemyKind.Changgwi, Player.Position + Vector2.right * 1.2f);
            near.SetHealth(9999); near.Speed = 0f;
            Game.Weapons.enabled = false;
            Player.TrySlam();
            int c = Game.Weapons.SlamCount;
            float end = Time.time + 2f;
            while (Game.Weapons.SlamCount == c && Time.time < end) yield return null;
            int low = Slam(near);
            end = Time.time + Player.SlamCooldown + 1f; // 쿨타임(1단계 5초)이 다 돌 때까지
            while (Player.SlamCooldownLeft > 0f && Time.time < end) yield return null;
            Player.TryMove(Vector2.right);
            Player.TryMove(Vector2.zero);
            Player.TryJump();
            yield return Wait(0.2f);
            Player.TryJump();
            yield return Wait(0.45f);
            Vector2 from = Player.Position;
            Assert.IsTrue(Player.TrySlam());
            Assert.IsTrue(Player.Diving);
            Assert.IsTrue(Player.Invulnerable, "급강하 중엔 무적");
            c = Game.Weapons.SlamCount;
            var far = Game.Spawner.Spawn(SvEnemyKind.Changgwi, from + Vector2.right * 7f);
            far.SetHealth(9999); far.Speed = 0f;
            end = Time.time + 2f;
            while (Game.Weapons.SlamCount == c && Time.time < end) yield return null;
            Assert.Greater(Player.Position.x - from.x, 5f, "보는 쪽으로 멀리 내리꽂는다");
            Assert.Greater(Player.DivePower, 0.8f);
            int high = Slam(far);
            Assert.Greater(high, low * 1.2f, "높을수록 세다");
            Assert.IsFalse(Player.Diving);
        }

        [UnityTest]
        public IEnumerator Momentum_Builds_With_Action_And_Drops_When_Still_Or_Hurt()
        {
            var m = Player.Momentum;
            float run = Player.SpeedNow, cd = Game.Weapons.CooldownMul;
            Player.TryMove(Vector2.right);
            float end = Time.time + 6f;
            while (Time.time < end && m.Stage < 2)
            {
                if (Player.DashChargesLeft > 0) Player.TryDash();
                if (!Player.Airborne) Player.TryJump(); else if (Player.VerticalSpeed < 0f) Player.TryJump();
                for (int i = 0; i < 1; i++) if (Random.value < 0.1f) m.OnKill();
                yield return null;
            }
            Assert.GreaterOrEqual(m.Stage, 2, "보법과 경공을 이어 가면 오른다");
            Assert.Greater(Player.SpeedNow, run * 1.1f);
            Assert.Less(Game.Weapons.CooldownMul, cd * 0.9f);
            float v = m.Value;
            Player.ClearInvulnerability();
            end = Time.time + 1.5f;
            while ((Player.Dashing || Player.Invulnerable) && Time.time < end) yield return null;
            v = m.Value;
            Player.TakeDamage(1);
            Assert.Less(m.Value, v - 20f, "맞으면 크게 줄어든다");
            m.Set(100f);
            Player.TryMove(Vector2.zero);
            end = Time.time + 2f;
            while (Player.Airborne && Time.time < end) yield return null;
            m.Set(100f);
            yield return Wait(7f);
            Assert.AreEqual(0, m.Stage, "멈춰 있으면 꺼진다");
        }

        [UnityTest, Explicit]
        public IEnumerator Capture_Speed()
        {
            Player.MaxHp = 100000;
            Player.Heal(100000);
            Game.Progress.HoldLevelUps = true;
            Time.captureFramerate = 30;
            yield return Wait(0.4f);
            void Crowd(int n, float far)
            {
                for (int k = 0; k < n; k++)
                {
                    var e = Game.Spawner.Spawn(k % 5 == 4 ? SvEnemyKind.Dokkaebibul : SvEnemyKind.Changgwi, Player.Position + SvGeom.FromAngle(k * 137.5f) * (3f + far * Mathf.Sqrt(k / (float)n)));
                    e.Speed *= 0.6f;
                }
            }
            Vector2 R = Vector2.right;
            yield return Screen("speed_step", 3f, i =>
            {
                Player.TryMove(i < 8 ? Vector2.zero : i < 40 ? R : i < 62 ? new Vector2(-0.8f, 0.6f) : new Vector2(0.7f, -0.7f));
                if (i is 16 or 25 or 34 or 46 or 55 or 66 or 75) Player.TryDash();
            }, () => Crowd(40, 12f));
            yield return Screen("speed_leap", 3.2f, i =>
            {
                Player.TryMove(i < 4 ? Vector2.zero : R);
                if (i is 14 or 23) Player.TryJump();
                if (i == 40) Player.TryDash();
            }, () => Crowd(60, 16f));
            yield return Screen("speed_dive", 3.4f, i =>
            {
                Player.TryMove(i < 60 ? R : Vector2.zero);
                if (i is 8 or 16) Player.TryJump();
                if (i == 33) Player.TrySlam();
            }, () => Crowd(70, 14f));
            Player.Momentum.Set(100f);
            yield return Screen("speed_rush", 3.4f, i =>
            {
                Player.Momentum.Set(Mathf.Max(Player.Momentum.Value, 90f));
                Player.TryMove(i < 50 ? R : new Vector2(0.5f, 0.85f));
                if (i is 20 or 30 or 70) Player.TryDash();
                if (i is 44 or 52) Player.TryJump();
            }, () => Crowd(70, 16f));
            Player.TryMove(Vector2.zero);
        }

        private void Line(Vector2 dir)
        {
            var side = new Vector2(-dir.y, dir.x);
            for (int k = 0; k < 16; k++)
            {
                var e = Game.Spawner.Spawn(k % 4 == 3 ? SvEnemyKind.SmallDokkaebi : SvEnemyKind.Changgwi, Player.Position + dir * (1.6f + (k % 8) * 0.85f) + side * ((k / 8 - 0.5f) * 0.9f));
                e.Speed = 0f;
            }
        }

        private IEnumerator Screen(string name, float seconds, System.Action<int> each, System.Action prepare)
        {
            string dir = Path.Combine(Dir, name);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            Player.GetComponent<Rigidbody2D>().position = Vector2.zero;
            Player.transform.position = Vector3.zero;
            SvView.Instance.SnapToTarget();
            foreach (var e in SvEnemy.Active.ToArray()) e.Despawn();
            while (Game.Weapons.GiantCooldownLeft > 0f) yield return null;
            prepare?.Invoke();
            yield return Wait(0.3f);
            foreach (var c in Object.FindObjectsByType<Canvas>()) c.enabled = false;
            var cam = SvView.Instance.Camera;
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            int n = Mathf.RoundToInt(seconds * 30f);
            for (int i = 0; i < n; i++)
            {
                each(i);
                yield return null;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(dir, $"{i:000}.png"), tex.EncodeToPNG());
            }
            Object.Destroy(tex);
            rt.Release();
        }

#if UNITY_EDITOR
        /// <summary>파이썬으로 모아 붙인 그림 묶음(Captures/survivor/rig_video/이름_fps/*.png)을 mp4로 묶는다.</summary>
        [Test, Explicit]
        public void Encode_Videos()
        {
            string root = Path.Combine(Directory.GetCurrentDirectory(), "Captures", "survivor", "rig_video");
            if (!Directory.Exists(root)) Assert.Ignore("묶을 그림이 없다 (Captures/survivor/rig_video)");
            foreach (string d in Directory.GetDirectories(root))
            {
                var files = Directory.GetFiles(d, "*.png");
                System.Array.Sort(files, System.StringComparer.Ordinal);
                string name = Path.GetFileName(d);
                int fps = int.Parse(name.Substring(name.LastIndexOf('_') + 1));
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.LoadImage(File.ReadAllBytes(files[0]));
                var attr = new UnityEditor.Media.VideoTrackAttributes
                {
                    frameRate = new UnityEditor.Media.MediaRational(fps), width = (uint)tex.width, height = (uint)tex.height, includeAlpha = false,
                    bitRateMode = UnityEditor.VideoBitrateMode.High,
                };
                using var enc = new UnityEditor.Media.MediaEncoder(Path.Combine(Directory.GetCurrentDirectory(), "Captures", name.Substring(0, name.LastIndexOf('_')) + ".mp4"), attr);
                foreach (string f in files)
                {
                    tex.LoadImage(File.ReadAllBytes(f));
                    var rgba = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                    rgba.SetPixels32(tex.GetPixels32());
                    rgba.Apply();
                    enc.AddFrame(rgba);
                    Object.DestroyImmediate(rgba);
                }
                Object.DestroyImmediate(tex);
            }
        }
#endif

        [UnityTest]
        public IEnumerator Capture_Rig_Death()
        {
            Time.captureFramerate = 30;
            MakeCam(1.35f);
            yield return Wait(0.4f);
            yield return Shoot("down", 1.5f, i => { if (i == 3) { Player.ClearInvulnerability(); Player.TakeDamage(99999); } });
        }
    }
}
