namespace HotW.Shared
{
    /// <summary>
    /// The build number shown in the top left corner of every screen. It goes up by exactly one for every
    /// delivered set of changes (see CHANGELOG.md in the project root), so screenshots and bug reports
    /// always say which build they came from. Build 0 was the first playable version.
    /// </summary>
    public static class BuildInfo
    {
        public const int Build = 179;

        public static string Label { get { return "Build " + Build; } }
    }
}
