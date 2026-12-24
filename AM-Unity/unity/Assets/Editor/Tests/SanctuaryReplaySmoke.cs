using System;
using System.IO;
using AshLan;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Multiple incompatible layouts share a map id. Exercise the actual replay
// decoder and instantiated battlefield, including the pre-offset v1 variant.
public static class SanctuaryReplaySmoke
{
    const string Id = "sanctuary-forest-185";

    public static void Verify()
    {
        MatchResources.Sync();
        var root = ReliefAuthoring.Argument("-reliefSourceRoot", Path.GetFullPath(Path.Combine(Application.dataPath, "../..")));
        var fixture = JObject.Parse(File.ReadAllText(Path.Combine(root, "tools/tests/fixtures/sanctuary-v3-replay.json")));
        var previous = SceneManager.GetActiveScene();
        // A clean batch launch starts on an untitled scene. Unity refuses
        // additive scene creation until the initial scene has a path.
        bool single = Application.isBatchMode && string.IsNullOrEmpty(previous.path);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
            single ? NewSceneMode.Single : NewSceneMode.Additive);
        try
        {
            if (SceneManager.GetActiveScene() != scene)
                Require(SceneManager.SetActiveScene(scene), "cannot isolate replay scene");
            var camera = new GameObject("Replay camera").AddComponent<Camera>();
            using var match = new EmbeddedMatch();
            var local = match.Begin(new MatchOptions {map = Id, record = true});
            Require(local.unityJungle == MapData.SanctuaryLayout && local.unityJungle == 4, "local layout");
            match.Step(4);
            var current = match.OpenReplay(match.FinishReplay());
            match.ReadChunk(match.DrainReplay());
            Require(current.id == Id && current.unityJungle == local.unityJungle && current.brushes.Length == 24,
                "new recording lost layout");
            CheckTowers(current, match.ReplayFrame(0));

            var old = match.OpenReplay(fixture["meta"].ToString(Formatting.None));
            Require(old.id == Id && old.unityJungle == 3 && old.brushes.Length == 12 &&
                Mathf.Abs(old.towersA[4].x - local.towersA[4].x) > .5f, "v3 recording replaced by catalog");
            match.ReadChunk(fixture["chunk"].ToString(Formatting.None));
            float end = (float)fixture["meta"]["duration"];
            var first = match.ReplayFrame(0);
            var last = match.ReplayFrame(end, "A", first.time);
            var red = match.ReplayFrame(end, "E");
            CheckTowers(old, first);
            CheckTowers(old, last);
            Require(Mathf.Abs(last.time - end) < .001f && Array.Find(last.units, u => u.id == "local").x >
                Array.Find(first.units, u => u.id == "local").x + 4, "v3 movement delta");
            Require(!Array.Exists(red.units, u => u.id == "local") &&
                Array.Exists(red.vision, v => Mathf.Abs(v.x - old.towersE[4].x) < .001f), "v3 red team vision");
            CheckSurface(camera, old, "Ivory", last);

            // These cases exercise the surface selector. Only v3 above uses
            // captured frames. An unversioned server map follows the v0 path.
            var marker = new MapData {id = Id, halfX = old.halfX, halfZ = old.halfZ, towersA = old.towersA};
            CheckSurface(camera, marker, "Sanctuary185");
            marker.unityJungle = 2;
            CheckSurface(camera, marker, "TwinMoon");
            marker.unityJungle = 1;
            CheckSurface(camera, marker, "SanctuaryCourtyards");
            marker.towersA = new[] {new MapSite {x = -125.59946f, z = -73.3996f}};
            CheckSurface(camera, marker, "sanctuary-forest-185-towers");
            Require(match.Map(Id).unityJungle == local.unityJungle, "replay changed local catalog");
            Debug.Log("SANCTUARY_REPLAY_PASS recorded=3,4 surfaces=5 perspectives=A,E");
        }
        finally
        {
            if (single) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            else
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }

    static void CheckTowers(MapData map, Snapshot frame)
    {
        foreach (var team in new[] {"A", "E"})
        {
            var site = (team == "A" ? map.towersA : map.towersE)[4];
            var tower = Array.Find(frame.units, u => u.id == "tower" + team + "4");
            Require(tower != null && Mathf.Abs(tower.x - site.x) < .001f && Mathf.Abs(tower.z - site.z) < .001f,
                "tower " + team + "4 moved in replay v" + map.unityJungle);
        }
    }

    static void CheckSurface(Camera camera, MapData map, string name, Snapshot frame = null)
    {
        using var field = new Battlefield(camera, map, Texture2D.whiteTexture) {Overview = true};
        var scene = camera.gameObject.scene;
        var root = Array.Find(scene.GetRootGameObjects(), obj => obj.name == "Battlefield");
        var ground = root.transform.Find("Terrain")?.GetComponent<SpriteRenderer>();
        var surface = Resources.Load<Texture2D>("Legacy/" + name);
        Require(surface && ground && ground.sprite && ground.sprite.texture == surface &&
            !root.GetComponentInChildren<ArenaRelief>(true), "legacy ground " + name);
        if (frame == null) return;
        field.Sync(frame, "A", "");
        var tower = root.transform.Find("towerA4");
        var site = map.towersA[4];
        Require(tower && Mathf.Abs(tower.position.x - site.x) < .001f &&
            Mathf.Abs(tower.position.z - site.z) < .001f, "v3 displayed tower position");
        var pixel = new Vector2(256 * (1 + site.x / map.halfX), 256 * (1 - site.z / map.halfZ));
        var point = field.MinimapPoint(new Rect(0, 0, 512, 512), pixel);
        Require(Mathf.Abs(point.x - site.x) < .001f && Mathf.Abs(point.z - site.z) < .001f, "v3 minimap position");
    }

    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidDataException("Sanctuary replay " + message);
    }
}
