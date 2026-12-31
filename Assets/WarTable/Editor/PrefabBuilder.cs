using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;
using WarTable.UI;

namespace WarTable.EditorTools
{
    internal sealed class PrefabBuilder
    {
        private const float Edge = 24;
        private const float ButtonSize = 120;
        private const float WideScreenWidth = 1120;
        private const float RankRowHeight = 96;
        private const float ModalStrip = 96; // free space above modal screens in landscape, for toasts

        private readonly UiKit _kit;
        private readonly string _folder;
        private readonly Texture2D _terrain;
        private readonly Texture2D _grid;

        public PrefabBuilder(UiKit kit, string folder, Texture2D terrain, Texture2D grid)
        {
            _kit = kit;
            _folder = folder;
            _terrain = terrain;
            _grid = grid;
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
        }

        private UiTheme Theme => _kit.Theme;

        public MapView Map()
        {
            var marker = Marker();
            var token = MarchToken();

            var root = ScreenRoot("Map", 0);
            var view = root.gameObject.AddComponent<MapView>();
            view._theme = Theme;
            view._markerPrefab = marker;
            view._tokenPrefab = token;

            view._terrain = Raw(root, "Terrain", _terrain, Color.white);
            view._terrain.raycastTarget = true;
            view._input = view._terrain.gameObject.AddComponent<MapInputSurface>();
            view._grid = Raw(root, "Grid", _grid, new Color(1, 1, 1, 0.55f));

            view._content = UiKit.Node(root, "Content").Center(0, 0);
            var routes = UiKit.Node(view._content, "Routes").Center(0, 0);
            routes.gameObject.AddComponent<CanvasRenderer>();
            view._routes = routes.gameObject.AddComponent<RouteGraphic>();
            view._routes.raycastTarget = false;
            view._selection = _kit.Image(view._content, "Selection", "selection", Theme.Accent).rectTransform.Center(148, 148);
            view._markerRoot = UiKit.Node(view._content, "Markers").Center(0, 0);
            view._tokenRoot = UiKit.Node(view._content, "Tokens").Center(0, 0);

            var reticle = _kit.Image(root, "Reticle", "reticle", Theme.Panel);
            reticle.rectTransform.Center(110, 110);
            view._reticle = Group(reticle.gameObject);
            view._reticle.alpha = 0;
            return Save(view);
        }

        public HudView Hud()
        {
            var slotPrefab = MarchSlot();
            var pillPrefab = ResourcePill();

            var root = ScreenRoot("Hud", 10);
            var view = root.gameObject.AddComponent<HudView>();
            view._group = Group(root.gameObject);
            var safe = SafeArea(root);

            var resources = UiKit.Node(safe, "Resources");
            Place(resources,
                portrait: Placement(0, 1, 1, 1, 0.5f, 1, 0, -Edge, -Edge * 2, 84),
                landscape: Placement(0, 1, 0, 1, 0, 1, Edge, -Edge, 980, 84));
            view._resources = new ResourcePill[4];
            for (var i = 0; i < 4; i++)
            {
                view._resources[i] = Nested(pillPrefab, resources, "Resource" + i);
                view._resources[i].Rect().Column(i, 4, 12);
                view._resources[i]._icon.GetComponent<Image>().sprite = Theme.ResourceIcons[i];
            }

            var slots = UiKit.Node(safe, "Marches").At(0, 1, Edge, -124, 390, 340);
            view._slots = new MarchSlotView[3];
            for (var i = 0; i < 3; i++)
            {
                view._slots[i] = Nested(slotPrefab, slots, "March" + i);
                view._slots[i].Rect().Top(0, 0, i * 116, 106);
            }

            var chip = _kit.Image(safe, "Status", "panel", Theme.Panel);
            Place(chip.rectTransform,
                portrait: Placement(1, 1, 1, 1, 1, 1, -Edge, -124, 380, 76),
                landscape: Placement(1, 1, 1, 1, 1, 1, -Edge, -Edge, 380, 84));
            view._statusChip = Group(chip.gameObject);
            view._statusChip.alpha = 0;
            _kit.Image(chip.transform, "Icon", "network", Theme.Warning).rectTransform.Left(20, 44, 44);
            view._statusText = _kit.Text(chip.transform, "Text", 32, Theme.Text, TextAlignmentOptions.Left, true);
            view._statusText.rectTransform.Fill(80, 0, 16, 0);

            view._homeButton = _kit.IconButton(safe, "Home", "home");
            view._homeButton.Rect().At(1, 0, -Edge, Edge, ButtonSize, ButtonSize);
            view._zoomOutButton = _kit.IconButton(safe, "ZoomOut", "minus");
            view._zoomOutButton.Rect().At(1, 0, -Edge, Edge + 136, ButtonSize, ButtonSize);
            view._zoomInButton = _kit.IconButton(safe, "ZoomIn", "plus");
            view._zoomInButton.Rect().At(1, 0, -Edge, Edge + 272, ButtonSize, ButtonSize);

            view._reportsButton = _kit.IconButton(safe, "Reports", "report");
            view._reportsButton.Rect().At(0, 0, Edge, Edge, ButtonSize, ButtonSize);
            view._reportsBadge = Badge(view._reportsButton.transform);

            view._netLabButton = _kit.IconButton(safe, "NetLabButton", "network");
            view._netLabButton.Rect().At(0, 0, Edge + 136, Edge, ButtonSize, ButtonSize);
            view._netLab = NetLab(safe);

            view._allianceButton = _kit.IconButton(safe, "Alliance", "alliance", 72);
            view._allianceButton.Rect().At(0, 0, Edge + 272, Edge, ButtonSize, ButtonSize);
            view._allianceBadge = Badge(view._allianceButton.transform);
            view._toast = Toast(safe);
            view._performance = Performance(safe);
            return Save(view);
        }

