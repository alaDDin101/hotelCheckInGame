using CheckoutAtDawn.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace CheckoutAtDawn.Editor
{
    public static class NavDiag
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Hotel.unity", OpenSceneMode.Single);
            var tri = NavMesh.CalculateTriangulation();
            Debug.Log("NAV verts=" + tri.vertices.Length + " indices=" + tri.indices.Length);
            Sample("spawn", GameObject.Find("Player").transform.position);
            Sample("staff", new Vector3(28f, 0.1f, 15f));
            Sample("westLounge", new Vector3(4f, 0.1f, 5f));
            Sample("westLoungeNearStair", new Vector3(1.2f, 0.1f, 9.2f));
            Sample("westStair", new Vector3(-2f, 0.1f, 10f));
            Sample("westRampBottom", new Vector3(-0.4f, 0.15f, 9.2f));
            Sample("westRampTop", new Vector3(-3.6f, 3.6f, 9.2f));
            Sample("westUpperWalk", new Vector3(-2f, 3.6f, 10.8f));
            Sample("westUpper", new Vector3(-2f, 3.6f, 10f));
            Sample("upperCorridor", new Vector3(16f, 3.6f, 10f));
            Sample("room101", new Vector3(4f, 3.6f, 4f));
            Sample("kitchen", new Vector3(4f, 0.1f, 15f));
            Path("spawn-westStair", GameObject.Find("Player").transform.position, new Vector3(-2f, 0.1f, 10f));
            Path("spawn-rampBottom", GameObject.Find("Player").transform.position, new Vector3(-0.4f, 0.15f, 9.2f));
            Path("spawn-upperWalk", GameObject.Find("Player").transform.position, new Vector3(-2f, 3.6f, 10.8f));
            Path("spawn-upper", GameObject.Find("Player").transform.position, new Vector3(16f, 3.6f, 10f));
            Path("westStair-upper", new Vector3(-0.4f, 0.15f, 9.2f), new Vector3(16f, 3.6f, 10f));
            Path("upperWalk-corridor", new Vector3(-2f, 3.6f, 10.8f), new Vector3(16f, 3.6f, 10f));
            Path("rampBottom-rampTop", new Vector3(-0.4f, 0.15f, 9.2f), new Vector3(-3.6f, 3.6f, 9.2f));
            var links = Object.FindObjectsByType<Unity.AI.Navigation.NavMeshLink>(FindObjectsInactive.Include);
            Debug.Log("NAV links=" + links.Length);
            EditorApplication.Exit(0);
        }

        static void Sample(string name, Vector3 pos)
        {
            NavMeshHit hit;
            var ok = NavMesh.SamplePosition(pos, out hit, 4.5f, NavMesh.AllAreas);
            Debug.Log("NAV sample " + name + " ok=" + ok + " pos=" + pos + " hit=" + (ok ? hit.position.ToString() : "none"));
        }

        static void Path(string name, Vector3 from, Vector3 to)
        {
            NavMeshHit a;
            NavMeshHit b;
            var aOk = NavMesh.SamplePosition(from, out a, 4.5f, NavMesh.AllAreas);
            var bOk = NavMesh.SamplePosition(to, out b, 4.5f, NavMesh.AllAreas);
            var path = new NavMeshPath();
            var calc = aOk && bOk && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
            Debug.Log("NAV path " + name + " a=" + aOk + " b=" + bOk + " calc=" + calc + " status=" + path.status);
        }
    }
}
