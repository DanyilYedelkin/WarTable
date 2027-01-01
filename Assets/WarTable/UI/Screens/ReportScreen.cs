using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class ReportScreen : UiScreen, IPointerDownHandler
    {
        [SerializeField] internal GameObject _content;
        [SerializeField] internal GameObject _empty;
        [SerializeField] internal Image _banner;
        [SerializeField] internal TMP_Text _result;
        [SerializeField] internal TMP_Text _subtitle;
        [SerializeField] internal TMP_Text _oursCaption;
        [SerializeField] internal TMP_Text _theirsCaption;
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

        /// <summary>A tap skips the animation.</summary>
        public void OnPointerDown(PointerEventData eventData) => UiTween.Complete(transform);

        public void SetEmpty() => ShowContent(false);

        private void ShowContent(bool hasReport)
        {
            _content.SetActive(hasReport);
            _empty.SetActive(!hasReport);
        }

        public void SetReport(BattleReport report, MapNode node, int index, int total)
        {
            ShowContent(true);
            if (report.Victory) UiTween.Scale(_banner.transform, 1.12f, 1, 0.35f, 0, Ease.Back);
            _banner.color = report.Victory ? _theme.Player : _theme.Enemy;
            var isDefence = report.Kind == BattleKind.Defence;
            _result.text = Loc.Get(isDefence
                ? report.Victory ? "report.held" : "report.lost"
                : report.Victory ? "report.victory" : "report.defeat");
            _theirsCaption.text = Loc.Get(isDefence ? "report.attackers" : "report.theirs");
            _subtitle.text = Loc.NodeTitle(node);
            _oursCaption.text = Loc.Get(report.IsShared ? "report.alliance" : "report.ours");
            _lootCaption.text = report.IsShared
                ? Loc.Format("report.share", report.OwnLosses.Total.ToString("N0"), report.OwnArmy.Total.ToString("N0"))
                : Loc.Get("report.loot");

            var scale = 1;
            for (var i = 0; i < Troops.TypeCount; i++)
                scale = Mathf.Max(scale, report.Ours[(TroopType)i], report.Theirs[(TroopType)i]);

            for (var i = 0; i < _rows.Length; i++)
            {
                var type = (TroopType)i;
                _rows[i].Set(type, report.Ours[type], report.OurLosses[type],
                    report.Theirs[type], report.TheirLosses[type], scale, 0.2f + i * 0.1f);
            }
            for (var i = 0; i < _loot.Length; i++)
            {
                _loot[i].Set(_theme.ResourceIcons[i], _theme.ResourceColors[i], report.Loot[(ResourceType)i]);
                if (report.Victory) _loot[i].Reveal(0.6f + i * 0.07f);
            }

            _page.text = Loc.Format("report.page", index + 1, total);
            _olderButton.interactable = index > 0;
            _newerButton.interactable = index < total - 1;
        }
    }
}