        public TargetSheet Target()
        {
            var view = Screen<TargetSheet>("TargetSheet", 20, modal: false,
                portrait: Placement(0, 0, 1, 0, 0.5f, 0, 0, Edge, -Edge * 2, 612),
                landscape: Placement(1, 0, 1, 0, 1, 0, -Edge * 2 - ButtonSize, Edge, 900, 612));
            var body = view._body;

            _kit.Image(body, "Plate", "hex", Theme.Track).rectTransform.At(0, 1, 28, -24, 124, 124);
            view._rim = _kit.Image(body, "Rim", "hexline", Theme.Neutral);
            view._rim.rectTransform.At(0, 1, 28, -24, 124, 124);
            view._icon = _kit.Image(view._rim.transform, "Icon", "camp", Theme.Neutral);
            view._icon.rectTransform.Center(64, 64);
            view._title = _kit.Text(body, "Title", 44, Theme.Text, TextAlignmentOptions.Left, true);
            view._title.rectTransform.Top(172, 140, 30, 58);
            view._owner = _kit.Text(body, "Owner", 32, Theme.Neutral, TextAlignmentOptions.Left);
            view._owner.rectTransform.Top(172, 140, 90, 44);

            Caption(body, "target.garrison", 164);
            view._garrison = _kit.StatRow(body, "Garrison", 206, 28, 4);
            Caption(body, "target.loot", 304);
            view._loot = _kit.StatRow(body, "Loot", 346, 28, 4);

            var actions = UiKit.Node(body, "Actions").Bottom(28, 28, 28, ButtonSize);
            view._attackButton = _kit.Button(actions, "Attack", Theme.Accent);
            view._attackButton.Rect().Column(0, 2, 12);
            view._attackLabel = ButtonText(view._attackButton, 42, Theme.TextOnAccent);
            view._rallyButton = _kit.Button(actions, "Rally", Theme.PanelRaised);
            view._rallyButton.Rect().Column(1, 2, 12);
            view._rallyLabel = ButtonText(view._rallyButton, 38, Theme.Text);
            view._firstSelected = view._attackButton;
            return Save(view);
        }

        public DispatchScreen Dispatch()
        {
            var rowPrefab = TroopRow();
            var view = ModalScreen<DispatchScreen>("DispatchScreen", 21, height: 960);
            var body = view._body;

            view._title = _kit.Text(body, "Title", 42, Theme.Text, TextAlignmentOptions.Left, true);
            view._title.rectTransform.Top(32, 140, 24, 96);

            view._rows = new TroopRow[4];
            for (var i = 0; i < 4; i++)
            {
                view._rows[i] = Nested(rowPrefab, body, "Troops" + i);
                view._rows[i].Rect().Top(28, 28, 130 + i * 114, 108);
            }

            var presets = UiKit.Node(body, "Presets").Top(28, 28, 594, 100);
            view._recommendButton = _kit.TextButton(presets, "Recommend", "dispatch.recommend");
            view._recommendButton.Rect().Column(0, 3, 12);
            view._allButton = _kit.TextButton(presets, "All", "dispatch.all");
            view._allButton.Rect().Column(1, 3, 12);
            view._clearButton = _kit.TextButton(presets, "Clear", "dispatch.clear");
            view._clearButton.Rect().Column(2, 3, 12);

            view._ourPower = _kit.Text(body, "OurPower", 34, Theme.Text, TextAlignmentOptions.Left, true);
            view._ourPower.rectTransform.At(0, 1, 32, -708, 220, 46);
            view._theirPower = _kit.Text(body, "TheirPower", 34, Theme.Text, TextAlignmentOptions.Right, true);
            view._theirPower.rectTransform.At(1, 1, -32, -708, 220, 46);
            view._forecast = _kit.Text(body, "Forecast", 34, Theme.TextMuted, TextAlignmentOptions.Center, true);
            view._forecast.rectTransform.Top(260, 260, 708, 46);
            view._balance = _kit.Bar(body, "Balance", Theme.Track, Theme.Player);
            view._balance.Rect().Top(32, 32, 762, 24);

            var travel = UiKit.Node(body, "TravelInfo").Fill();
            view._travelInfo = travel.gameObject;
            _kit.Image(travel, "ClockIcon", "clock", Theme.TextMuted).rectTransform.At(0, 0, 32, 64, 48, 48);
            view._travelTime = _kit.Text(travel, "TravelTime", 38, Theme.Text, TextAlignmentOptions.Left, true);
            view._travelTime.rectTransform.At(0, 0, 94, 60, 130, 56);
            _kit.Image(travel, "SackIcon", "sack", Theme.TextMuted).rectTransform.At(0, 0, 240, 64, 48, 48);
            view._carry = _kit.Text(travel, "Carry", 38, Theme.Text, TextAlignmentOptions.Left, true);
            view._carry.rectTransform.At(0, 0, 302, 60, 150, 56);

            var gather = UiKit.Node(body, "GatherPicker").At(0, 0, 28, 28, 500, ButtonSize);
            view._gatherPicker = gather.gameObject;
            _kit.Image(gather, "ClockIcon", "clock", Theme.TextMuted).rectTransform.Left(4, 48, 48);
            view._gatherButtons = new Button[RallyRules.GatherSeconds.Length];
            view._gatherLabels = new TMP_Text[view._gatherButtons.Length];
            view._gatherMarks = new GameObject[view._gatherButtons.Length];
            for (var i = 0; i < view._gatherButtons.Length; i++)
            {
                var button = _kit.Button(gather, "Time" + i, Theme.PanelRaised);
                button.Rect().Left(68 + i * 144, 134, ButtonSize);
                view._gatherButtons[i] = button;
                view._gatherLabels[i] = ButtonText(button, 34, Theme.Text);
                view._gatherMarks[i] = SelectionMark(button);
            }
            gather.gameObject.SetActive(false);

            view._sendButton = _kit.Button(body, "Send", Theme.Accent);
            view._sendButton.Rect().At(1, 0, -28, 28, 460, ButtonSize);
            view._sendLabel = ButtonText(view._sendButton, 42, Theme.TextOnAccent);
            view._firstSelected = view._sendButton;
            return Save(view);
        }

