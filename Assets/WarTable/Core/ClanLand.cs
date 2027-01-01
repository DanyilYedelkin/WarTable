using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    public static class ClanLand
    {
        private const float Reach = 9f;
        private const float Step = 1f;
        /// <summary>The cloth hangs this far above the foot of the pole.</summary>
        private const float ClothHeight = 5f;
        private const float EnoughSpace = 6f;
        private const float DistancePenalty = 0.25f;

        /// <summary>A free spot near the middle of the clan's bases, so that the banner hides none of them. Null if the clan has no bases.</summary>
        public static Float2? FindBannerPlace(IReadOnlyList<MapNode> nodes, IReadOnlyList<MarkerInfo> pieces, int clanId)
        {
            Float2 sum = default;
            var count = 0;
            foreach (var node in nodes)
            {
                if (node.Resident == null || node.Resident.ClanId != clanId) continue;
                sum += node.Position;
                count++;
            }
            if (count == 0) return null;

            var middle = sum * (1f / count);
            var best = middle;
            var bestScore = float.MinValue;
            for (var y = -Reach; y <= Reach; y += Step)
            for (var x = -Reach; x <= Reach; x += Step)
            {
                var place = middle + new Float2(x, y);
                var score = Math.Min(EnoughSpace, FreeSpace(place, pieces)) - Float2.Distance(place, middle) * DistancePenalty;
                if (score <= bestScore) continue;
                bestScore = score;
                best = place;
            }
            return best;
        }

        private static float FreeSpace(Float2 place, IReadOnlyList<MarkerInfo> pieces)
        {
            var closest = float.MaxValue;
            for (var i = 0; i < pieces.Count; i++)
            {
                closest = Math.Min(closest, Float2.Distance(place, pieces[i].Position));
                closest = Math.Min(closest, Float2.Distance(place + new Float2(0, ClothHeight), pieces[i].Position));
            }
            return closest;
        }
    }
}
