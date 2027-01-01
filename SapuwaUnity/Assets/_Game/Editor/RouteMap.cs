using System.IO;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Sapuwa.EditorTools
{
    /// <summary>A map of the village for planning ways: what is solid at the height of a rickshaw, and how high the ground is.</summary>
    public static class RouteMap
    {
        const float From = -60f, To = 70f, Step = 0.5f;

        public static void Run()
        {
            EditorSceneManager.OpenScene(WorldBuilder.Scene);
            Physics.SyncTransforms();
            var s = new StringBuilder();
            for (float z = To; z >= From; z -= Step)
            {
                for (float x = From; x <= To; x += Step)
                {
                    bool ground = Physics.Raycast(new Vector3(x, 30f, z), Vector3.down, out var hit, 60f, Layers.VehicleMask, QueryTriggerInteraction.Ignore);
                    float y = 0f;
                    foreach (var h in Physics.RaycastAll(new Vector3(x, 30f, z), Vector3.down, 60f, Layers.VehicleMask, QueryTriggerInteraction.Ignore)) if (h.point.y < 0.6f) y = Mathf.Max(y, h.point.y);
                    bool solid = Physics.CheckBox(new Vector3(x, y + 1.05f, z), new Vector3(0.25f, 0.6f, 0.25f), Quaternion.identity, Layers.VehicleMask, QueryTriggerInteraction.Ignore);
                    s.Append(!ground ? ' ' : solid ? '#' : '.');
                }
                s.Append('\n');
            }
            File.WriteAllText("../handover/work/route_map.txt", s.ToString());
            Debug.Log("ROUTE map written");
        }
    }
}
