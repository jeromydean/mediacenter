using System.Configuration;

namespace MediaCenter
{
    public static class Settings
    {
        public static string ContentImageFolderLocation;
        public static string UserImageFolderLocation;
        public static List<string> MovieFolders;
        public static string MPCLocation;
        public static bool UseMPC;
        public static HashSet<string> VideoExtensions;
        public static bool FullScreen;
        private const int DEFAULT_COVER_GRID_MOUSE_WHEEL_DELTA = 72;

        public static int CoverGridMouseWheelDelta { get; }
        public static int MaxCoversPerPage;
        public static int MaxPreviousViewsPerPage;
        public static int SeriesCoverDisplayLimit;
        public static int SummaryTrimSize;
        public static long DefaultUser;

        static Settings()
        {
            Configuration config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);

            ContentImageFolderLocation = config.AppSettings.Settings["ContentImageFolderLocation"].Value;
            UserImageFolderLocation = config.AppSettings.Settings["UserImageFolderLocation"].Value;
            MovieFolders = config.AppSettings.Settings["MovieFolders"].Value.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(t => t.Trim()).ToList();
            UseMPC = bool.Parse(config.AppSettings.Settings["UseMPC"].Value);
            var extensions = config.AppSettings.Settings["VideoExtensions"]?.Value ?? ".avi; .flv; .mkv; .mp4; .mpg; .ogm";
            VideoExtensions = extensions.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.OrdinalIgnoreCase);
            MPCLocation = config.AppSettings.Settings["MPCLocation"].Value;
            FullScreen = bool.TryParse(config.AppSettings.Settings["FullScreen"]?.Value, out var fullScreen) && fullScreen;
            CoverGridMouseWheelDelta = ReadPositiveInt(config, nameof(CoverGridMouseWheelDelta), DEFAULT_COVER_GRID_MOUSE_WHEEL_DELTA);
            MaxCoversPerPage = ReadPositiveInt(config, "MaxCoversPerPage", 400);
            MaxPreviousViewsPerPage = ReadPositiveInt(config, "MaxPreviousViewsPerPage", 75);
            SeriesCoverDisplayLimit = int.Parse(config.AppSettings.Settings["SeriesCoverDisplayLimit"].Value);
            SummaryTrimSize = int.Parse(config.AppSettings.Settings["SummaryTrimSize"].Value);
            DefaultUser = long.Parse(config.AppSettings.Settings["DefaultUser"].Value);
        }

        private static int ReadPositiveInt(Configuration config, string key, int defaultSize)
        {
            return int.TryParse(config.AppSettings.Settings[key]?.Value, out var size) && size > 0 ? size : defaultSize;
        }
    }
}
