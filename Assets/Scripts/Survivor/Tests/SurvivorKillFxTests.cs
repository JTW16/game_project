using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ParryRL.Survivor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ParryRL.Tests
{
    /// <summary>처치 이펙트: 새 입자 이펙트를 쓸 수 있으면 옛 처치 불꽃 그림은 겹쳐 나오지 않는다.</summary>
    public class SurvivorKillFxTests
    {
        private const string ScenePath = "Assets/Scenes/Survivor.unity";

        private SvGame Game => SvGame.Instance;
        private SvPlayer Player => SvPlayer.Instance;

        [UnitySetUp]
        public IEnumerator Load()
        {
            SvGame.AutoSpawn = false;
            SvGame.ShowTitle = false;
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
            SvGame.AutoSpawn = true;
            SvGame.ShowTitle = true;
            SvGame.SkipCinematics = false;
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Kill_Does_Not_Stack_The_Old_Burst_On_The_New_One()
        {
            if (!SvVfx.Ready) Assert.Ignore("입자 이펙트를 못 쓰는 환경");
            Time.captureFramerate = 60;
            var foes = new SvEnemy[6];
            for (int i = 0; i < foes.Length; i++)
            {
                foes[i] = Game.Spawner.Spawn(SvEnemyKind.Changgwi, Player.Position + SvGeom.FromAngle(i * 60f) * 2.6f);
                foes[i].Speed = 0f;
            }
            for (int i = 0; i < 20; i++) yield return null;
            foreach (var e in foes) e.TakeDamage(99999, Vector2.right, 0f);
            for (int i = 0; i < 8; i++) yield return null;

            var old = Game.Art.fxKillBurst.Concat(Game.Art.fxKillBurstB).Where(s => s != null).ToHashSet();
            int stacked = Object.FindObjectsByType<SpriteRenderer>().Count(r => r.enabled && r.sprite != null && old.Contains(r.sprite));
            Shoot("kill_fx");
            Assert.AreEqual(0, stacked, "옛 처치 불꽃이 새 이펙트 위에 겹쳐 나왔다");
        }

        private static void Shoot(string name)
        {
            var cam = Camera.main;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            string dir = Path.Combine(Directory.GetCurrentDirectory(), "Captures", "survivor");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
        }
    }
}
