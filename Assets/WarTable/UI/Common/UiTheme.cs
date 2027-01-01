using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    [CreateAssetMenu(menuName = "War Table/UI Theme")]
    public sealed class UiTheme : ScriptableObject
    {
        [Header("Surfaces")]
        public Color Panel = new Color32(0x1B, 0x25, 0x33, 0xF7);
        public Color PanelRaised = new Color32(0x2A, 0x38, 0x4B, 0xFF);
        public Color Button = new Color32(0x34, 0x46, 0x5D, 0xFF);
        public Color Track = new Color32(0x10, 0x17, 0x21, 0xFF);
        public Color Outline = new Color32(0x4A, 0x5D, 0x76, 0xFF);
        public Color Scrim = new Color32(0x0A, 0x0F, 0x16, 0xB8);

        [Header("Text")]
        public Color Text = new Color32(0xF1, 0xEC, 0xDF, 0xFF);
        public Color TextMuted = new Color32(0xA3, 0xB1, 0xC2, 0xFF);
        public Color TextOnAccent = new Color32(0x1E, 0x1A, 0x10, 0xFF);

        [Header("Meaning")]
        public Color Accent = new Color32(0xF0, 0xC2, 0x4F, 0xFF);
        public Color Player = new Color32(0x4F, 0xC3, 0xB4, 0xFF);
        public Color Enemy = new Color32(0xE8, 0x65, 0x5A, 0xFF);
        public Color Ally = new Color32(0x7F, 0xA9, 0xF0, 0xFF);
        public Color Neutral = new Color32(0xD8, 0xCC, 0xAE, 0xFF);
        public Color Warning = new Color32(0xF2, 0x9B, 0x4B, 0xFF);

        public Color Shield = new Color32(0x9B, 0xE4, 0xF7, 0xFF);

        [Header("War table")]
        public Color Wood = new Color32(0xF2, 0xD6, 0xA6, 0xFF);
        public Color Wax = new Color32(0xB3, 0x2B, 0x2B, 0xFF);

        [Header("Rival clans, in the order of Clans.All without the first")]
        public Color[] RivalColors =
        {
            new Color32(0xEF, 0x75, 0x66, 0xFF), new Color32(0xF0, 0x9A, 0x4E, 0xFF), new Color32(0xCF, 0x8D, 0xEE, 0xFF)
        };

        [Header("Resources, in enum order")]
        public Color[] ResourceColors =
        {
            new Color32(0xA8, 0xCF, 0x62, 0xFF), new Color32(0xD3, 0x9A, 0x66, 0xFF),
            new Color32(0xB4, 0xC1, 0xD1, 0xFF), new Color32(0xF5, 0xC5, 0x42, 0xFF)
        };

        [Header("First three places")]
        public Color[] Medals =
        {
            new Color32(0xF5, 0xC5, 0x42, 0xFF), new Color32(0xC9, 0xD3, 0xDE, 0xFF), new Color32(0xD3, 0x94, 0x5C, 0xFF)
        };

        [Header("Icons, in enum order")]
        public Sprite[] NodeIcons;
        public Sprite[] NodePlates;
        public Sprite[] NodeRims;
        public Sprite[] TroopIcons;
        public Sprite[] ResourceIcons;
        public Sprite RallyIcon;
        public Sprite RivalPlate;
        public Sprite RivalRim;
        public Sprite MarchPlate;
        public Sprite RivalMarchPlate;
        public Sprite[] ClanEmblems;
        public Sprite Tower;
        public Sprite Fort;
        public Sprite Figure;

        [Header("Motion")]
        public float ShowDuration = 0.24f;
        public float HideDuration = 0.14f;
        public float SlideDistance = 90f;
        public float SealDuration = 0.8f;
        public float PieceDuration = 1.1f;
        [Tooltip("Seconds until the drawn arrow catches up with the finger.")]
        public float ArrowLag = 0.05f;
        [Tooltip("Accessibility: fades stay, movement goes. Read when the game starts.")]
        public bool ReducedMotion;

        public Color OwnerColor(NodeOwner owner)
        {
            switch (owner)
            {
                case NodeOwner.Player: return Player;
                case NodeOwner.Enemy: return Enemy;
                case NodeOwner.Ally: return Ally;
                default: return Neutral;
            }
        }

        /// <summary>Painted wood.</summary>
        public Color PieceColor(Color side) => Color.Lerp(Wood, side, 0.85f);

        /// <summary>Like the owner, but every rival clan has its own color.</summary>
        public Color SideColor(MapNode node) => node.IsRivalBase ? RivalColors[node.Resident.ClanId - 1] : OwnerColor(node.Owner);

        public Sprite PlateOf(MapNode node) => node.IsRivalBase ? RivalPlate : NodePlates[(int)node.Kind];
        public Sprite RimOf(MapNode node) => node.IsRivalBase ? RivalRim : NodeRims[(int)node.Kind];

        /// <summary>Neutral mines and farms have the color of their resource.</summary>
        public Color NodeColor(MapNode node) => node.Owner == NodeOwner.Neutral && (int)node.Kind < ResourceColors.Length
            ? ResourceColors[(int)node.Kind]
            : SideColor(node);

        public static Color AvatarColor(int memberId) => Color.HSVToRGB(memberId * 0.618f % 1, 0.4f, 0.85f);

        public Color MarchColor(March march)
        {
            if (march.Owner != NodeOwner.Player) return OwnerColor(march.Owner);
            switch (march.Phase)
            {
                case MarchPhase.Returning: return Player;
                case MarchPhase.Stationed:
                case MarchPhase.Rally: return Ally;
                default: return Accent;
            }
        }

        public Color RallyColor(RallyState state)
        {
            switch (state)
            {
                case RallyState.Gathering:
                case RallyState.Marching: return Ally;
                case RallyState.Won: return Player;
                case RallyState.Lost: return Enemy;
                default: return TextMuted;
            }
        }

        public Color PlanColor(in OrderPlan plan)
        {
            if (plan.Error != OrderError.None) return Enemy;
            if (plan.IsLate) return Warning;
            return plan.Forecast == Forecast.None ? Ally : ForecastColor(plan.Forecast);
        }

        public Color NetworkColor(NetworkState state)
        {
            switch (state)
            {
                case NetworkState.Lost:
                case NetworkState.Rejected:
                case NetworkState.NoAnswer: return Enemy;
                case NetworkState.Retried: return Warning;
                case NetworkState.Repeated: return Ally;
                case NetworkState.Executed:
                case NetworkState.Confirmed: return Player;
                default: return TextMuted;
            }
        }

        public Color ForecastColor(Forecast forecast)
        {
            switch (forecast)
            {
                case Forecast.Hopeless: return Enemy;
                case Forecast.Risky: return Warning;
                case Forecast.Favourable:
                case Forecast.Overwhelming: return Player;
                default: return TextMuted;
            }
        }
    }
}
