using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ParryRL.Survivor
{
    /// <summary>
    /// 불러오는 화면 (2026-12-03): 시작 · 다시 하기 때 마을 길 그림 + 팁 한 줄을 잠깐 보여 주고 들판으로 넘어간다.
    /// 시작 화면에서 들판으로 툭 바뀌던 것을 자연스럽게 잇는다. 그림이 없으면 바로 넘어간다.
    /// </summary>
    public partial class SvMenus
    {
        private RectTransform _loading;
        private CanvasGroup _loadingGroup;
        private Text _loadingTip;
        public bool LoadingShown => _loading != null && _loading.gameObject.activeSelf;

        /// <summary>보여 주는 시간 (가안) — 팁 한 줄을 읽을 만큼.</summary>
        /// <summary>불러오는 화면을 쓸지 (기본 끔 — 2026-12-03 사용자 결정: 실제로 불러올 게 없어 기다리게만 한다. 실제 로딩이 생기면 켠다).</summary>
        public static bool LoadingEnabled = false;

        public static float LoadingHold = 2.4f; // 12-03 플레이 "너무 빨라 하나도 안 보임" — 1.1초에서 늘림 (가안)

        private static readonly string[] Tips =
        {
            "빨간 예고가 뜨면 Q — 맞춰 막으면 되받아친다",
            "공중에서 A를 누르면 급강하 — 높이 뛸수록 세다",
            "보법(Shift)은 무적 — 충전이 다 차면 두 번",
            "큰 귀문을 부수면 귀문지기가 나온다 — 잡으면 핵심 비급",
            "도력이 다 차면 D — 화면을 덮는 귀문봉인",
            "경공(Space)으로 높이 뜨면 땅의 잡귀에게 닿지 않는다",
        };

        private void BuildLoading()
        {
            if (_art == null || _art.loading == null) return;
            _loading = new GameObject("Loading", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            _loading.SetParent(_root, false);
            UiKit.Stretch(_loading);
            var bg = _loading.GetComponent<Image>();
            bg.sprite = _art.loading;
            bg.preserveAspect = false;
            bg.color = new Color(0.8f, 0.8f, 0.8f);
            _loadingGroup = _loading.gameObject.AddComponent<CanvasGroup>();
            var shade = UiKit.Image("Shade", _loading, new Color(0f, 0f, 0f, 0.7f));
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = new Vector2(1f, 0f);
            shade.rectTransform.pivot = new Vector2(0.5f, 0f);
            shade.rectTransform.offsetMin = Vector2.zero;
            shade.rectTransform.offsetMax = new Vector2(0f, 160f);
            _loadingTip = Label(_loading, "", 28, new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(1400f, 44f), TextAnchor.MiddleCenter, new Color(0.95f, 0.92f, 0.85f));
            SvFonts.Apply(_loading);
            _loading.gameObject.SetActive(false);
        }

        /// <summary>불러오는 화면을 띄우고 then을 부른 뒤 걷는다.</summary>
        public void ShowLoading(System.Action then)
        {
            if (_loading == null || !LoadingEnabled) { then?.Invoke(); return; }
            StartCoroutine(LoadingRoutine(then));
        }

        private IEnumerator LoadingRoutine(System.Action then)
        {
            _loading.SetAsLastSibling();
            _loading.gameObject.SetActive(true);
            _loadingTip.text = Tips[Random.Range(0, Tips.Length)];
            for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime) { _loadingGroup.alpha = t / 0.2f; yield return null; }
            _loadingGroup.alpha = 1f;
            _main.gameObject.SetActive(false);
            _result.gameObject.SetActive(false);
            // 다 보여 준 뒤에 판을 연다 — 판을 열면 시작 컷신(층 115)이 메뉴(110) 위로 바로 덮어 이 화면이 거의 안 보였다 (12-03)
            yield return new WaitForSecondsRealtime(LoadingHold);
            then?.Invoke();
            yield return null;
            for (float t = 0f; t < 0.35f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f)) { _loadingGroup.alpha = 1f - t / 0.35f; yield return null; }
            _loading.gameObject.SetActive(false);
        }
    }
}
