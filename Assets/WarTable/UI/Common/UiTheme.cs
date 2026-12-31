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

        [Header("Icons, in enum order")]
        public Sprite[] NodeIcons;
        public Sprite[] TroopIcons;
        public Sprite[] ResourceIcons;
        public Sprite RallyIcon;

        [Header("Motion")]
        public float ShowDuration = 0.24f;
        public float HideDuration = 0.14f;
        public float SlideDistance = 90f;
        [Tooltip("Accessibility: fades stay, movement goes.")]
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

        public Color MarchColor(MarchPhase phase)
        {
            switch (phase)
            {
                case MarchPhase.Returning: return Player;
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
