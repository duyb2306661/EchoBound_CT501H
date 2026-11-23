using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public sealed class VeyraProductionTests
{
    private const string WorldScene = "Assets/_Project/Scenes/World.unity";

    [Test]
    public void SortingLayers_KeepExpectedStableNames()
    {
        CollectionAssert.IsSubsetOf(new[] { "Far", "Mid", "Gameplay", "Foreground" },
            SortingLayer.layers.Select(x => x.name).ToArray());
    }

    [Test]
    public void World_HasTwelveRoomsAndSceneBackedArtWithoutMissingScripts()
    {
        Scene scene = EditorSceneManager.OpenScene(WorldScene, OpenSceneMode.Single);
        MonoBehaviour[] rooms = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(x => x != null && x.GetType().Name == "RoomVolume").ToArray();
        Assert.That(rooms, Has.Length.EqualTo(12));
        CollectionAssert.AreEquivalent(Enumerable.Range(1, 12).Select(i => $"R{i:00}"), rooms.Select(RoomId));
        GameObject art = Find("EchoBoundWorldArtV4");
        Assert.That(art, Is.Not.Null);
        Assert.That(art.GetComponent("VeyraWorldArt"), Is.Not.Null);
        foreach (string layer in new[] { "FarEchoRoots", "MidSacredRuins", "ForegroundFrames" })
            Assert.That(art.transform.Find(layer), Is.Not.Null, layer);
        Assert.That(Find("BellOfRemembrance_Cohesive"), Is.Not.Null);
        Assert.That(Find("VIS_VeyraBackdrop")?.activeSelf, Is.False);
        Assert.That(Find("VIS_VeyraRebuild")?.activeSelf, Is.False);
        int missing = scene.GetRootGameObjects().Sum(root => root.GetComponentsInChildren<Transform>(true)
            .Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)));
        Assert.That(missing, Is.Zero);
    }

    [Test]
    public void GroundColliderTopology_IsUntouchedAndVisualTilemapHasArtOnly()
    {
        EditorSceneManager.OpenScene(WorldScene, OpenSceneMode.Single);
        Tilemap ground = Find("GroundTilemap").GetComponent<Tilemap>();
        Tilemap visual = Find("TILE_VeyraStone").GetComponent<Tilemap>();
        Assert.That(ground.GetComponent<TilemapCollider2D>(), Is.Not.Null);
        Assert.That(visual.GetComponent<TilemapCollider2D>(), Is.Null);
        Assert.That(CountOccupied(visual), Is.EqualTo(CountOccupied(ground)));
    }

    [Test]
    public void ProductionSprites_AreBilinearUncompressedWithoutMipmaps()
    {
        string[] roots =
        {
            "Assets/_Project/Art/Generated/CohesiveV4"
        };
        string[] paths = AssetDatabase.FindAssets("t:Texture2D", roots).Select(AssetDatabase.GUIDToAssetPath).ToArray();
        Assert.That(paths, Is.Not.Empty);
        foreach (string path in paths)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.That(importer, Is.Not.Null, path);
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Bilinear), path);
            Assert.That(importer.mipmapEnabled, Is.False, path);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed), path);
        }
    }

    [Test]
    public void BossController_HasDistinctStatesAndRequiredMotionParameters()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(
            "Assets/_Project/Animations/CohesiveV4/CTRL_BellKeeper_Cohesive.controller");
        Assert.That(controller, Is.Not.Null);
        CollectionAssert.IsSubsetOf(new[] { "Speed", "Airborne", "Striking", "Fallen", "Hurt", "PhaseTransition", "GuardReturn" },
            controller.parameters.Select(x => x.name).ToArray());
        AnimatorState[] states = controller.layers[0].stateMachine.states.Select(x => x.state).ToArray();
        CollectionAssert.IsSubsetOf(new[] { "Guard", "Advance", "Slash", "Hurt", "ResonanceStagger", "ReturnGuard", "Incapacitated" }, states.Select(x => x.name));
        Assert.That(states.Where(x => x.motion != null).Select(x => x.motion).Distinct().Count(), Is.GreaterThanOrEqualTo(5));
    }

    [TestCase(true, true, false)]
    [TestCase(false, true, true)]
    [TestCase(true, false, true)]
    [TestCase(false, false, false)]
    public void FacingPolicy_RespectsSourceOrientation(bool facingRight, bool sourceFacesRight, bool expectedFlip)
    {
        Type policy = Type.GetType("SpriteFacingPolicy, Assembly-CSharp");
        Assert.That(policy, Is.Not.Null);
        bool actual = (bool)policy.GetMethod("ShouldFlip").Invoke(null, new object[] { facingRight, sourceFacesRight });
        Assert.That(actual, Is.EqualTo(expectedFlip));
    }

    private static string RoomId(MonoBehaviour room)
    {
        SerializedObject so = new SerializedObject(room);
        return so.FindProperty("roomId").stringValue;
    }

    private static GameObject Find(string name)
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            Transform found = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
            if (found != null) return found.gameObject;
        }
        return null;
    }

    private static int CountOccupied(Tilemap map)
    {
        int count = 0;
        foreach (Vector3Int position in map.cellBounds.allPositionsWithin)
            if (map.HasTile(position)) count++;
        return count;
    }
}