        public ReportScreen Report()
        {
            var rowPrefab = LossRow();
            var view = ModalScreen<ReportScreen>("ReportScreen", 22, height: 940);
            var body = view._body;

            view._banner = _kit.Image(body, "Banner", "panel", Theme.Player);
            view._banner.rectTransform.Top(20, 140, 20, 116);
            view._result = _kit.Text(view._banner.transform, "Result", 56, Theme.TextOnAccent, TextAlignmentOptions.Left, true);
            view._result.rectTransform.Fill(28, 0, 480, 0);
            view._subtitle = _kit.Text(view._banner.transform, "Subtitle", 34, Theme.TextOnAccent, TextAlignmentOptions.Right);
            view._subtitle.rectTransform.Fill(330, 0, 28, 0);

            view._oursCaption = _kit.Text(body, "Ours", 30, Theme.TextMuted, TextAlignmentOptions.Left);
            view._oursCaption.rectTransform.At(0, 1, 32, -156, 400, 42);
            _kit.Label(body, "report.theirs", 30, Theme.TextMuted, TextAlignmentOptions.Right).rectTransform.At(1, 1, -32, -156, 400, 42);
            view._rows = new LossRow[4];
            for (var i = 0; i < 4; i++)
            {
                view._rows[i] = Nested(rowPrefab, body, "Losses" + i);
                view._rows[i].Rect().Top(32, 32, 206 + i * 102, 92);
            }

            view._lootCaption = _kit.Text(body, "LootCaption", 30, Theme.TextMuted, TextAlignmentOptions.Left);
            view._lootCaption.rectTransform.Top(32, 32, 630, 40);
            view._loot = _kit.StatRow(body, "Loot", 674, 28, 4);

            view._olderButton = _kit.IconButton(body, "Older", "left");
            view._olderButton.Rect().At(0, 0, 28, 28, ButtonSize, ButtonSize);
            view._page = _kit.Text(body, "Page", 34, Theme.TextMuted, TextAlignmentOptions.Center, true);
            view._page.rectTransform.At(0, 0, 152, 28, 130, ButtonSize);
            view._newerButton = _kit.IconButton(body, "Newer", "right");
            view._newerButton.Rect().At(0, 0, 286, 28, ButtonSize, ButtonSize);
            view._showOnMapButton = _kit.TextButton(body, "ShowOnMap", "report.show", primary: true);
            view._showOnMapButton.Rect().At(1, 0, -28, 28, 460, ButtonSize);
            view._firstSelected = view._showOnMapButton;
            return Save(view);
        }

