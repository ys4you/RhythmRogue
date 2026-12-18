namespace RhythmRogue.Core.Audio
{
    /// <summary>
    /// Enumerated names for music tracks. Add new entries here when you drop
    /// new files into Resources/Audio/Music/.
    ///
    /// The track name maps directly to the filename (without extension) via
    /// MusicTrackExtensions.ToResourcePath, so renaming the enum requires
    /// renaming the file too.
    /// </summary>
    public enum MusicTrack
    {
        None = 0,
        // Value 1 is skipped on purpose: it was the removed menu drone, and the theme assets store these as numbers.
        MapShamanic = 2,    // map_shamanic.mp3 - shamanic horror for the map screen
        MapVillage = 3,
        MapSanctum = 4,
        ShopVillage = 5,
        ShopSanctum = 6,
        MainMenu = 7,       // main_menu.mp3 - xDeviruchi "Title Theme" for the main menu
    }

    public static class MusicTrackExtensions
    {
        /// <summary>
        /// Path under Resources/ that the manager loads from.
        /// Convention: lowercase snake_case filename, no extension.
        /// </summary>
        public static string ToResourcePath(this MusicTrack track) => track switch
        {
            MusicTrack.MapShamanic => "Audio/Music/map_shamanic",
            MusicTrack.MapVillage => "Audio/Music/map_village",
            MusicTrack.MapSanctum => "Audio/Music/map_sanctum",
            MusicTrack.ShopVillage => "Audio/Music/shop_village",
            MusicTrack.ShopSanctum => "Audio/Music/shop_sanctum",
            MusicTrack.MainMenu => "Audio/Music/main_menu",
            _ => null
        };
    }
}
