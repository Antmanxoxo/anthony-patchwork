using System.Collections.Generic;

namespace Patchwork
{
    // How much a place matters on the map, and which little picture it gets.
    // Every named place still tells the game where you are (checkpoints are named after the
    // nearest one), but only the ones listed here are ever drawn:
    //  - Major: always on the map.
    //  - Minor: fades in once you zoom in.
    //  - Quiet: never drawn. Anything not listed is Quiet, so a new place can't clutter the map
    //    by accident: add it here if it deserves a spot.
    public enum MapRank { Quiet, Minor, Major }
    public enum MapIcon { Sight, Nature, Fun, Shop, Treasure }

    public static class MapPlaces
    {
        struct Look { public MapRank Rank; public MapIcon Icon; }
        static readonly Dictionary<string, Look> looks = new Dictionary<string, Look>();

        static void Put(MapRank rank, MapIcon icon, params string[] names)
        {
            foreach (var n in names) looks[n] = new Look { Rank = rank, Icon = icon };
        }

        static MapPlaces()
        {
            // ----- Toybox Town -----
            Put(MapRank.Major, MapIcon.Sight, "Wedding Square", "The Keep", "St. Stitch's", "Windmill", "Old Abbey");
            Put(MapRank.Major, MapIcon.Fun, "Bramble Maze", "May Fair");
            Put(MapRank.Major, MapIcon.Nature, "Lookout Oak");
            Put(MapRank.Major, MapIcon.Shop, "The Teapot Inn");
            Put(MapRank.Minor, MapIcon.Sight, "Toymakers' Guildhall", "Dye Works", "Old Watchtower", "Clock Tower", "The Tin Garrison", "Weft Mill", "Smithy", "Thimble Stones");
            Put(MapRank.Minor, MapIcon.Fun, "The Tumbling Castle", "Carousel", "Whirligig Hill", "Tilting Rings", "Clockwork Caravan", "Mummers' Tent");
            Put(MapRank.Minor, MapIcon.Nature, "Moonglow Glade", "Wishing Willow", "Paper Boat Pond", "The Giant's Feast", "Pom-Pom Grove", "Fleece Fold", "Woodcutters' Camp");
            Put(MapRank.Minor, MapIcon.Shop, "Roll of Good Turns", "Market Green");
            // The regions, by name.
            Put(MapRank.Major, MapIcon.Sight, "Old Town", "Common Quarter", "Landing Meadow", "Whispering Wood", "Button Orchard", "Patchwork Farm", "Toadstool Dell", "Wildflower Meadow", "Spindle Hill");
            Put(MapRank.Minor, MapIcon.Sight, "Thread Ravine", "Inkwell Canal", "Deep Wood", "Westwood", "Furrowfield", "The Baron's Demesne", "Gate Hamlet", "The Lists",
                "Toybox Gate", "East Gate", "North Gate", "West Gate", "South Gate", "Castle Gate");

            // ----- The Oceanic Museum -----
            Put(MapRank.Major, MapIcon.Sight, "Tyrannosaurus", "The Longship", "Drowned Temple");
            Put(MapRank.Major, MapIcon.Shop, "Observatory Express");
            Put(MapRank.Minor, MapIcon.Sight, "The Great Window", "Grand Staircase", "The Bell", "The Wreck", "The Sea Gate", "Drowned Colonnade", "Keepers' Room", "The Undercroft");
            Put(MapRank.Minor, MapIcon.Nature, "The Kelp Pool", "Coral Nursery", "Lantern Deep", "Frozen Sea", "The Mangrove");
            Put(MapRank.Major, MapIcon.Sight, "The Forecourt", "Grand Atrium", "Hall of Deep Time", "Kelp Galleries", "Deepsea Tunnel", "Sunken Ruins", "Hall of Arms", "Star Corridor", "Behind the Glass");

            // ----- Things quests put on the map -----
            Put(MapRank.Major, MapIcon.Treasure, "X Marks the Spot");
        }

        public static MapRank Rank(MapPin pin)
        {
            Look l;
            return looks.TryGetValue(pin.Name, out l) ? l.Rank : MapRank.Quiet;
        }

        public static MapIcon Icon(MapPin pin)
        {
            Look l;
            return looks.TryGetValue(pin.Name, out l) ? l.Icon : MapIcon.Sight;
        }
    }
}
