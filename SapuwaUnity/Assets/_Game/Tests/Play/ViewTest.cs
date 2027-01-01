using UnityEngine;

namespace Sapuwa.PlayTests
{
    /// <summary>The same eleven pictures every time, to compare the graphics before and after a change.</summary>
    class ViewTest : PlayTest
    {
        protected override async Awaitable Go()
        {
            var screen = hud.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement;
            screen.style.display = UnityEngine.UIElements.DisplayStyle.None;
            await Frames(5);
            Note("switches on: " + string.Join(" ", System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(Shader.enabledGlobalKeywords, k => Shader.IsKeywordEnabled(k)), k => k.name)));
            var lens = new GameObject("view lens").transform;
            async Awaitable Look(string name, Vector3 from, Vector3 to, float fov)
            {
                lens.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
                cam.Take(lens, () => fov);
                await Frames(150); await Snap(name);
                cam.GiveBack();
            }
            Place(new(0.2f, 0.1f, -4f), 0f); await Frames(150); await Snap("v1_start");
            Place(new(1.2f, 0.1f, 8f), 0f); await Frames(150); await Snap("v2_lane");
            Vector3 w = pump.transform.position, side = pump.transform.right, front = -pump.transform.forward;
            Place(w + front * 2.2f - side * 0.6f, M.Yaw(-front)); await Frames(20);
            await Look("v3_pump", w + front * 3.6f + side * 0.9f + Vector3.up * 1.15f, w + Vector3.up * 0.35f, 48f);
            await Look("v4_water", w + front * 3.0f + side * 0.2f + Vector3.up * 0.8f, w + front * 0.6f, 50f);
            Place(new(-0.72f, 0.02f, -1.35f), 153f); await Frames(20);
            Vector3 head = p.transform.position + Vector3.up * 1.5f, sun = -RenderSettings.sun.transform.forward; sun.y = 0f; sun.Normalize();
            await Look("v5_sun_behind", head - sun * 1.7f, head, 40f);
            await Look("v6_sun_side", head + Vector3.Cross(sun, Vector3.up) * 1.7f, head, 40f);
            await Look("v7_ground", new Vector3(1.0f, 0.75f, 5f), new Vector3(1.1f, 0f, 7.2f), 52f);
            Vector3 a = auto.transform.position;
            await Look("v9_rickshaw", a + auto.transform.forward * 2.9f + auto.transform.right * 2.0f + Vector3.up * 1.3f, a + Vector3.up * 0.75f, 46f);
            await Look("v10_wheels", a + auto.transform.right * 2.0f - auto.transform.forward * 0.4f + Vector3.up * 0.6f, a + Vector3.up * 0.5f, 46f);
            await Look("v11_wires", new Vector3(1.0f, 1.6f, 1.5f), new Vector3(1.6f, 5.2f, 6.5f), 30f);
            await Look("v8_to_the_sun", new Vector3(1.0f, 1.6f, 6f), new Vector3(1.0f, 1.9f, 6f) + sun * 5f, 56f);
        }
    }
}
