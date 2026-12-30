using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CheckoutAtDawn.Core
{
    [CreateAssetMenu(menuName = "Checkout at Dawn/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        public const string JsonPath = "Assets/_Game/Config/game-config.json";
        public const string AssetPath = "Assets/_Game/Config/GameConfig.asset";

        public NightSettings night = new NightSettings();
        public PlayerCountSettings[] players = Array.Empty<PlayerCountSettings>();
        public RequestSettings requests = new RequestSettings();
        public DeskSettings desk = new DeskSettings();
        public MoneySettings money = new MoneySettings();
        public AngerSettings anger = new AngerSettings();
        public SpeedSettings speeds = new SpeedSettings();
        public NoiseSettings noise = new NoiseSettings();
        public KnockdownSettings knockdown = new KnockdownSettings();
        public VoiceSettings voice = new VoiceSettings();
        public ItemSettings items = new ItemSettings();
        public ShopSettings shop = new ShopSettings();
        public CardSettings cards = new CardSettings();
        public RunSettings run = new RunSettings();
        public PlayerSettings player = new PlayerSettings();
        public HotelSettings hotel = new HotelSettings();
        public GuestTypeSettings vampire = new GuestTypeSettings();
        public GuestTypeSettings mummy = new GuestTypeSettings();
        public GuestTypeSettings werewolf = new GuestTypeSettings();
        public GuestTypeSettings ghost = new GuestTypeSettings();

        static GameConfig current;

        public static GameConfig Current
        {
            get
            {
                if (current == null)
                {
                    current = Load();
                }

                return current;
            }
        }

        public static GameConfig Load()
        {
            var asset = Resources.Load<GameConfig>("GameConfig");
            if (asset != null)
            {
                current = asset;
                return asset;
            }

#if UNITY_EDITOR
            asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>(AssetPath);
            if (asset != null)
            {
                asset.ApplyJson(ReadJsonText());
                current = asset;
                return asset;
            }
#endif
            var created = CreateInstance<GameConfig>();
            created.ApplyJson(ReadJsonText());
            current = created;
            return created;
        }

        public static string ReadJsonText()
        {
            var resources = Resources.Load<TextAsset>("game-config");
            if (resources != null)
            {
                return resources.text;
            }

            var fullPath = Path.Combine(Application.dataPath, "_Game/Config/game-config.json");
            if (File.Exists(fullPath))
            {
                return File.ReadAllText(fullPath);
            }

            throw new FileNotFoundException("Missing game-config.json", fullPath);
        }

        public void ApplyJson(string json)
        {
            var root = MiniJson.AsObject(MiniJson.Deserialize(json));
            night = ReadNight(MiniJson.AsObject(root["night"]));
            players = ReadPlayers(MiniJson.AsObject(root["players"]));
            requests = ReadRequests(MiniJson.AsObject(root["requests"]));
            desk = ReadDesk(MiniJson.AsObject(root["desk"]));
            money = ReadMoney(MiniJson.AsObject(root["money"]));
            anger = ReadAnger(MiniJson.AsObject(root["anger"]));
            speeds = ReadSpeeds(MiniJson.AsObject(root["speeds"]));
            noise = ReadNoise(MiniJson.AsObject(root["noise"]));
            knockdown = ReadKnockdown(MiniJson.AsObject(root["knockdown"]));
            voice = ReadVoice(MiniJson.AsObject(root["voice"]));
            items = ReadItems(MiniJson.AsObject(root["items"]));
            shop = ReadShop(MiniJson.AsObject(root["shop"]));
            cards = ReadCards(MiniJson.AsObject(root["cards"]));
            run = ReadRun(MiniJson.AsObject(root["run"]));
            player = ReadPlayer(MiniJson.AsObject(root["player"]));
            hotel = ReadHotel(MiniJson.AsObject(root["hotel"]));
            var guests = MiniJson.AsObject(root["guests"]);
            vampire = ReadGuest("vampire", MiniJson.AsObject(guests["vampire"]));
            mummy = ReadGuest("mummy", MiniJson.AsObject(guests["mummy"]));
            werewolf = ReadGuest("werewolf", MiniJson.AsObject(guests["werewolf"]));
            ghost = ReadGuest("ghost", MiniJson.AsObject(guests["ghost"]));
        }

        public GuestTypeSettings Guest(string id)
        {
            switch (id)
            {
                case "vampire": return vampire;
                case "mummy": return mummy;
                case "werewolf": return werewolf;
                case "ghost": return ghost;
                default: throw new InvalidOperationException("Unknown guest " + id);
            }
        }

        public GuestTypeSettings[] UnlockedGuests(int night)
        {
            var list = new List<GuestTypeSettings>();
            var all = new[] { vampire, mummy, werewolf, ghost };
            for (var i = 0; i < all.Length; i++)
            {
                if (all[i].night <= night)
                {
                    list.Add(all[i]);
                }
            }

            return list.ToArray();
        }

        public PlayerCountSettings PlayersFor(int count)
        {
            for (var i = 0; i < players.Length; i++)
            {
                if (players[i].count == count)
                {
                    return players[i];
                }
            }

            throw new InvalidOperationException("No player config for count " + count);
        }

        static NightSettings ReadNight(Dictionary<string, object> o)
        {
            return new NightSettings
            {
                seconds = MiniJson.AsFloat(o["seconds"]),
                arrivalWindow = MiniJson.AsFloat(o["arrivalWindow"]),
                lastRequestAt = MiniJson.AsFloat(o["lastRequestAt"]),
                eventAt = MiniJson.AsFloat(o["eventAt"]),
                eventAtMin = o.ContainsKey("eventAtMin") ? MiniJson.AsFloat(o["eventAtMin"]) : MiniJson.AsFloat(o["eventAt"]),
                eventAtMax = o.ContainsKey("eventAtMax") ? MiniJson.AsFloat(o["eventAtMax"]) : MiniJson.AsFloat(o["eventAt"])
            };
        }

        static PlayerCountSettings[] ReadPlayers(Dictionary<string, object> o)
        {
            var list = new List<PlayerCountSettings>();
            foreach (var pair in o)
            {
                var body = MiniJson.AsObject(pair.Value);
                list.Add(new PlayerCountSettings
                {
                    count = int.Parse(pair.Key),
                    guests = ToIntArray(MiniJson.AsList(body["guests"])),
                    rent = ToIntArray(MiniJson.AsList(body["rent"])),
                    cooldown = MiniJson.AsFloat(body["cooldown"])
                });
            }

            list.Sort((a, b) => a.count.CompareTo(b.count));
            return list.ToArray();
        }

        static RequestSettings ReadRequests(Dictionary<string, object> o)
        {
            return new RequestSettings
            {
                patience = ToFloatArray(MiniJson.AsList(o["patience"])),
                tip = MiniJson.AsInt(o["tip"]),
                fastTip = MiniJson.AsInt(o["fastTip"]),
                fastRemaining = MiniJson.AsFloat(o["fastRemaining"]),
                firstDelay = MiniJson.AsFloat(o["firstDelay"])
            };
        }

        static DeskSettings ReadDesk(Dictionary<string, object> o)
        {
            return new DeskSettings
            {
                patience = MiniJson.AsFloat(o["patience"]),
                tip = MiniJson.AsInt(o["tip"]),
                checkInHold = MiniJson.AsFloat(o["checkInHold"])
            };
        }

        static MoneySettings ReadMoney(Dictionary<string, object> o)
        {
            return new MoneySettings
            {
                roomFee = MiniJson.AsInt(o["roomFee"]),
                damage = MiniJson.AsInt(o["damage"]),
                knockdownFine = MiniJson.AsInt(o["knockdownFine"]),
                phone = MiniJson.AsInt(o["phone"])
            };
        }

        static AngerSettings ReadAnger(Dictionary<string, object> o)
        {
            return new AngerSettings
            {
                max = MiniJson.AsFloat(o["max"]),
                decay = MiniJson.AsFloat(o["decay"]),
                decayDelay = MiniJson.AsFloat(o["decayDelay"]),
                onDone = MiniJson.AsFloat(o["onDone"]),
                onExpired = MiniJson.AsFloat(o["onExpired"]),
                rampageSeconds = MiniJson.AsFloat(o["rampageSeconds"]),
                after = MiniJson.AsFloat(o["after"])
            };
        }

        static SpeedSettings ReadSpeeds(Dictionary<string, object> o)
        {
            return new SpeedSettings
            {
                walk = MiniJson.AsFloat(o["walk"]),
                sprint = MiniJson.AsFloat(o["sprint"]),
                crouch = MiniJson.AsFloat(o["crouch"]),
                guest = MiniJson.AsFloat(o["guest"]),
                rampage = MiniJson.AsFloat(o["rampage"]),
                ghost = MiniJson.AsFloat(o["ghost"]),
                werewolfPace = MiniJson.AsFloat(o["werewolfPace"])
            };
        }

        static NoiseSettings ReadNoise(Dictionary<string, object> o)
        {
            return new NoiseSettings
            {
                whisper = MiniJson.AsFloat(o["whisper"]),
                talk = MiniJson.AsFloat(o["talk"]),
                shout = MiniJson.AsFloat(o["shout"]),
                sprint = MiniJson.AsFloat(o["sprint"]),
                landing = MiniJson.AsFloat(o["landing"]),
                drop = MiniJson.AsFloat(o["drop"]),
                throwLand = MiniJson.AsFloat(o["throw"]),
                doorFactor = MiniJson.AsFloat(o["doorFactor"]),
                eventInterval = MiniJson.AsFloat(o["eventInterval"])
            };
        }

        static KnockdownSettings ReadKnockdown(Dictionary<string, object> o)
        {
            return new KnockdownSettings
            {
                soloRespawn = MiniJson.AsFloat(o["soloRespawn"]),
                soloLimit = MiniJson.AsInt(o["soloLimit"]),
                reviveHold = MiniJson.AsFloat(o["reviveHold"]),
                teamRespawn = MiniJson.AsFloat(o["teamRespawn"])
            };
        }

        static VoiceSettings ReadVoice(Dictionary<string, object> o)
        {
            return new VoiceSettings
            {
                talkWindow = MiniJson.AsFloat(o["talkWindow"]),
                whisperFloor = MiniJson.AsFloat(o["whisperFloor"]),
                calibrateSeconds = MiniJson.AsFloat(o["calibrateSeconds"]),
                range = MiniJson.AsFloat(o["range"]),
                packetSeconds = MiniJson.AsFloat(o["packetSeconds"]),
                offlineRate = MiniJson.AsInt(o["offlineRate"])
            };
        }

        static ItemSettings ReadItems(Dictionary<string, object> o)
        {
            var hold = MiniJson.AsObject(o["holdSeconds"]);
            return new ItemSettings
            {
                bloodJuiceHold = MiniJson.AsFloat(hold["bloodJuice"]),
                bandageHold = MiniJson.AsFloat(hold["bandage"]),
                pillowHold = MiniJson.AsFloat(hold["pillow"]),
                candleLightHold = MiniJson.AsFloat(hold["candleLight"]),
                chewToyHold = MiniJson.AsFloat(hold["chewToy"]),
                musicBoxHold = MiniJson.AsFloat(hold["musicBox"]),
                curtainsHold = MiniJson.AsFloat(hold["curtains"]),
                rawSteakHold = MiniJson.AsFloat(hold["rawSteak"]),
                steakCook = MiniJson.AsFloat(o["steakCook"]),
                steakBurn = MiniJson.AsFloat(o["steakBurn"]),
                maxInWorld = MiniJson.AsInt(o["maxInWorld"])
            };
        }

        static ShopSettings ReadShop(Dictionary<string, object> o)
        {
            return new ShopSettings
            {
                seconds = MiniJson.AsFloat(o["seconds"]),
                tea = MiniJson.AsInt(o["tea"]),
                dndSign = MiniJson.AsInt(o["dndSign"]),
                teaMax = MiniJson.AsInt(o["teaMax"]),
                softShoes = MiniJson.AsInt(o["softShoes"]),
                espresso = MiniJson.AsInt(o["espresso"]),
                masterKey = MiniJson.AsInt(o["masterKey"]),
                belt = MiniJson.AsInt(o["belt"]),
                paddedDoors = MiniJson.AsInt(o["paddedDoors"]),
                dndSeconds = MiniJson.AsFloat(o["dndSeconds"]),
                espressoRegen = MiniJson.AsFloat(o["espressoRegen"]),
                softShoeSprint = MiniJson.AsFloat(o["softShoeSprint"])
            };
        }

        static RunSettings ReadRun(Dictionary<string, object> o)
        {
            return new RunSettings
            {
                cardChoices = MiniJson.AsInt(o["cardChoices"]),
                voteSeconds = MiniJson.AsFloat(o["voteSeconds"]),
                introSeconds = MiniJson.AsFloat(o["introSeconds"]),
                bootSeconds = MiniJson.AsFloat(o["bootSeconds"]),
                blackoutSeconds = MiniJson.AsFloat(o["blackoutSeconds"]),
                fuseHold = MiniJson.AsFloat(o["fuseHold"]),
                phoneRing = MiniJson.AsFloat(o["phoneRing"]),
                phoneHold = MiniJson.AsFloat(o["phoneHold"]),
                reviveHold = MiniJson.AsFloat(o["reviveHold"])
            };
        }

        static CardSettings ReadCards(Dictionary<string, object> o)
        {
            var generous = MiniJson.AsObject(o["generous"]);
            var nightOwls = MiniJson.AsObject(o["nightOwls"]);
            var energy = MiniJson.AsObject(o["energy"]);
            var carpets = MiniJson.AsObject(o["carpets"]);
            var express = MiniJson.AsObject(o["express"]);
            var fullHouse = MiniJson.AsObject(o["fullHouse"]);
            var calm = MiniJson.AsObject(o["calm"]);
            var insurance = MiniJson.AsObject(o["insurance"]);
            return new CardSettings
            {
                generousTipMult = MiniJson.AsFloat(generous["tipMult"]),
                generousAngerMult = MiniJson.AsFloat(generous["angerMult"]),
                nightOwlsPatienceAdd = MiniJson.AsFloat(nightOwls["patienceAdd"]),
                nightOwlsRoomFeeAdd = MiniJson.AsInt(nightOwls["roomFeeAdd"]),
                energySprint = MiniJson.AsFloat(energy["sprint"]),
                energyDrain = MiniJson.AsFloat(energy["drain"]),
                carpetsStepDropMult = MiniJson.AsFloat(carpets["stepDropMult"]),
                carpetsWalk = MiniJson.AsFloat(carpets["walk"]),
                expressDeskTip = MiniJson.AsInt(express["deskTip"]),
                expressDeskPatience = MiniJson.AsFloat(express["deskPatience"]),
                fullHouseRoomFeeAdd = MiniJson.AsInt(fullHouse["roomFeeAdd"]),
                fullHouseGuestAdd = MiniJson.AsInt(fullHouse["guestAdd"]),
                fullHouseGuestMax = MiniJson.AsInt(fullHouse["guestMax"]),
                calmDecay = MiniJson.AsFloat(calm["decay"]),
                calmTip = MiniJson.AsInt(calm["tip"]),
                calmFastTip = MiniJson.AsInt(calm["fastTip"]),
                insuranceDamage = MiniJson.AsInt(insurance["damage"]),
                insuranceRampageSeconds = MiniJson.AsFloat(insurance["rampageSeconds"])
            };
        }

        static PlayerSettings ReadPlayer(Dictionary<string, object> o)
        {
            return new PlayerSettings
            {
                eyeHeight = MiniJson.AsFloat(o["eyeHeight"]),
                crouchEyeHeight = MiniJson.AsFloat(o["crouchEyeHeight"]),
                fov = MiniJson.AsFloat(o["fov"]),
                fovMin = MiniJson.AsFloat(o["fovMin"]),
                fovMax = MiniJson.AsFloat(o["fovMax"]),
                interactRange = MiniJson.AsFloat(o["interactRange"]),
                jumpHeight = MiniJson.AsFloat(o["jumpHeight"]),
                gravity = MiniJson.AsFloat(o["gravity"]),
                capsuleHeight = MiniJson.AsFloat(o["capsuleHeight"]),
                capsuleRadius = MiniJson.AsFloat(o["capsuleRadius"]),
                crouchHeight = MiniJson.AsFloat(o["crouchHeight"]),
                mouseSensitivity = MiniJson.AsFloat(o["mouseSensitivity"]),
                staminaMax = MiniJson.AsFloat(o["staminaMax"]),
                staminaDrain = MiniJson.AsFloat(o["staminaDrain"]),
                staminaRegen = MiniJson.AsFloat(o["staminaRegen"]),
                staminaRegenDelay = MiniJson.AsFloat(o["staminaRegenDelay"]),
                staminaUnlock = MiniJson.AsFloat(o["staminaUnlock"]),
                throwChargeSeconds = MiniJson.AsFloat(o["throwChargeSeconds"]),
                throwSpeedMin = MiniJson.AsFloat(o["throwSpeedMin"]),
                throwSpeedMax = MiniJson.AsFloat(o["throwSpeedMax"]),
                throwStagger = MiniJson.AsFloat(o["throwStagger"]),
                handSlots = MiniJson.AsInt(o["handSlots"]),
                pocketSlots = MiniJson.AsInt(o["pocketSlots"]),
                pingSeconds = MiniJson.AsFloat(o["pingSeconds"]),
                stepSeconds = MiniJson.AsFloat(o["stepSeconds"]),
                voiceDefaultDbfs = MiniJson.AsFloat(o["voiceDefaultDbfs"])
            };
        }

        static GuestTypeSettings ReadGuest(string id, Dictionary<string, object> o)
        {
            var requests = MiniJson.AsList(o["requests"]);
            var ids = new string[requests.Count];
            for (var i = 0; i < requests.Count; i++)
            {
                ids[i] = MiniJson.AsString(requests[i]);
            }

            return new GuestTypeSettings
            {
                id = id,
                night = MiniJson.AsInt(o["night"]),
                requests = ids,
                perSecond = OptionalFloat(o, "perSecond"),
                cone = OptionalFloat(o, "cone"),
                range = OptionalFloat(o, "range"),
                perNoise = OptionalFloat(o, "perNoise"),
                perTouch = OptionalFloat(o, "perTouch"),
                immunity = OptionalFloat(o, "immunity")
            };
        }

        static float OptionalFloat(Dictionary<string, object> o, string key)
        {
            if (o == null || !o.ContainsKey(key) || o[key] == null)
            {
                return 0f;
            }

            return MiniJson.AsFloat(o[key]);
        }

        static HotelSettings ReadHotel(Dictionary<string, object> o)
        {
            return new HotelSettings
            {
                floorGap = MiniJson.AsFloat(o["floorGap"]),
                wallHeight = MiniJson.AsFloat(o["wallHeight"]),
                wallThickness = MiniJson.AsFloat(o["wallThickness"]),
                doorWidth = MiniJson.AsFloat(o["doorWidth"]),
                openingWidth = MiniJson.AsFloat(o["openingWidth"]),
                minX = MiniJson.AsFloat(o["minX"]),
                maxX = MiniJson.AsFloat(o["maxX"]),
                minZ = MiniJson.AsFloat(o["minZ"]),
                maxZ = MiniJson.AsFloat(o["maxZ"]),
                stairMinX = MiniJson.AsFloat(o["stairMinX"]),
                stairMaxX = MiniJson.AsFloat(o["stairMaxX"]),
                upperCorridorMinZ = MiniJson.AsFloat(o["upperCorridorMinZ"]),
                upperCorridorMaxZ = MiniJson.AsFloat(o["upperCorridorMaxZ"])
            };
        }

        static int[] ToIntArray(List<object> list)
        {
            var values = new int[list.Count];
            for (var i = 0; i < list.Count; i++)
            {
                values[i] = MiniJson.AsInt(list[i]);
            }

            return values;
        }

        static float[] ToFloatArray(List<object> list)
        {
            var values = new float[list.Count];
            for (var i = 0; i < list.Count; i++)
            {
                values[i] = MiniJson.AsFloat(list[i]);
            }

            return values;
        }
    }

    [Serializable]
    public sealed class NightSettings
    {
        public float seconds;
        public float arrivalWindow;
        public float lastRequestAt;
        public float eventAt;
        public float eventAtMin;
        public float eventAtMax;
    }

    [Serializable]
    public sealed class PlayerCountSettings
    {
        public int count;
        public int[] guests;
        public int[] rent;
        public float cooldown;
    }

    [Serializable]
    public sealed class RequestSettings
    {
        public float[] patience;
        public int tip;
        public int fastTip;
        public float fastRemaining;
        public float firstDelay;
    }

    [Serializable]
    public sealed class DeskSettings
    {
        public float patience;
        public int tip;
        public float checkInHold;
    }

    [Serializable]
    public sealed class MoneySettings
    {
        public int roomFee;
        public int damage;
        public int knockdownFine;
        public int phone;
    }

    [Serializable]
    public sealed class AngerSettings
    {
        public float max;
        public float decay;
        public float decayDelay;
        public float onDone;
        public float onExpired;
        public float rampageSeconds;
        public float after;
    }

    [Serializable]
    public sealed class SpeedSettings
    {
        public float walk;
        public float sprint;
        public float crouch;
        public float guest;
        public float rampage;
        public float ghost;
        public float werewolfPace;
    }

    [Serializable]
    public sealed class NoiseSettings
    {
        public float whisper;
        public float talk;
        public float shout;
        public float sprint;
        public float landing;
        public float drop;
        public float throwLand;
        public float doorFactor;
        public float eventInterval;
    }

    [Serializable]
    public sealed class KnockdownSettings
    {
        public float soloRespawn;
        public int soloLimit;
        public float reviveHold;
        public float teamRespawn;
    }

    [Serializable]
    public sealed class VoiceSettings
    {
        public float talkWindow;
        public float whisperFloor;
        public float calibrateSeconds;
        public float range;
        public float packetSeconds;
        public int offlineRate;
    }

    [Serializable]
    public sealed class ItemSettings
    {
        public float bloodJuiceHold;
        public float bandageHold;
        public float pillowHold;
        public float candleLightHold;
        public float chewToyHold;
        public float musicBoxHold;
        public float curtainsHold;
        public float rawSteakHold;
        public float steakCook;
        public float steakBurn;
        public int maxInWorld;
    }

    [Serializable]
    public sealed class ShopSettings
    {
        public float seconds;
        public int tea;
        public int dndSign;
        public int teaMax;
        public int softShoes;
        public int espresso;
        public int masterKey;
        public int belt;
        public int paddedDoors;
        public float dndSeconds;
        public float espressoRegen;
        public float softShoeSprint;
    }

    [Serializable]
    public sealed class RunSettings
    {
        public int cardChoices;
        public float voteSeconds;
        public float introSeconds;
        public float bootSeconds;
        public float blackoutSeconds;
        public float fuseHold;
        public float phoneRing;
        public float phoneHold;
        public float reviveHold;
    }

    [Serializable]
    public sealed class CardSettings
    {
        public float generousTipMult;
        public float generousAngerMult;
        public float nightOwlsPatienceAdd;
        public int nightOwlsRoomFeeAdd;
        public float energySprint;
        public float energyDrain;
        public float carpetsStepDropMult;
        public float carpetsWalk;
        public int expressDeskTip;
        public float expressDeskPatience;
        public int fullHouseRoomFeeAdd;
        public int fullHouseGuestAdd;
        public int fullHouseGuestMax;
        public float calmDecay;
        public int calmTip;
        public int calmFastTip;
        public int insuranceDamage;
        public float insuranceRampageSeconds;
    }

    [Serializable]
    public sealed class PlayerSettings
    {
        public float eyeHeight;
        public float crouchEyeHeight;
        public float fov;
        public float fovMin;
        public float fovMax;
        public float interactRange;
        public float jumpHeight;
        public float gravity;
        public float capsuleHeight;
        public float capsuleRadius;
        public float crouchHeight;
        public float mouseSensitivity;
        public float staminaMax;
        public float staminaDrain;
        public float staminaRegen;
        public float staminaRegenDelay;
        public float staminaUnlock;
        public float throwChargeSeconds;
        public float throwSpeedMin;
        public float throwSpeedMax;
        public float throwStagger;
        public int handSlots;
        public int pocketSlots;
        public float pingSeconds;
        public float stepSeconds;
        public float voiceDefaultDbfs;
    }

    [Serializable]
    public sealed class GuestTypeSettings
    {
        public string id;
        public int night;
        public string[] requests;
        public float perSecond;
        public float cone;
        public float range;
        public float perNoise;
        public float perTouch;
        public float immunity;
    }

    [Serializable]
    public sealed class HotelSettings
    {
        public float floorGap;
        public float wallHeight;
        public float wallThickness;
        public float doorWidth;
        public float openingWidth;
        public float minX;
        public float maxX;
        public float minZ;
        public float maxZ;
        public float stairMinX;
        public float stairMaxX;
        public float upperCorridorMinZ;
        public float upperCorridorMaxZ;
    }
}
