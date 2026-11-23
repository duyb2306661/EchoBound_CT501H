using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class CohesiveVeyraTests
{
    private const string Root = "Assets/_Project/Animations/CohesiveV4/";

    [Test]
    public void LicensedSourceDocuments_AreBundledBesideImportedArt()
    {
        Assert.That(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Art/External/Kenney/NewPlatformerPack/SOURCE_LICENSE.md"), Is.Not.Null);
        Assert.That(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Art/Generated/CohesiveV4/GENERATION_PROVENANCE.md"), Is.Not.Null);
    }

    [Test]
    public void CohesiveControllers_ExposeGameplayParameters()
    {
        AnimatorController player = AssetDatabase.LoadAssetAtPath<AnimatorController>(Root + "CTRL_Aren_Cohesive.controller");
        AnimatorController boss = AssetDatabase.LoadAssetAtPath<AnimatorController>(Root + "CTRL_BellKeeper_Cohesive.controller");
        Assert.That(player, Is.Not.Null);
        Assert.That(boss, Is.Not.Null);
        CollectionAssert.IsSubsetOf(new[] { "Speed", "Airborne", "Attack", "Hurt" }, player.parameters.Select(x => x.name));
        CollectionAssert.IsSubsetOf(new[] { "Speed", "Airborne", "Striking", "Fallen", "Hurt", "PhaseTransition", "GuardReturn" }, boss.parameters.Select(x => x.name));
    }

    [Test]
    public void GameplayActorRoots_RemainUnitScaleAndUseCohesiveControllers()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/World.unity", OpenSceneMode.Single);
        GameObject art = Find(scene, "EchoBoundWorldArtV4");
        Assert.That(art, Is.Not.Null);
        Assert.That(art.activeSelf, Is.True);

        foreach (MonoBehaviour actor in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                     .Where(x => x != null && x.gameObject.scene == scene && new[] { "PlayerController", "BossController", "SilentHuskCrawlerPatrol", "SilentHuskHunterAI", "SilentHuskFlyerAI", "SilentHuskSpitterAI" }.Contains(x.GetType().Name)))
        {
            Assert.That(actor.transform.localScale, Is.EqualTo(Vector3.one), actor.name);
            Animator animator = actor.GetComponentInChildren<Animator>(true);
            Assert.That(animator, Is.Not.Null, actor.name);
            Assert.That(animator.runtimeAnimatorController, Is.Not.Null, actor.name);
            StringAssert.Contains("Cohesive", animator.runtimeAnimatorController.name, actor.name);
        }
    }

    [Test]
    public void Npcs_RenderSingleSlicedAnimationVisual()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/World.unity", OpenSceneMode.Single);
        foreach (string name in new[] { "NPC_CandleKeeper_R01", "NPC_NameScribe_R08", "NPC_ShadowlessChild_R10" })
        {
            GameObject npc = Find(scene, name);
            Assert.That(npc, Is.Not.Null, name);
            SpriteRenderer[] enabled = npc.GetComponentsInChildren<SpriteRenderer>(true).Where(x => x.enabled).ToArray();
            Assert.That(enabled, Has.Length.EqualTo(1), name);
            Assert.That(enabled[0].sprite, Is.Not.Null, name);
            Assert.That(enabled[0].sprite.textureRect.width, Is.LessThan(enabled[0].sprite.texture.width), name + " must use a sliced frame, not the full atlas");
        }
    }

    private static GameObject Find(Scene scene, string name) => scene.GetRootGameObjects()
        .SelectMany(x => x.GetComponentsInChildren<Transform>(true))
        .FirstOrDefault(x => x.name == name)?.gameObject;
}
