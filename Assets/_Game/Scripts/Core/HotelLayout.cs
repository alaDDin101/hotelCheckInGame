using UnityEngine;

namespace CheckoutAtDawn.Core
{
    public readonly struct AreaDef
    {
        public readonly string Id;
        public readonly string Label;
        public readonly float MinX;
        public readonly float MaxX;
        public readonly float MinZ;
        public readonly float MaxZ;
        public readonly int Floor;

        public AreaDef(string id, string label, float minX, float maxX, float minZ, float maxZ, int floor)
        {
            Id = id;
            Label = label;
            MinX = minX;
            MaxX = maxX;
            MinZ = minZ;
            MaxZ = maxZ;
            Floor = floor;
        }

        public Vector3 Center(float floorGap)
        {
            var y = Floor * floorGap + 0.1f;
            return new Vector3((MinX + MaxX) * 0.5f, y, (MinZ + MaxZ) * 0.5f);
        }
    }

    public readonly struct ItemSpawnDef
    {
        public readonly string ItemId;
        public readonly string AreaId;
        public readonly Vector3 LocalOffset;
        public readonly bool Source;

        public ItemSpawnDef(string itemId, string areaId, Vector3 localOffset, bool source)
        {
            ItemId = itemId;
            AreaId = areaId;
            LocalOffset = localOffset;
            Source = source;
        }
    }

    public static class HotelLayout
    {
        public static readonly AreaDef[] Areas =
        {
            new AreaDef("lobby", "Lobby", 8f, 24f, 0f, 10f, 0),
            new AreaDef("groundCorridor", "Ground corridor", 8f, 24f, 10f, 12f, 0),
            new AreaDef("westLounge", "West lounge", 0f, 8f, 0f, 10f, 0),
            new AreaDef("eastLounge", "East lounge", 24f, 32f, 0f, 10f, 0),
            new AreaDef("kitchen", "Kitchen", 0f, 8f, 10f, 20f, 0),
            new AreaDef("laundry", "Laundry", 8f, 16f, 12f, 20f, 0),
            new AreaDef("supply", "Supply closet", 16f, 20f, 12f, 20f, 0),
            new AreaDef("lostFound", "Lost and found", 20f, 24f, 12f, 20f, 0),
            new AreaDef("staff", "Staff room", 24f, 32f, 10f, 20f, 0),
            new AreaDef("upperCorridor", "Upper corridor", 0f, 32f, 8.5f, 11.5f, 1),
            new AreaDef("room101", "Room 101", 0f, 8f, 0f, 8.5f, 1),
            new AreaDef("room102", "Room 102", 8f, 16f, 0f, 8.5f, 1),
            new AreaDef("room103", "Room 103", 16f, 24f, 0f, 8.5f, 1),
            new AreaDef("room104", "Room 104", 24f, 32f, 0f, 8.5f, 1),
            new AreaDef("room105", "Room 105", 0f, 8f, 11.5f, 20f, 1),
            new AreaDef("room106", "Room 106", 8f, 16f, 11.5f, 20f, 1),
            new AreaDef("room107", "Room 107", 16f, 24f, 11.5f, 20f, 1),
            new AreaDef("room108", "Room 108", 24f, 32f, 11.5f, 20f, 1),
            new AreaDef("westStairs", "West stairs", -4f, 0f, 8.5f, 11.5f, 0),
            new AreaDef("eastStairs", "East stairs", 32f, 36f, 8.5f, 11.5f, 0)
        };

        public static readonly string[] RequiredItemIds =
        {
            "key101", "key102", "key103", "key104", "key105", "key106", "key107", "key108",
            "bloodJuice", "rawSteak", "cookedSteak", "bandage", "pillow", "candle", "litCandle",
            "chewToy", "musicBox", "chamomileTea"
        };

        public static AreaDef GetArea(string id)
        {
            for (var i = 0; i < Areas.Length; i++)
            {
                if (Areas[i].Id == id)
                {
                    return Areas[i];
                }
            }

            throw new System.ArgumentException("Unknown area " + id);
        }

        public static Vector3 SpawnPoint(float floorGap)
        {
            return GetArea("staff").Center(floorGap);
        }
    }

    public static class ItemIds
    {
        public const string BloodJuice = "bloodJuice";
        public const string RawSteak = "rawSteak";
        public const string CookedSteak = "cookedSteak";
        public const string BurntSteak = "burntSteak";
        public const string Bandage = "bandage";
        public const string Pillow = "pillow";
        public const string Candle = "candle";
        public const string LitCandle = "litCandle";
        public const string ChewToy = "chewToy";
        public const string MusicBox = "musicBox";
        public const string ChamomileTea = "chamomileTea";
        public const string Curtains = "curtains";

        public static string Key(int room)
        {
            return "key" + room;
        }
    }
}
