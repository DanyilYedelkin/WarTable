using System;
using System.Linq;
using WarTable.Core;
using WarTable.UI;

namespace WarTable.EditorTools
{
    public sealed class PreviewScreen
    {
        public static readonly PreviewScreen[] All =
        {
            new PreviewScreen("Map", (session, app) => { }),
            new PreviewScreen("Strategic view", (session, app) => session.Viewport.JumpTo(session.Viewport.Center, GameSession.MinZoom)),
            new PreviewScreen("Place menu", (session, app) => session.Menu.Open(Nearest(session, node => node.IsRivalBase))),
            new PreviewScreen("Order", (session, app) => session.Order.Confirm(Nearest(session, IsEnemyCamp))),
            new PreviewScreen("Place details", (session, app) => session.Target.ShowOnMap(Nearest(session, node => node.IsAllyBase))),
            new PreviewScreen("Send army", (session, app) => session.Target.OpenDispatch(Nearest(session, IsEnemyCamp))),
            new PreviewScreen("Rally", (session, app) => session.Target.ShowOnMap(Nearest(session, node => node.Kind == NodeKind.Stronghold))),
            new PreviewScreen("Battle report", (session, app) => app._hudView._reportsButton.onClick.Invoke()),
            new PreviewScreen("Ranking", (session, app) => app._hudView._commander._button.onClick.Invoke()),
            new PreviewScreen("Chat", (session, app) => app._hudView._chatPreview._button.onClick.Invoke()),
            new PreviewScreen("Net lab", (session, app) => app._hudView._netLabButton.onClick.Invoke()),
            new PreviewScreen("Network log", (session, app) => session.NetLab.OpenLog())
        };

        public readonly string Name;
        internal readonly Action<GameSession, AppRoot> Open;

        private PreviewScreen(string name, Action<GameSession, AppRoot> open)
        {
            Name = name;
            Open = open;
        }

        internal static bool IsEnemyCamp(MapNode node) => node.Kind == NodeKind.Camp && !node.IsFriendly;

        internal static MapNode Nearest(GameSession session, Func<MapNode, bool> predicate)
        {
            var home = session.Client.Nodes[session.Client.HomeId].Position;
            return session.Client.Nodes.Where(predicate).OrderBy(node => Float2.Distance(node.Position, home)).First();
        }
    }
}
