using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class ReportScreen : UiScreen
    {
        [SerializeField] internal Image _banner;
        [SerializeField] internal TMP_Text _result;
        [SerializeField] internal TMP_Text _subtitle;
        [SerializeField] internal TMP_Text _oursCaption;
        [SerializeField] internal LossRow[] _rows;
        [SerializeField] internal TMP_Text _lootCaption;
        [SerializeField] internal StatCell[] _loot;
        [SerializeField] internal Button _olderButton;
        [SerializeField] internal Button _newerButton;
        [SerializeField] internal TMP_Text _page;
        [SerializeField] internal Button _showOnMapButton;

        public event Action OlderClicked;
        public event Action NewerClicked;
        public event Action ShowOnMapClicked;

        protected override void Awake()
        {
            base.Awake();
            _olderButton.onClick.AddListener(() => OlderClicked?.Invoke());
            _newerButton.onClick.AddListener(() => NewerClicked?.Invoke());
            _showOnMapButton.onClick.AddListener(() => ShowOnMapClicked?.Invoke());
        }

        public void SetReport(BattleReport report, MapNode node, int index, int total)
        {
            _banner.color = report.Victory ? _theme.Player : _theme.Enemy;
            _result.text = Loc.Get(report.Victory ? "report.victory" : "report.defeat");
            _subtitle.text = Loc.NodeTitle(node);
            _oursCaption.text = Loc.Get(report.IsShared ? "report.alliance" : "report.ours");
            _lootCaption.text = report.IsShared
                ? Loc.Format("report.share", report.OwnLosses.Total.ToString("N0"), report.OwnArmy.Total.ToString("N0"))
                : Loc.Get("report.loot");

            var scale = 1;
            for (var i = 0; i < Troops.TypeCount; i++)
                scale = Mathf.Max(scale, report.Attacker[(TroopType)i], report.Defender[(TroopType)i]);

            for (var i = 0; i < _rows.Length; i++)
            {
                var type = (TroopType)i;
                _rows[i].Set(type, report.Attacker[type], report.AttackerLosses[type],
                    report.Defender[type], report.DefenderLosses[type], scale, 0.25f + i * 0.08f);
            }
            for (var i = 0; i < _loot.Length; i++) _loot[i].Set(_theme.ResourceIcons[i], report.Loot[(ResourceType)i]);

            _page.text = Loc.Format("report.page", index + 1, total);
            _olderButton.interactable = index > 0;
            _newerButton.interactable = index < total - 1;
        }
    }
}
