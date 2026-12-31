using WarTable.UI;

namespace WarTable.EditorTools
{
    public static class LocTexts
    {
        public static readonly LocTable.Entry[] English =
        {
            Entry("node.farm", "Farm"),
            Entry("node.lumbermill", "Lumber mill"),
            Entry("node.quarry", "Quarry"),
            Entry("node.goldmine", "Gold mine"),
            Entry("node.camp", "Raider camp"),
            Entry("node.stronghold", "Stronghold"),
            Entry("node.title", "{0}, level {1}"),
            Entry("troop.infantry", "Infantry"),
            Entry("troop.archer", "Archers"),
            Entry("troop.cavalry", "Cavalry"),
            Entry("troop.siege", "Siege"),
            Entry("owner.player", "Under your control"),
            Entry("owner.enemy", "Hostile, {0} tiles away"),
            Entry("owner.neutral", "Neutral, {0} tiles away"),
            Entry("target.garrison", "Garrison"),
            Entry("target.loot", "Loot"),
            Entry("target.attack", "Send army"),
            Entry("target.yours", "Already yours"),
            Entry("target.notroops", "No troops at home"),
            Entry("dispatch.title", "Attack: {0}"),
            Entry("dispatch.recommend", "Recommended"),
            Entry("dispatch.all", "Everyone"),
            Entry("dispatch.clear", "Clear"),
            Entry("dispatch.send", "March"),
            Entry("forecast.none", "Choose your troops"),
            Entry("forecast.hopeless", "Certain defeat"),
            Entry("forecast.risky", "Too close to call"),
            Entry("forecast.favourable", "Likely victory"),
            Entry("forecast.overwhelming", "Easy victory"),
            Entry("march.waiting", "Waiting for the server"),
            Entry("march.sending", "Sending..."),
            Entry("report.victory", "Victory"),
            Entry("report.defeat", "Defeat"),
            Entry("report.ours", "Your army"),
            Entry("report.theirs", "Garrison"),
            Entry("report.loot", "Loot carried home"),
            Entry("report.page", "{0} / {1}"),
            Entry("report.show", "Show on map"),
            Entry("toast.victory", "Victory! {0} is yours"),
            Entry("toast.defeat", "Defeat at {0}"),
            Entry("toast.noreports", "No battle reports yet"),
            Entry("error.empty", "Choose at least one unit"),
            Entry("error.troops", "Not enough troops"),
            Entry("error.slot", "All marches are busy"),
            Entry("error.target", "This target is not available"),
            Entry("error.timeout", "The server did not answer. The army stayed home"),
            Entry("net.offline", "No connection"),
            Entry("net.syncing", "Syncing..."),
            Entry("net.title", "Net lab"),
            Entry("net.disconnect", "Disconnect"),
            Entry("net.latency", "Latency"),
            Entry("net.loss", "Packet loss"),
            Entry("net.ms", "{0} ms"),
            Entry("net.percent", "{0}%")
        };

        private static LocTable.Entry Entry(string key, string text) => new LocTable.Entry { Key = key, Text = text };
    }
}
