using SongsOfConquest.Client.Battle;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The battle's Victory or Defeat banner, for the player who fought for a hostile
    /// (multiplayer-plan.md B6): the only result the game shows that player, who gets no post-battle
    /// page and is loaded back onto the map once the banner has played
    /// (<see cref="BattleResultBanner"/>). One node, the banner's own text, which arrival reads; no
    /// screen name, the banner says all there is. Nowhere else is it present, so a single-player or
    /// hot-seat battle still says its result once, from the post-battle page's header.
    /// </summary>
    public sealed class BattleResultBannerScreen : LiveScreen<BattleResultBanner>
    {
        private const string BannerStop = "battle-result-banner";

        private readonly object _textKey = new object();

        /// <summary>The battle itself: one adapter per fight (<see cref="BattleSources"/>).</summary>
        protected override object ResolveMenu()
        {
            return BattleSources.Scene.Current;
        }

        protected override BattleResultBanner Adapt(object menu)
        {
            return new BattleResultBanner((BattleSceneInstaller)menu);
        }

        public override string Key
        {
            get { return "battle-result-banner"; }
        }

        /// <summary>Layer 27: over the battlefield, which is still up for the banner's first frames.</summary>
        public override int Layer
        {
            get { return 27; }
        }

        public override void Build(GraphBuilder builder)
        {
            if (!IsActive())
            {
                return;
            }

            builder.BeginStop(BannerStop);
            builder.AddItem(new SyntheticNode(
                ControlId.For(_textKey, "battle-result-banner:text"),
                GraphNodes.Text(() => Live.Text)));
        }
    }
}
