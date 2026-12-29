using System.Collections.Generic;
using System.Text;
using CheckoutAtDawn.Core;
using CheckoutAtDawn.Items;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace CheckoutAtDawn.Editor
{
    public sealed class M1Report
    {
        public bool Passed;
        public string Summary;
    }

    public static class M1Validator
    {
        const string HotelScenePath = "Assets/_Game/Scenes/Hotel.unity";

        [MenuItem("Checkout at Dawn/Validate M1")]
        public static void ValidateMenu()
        {
            var report = Validate();
            if (report.Passed)
            {
                Debug.Log(report.Summary);
            }
            else
            {
                Debug.LogError(report.Summary);
            }
        }

        public static M1Report Validate()
        {
            var errors = new List<string>();
            if (!System.IO.File.Exists(HotelScenePath))
            {
                errors.Add("Hotel scene is missing. Run Generate Hotel first.");
                return Finish(errors);
            }

            var scene = EditorSceneManager.OpenScene(HotelScenePath, OpenSceneMode.Single);
            var markers = Object.FindObjectsByType<HotelAreaMarker>(FindObjectsSortMode.None);
            var foundAreas = new HashSet<string>();
            foreach (var marker in markers)
            {
                foundAreas.Add(marker.areaId);
            }

            foreach (var area in HotelLayout.Areas)
            {
                if (!foundAreas.Contains(area.Id))
                {
                    errors.Add("Missing area marker: " + area.Id);
                }
            }

            var sources = Object.FindObjectsByType<ItemSource>(FindObjectsSortMode.None);
            var sourceIds = new HashSet<string>();
            foreach (var source in sources)
            {
                sourceIds.Add(source.itemId);
            }

            string[] neededSources =
            {
                "key101", "key102", "key103", "key104", "key105", "key106", "key107", "key108",
                ItemIds.BloodJuice, ItemIds.RawSteak, ItemIds.Bandage, ItemIds.Pillow, ItemIds.Candle,
                ItemIds.ChewToy, ItemIds.MusicBox, ItemIds.ChamomileTea
            };
            foreach (var id in neededSources)
            {
                if (!sourceIds.Contains(id))
                {
                    errors.Add("Missing item source: " + id);
                }
            }

            if (Object.FindFirstObjectByType<StoveStation>() == null)
            {
                errors.Add("Missing stove for cooked steak and lit candle.");
            }

            var player = GameObject.Find("Player");
            if (player == null)
            {
                errors.Add("Missing Player.");
                return Finish(errors);
            }

            var doors = Object.FindObjectsByType<DoorInteractable>(FindObjectsSortMode.None);
            foreach (var door in doors)
            {
                door.open = true;
                if (door.door != null)
                {
                    door.door.localPosition = door.openPosition;
                }
            }

            var spawn = player.transform.position;
            NavMeshHit hit;
            if (!NavMesh.SamplePosition(spawn, out hit, 2.5f, NavMesh.AllAreas))
            {
                errors.Add("Spawn is not on the NavMesh.");
                return Finish(errors);
            }

            foreach (var marker in markers)
            {
                var target = marker.transform.position;
                target.y = marker.areaId.StartsWith("room") || marker.areaId == "upperCorridor" ? 3.6f : 0.1f;
                if (marker.areaId == "westStairs" || marker.areaId == "eastStairs")
                {
                    target.y = 0.1f;
                }

                if (!CanReach(hit.position, target))
                {
                    errors.Add("Unreachable area: " + marker.areaId);
                }
            }

            foreach (var source in sources)
            {
                var floor = source.transform.position;
                floor.y = 0.1f;
                if (!CanReach(hit.position, floor) && !CanReach(hit.position, source.transform.position))
                {
                    errors.Add("Unreachable item source: " + source.itemId);
                }
            }

            var stove = Object.FindFirstObjectByType<StoveStation>();
            if (stove != null)
            {
                var floor = stove.transform.position;
                floor.y = 0.1f;
                if (!CanReach(hit.position, floor))
                {
                    errors.Add("Unreachable stove.");
                }
            }

            return Finish(errors);
        }

        static bool CanReach(Vector3 from, Vector3 to)
        {
            NavMeshHit startHit;
            NavMeshHit endHit;
            if (!NavMesh.SamplePosition(from, out startHit, 3f, NavMesh.AllAreas))
            {
                return false;
            }

            if (!NavMesh.SamplePosition(to, out endHit, 4.5f, NavMesh.AllAreas))
            {
                return false;
            }

            if (Mathf.Abs(endHit.position.y - to.y) > 1.2f)
            {
                return false;
            }

            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(startHit.position, endHit.position, NavMesh.AllAreas, path))
            {
                return false;
            }

            return path.status == NavMeshPathStatus.PathComplete;
        }

        static M1Report Finish(List<string> errors)
        {
            var report = new M1Report();
            report.Passed = errors.Count == 0;
            if (report.Passed)
            {
                report.Summary = "M1 passed: all areas reachable and every item can be obtained.";
            }
            else
            {
                var sb = new StringBuilder();
                sb.AppendLine("M1 failed:");
                foreach (var error in errors)
                {
                    sb.AppendLine("- " + error);
                }

                report.Summary = sb.ToString();
            }

            return report;
        }
    }
}
