using UnityEngine;

namespace ParryRL.Survivor
{
    /// <summary>
    /// 켜질 때마다 짧게 서서히 나타난다 (메뉴 · 카드 창이 툭 튀어나오지 않게 — 2026-12-01 출시 퀄리티 기준 "전환 0.15~0.3초").
    /// 멈춘 동안에도 돌아가게 실제 시간으로 잰다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class SvFadeIn : MonoBehaviour
    {
        public float Seconds = 0.18f; // 가안
        private CanvasGroup _group;
        private float _at;
        private bool _done;

        public static void Add(GameObject go, float seconds = 0.18f)
        {
            if (go.GetComponent<CanvasGroup>() == null) go.AddComponent<CanvasGroup>();
            go.AddComponent<SvFadeIn>().Seconds = seconds;
        }

        private void OnEnable()
        {
            _group ??= GetComponent<CanvasGroup>();
            _at = Time.unscaledTime;
            _done = false;
            _group.alpha = 0f;
        }

        private void Update()
        {
            if (_done) return;
            float k = Mathf.Clamp01((Time.unscaledTime - _at) / Mathf.Max(0.01f, Seconds));
            _group.alpha = 1f - (1f - k) * (1f - k);
            _done = k >= 1f;
        }
    }
}
