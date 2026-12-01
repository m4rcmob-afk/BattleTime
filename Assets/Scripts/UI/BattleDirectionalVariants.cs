using UnityEngine;

namespace BattleTime.UI
{
    public sealed partial class FirstBattleTurn
    {
        // Rotate in normalized arena space so both orientations have the same
        // crossing time and proportion of safe space in the wide battle box.
        private bool rotatePattern;
        private const float ArenaAspect = 350f / 780f;
        public static Vector2 TurnAttackAxis(Vector2 value) => new Vector2(-value.y / ArenaAspect, value.x * ArenaAspect);
        public static Vector2 TurnAttackSize(Vector2 value) => new Vector2(value.y / ArenaAspect, value.x * ArenaAspect);
        private bool UsesVerticalVariant(AttackPattern pattern, int serial)
        {
            if ((round + serial) % 2 != 0) return false;
            switch (pattern)
            {
                case AttackPattern.Rain: case AttackPattern.FallingBlades:
                case AttackPattern.Scissors: case AttackPattern.ReturnDaggers:
                case AttackPattern.CrescentLanes: case AttackPattern.SwordTunnel:
                case AttackPattern.SweepBars: case AttackPattern.ColorGates:
                case AttackPattern.DaggerWeave: case AttackPattern.StarCorridor:
                case AttackPattern.Crossfire: case AttackPattern.RoyalPincer:
                case AttackPattern.ThroneCrush: return true;
                default: return false;
            }
        }
        private void Queue(Cue cue)
        {
            rotatePattern = UsesVerticalVariant(cue.pattern, cue.serial);
            try { QueueCore(cue); }
            finally { rotatePattern = false; }
        }
        private void Release(Job job)
        {
            rotatePattern = UsesVerticalVariant(job.pattern, job.index);
            try { ReleaseCore(job); }
            finally { rotatePattern = false; }
        }
        private bool HorizontalPillars(int cycle) => (cycle + round) % 2 == 0;
        private void SupportShot(int boss,int variant,Vector2 p,Vector2 v,int cycle)
        {
            if((round+cycle)%2==0){p=TurnAttackAxis(p);v=TurnAttackAxis(v);}
            Spawn(boss,variant,p,v);
        }
    }
}
