using System.Collections.Generic;
using UnityEngine;

namespace ParryRL.Survivor
{
    /// <summary>
    /// 판 안의 성장: 경험치 · 레벨 · 무기와 비급의 단계. 레벨이 오르면 <see cref="LevelUpsPending"/>가 늘고 게임이 카드 창을 띄운다.
    /// 비급의 수치 효과(이동 속도·체력·줍기 범위 등)는 카드를 받을 때마다 여기서 다시 계산해 넣는다.
    /// </summary>
    public class SvProgress : MonoBehaviour
    {
        [SerializeField] private float magnetRadius = 2.6f;

        public int Level { get; private set; } = 1;
        public int Exp { get; private set; }
        public int LevelUpsPending { get; private set; }
        public float MagnetRadius { get => _magnetBase * MagnetMul * EarlyMagnetMul; set { _magnetBase = value; MagnetMul = 1f; } }
        /// <summary>초반엔 보석 줍는 범위가 넓다 (0분 ×1.25 → 3분 ×1, 2026-12-03 숨은 도움, 가안).</summary>
        private static float EarlyMagnetMul => SvSpawner.Instance != null ? 1f + 0.25f * SvSpawner.Instance.EarlyEase : 1f;
        public int ExpToNext => ExpFor(Level);
        /// <summary>얻은 순서대로 (화면의 칸 순서).</summary>
        public IReadOnlyList<string> Owned => _order;

        private readonly Dictionary<string, int> _levels = new();
        private readonly List<string> _order = new();
        private float _magnetBase;
        private float MagnetMul { get; set; } = 1f;
        // 비급을 받기 전 기본값 (가안 수치는 각 컴포넌트 인스펙터)
        private float _baseSpeed, _baseDash, _baseParry, _baseCounterR;
        private int _baseCounterDmg;
        private bool _captured;

        /// <summary>
        /// 다음 레벨까지 필요한 경험치 (가안). 보석 값이 밤마다 ×3까지 오르므로 제곱 항으로 레벨이 높을수록 더디게 한다.
        /// 2026-11-26 사용자 결정 "레벨업이 느림" → 목표 1분 Lv4 · 3분 Lv8 · 5분 Lv12 · 9분 Lv18 (누적 약 60~65%로, 기획 docs/2026-11-26_난이도_성장_기획.md).
        /// 전에는 8 + 5(L−1) + (L−1)²/2 (2026-11-18), 그 전엔 8 + 4(L−1) + (L−1)²/5.
        /// 2026-12-03 사용자 결정 "초반 몹 수를 줄이고 경험치를 맞추자": 초반 몹 수를 약 20% 줄인 만큼 레벨 6까지 요구량 ×0.78,
        /// 레벨 6 → 12 사이 ×0.78 → ×1로 이어 붙여 후반은 거의 그대로 (누적 Lv4 19 · Lv8 100 · Lv12 301 · Lv18 943, 가안).
        /// </summary>
        public static int ExpFor(int level)
        {
            int baseExp = 5 + (level - 1) * 3 + (level - 1) * (level - 1) / 3;
            float early = level <= 6 ? 0.78f : Mathf.Min(1f, 0.78f + 0.22f * (level - 6) / 6f);
            return Mathf.Max(1, Mathf.RoundToInt(baseExp * early));
        }

        private void Awake()
        {
            _magnetBase = magnetRadius;
            // 시작 무기는 봉 하나 (3차 피드백 사용자 결정 — 둘이면 정신없다, 부적은 레벨업 카드로)
            Grant(SvItems.Staff);
        }

        private void Grant(string id)
        {
            if (!_levels.ContainsKey(id)) _order.Add(id);
            _levels[id] = LevelOf(id) + 1;
        }

        /// <summary>시연 영상·테스트용: 경험치는 차지만 레벨은 오르지 않는다 (카드 창이 끼어들지 않게).</summary>
        public bool HoldLevelUps { get; set; }

        public void AddExp(int amount)
        {
            Exp += Mathf.Max(0, amount);
            if (HoldLevelUps) { Exp = Mathf.Min(Exp, ExpToNext - 1); return; }
            while (Exp >= ExpToNext)
            {
                Exp -= ExpToNext;
                Level++;
                LevelUpsPending++;
                Sfx.Play(SfxId.LevelUp, 0.8f);
            }
        }

        public int LevelOf(string id) => _levels.TryGetValue(id, out int v) ? v : 0;

        /// <summary>
        /// 받을 핵심 비급 창 수: 귀문지기(중간 보스)를 잡을 때마다 하나 (2026-11-26 사용자 결정 — 전에는 레벨 4 · 8 · 12 · 16).
        /// 카드 창이 비면 게임이 바로 띄운다.
        /// </summary>
        public int CoreRewardsPending { get; private set; }

        public void AddCoreReward() => CoreRewardsPending++;

        public void ConsumeCoreReward()
        {
            if (CoreRewardsPending > 0) CoreRewardsPending--;
        }

        /// <summary>그 무기의 핵심 비급을 가졌는가.</summary>
        public bool HasCore(string coreId) => LevelOf(coreId) > 0;

        /// <summary>공용 6칸에 든 수 (봉을 뺀 무기 + 기술 수련).</summary>
        public int SharedCount
        {
            get { int n = 0; foreach (var id in _order) if (SvItems.UsesShared(SvItems.Get(id))) n++; return n; }
        }

        public int Count(SvItemKind kind)
        {
            int n = 0;
            foreach (var id in _order)
                if (SvItems.Get(id)?.Kind == kind) n++;
            return n;
        }

        public void Take(SvItem item, SvPlayer player, SvWeapons weapons)
        {
            if (LevelUpsPending > 0) LevelUpsPending--;
            if (item == null) return;
            if (item.Kind == SvItemKind.Heal)
            {
                player.Heal(30);
                return;
            }
            Grant(item.Id);
            if (item.Id == SvItems.Vital)
            {
                player.MaxHp += 20;
                player.Heal(20);
            }
            Apply(player);
        }

        /// <summary>비급 단계를 플레이어·게임 수치에 반영한다 (기본값 × 배율이라 여러 번 불러도 같다).</summary>
        public void Apply(SvPlayer player)
        {
            var game = SvGame.Instance;
            if (!_captured)
            {
                _captured = true;
                _baseSpeed = player.MoveSpeed;
                _baseDash = player.DashRecharge;
                _baseParry = player.ParryWindow;
                if (game != null) { _baseCounterDmg = game.CounterDamage; _baseCounterR = game.CounterRadius; }
            }
            player.MoveSpeed = _baseSpeed * (1f + 0.08f * LevelOf(SvItems.Move));
            player.DashRecharge = _baseDash * (1f - 0.12f * LevelOf(SvItems.Wind));
            player.ParryWindow = _baseParry + 0.05f * LevelOf(SvItems.ParryBell);
            MagnetMul = 1f + 0.25f * LevelOf(SvItems.Magnet);
            if (game != null)
            {
                game.CounterDamage = Mathf.RoundToInt(_baseCounterDmg * (1f + 0.3f * LevelOf(SvItems.Counter)));
                game.CounterRadius = _baseCounterR * (1f + 0.1f * LevelOf(SvItems.Counter));
            }
        }
    }
}
