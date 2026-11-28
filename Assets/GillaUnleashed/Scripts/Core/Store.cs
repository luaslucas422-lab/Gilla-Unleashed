using System;

namespace GillaUnleashed
{
    /// <summary>
    /// Store front for paid menus. Stage 1 uses TestStore (free test purchases).
    /// A later stage adds MetaStore (Meta Platform SDK IAP) and SteamStore (Steamworks),
    /// which only work once the game is registered on those stores.
    /// </summary>
    public interface IStore
    {
        string Name { get; }
        void Buy(MenuDef menu, Action<bool> done);
    }

    public class TestStore : IStore
    {
        public string Name => "TEST STORE";
        public void Buy(MenuDef menu, Action<bool> done)
        {
            Progress.GrantPaid(menu.Id);
            done?.Invoke(true);
        }
    }

    public static class Store
    {
        public static IStore Current = new TestStore();

        public static void Buy(MenuDef menu)
        {
            if (Progress.Owns(menu)) { Hud.Toast($"You already own {menu.Name}"); return; }
            Current.Buy(menu, ok =>
                Hud.Toast(ok ? $"{menu.Name.ToUpper()} BOUGHT ({Current.Name}) — press X" : "Purchase cancelled"));
        }
    }
}
