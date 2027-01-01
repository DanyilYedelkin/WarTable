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
        private const float Gap = 12;
        private const float CommanderWidth = 300;
        private const float TopHeight = 116;
        private const float SlotWidth = 390;
        private const float LogRowHeight = 48;
        private const float BarHeight = 132;
        private const float BarWidth = 760; // in landscape
        private const float MiniMapSize = 220;
        private const float ChatTop = Edge + BarHeight + Gap + 96;
        private const float ModalStrip = 96; // free space above modal screens in landscape, for toasts

        private readonly UiKit _kit;
        private readonly string _folder;
        private readonly Texture2D _terrain;
        private readonly Texture2D _grid;
        private readonly Material _table;
        private readonly Material _route;

        public PrefabBuilder(UiKit kit, string folder, Texture2D terrain, Texture2D grid, Material table, Material route)
        {
            _kit = kit;
            _folder = folder;
            _terrain = terrain;
            _grid = grid;
            _table = table;
            _route = route;
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
        }

        private UiTheme Theme => _kit.Theme;

        public MapView Map()
        {
            var marker = Marker("Marker");
            var baseMarker = Marker("BaseMarker", isBase: true);
            var token = MarchToken();
            var battle = BattleEffect();
            var seal = Seal();
            var piece = PieceEffect();

            var root = ScreenRoot("Map", 0);
            var view = root.gameObject.AddComponent<MapView>();
            view._theme = Theme;
            view._markerPrefab = marker;
            view._basePrefab = baseMarker;
            view._tokenPrefab = token;

            view._terrain = Raw(root, "Terrain", _terrain, Color.white);
            view._terrain.raycastTarget = true;
            view._terrain.material = _table;
            view._input = view._terrain.gameObject.AddComponent<MapInputSurface>();
            view._grid = Raw(root, "Grid", _grid, new Color(1, 1, 1, 0.55f));

            view._content = UiKit.Node(root, "Content").Center(0, 0);
            view._content.gameObject.AddComponent<Canvas>(); // moving a canvas as a whole doesn't rebuild its batches
            var routes = UiKit.Node(view._content, "Routes").Center(0, 0);
            routes.gameObject.AddComponent<CanvasRenderer>();
            view._routes = routes.gameObject.AddComponent<RouteGraphic>();
            view._routes.raycastTarget = false;
            view._routes.material = _route;
            view._selection = _kit.Image(view._content, "Selection", "selection", Theme.Accent).rectTransform.Center(148, 148);
            view._markerRoot = UiKit.Node(view._content, "Markers").Center(0, 0);
            view._table = Table(view);
            view._effects = UiKit.Node(view._content, "Effects").Center(0, 0).gameObject.AddComponent<MapEffects>();
            view._effects._theme = Theme;
            view._effects._battlePrefab = battle;
            view._effects._sealPrefab = seal;
            view._effects._piecePrefab = piece;
            view._tokenRoot = UiKit.Node(view._content, "Tokens").Center(0, 0);
            view._tokenRoot.gameObject.AddComponent<Canvas>(); // so that marching armies don't rebuild the markers

            var reticle = _kit.Image(root, "Reticle", "reticle", Theme.Panel);
            reticle.rectTransform.Center(110, 110);
            view._reticle = Group(reticle.gameObject);
            view._reticle.alpha = 0;
            view._order = OrderOverlay(root);
            return Save(view);
        }

        private TableLayer Table(MapView map)
        {
            var root = UiKit.Node(map._content, "Table").Center(0, 0);
            var view = root.gameObject.AddComponent<TableLayer>();
            view._theme = Theme;
            view._terrain = map._terrain;
            view._grid = map._grid;
            view._routes = map._routes;
            view._markers = Group(map._markerRoot.gameObject);
            view._group = Group(root.gameObject);
            view._group.alpha = 0;
            var pieces = UiKit.Node(root, "Pieces").Center(0, 0);
            pieces.gameObject.AddComponent<CanvasRenderer>();
            view._pieces = pieces.gameObject.AddComponent<PieceGraphic>();
            view._pieces._theme = Theme;
            view._pieces._shadow = _kit.Sprite("disc");
            view._pieces.raycastTarget = false;
            view._banners = new ClanBannerView[Clans.All.Length];
            for (var i = 0; i < view._banners.Length; i++) view._banners[i] = ClanBanner(root, "Banner" + i);
            return view;
        }

        private ClanBannerView ClanBanner(Transform parent, string name)
        {
            var root = UiKit.Node(parent, name).Center(0, 0);
            var view = root.gameObject.AddComponent<ClanBannerView>();
            _kit.Image(root, "Shadow", "disc", new Color(0.12f, 0.08f, 0.03f, 0.45f)).rectTransform.Center(70, 24).anchoredPosition = new Vector2(8, 0);
            _kit.Image(root, "Pole", "bar", Theme.Wood).rectTransform.Center(12, 176).anchoredPosition = new Vector2(0, 86);
            _kit.Image(root, "Beam", "bar", Theme.Wood).rectTransform.Center(112, 12).anchoredPosition = new Vector2(0, 166);
            view._cloth = _kit.Image(root, "Cloth", "cloth", Theme.Ally);
            view._cloth.rectTransform.Center(112, 124).anchoredPosition = new Vector2(0, 104);
            view._emblem = _kit.Image(root, "Emblem", "sun", Theme.TextOnAccent);
            view._emblem.rectTransform.Center(58, 58).anchoredPosition = new Vector2(0, 116);
            var plate = _kit.Image(root, "NamePlate", "bar", Theme.Panel);
            plate.rectTransform.Center(210, 42).anchoredPosition = new Vector2(0, -26);
            view._name = _kit.Text(plate.transform, "Name", 30, Theme.Text, TextAlignmentOptions.Center, true);
            view._name.rectTransform.Fill();
            return view;
        }

        private OrderOverlay OrderOverlay(Transform parent)
        {
            var root = UiKit.Node(parent, "Order").Fill();
            root.gameObject.AddComponent<Canvas>(); // the arrow changes in every frame
            var view = root.gameObject.AddComponent<OrderOverlay>();
            view._theme = Theme;
            view._group = Group(root.gameObject);
            var arrow = UiKit.Node(root, "Arrow").Center(0, 0);
            arrow.gameObject.AddComponent<CanvasRenderer>();
            view._arrow = arrow.gameObject.AddComponent<OrderArrow>();
            view._arrow.raycastTarget = false;
            var hint = _kit.Image(root, "Hint", "panel", Theme.Panel);
            view._hint = hint.rectTransform.Center(360, 72);
            view._hintEdge = _kit.Image(hint.transform, "Edge", "panelline", Theme.Player);
            view._hintEdge.rectTransform.Fill();
            view._text = _kit.Text(hint.transform, "Text", 34, Theme.Text, TextAlignmentOptions.Center, true);
            view._text.rectTransform.Fill();
            return view;
        }

        public HudView Hud()
        {
            var slotPrefab = MarchSlot();
            var pillPrefab = ResourcePill();
            var lootPrefab = LootIcon();
            var logRow = NetworkLogRow();

            var root = ScreenRoot("Hud", 10);
            var view = root.gameObject.AddComponent<HudView>();
            view._group = Group(root.gameObject);
            var safe = SafeArea(root);

            view._commander = Commander(safe);
            var resources = UiKit.Node(safe, "Resources");
            Place(resources,
                portrait: Placement(0, 1, 1, 1, 0, 1, Edge + CommanderWidth + Gap, -Edge, -Edge * 2 - CommanderWidth - Gap, TopHeight),
                landscape: Placement(0, 1, 0, 1, 0, 1, Edge + CommanderWidth + Gap, -Edge, 860, 76));
            view._resources = new ResourcePill[4];
            for (var i = 0; i < 4; i++)
            {
                view._resources[i] = Nested(pillPrefab, resources, "Resource" + i);
                Place(view._resources[i].Rect(), portrait: Cell(i % 2, 2, 1 - i / 2, 2), landscape: Cell(i, 4, 0, 1));
                view._resources[i]._icon.GetComponent<Image>().sprite = Theme.ResourceIcons[i];
                view._resources[i]._icon.GetComponent<Image>().color = Theme.ResourceColors[i];
            }

            var slots = UiKit.Node(safe, "Marches").At(0, 1, Edge, -Edge - TopHeight - Gap, SlotWidth, 340);
            view._slots = new MarchSlotView[3];
            for (var i = 0; i < 3; i++)
            {
                view._slots[i] = Nested(slotPrefab, slots, "March" + i);
                view._slots[i].Rect().Top(0, 0, i * 116, 106);
            }

            var chip = _kit.Image(safe, "Status", "panel", Theme.Panel);
            Place(chip.rectTransform,
                portrait: Placement(1, 1, 1, 1, 1, 1, -Edge, -Edge - TopHeight - Gap, 380, 76),
                landscape: Placement(1, 1, 1, 1, 1, 1, -Edge, -Edge, 380, 76));
            view._statusChip = Group(chip.gameObject);
            view._statusChip.alpha = 0;
            _kit.Image(chip.transform, "Icon", "network", Theme.Warning).rectTransform.Left(20, 44, 44);
            view._statusText = _kit.Text(chip.transform, "Text", 32, Theme.Text, TextAlignmentOptions.Left, true);
            view._statusText.rectTransform.Fill(80, 0, 16, 0);

            view._alert = Alert(safe);

            view._homeArrow = HomeArrow(safe);
            view._miniMap = MiniMap(safe);
            view._zoomOutButton = _kit.IconButton(safe, "ZoomOut", "minus");
            view._zoomInButton = _kit.IconButton(safe, "ZoomIn", "plus");
            PlaceAboveMiniMap(view._zoomOutButton, 0);
            PlaceAboveMiniMap(view._zoomInButton, 1);
            view._chatPreview = ChatPreview(safe);

            var bar = _kit.Image(safe, "Bar", "panel", Theme.Panel);
            bar.raycastTarget = false;
            Place(bar.rectTransform,
                portrait: Placement(0, 0, 1, 0, 0.5f, 0, 0, Edge, -Edge * 2, BarHeight),
                landscape: Placement(0, 0, 0, 0, 0, 0, Edge, Edge, BarWidth, BarHeight));
            view._homeButton = BarButton(bar.transform, 0, "Home", "home", "hud.base");
            view._reportsButton = BarButton(bar.transform, 1, "Reports", "report", "hud.reports");
            view._reportsBadge = Badge(view._reportsButton.transform);
            view._allianceButton = BarButton(bar.transform, 2, "Alliance", "alliance", "hud.clan");
            view._allianceBadge = Badge(view._allianceButton.transform);
            view._netLabButton = BarButton(bar.transform, 3, "NetLabButton", "network", "hud.network");
            view._netLab = NetLab(safe);
            view._networkLog = NetworkLog(safe, logRow);
            view._toast = Toast(safe);
            view._performance = Performance(safe);

            var loot = UiKit.Node(root, "Loot").Fill();
            loot.gameObject.AddComponent<Canvas>(); // so that the flying icons don't rebuild the rest
            view._loot = loot.gameObject.AddComponent<LootFlightView>();
            view._loot._iconPrefab = lootPrefab;
            return Save(view);
        }

        private CommanderView Commander(Transform parent)
        {
            var button = _kit.Button(parent, "Commander", Theme.Panel);
            button.Rect().At(0, 1, Edge, -Edge, CommanderWidth, TopHeight);
            var view = button.gameObject.AddComponent<CommanderView>();
            view._button = button;
            _kit.Image(button.transform, "Plate", "octagon", Theme.Track).rectTransform.Left(10, 96, 96);
            _kit.Image(button.transform, "Rim", "octagonline", Theme.Player).rectTransform.Left(10, 96, 96);
            _kit.Image(button.transform, "Crown", "crown", Theme.Accent).rectTransform.Left(33, 50, 50).anchoredPosition = new Vector2(33, 8);
            var level = _kit.Image(button.transform, "LevelPlate", "bar", Theme.Player);
            level.rectTransform.At(0, 0, 32, 4, 52, 32);
            view._level = _kit.Text(level.transform, "Level", 26, Theme.TextOnAccent, TextAlignmentOptions.Center, true);
            view._level.rectTransform.Fill();
            _kit.Label(button.transform, "hud.power", 26, Theme.TextMuted, TextAlignmentOptions.Left).rectTransform.Top(118, 10, 18, 34);
            view._power = _kit.Text(button.transform, "Power", 38, Theme.Text, TextAlignmentOptions.Left, true);
            view._power.rectTransform.Top(118, 10, 52, 46);
            return view;
        }

        private Button BarButton(Transform bar, int column, string name, string icon, string key)
        {
            var button = _kit.Button(bar, name, Theme.Button);
            button.Rect().Column(column, 4, 8);
            button.Rect().offsetMin += new Vector2(column == 0 ? 8 : 0, 8);
            button.Rect().offsetMax -= new Vector2(column == 3 ? 8 : 0, 8);
            _kit.Image(button.transform, "Icon", icon, Theme.Text).rectTransform.Center(56, 56).anchoredPosition = new Vector2(0, 16);
            _kit.Label(button.transform, key, 26, Theme.Text, TextAlignmentOptions.Center, true).rectTransform.Bottom(4, 4, 8, 34);
            return button;
        }

        private ChatPreviewView ChatPreview(Transform parent)
        {
            var button = _kit.Button(parent, "ChatPreview", Theme.Panel);
            Place(button.Rect(),
                portrait: Placement(0, 0, 1, 0, 0, 0, Edge, ChatTop - 96, -Edge * 2 - MiniMapSize - Gap, 96),
                landscape: Placement(0, 0, 0, 0, 0, 0, Edge, ChatTop - 96, BarWidth, 96));
            var view = button.gameObject.AddComponent<ChatPreviewView>();
            view._button = button;
            _kit.Image(button.transform, "Icon", "chat", Theme.TextMuted).rectTransform.Left(20, 52, 52);
            var content = UiKit.Node(button.transform, "Content").Fill(90, 0, 16, 0);
            view._group = Group(content.gameObject);
            view._author = _kit.Text(content, "Author", 26, Theme.Accent, TextAlignmentOptions.Left, true);
            view._author.rectTransform.Top(0, 0, 10, 34);
            view._message = _kit.Text(content, "Message", 30, Theme.Text, TextAlignmentOptions.Left);
            view._message.rectTransform.Top(0, 0, 46, 40);
            view._message.richText = false; // no tags from player input
            return view;
        }

        private MiniMapView MiniMap(Transform parent)
        {
            var root = _kit.Image(parent, "MiniMap", "panel", Theme.Panel);
            Place(root.rectTransform,
                portrait: Placement(1, 0, 1, 0, 1, 0, -Edge, Edge + BarHeight + Gap, MiniMapSize, MiniMapSize),
                landscape: Placement(1, 0, 1, 0, 1, 0, -Edge, Edge, MiniMapSize, MiniMapSize));
            root.gameObject.AddComponent<Canvas>(); // the frame changes while the map moves
            root.gameObject.AddComponent<GraphicRaycaster>();
            var view = root.gameObject.AddComponent<MiniMapView>();
            UiKit.Blocker(root.transform);
            view._map = Raw(root.transform, "Map", _terrain, Color.white);
            view._map.rectTransform.Center(MiniMapSize - 16, MiniMapSize - 16);
            view._map.material = _table;
            view._frame = _kit.Image(view._map.transform, "Frame", "frame", Theme.Text).rectTransform.At(0, 0, 0, 0, 60, 60);
            view._home = MiniMapDot(view._map.transform, "Home", Theme.Player);
            view._attack = MiniMapDot(view._map.transform, "Attack", Theme.Enemy);
            view._frame.pivot = Vector2.one / 2;
            return view;
        }

        private RectTransform MiniMapDot(Transform parent, string name, Color color)
        {
            var dot = UiKit.Node(parent, name).At(0, 0, 0, 0, 22, 22);
            dot.pivot = Vector2.one / 2;
            _kit.Image(dot, "Edge", "disc", Theme.Track).rectTransform.Fill();
            _kit.Image(dot, "Fill", "disc", color).rectTransform.Fill(4, 4, 4, 4);
            return dot;
        }

        private static void PlaceAboveMiniMap(Button button, int column)
        {
            const float width = (MiniMapSize - Gap) / 2;
            var x = -Edge - MiniMapSize + width + column * (width + Gap);
            Place(button.Rect(),
                portrait: Placement(1, 0, 1, 0, 1, 0, x, Edge + BarHeight + MiniMapSize + Gap * 2, width, width),
                landscape: Placement(1, 0, 1, 0, 1, 0, x, Edge + MiniMapSize + Gap, width, width));
        }

        private HomeArrowView HomeArrow(Transform parent)
        {
            // the part of the screen that nothing else uses
            var area = UiKit.Node(parent, "HomeArrowArea");
            Place(area,
                portrait: Placement(0, 0, 1, 1, 0.5f, 0.5f, 0, 25, -150, -1180),
                landscape: Placement(0, 0, 1, 1, 0.5f, 0.5f, 90, -10, -850, -320));
            var button = _kit.Button(area, "HomeArrow", Theme.Panel);
            button.Rect().Center(104, 104);
            button.GetComponent<Image>().sprite = _kit.Sprite("disc");
            button.GetComponent<Image>().type = Image.Type.Simple;
            var view = button.gameObject.AddComponent<HomeArrowView>();
            view._button = button;
            view._arrow = UiKit.Node(button.transform, "Arrow").Center(0, 0);
            _kit.Image(view._arrow, "Head", "pointer", Theme.Player).rectTransform.Center(40, 40).anchoredPosition = new Vector2(64, 0);
            _kit.Image(button.transform, "Icon", "home", Theme.Player).rectTransform.Center(46, 46).anchoredPosition = new Vector2(0, 14);
            view._distance = _kit.Text(button.transform, "Distance", 26, Theme.Text, TextAlignmentOptions.Center, true);
            view._distance.rectTransform.Center(90, 32).anchoredPosition = new Vector2(0, -26);
            button.gameObject.SetActive(false);
            return view;
        }

        private static OrientationLayout.Placement Cell(int column, int columns, int row, int rows)
        {
            var min = new Vector2(column / (float)columns, row / (float)rows);
            var size = new Vector2(1f / columns, 1f / rows);
            return new OrientationLayout.Placement(min, min + size, Vector2.one / 2, Vector2.zero,
                new Vector2(columns > 1 ? -Gap / 2 : 0, rows > 1 ? -Gap / 2 : 0));
        }

        public PlaceMenu PlaceMenu()
        {
            var root = ScreenRoot("PlaceMenu", 12); // above the alert and the toasts of the HUD
            Group(root.gameObject);
            var view = root.gameObject.AddComponent<PlaceMenu>();
            view._theme = Theme;
            view._body = UiKit.Node(root, "Body").Center(0, 0);
            view._center = UiKit.Node(view._body, "Center").Center(0, 0);

            var plate = _kit.Image(view._center, "TitlePlate", "panel", Theme.Panel);
            plate.rectTransform.Center(540, 104).anchoredPosition = new Vector2(0, -128);
            view._title = _kit.Title(plate.transform, 32, TextAlignmentOptions.Center);
            view._title.rectTransform.Top(12, 12, 8, 44);
            view._detail = _kit.Text(plate.transform, "Detail", 30, Theme.TextMuted, TextAlignmentOptions.Center, true);
            view._detail.rectTransform.Top(12, 12, 52, 42);

            view._main = MenuItem(view._center, "Main", Theme.Accent, Theme.TextOnAccent);
            view._second = MenuItem(view._center, "Second", Theme.Button, Theme.Text);
            view._info = MenuItem(view._center, "Info", Theme.Button, Theme.Text);
            view._attackIcon = _kit.Sprite("infantry");
            view._raidIcon = _kit.Sprite("sack");
            view._guardIcon = _kit.Sprite("shield");
            view._rallyIcon = _kit.Sprite("alliance");
            view._recallIcon = _kit.Sprite("recall");
            view._infoIcon = _kit.Sprite("info");
            view._firstSelected = view._main._button;
            return Save(view);
        }

        private PlaceMenuItem MenuItem(Transform parent, string name, Color color, Color iconColor)
        {
            var button = _kit.Button(parent, name, color);
            button.Rect().Center(124, 124);
            button.GetComponent<Image>().sprite = _kit.Sprite("coin");
            button.GetComponent<Image>().type = Image.Type.Simple;
            var view = button.gameObject.AddComponent<PlaceMenuItem>();
            view._button = button;
            view._icon = _kit.Image(button.transform, "Icon", "infantry", iconColor);
            view._icon.rectTransform.Center(62, 62);
            var plate = _kit.Image(button.transform, "LabelPlate", "bar", Theme.Panel);
            plate.rectTransform.At(0.5f, 0, 0, -30, 168, 40);
            view._label = _kit.Text(plate.transform, "Label", 27, Theme.Text, TextAlignmentOptions.Center, true);
            view._label.rectTransform.Fill(4, 0, 4, 0);
            return view;
        }

        public OrderCard Order()
        {
            var view = Screen<OrderCard>("OrderCard", 19, modal: false,
                portrait: Placement(0, 0, 1, 0, 0.5f, 0, 0, Edge, -Edge * 2, 380),
                landscape: Placement(0.5f, 0, 0.5f, 0, 0.5f, 0, 0, Edge, 960, 380));
            var body = view._body;
            view._title = _kit.Title(body, 40, TextAlignmentOptions.Left);
            view._title.rectTransform.Top(32, 140, 22, 54);
            view._verdict = _kit.Text(body, "Verdict", 34, Theme.Player, TextAlignmentOptions.Left, true);
            view._verdict.rectTransform.Top(230, 140, 80, 46);
            _kit.Image(body, "ClockIcon", "clock", Theme.TextMuted).rectTransform.At(0, 1, 32, -80, 44, 44);
            view._time = _kit.Text(body, "Time", 34, Theme.Text, TextAlignmentOptions.Left, true);
            view._time.rectTransform.At(0, 1, 88, -80, 130, 46);
            view._troops = _kit.StatRow(body, "Troops", 138, 28, 4);

            var actions = UiKit.Node(body, "Actions").Bottom(28, 28, 24, ButtonSize - 8);
            view._changeButton = _kit.TextButton(actions, "Change", "order.change");
            view._changeButton.Rect().Column(0, 2, 12);
            view._sendButton = _kit.TextButton(actions, "Send", "dispatch.send", primary: true);
            view._sendButton.Rect().Column(1, 2, 12);
            view._firstSelected = view._sendButton;
            return Save(view);
        }

        public TargetSheet Target()
        {
            var view = Screen<TargetSheet>("TargetSheet", 20, modal: false,
                portrait: Placement(0, 0, 1, 0, 0.5f, 0, 0, Edge, -Edge * 2, 612),
                landscape: Placement(1, 0, 1, 0, 1, 0, -Edge, Edge, 900, 612));
            var body = view._body;

            view._plate = _kit.Image(body, "Plate", "hex", Theme.Track);
            view._plate.rectTransform.At(0, 1, 28, -24, 124, 124);
            view._rim = _kit.Image(body, "Rim", "hexline", Theme.Neutral);
            view._rim.rectTransform.At(0, 1, 28, -24, 124, 124);
            view._icon = _kit.Image(view._rim.transform, "Icon", "camp", Theme.Neutral);
            view._icon.rectTransform.Center(64, 64);
            view._title = _kit.Title(body, 44, TextAlignmentOptions.Left);
            view._title.rectTransform.Top(172, 140, 30, 58);
            view._status = _kit.Text(body, "Status", 32, Theme.Neutral, TextAlignmentOptions.Left);
            view._status.rectTransform.Top(172, 140, 90, 44);

            Caption(body, "target.garrison", 164);
            view._garrison = _kit.StatRow(body, "Garrison", 206, 28, 4);
            view._secondCaption = _kit.Text(body, "SecondCaption", 30, Theme.TextMuted, TextAlignmentOptions.Left);
            view._secondCaption.rectTransform.Top(32, 32, 304, 40);
            view._secondRow = _kit.StatRow(body, "SecondRow", 346, 28, 4);

            var actions = UiKit.Node(body, "Actions").Bottom(28, 28, 28, ButtonSize);
            view._mainButton = _kit.Button(actions, "Main", Theme.Accent);
            view._mainButton.Rect().Column(0, 2, 12);
            view._mainLabel = ButtonText(view._mainButton, 42, Theme.TextOnAccent);
            view._secondButton = _kit.Button(actions, "Second", Theme.Button);
            view._secondButton.Rect().Column(1, 2, 12);
            view._secondLabel = ButtonText(view._secondButton, 38, Theme.Text);
            view._firstSelected = view._mainButton;
            return Save(view);
        }

        public DispatchScreen Dispatch()
        {
            var rowPrefab = TroopRow();
            var view = ModalScreen<DispatchScreen>("DispatchScreen", 21, height: 960);
            var body = view._body;

            view._title = _kit.Title(body, 42, TextAlignmentOptions.Left);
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
            var loot = UiKit.Node(travel, "LootInfo").Fill();
            view._lootInfo = loot.gameObject;
            _kit.Image(loot, "SackIcon", "sack", Theme.TextMuted).rectTransform.At(0, 0, 216, 64, 48, 48);
            view._loot = _kit.Text(loot, "Loot", 32, Theme.Text, TextAlignmentOptions.Left, true);
            view._loot.rectTransform.At(0, 0, 272, 60, 262, 56);

            var gather = UiKit.Node(body, "GatherPicker").At(0, 0, 28, 28, 500, ButtonSize);
            view._gatherPicker = gather.gameObject;
            _kit.Image(gather, "ClockIcon", "clock", Theme.TextMuted).rectTransform.Left(4, 48, 48);
            view._gatherButtons = new Button[RallyRules.GatherSeconds.Length];
            view._gatherLabels = new TMP_Text[view._gatherButtons.Length];
            view._gatherMarks = new GameObject[view._gatherButtons.Length];
            for (var i = 0; i < view._gatherButtons.Length; i++)
            {
                var button = _kit.Button(gather, "Time" + i, Theme.Button);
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
            var body = UiKit.Node(view._body, "Content").Fill();
            view._content = body.gameObject;

            var empty = UiKit.Node(view._body, "Empty").Fill();
            view._empty = empty.gameObject;
            empty.gameObject.SetActive(false);
            _kit.Image(empty, "Icon", "infantry", Theme.Outline).rectTransform.At(0.5f, 0.5f, 0, 90, 180, 180);
            _kit.Label(empty, "report.empty", 44, Theme.Text, TextAlignmentOptions.Center, true).rectTransform.StretchMiddle(40, 40, 60).anchoredPosition = new Vector2(0, -60);
            _kit.Label(empty, "report.hint", 32, Theme.TextMuted, TextAlignmentOptions.Center).rectTransform.StretchMiddle(40, 40, 50).anchoredPosition = new Vector2(0, -120);

            view._banner = _kit.Image(body, "Banner", "panel", Theme.Player);
            view._banner.rectTransform.Top(20, 140, 20, 116);
            view._result = _kit.Text(view._banner.transform, "Result", 56, Theme.TextOnAccent, TextAlignmentOptions.Left, true);
            view._result.rectTransform.Fill(28, 0, 480, 0);
            view._subtitle = _kit.Text(view._banner.transform, "Subtitle", 34, Theme.TextOnAccent, TextAlignmentOptions.Right);
            view._subtitle.rectTransform.Fill(330, 0, 28, 0);

            view._oursCaption = _kit.Text(body, "Ours", 30, Theme.TextMuted, TextAlignmentOptions.Left);
            view._oursCaption.rectTransform.At(0, 1, 32, -156, 400, 42);
            view._theirsCaption = _kit.Text(body, "Theirs", 30, Theme.TextMuted, TextAlignmentOptions.Right);
            view._theirsCaption.rectTransform.At(1, 1, -32, -156, 400, 42);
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
            view._chatTab = _kit.TextButton(tabs, "ChatTab", "alliance.chat");
            view._chatTab.Rect().Column(1, 2, 12);
            var mark = _kit.Image(tabs, "Mark", "bar", Theme.Accent);
            mark.rectTransform.Bottom(30, 30, 10, 8);
            view._tabMark = mark.gameObject.AddComponent<TabMark>();
            view._tabMark._tabCount = 2;
            view._tabMark.SetTweenValue(0);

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
            var empty = _kit.Label(view._chat.transform, "chat.empty", 34, Theme.TextMuted, TextAlignmentOptions.Center);
            empty.rectTransform.Fill();
            view._chatEmpty = empty.gameObject;
            view._chatBottom = footer;
            view._optionalButtonHeight = optional + 12;
            view._chat.Rect().Fill(0, view._chatBottom, 0, 0);
            view._retryButton = _kit.Button(chat, "Retry", Theme.Button);
            view._retryButton.Rect().Bottom(0, 0, footer, optional);
            view._retryLabel = ButtonText(view._retryButton, 34, Theme.Enemy);
            view._rallyButton = _kit.Button(chat, "Rally", Theme.Button);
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

        private MarkerView Marker(string name, bool isBase = false)
        {
            var root = UiKit.Node(null, name).Center(100, 100);
            var view = root.gameObject.AddComponent<MarkerView>();
            view._theme = Theme;
            view._group = Group(root.gameObject);
            view._clusterPlate = _kit.Sprite("disc");
            view._clusterRim = _kit.Sprite("ring");
            view._plate = _kit.Image(root, "Plate", "hex", Theme.Panel);
            view._plate.rectTransform.Center(100, 100);
            view._rim = _kit.Image(root, "Rim", "hexline", Theme.Neutral);
            view._rim.rectTransform.Center(94, 94);
            view._icon = _kit.Image(root, "Icon", "camp", Theme.Neutral);
            view._icon.rectTransform.At(0.5f, 0.5f, 0, 8, 46, 46);
            var plate = _kit.Image(root, "LevelPlate", "bar", Theme.Panel);
            plate.rectTransform.At(0.5f, 0, 0, -8, 56, 34);
            view._labelPlate = plate;
            view._label = _kit.Text(plate.transform, "Level", 30, Theme.Text, TextAlignmentOptions.Center, true);
            view._label.rectTransform.Fill();
            if (isBase) view._baseTag = BaseTag(root);
            return Save(view);
        }

        private BaseTagView BaseTag(Transform parent)
        {
            var root = UiKit.Node(parent, "BaseTag").Center(0, 0);
            var view = root.gameObject.AddComponent<BaseTagView>();
            view._theme = Theme;
            var plate = _kit.Image(root, "NamePlate", "bar", Theme.Panel);
            view._plate = plate.rectTransform.At(0.5f, 1, 0, -60, 200, 36);
            view._emblem = _kit.Image(plate.transform, "Emblem", "sun", Theme.Ally);
            view._emblem.rectTransform.Left(8, 26, 26);
            view._name = _kit.Text(plate.transform, "Name", 25, Theme.Text, TextAlignmentOptions.Center, true);
            view._name.rectTransform.Fill(38, 0, 8, 0);
            var crown = _kit.Image(root, "Crown", "crown", Theme.Accent);
            crown.rectTransform.Center(44, 44).anchoredPosition = new Vector2(0, 62);
            view._crown = crown.gameObject;

            var shield = UiKit.Node(root, "Shield").Center(0, 0);
            view._shield = shield.gameObject;
            _kit.Image(shield, "Bubble", "glow", WithAlpha(Theme.Shield, 0.4f)).rectTransform.Center(190, 190);
            _kit.Image(shield, "Edge", "ring", Theme.Shield).rectTransform.Center(140, 140);
            var timer = _kit.Image(shield, "TimerPlate", "bar", Theme.Panel);
            timer.rectTransform.Center(84, 36).anchoredPosition = new Vector2(0, 74);
            view._timer = _kit.Text(timer.transform, "Timer", 26, Theme.Shield, TextAlignmentOptions.Center, true);
            view._timer.rectTransform.Fill();
            return view;
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        private AlertView Alert(Transform parent)
        {
            var button = _kit.Button(parent, "Alert", Theme.Panel);
            Place(button.Rect(),
                portrait: Placement(1, 1, 1, 1, 1, 1, -Edge, -Edge - TopHeight - 76 - Gap * 2, 470, 106),
                landscape: Placement(1, 1, 1, 1, 1, 1, -Edge, -Edge - 76 - Gap, 470, 106));
            var view = button.gameObject.AddComponent<AlertView>();
            view._button = button;
            _kit.Image(button.transform, "Outline", "panelline", Theme.Enemy).rectTransform.Fill();
            view._icon = _kit.Image(button.transform, "Icon", "alert", Theme.Enemy).rectTransform.Left(18, 60, 60);
            view._title = _kit.Text(button.transform, "Title", 28, Theme.Text, TextAlignmentOptions.Left, true);
            view._title.rectTransform.Top(96, 14, 12, 40);
            view._status = _kit.Text(button.transform, "Status", 30, Theme.Warning, TextAlignmentOptions.Left, true);
            view._status.rectTransform.Top(96, 14, 54, 38);
            button.gameObject.SetActive(false);
            return view;
        }

        private BattleEffectView BattleEffect()
        {
            var root = UiKit.Node(null, "BattleEffect").Center(100, 100);
            var view = root.gameObject.AddComponent<BattleEffectView>();
            view._flash = _kit.Image(root, "Flash", "disc", Color.white);
            view._flash.rectTransform.Center(120, 120);
            view._ring = _kit.Image(root, "Ring", "ring", Theme.Accent);
            view._ring.rectTransform.Center(130, 130);
            view._sparks = new Image[8];
            for (var i = 0; i < view._sparks.Length; i++)
            {
                view._sparks[i] = _kit.Image(root, "Spark" + i, "disc", Theme.Accent);
                view._sparks[i].rectTransform.Center(26, 26);
            }
            return Save(view);
        }

        private SealView Seal()
        {
            var root = UiKit.Node(null, "Seal").Center(150, 150);
            var view = root.gameObject.AddComponent<SealView>();
            view._theme = Theme;
            view._group = Group(root.gameObject);
            _kit.Image(root, "Shadow", "disc", new Color(0, 0, 0, 0.35f)).rectTransform.Center(150, 150).anchoredPosition = new Vector2(6, -8);
            _kit.Image(root, "Wax", "wax", Theme.Wax).rectTransform.Center(160, 160);
            _kit.Image(root, "Rim", "ring", new Color(0.3f, 0.04f, 0.04f, 0.7f)).rectTransform.Center(112, 112);
            _kit.Image(root, "Emblem", "sun", new Color32(0xF3, 0xB7, 0xA6, 0xFF)).rectTransform.Center(64, 64);
            return Save(view);
        }

        private PieceEffectView PieceEffect()
        {
            var root = UiKit.Node(null, "PieceEffect").Center(0, 0);
            var view = root.gameObject.AddComponent<PieceEffectView>();
            view._theme = Theme;
            view._group = Group(root.gameObject);
            view._shadow = _kit.Image(root, "Shadow", "disc", new Color(0.1f, 0.06f, 0.02f, 0.5f)).rectTransform.Center(120, 44);
            view._piece = _kit.Image(root, "Piece", "figure", Theme.Wood);
            view._piece.rectTransform.Center(150, 150).pivot = new Vector2(0.5f, 0.06f);
            return Save(view);
        }

        private LootIconView LootIcon()
        {
            var root = _kit.Image(null, "LootIcon", "disc", Theme.Panel);
            root.rectTransform.Center(64, 64);
            var view = root.gameObject.AddComponent<LootIconView>();
            view._icon = _kit.Image(root.transform, "Icon", "farm", Theme.Accent);
            view._icon.rectTransform.Center(44, 44);
            return Save(view);
        }

        private MarchTokenView MarchToken()
        {
            var root = UiKit.Node(null, "MarchToken").Center(76, 76);
            var view = root.gameObject.AddComponent<MarchTokenView>();
            view._theme = Theme;
            view._group = Group(root.gameObject);
            var disc = UiKit.Node(root, "Disc").Fill();
            view._disc = Group(disc.gameObject);
            view._border = _kit.Image(disc, "Border", "disc", Theme.Panel);
            view._border.rectTransform.Center(76, 76);
            view._plate = _kit.Image(disc, "Plate", "disc", Theme.Accent);
            view._plate.rectTransform.Center(64, 64);
            view._icon = _kit.Image(disc, "Icon", "infantry", Theme.TextOnAccent);
            view._icon.rectTransform.Center(42, 42);
            var piece = UiKit.Node(root, "Piece").Fill();
            view._pieceGroup = Group(piece.gameObject);
            view._pieceGroup.alpha = 0;
            _kit.Image(piece, "Shadow", "disc", new Color(0.12f, 0.08f, 0.03f, 0.45f)).rectTransform.Center(64, 24).anchoredPosition = new Vector2(8, -22);
            view._piece = _kit.Image(piece, "Figure", "figure", Theme.Wood);
            view._piece.rectTransform.Center(92, 92).anchoredPosition = new Vector2(0, 16);
            return Save(view);
        }

        private ResourcePill ResourcePill()
        {
            var root = _kit.Image(null, "ResourcePill", "panel", Theme.Panel);
            root.rectTransform.sizeDelta = new Vector2(240, 84);
            var view = root.gameObject.AddComponent<ResourcePill>();
            view._icon = _kit.Image(root.transform, "Icon", "farm", Theme.Accent).rectTransform.At(0, 0.5f, 18, 0, 42, 42);
            view._value = _kit.Text(root.transform, "Value", 34, Theme.Text, TextAlignmentOptions.Left, true);
            view._value.rectTransform.Fill(74, 0, 10, 0);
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
            view._title.rectTransform.Top(86, 100, 10, 38);
            view._recallButton = _kit.IconButton(root, "Recall", "recall", 48);
            view._recallButton.Rect().At(1, 0.5f, -5, 0, 96, 96);
            view._status = _kit.Text(root, "Status", 30, Theme.TextMuted, TextAlignmentOptions.Left);
            view._status.rectTransform.Top(86, 100, 47, 36);
            view._progress = _kit.Bar(root, "Progress", Theme.Track, Theme.Accent);
            view._progress.Rect().Bottom(18, 110, 9, 8);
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
            view._medal = _kit.Image(root, "Medal", "disc", Theme.Accent);
            view._medal.rectTransform.Left(94, 58, 58);
            view._rank = _kit.Text(root, "Rank", 32, Theme.TextMuted, TextAlignmentOptions.Right, true);
            view._rank.rectTransform.Left(16, 116, 60);
            view._name = _kit.Text(root, "Name", 34, Theme.Text, TextAlignmentOptions.Left, true);
            view._name.rectTransform.Fill(160, 0, 460, 0);
            view._role = _kit.Text(root, "Role", 30, Theme.TextMuted, TextAlignmentOptions.Left);
            view._role.rectTransform.At(1, 0.5f, -290, 0, 150, 60);
            view._power = _kit.Text(root, "Power", 34, Theme.Text, TextAlignmentOptions.Right, true);
            view._power.rectTransform.At(1, 0.5f, -124, 0, 156, 60);
            view._mapButton = RowButton(root, "Map");
            view._mapButton.Rect().At(1, 0.5f, -4, 0, 96, 96);
            _kit.Image(view._mapButton.transform, "Icon", "pin", Theme.Accent).rectTransform.Center(48, 48);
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
            view._avatar = _kit.Image(root, "Avatar", "disc", Theme.Ally);
            view._avatar.rectTransform.At(0, 1, 0, -UI.ChatRow.Gap, 62, 62);
            view._initial = _kit.Text(view._avatar.transform, "Initial", 32, Theme.TextOnAccent, TextAlignmentOptions.Center, true);
            view._initial.rectTransform.Fill();
            view._authorButton = RowTouch(root, "AuthorTouch");
            view._authorButton.Rect().At(0, 1, 0, 0, 420, 96);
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

            view._actionButton = RowButton(root.transform, "Action", Theme.Button);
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

        /// <summary>A touch area over something that is already drawn.</summary>
        private static Button RowTouch(Transform parent, string name)
        {
            var area = UiKit.Blocker(parent);
            area.name = name;
            var button = area.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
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
            view._group = Group(root.gameObject);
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
            var root = UiKit.Node(parent, "NetLab").At(0, 0, Edge, ChatTop + Gap, 860, 464);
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
            _kit.Label(demo, "net.restart", 28, Theme.TextMuted, TextAlignmentOptions.TopLeft).rectTransform.Top(0, 0, 212, 40);
            view._logButton = _kit.TextButton(demo, "Log", "net.log");
            view._logButton.Rect().Top(0, 0, 256, 96);
            return view;
        }

        private NetworkLogPanel NetworkLog(Transform parent, NetworkLogRow rowPrefab)
        {
            const float pad = 28;
            var root = UiKit.Node(parent, "NetworkLog");
            Place(root,
                portrait: Placement(0, 0, 0, 0, 0, 0, Edge, ChatTop + Gap, 860, 700),
                landscape: Placement(0, 0, 0, 1, 0, 0, Edge + SlotWidth + Gap, ChatTop + Gap, 760, -ChatTop - Gap * 2 - Edge - TopHeight));
            SortAbove(root, 11); // the rows change often, the rest of the HUD doesn't
            root.gameObject.AddComponent<GraphicRaycaster>();
            _kit.Panel(root, "Panel");

            var view = root.gameObject.AddComponent<NetworkLogPanel>();
            _kit.Label(root, "net.log", 38, Theme.Text, TextAlignmentOptions.Left, true).rectTransform.At(0, 1, pad, -38, 260, 52);
            view._closeButton = _kit.IconButton(root, "Close", "close", 52);
            view._closeButton.Rect().At(1, 1, -16, -16, 96, 96);

            view._onlyProblems = LabToggle(UiKit.Node(root, "Filter").At(1, 1, -140, -14, 330, 100), "OnlyProblems", "log.problems", 0);
            var counters = UiKit.Node(root, "Counters").Top(pad, pad, 122, 80);
            view._requests = Counter(counters, 0, 4, "log.requests");
            view._transmissions = Counter(counters, 1, 4, "log.transmissions");
            view._executed = Counter(counters, 2, 4, "log.executions");
            view._repeated = Counter(counters, 3, 4, "log.skipped");
            view._list = _kit.List(root, "Events", rowPrefab, LogRowHeight);
            view._list.Rect().Fill(pad, 20, pad, 214);
            return view;
        }

        private NetworkLogRow NetworkLogRow()
        {
            const float keyWidth = 76, repeatWidth = 56, stateWidth = 190;
            var root = UiKit.Node(null, "NetworkLogRow").Top(0, 0, 0, LogRowHeight);
            var view = root.gameObject.AddComponent<NetworkLogRow>();
            view._theme = Theme;
            view._time = LogText(root, "Time", Theme.TextMuted, TextAlignmentOptions.Right);
            view._time.rectTransform.Left(0, 84, LogRowHeight);
            view._arrow = _kit.Image(root, "Arrow", "pointer", Theme.TextMuted).rectTransform;
            view._arrow.Left(100, 22, 22);
            view._arrow.pivot = new Vector2(0.5f, 0.5f);
            view._arrow.anchoredPosition = new Vector2(111, 0);
            view._subject = LogText(root, "Subject", Theme.Text, TextAlignmentOptions.Left);
            view._subject.rectTransform.Fill(136, 0, keyWidth + repeatWidth + stateWidth, 0);
            view._key = LogText(root, "Key", Theme.TextMuted, TextAlignmentOptions.Left);
            view._key.rectTransform.At(1, 0.5f, -repeatWidth - stateWidth, 0, keyWidth, LogRowHeight);
            view._repeat = LogText(root, "Repeat", Theme.Warning, TextAlignmentOptions.Left);
            view._repeat.rectTransform.At(1, 0.5f, -stateWidth, 0, repeatWidth, LogRowHeight);
            view._state = LogText(root, "State", Theme.TextMuted, TextAlignmentOptions.Left);
            view._state.rectTransform.At(1, 0.5f, 0, 0, stateWidth, LogRowHeight);
            return Save(view);
        }

        private TMP_Text LogText(Transform parent, string name, Color color, TextAlignmentOptions alignment) =>
            _kit.Text(parent, name, 27, color, alignment);

        private Toggle LabToggle(Transform parent, string name, string key, float top)
        {
            _kit.Label(parent, key, 32, Theme.Text, TextAlignmentOptions.Left).rectTransform.Top(0, 120, top, 100);
            var toggle = _kit.Toggle(parent, name);
            toggle.Rect().At(1, 1, 0, -top, 112, 100);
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
                portrait: Placement(0, 1, 1, 1, 0.5f, 1, 0, -Edge, -Edge * 2, TopHeight),
                landscape: Placement(0, 1, 0, 1, 0, 1, Edge, -Edge, 980, TopHeight));
            SortAbove(panel.rectTransform, 39);

            var view = panel.gameObject.AddComponent<PerformancePanel>();
            view._fps = Counter(panel.transform, 0, 5, "perf.fps");
            view._frame = Counter(panel.transform, 1, 5, "perf.worst");
            view._garbage = Counter(panel.transform, 2, 5, "perf.garbage");
            view._setPass = Counter(panel.transform, 3, 5, "perf.setpass");
            view._memory = Counter(panel.transform, 4, 5, "perf.memory");
            panel.gameObject.SetActive(false);
            return view;
        }

        private TMP_Text Counter(Transform parent, int column, int count, string key)
        {
            var cell = UiKit.Node(parent, "Counter" + column).Column(column, count, 8);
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
                portrait: Placement(0.5f, 1, 0.5f, 1, 0.5f, 1, 0, -508, 900, 92),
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
