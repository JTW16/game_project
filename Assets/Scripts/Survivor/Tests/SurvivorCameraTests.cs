using System.Collections;
using System.IO;
using NUnit.Framework;
using ParryRL.Survivor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ParryRL.Tests
{
    /// <summary>카메라 연출(SvCameraDirector): 끝나면 제자리로 돌아오는지 + 연출마다 영상 찍기 (2026-12-07 시험).</summary>
    public class SurvivorCameraTests
    {
        private const string ScenePath = "Assets/Scenes/Survivor.unity";
        private static string Dir => Path.Combine(Directory.GetCurrentDirectory(), "Captures", "survivor", "camera");

        private SvGame Game => SvGame.Instance;
        private SvPlayer Player => SvPlayer.Instance;

        [UnitySetUp]
        public IEnumerator Load()
        {
            SvGame.AutoSpawn = false;
            SvGame.ShowTitle = false;
            SvPlayer.LeapCooldownOverride = 0f;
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
            SvPlayer.LeapCooldownOverride = null;
            SvGame.AutoSpawn = true;
            SvGame.ShowTitle = true;
            SvGame.SkipCinematics = false;
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            for (int i = 0; i < SvCameraDirector.On.Length; i++) SvCameraDirector.On[i] = true;
            SvCameraDirector.StopAll();
        }

        private static IEnumerator Real(float s)
        {
            float end = Time.realtimeSinceStartup + s;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest]
        public IEnumerator Camera_Shots_Return_To_Rest()
        {
            Player.MaxHp = 100000;
            Player.Heal(100000);
            Game.Spawner.Spawn(SvEnemyKind.Changgwi, Player.Position + new Vector2(5f, 1f)).Speed = 0f;
            yield return Real(0.2f);
            var view = SvView.Instance;
            Quaternion rest = view.transform.rotation;
            for (int i = 0; i <= (int)SvShot.Night; i++)
            {
                var id = (SvShot)i;
                SvCameraDirector.Preview(id);
                Assert.IsTrue(SvCameraDirector.Playing(id), $"{id}: 연출이 걸리지 않았다");
                // 도중엔 카메라가 실제로 움직인다
                yield return Real(0.5f);
                bool moved = Quaternion.Angle(view.transform.rotation, rest) > 0.5f || Mathf.Abs(SvCameraDirector.Zoom - 1f) > 0.02f || SvCameraDirector.FocusWeight > 0.05f;
                Assert.IsTrue(moved, $"{id}: 카메라가 그대로다");
                float until = Time.realtimeSinceStartup + 6f;
                while (SvCameraDirector.Playing(id) && Time.realtimeSinceStartup < until) yield return null;
                Assert.IsFalse(SvCameraDirector.Playing(id), $"{id}: 끝나지 않는다");
                yield return null;
                Assert.AreEqual(1f, SvCameraDirector.Zoom, 0.001f, $"{id}: 거리가 안 돌아왔다");
                Assert.AreEqual(1f, SvCameraDirector.Speed, 0.001f, $"{id}: 게임 속도가 안 돌아왔다");
                Assert.Less(Quaternion.Angle(view.transform.rotation, rest), 0.6f, $"{id}: 각도가 안 돌아왔다"); // 2단 점프 기울기 여유
                Assert.AreEqual(40f, view.Tilt, 0.5f, $"{id}: 기울기가 안 돌아왔다");
            }
        }

        [UnityTest]
        public IEnumerator Kill_And_Transform_Shots_Do_Not_Spin()
        {
            // 2026-12-08 사용자 결정: 보스 처치 · 정예 처치 · 보스 변신은 화면을 돌리거나 기울이지 않는다
            Player.MaxHp = 100000;
            Player.Heal(100000);
            Game.Spawner.Spawn(SvEnemyKind.Changgwi, Player.Position + new Vector2(5f, 1f)).Speed = 0f;
            yield return Real(0.2f);
            foreach (var id in new[] { SvShot.EliteKill, SvShot.BossTransform, SvShot.BossKill })
            {
                SvCameraDirector.Preview(id);
                float until = Time.realtimeSinceStartup + 6f;
                while (SvCameraDirector.Playing(id) && Time.realtimeSinceStartup < until)
                {
                    Assert.AreEqual(0f, SvCameraDirector.Yaw, 0.001f, $"{id}: 화면이 돈다");
                    Assert.AreEqual(0f, SvCameraDirector.Roll, 0.001f, $"{id}: 화면이 기운다");
                    yield return null;
                }
            }
        }

        [UnityTest]
        public IEnumerator Shots_Off_Leave_The_Camera_Alone()
        {
            for (int i = 0; i < SvCameraDirector.On.Length; i++) SvCameraDirector.On[i] = false;
            SvCameraDirector.Play(SvShot.RunStart);
            SvCameraDirector.Play(SvShot.Night);
            Assert.IsFalse(SvCameraDirector.Busy, "꺼진 연출이 걸렸다");
            yield return null;
            Assert.AreEqual(1f, SvCameraDirector.Zoom, 0.001f);
        }

#if UNITY_EDITOR
        /// <summary>연출마다 1280×720 30fps mp4 (Captures/survivor/camera/*.mp4) + 0.2초마다 그림 한 장.</summary>
        [UnityTest, Explicit]
        public IEnumerator Capture_Camera_Shots()
        {
            Player.MaxHp = 100000;
            Player.Heal(100000);
            Game.Progress.HoldLevelUps = true;
            // captureFramerate는 쓰지 않는다: 연출 · 컷신은 실제 시계(unscaledTime)로 흘러서, 찍는 속도와 어긋난다 → 실제 1/30초마다 한 장
            if (Directory.Exists(Dir)) Directory.Delete(Dir, true);
            Directory.CreateDirectory(Dir);
            Vector2 R = Vector2.right;
            yield return Shot("00_base", 3f, i => Player.TryMove(i < 50 ? R : Vector2.zero), null);
            yield return Shot("01_run_start", 3.2f, i => { if (i == 3) SvCameraDirector.Play(SvShot.RunStart); }, null);
            yield return Shot("03_ultimate", 2.8f, i => { if (i == 8) { Game.Ultimate.Fill(); Game.Ultimate.TryUltimate(); } }, null);
            SvEnemy elite = null;
            yield return Shot("04_elite_kill", 2.4f, i => { if (i == 15 && elite != null) elite.TakeDamage(999999, R, 0f); },
                () => { elite = Game.Spawner.Spawn(SvEnemyKind.Elite, Player.Position + new Vector2(4f, 0.5f)); elite.Speed = 0f; });
            yield return Shot("08_death", 2.6f, i => { if (i == 8) SvCameraDirector.Play(SvShot.Death); }, null);
            SvCameraDirector.StopAll();
            yield return Shot("09_gate_open", 3f, i => { if (i == 6) Game.OnGateOpened(0); }, null);
            yield return Shot("10_night", 3.8f, i => { if (i == 6) SvCameraDirector.Play(SvShot.Night); }, null);
            yield return Shot("11_leap_tilt", 3f, i => { Player.TryMove(R); if (i is 10 or 19) Player.TryJump(); }, null);
            yield return Shot("12_look_ahead", 3.4f, i =>
            {
                Player.TryMove(i < 40 ? R : i < 70 ? new Vector2(-0.7f, 0.7f) : Vector2.zero);
                if (i is 20 or 50) Player.TryDash();
            }, null);
            Player.TryMove(Vector2.zero);
            // 보스는 마지막에 (처치하면 결과 화면으로 넘어간다)
            SvGame.SkipCinematics = false;
            yield return Shot("05_boss_entrance", 5.4f, i => { if (i == 6) Game.Spawner.SpawnBoss(); }, null);
            SvGame.SkipCinematics = true;
            var boss = SvEnemy.Active.Find(e => e.IsBoss);
            if (boss != null) boss.Speed = 0f;
            yield return Shot("06_boss_transform", 3.2f, i =>
            {
                if (i == 6 && boss != null) boss.TakeDamage(boss.Hp - boss.MaxHp / 2 + 5, R, 0f); // 절반 아래로 → 변신
            }, null, keepFoes: true);
            yield return Shot("07_boss_kill", 3.4f, i => { if (i is 6 or 9 or 12 && boss != null && boss.Hp > 0) boss.TakeDamage(9999999, R, 0f); }, null, keepFoes: true);
        }

        private void Crowd(int n)
        {
            for (int k = 0; k < n; k++)
            {
                var e = Game.Spawner.Spawn(k % 5 == 4 ? SvEnemyKind.Dokkaebibul : SvEnemyKind.Changgwi, Player.Position + SvGeom.FromAngle(k * 137.5f) * (4f + 12f * Mathf.Sqrt(k / (float)n)));
                e.Speed *= 0.4f;
            }
        }

        private IEnumerator Shot(string name, float seconds, System.Action<int> each, System.Action prepare, bool keepFoes = false)
        {
            SvCameraDirector.StopAll();
            if (!keepFoes)
            {
                Player.GetComponent<Rigidbody2D>().position = Vector2.zero;
                Player.transform.position = Vector3.zero;
                foreach (var e in SvEnemy.Active.ToArray()) e.Despawn();
                Crowd(50);
            }
            SvView.Instance.SnapToTarget();
            prepare?.Invoke();
            yield return null;
            yield return null;
            var cam = SvView.Instance.Camera;
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGBA32, false);
            var attr = new UnityEditor.Media.VideoTrackAttributes
            {
                frameRate = new UnityEditor.Media.MediaRational(30), width = 1280, height = 720, includeAlpha = false,
                bitRateMode = UnityEditor.VideoBitrateMode.High,
            };
            using (var enc = new UnityEditor.Media.MediaEncoder(Path.Combine(Dir, name + ".mp4"), attr))
            {
                int n = Mathf.RoundToInt(seconds * 30f);
                float t0 = Time.realtimeSinceStartup;
                for (int i = 0; i < n; i++)
                {
                    each(i);
                    do yield return null; while (Time.realtimeSinceStartup < t0 + (i + 1) / 30f);
                    foreach (var c in Object.FindObjectsByType<Canvas>()) if (c.renderMode == RenderMode.ScreenSpaceOverlay) c.enabled = false;
                    cam.targetTexture = rt;
                    cam.Render();
                    cam.targetTexture = null;
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    enc.AddFrame(tex);
                    if (i % 6 == 0) File.WriteAllBytes(Path.Combine(Dir, $"{name}_{i:000}.jpg"), tex.EncodeToJPG(85));
                }
            }
            Object.Destroy(tex);
            rt.Release();
        }
#endif
    }
}