        public AllianceScreen Alliance()
        {
            const float footer = ButtonSize + 16;
            const float optional = 100;
            var rankRow = RankRow();
            var chatRow = ChatRow();
            var view = Screen<AllianceScreen>("AllianceScreen", 23, modal: true,
                portrait: Placement(0, 0, 1, 1, 0.5f, 0, 0, Edge, -Edge * 2, -Edge - 220),
                landscape: Placement(0.5f, 0, 0.5f, 1, 0.5f, 0, 0, Edge, WideScreenWidth, -Edge - ModalStrip));
            var body = view._body;

            var tabs = UiKit.Node(body, "Tabs").Top(28, 144, 20, 104);
            view._rankingTab = _kit.TextButton(tabs, "RankingTab", "alliance.ranking");
            view._rankingTab.Rect().Column(0, 2, 12);
            view._rankingMark = SelectionMark(view._rankingTab);
            view._chatTab = _kit.TextButton(tabs, "ChatTab", "alliance.chat");
            view._chatTab.Rect().Column(1, 2, 12);
            view._chatMark = SelectionMark(view._chatTab);

            var ranking = UiKit.Node(body, "Ranking").Fill(28, 28, 28, 144);
            view._rankingPanel = ranking.gameObject;
            view._ranking = _kit.List(ranking, "Members", rankRow, RankRowHeight);
            view._ranking.Rect().Fill(0, footer, 0, 0);
            view._ourRank = _kit.Text(ranking, "OurRank", 34, Theme.TextMuted, TextAlignmentOptions.Left, true);
            view._ourRank.rectTransform.Bottom(8, 532, 0, ButtonSize);
            view._topButton = _kit.TextButton(ranking, "Top", "alliance.top");
            view._topButton.Rect().At(1, 0, -332, 0, 188, ButtonSize);
            view._findMeButton = _kit.TextButton(ranking, "FindMe", "alliance.findme", primary: true);
            view._findMeButton.Rect().At(1, 0, 0, 0, 320, ButtonSize);

            var chat = UiKit.Node(body, "Chat").Fill(28, 28, 28, 144);
            view._chatPanel = chat.gameObject;
            view._chat = _kit.List(chat, "Messages", chatRow, UI.ChatRow.MinHeight);
            view._chatBottom = footer;
            view._optionalButtonHeight = optional + 12;
            view._chat.Rect().Fill(0, view._chatBottom, 0, 0);
            view._retryButton = _kit.Button(chat, "Retry", Theme.PanelRaised);
            view._retryButton.Rect().Bottom(0, 0, footer, optional);
            view._retryLabel = ButtonText(view._retryButton, 34, Theme.Enemy);
            view._rallyButton = _kit.Button(chat, "Rally", Theme.PanelRaised);
            view._rallyButton.Rect().Bottom(0, 0, footer, optional);
            view._rallyLabel = ButtonText(view._rallyButton, 34, Theme.Ally);
            view._input = _kit.InputField(chat, "Input", "chat.placeholder", ChatRules.MaxLength);
            view._input.Rect().Bottom(0, 252, 0, ButtonSize);
            view._sendButton = _kit.TextButton(chat, "Send", "chat.send", primary: true);
            view._sendButton.Rect().At(1, 0, 0, 0, 240, ButtonSize);
            chat.gameObject.SetActive(false);

            var ruler = ChatText(body, "Ruler");
            ruler.enabled = false;
            view._ruler = ruler.gameObject.AddComponent<ChatRuler>();
            view._ruler._text = ruler;

            view._firstSelected = view._rankingTab;
            return Save(view);
        }

        public FocusRing FocusRing()
        {
            var ring = _kit.Image(null, "FocusRing", "panelline", Theme.Accent);
            ring.rectTransform.Center(100, 100);
            var view = ring.gameObject.AddComponent<FocusRing>();
            view._group = Group(ring.gameObject);
            view._group.alpha = 0;
            view._group.blocksRaycasts = false;
            return Save(view);
        }

        private MarkerView Marker()
        {
            var root = UiKit.Node(null, "Marker").Center(100, 100);
            var view = root.gameObject.AddComponent<MarkerView>();
            view._theme = Theme;
            view._group = Group(root.gameObject);
            view._stack = _kit.Image(root, "Stack", "hex", new Color(Theme.Panel.r, Theme.Panel.g, Theme.Panel.b, 0.55f));
            view._stack.rectTransform.At(0.5f, 0.5f, 10, 9, 96, 96);
            _kit.Image(root, "Plate", "hex", Theme.Panel).rectTransform.Center(100, 100);
            view._rim = _kit.Image(root, "Rim", "hexline", Theme.Neutral);
            view._rim.rectTransform.Center(94, 94);
            view._icon = _kit.Image(root, "Icon", "camp", Theme.Neutral);
            view._icon.rectTransform.At(0.5f, 0.5f, 0, 8, 46, 46);
            var plate = _kit.Image(root, "LevelPlate", "bar", Theme.Panel);
            plate.rectTransform.At(0.5f, 0, 0, -8, 56, 34);
            view._label = _kit.Text(plate.transform, "Level", 28, Theme.Text, TextAlignmentOptions.Center, true);
            view._label.rectTransform.Fill();
            return Save(view);
        }

