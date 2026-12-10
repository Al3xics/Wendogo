using R3;
using UnityEngine;

namespace Wendogo
{
    /// <summary>
    /// The screen as the UI sees it. Anchored uGUI follows a resize by itself; views that place things in code
    /// (a card shown big, a tween target) subscribe to <see cref="Changed"/> to place them again when a foldable
    /// opens, a phone enters split screen or the Game view is resized.
    /// </summary>
    public static class ScreenLayout
    {
        /// <summary>Emits once per change of screen size or safe area, after that frame's layout.</summary>
        public static Observable<Unit> Changed { get; } = Observable.EveryUpdate(UnityFrameProvider.PostLateUpdate)
            .Select(_ => (Screen.width, Screen.height, Screen.safeArea))
            .DistinctUntilChanged()
            .Skip(1) // the first value is the current screen, not a change
            .AsUnitObservable()
            .Share();
    }
}
