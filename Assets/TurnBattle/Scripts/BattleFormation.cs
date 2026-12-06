using System;

namespace TurnBattle
{
    // Viewport-space positions shared by world actors, overlays and character popups.
    public static class BattleFormation
    {
        public static float Spacing(int count, bool enemy)
        {
            if (count <= 1) return 0f;
            float availableSpan = enemy ? .45f : .21f;
            return Math.Min(enemy ? .15f : .07f, availableSpan / (count - 1));
        }
        public static float X(int index, int count, bool enemy)
        {
            if (count < 1 || index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index));
            return (enemy ? .64f : .17f) + (index - (count - 1) * .5f) * Spacing(count, enemy);
        }
        public static float Y(int index, int count, bool enemy)
        {
            if (count < 1 || index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index));
            return enemy ? .55f : .44f;
        }
        public static float HalfWidth(int count, bool enemy)
        {
            float maximum = enemy ? .073f : .033f;
            return count <= 1 ? maximum : Math.Min(maximum, Spacing(count, enemy) * .47f);
        }
    }
}