        private MarchTokenView MarchToken()
        {
            var root = UiKit.Node(null, "MarchToken").Center(76, 76);
            var view = root.gameObject.AddComponent<MarchTokenView>();
            view._theme = Theme;
            view._group = Group(root.gameObject);
            _kit.Image(root, "Border", "disc", Theme.Panel).rectTransform.Center(76, 76);
            view._plate = _kit.Image(root, "Plate", "disc", Theme.Accent);
            view._plate.rectTransform.Center(64, 64);
            view._icon = _kit.Image(root, "Icon", "infantry", Theme.TextOnAccent);
            view._icon.rectTransform.Center(42, 42);
            return Save(view);
        }

        private ResourcePill ResourcePill()
        {
            var root = _kit.Image(null, "ResourcePill", "panel", Theme.Panel);
            root.rectTransform.sizeDelta = new Vector2(240, 84);
            var view = root.gameObject.AddComponent<ResourcePill>();
            view._icon = _kit.Image(root.transform, "Icon", "farm", Theme.Accent).rectTransform.At(0, 0.5f, 18, 0, 50, 50);
            view._value = _kit.Text(root.transform, "Value", 36, Theme.Text, TextAlignmentOptions.Left, true);
            view._value.rectTransform.Fill(82, 0, 10, 0);
            return Save(view);
        }

        private MarchSlotView MarchSlot()
        {
            var button = _kit.Button(null, "MarchSlot", Theme.Panel);
            var root = button.Rect();
            root.sizeDelta = new Vector2(390, 106);
            var view = button.gameObject.AddComponent<MarchSlotView>();
            view._theme = Theme;
            view._button = button;
            view._icon = _kit.Image(root, "Icon", "camp", Theme.Text);
            view._icon.rectTransform.At(0, 0.5f, 18, 5, 52, 52);
            view._title = _kit.Text(root, "Title", 28, Theme.Text, TextAlignmentOptions.Left, true);
            view._title.rectTransform.Top(86, 12, 10, 38);
            view._status = _kit.Text(root, "Status", 30, Theme.TextMuted, TextAlignmentOptions.Left);
            view._status.rectTransform.Top(86, 12, 47, 36);
            view._progress = _kit.Bar(root, "Progress", Theme.Track, Theme.Accent);
            view._progress.Rect().Bottom(18, 18, 9, 8);
            return Save(view);
        }

        private TroopRow TroopRow()
        {
            var root = _kit.Image(null, "TroopRow", "panel", Theme.PanelRaised);
            root.rectTransform.sizeDelta = new Vector2(976, 108);
            var view = root.gameObject.AddComponent<TroopRow>();
            view._theme = Theme;
            view._group = Group(root.gameObject);
            view._icon = _kit.Image(root.transform, "Icon", "infantry", Theme.Text);
            view._icon.rectTransform.Left(22, 60, 60);
            view._name = _kit.Text(root.transform, "Name", 34, Theme.Text, TextAlignmentOptions.Left, true);
            view._name.rectTransform.At(0, 1, 102, -10, 210, 44);
            view._count = _kit.Text(root.transform, "Count", 30, Theme.TextMuted, TextAlignmentOptions.Left);
            view._count.rectTransform.At(0, 0, 102, 11, 210, 40);
            view._minus = _kit.IconButton(root.transform, "Minus", "minus", 48);
            view._minus.Rect().At(0, 0.5f, 316, 0, 100, 100);
            view._slider = _kit.Slider(root.transform, "Slider", 0, 1);
            view._slider.Rect().StretchMiddle(436, 124, 100);
            view._plus = _kit.IconButton(root.transform, "Plus", "plus", 48);
            view._plus.Rect().At(1, 0.5f, -4, 0, 100, 100);
            return Save(view);
        }

        private RankRow RankRow()
        {
            var root = UiKit.Node(null, "RankRow").Top(0, 0, 0, RankRowHeight);
            var view = root.gameObject.AddComponent<RankRow>();
            view._theme = Theme;
            _kit.Image(root, "Plate", "panel", Theme.PanelRaised).rectTransform.Fill(0, 4, 0, 4);
            var highlight = _kit.Image(root, "Highlight", "panelline", Theme.Accent);
            highlight.rectTransform.Fill(0, 4, 0, 4);
            view._highlight = highlight.gameObject;
            view._rank = _kit.Text(root, "Rank", 32, Theme.TextMuted, TextAlignmentOptions.Right, true);
            view._rank.rectTransform.Left(16, 116, 60);
            view._name = _kit.Text(root, "Name", 34, Theme.Text, TextAlignmentOptions.Left, true);
            view._name.rectTransform.Fill(160, 0, 360, 0);
            view._role = _kit.Text(root, "Role", 30, Theme.TextMuted, TextAlignmentOptions.Left);
            view._role.rectTransform.At(1, 0.5f, -190, 0, 150, 60);
            view._power = _kit.Text(root, "Power", 34, Theme.Text, TextAlignmentOptions.Right, true);
            view._power.rectTransform.At(1, 0.5f, -24, 0, 156, 60);
            return Save(view);
        }

