using DeepCore.Core;
using DeepCore.UI;
using UnityEngine;

namespace DeepCore.World
{
    /// <summary>
    /// Coordinates a Boss encounter (Ice Golem or Caldera Forge Queen), linking its defeat
    /// to FallenForgeAltar unlocks and cleanly clearing the HUD Boss HP bar when leaving the arena.
    /// </summary>
    public class BossArenaController : MonoBehaviour
    {
        [SerializeField] private string arenaTitle = "Frostspire Boss Arena";
        [SerializeField] private CaveMonsterAI bossMonster;
        [SerializeField] private FallenForgeAltar linkedAltar;

        public string ArenaTitle => arenaTitle;
        public CaveMonsterAI Boss => bossMonster;

        private void Awake()
        {
            if (bossMonster == null)
                bossMonster = GetComponentInChildren<CaveMonsterAI>(true);
        }

        public void Configure(string title, CaveMonsterAI boss, FallenForgeAltar altar = null)
        {
            arenaTitle = title;
            bossMonster = boss;
            linkedAltar = altar;
        }

        public void NotifyBossDefeated(CaveMonsterAI defeated)
        {
            if (defeated == null || defeated != bossMonster) return;
            HUDController.Instance?.SetBossBar(false, "", 0f, "");
            if (linkedAltar != null)
                linkedAltar.RefreshAltarState();
        }
    }
}
