using System;
using System.Collections.Generic;
using System.IO;
using Doudizhu.Art;
using Doudizhu.Audio;
using Doudizhu.Gameplay;
using Doudizhu.Net;
using Doudizhu.Platform;
using Doudizhu.Proto;
using Doudizhu.UI;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Doudizhu.Editor
{
    public static class DdzOnlineSceneBuilder
    {
        public const string MainScenePath = "Assets/Scenes/DoudizhuOnlineMain.unity";
        public const string UrpRendererPath = "Assets/Settings/DdzURPRenderer.asset";
        public const string UrpAssetPath = "Assets/Settings/DdzURPAsset.asset";

        public static UniversalRenderPipelineAsset EnsureUrpPipelineConfigured()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Settings"));
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(UrpRendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, UrpRendererPath);
            }

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                urpAsset.supportsHDR = false;
                urpAsset.msaaSampleCount = 1;
                AssetDatabase.CreateAsset(urpAsset, UrpAssetPath);
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            int origQuality = QualitySettings.GetQualityLevel();
            string[] names = QualitySettings.names;
            for (int i = 0; i < names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urpAsset;
            }
            if (origQuality >= 0 && origQuality < names.Length)
                QualitySettings.SetQualityLevel(origQuality, false);

            AssetDatabase.SaveAssets();
            return urpAsset;
        }

        [MenuItem("Doudizhu/Create or Open Online Game Scene")]
        public static void CreateOrOpenMainScene()
        {
            EnsureUrpPipelineConfigured();
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.10f, 0.10f, 1f);
            cam.orthographic = true;

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var appGo = new GameObject("DoudizhuOnlineApp",
                typeof(DdzArtLoader),
                typeof(DdzSoundEngine),
                typeof(DdzTableSession),
                typeof(DdzUniversalInputNavigator),
                typeof(DdzOnlineGameController));
            appGo.GetComponent<DdzTableSession>().httpBaseUrl = "http://127.0.0.1:18082";

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };

            AssetDatabase.Refresh();
            Debug.Log($"[Doudizhu] Created & registered 5-platform online scene: {MainScenePath}");
        }

        public static void ValidateOnlineProject()
        {
            try
            {
                CreateOrOpenMainScene();

                // Verify URP Render Pipeline Asset is bound (required on Unity 7000+)
                if (GraphicsSettings.defaultRenderPipeline == null)
                    throw new InvalidDataException("GraphicsSettings.defaultRenderPipeline is null (URP required on Unity 7000+).");

                // Verify UGUI EventSystem + StandaloneInputModule + Universal Input Navigator are mounted in scene
                var evSys = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
                var inMod = UnityEngine.Object.FindFirstObjectByType<StandaloneInputModule>();
                var nav = UnityEngine.Object.FindFirstObjectByType<DdzUniversalInputNavigator>();
                if (evSys == null || inMod == null || nav == null)
                    throw new InvalidDataException("Main scene missing EventSystem, StandaloneInputModule, or DdzUniversalInputNavigator.");

                string atlasPath = DdzArtLoader.ResolveLocalDiskPath("assets/game/atlas.json");
                string indexPath = DdzArtLoader.ResolveLocalDiskPath("assets/game/runtime-index.json");
                if (!File.Exists(atlasPath) || !File.Exists(indexPath))
                {
                    throw new FileNotFoundException("StreamingAssets/DdzArt manifests missing. Run scripts/sync-art.ps1 first.");
                }

                var atlas = JsonConvert.DeserializeObject<AtlasManifest>(File.ReadAllText(atlasPath));
                var index = JsonConvert.DeserializeObject<RuntimeIndexManifest>(File.ReadAllText(indexPath));
                string metricsPath = DdzArtLoader.ResolveLocalDiskPath("assets/ui/runtime-kit/control-metrics.json");
                if (!File.Exists(metricsPath))
                    throw new FileNotFoundException("StreamingAssets/DdzArt control-metrics.json missing.", metricsPath);
                var metrics = JsonConvert.DeserializeObject<ControlMetricsManifest>(File.ReadAllText(metricsPath));
                int nineSliceCount = 0;
                if (metrics?.assets != null)
                {
                    foreach (var a in metrics.assets)
                        if (a?.nineSliceInsets != null) nineSliceCount++;
                }
                if (nineSliceCount < 10)
                    throw new InvalidDataException($"Expected >=10 nine-slice entries in control-metrics.json, got {nineSliceCount}.");
                if (atlas?.textures == null || atlas.textures.Count < 6)
                    throw new InvalidDataException("Expected 6 production atlas textures (atlas-00..05).");

                foreach (var t in atlas.textures)
                {
                    string p = DdzArtLoader.ResolveLocalDiskPath(t.file);
                    if (!File.Exists(p)) throw new FileNotFoundException($"Missing atlas PNG: {t.file}", p);
                }

                var frameSet = new HashSet<string>(StringComparer.Ordinal);
                foreach (var f in atlas.frames) frameSet.Add(f.id);

                // Verify all 54 cards
                for (uint c = 0; c < 54; c++)
                {
                    string cid = DdzCardRules.CardAtlasId(c);
                    if (!frameSet.Contains(cid))
                        throw new InvalidDataException($"Card {c} atlas ID missing: {cid}");
                }

                // Verify UI controls, button states, splash badges, lobby icons, and 12 FX
                string[] requiredAtlasIds =
                {
                    "ui.cards-source.back-jade.png", "ui.cards-source.selection.png",
                    "ui.cards-source.landlord.png", "ui.cards-source.farmer.png",
                    "ui.cards-source.bomb.png", "ui.cards-source.rocket.png",
                    "ui.cards-source.spring.png", "ui.cards-source.counter-spring.png",
                    "ui.controls.primary-normal.png", "ui.controls.primary-highlight.png",
                    "ui.controls.primary-pressed.png", "ui.controls.primary-disabled.png",
                    "ui.controls.secondary-normal.png", "ui.controls.secondary-highlight.png",
                    "ui.controls.secondary-pressed.png", "ui.controls.secondary-disabled.png",
                    "window-wide", "dialog", "toast", "list-row-normal",
                    "ui.controls.panel.png", "ui.controls.input-normal.png", "ui.controls.progress.png",
                    "signin", "task", "rank", "shop", "wardrobe", "puzzle", "replay", "settings", "classic", "friend-room", "share", "trophy",
                    "icon-mode-noshuffle", "badge-mode-noshuffle",
                    "badge-openhand-small", "badge-openhand-banner",
                    "icon-spectate", "badge-spectating",
                    "rank-tier-1", "rank-tier-2", "rank-tier-3", "rank-tier-4",
                    "rank-tier-5", "rank-tier-6", "rank-tier-7", "rank-tier-8",
                    "icon-sort-rank", "icon-sort-combo",
                    "icon-reconnect", "icon-relief-beans",
                    "card-back-cny", "icon-cny-treasure-bowl", "badge-cny-pot", "badge-cny-win", "badge-cny-pot-claim",
                    "icon-mode-laizi", "icon-mode-tiandi-laizi", "icon-mode-grab", "icon-mode-two-player", "icon-mode-swap-three",
                    "icon-journey-pass", "icon-ad-free-card", "icon-tournament-ticket",
                    "icon-mode-team-2v2", "icon-mode-four-player",
                    "icon-jj-swiss-cup", "icon-redouble-counter", "icon-emote-ingot", "icon-puzzle-tower",
                    "deal-trail", "play-glow", "bomb-burst", "rocket-trail",
                    "spring-petals", "counter-spring-leaves", "win-gold", "lose-cloud",
                    "rank-up", "reward-sparkle", "turn-ring", "loading-ring"
                };
                foreach (string id in requiredAtlasIds)
                {
                    if (!frameSet.Contains(id))
                        throw new InvalidDataException($"Required atlas sprite missing: {id}");
                }

                int checkedStandalones = 0;
                foreach (var kv in index.scenes) { RequireDiskFile(kv.Value); checkedStandalones++; }
                foreach (var kv in index.tables) { RequireDiskFile(kv.Value); checkedStandalones++; }
                RequireDiskFile(index.brand["title"]); checkedStandalones++;
                foreach (var kv in index.actors)
                {
                    RequireDiskFile(kv.Value.master);
                    RequireDiskFile(kv.Value.win);
                    RequireDiskFile(kv.Value.lose);
                    checkedStandalones += 3;
                }
                foreach (var c in index.costumes)
                {
                    if (c.poses != null)
                    {
                        RequireDiskFile(c.poses.master);
                        RequireDiskFile(c.poses.win);
                        RequireDiskFile(c.poses.lose);
                        checkedStandalones += 3;
                    }
                    else
                    {
                        RequireDiskFile(c.file);
                        checkedStandalones++;
                    }
                }

                string[] fxIds = { "deal-trail", "play-glow", "bomb-burst", "rocket-trail", "spring-petals", "counter-spring-leaves", "win-gold", "lose-cloud", "rank-up", "reward-sparkle", "turn-ring", "loading-ring" };
                foreach (string fx in fxIds) RequireDiskFile($"assets/fx/{fx}.timeline.json");

                string[] actors = { "daotong", "taohua", "hulu" };
                string[] actions = { "idle", "think", "play", "win", "lose" };
                foreach (string a in actors)
                    foreach (string act in actions)
                        RequireDiskFile($"assets/animations/characters/{a}_{act}.json");

                // C# Rules (Classic + Laizi + 2-Deck 5..8 Bombs & Heaven Rocket) & Muduo Wire Framing self-check
                var rocketEval = DdzCardRules.Classify(new uint[] { 52, 53 });
                var bombEval = DdzCardRules.Classify(new uint[] { 0, 1, 2, 3 });
                if (rocketEval.Type != HandType.HandRocket || bombEval.Type != HandType.HandBomb || !DdzCardRules.CanBeat(bombEval, rocketEval))
                    throw new InvalidDataException("DdzCardRules classic self-check failed.");
                var bomb8Eval = DdzCardRules.ClassifyTwoDeck(new uint[] { 0, 1, 2, 3, 54, 55, 56, 57 });
                var heavenRocketEval = DdzCardRules.ClassifyTwoDeck(new uint[] { 52, 53, 106, 107 });
                if (bomb8Eval.Type != HandType.HandBomb8 || heavenRocketEval.Type != HandType.HandHeavenRocket || !DdzCardRules.CanBeatTwoDeck(bomb8Eval, heavenRocketEval))
                    throw new InvalidDataException("DdzCardRules two-deck self-check failed.");
                var softBombEval = DdzCardRules.ClassifyWithLaizi(new uint[] { 0, 1, 2, 4 }, new int[] { 1 });
                if (softBombEval.Type != HandType.HandSoftBomb)
                    throw new InvalidDataException("DdzCardRules laizi self-check failed.");
                // Verify smart drag-select straight extraction (e.g. swiped 5-6-7-8-8-9 -> extracts 5-card Straight 5..9)
                if (!DdzCardRules.TryExtractSmartRun(new uint[] { 8, 12, 16, 20, 21, 24 }, new CardEvaluation(HandType.HandInvalid), false, null, out List<uint> smartRun, out _) ||
                    smartRun == null || smartRun.Count != 5 || DdzCardRules.Classify(smartRun).Type != HandType.HandStraight)
                    throw new InvalidDataException("DdzCardRules TryExtractSmartRun self-check failed.");

                // Verify Two-Deck Airplane & Four-Two follow hints and multi-Laizi single hints
                var twoDeckHand = new List<uint> { 12, 13, 14, 16, 17, 18, 24, 25, 26, 27, 4, 5, 8, 9, 0, 20 };
                if (DdzCardRules.FindHintsTwoDeck(twoDeckHand, DdzCardRules.ClassifyTwoDeck(new uint[] { 0, 1, 2, 4, 5, 6 })).Count == 0 ||
                    DdzCardRules.FindHintsTwoDeck(twoDeckHand, DdzCardRules.ClassifyTwoDeck(new uint[] { 0, 1, 2, 4, 5, 6, 8, 12 })).Count == 0 ||
                    DdzCardRules.FindHintsTwoDeck(twoDeckHand, DdzCardRules.ClassifyTwoDeck(new uint[] { 0, 1, 2, 4, 5, 6, 54, 55, 58, 59 })).Count == 0 ||
                    DdzCardRules.FindHintsTwoDeck(twoDeckHand, DdzCardRules.ClassifyTwoDeck(new uint[] { 0, 1, 2, 3, 4, 8 })).Count == 0 ||
                    DdzCardRules.FindHintsTwoDeck(twoDeckHand, DdzCardRules.ClassifyTwoDeck(new uint[] { 0, 1, 2, 3, 4, 5, 8, 9 })).Count == 0)
                    throw new InvalidDataException("DdzCardRules FindHintsTwoDeck Airplane/FourTwo self-check failed.");
                var multiWildHints = DdzCardRules.FindHintsWithLaizi(new List<uint> { 4, 36 }, DdzCardRules.Classify(new uint[] { 20 }), new[] { 1, 9 });
                if (multiWildHints.Count == 0 || multiWildHints[0][0] != 36)
                    throw new InvalidDataException("DdzCardRules FindHintsWithLaizi multi-wild single self-check failed.");

                var sampleReq = new EnterTableReq { TableId = 10001, PlayerId = 1001, Nickname = "道友测试", Ticket = "demo", IsSpectator = false };
                byte[] wire = MuduoWireFraming.Encode(sampleReq);
                if (!MuduoWireFraming.TryDecode(wire, 0, wire.Length, out WireFrame decoded, out int consumed) ||
                    consumed != wire.Length || decoded.TypeName != "doudizhu.EnterTableReq")
                    throw new InvalidDataException("MuduoWireFraming round-trip check failed.");

                // Verify IPlatformService factory & all channel tag parsers
                var plat = PlatformServiceFactory.Create();
                if (plat == null || !plat.PreferWebSocket)
                    throw new InvalidDataException("PlatformServiceFactory self-check failed.");
                if (WebMiniGamePlatformService.ParseChannelTag("wx") != PlatformChannel.WeChatMiniGame ||
                    WebMiniGamePlatformService.ParseChannelTag("tt") != PlatformChannel.DouyinMiniGame ||
                    WebMiniGamePlatformService.ParseChannelTag("ks") != PlatformChannel.KuaishouMiniGame ||
                    WebMiniGamePlatformService.ParseChannelTag("discord") != PlatformChannel.DiscordActivity ||
                    WebMiniGamePlatformService.ParseChannelTag("poki") != PlatformChannel.Poki)
                    throw new InvalidDataException("WebMiniGamePlatformService channel parser self-check failed.");
                // Verify domestic unlicensed mini-game compliance default-off IAP gate
                var wxCheck = new WebMiniGamePlatformService();
                if (!wxCheck.RewardedAdReviewDefaultOff)
                    throw new InvalidDataException("WebMiniGamePlatformService must keep RewardedAdReviewDefaultOff == true.");

                string reportPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "DdzOnlineValidation.txt");
                Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
                File.WriteAllText(reportPath,
                    $"OK\nScene={MainScenePath}\nEventSystemCheck=PASS\nAtlasTextures={atlas.textures.Count}\nAtlasFrames={atlas.frames.Count}\nCardsVerified=54\nIconsAndControlsVerified={requiredAtlasIds.Length}\nStandalonesVerified={checkedStandalones}\nFxTimelines=12\nActorClips=15\nPlatformAdapterCheck=PASS ({plat.RuntimeFamily}/{plat.Channel})\nRulesAndFramingCheck=PASS\n");
                Debug.Log($"[Doudizhu] Online client validation PASSED (atlasFrames={atlas.frames.Count}, cards=54, controlsAndIcons={requiredAtlasIds.Length}, standalones={checkedStandalones}).");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(0);
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        private static void RequireDiskFile(string relPath)
        {
            string full = DdzArtLoader.ResolveLocalDiskPath(relPath);
            if (!File.Exists(full))
                throw new FileNotFoundException($"Missing runtime art/contract file: {relPath}", full);
        }
    }
}