        private ChatRow ChatRow()
        {
            var root = UiKit.Node(null, "ChatRow").Top(0, 0, 0, UI.ChatRow.MinHeight);
            var view = root.gameObject.AddComponent<ChatRow>();
            view._theme = Theme;
            var bubble = _kit.Image(root, "Bubble", "panel", Theme.PanelRaised);
            view._bubble = bubble.rectTransform.Fill(0, UI.ChatRow.Gap, 0, UI.ChatRow.Gap);
            view._author = _kit.Text(bubble.transform, "Author", 28, Theme.Accent, TextAlignmentOptions.Left, true);
            view._author.rectTransform.Top(UI.ChatRow.SidePadding, 280, 8, 38);
            view._status = _kit.Text(bubble.transform, "Status", 28, Theme.TextMuted, TextAlignmentOptions.Right);
            view._status.rectTransform.At(1, 1, -24, -8, 240, 38);
            view._text = ChatText(bubble.transform, "Text");
            view._text.rectTransform.Fill(UI.ChatRow.SidePadding, 0, UI.ChatRow.SidePadding, UI.ChatRow.TextTop);
            view._card = RallyCard(bubble.transform);
            return Save(view);
        }

        private TMP_Text ChatText(Transform parent, string name)
        {
            var text = _kit.Text(parent, name, 30, Theme.Text, TextAlignmentOptions.TopLeft);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.richText = false; // no tags from player input
            return text;
        }

        private RallyCard RallyCard(Transform parent)
        {
            const float actionWidth = 280;
            var root = RowButton(parent, "RallyCard");
            root.Rect().Fill(UI.ChatRow.SidePadding, UI.ChatRow.TextBottom, UI.ChatRow.SidePadding, UI.ChatRow.TextTop);
            var view = root.gameObject.AddComponent<RallyCard>();
            view._theme = Theme;
            view._openButton = root;
            view._title = _kit.Text(root.transform, "Title", 34, Theme.Text, TextAlignmentOptions.Left, true);
            view._title.rectTransform.Top(0, 0, 0, 44);
            view._status = _kit.Text(root.transform, "Status", 30, Theme.TextMuted, TextAlignmentOptions.Left);
            view._status.rectTransform.Top(0, actionWidth, 46, 40);
            view._members = _kit.Text(root.transform, "Members", 30, Theme.TextMuted, TextAlignmentOptions.Right);
            view._members.rectTransform.At(1, 1, 0, -46, actionWidth, 40);

            var power = UiKit.Node(root.transform, "Power").Bottom(0, actionWidth + 24, 8, 80);
            view._power = power.gameObject;
            view._ourPower = _kit.Text(power, "Ours", 30, Theme.Text, TextAlignmentOptions.Left, true);
            view._ourPower.rectTransform.Top(0, 0, 0, 40);
            view._theirPower = _kit.Text(power, "Theirs", 30, Theme.Text, TextAlignmentOptions.Right, true);
            view._theirPower.rectTransform.Top(0, 0, 0, 40);
            view._balance = _kit.Bar(power, "Balance", Theme.Track, Theme.Player);
            view._balance.Rect().Bottom(0, 0, 8, 22);

            view._actionButton = RowButton(root.transform, "Action", Theme.Track);
            view._actionButton.Rect().At(1, 0, 0, 0, actionWidth, 100);
            view._actionLabel = ButtonText(view._actionButton, 34, Theme.Text);
            return view;
        }

