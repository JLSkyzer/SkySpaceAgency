using System;

namespace SkySpaceAgency.Return
{
    public enum PlaceKind
    {
        Pad,       // the KSC launch pad (built-in)
        Barge,     // the stock landing barge (built-in)
        Captured,  // the vessel's own position ("Here")
        Typed,     // latitude and longitude typed by the player
        Picked,    // a click on the map or in the flight view
    }

    // A named place a booster can aim at: a body, a latitude and a longitude. The altitude is never
    // stored (spec, "Global rules"). Immutable: the store replaces a place to rename it.
    public sealed class ReturnPlace
    {
        public const string PadId = "builtin:ksc-pad-1";
        public const string BargeId = "builtin:kerbin-barge";
        public const string BuiltInPrefix = "builtin:";

        // a GUID string, or builtin:ksc-pad-1 / builtin:kerbin-barge
        public string Id { get; private set; }
        public string Name { get; private set; }
        public PlaceKind Kind { get; private set; }
        // as the game names it
        public string Body { get; private set; }
        // degrees
        public double Latitude { get; private set; }
        public double Longitude { get; private set; }
        // supplied by the game glue; never saved
        public bool BuiltIn { get; private set; }

        public ReturnPlace(string id, string name, PlaceKind kind, string body, double latitude, double longitude,
            bool builtIn = false)
        {
            Id = id ?? "";
            Name = name ?? "";
            Kind = kind;
            Body = body ?? "";
            Latitude = latitude;
            Longitude = longitude;
            BuiltIn = builtIn;
        }

        // A new saved place with a fresh GUID.
        public static ReturnPlace Create(string name, PlaceKind kind, string body, double latitude, double longitude)
        {
            return new ReturnPlace(NewId(), name, kind, body, latitude, longitude);
        }

        public static string NewId()
        {
            return Guid.NewGuid().ToString("D");
        }

        public ReturnPlace WithName(string name)
        {
            return new ReturnPlace(Id, name, Kind, Body, Latitude, Longitude, BuiltIn);
        }

        public ReturnPlace WithBuiltIn(bool builtIn)
        {
            return new ReturnPlace(Id, Name, Kind, Body, Latitude, Longitude, builtIn);
        }

        public ReturnPlace WithId(string id)
        {
            return new ReturnPlace(id, Name, Kind, Body, Latitude, Longitude, BuiltIn);
        }

        public override string ToString()
        {
            return Name + " (" + Body + ")";
        }
    }
}
