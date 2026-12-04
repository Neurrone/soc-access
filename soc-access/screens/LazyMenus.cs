using SongsOfConquest.Client.Adventure.Menu;
using SongsOfConquest.Client.Menu.LazyLoading;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The menus the game builds on first use and may destroy again when memory runs low. What the
    /// containers bind is the menu's PROVIDER, which lives as long as its scene and is what gets
    /// memoised; the menu itself is asked for every frame with <c>TryGet</c>, a field read. The
    /// providers' <c>Get</c> and <c>GetImmediate</c> build and activate the menu, so nothing here
    /// may call them.
    /// </summary>
    public static class LazyMenus
    {
        /// <summary>A menu whose provider is bound in the container of a loaded scene.</summary>
        public static ScreenSource<T> FromScene<T>(params string[] scenes) where T : class
        {
            return Adventure(ScreenSource<IAdventureMenuProvider<T>>.FromScene(scenes));
        }

        /// <summary>A menu whose provider is bound in a <c>GameObjectContext</c>'s container.</summary>
        public static ScreenSource<T> FromSubContainer<T>(params string[] scenes) where T : class
        {
            return Adventure(ScreenSource<IAdventureMenuProvider<T>>.FromSubContainer(scenes));
        }

        /// <summary>A menu whose provider is bound in the project container.</summary>
        public static ScreenSource<T> FromProject<T>() where T : class
        {
            ScreenSource<IProjectMenuProvider<T>> source = ScreenSource<IProjectMenuProvider<T>>.FromProject();
            return ScreenSource<T>.FromLive(() =>
            {
                IProjectMenuProvider<T> provider = source.Current;
                T menu;
                return provider != null && provider.TryGet(out menu) ? menu : null;
            });
        }

        private static ScreenSource<T> Adventure<T>(ScreenSource<IAdventureMenuProvider<T>> source) where T : class
        {
            return ScreenSource<T>.FromLive(() =>
            {
                IAdventureMenuProvider<T> provider = source.Current;
                T menu;
                return provider != null && provider.TryGet(out menu) ? menu : null;
            });
        }
    }
}