        /// <summary>Rows are recycled, so gamepad focus must never land on them.</summary>
        private Button RowButton(Transform parent, string name, Color? color = null)
        {
            var button = _kit.Button(parent, name, color ?? Theme.PanelRaised);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        private TMP_Text ButtonText(Button button, float size, Color color)
        {
            var text = _kit.Text(button.transform, "Label", size, color, TextAlignmentOptions.Center, true);
            text.rectTransform.Fill(16, 0, 16, 0);
            return text;
        }

        private GameObject SelectionMark(Button tab)
        {
            var mark = _kit.Image(tab.transform, "Mark", "bar", Theme.Accent);
            mark.rectTransform.Bottom(24, 24, 6, 8);
            return mark.gameObject;
        }

        private BadgeView Badge(Transform parent)
        {
            var badge = _kit.Image(parent, "Badge", "disc", Theme.Enemy);
            badge.rectTransform.At(1, 1, 12, 12, 54, 54);
            var view = badge.gameObject.AddComponent<BadgeView>();
            view._count = _kit.Text(badge.transform, "Count", 30, Theme.Text, TextAlignmentOptions.Center, true);
            view._count.rectTransform.Fill();
            return view;
        }

        private LossRow LossRow()
        {
            const float middle = 52;
            var root = UiKit.Node(null, "LossRow");
            root.sizeDelta = new Vector2(968, 92);
            var view = root.gameObject.AddComponent<LossRow>();
            view._theme = Theme;
            view._icon = _kit.Image(root, "Icon", "infantry", Theme.Text);
            view._icon.rectTransform.Center(60, 60);

            var ours = UiKit.Node(root, "Ours").Fill(0, 0, middle, 0);
            ours.anchorMax = new Vector2(0.5f, 1);
            var theirs = UiKit.Node(root, "Theirs").Fill(middle, 0, 0, 0);
            theirs.anchorMin = new Vector2(0.5f, 0);

            view._ourText = _kit.Text(ours, "Text", 32, Theme.Text, TextAlignmentOptions.Right, true);
            view._theirText = _kit.Text(theirs, "Text", 32, Theme.Text, TextAlignmentOptions.Left, true);
            view._ourText.rectTransform.Top(0, 0, 4, 42);
            view._theirText.rectTransform.Top(0, 0, 4, 42);

            view._ourSent = LossBar(ours, "Sent", Theme.Track, Theme.Enemy, true);
            view._ourLeft = LossBar(ours, "Left", Color.clear, Theme.Player, true);
            view._theirSent = LossBar(theirs, "Sent", Theme.Track, Theme.Enemy, false);
            view._theirLeft = LossBar(theirs, "Left", Color.clear, Theme.Neutral, false);
            return Save(view);
        }

        private BarView LossBar(Transform parent, string name, Color track, Color fill, bool fromRight)
        {
            var bar = _kit.Bar(parent, name, track, fill, fromRight);
            bar.Rect().Bottom(0, 0, 10, 26);
            return bar;
        }

        private NetLabPanel NetLab(Transform parent)
        {
            var root = UiKit.Node(parent, "NetLab").At(0, 0, Edge, Edge + 136, 860, 440);
            _kit.Panel(root, "Panel");
            var view = root.gameObject.AddComponent<NetLabPanel>();
            _kit.Label(root, "net.title", 38, Theme.Text, TextAlignmentOptions.Left, true).rectTransform.Top(28, 28, 20, 52);

            var network = UiKit.Node(root, "Network").Fill(28, 0, 440, 84);
            view._offline = LabToggle(network, "Offline", "net.disconnect", 0);
            view._latencyValue = LabSlider(network, "net.latency", 112, 1500, out view._latency);
            view._lossValue = LabSlider(network, "net.loss", 228, 60, out view._loss);
            var demo = UiKit.Node(root, "Demo").Fill(460, 0, 28, 84);
            view._performance = LabToggle(demo, "Performance", "net.performance", 0);
            view._largeMap = LabToggle(demo, "LargeMap", "net.largemap", 112);
            _kit.Label(demo, "net.restart", 28, Theme.TextMuted, TextAlignmentOptions.TopLeft).rectTransform.Top(0, 0, 220, 40);
            return view;
        }

        private Toggle LabToggle(Transform parent, string name, string key, float top)
        {
            _kit.Label(parent, key, 32, Theme.Text, TextAlignmentOptions.Left).rectTransform.Top(0, 112, top, 100);
            var toggle = _kit.Toggle(parent, name);
            toggle.Rect().At(1, 1, 0, -top, 100, 100);
            return toggle;
        }

        private TMP_Text LabSlider(Transform parent, string key, float top, float max, out Slider slider)
        {
            _kit.Label(parent, key, 30, Theme.TextMuted, TextAlignmentOptions.Left).rectTransform.Top(0, 180, top, 40);
            var value = _kit.Text(parent, "Value", 30, Theme.Text, TextAlignmentOptions.Right, true);
            value.rectTransform.At(1, 1, 0, -top, 180, 40);
            slider = _kit.Slider(parent, "Slider", 0, max);
            slider.Rect().Top(0, 0, top + 24, 100);
            return value;
        }

        private PerformancePanel Performance(Transform parent)
        {
            var panel = _kit.Image(parent, "Performance", "panel", Theme.Track);
            Place(panel.rectTransform,
                portrait: Placement(0, 1, 1, 1, 0.5f, 1, 0, -Edge, -Edge * 2, 84),
                landscape: Placement(0, 1, 0, 1, 0, 1, Edge, -Edge, 980, 84));
            SortAbove(panel.rectTransform, 39);

            var view = panel.gameObject.AddComponent<PerformancePanel>();
            view._fps = Counter(panel.transform, 0, "perf.fps");
            view._frame = Counter(panel.transform, 1, "perf.worst");
            view._garbage = Counter(panel.transform, 2, "perf.garbage");
            view._setPass = Counter(panel.transform, 3, "perf.setpass");
            view._memory = Counter(panel.transform, 4, "perf.memory");
            panel.gameObject.SetActive(false);
            return view;
        }

        private TMP_Text Counter(Transform parent, int column, string key)
        {
            var cell = UiKit.Node(parent, "Counter" + column).Column(column, 5, 8);
            _kit.Label(cell, key, 24, Theme.TextMuted, TextAlignmentOptions.Center).rectTransform.Top(0, 0, 6, 30);
            var value = _kit.Text(cell, "Value", 34, Theme.Text, TextAlignmentOptions.Center, true);
            value.rectTransform.Bottom(0, 0, 4, 44);
            return value;
        }

        private static void SortAbove(RectTransform rect, int order)
        {
            var canvas = rect.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = order;
        }

        private ToastView Toast(Transform parent)
        {
            var root = UiKit.Node(parent, "Toast").Fill();
            SortAbove(root, 40);

            var view = root.gameObject.AddComponent<ToastView>();
            view._group = Group(root.gameObject);
            view._group.blocksRaycasts = false;
            view._group.ignoreParentGroups = true;
            view._mapPlace = UiKit.Node(root, "MapPlace");
            Place(view._mapPlace,
                portrait: Placement(0.5f, 1, 0.5f, 1, 0.5f, 1, 0, -490, 900, 92),
                landscape: Placement(0.5f, 1, 0.5f, 1, 0.5f, 1, 0, -132, 900, 92));
            view._modalPlace = UiKit.Node(root, "ModalPlace");
            Place(view._modalPlace,
                portrait: Placement(0.5f, 1, 0.5f, 1, 0.5f, 1, 0, -132, 900, 92),
                landscape: Placement(0.5f, 1, 0.5f, 1, 0.5f, 1, 0, -2, 900, 92));
            view._body = UiKit.Node(view._mapPlace, "Body").Fill();
            _kit.Image(view._body, "Fill", "panel", Theme.Panel).rectTransform.Fill();
            view._stripe = _kit.Image(view._body, "Stripe", "bar", Theme.Accent);
            view._stripe.rectTransform.Left(20, 10, 52);
            view._text = _kit.Text(view._body, "Text", 34, Theme.Text, TextAlignmentOptions.Left, true);
            view._text.rectTransform.Fill(50, 0, 24, 0);
            return view;
        }

        private T ModalScreen<T>(string name, int order, float height) where T : UiScreen =>
            Screen<T>(name, order, modal: true,
                portrait: Placement(0, 0, 1, 0, 0.5f, 0, 0, Edge, -Edge * 2, height),
                landscape: Placement(0.5f, 0, 0.5f, 0, 0.5f, 0, 0, Edge, WideScreenWidth, height));

        private T Screen<T>(string name, int order, bool modal, OrientationLayout.Placement portrait, OrientationLayout.Placement landscape)
            where T : UiScreen
        {
            var root = ScreenRoot(name, order);
            Group(root.gameObject);
            Button scrim = null;
            if (modal)
            {
                var image = _kit.Image(root, "Scrim", null, Theme.Scrim);
                image.rectTransform.Fill();
                image.raycastTarget = true;
                scrim = image.gameObject.AddComponent<Button>();
                scrim.transition = Selectable.Transition.None;
                scrim.navigation = new Navigation { mode = Navigation.Mode.None };
            }

            var frame = UiKit.Node(SafeArea(root), "Frame");
            Place(frame, portrait, landscape);

            var view = root.gameObject.AddComponent<T>();
            view._theme = Theme;
            view._scrim = scrim;
            view._body = _kit.Panel(frame, "Body");
            view._closeButton = _kit.IconButton(view._body, "Close", "close", 52);
            view._closeButton.Rect().At(1, 1, -20, -20, 104, 104);
            return view;
        }

        private static RectTransform ScreenRoot(string name, int order)
        {
            var root = UiKit.Node(null, name).Fill();
            SortAbove(root, order);
            root.gameObject.AddComponent<GraphicRaycaster>();
            return root;
        }

        private static RectTransform SafeArea(Transform parent)
        {
            var safe = UiKit.Node(parent, "SafeArea").Fill();
            safe.gameObject.AddComponent<SafeAreaFitter>();
            return safe;
        }

        private void Caption(Transform parent, string key, float top) =>
            _kit.Label(parent, key, 30, Theme.TextMuted, TextAlignmentOptions.Left).rectTransform.Top(32, 32, top, 40);

        private static RawImage Raw(Transform parent, string name, Texture texture, Color color)
        {
            var image = UiKit.Node(parent, name).Fill().gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static CanvasGroup Group(GameObject target) =>
            target.TryGetComponent<CanvasGroup>(out var group) ? group : target.AddComponent<CanvasGroup>();

        private static OrientationLayout.Placement Placement(float minX, float minY, float maxX, float maxY,
            float pivotX, float pivotY, float x, float y, float width, float height) =>
            new OrientationLayout.Placement(new Vector2(minX, minY), new Vector2(maxX, maxY),
                new Vector2(pivotX, pivotY), new Vector2(x, y), new Vector2(width, height));

        private static void Place(RectTransform rect, OrientationLayout.Placement portrait, OrientationLayout.Placement landscape)
        {
            var layout = rect.gameObject.AddComponent<OrientationLayout>();
            layout._portrait = portrait;
            layout._landscape = landscape;
            layout.Apply(landscape: false);
        }

        internal static T Nested<T>(T prefab, Transform parent, string name) where T : Component
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, parent);
            instance.name = name;
            return instance.GetComponent<T>();
        }

        private T Save<T>(T view) where T : Component
        {
            var source = view.gameObject;
            var path = $"{_folder}/{source.name}.prefab";
            var asset = PrefabUtility.SaveAsPrefabAsset(source, path);
            Object.DestroyImmediate(source);
            return asset.GetComponent<T>();
        }
    }
}
