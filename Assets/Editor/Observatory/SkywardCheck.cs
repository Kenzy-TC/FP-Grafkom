using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SkywardObservatory.EditorTools
{
    /// <summary>Diagnostics for the rim rocks, doors, glass collider, telescope view and plant labels:
    /// physics probes written to Logs/check.txt and renders of fixed views to Logs/check/*.png.</summary>
    public static class SkywardCheck
    {
        [MenuItem("Skyward/Diagnostics/Check Doors, Rocks, Telescope")]
        public static void Run()
        {
            EditorSceneManager.OpenScene(SkywardUtil.ScenePath, OpenSceneMode.Single);
            Physics.SyncTransforms();
            var sb = new StringBuilder();

            var rocks = GameObject.Find("Rocks").transform;
            sb.AppendLine($"rocks: {rocks.childCount}");
            foreach (Transform r in rocks)
            {
                var b = SkywardUtil.WorldBounds(r.gameObject);
                float rr = new Vector2(b.center.x, b.center.z).magnitude;
                sb.AppendLine($"  {r.name} centre r={rr:0.00} deg={Mathf.Atan2(b.center.z, b.center.x) * Mathf.Rad2Deg:0} size={b.size:F2} minY={b.min.y:0.00} inner r={rr - Mathf.Max(b.extents.x, b.extents.z):0.00}");
            }

            // capsule sweeps like the CharacterController (radius 0.3, height 1.8)
            string Sweep(Vector3 from, Vector3 dir, float dist)
            {
                var p0 = from + Vector3.up * 0.35f; var p1 = from + Vector3.up * 1.45f;
                return Physics.CapsuleCast(p0, p1, 0.3f, dir.normalized, out var h, dist, ~0, QueryTriggerInteraction.Ignore)
                    ? $"HIT {h.collider.name} at {h.distance:0.00} m" : "no hit (passes)";
            }
            Vector3 P(float r, float deg) => new Vector3(r * Mathf.Cos(deg * Mathf.Deg2Rad), 0.05f, r * Mathf.Sin(deg * Mathf.Deg2Rad));
            foreach (float a in new[] { 0f, 160f, 200f, 330f })
            {
                sb.AppendLine($"glass inside->out at {a}: " + Sweep(P(8.8f, a), P(1, a) - P(0, a), 3f));
                sb.AppendLine($"glass outside->in at {a}: " + Sweep(P(11.0f, a), P(0, a) - P(1, a), 3f));
            }
            sb.AppendLine("front door (closed) inside->out: " + Sweep(new Vector3(0, 0.05f, -8.2f), Vector3.back, 3f));
            sb.AppendLine("front door (closed) bridge->in: " + Sweep(new Vector3(0, 0.05f, -11.5f), Vector3.forward, 3f));
            sb.AppendLine("back door (closed) inside->out: " + Sweep(new Vector3(0, 0.05f, 8.2f), Vector3.forward, 3f));
            sb.AppendLine("front door side gap (x=1.9): " + Sweep(new Vector3(1.9f, 0.05f, -8.6f), new Vector3(-0.3f, 0, -1f), 3f));

            var doors = Object.FindObjectsByType<DoorInteractable>(FindObjectsSortMode.None);
            sb.AppendLine("doors: " + string.Join(", ", doors.Select(d => d.name + " " + d.PromptMessage)));
            var plants = Object.FindObjectsByType<InfoPlaqueInteractable>(FindObjectsSortMode.None);
            sb.AppendLine("info interactables: " + plants.Length + " -> " + string.Join(" | ", plants.Select(p => p.name + ":" + p.PromptMessage).Distinct()));

            // ---------------------------------------------------------- renders
            string outDir = "Logs/check"; Directory.CreateDirectory(outDir);
            var go = new GameObject("CheckCam"); var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 60f; cam.nearClipPlane = 0.15f; cam.farClipPlane = 450f; cam.allowHDR = true;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            void Shot(string n, Vector3 pos, Vector3 look, float fov = 60f)
            {
                cam.fieldOfView = fov;
                cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
                cam.Render(); RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes($"{outDir}/{n}.png", tex.EncodeToPNG());
            }
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Clear();
            Shot("01_rim_west", new Vector3(-22f, 6f, -4f), new Vector3(0f, -0.5f, 0f));
            Shot("02_rim_east", new Vector3(22f, 5f, 6f), new Vector3(0f, -0.5f, 0f));
            Shot("03_rim_south_from_bridge", new Vector3(-1f, 1.7f, -17f), new Vector3(-8f, 0f, -8f));
            Shot("04_rim_high", new Vector3(0f, 32f, -30f), new Vector3(0f, 0f, 0f));
            Shot("05_front_door_from_bridge", new Vector3(0.4f, 1.7f, -13.5f), new Vector3(0f, 1.4f, -9.4f));
            Shot("06_back_door_inside", new Vector3(2.8f, 1.7f, 6.4f), new Vector3(0f, 1.4f, 9.4f));
            Shot("07_sign_pakis", new Vector3(6.5f, 1.65f, 6.5f), new Vector3(4.6f, 0.6f, 4.6f));
            Shot("08_sign_anggrek", new Vector3(6.3f, 1.65f, 2.0f), new Vector3(8.0f, 0.5f, 4.0f));
            Shot("09_sign_rafflesia", new Vector3(6.5f, 1.65f, -6.5f), new Vector3(4.6f, 0.4f, -4.6f));

            var scope = Object.FindAnyObjectByType<TelescopeInteractable>();
            var eye = SkywardUtil.FindDeep(scope.transform, "Eyepiece");
            var rends = scope.GetComponentsInChildren<Renderer>();
            Shot("10_telescope_before_fix", eye.position, eye.position + eye.forward * 10f, 14f);
            foreach (var r in rends) r.enabled = false;
            var tgt = GameObject.Find("TelescopeAimTarget");
            Shot("11_telescope_after_fix", eye.position, tgt ? tgt.transform.position : eye.position + eye.forward * 10f, 14f);
            foreach (var r in rends) r.enabled = true;

            // open both doors and render
            foreach (var d in doors)
            {
                var so = new SerializedObject(d);
                var leaves = so.FindProperty("leaves"); var ang = so.FindProperty("openAngles");
                for (int i = 0; i < leaves.arraySize; i++)
                {
                    var t = (Transform)leaves.GetArrayElementAtIndex(i).objectReferenceValue;
                    t.localRotation = t.localRotation * Quaternion.Euler(0f, ang.GetArrayElementAtIndex(i).floatValue, 0f);
                }
            }
            Physics.SyncTransforms();
            sb.AppendLine("front door (open) inside->out: " + Sweep(new Vector3(0, 0.05f, -8.2f), Vector3.back, 3f));
            sb.AppendLine("back door (open) inside->out: " + Sweep(new Vector3(0, 0.05f, 8.2f), Vector3.forward, 3f));
            Shot("12_front_door_open_inside", new Vector3(-2.2f, 1.7f, -4.5f), new Vector3(0f, 1.3f, -9.6f));
            Shot("13_front_door_open_bridge", new Vector3(0.4f, 1.7f, -13.5f), new Vector3(0f, 1.4f, -9.4f));

            Object.DestroyImmediate(go);
            File.WriteAllText("Logs/check.txt", sb.ToString());
            Debug.Log("[Skyward] check written\n" + sb);
            EditorSceneManager.OpenScene(SkywardUtil.ScenePath, OpenSceneMode.Single);   // discard the opened-door state
        }

        /// <summary>Renders the dock plaque and the Pakis Haji label from the reader side and from behind.</summary>
        public static void LecternCheck()
        {
            EditorSceneManager.OpenScene(SkywardUtil.ScenePath, OpenSceneMode.Single);
            string outDir = "Logs/check"; Directory.CreateDirectory(outDir);
            var go = new GameObject("CheckCam"); var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 50f; cam.nearClipPlane = 0.1f; cam.allowHDR = true;
            var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt; var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            void Shot(string n, Vector3 pos, Vector3 look)
            {
                cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
                cam.Render(); RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes($"{outDir}/{n}.png", tex.EncodeToPNG());
            }
            var dock = new Vector3(2.6f, 0f, -21f); var reader = new Vector3(0f, 0f, -22.5f);
            var dir = (reader - dock).normalized;
            Shot("20_dock_plaque_reader_side", dock + dir * 1.6f + Vector3.up * 1.6f, dock + Vector3.up * 1.0f);
            Shot("21_dock_plaque_back_side", dock - dir * 1.6f + Vector3.up * 1.6f, dock + Vector3.up * 1.0f);
            Object.DestroyImmediate(go);
        }

        public static void BatchSceneAndCheck() { SkywardMaterials.Run(); SkywardScene.Build(); Run(); }
        public static void BatchFullCheckAndBuild() { SkywardBuild.BatchFull(); Run(); SkywardBuild.BuildPlayer(); }
    }
}
