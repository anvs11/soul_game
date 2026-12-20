using System;
using System.Collections;
using System.IO;
using Game.Actors;
using Game.AI;
using Game.Combat;
using Game.Core;
using Game.Encounters;
using Game.Progression;
using ProgressionFailure=Game.Contracts.ProgressionFailure;
using System.Linq;
using Game.Input;
using Game.StreetMap;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    // Test-only input provider. Production continues to use LocalInputSource/Player.inputactions.
    public sealed class MapTestCommands : MonoBehaviour, IPlayerInputSource
    {
        public Vector2 Move;
        public bool Attack, Switch, Dodge;
        public PlayerCommand ReadCommand() => new PlayerCommand(Move, attackHeld: Attack, switchPressed: Switch, dodgePressed: Dodge);
    }
    // The batch Editor can route automatic events away from the unfocused Game View.
    [DefaultExecutionOrder(-1000)]
    public sealed class MapTestInputPump : MonoBehaviour
    {
        public Action ApplyState;
        private void Update()
        {
            InputSystem.Update();
            var apply = ApplyState;
            ApplyState = null;
            apply?.Invoke();
        }
    }
    public sealed partial class FixedStreetMapPlayTests
    {
        private GameBootstrap boot;
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            foreach (var old in Object.FindObjectsByType<GameBootstrap>(FindObjectsSortMode.None)) Object.Destroy(old.gameObject);
            Time.timeScale = 1;
            yield return null;
            yield return SceneManager.LoadSceneAsync(ScenePaths.Bootstrap);
            yield return Until(() =>
            {
                boot = Object.FindFirstObjectByType<GameBootstrap>();
                return boot != null && boot.Coordinator != null && boot.Coordinator.Phase == RunPhase.Home;
            });
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1;
            Game.Diagnostics.CityVisualDiagnostics.CurrentSeed = 0;
            Game.Diagnostics.CityVisualDiagnostics.ScaleVariant = "1x";
            if (boot != null) Object.Destroy(boot.gameObject);
            yield return null;
            var old = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("FixedMapTestCleanup"));
            if (old.IsValid() && old.isLoaded) yield return SceneManager.UnloadSceneAsync(old);
        }
        [UnityTest]
        public IEnumerator Shelter5_RoomsDoorsAndPersistentWorkshop()
        {
            string folder=CityTestDirectory();
            var saves=new JsonSaveRepository(folder);
            Assert.AreEqual(SaveWriteStatus.Saved,saves.TryCommit(0,new ProfileData{revision=1,confirmedCrystals=100}));
            var run=boot.Coordinator;
            run.SetStage5Runtime(new Stage5Runtime(folder));
            var home=Object.FindFirstObjectByType<HomeScreen>();
            Button Named(string label)=>home.GetComponentsInChildren<Button>().Last(b=>b.GetComponentInChildren<Text>()?.text==label);
            Named("Убежище и выезд").onClick.Invoke();
            yield return null;
            var walk=Object.FindFirstObjectByType<ShelterWalk>();
            Assert.AreEqual(new Vector2(10,6),walk.Position);
            Assert.AreEqual(1,Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length);
            Assert.IsFalse(walk.CanStand(new Vector2(14,11)));
            Assert.IsFalse(walk.CanStand(new Vector2(20.5f,9)));
            Assert.IsFalse(walk.CanStand(new Vector2(-11,9)));
            walk.Walk(Vector2.up*9);
            yield return null;
            Assert.AreEqual("Выход в CITY",walk.Nearby);
            walk.Walk(Vector2.up*(7-walk.Position.y));
            yield return null;
            CaptureShelter(walk,"hall");
            walk.Walk(Vector2.left*17);
            yield return new WaitForSecondsRealtime(.9f);
            Assert.AreEqual("Личная комната",walk.CurrentRoom);
            CaptureShelter(walk,"bedroom");
            foreach(string id in new[]{"plant","album","shelf","map","terminal"})
            {
                var station=walk.GetComponentsInChildren<Button>().First(b=>b.name==id);
                ExecuteEvents.Execute(station.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);
                if(id=="terminal") Assert.NotNull(GameObject.Find("Баланс City"));
                else Assert.NotNull(GameObject.Find("Комнаты убежища"));
                Named("Закрыть").onClick.Invoke();
                yield return null;
            }
            walk.Walk(Vector2.right*36);
            yield return new WaitForSecondsRealtime(.9f);
            Assert.AreEqual("Мастерская",walk.CurrentRoom);
            CaptureShelter(walk,"workshop");
            walk.Walk(Vector2.right*3);
            yield return null;
            Assert.AreEqual("Верстак",walk.Nearby);
            Named("Верстак   ·   E / X").onClick.Invoke();
            yield return null;
            Assert.IsTrue(home.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("магазин 8 → 10")));
            CaptureShelter(walk,"bench");
            Named("Модули CITY").onClick.Invoke();
            yield return null;
            CaptureShelter(walk,"modules");
            Named("Огонь · 35 кр.").onClick.Invoke();
            Named("Назад к верстаку").onClick.Invoke();
            Named("Открыть городской пистолет · 20").onClick.Invoke();
            Named("Назад к верстаку").onClick.Invoke();
            Assert.AreEqual(100,run.Stage5.Session.Snapshot.Profile.ConfirmedCrystals);
            Named("Открыть городской пистолет · 20").onClick.Invoke();
            Named("Подтвердить").onClick.Invoke();
            Named("Усилить броню · 80").onClick.Invoke();
            Named("Подтвердить").onClick.Invoke();
            Named("Закрыть").onClick.Invoke();
            var loaded=new Stage5Runtime(folder);
            var profile=loaded.Session.Snapshot.Profile;
            Assert.AreEqual(0,profile.ConfirmedCrystals);
            Assert.AreEqual("pistol-city",profile.SelectedWeaponId);
            Assert.Contains(CityProgressionSession.ArmorUpgradeId,profile.UnlockedIds.ToArray());
            run.SetStage5Runtime(loaded);
            home.FixedSeedInput.text="5";
            Named("Через дверь в CITY").onClick.Invoke();
            Named("Пропустить заставку").onClick.Invoke();
            yield return Until(()=>run.Phase==RunPhase.InArena,run.Error);
            var screen=Object.FindFirstObjectByType<StreetMapScreen>();
            var snapshot=screen.Player.ReadSnapshot();
            Assert.AreEqual(35,snapshot.Armor);
            Assert.AreEqual(10,snapshot.Magazine);
            screen.Leave();
            yield return Until(()=>run.Phase==RunPhase.Home);
        }

        private static void CaptureShelter(ShelterWalk walk,string name)
        {
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null ||
                !Environment.GetCommandLineArgs().Contains("-testResults")) return;
            var canvas=walk.GetComponentInParent<Canvas>();
            var camera=new GameObject("Shelter capture",typeof(Camera)).GetComponent<Camera>();
            camera.tag="MainCamera";
            camera.orthographic=true;
            camera.backgroundColor=Color.black;
            camera.clearFlags=CameraClearFlags.SolidColor;
            var target=RenderTexture.GetTemporary(1280,720,24);
            var old=RenderTexture.active;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=target;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=camera;
                canvas.planeDistance=10;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,1280,720),0,0);
                string test=TestContext.CurrentContext.Test.Name;
                Game.Diagnostics.CityVisualDiagnostics.EnsureTest(test);
                byte[] png=image.EncodeToPNG();
                string scenario="shelter-"+name;
                string directory=Game.Diagnostics.CityVisualDiagnostics.CaptureDirectory(scenario, Game.Diagnostics.CityVisualDiagnostics.ScaleVariant, test);
                Game.Diagnostics.CityVisualDiagnostics.SavePng(name,png,1280,720,Vector2.zero,5,
                    Time.time,Time.unscaledTime,scenario,enemy:"shelter",stage:name,variant:Game.Diagnostics.CityVisualDiagnostics.ScaleVariant,
                    seed:Game.Diagnostics.CityVisualDiagnostics.CurrentSeed,kind:"visual-shelter",test:test);
                string error;
                Assert.That(Game.Diagnostics.CityVisualDiagnostics.ValidateGalleryLinks(directory,out error),Is.True,error);
            }
            finally
            {
                canvas.worldCamera=null;
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                camera.targetTexture=null;
                RenderTexture.active=old;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(camera.gameObject);
                Object.Destroy(image);
            }
        }

        [UnityTest]
        public IEnumerator Shelter5_InputAndLockedCardsDoNotLaunchOrSpend()
        {
            var run=boot.Coordinator;
            run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            var home=Object.FindFirstObjectByType<HomeScreen>();
            FindPreviewButton("Убежище и выезд").onClick.Invoke();
            yield return null;
            var walk=Object.FindFirstObjectByType<ShelterWalk>();
            var source=walk.GetComponentInParent<LocalInputSource>();
            var pad=InputSystem.AddDevice<Gamepad>();
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var old=InputSystem.settings.updateMode;
            var background=InputSystem.settings.backgroundBehavior;
            var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
            var pump=walk.gameObject.AddComponent<MapTestInputPump>();
            try
            {
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
                source.SendMessage("OnApplicationFocus",true);
                yield return null;
                pump.ApplyState=()=>InputState.Change(keyboard,new KeyboardState(Key.W));
                yield return null;
                yield return null;
                Assert.Greater(walk.Position.y,6);
                pump.ApplyState=()=>InputState.Change(keyboard,new KeyboardState());
                yield return null;
                walk.Walk(new Vector2(6,9)-walk.Position);
                yield return null;
                Assert.AreEqual("Выживший",walk.Nearby);
                pump.ApplyState=()=>InputState.Change(keyboard,new KeyboardState(Key.E));
                yield return null;
                yield return null;
                Assert.IsTrue(home.GetComponentsInChildren<Text>().Any(t=>t.text=="Суперспособность отсутствует"));
                var before=walk.Position;
                pump.ApplyState=()=>InputState.Change(keyboard,new KeyboardState(Key.D));
                yield return null;
                yield return null;
                Assert.AreEqual(before,walk.Position);
                pump.ApplyState=()=>InputState.Change(keyboard,new KeyboardState(Key.Escape));
                yield return null;
                yield return null;
                Assert.IsNull(GameObject.Find("Суперспособность отсутствует"));
                pump.ApplyState=()=>InputState.Change(keyboard,new KeyboardState());
                yield return null;
                walk.Walk(new Vector2(6.7f,3.8f)-walk.Position);
                yield return null;
                pump.ApplyState=()=>InputState.Change(pad,new GamepadState().WithButton(GamepadButton.West));
                yield return null;
                yield return null;
                Assert.IsTrue(home.GetComponentsInChildren<Text>().Any(t=>t.text=="Герой недоступен"));
                Assert.AreEqual(RunPhase.Home,run.Phase);
                Assert.AreEqual(0,run.Stage5.Session.Snapshot.Profile.ConfirmedCrystals);
                source.SendMessage("OnApplicationFocus",false);
                Assert.AreEqual(Vector2.zero,source.ReadCommand().Move);
            }
            finally
            {
                pump.enabled=false;
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(pad);
                InputSystem.settings.updateMode=old;
                InputSystem.settings.backgroundBehavior=background;
                InputSystem.settings.editorInputBehaviorInPlayMode=editor;
            }
        }

        private IEnumerator StartMap()
        {
            var home = Object.FindFirstObjectByType<HomeScreen>();
            if (home.IsShowingResult) home.PrimaryButton.onClick.Invoke();
            Assert.That(home.PrimaryButton.IsActive(), Is.True);
            Assert.That(home.SecondaryButton.IsActive(), Is.True);
            Assert.That(home.StreetButton.IsActive(), Is.True);
            Assert.That(home.FixedStreetButton, Is.Not.Null);
            home.FixedStreetButton.onClick.Invoke();
            yield return Until(() => boot.Coordinator.Phase == RunPhase.InArena);
            Assert.That(boot.Coordinator.ActiveArena, Is.EqualTo(ScenePaths.Stage4StreetMap));
            Assert.That(Object.FindObjectsByType<GameBootstrap>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<InputSystemUIInputModule>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator DodgeKeyboardAndGamepad_UseOnePressAndRespectTheWall()
        {
            yield return StartMap();
            var screen = Object.FindFirstObjectByType<StreetMapScreen>();
            var hero = screen.Player;
            var dodge = hero.GetComponent<PlayerDodgeController>();
            var body = hero.GetComponent<Rigidbody2D>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            var updateMode = InputSystem.settings.updateMode;
            var background = InputSystem.settings.backgroundBehavior;
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var pump = screen.gameObject.AddComponent<MapTestInputPump>();
            try
            {
                hero.GetComponent<LocalInputSource>().SendMessage("OnApplicationFocus", true);
                hero.GetComponent<LocalInputSource>().SendMessage("OnApplicationPause", false);
                if (screen.IsPaused) screen.Resume();
                yield return null;
                // No keyboard window is present in Windows batch. Change the test device
                // after its update so the same real action map samples it before the motor.
                pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState(Key.D, Key.LeftShift));
                yield return null;
                yield return null;
                var sampled = hero.GetComponent<LocalInputSource>().ReadCommand();
                Assert.That(dodge.CooldownRemaining, Is.Positive,
                    $"Shift did not start a dodge. Key={keyboard.leftShiftKey.isPressed}, D={keyboard.dKey.isPressed}, move={sampled.Move}, paused={screen.IsPaused}, pos={body.position}, direction={dodge.Direction}");
                Assert.That(dodge.Direction, Is.EqualTo(Vector2.right));
                pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState(Key.LeftShift));
                yield return new WaitForSeconds(PlayerDodgeController.Cooldown + .15f);
                Assert.That(dodge.IsDodging, Is.False);
                Assert.That(dodge.CooldownRemaining, Is.Zero, "Holding Shift must not repeat after cooldown.");
                Assert.That(body.position.x, Is.EqualTo(2.4f).Within(.25f));

                pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState());
                body.position = new Vector2(-6.1f, 0);
                Physics2D.SyncTransforms();
                yield return null;
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.left }.WithButton(GamepadButton.RightShoulder));
                yield return Until(() => dodge.IsDodging, "Right bumper did not start a dodge toward the wall.");
                Assert.That(dodge.Direction, Is.EqualTo(Vector2.left));
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return Until(() => !dodge.IsDodging);
                Assert.That(body.position.x, Is.InRange(-6.60f, -6.3f));
                Assert.That(dodge.CooldownRemaining, Is.Positive);
            }
            finally
            {
                pump.enabled = false;
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(pad);
                InputSystem.settings.updateMode = updateMode;
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            }
        }

        [UnityTest]
        public IEnumerator DodgeScreenButton_UsesSecondPointerClearsOnFocusAndKeepsPauseMenuSafe()
        {
            yield return StartMap();
            var screen = Object.FindFirstObjectByType<StreetMapScreen>();
            var controls = screen.GetComponent<BattleControls>();
            var hero = screen.Player;
            var dodge = hero.GetComponent<PlayerDodgeController>();
            var input = hero.GetComponent<LocalInputSource>();
            input.SendMessage("OnApplicationFocus", true);
            input.SendMessage("OnApplicationPause", false);
            if (screen.IsPaused) screen.Resume();
            yield return null;
            Canvas.ForceUpdateCanvases();
            var center = RectTransformUtility.WorldToScreenPoint(null, controls.Stick.transform.position);
            var movePointer = new PointerEventData(EventSystem.current) { pointerId = 1, position = center };
            var dodgePointer = new PointerEventData(EventSystem.current) { pointerId = 2 };
            controls.Stick.OnPointerDown(movePointer);
            movePointer.position += Vector2.right * 90;
            controls.Stick.OnDrag(movePointer);
            yield return null;
            yield return null;
            Assert.That(input.ReadCommand().Move.x, Is.GreaterThan(.1f), $"Virtual stick was not processed. Paused={screen.IsPaused}");
            controls.Dodge.OnPointerDown(dodgePointer);
            yield return Until(() => dodge.IsDodging);
            Assert.That(dodge.Direction.x, Is.GreaterThan(.95f));
            var safe = (RectTransform)screen.transform.Find("BattleControlsCanvas/SafeArea");
            Assert.That(controls.Dodge.transform.IsChildOf(safe), Is.True);
            Assert.That(safe.anchorMax.y, Is.EqualTo(Screen.safeArea.yMax / Screen.height).Within(.001f));
            Assert.That(screen.MiniMap.isActiveAndEnabled, Is.True);

            screen.gameObject.SendMessage("OnApplicationFocus", false);
            input.SendMessage("OnApplicationFocus", false);
            Assert.That(screen.IsPaused, Is.True);
            EventSystem.current.SetSelectedGameObject(controls.HomeButton.gameObject);
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.South));
                yield return null;
                yield return null;
                Assert.That(screen.IsPaused, Is.True);
                Assert.That(boot.Coordinator.Phase, Is.EqualTo(RunPhase.InArena));
            }
            finally { InputSystem.RemoveDevice(pad); }
            input.SendMessage("OnApplicationFocus", true);
            screen.Resume();
            yield return new WaitForSeconds(PlayerDodgeController.Cooldown + .15f);
            Assert.That(input.ReadCommand().Move.sqrMagnitude, Is.LessThan(.001f));
            Assert.That(dodge.CooldownRemaining, Is.Zero);
            controls.Dodge.OnPointerDown(dodgePointer);
            yield return Until(() => dodge.IsDodging);
            screen.Leave();
            yield return Until(() => boot.Coordinator.Phase == RunPhase.Home);
            yield return StartMap();
            var fresh = Object.FindFirstObjectByType<StreetMapScreen>().Player.GetComponent<PlayerDodgeController>();
            Assert.That(fresh.CooldownRemaining, Is.Zero);
            Assert.That(fresh.IsDodging, Is.False);
        }

        [UnityTest]
        public IEnumerator Stage5Preview_VisitsBothStopsAndReturnsLootToHome()
        {
            var home = Object.FindFirstObjectByType<HomeScreen>();
            home.FixedSeedInput.text = "11";
            home.Stage5PreviewButton.onClick.Invoke();
            yield return Until(() => boot.Coordinator.Phase == RunPhase.InArena);
            var map = Object.FindFirstObjectByType<StreetMapScreen>();
            var preview = map.GetComponent<Stage5PreviewController>();
            var body = map.Player.GetComponent<Rigidbody2D>();
            var controls = map.GetComponent<BattleControls>();
            var input = map.Player.GetComponent<LocalInputSource>();
            int checkpointBalance = preview.ConfirmedCrystals;

            foreach (Vector2 road in new[] { Stage5PreviewController.BrokerRoad, Stage5PreviewController.DealerRoad })
                Assert.That(Physics2D.OverlapCircle(road, .45f, LayerMask.GetMask("World")), Is.Null);
            Assert.That(GameObject.Find("Вход Барыга").transform.position.x, Is.EqualTo(21).Within(.15f));
            Assert.That(GameObject.Find("Вход Диллер").transform.position.y, Is.EqualTo(22).Within(.15f));
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<InputSystemUIInputModule>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            yield return ClearPreviewRoom(map, body, 0);
            Assert.That(preview.ConfirmedCrystals, Is.GreaterThan(checkpointBalance));
            Assert.That(preview.PendingCrystals, Is.Zero);
            Assert.That(preview.Coins, Is.GreaterThanOrEqualTo(3));
            var ammo = GameObject.Find("Патроны в теле");
            Assert.That(ammo, Is.Not.Null);
            Assert.That(ammo.GetComponentsInChildren<SpriteRenderer>().Length, Is.EqualTo(4));
            Park(body, ammo.transform.position);
            int reserve = map.Player.ReadSnapshot().ReserveAmmo;
            int bodies = map.GetComponentsInChildren<SpriteRenderer>().Count(sprite => sprite.name == "Тело зомби");
            yield return null;
            Assert.That(map.Player.ReadSnapshot().ReserveAmmo, Is.EqualTo(reserve));
            map.TryExit();
            Assert.That(map.Player.ReadSnapshot().ReserveAmmo, Is.EqualTo(reserve + 8));
            Assert.That(ammo.activeSelf, Is.False);
            Assert.That(map.GetComponentsInChildren<SpriteRenderer>().Count(sprite => sprite.name == "Тело зомби"), Is.EqualTo(bodies));

            var keyboard = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            var updateMode = InputSystem.settings.updateMode;
            var background = InputSystem.settings.backgroundBehavior;
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var pump = map.gameObject.AddComponent<MapTestInputPump>();
            try
            {
                input.SendMessage("OnApplicationFocus", true);
                input.SendMessage("OnApplicationPause", false);
                if (map.IsPaused) map.Resume();
                Park(body, Stage5PreviewController.BrokerRoad);
                int rounds = map.Player.ReadSnapshot().Magazine;
                pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState(Key.Tab));
                yield return Until(() => preview.IsInside, "Tab must open the passage on its own.");
                Assert.That(map.Player.ReadSnapshot().Magazine, Is.EqualTo(rounds));
                pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState());
                yield return null;
                yield return null;
                Assert.That(map.MiniMap.HeroMapPosition, Is.EqualTo(StreetMiniMap.Project(Stage5PreviewController.BrokerRoad)));
                Vector2 inside = body.position;
                Assert.That(Object.FindFirstObjectByType<BoundedFollowCamera>().Bounds.Contains(inside), Is.True);
                pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState(Key.Space));
                yield return Until(() => !preview.IsInside, "Space must leave through the nearby exit.");
                yield return null;
                Assert.That(preview.IsInside, Is.False, "Holding Space must not re-enter the passage.");
                pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState());
                yield return null;
                yield return null;
                Assert.That(controls.Attack.GetComponentInChildren<Text>().text, Is.EqualTo("Пройти"));
                pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState(Key.Space));
                yield return Until(() => preview.IsInside, "The attack key must enter at the passage.");
                Assert.That(map.Player.ReadSnapshot().Magazine, Is.EqualTo(rounds));
                pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState());
                yield return null;
                Park(body, inside + Vector2.up * 4.2f);
                var npcPointer = new PointerEventData(EventSystem.current) { pointerId = 3 };
                controls.Npc.OnPointerDown(npcPointer);
                yield return Until(() => FindPreviewButton("Согласиться · Tab") != null);
                controls.Npc.OnPointerUp(npcPointer);
                yield return null;
                int initialCoins = preview.Coins;
                FindPreviewButton("Отказаться · E").onClick.Invoke();
                Assert.That(preview.Coins, Is.EqualTo(initialCoins));
                preview.TryVisit();
                yield return null;
                var agree = FindPreviewButton("Согласиться · Tab");
                agree.onClick.Invoke();
                agree.onClick.Invoke();
                Assert.That(preview.Coins, Is.EqualTo(initialCoins - 3));
                Assert.That(GameObject.Find("Усиление"), Is.Null);
                Park(body, inside);
                preview.TryVisit();
                Assert.That(preview.IsInside, Is.False);
                Assert.That(body.position, Is.EqualTo(Stage5PreviewController.BrokerRoad));
                yield return new WaitForSeconds(2.1f);
                Assert.That(GameObject.Find("Усиление"), Is.Not.Null);
                preview.TryVisit();
                Park(body, inside + Vector2.up * 4.2f);
                yield return Until(() => GameObject.Find("Название находки")?.GetComponent<Text>().text == "Улучшенное дуло");
                Assert.That(GameObject.Find("Описание находки").GetComponent<Text>().text, Does.Contain("+1 к урону"));
                map.TryExit();
                Assert.That(GameObject.Find("Усиление"), Is.Null);
                Park(body, inside);
                preview.TryVisit();

                yield return ClearPreviewRoom(map, body, 1);
                var medkit = GameObject.Find("Аптечка · подпись");
                Assert.That(medkit, Is.Null);
                Assert.That(Object.FindObjectsByType<RoomPickup>(FindObjectsSortMode.None), Is.Empty);
                Park(body, Stage5PreviewController.DealerRoad);
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.East));
                yield return Until(() => preview.IsInside);
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return null;
                Vector2 dealer = body.position;
                Park(body, dealer + Vector2.up * 4.2f);
                preview.TryVisit();
                yield return null;
                FindPreviewButton("Согласиться · Tab").onClick.Invoke();
                Assert.That(GameObject.Find("Колба Диллера"), Is.Not.Null);
                yield return Until(() => GameObject.Find("Название находки")?.GetComponent<Text>().text == "Колба Диллера");
                Assert.That(GameObject.Find("Описание находки").GetComponent<Text>().text, Does.Contain("на ближайший бой"));
                map.TryExit();
                Assert.That(GameObject.Find("Колба Диллера"), Is.Null);
                yield return Until(() => GameObject.Find("Эффекты").GetComponent<Text>().text.Contains("Пузырёк: ускорение"));
                Park(body, dealer);
                preview.TryVisit();
                yield return ClearPreviewRoom(map, body, 2);
                yield return Until(() => !GameObject.Find("Эффекты").GetComponent<Text>().text.Contains("Пузырёк"));
            }
            finally
            {
                pump.enabled = false;
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(pad);
                InputSystem.settings.updateMode = updateMode;
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            }

            int confirmed = preview.ConfirmedCrystals;
            map.Leave();
            yield return Until(() => boot.Coordinator.Phase == RunPhase.Home);
            home = Object.FindFirstObjectByType<HomeScreen>();
            Assert.That(home.GetComponentsInChildren<Text>().Any(t => t.text.Contains($"баланс в убежище: {confirmed}")), Is.True);
        }

        [UnityTest]
        public IEnumerator Stage5Preview_SearchesCarsAndKeepsOnlyMedkitsInTheBackpack()
        {
            var home = Object.FindFirstObjectByType<HomeScreen>();
            home.FixedSeedInput.text = "11";
            home.Stage5PreviewButton.onClick.Invoke();
            yield return Until(() => boot.Coordinator.Phase == RunPhase.InArena);
            var map = Object.FindFirstObjectByType<StreetMapScreen>();
            var body = map.Player.GetComponent<Rigidbody2D>();
            var cars = map.GetComponentsInChildren<BoxCollider2D>().Where(x => x.name == "Сгоревшая машина")
                .OrderBy(x => x.transform.position.x).ThenBy(x => x.transform.position.y).ToArray();
            Assert.That(cars.Length, Is.EqualTo(4));
            var reachable = StreetMapCatalog.Reachable(.45f);
            Assert.That(reachable.Contains(new Vector2Int(85, 24)), Is.True);
            foreach (var room in StreetMapCatalog.Create().Rooms)
            foreach (var point in room.Points)
                Assert.That(Physics2D.OverlapCircle(new Vector2(room.CenterX + point.X, room.CenterY + point.Y),
                    point.ClearanceRadius, LayerMask.GetMask("World")), Is.Null, point.PointId);
            var firstRoom = StreetMapLayout.Rooms[1];
            var secondRoom = StreetMapLayout.Rooms[2];
            var firstCar = cars.Single(car => firstRoom.Bounds.Contains(Vector2Int.FloorToInt(car.transform.position)));
            var secondCar = cars.Single(car => secondRoom.Bounds.Contains(Vector2Int.FloorToInt(car.transform.position)));
            Vector2 Approach(BoxCollider2D car)
            {
                Vector2 point = car.transform.position;
                var room = StreetMapLayout.Rooms.Single(r => r.Bounds.Contains(Vector2Int.FloorToInt(point)));
                return point + Vector2.right * Mathf.Sign(room.Center.x - point.x) * 1.14f;
            }

            Park(body, Approach(firstCar));
            map.TryExit();
            yield return Until(() => FindPreviewButton("В рюкзак · E") != null);
            Assert.That(FindPreviewButton("Применить · Tab").interactable, Is.False);
            var store = FindPreviewButton("В рюкзак · E");
            store.onClick.Invoke();
            store.onClick.Invoke();
            Assert.That(map.Player.ReadSnapshot().Health, Is.EqualTo(100));
            yield return Until(() => FindPreviewButton("Рюкзак · B · 1") != null);
            var droppedArmor = GameObject.Find("Броня на земле");
            Assert.That(droppedArmor, Is.Not.Null, "A full armor bar must not prevent searching the car.");
            map.TryExit();
            Assert.That(droppedArmor.activeSelf, Is.True);

            Apply(map.Player.GetComponent<DamageReceiver>(), 60);
            FindPreviewButton("Рюкзак · B · 1").onClick.Invoke();
            yield return Until(() => FindPreviewButton("Применить · Tab") != null);
            Assert.That(FindPreviewButton("В рюкзак · E"), Is.Null);
            FindPreviewButton("Применить · Tab").onClick.Invoke();
            Assert.That(map.Player.ReadSnapshot().Health, Is.EqualTo(80));
            FindPreviewButton("Закрыть · B").onClick.Invoke();

            Park(body, Approach(secondCar));
            map.TryExit();
            yield return Until(() => FindPreviewButton("В рюкзак · E") != null);
            FindPreviewButton("Применить · Tab").onClick.Invoke();
            Assert.That(map.Player.ReadSnapshot().Health, Is.EqualTo(90));
            yield return Until(() => FindPreviewButton("Рюкзак · B · 0") != null);
            foreach (var car in cars)
            {
                Park(body, Approach(car));
                float armorBefore = map.Player.ReadSnapshot().Armor;
                map.TryExit();
                map.TryExit();
                if (car == firstCar)
                    Assert.That(map.Player.ReadSnapshot().Armor - armorBefore, Is.EqualTo(10));
                Assert.That(FindPreviewButton("В рюкзак · E"), Is.Null);
            }
            Assert.That(map.Player.ReadSnapshot().Health, Is.EqualTo(90));
            Assert.That(map.Player.ReadSnapshot().Armor, Is.EqualTo(21));
            yield return ClearPreviewRoom(map, body, 0);
            var corpseArmor = GameObject.Find("Броня в теле");
            Assert.That(corpseArmor, Is.Not.Null);
            Park(body, corpseArmor.transform.position);
            yield return Until(() => GameObject.Find("Подсказка NPC").GetComponent<Text>().text.Contains("Обыскать тело · Броня"));
            Assert.That(map.Player.TryRepair(99), Is.EqualTo(9));
            map.TryExit();
            Assert.That(corpseArmor.activeSelf, Is.False);
            var corpseDrop = GameObject.Find("Броня на земле");
            Assert.That(corpseDrop, Is.Not.Null);
            Park(body, corpseDrop.transform.position);
            map.TryExit();
            Assert.That(corpseDrop.activeSelf, Is.True, "A full armor bar leaves the revealed plate on the ground.");
            yield return new WaitForSeconds(.55f);
            Apply(map.Player.GetComponent<DamageReceiver>(), 2);
            map.TryExit();
            Assert.That(map.Player.ReadSnapshot().Armor, Is.EqualTo(30));
            Assert.That(corpseDrop.activeSelf, Is.False, "Applying any armor must consume the revealed plate.");
            yield return new WaitForSeconds(.55f);
            Apply(map.Player.GetComponent<DamageReceiver>(), 5);
            map.TryExit();
            Assert.That(map.Player.ReadSnapshot().Armor, Is.EqualTo(25), "An already used item must not restore more armor.");
            Assert.That(GameObject.Find("Подсветка двери машины"), Is.Null);
            Assert.That(GameObject.Find("Подсветка Бочка со снабжением"), Is.Null);
            Assert.That(GameObject.Find("Подсветка Металлолом у входа"), Is.Null);
        }

        [UnityTest]
        public IEnumerator Stage5Preview_DealerRejectsAnEmptyWalletAndCanGiveAHarmfulBottle()
        {
            var home = Object.FindFirstObjectByType<HomeScreen>();
            home.FixedSeedInput.text = "87";
            home.Stage5PreviewButton.onClick.Invoke();
            yield return Until(() => boot.Coordinator.Phase == RunPhase.InArena);
            var map = Object.FindFirstObjectByType<StreetMapScreen>();
            var preview = map.GetComponent<Stage5PreviewController>();
            var body = map.Player.GetComponent<Rigidbody2D>();
            var scrap = GameObject.Find("Подсветка Металлолом у входа");
            var barrel = GameObject.Find("Подсветка Бочка со снабжением");
            Assert.That(scrap, Is.Not.Null);
            Assert.That(barrel, Is.Not.Null);
            Park(body, scrap.transform.position);
            map.TryExit();
            Assert.That(scrap.activeSelf, Is.True, "Full armor must leave the item available.");
            Apply(map.Player.GetComponent<DamageReceiver>(), 5);
            map.TryExit();
            Assert.That(scrap.activeSelf, Is.False);
            Park(body, Stage5PreviewController.DealerRoad);
            preview.TryVisit();
            Vector2 arrival = body.position;
            Park(body, arrival + Vector2.up * 4.2f);
            preview.TryVisit();
            yield return null;
            FindPreviewButton("Согласиться · Tab").onClick.Invoke();
            yield return Until(() => GameObject.Find("Ответ").GetComponent<Text>().text.Contains("Не хватает монет"));
            Assert.That(GameObject.Find("Колба Диллера"), Is.Null);
            Assert.That(preview.Coins, Is.Zero);
            map.TryExit();
            Park(body, arrival);
            preview.TryVisit();

            yield return ClearPreviewRoom(map, body, 0);
            yield return ClearPreviewRoom(map, body, 1);
            map.Player.TryRepair(99);
            Apply(map.Player.GetComponent<DamageReceiver>(), 1);
            float armor = map.Player.ReadSnapshot().Armor;
            Park(body, (Vector2)barrel.transform.position + Vector2.right * .72f);
            map.TryExit();
            Assert.That(barrel.activeSelf, Is.False);
            Assert.That(map.Player.ReadSnapshot().Armor, Is.EqualTo(armor));
            var groundArmor = GameObject.Find("Броня на земле");
            Assert.That(groundArmor, Is.Not.Null);
            map.TryExit();
            Assert.That(map.Player.ReadSnapshot().Armor, Is.EqualTo(30));
            Assert.That(groundArmor.activeSelf, Is.False, "A ground find is consumed even if only one point fits.");
            Park(body, Stage5PreviewController.DealerRoad);
            preview.TryVisit();
            Park(body, arrival + Vector2.up * 4.2f);
            preview.TryVisit();
            yield return null;
            FindPreviewButton("Согласиться · Tab").onClick.Invoke();
            map.TryExit();
            yield return Until(() => GameObject.Find("Эффекты").GetComponent<Text>().text.Contains("Пузырёк: замедление"));

            var hit = new DamagePacket(-1, 999);
            map.Player.GetComponent<DamageReceiver>().ApplyDamage(in hit);
            yield return Until(() => boot.Coordinator.Phase == RunPhase.Home);
            Assert.That(boot.Coordinator.LastOutcome, Is.EqualTo(RunOutcome.Defeat));
            home = Object.FindFirstObjectByType<HomeScreen>();
            home.PrimaryButton.onClick.Invoke();
            home.FixedSeedInput.text = "0";
            home.Stage5PreviewButton.onClick.Invoke();
            yield return Until(() => boot.Coordinator.Phase == RunPhase.InArena);
            var reset = Object.FindFirstObjectByType<Stage5PreviewController>();
            Assert.That(reset.Coins, Is.Zero);
            Assert.That(reset.PendingCrystals, Is.Zero);
            Assert.That(reset.ConfirmedCrystals, Is.GreaterThan(120));
            Assert.That(GameObject.Find("Эффекты").GetComponent<Text>().text, Is.Empty);
        }

        [UnityTest]
        public IEnumerator Stage5Preview_HomePurchaseRetriesAndDoesNotDoubleDebit()
        {
            var home = Object.FindFirstObjectByType<HomeScreen>();
            FindPreviewButton("Профиль Stage 5").onClick.Invoke();
            var scenario = FindPreviewButton("Сменить сценарий профиля");
            var buy = FindPreviewButton("Открыть тестовый вариант · 100");
            scenario.onClick.Invoke();
            buy.onClick.Invoke();
            var balance = GameObject.Find("Кристаллы профиля").GetComponent<Text>();
            Assert.That(balance.text, Does.Contain("120"));
            Assert.That(GameObject.Find("Результат операции").GetComponent<Text>().text, Does.Contain("Повторите"));
            buy.onClick.Invoke();
            buy.onClick.Invoke();
            Assert.That(balance.text, Does.Contain(": 20"));
            Assert.That(buy.GetComponentInChildren<Text>().text, Is.EqualTo("Тестовый вариант выбран"));
            FindPreviewButton("Закрыть").onClick.Invoke();
            home.FixedSeedInput.text = "0";
            home.Stage5PreviewButton.onClick.Invoke();
            yield return Until(() => boot.Coordinator.Phase == RunPhase.InArena);
            var map = Object.FindFirstObjectByType<StreetMapScreen>();
            var preview = map.GetComponent<Stage5PreviewController>();
            Assert.That(preview.ConfirmedCrystals, Is.EqualTo(20));
            Assert.That(preview.Coins, Is.Zero);
            Park(map.Player.GetComponent<Rigidbody2D>(), Stage5PreviewController.BrokerRoad);
            preview.TryVisit();
            Assert.That(preview.IsInside, Is.False);
            map.Leave();
            yield return Until(() => boot.Coordinator.Phase == RunPhase.Home);
            home = Object.FindFirstObjectByType<HomeScreen>();
            home.PrimaryButton.onClick.Invoke();
            FindPreviewButton("Профиль Stage 5").onClick.Invoke();
            scenario = FindPreviewButton("Сменить сценарий профиля");
            scenario.onClick.Invoke();
            scenario.onClick.Invoke();
            Assert.That(GameObject.Find("Состояние профиля").GetComponent<Text>().text, Does.Contain("резервной копии"));
            scenario.onClick.Invoke();
            Assert.That(home.Stage5PreviewButton.interactable, Is.False);
            Assert.That(GameObject.Find("Кристаллы профиля").GetComponent<Text>().text, Does.Contain(": 20"));
            FindPreviewButton("Открыть отдельный профиль").onClick.Invoke();
            Assert.That(GameObject.Find("Кристаллы профиля").GetComponent<Text>().text, Does.Contain(": 0"));
            Assert.That(home.Stage5PreviewButton.interactable, Is.True);
        }

        private static Button FindPreviewButton(string label) => Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
            .FirstOrDefault(b => b.GetComponentInChildren<Text>()?.text == label);

        private static void Park(Rigidbody2D body, Vector2 position)
        {
            body.position = position;
            body.transform.position = position;
            Physics2D.SyncTransforms();
        }

        private static IEnumerator ClearPreviewRoom(StreetMapScreen map, Rigidbody2D body, int index)
        {
            Park(body, map.MapRooms[index + 1].Center);
            var room = map.Rooms[index];
            yield return Until(() => room.State.AliveCount == room.State.Plan.Waves[0].Spawns.Count);
            var actors = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .Where(actor => actor is IEnemyTarget target && !target.IsDead).ToArray();
            Assert.That(actors.Length, Is.EqualTo(room.State.Plan.Waves[0].Spawns.Count));
            foreach (var actor in actors)
            {
                Kill(actor);
                Park(body, actor.transform.position);
                yield return null;
                yield return null;
            }
            Assert.That(room.State.Phase, Is.EqualTo(RoomPhase.Cleared));
        }

        [UnityTest]
        public IEnumerator Stage5City_TenAttemptsPersistOnlyClearedRoomsAndReloadThePurchasedPistol()
        {
            string saves = CityTestDirectory();
            boot.Coordinator.SetStage5Runtime(new Stage5Runtime(saves));
            var ids = new System.Collections.Generic.HashSet<string>();
            int balance = 0;
            bool unlocked = false;
            for (int i = 0; i < 10; i++)
            {
                yield return StartCity(i == 0 ? 5 : i);
                var coordinator = boot.Coordinator;
                var map = Object.FindFirstObjectByType<StreetMapScreen>();
                var body = map.Player.GetComponent<Rigidbody2D>();
                var service = coordinator.Stage5.Session;
                Assert.That(ids.Add(coordinator.RunId), Is.True);
                Assert.That(service.Snapshot.Run.RunId, Is.EqualTo(coordinator.RunId));
                Assert.That(service.Snapshot.Run.Coins, Is.Zero);
                Assert.That(map.Player.ReadSnapshot().MagazineCapacity, Is.EqualTo(unlocked ? 10 : 8));
                if (i == 0) Assert.That(service.Snapshot.Run.Npcs, Is.Empty);
                var outcome = i % 3 == 0 ? RunOutcome.Defeat : i % 3 == 1 ? RunOutcome.Abandoned : RunOutcome.Victory;
                if (i == 0)
                {
                    Park(body, StreetMapLayout.Rooms[1].Center);
                    yield return Until(() => map.Rooms[0].State.AliveCount >= 6);
                    var killed = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                        .First(item => item is IEnemyTarget target && !target.IsDead);
                    Kill(killed);
                    Park(body, killed.transform.position);
                    yield return Until(() => service.Snapshot.Run.PendingCrystals > 0);
                    Assert.That(service.Snapshot.Profile.ConfirmedCrystals, Is.Zero);
                }
                else
                {
                    int rooms = outcome == RunOutcome.Victory ? 4 : 1;
                    for (int roomIndex = 0; roomIndex < rooms; roomIndex++)
                    {
                        var room = map.Rooms[roomIndex];
                        balance += room.State.Plan.Waves.SelectMany(w => w.Spawns)
                            .Sum(spawn => CityEconomy.RollLoot(i, spawn.SpawnId, spawn.EnemyTypeId).Crystals);
                        if (roomIndex < 3) yield return ClearPreviewRoom(map, body, roomIndex);
                        else
                        {
                            Park(body, StreetMapLayout.Rooms[4].Center);
                            yield return Until(() => room.State.AliveCount == 3);
                            foreach (var enemy in Object.FindObjectsByType<EliteEnemy>(FindObjectsSortMode.None)) Kill(enemy);
                            yield return Until(() => map.Portal.IsOpen);
                        }
                    }
                    Assert.That(service.Snapshot.Profile.ConfirmedCrystals, Is.EqualTo(balance));
                }

                if (outcome == RunOutcome.Defeat) Apply(map.Player.GetComponent<DamageReceiver>(), 999);
                else if (outcome == RunOutcome.Abandoned) map.Leave();
                else
                {
                    Park(body, map.Portal.transform.position);
                    map.TryExit();
                }
                yield return Until(() => coordinator.Phase == RunPhase.Home);
                Assert.That(coordinator.LastOutcome, Is.EqualTo(outcome));
                Assert.That(service.Snapshot.Run, Is.Null);
                Assert.That(service.Snapshot.Profile.ConfirmedCrystals, Is.EqualTo(balance));

                var home = Object.FindFirstObjectByType<HomeScreen>();
                Assert.That(home.GetComponentsInChildren<Text>().Any(t => t.text.Contains($"баланс в убежище: {balance}")), Is.True);
                if (i == 1)
                {
                    home.PrimaryButton.onClick.Invoke();
                    FindPreviewButton("Профиль City").onClick.Invoke();
                    var buy = FindPreviewButton("Открыть городской пистолет · 20");
                    Assert.That(buy, Is.Not.Null);
                    buy.onClick.Invoke();
                    balance -= 20;
                    unlocked = true;
                }
                if (i == 0 || i == 1 || i == 4)
                {
                    coordinator.SetStage5Runtime(new Stage5Runtime(saves));
                    Assert.That(coordinator.Stage5.Session.Snapshot.Profile.ConfirmedCrystals, Is.EqualTo(balance));
                    Assert.That(coordinator.Stage5.Session.Snapshot.Profile.SelectedWeaponId, Is.EqualTo(unlocked ? "pistol-city" : "pistol"));
                }
            }
        }

        [UnityTest]
        public IEnumerator Stage5City_ConnectsBothNpcOffersAndClearsTheActualBottleEffect()
        {
            boot.Coordinator.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            foreach (int seed in new[] { 0, 7 })
            {
                yield return StartCity(seed);
                var map = Object.FindFirstObjectByType<StreetMapScreen>();
                var city = boot.Coordinator.Stage5.Session;
                var view = map.GetComponent<Stage5PreviewController>();
                var body = map.Player.GetComponent<Rigidbody2D>();
                Assert.That(city.Snapshot.Run.Npcs.Count, Is.EqualTo(2));
                Park(body, Stage5PreviewController.BrokerRoad);
                view.TryVisit();
                Vector2 broker = body.position;
                Park(body, broker + Vector2.up * 4.2f);
                view.TryVisit();
                yield return Until(() => FindPreviewButton("Согласиться · Tab") != null);
                FindPreviewButton("Согласиться · Tab").onClick.Invoke();
                yield return Until(() => GameObject.Find("Ответ").GetComponent<Text>().text.Contains("Не хватает монет"));
                FindPreviewButton("Отказаться · E").onClick.Invoke();
                Park(body, broker);
                view.TryVisit();
                yield return ClearPreviewRoom(map, body, 0);
                Assert.That(view.Coins, Is.GreaterThanOrEqualTo(3));
                Park(body, Stage5PreviewController.BrokerRoad);
                view.TryVisit();
                Park(body, broker + Vector2.up * 4.2f);
                view.TryVisit();
                yield return Until(() => FindPreviewButton("Согласиться · Tab") != null);
                FindPreviewButton("Согласиться · Tab").onClick.Invoke();
                Assert.That(city.Snapshot.Run.Npcs.Single(n => n.Kind == Game.Contracts.ProgressionNpcKind.WeaponDealer).State,
                    Is.EqualTo(Game.Contracts.ProgressionNpcState.Working));
                Park(body, broker);
                view.TryVisit();
                yield return new WaitForSeconds(2.1f);
                Park(body, Stage5PreviewController.BrokerRoad);
                view.TryVisit();
                Park(body, broker + Vector2.up * 4.2f);
                map.TryExit();
                Assert.That(city.Snapshot.Run.Npcs.Single(n => n.Kind == Game.Contracts.ProgressionNpcKind.WeaponDealer).State,
                    Is.EqualTo(Game.Contracts.ProgressionNpcState.ItemUsed));
                Park(body, broker);
                view.TryVisit();
                yield return ClearPreviewRoom(map, body, 1);
                Park(body, Stage5PreviewController.DealerRoad);
                view.TryVisit();
                Vector2 dealer = body.position;
                Park(body, dealer + Vector2.up * 4.2f);
                view.TryVisit();
                yield return Until(() => FindPreviewButton("Согласиться · Tab") != null);
                FindPreviewButton("Согласиться · Tab").onClick.Invoke();
                Assert.That(city.Snapshot.Run.ActiveBottleEffects, Is.Empty);
                map.TryExit();
                Assert.That(city.Snapshot.Run.ActiveBottleEffect?.Kind, Is.EqualTo(seed == 0
                    ? Game.Contracts.ProgressionEffectKind.Beneficial : Game.Contracts.ProgressionEffectKind.Harmful));
                Park(body, dealer);
                view.TryVisit();
                yield return ClearPreviewRoom(map, body, 2);
                Assert.That(city.Snapshot.Run.ActiveBottleEffects, Is.Empty);
                map.Leave();
                yield return Until(() => boot.Coordinator.Phase == RunPhase.Home);
            }
        }

        [UnityTest]
        public IEnumerator Stage6City_TutorialCanBeSkippedAndReplayedFromHome()
        {
            string saves = CityTestDirectory();
            boot.Coordinator.SetStage5Runtime(new Stage5Runtime(saves));
            yield return StartCity(5);
            var map = Object.FindFirstObjectByType<StreetMapScreen>();
            Assert.That(GameObject.Find("City facades and street surface"), Is.Not.Null);
            Assert.That(GameObject.Find("Подсказка City").GetComponent<Text>().text, Does.Contain("WASD"));
            map.Pause();
            yield return null;
            Assert.That(FindPreviewButton("Пропустить"), Is.Null);
            map.Resume();
            yield return Until(() => FindPreviewButton("Пропустить") != null);
            FindPreviewButton("Дальше").onClick.Invoke();
            Assert.That(GameObject.Find("Подсказка City").GetComponent<Text>().text, Does.Contain("Space"));
            FindPreviewButton("Пропустить").onClick.Invoke();
            map.Leave();
            yield return Until(() => boot.Coordinator.Phase == RunPhase.Home);
            boot.Coordinator.SetStage5Runtime(new Stage5Runtime(saves));

            yield return StartCity(5);
            Assert.That(FindPreviewButton("Пропустить"), Is.Null);
            Object.FindFirstObjectByType<StreetMapScreen>().Leave();
            yield return Until(() => boot.Coordinator.Phase == RunPhase.Home);
            var home = Object.FindFirstObjectByType<HomeScreen>();
            home.PrimaryButton.onClick.Invoke();
            FindPreviewButton("Профиль City").onClick.Invoke();
            FindPreviewButton("Повторить обучение").onClick.Invoke();
            yield return StartCity(5);
            Assert.That(FindPreviewButton("Пропустить"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator Stage7City_TabAppliesMedkitAndCompletesBothMarketDeals()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var pump = new GameObject("Stage7 keyboard").AddComponent<MapTestInputPump>();
            Object.DontDestroyOnLoad(pump.gameObject);
            var update = InputSystem.settings.updateMode;
            var background = InputSystem.settings.backgroundBehavior;
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            try
            {
                boot.Coordinator.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
                yield return StartCity(11);
                var map = Object.FindFirstObjectByType<StreetMapScreen>();
                var body = map.Player.GetComponent<Rigidbody2D>();
                var room = StreetMapLayout.Rooms[1];
                var car = map.GetComponentsInChildren<BoxCollider2D>().Single(item => item.name == "Сгоревшая машина" &&
                    room.Bounds.Contains(Vector2Int.FloorToInt(item.transform.position)));
                var origin = (Vector2)car.transform.position;
                Park(body, origin + Vector2.right * Mathf.Sign(room.Center.x - origin.x) * 1.14f);
                Apply(map.Player.GetComponent<DamageReceiver>(), 60);
                map.TryExit();
                yield return Until(() => FindPreviewButton("Применить · Tab") != null);
                pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState(Key.Tab));
                yield return Until(() => map.Player.ReadSnapshot().Health == 80);
                yield return null;
                Assert.That(map.Player.ReadSnapshot().Health, Is.EqualTo(80));
                pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState());
                map.Leave();
                yield return Until(() => boot.Coordinator.Phase == RunPhase.Home);

                yield return StartVisualPreview("Гипермаркет · 2-1");
                map = Object.FindFirstObjectByType<StreetMapScreen>();
                body = map.Player.GetComponent<Rigidbody2D>();
                var preview = map.GetComponent<Stage5PreviewController>();
                var wall = Object.FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None).First(item => item.name.StartsWith("Wall_", StringComparison.Ordinal));
                Assert.That(wall.enabled && wall.GetComponent<SpriteRenderer>().forceRenderingOff, Is.True);
                for (int roomIndex = 0; roomIndex < 2; roomIndex++) yield return ClearPreviewRoom(map, body, roomIndex);
                foreach (var stop in new[]
                         {
                             (Stage5PreviewController.BrokerRoad, Game.Contracts.ProgressionNpcKind.WeaponDealer),
                             (Stage5PreviewController.DealerRoad, Game.Contracts.ProgressionNpcKind.BottleDealer)
                         })
                {
                    Park(body, stop.Item1);
                    pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState(Key.Tab));
                    yield return Until(() => preview.IsInside);
                    Vector2 exit = body.position;
                    pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState());
                    yield return null;
                    // Reach the customer side of the counter, outside the former narrow target.
                    Park(body, exit + new Vector2(1.2f, 1.8f));
                    pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState(Key.Tab));
                    yield return Until(() => FindPreviewButton("Согласиться · Tab") != null);
                    for (int i = 0; i < 3; i++) yield return null;
                    Assert.That(FindPreviewButton("Согласиться · Tab"), Is.Not.Null, "Held Tab must not also confirm the offer.");
                    pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState());
                    yield return null;
                    pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState(Key.Tab));
                    yield return Until(() => FindPreviewButton("Согласиться · Tab") == null);
                    pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState());
                    string reward = stop.Item2 == Game.Contracts.ProgressionNpcKind.WeaponDealer ? "Ускоренная подача" : "Колба Диллера";
                    yield return Until(() => GameObject.Find("Название находки")?.GetComponent<Text>().text == reward);
                    pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState(Key.Tab));
                    yield return Until(() => GameObject.Find("Название находки") == null);
                    pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState());
                    yield return null;
                    Park(body, exit);
                    pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState(Key.Tab));
                    yield return Until(() => !preview.IsInside);
                    pump.ApplyState = () => InputState.Change(keyboard, new KeyboardState());
                    yield return null;
                }
            }
            finally
            {
                Object.Destroy(pump.gameObject);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.updateMode = update;
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            }
        }

        [UnityTest]
        public IEnumerator Stage7City_FireDamageExpiresAndClearsOnDisable()
        {
            var target = new GameObject("Fire test target");
            target.SetActive(false);
            var damage = target.AddComponent<DamageReceiver>();
            damage.Configure(100, 0, .10f);
            target.SetActive(true);
            damage.ApplyDamage(new DamagePacket(-1, 4, DamageType.Fire));
            Assert.That(damage.Health, Is.EqualTo(96));
            yield return Until(() => damage.Health == 94);
            target.SetActive(false);
            target.SetActive(true);
            yield return new WaitForSeconds(.7f);
            Assert.That(damage.Health, Is.EqualTo(94));
            damage.ApplyDamage(new DamagePacket(-1, 1, DamageType.Fire));
            yield return Until(() => damage.Health == 87);
            yield return new WaitForSeconds(.7f);
            Assert.That(damage.Health, Is.EqualTo(87));
            Object.Destroy(target);
        }

        [UnityTest]
        public IEnumerator Stage7City_AllFifteenSegmentsKeepResourcesAndOnlyRoofCompletesTheRegion()
        {
            string directory = CityTestDirectory();
            boot.Coordinator.SetStage5Runtime(new Stage5Runtime(directory));
            var home = Object.FindFirstObjectByType<HomeScreen>();
            home.FixedSeedInput.text = "5";
            Button FindDepartureButton(string label) => home.GetComponentsInChildren<Button>()
                .Single(button => button.GetComponentInChildren<Text>()?.text == label);
            FindDepartureButton("Убежище и выезд").onClick.Invoke();
            FindDepartureButton("Через дверь в CITY").onClick.Invoke();
            Assert.That(boot.Coordinator.Phase, Is.EqualTo(RunPhase.Home));
            FindDepartureButton("Дальше").onClick.Invoke();
            Assert.That(boot.Coordinator.Phase, Is.EqualTo(RunPhase.Home));
            FindDepartureButton("Выйти на улицу").onClick.Invoke();
            var coordinator = boot.Coordinator;
            yield return Until(() => coordinator.Phase == RunPhase.InArena, coordinator.Error);
            string runId = coordinator.RunId;
            int lastBalance = 0;
            string priorLayout = null;
            for (int segment = 0; segment < 15; segment++)
            {
                yield return Until(() => coordinator.Phase == RunPhase.InArena &&
                    coordinator.CitySegmentIndex == segment, coordinator.Error);
                var screen = Object.FindFirstObjectByType<StreetMapScreen>();
                var body = screen.Player.GetComponent<Rigidbody2D>();
                var progression = coordinator.Stage5.Session.Snapshot;
                Assert.That(coordinator.RunId, Is.EqualTo(runId));
                Assert.That(progression.Run.StageId, Is.EqualTo(CityRegionRoute.IdAt(segment)));
                Assert.That(progression.Profile.CompletedRegionIds, Is.Empty);
                Assert.That(progression.Profile.ConfirmedCrystals, Is.EqualTo(lastBalance));
                Assert.That(screen.Layout.Id, Is.Not.EqualTo(priorLayout), $"segment {segment}");
                priorLayout = screen.Layout.Id;
                var reachable = StreetMapCatalog.Reachable(.45f, screen.RoomContours);
                foreach (var room in screen.MapRooms)
                    Assert.That(reachable.Contains(Vector2Int.FloorToInt(room.Center)), Is.True, $"{segment}/{room.Id}");
                var props = screen.GetComponentsInChildren<Transform>();
                Assert.That(props.Any(prop => prop.name.StartsWith("Ящик · ", StringComparison.Ordinal)), Is.False);
                var police = props.Where(prop => prop.name == "Тело полицейского с патронами").ToArray();
                Assert.That(police.Length, Is.EqualTo(segment is 5 or 10 ? 1 : 0));
                if (police.Length == 1)
                {
                    var cell = Vector2Int.FloorToInt(police[0].position);
                    Assert.That(screen.MapRooms[1].Bounds.Contains(cell) && reachable.Contains(cell), Is.True);
                }
                if (segment == 0) Apply(screen.Player.GetComponent<DamageReceiver>(), 58);
                else Assert.That(screen.Player.ReadSnapshot().Health, Is.EqualTo(72));
                if (segment is 5 or 10)
                {
                    if (segment == 10)
                    {
                        int prior = screen.Player.ReadSnapshot().ReserveAmmo;
                        Park(body, police[0].position);
                        screen.TryExit();
                        Assert.That(screen.Player.ReadSnapshot().ReserveAmmo, Is.EqualTo(prior));
                        Assert.That(GameObject.Find("Патроны · 5,56 мм"), Is.Not.Null);
                    }
                    Park(body, screen.MapRooms[0].Center + new Vector2(-3.4f, -1.3f));
                    screen.TryExit();
                    int pack = segment == 5 ? 18 : 6;
                    Assert.That(screen.Player.ReadSnapshot().MagazineCapacity, Is.EqualTo(pack));
                    int reserve = screen.Player.ReadSnapshot().ReserveAmmo;
                    Park(body, police[0].position);
                    screen.TryExit();
                    Assert.That(screen.Player.ReadSnapshot().ReserveAmmo, Is.EqualTo(reserve + pack));
                    screen.TryExit();
                    Assert.That(screen.Player.ReadSnapshot().ReserveAmmo, Is.EqualTo(reserve + pack));
                    Assert.That(police[0].gameObject.activeSelf, Is.True);
                    Assert.That(GameObject.Find("Контур тела полицейского"), Is.Null);
                }
                if (segment > 5 && segment < 10)
                    Assert.That(screen.Player.ReadSnapshot().MagazineCapacity, Is.EqualTo(18));
                if (segment > 10) Assert.That(screen.Player.ReadSnapshot().MagazineCapacity, Is.EqualTo(6));

                foreach (var room in coordinator.FullCityRoute.MapAt(segment).Rooms)
                foreach (var point in room.Points)
                    Assert.That(Physics2D.OverlapCircle(new Vector2(room.CenterX + point.X, room.CenterY + point.Y),
                        point.ClearanceRadius, LayerMask.GetMask("World")), Is.Null, $"{segment}/{point.PointId}");
                for (int room = 0; room < 3; room++)
                    yield return ClearPreviewRoom(screen, body, room);
                bool bossRoom = CityRegionRoute.IsBoss(segment);
                if (segment % 5 is 0 or 1 or 3)
                    yield return ClearPreviewRoom(screen, body, 3);
                else
                {
                    Park(body, screen.MapRooms[4].Center);
                    yield return Until(() => screen.Rooms[3].State.AliveCount == (bossRoom ? 1 : 3));
                    if (bossRoom) Assert.That(Object.FindFirstObjectByType<CityHeavyBoss>(), Is.Not.Null);
                    foreach (var enemy in Object.FindObjectsByType<EliteEnemy>(FindObjectsSortMode.None)) Kill(enemy);
                }
                yield return Until(() => screen.Portal.IsOpen);
                lastBalance = coordinator.Stage5.Session.Snapshot.Profile.ConfirmedCrystals;
                Park(body, screen.Portal.transform.position);
                screen.TryExit();
            }
            yield return Until(() => coordinator.Phase == RunPhase.Home, coordinator.Error);
            Assert.That(coordinator.LastOutcome, Is.EqualTo(RunOutcome.Victory));
            coordinator.SetStage5Runtime(new Stage5Runtime(directory));
            Assert.That(coordinator.Stage5.Session.Snapshot.Profile.CompletedRegionIds, Is.EqualTo(new[] { "city" }));
            Assert.That(coordinator.Stage5.Session.Snapshot.Profile.ConfirmedCrystals, Is.EqualTo(lastBalance));
        }

        [UnityTest]
        public IEnumerator CityVisualPreview_StreetEndsAfterThreeSegmentsWithoutWritingHomeProfile()
        {
            string profile = CityTestDirectory();
            var run = boot.Coordinator;
            run.SetStage5Runtime(new Stage5Runtime(profile));
            yield return StartVisualPreview("Улица · 1-1 → 1-3");
            for (int segment = 0; segment < 3; ++segment)
            {
                yield return Until(() => run.Phase == RunPhase.InArena && run.CitySegmentIndex == segment, run.Error);
                var map = Object.FindFirstObjectByType<StreetMapScreen>();
                if (segment == 1) Assert.That(GameObject.Find("Зебра"), Is.Not.Null);
                if (segment == 2) Assert.That(GameObject.Find("Газон двора"), Is.Not.Null);
                yield return ClearVisualSegment(map);
                Park(map.Player.GetComponent<Rigidbody2D>(), map.Portal.transform.position);
                map.TryExit();
            }
            yield return Until(() => run.Phase == RunPhase.Home, run.Error);
            Assert.That(run.LastOutcome, Is.EqualTo(RunOutcome.Victory));
            Assert.That(run.CitySegmentId, Is.EqualTo("1-3"));
            Assert.That(run.Stage5.Session.Snapshot.Profile.Revision, Is.Zero);
        }

        [UnityTest]
        public IEnumerator CityVisualPreview_MarketCheckoutIsOneUseAndOfficeLiftOpensRoof()
        {
            var run = boot.Coordinator;
            run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            yield return StartVisualPreview("Гипермаркет · 2-1");
            Assert.That(run.CitySegmentId, Is.EqualTo("2-1"));
            Assert.That(Object.FindObjectsByType<TraderIdle>(FindObjectsSortMode.None)
                .Any(npc=>npc.name=="Диллер" && npc.GetComponent<SpriteRenderer>().sprite==CityFigure.Draw(-4,0,0)),Is.True);
            Assert.AreEqual("ХОЛОДИЛЬНАЯ КАМЕРА",GameObject.Find("ХОЛОДИЛЬНАЯ КАМЕРА · подпись").GetComponent<TextMesh>().text);
            Assert.That(GameObject.Find("Подсобная · подпись"), Is.Null);
            Assert.That(GameObject.Find("Entry"), Is.Not.Null);
            Assert.That(GameObject.Find("Тело водителя погрузчика"), Is.Not.Null);
            Assert.That(GameObject.Find("Тело полицейского"), Is.Not.Null);
            var map = Object.FindFirstObjectByType<StreetMapScreen>();
            var player = map.Player.GetComponent<Rigidbody2D>();
            var controller = map.GetComponent<Stage5PreviewController>();
            Assert.That(GameObject.Find("Обводка кассы"), Is.Null);
            yield return ClearPreviewRoom(map, player, 0);
            var checkout = GameObject.Find("Обводка кассы");
            Assert.That(checkout, Is.Not.Null);
            Park(player, checkout.transform.position);
            yield return null;
            int before = controller.Coins;
            map.TryExit();
            map.TryExit();
            Assert.That(controller.Coins, Is.EqualTo(before + 2));
            Assert.That(checkout.activeSelf, Is.False);
            map.Leave();
            yield return Until(() => run.Phase == RunPhase.Home);

            yield return StartVisualPreview("Офис и лифт · 3-4 → 3-5");
            Assert.That(run.CitySegmentId, Is.EqualTo("3-4"));
            Assert.That(GameObject.Find("Weights"), Is.Not.Null);
            Assert.That(GameObject.Find("Microwave"), Is.Not.Null);
            Assert.That(GameObject.Find("Перегородка"), Is.Not.Null);
            map = Object.FindFirstObjectByType<StreetMapScreen>();
            yield return ClearVisualSegment(map);
            Assert.That(GameObject.Find("Двери лифта"), Is.Not.Null);
            Park(map.Player.GetComponent<Rigidbody2D>(), map.Portal.transform.position);
            map.TryExit();
            yield return Until(() => run.Phase == RunPhase.InArena && run.CitySegmentId == "3-5", run.Error);
            Assert.That(run.Stage5.Session.Snapshot.Profile.Revision, Is.Zero);
        }

        [UnityTest]
        public IEnumerator CityVisualPreview_IncompatibleCorpseAmmoWaitsOnGroundAndPacksOnSecondSearch()
        {
            yield return StartVisualPreview("Гипермаркет · 2-1");
            var map = Object.FindFirstObjectByType<StreetMapScreen>();
            var body = map.Player.GetComponent<Rigidbody2D>();
            int packedOnSwap = map.Player.ReadSnapshot().ReserveAmmo;
            Park(body, StreetMapLayout.Entry + new Vector2(-3.4f, -1.3f));
            map.TryExit();
            Assert.That(map.Player.ReadSnapshot().MagazineCapacity, Is.EqualTo(18));
            ShootingEnemy carrier = null;
            for (int room = 0; room < 3 && carrier == null; room++)
            {
                Park(body, StreetMapLayout.Rooms[room + 1].Center);
                var encounter = map.Rooms[room];
                yield return Until(() => encounter.State.AliveCount == encounter.State.Plan.Waves[0].Spawns.Count);
                carrier = Object.FindObjectsByType<ShootingEnemy>(FindObjectsSortMode.None)
                    .FirstOrDefault(enemy => !enemy.IsDead && CityEconomy.RollLoot(0, enemy.name, EnemyTypes.Shooter).Ammo > 0);
                if (carrier == null) yield return ClearPreviewRoom(map, body, room);
            }
            Assert.That(carrier, Is.Not.Null);
            Park(body, carrier.transform.position);
            Kill(carrier);
            var before = map.Player.ReadSnapshot().ReserveAmmo;
            map.TryExit();
            var ground = GameObject.Find("Патроны · 9 мм");
            Assert.That(ground, Is.Not.Null);
            Assert.That(map.Player.ReadSnapshot().ReserveAmmo, Is.EqualTo(before));

            Park(body, ground.transform.position);
            map.TryExit();
            Assert.That(ground.activeSelf, Is.False);
            Assert.That(map.Player.ReadSnapshot().ReserveAmmo, Is.EqualTo(before));
            FindPreviewButton("Рюкзак · B · 0").onClick.Invoke();
            yield return Until(() => GameObject.Find("Патроны в рюкзаке")?.GetComponent<Text>().text.Contains($"9 мм: {packedOnSwap + 8}") == true);
            Assert.That(FindPreviewButton("Патроны в резерв · E").interactable, Is.False);
        }

        [UnityTest]
        public IEnumerator CityVisualPreview_MeleeGoesAroundARealMarketShelf()
        {
            yield return StartVisualPreview("Гипермаркет · 2-1");
            var map = Object.FindFirstObjectByType<StreetMapScreen>();
            var playerBody = map.Player.GetComponent<Rigidbody2D>();
            var layout = StreetMapLayout.Rooms[1];
            Park(playerBody, layout.Center);
            yield return Until(() => map.Rooms[0].State.AliveCount == map.Rooms[0].State.Plan.Waves[0].Spawns.Count);
            var zombie = Object.FindObjectsByType<SandboxEnemy>(FindObjectsSortMode.None).First(enemy => !enemy.IsDead);
            foreach (var actor in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (actor != zombie && actor is IEnemyTarget enemy && !enemy.IsDead) Kill(actor);
            var shelf = map.GetComponentsInChildren<BoxCollider2D>().First(item => item.name == "Стеллаж с продуктами" &&
                layout.Bounds.Contains(Vector2Int.FloorToInt(item.transform.position)));
            var origin = (Vector2)shelf.bounds.center;
            var zombieBody = zombie.GetComponent<Rigidbody2D>();
            Park(zombieBody, origin + Vector2.left * 2.1f);
            Park(playerBody, origin + new Vector2(-2.1f, 2.2f));
            var perception = zombie.GetComponent<EnemyPerception>();
            yield return Until(() => perception.HasTarget);
            Park(zombieBody, origin + Vector2.left * 2.1f);
            Park(playerBody, origin + Vector2.right * 2.1f);
            Assert.That(Physics2D.Linecast(zombieBody.position, playerBody.position, LayerMask.GetMask("World")).collider, Is.SameAs(shelf));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(perception.HasLineOfSight, Is.False);
            Assert.That(perception.PursuitPosition.x, Is.LessThan(origin.x));
            perception.Hear(map.Player.GetComponent<WeaponController>(),playerBody.position);
            Assert.That(perception.PursuitPosition,Is.EqualTo(playerBody.position));
            yield return Until(() => zombieBody.position.x > origin.x + .75f, "Melee stayed on the wrong side of the shelf.");
        }

        [UnityTest]
        public IEnumerator CityArmory_SwapBackRestoresMagazineAndKeepsReserveInBackpackAndOnGround()
        {
            var run = boot.Coordinator;
            yield return StartVisualPreview("Гипермаркет · 2-1");
            var map = Object.FindFirstObjectByType<StreetMapScreen>();
            var hero = map.Player;
            var weapon = hero.GetComponent<WeaponController>();
            weapon.State.RestoreForEncounter(3, 40, 60, true);

            var gunSpot = StreetMapLayout.Entry + new Vector2(-3.4f, -1.3f);
            Park(hero.GetComponent<Rigidbody2D>(), gunSpot);
            map.TryExit();
            Assert.That(run.CityWeapon, Is.EqualTo(CityFirearm.SubmachineGun));
            Assert.That(weapon.State.IsMelee, Is.True);
            Assert.That(weapon.State.Stamina, Is.EqualTo(60));

            var overflow = GameObject.Find("Патроны · 9 мм");
            Assert.That(overflow, Is.Not.Null);
            map.TryExit();
            Assert.That(run.CityWeapon, Is.EqualTo(CityFirearm.Pistol));
            Assert.That(weapon.State.Magazine, Is.EqualTo(3));
            Assert.That(weapon.State.ReserveAmmo, Is.Zero);
            yield return Until(() => FindPreviewButton("Рюкзак · B · 0") != null);
            FindPreviewButton("Рюкзак · B · 0").onClick.Invoke();
            yield return Until(() => FindPreviewButton("Патроны в резерв · E")?.interactable == true);
            FindPreviewButton("Патроны в резерв · E").onClick.Invoke();
            Assert.That(weapon.State.ReserveAmmo, Is.EqualTo(32));
            FindPreviewButton("Рюкзак · B · 0").onClick.Invoke();
            Park(hero.GetComponent<Rigidbody2D>(), overflow.transform.position);
            map.TryExit();
            Assert.That(weapon.State.ReserveAmmo, Is.EqualTo(40));
            Assert.That(overflow.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator Sewer_CancelKeepsRoofEquipmentAndBothSlotsTransferToSewer()
        {
            var run = boot.Coordinator;
            run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            yield return StartVisualPreview("Крыша и канализация · 3-5 → 4-5");
            var roof = Object.FindFirstObjectByType<StreetMapScreen>();
            yield return ClearVisualSegment(roof);
            var roofWeapon = roof.Player.GetComponent<WeaponController>().State;
            roofWeapon.RestoreForEncounter(3, 7, 70, false);
            var before = roof.Player.ReadSnapshot();
            OpenSewerHatch(roof);
            FindPreviewButton("Остаться на крыше").onClick.Invoke();
            Assert.That(roof.Player.ReadSnapshot(), Is.EqualTo(before));
            Assert.That(Time.timeScale, Is.EqualTo(1));
            OpenSewerHatch(roof);
            FindPreviewButton("Спуститься").onClick.Invoke();
            yield return Until(() => run.Phase == RunPhase.InArena && run.CitySegmentId == "4-1");
            var map = Object.FindFirstObjectByType<StreetMapScreen>();
            var hero = map.Player;
            var state = hero.ReadSnapshot();
            Assert.That(state.Armor, Is.Zero);
            Assert.That(state.Health, Is.EqualTo(before.Health));
            Assert.That(state.IsMelee, Is.False);
            Assert.That(state.Magazine, Is.EqualTo(before.Magazine));
            Assert.That(state.ReserveAmmo, Is.EqualTo(before.ReserveAmmo));
            Assert.That(GameObject.Find("Свет факела"), Is.Not.Null);
            var weapon = hero.GetComponent<WeaponController>().State;
            weapon.RestoreForEncounter(0, 0, 100, false);
            var commands = SetSewerTestInput(hero);
            commands.Switch = true;
            yield return null;
            commands.Switch = false;
            Assert.That(weapon.IsMelee, Is.True);
            commands.Attack = true;
            yield return Until(() => weapon.Stamina < 100);
            Apply(hero.GetComponent<DamageReceiver>(), 999);
            yield return Until(() => run.Phase == RunPhase.Home);
            Assert.That(run.LastOutcome, Is.EqualTo(RunOutcome.Defeat));
            Assert.That(run.Stage5.Session.Snapshot.Profile.CompletedRegionIds, Is.Empty, "The practice profile is isolated.");
        }

        [UnityTest]
        public IEnumerator Sewer_CityVictorySurvivesDefeatAndRewardsPersistAcrossRealAttempts()
        {
            var run = boot.Coordinator;
            string directory = CityTestDirectory();
            run.SetStage5Runtime(new Stage5Runtime(directory));
            const string blueprint = "blueprint-sealed-mechanism";
            for (int attempt = 0; attempt < 3; attempt++)
            {
                var home = Object.FindFirstObjectByType<HomeScreen>();
                if (home.IsShowingResult) home.PrimaryButton.onClick.Invoke();
                home.FixedSeedInput.text = "5";
                home.FullCityButton.onClick.Invoke();
                for (int segment = 0; segment < 15; segment++)
                {
                    int expected = segment;
                    yield return Until(() => run.Phase == RunPhase.InArena && !run.IsInSewer && run.CitySegmentIndex == expected);
                    var map = Object.FindFirstObjectByType<StreetMapScreen>();
                    yield return ClearSewerTestSegment(map);
                    if (segment == 14)
                    {
                        OpenSewerHatch(map);
                        FindPreviewButton("Спуститься").onClick.Invoke();
                    }
                    else UsePortal(map);
                }
                yield return Until(() => run.Phase == RunPhase.InArena && run.CitySegmentId == "4-1");
                Assert.That(run.Stage5.Session.Snapshot.Profile.CompletedRegionIds, Does.Contain("city"));
                int before = run.Stage5.Session.Snapshot.Profile.ConfirmedCrystals;
                if (attempt == 0)
                {
                    var hero = Object.FindFirstObjectByType<StreetMapScreen>().Player;
                    Apply(hero.GetComponent<DamageReceiver>(), 999);
                    yield return Until(() => run.Phase == RunPhase.Home);
                    Assert.That(run.LastOutcome, Is.EqualTo(RunOutcome.Defeat));
                }
                else
                {
                    for (int segment = 0; segment < SewerStage.SegmentCount; segment++)
                    {
                        string expected = $"4-{segment + 1}";
                        yield return Until(() => run.Phase == RunPhase.InArena && run.CitySegmentId == expected);
                        var map = Object.FindFirstObjectByType<StreetMapScreen>();
                        var reachable = StreetMapCatalog.Reachable(.45f);
                        Assert.That(StreetMapLayout.Rooms.All(room => reachable.Contains(Vector2Int.FloorToInt(room.Center))), Is.True);
                        if (segment == 0 && attempt == 1) yield return VerifyTorchAttack(map);
                        yield return ClearSewerTestSegment(map, verifyBoss: segment == 4 && attempt == 1);
                        UsePortal(map);
                        map.TryExit();
                    }
                    yield return Until(() => run.Phase == RunPhase.Home);
                    Assert.That(run.LastOutcome, Is.EqualTo(RunOutcome.Victory));
                }
                run.SetStage5Runtime(new Stage5Runtime(directory));
                var profile = run.Stage5.Session.Snapshot.Profile;
                Assert.That(profile.CompletedRegionIds, Does.Contain("city"));
                Assert.That(profile.UnlockedIds.Count(id => id == blueprint), Is.EqualTo(attempt == 0 ? 0 : 1));
                Assert.That(profile.ConfirmedCrystals, Is.EqualTo(before + (attempt == 2 ? 150 : 0)));
            }
        }

        private static IEnumerator VerifyTorchAttack(StreetMapScreen map)
        {
            var hero = map.Player;
            var body = hero.GetComponent<Rigidbody2D>();
            var weapon = hero.GetComponent<WeaponController>().State;
            weapon.RestoreForEncounter(0, 0, 0, false);
            var commands = SetSewerTestInput(hero);
            Park(body, StreetMapLayout.Rooms[1].Center);
            yield return Until(() => map.Rooms[0].State.AliveCount > 0);
            var enemy = Object.FindObjectsByType<SandboxEnemy>(FindObjectsSortMode.None).First(actor => !actor.IsDead);
            var target = enemy.GetComponent<DamageReceiver>();
            float before = target.Health;
            Park(body, StreetMapLayout.Rooms[1].Center);
            Park(enemy.GetComponent<Rigidbody2D>(), body.position + Vector2.right * .95f);
            commands.Attack = true;
            yield return Until(() => target.Health < before, "An empty gun must allow a torch hit.");
            Assert.That(weapon.IsMelee, Is.False);
            Assert.That(weapon.Magazine + weapon.ReserveAmmo, Is.Zero);
            commands.Attack = commands.Switch = false;
        }

        private static MapTestCommands SetSewerTestInput(PlayerCombatFacade hero)
        {
            var motor = hero.GetComponent<ActorMotor2D>();
            motor.enabled = false;
            var commands = hero.gameObject.AddComponent<MapTestCommands>();
            motor.Configure(commands);
            motor.enabled = true;
            return commands;
        }

        private static IEnumerator ClearSewerTestSegment(StreetMapScreen map, bool verifyBoss = false)
        {
            var body = map.Player.GetComponent<Rigidbody2D>();
            for (int index = 0; index < map.Rooms.Length; index++)
            {
                var room = map.Rooms[index];
                Park(body, StreetMapLayout.Rooms[index + 1].Center);
                yield return Until(() => room.State.AliveCount == room.State.Plan.Waves[0].Spawns.Count);
                if (verifyBoss && index == 3)
                {
                    var boss = Object.FindFirstObjectByType<CityHeavyBoss>();
                    Assert.That(boss, Is.Not.Null);
                    var damage = boss.GetComponent<DamageReceiver>();
                    Assert.That(damage.Health, Is.EqualTo(600));
                    yield return Until(() => boss.Pools > 0);
                    Apply(damage, 200);
                    yield return Until(() => boss.Stage == 2 && boss.VineCount == 5);
                    Apply(damage, 200);
                    Assert.That(boss.Pending,Is.EqualTo(1));
                }
                foreach (var actor in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                    if (actor is IEnemyTarget enemy && !enemy.IsDead) Kill(actor);
            }
            yield return Until(() => map.Portal.IsOpen);
        }

        private static void UsePortal(StreetMapScreen map)
        {
            Park(map.Player.GetComponent<Rigidbody2D>(), map.Portal.transform.position);
            map.TryExit();
        }

        private static void OpenSewerHatch(StreetMapScreen map)
        {
            var hatch = GameObject.Find("Люк канализации");
            Assert.That(hatch, Is.Not.Null);
            Assert.That(Vector2.Distance(hatch.transform.position, map.Portal.transform.position), Is.GreaterThanOrEqualTo(3.19f));
            Park(map.Player.GetComponent<Rigidbody2D>(), hatch.transform.position);
            map.TryExit();
        }

        [UnityTest]
        public IEnumerator CityBalance_SameSeedOrdinaryAndMixed()
        {
            var run = boot.Coordinator;
            const int seed=0;
            var plan=new EncounterPlanner().Generate(new EncounterRequest(seed,1,1,StreetMapCatalog.Create())).Plan;
            for (int mixed=0;mixed<=1;mixed++)
            {
                run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
                run.StartRun(RunRequest.Stage5City(plan,true,useCityLayoutVariants:true));
                yield return Until(()=>run.Phase==RunPhase.InArena);
                var screen=Object.FindFirstObjectByType<StreetMapScreen>();
                var hero=screen.Player;
                var input=SetSewerTestInput(hero);
                var room=screen.Rooms[0];
                var before=hero.ReadSnapshot();
                Assert.IsTrue(room.State.Plan.Waves[0].Spawns.Any(s=>s.EnemyTypeId==EnemyTypes.SlimeGrenadier));
                Park(hero.GetComponent<Rigidbody2D>(),screen.MapRooms[1].Center);
                yield return Until(()=>room.State.AliveCount==room.State.Plan.Waves[0].Spawns.Count);
                var elite=Object.FindFirstObjectByType<SlimeGrenadier>();
                Assert.NotNull(elite);
                Assert.NotNull(elite.GetComponent<CityEliteView>());
                if (mixed==0) Kill(elite);
                input.Attack=true;
                Time.timeScale=3;
                yield return new WaitForSeconds(3);
                Time.timeScale=1;
                input.Attack=false;
                var after=hero.ReadSnapshot();
                int used=before.Magazine+before.ReserveAmmo-after.Magazine-after.ReserveAmmo;
                Assert.That(used,Is.Positive);
                Debug.Log($"CITY paired seed={seed} mixed={mixed} segment=1-1 room=combat_a seconds=3 spent={used} " +
                    $"lost={before.Health+before.Armor-after.Health-after.Armor} healing=0 summons={room.SlimeCount} remaining={room.State.AliveCount}");
                screen.Leave();
                yield return Until(()=>run.Phase==RunPhase.Home);
            }
        }

        [UnityTest]
        public IEnumerator CityArt_FourDirectionsAndThreePickupsKeepPhysicalBounds()
        {
            var run=boot.Coordinator;
            run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            yield return StartVisualPreview("Улица · 1-1 → 1-3",17);
            var map=Object.FindFirstObjectByType<StreetMapScreen>();
            yield return null;
            Assert.IsTrue(map.Player.GetComponent<SpriteRenderer>().forceRenderingOff);
            var body=map.Player.transform.Find("CITY Body");
            Assert.IsNotNull(body);
            Assert.AreEqual(Vector3.one*1.25f,body.localScale);
            Assert.NotNull(map.Player.transform.Find("CITY Shadow"));
            Assert.IsNull(body.GetComponent<Collider2D>());
            Assert.IsTrue(map.GetComponentsInChildren<SandboxEnemy>(true).Any(z=>z.GetComponent<CityCombatFigure>()!=null));
            var board=new GameObject("CITY art review");
            board.transform.SetParent(map.transform);
            Vector2 origin=new Vector2(-110,-130);
            int column=0;
            foreach(var dir in new[]{Vector2.down,Vector2.left,Vector2.up,Vector2.right})
            {
                for(int zone=-1;zone<=0;zone++)
                {
                    var image=new GameObject("Pose").AddComponent<SpriteRenderer>();
                    image.transform.SetParent(board.transform);
                    image.transform.position=origin+new Vector2((column-1.5f)*1.6f,.2f-zone*1.7f);
                    image.flipX=dir.x<0;
                    image.sprite=CityFigure.Draw(zone,CityFigure.Face(dir),0);
                    Assert.AreEqual(FilterMode.Point,image.sprite.texture.filterMode);
                    Assert.AreNotSame(image.sprite,CityFigure.Draw(zone,CityFigure.Face(dir),1,1));
                }
                column++;
            }
            foreach(PickupKind kind in Enum.GetValues(typeof(PickupKind)))
            {
                var pickup=new GameObject(kind.ToString(),typeof(SpriteRenderer),typeof(BoxCollider2D)).AddComponent<RoomPickup>();
                pickup.transform.SetParent(board.transform);
                pickup.transform.position=origin+new Vector2(((int)kind-2)*1.65f,-1.55f);
                var hitbox=pickup.GetComponent<BoxCollider2D>();
                var initial=hitbox.bounds;
                pickup.Configure(kind,5);
                pickup.Initialize("art","board");
                yield return null;
                Assert.AreEqual(initial,hitbox.bounds);
                Assert.AreEqual(kind.ToString(),pickup.transform.GetChild(0).GetComponent<SpriteRenderer>().sprite.name);
            }
            foreach(var id in new[]{"Coins","Crystal"})
            {
                var currency=new GameObject(id).AddComponent<SpriteRenderer>();
                currency.transform.SetParent(board.transform);
                currency.transform.position=origin+new Vector2(id=="Coins"?1.65f:3.3f,-1.55f);
                currency.sprite=CityIcons.Get(id);
            }
            CaptureCity(origin,"figures",3);
            map.Leave();
            yield return Until(()=>run.Phase==RunPhase.Home);
        }

        [UnityTest]
        public IEnumerator CitySamples_FourDistrictsAndSixInteriors([Values(0,17,42)] int seed)
        {
            var run = boot.Coordinator;
            run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            string[] labels = {"Улица · 1-1 → 1-3","Гипермаркет · 2-1","Офис и лифт · 3-4 → 3-5","Крыша и канализация · 3-5 → 4-5"};
            for (int district=0;district<4;district++)
            {
                yield return StartVisualPreview(labels[district],seed);
                var map=Object.FindFirstObjectByType<StreetMapScreen>();
                if (district==3)
                {
                    yield return ClearVisualSegment(map);
                    OpenSewerHatch(map);
                    FindPreviewButton("Спуститься").onClick.Invoke();
                    yield return Until(()=>run.Phase==RunPhase.InArena && run.CitySegmentId=="4-1");
                    map=Object.FindFirstObjectByType<StreetMapScreen>();
                    yield return ClearSewerTestSegment(map);
                    UsePortal(map);
                    yield return Until(()=>run.Phase==RunPhase.InArena && run.CitySegmentId=="4-2");
                    map=Object.FindFirstObjectByType<StreetMapScreen>();
                }
                yield return null;
                var center=map.MapRooms[1].Center;
                var props=map.GetComponentsInChildren<CityProp>().Where(p=>Vector2.Distance(p.transform.position,center)<10).ToArray();
                Assert.That(props.Length,Is.GreaterThanOrEqualTo(6),labels[district]);
                foreach(var obstacle in props.Where(item=>item.GetComponent<BoxCollider2D>()!=null))
                {
                    var collider=obstacle.GetComponent<BoxCollider2D>();
                    var sprite=obstacle.GetComponent<SpriteRenderer>();
                    Assert.Less(Vector2.Distance(collider.bounds.size,sprite.bounds.size),.02f,obstacle.name);
                    Assert.IsTrue(map.MapRooms[1].Bounds.Contains(Vector2Int.FloorToInt(obstacle.transform.position)));
                }
                var paths=StreetMapCatalog.Reachable(.46f,map.RoomContours);
                foreach(var room in map.MapRooms)
                    Assert.That(paths.Contains(Vector2Int.FloorToInt(room.Center)),Is.True,"unreachable "+room.Id+" "+district);
                Debug.Log($"CITY sample {run.CitySegmentId} seed={seed} reachable={paths.Count} props={props.Length}");
                var body=map.Player.GetComponent<Rigidbody2D>();
                var cover=props.First(p=>p.GetComponentInParent<BoxCollider2D>()!=null);
                var bounds=cover.GetComponent<SpriteRenderer>().bounds;
                for (int side=-1;side<=1;side+=2)
                {
                    Park(body,(Vector2)bounds.center+Vector2.up*side*(bounds.extents.y+.43f));
                    yield return null;
                    yield return null;
                    CaptureCity(center,seed+"-district-"+district+"-"+side,8.5f);
                }
                if (district<3)
                {
                    var view=map.GetComponent<Stage5PreviewController>();
                    for(int i=0;i<2;i++)
                    {
                        Vector2 interior=new Vector2(220+20*i,-64);
                        view.AddStop(i==0?PreviewNpc.Broker:PreviewNpc.Dealer,"sample"+i,interior+Vector2.right*40,interior,3);
                        Physics2D.SyncTransforms();
                        Assert.IsFalse(Physics2D.CircleCast(interior+Vector2.down*4,.46f,Vector2.up,4,LayerMask.GetMask("World")));
                        CaptureCity(interior,seed+"-npc-"+district+"-"+i,5.6f);
                    }
                }
                map.Leave();
                yield return Until(()=>run.Phase==RunPhase.Home);
            }
        }

        [UnityTest]
        public IEnumerator CityArsenal_ModulePersistsAndSwitchesWithoutDoubleCharge()
        {
            string folder=CityTestDirectory();
            Assert.AreEqual(SaveWriteStatus.Saved,new JsonSaveRepository(folder).TryCommit(0,
                new ProfileData{revision=1,confirmedCrystals=100}));
            var runtime=new Stage5Runtime(folder);
            Assert.AreEqual(ProgressionFailure.None,runtime.Buy("mod-Toxic").Failure);
            runtime=new Stage5Runtime(folder);
            Assert.AreEqual(CityModule.Toxic,runtime.Session.SelectedModule);
            Assert.AreEqual(40,runtime.Session.Snapshot.Profile.ConfirmedCrystals);
            Assert.AreEqual(ProgressionFailure.UnknownTarget,runtime.Session.SelectModule(CityModule.Fire).Failure);
            Assert.AreEqual(ProgressionFailure.None,runtime.Session.SelectModule(CityModule.Standard).Failure);
            Assert.AreEqual(CityModule.Standard,new Stage5Runtime(folder).Session.SelectedModule);
            Assert.AreEqual(ProgressionFailure.None,runtime.Session.SelectModule(CityModule.Toxic).Failure);
            Assert.AreEqual(40,runtime.Session.Snapshot.Profile.ConfirmedCrystals);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CityArsenal_TrainingSwapsComboHammerPelletsAndRelease()
        {
            var run=boot.Coordinator;
            yield return StartVisualPreview("Арсенал и прыгун");
            var map=Object.FindFirstObjectByType<StreetMapScreen>();
            var hero=map.Player;
            var input=SetSewerTestInput(hero);
            var body=hero.GetComponent<Rigidbody2D>();
            var w=hero.GetComponent<WeaponController>();
            var entry=map.MapRooms[0].Center;
            CaptureCity(entry,"arsenal",3.2f);
            void Take(float x,float y=1)
            {
                Park(body,entry+new Vector2(x,y));
                map.TryExit();
            }
            Take(-3);
            Assert.AreEqual(CityBlade.Katana,w.Blade);
            Take(-3);
            Assert.AreEqual(CityBlade.Knife,w.Blade);
            Take(-3);
            input.Switch=true;
            yield return null;
            input.Switch=false;
            int swings=0;
            w.Struck+=()=>swings++;
            input.Attack=true;
            yield return Until(()=>swings==3);
            input.Attack=false;
            Assert.AreEqual(3,w.Combo);
            CaptureCity(body.position+Vector2.up*.25f,"katana",1.65f,640);
            Assert.LessOrEqual(w.State.Stamina,47);
            yield return new WaitForSeconds(.51f);
            Take(-1.5f);
            Assert.AreEqual(CityBlade.Hammer,w.Blade);
            input.Attack=true;
            yield return null;
            input.Attack=false;
            Assert.Greater(w.Windup,0);
            CaptureCity(body.position+Vector2.up*.25f,"hammer",1.65f,640);
            Assert.AreEqual(3,swings);
            yield return Until(()=>swings==4);
            Take(0);
            Assert.AreEqual(CityFirearm.Rifle,w.Family);
            Assert.AreEqual(CityBlade.Hammer,w.Blade);
            Assert.AreEqual(30,w.State.Magazine);
            input.Switch=true;
            yield return null;
            input.Switch=false;
            input.Attack=true;
            yield return Until(()=>w.State.Magazine<=27);
            CaptureCity(body.position+Vector2.up*.25f,"rifle",1.65f,640);
            input.Attack=false;
            Take(1.5f);
            Assert.AreEqual(CityFirearm.Shotgun,w.Family);
            var pool=hero.GetComponent<ProjectilePool>();
            yield return new WaitForSeconds(1.1f);
            input.Attack=true;
            yield return null;
            input.Attack=false;
            Assert.AreEqual(5,w.State.Magazine);
            Assert.AreEqual(5,pool.ActiveCount);
            yield return new WaitForSeconds(.12f);
            CaptureCity(body.position+Vector2.down*.8f,"shotgun",2.4f,640);
            Take(3);
            Assert.AreEqual(CityFirearm.Bow,w.Family);
            input.Attack=true;
            yield return new WaitForSeconds(.92f);
            Assert.AreEqual(1,w.State.Magazine);
            Assert.AreEqual(1,w.DrawStrength);
            CaptureCity(body.position+Vector2.up*.25f,"bow",1.65f,640);
            input.Attack=false;
            yield return null;
            Assert.AreEqual(0,w.State.Magazine);
            yield return Until(()=>GameObject.Find("Патроны · Стрелы")!=null);
            Park(body,GameObject.Find("Патроны · Стрелы").transform.position);
            int before=w.State.ReserveAmmo+w.State.Magazine;
            map.TryExit();
            Assert.AreEqual(before+1,w.State.ReserveAmmo+w.State.Magazine);
            Assert.LessOrEqual(run.CityAmmo.Packs,4);
            map.Leave();
            yield return Until(()=>run.Phase==RunPhase.Home);
        }

        [UnityTest]
        public IEnumerator CityArsenal_CloseUpJumpAndDodge()
        {
            yield return StartVisualPreview("Арсенал и прыгун");
            var map=Object.FindFirstObjectByType<StreetMapScreen>();
            var hero=map.Player;
            var body=hero.GetComponent<Rigidbody2D>();
            var center=map.MapRooms[1].Center;
            var dodge=hero.GetComponent<PlayerDodgeController>();
            SetSewerTestInput(hero);
            Park(body,center+Vector2.right*1.3f);
            yield return Until(()=>map.Rooms[0].State.AliveCount==6);
            var jumper=Object.FindObjectsByType<JumpingEnemy>(FindObjectsSortMode.None).Single();
            Assert.AreEqual(2,Object.FindObjectsByType<ShootingEnemy>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(3,Object.FindObjectsByType<SandboxEnemy>(FindObjectsSortMode.None).Length);
            foreach(var e in Object.FindObjectsByType<EnemyPerception>(FindObjectsSortMode.None))
                if(e.gameObject!=jumper.gameObject)e.Stun(5);
            Park(jumper.GetComponent<Rigidbody2D>(),center+Vector2.left*1.7f);
            float previous=Time.captureDeltaTime;
            bool rolled=false,landed=false;
            try
            {
                Time.captureDeltaTime=.025f;
                yield return Until(()=>jumper.Phase==JumpingEnemy.AttackPhase.Windup);
                var locked=jumper.LandingPoint;
                int contacts=0;
                hero.GetComponent<DamageReceiver>().DamageApplied+=_=>contacts++;
                for(int frame=0;frame<64;frame++)
                {
                    if(frame==22) rolled=dodge.TryRequestDodge(Vector2.right);
                    yield return null;
                    landed|=jumper.Phase==JumpingEnemy.AttackPhase.Recovery;
                    if(!landed)Assert.AreEqual(locked,jumper.LandingPoint);
                    CaptureCity(center+new Vector2(.9f,.61f),"jump-"+frame.ToString("D2"),2.4f,768);
                    if(frame>=18 && frame<36)CaptureCity(center+new Vector2(2.5f,.35f),"roll-"+(frame-18).ToString("D2"),1.32f,640);
                }
                Assert.IsTrue(rolled && landed);
                Assert.AreEqual(0,contacts);
            }
            finally { Time.captureDeltaTime=previous; }
            map.Leave();
            yield return Until(()=>boot.Coordinator.Phase==RunPhase.Home);
        }

        [UnityTest]
        public IEnumerator CityArt_MotionInStreetBattle()
        {
            var run=boot.Coordinator;
            run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            yield return StartVisualPreview("Улица · 1-1 → 1-3",0);
            var map=Object.FindFirstObjectByType<StreetMapScreen>();
            var hero=map.Player;
            var input=SetSewerTestInput(hero);
            var body=hero.GetComponent<Rigidbody2D>();
            var center=map.MapRooms[1].Center;
            Park(body,center+Vector2.left*1.6f);
            yield return Until(()=>map.Rooms[0].State.AliveCount>0);
            var enemy=Object.FindObjectsByType<SandboxEnemy>(FindObjectsSortMode.None)
                .OrderBy(e=>Vector2.Distance(center,e.transform.position)).First();
            Park(enemy.GetComponent<Rigidbody2D>(),center+Vector2.right*1.9f);
            var bounds=hero.GetComponent<Collider2D>().bounds.size;
            float previous=Time.captureDeltaTime;
            var dodge=hero.GetComponent<PlayerDodgeController>();
            bool rolled=false;
            try
            {
                Time.captureDeltaTime=.05f;
                for(int frame=0;frame<74;frame++)
                {
                    input.Move=frame<8?Vector2.right:frame>=46 && frame<55?Vector2.up:Vector2.zero;
                    input.Switch=frame==31;
                    input.Attack=frame==22||frame==36||frame==44||frame==61;
                    if(frame==15) enemy.GetComponent<DamageReceiver>().ApplyDamage(new DamagePacket(-1,15));
                    if(frame==27 && !enemy.IsDead) Kill(enemy);
                    if(frame==48) dodge.TryRequestDodge(Vector2.up);
                    yield return null;
                    rolled|=dodge.IsDodging;
                    CaptureCity(Vector2.Lerp(center,body.position,.65f)+Vector2.up*.55f,"motion-"+frame.ToString("D2"),4.1f,640);
                }
                Assert.IsTrue(rolled);
                Assert.Less(Vector3.Distance(bounds,hero.GetComponent<Collider2D>().bounds.size),.0001f);
                Assert.AreEqual(new Vector3(.8f,.8f,1),hero.transform.localScale);
            }
            finally { Time.captureDeltaTime=previous; }
            map.Leave();
            yield return Until(()=>run.Phase==RunPhase.Home);
        }

        [UnityTest]
        public IEnumerator CityArt_MiniBossReview()
        {
            yield return StartVisualPreview("Арсенал и прыгун");
            var map=Object.FindFirstObjectByType<StreetMapScreen>();
            var center=map.MapRooms[0].Center;
            var board=new GameObject("ART-04 isolated studies");
            board.transform.SetParent(map.transform);
            Vector2 origin=center+Vector2.up*1000;
            var poses=(MiniBossStudy.Pose[])Enum.GetValues(typeof(MiniBossStudy.Pose));
            var images=new SpriteRenderer[5];
            var generated=new System.Collections.Generic.List<Sprite>();
            try
            {
                for(int i=0;i<5;i++)
                {
                    var r=images[i]=new GameObject("Study "+i).AddComponent<SpriteRenderer>();
                    r.transform.SetParent(board.transform);
                    r.transform.position=origin+new Vector2((i-2)*3.25f,i<2?23f/32:0);
                    r.sortingOrder=30;
                    if(i<2) r.sprite=CityFigure.Draw(i-1,1,0);
                }
                foreach(var pose in poses)
                {
                    for(int i=0;i<3;i++)
                    {
                        var sprite=MiniBossStudy.Draw(i,pose);
                        generated.Add(sprite);
                        images[i+2].sprite=sprite;
                        Assert.AreEqual(FilterMode.Point,sprite.texture.filterMode);
                        Assert.AreEqual(32f,sprite.pixelsPerUnit);
                        Assert.AreEqual(5f,sprite.pivot.y,.001f);
                    }
                    CaptureCity(origin+Vector2.up+Vector2.right*.35f,"study-"+pose,4.95f,1920);
                    if(pose==MiniBossStudy.Pose.Idle)
                    {
                        board.transform.position+=Vector3.down*1004;
                        CaptureCity(center+Vector2.up,"street",Camera.main.orthographicSize);
                        board.transform.position+=Vector3.up*1004;
                    }
                    for(int i=2;i<5;i++)
                    {
                        images[i].transform.position+=Vector3.up*15;
                        CaptureCity((Vector2)images[i].transform.position+new Vector2(.375f,1.21875f),
                            "pose-"+i+"-"+pose,1.40625f,640);
                        images[i].transform.position-=Vector3.up*15;
                    }
                }
                Assert.AreEqual(27,generated.Count);
            }
            finally
            {
                Object.Destroy(board);
                foreach(var sprite in generated){Object.Destroy(sprite.texture);Object.Destroy(sprite);}
            }
            map.Leave();
            yield return Until(()=>boot.Coordinator.Phase==RunPhase.Home);
        }

        [UnityTest]
        public IEnumerator CityArt_EliteLive([Values(0,1,2)] int role)
        {
            yield return StartVisualPreview("Арсенал и прыгун");
            var map=Object.FindFirstObjectByType<StreetMapScreen>();
            var hero=map.Player;
            SetSewerTestInput(hero);
            var center=map.MapRooms[0].Center+Vector2.down*3.4f;
            Park(hero.GetComponent<Rigidbody2D>(),center);
            var assets=Resources.Load<Stage4CombatAssets>(Stage4CombatAssets.ResourceName);
            var type=new[]{EnemyTypes.SlimeGrenadier,EnemyTypes.ShieldShotgun,EnemyTypes.TeleportNurse}[role];
            var elite=assets.CreateElite(type,map.transform);
            elite.transform.position=center+Vector2.right*3;
            elite.Initialize(Object.FindFirstObjectByType<TargetRegistry>(),hero);
            var collider=elite.GetComponent<CircleCollider2D>();
            var radius=collider.radius;
            var view=elite.gameObject.AddComponent<CityEliteView>();
            elite.gameObject.SetActive(true);
            float old=Time.captureDeltaTime;
            var poses=new System.Collections.Generic.HashSet<CityEliteArt.Pose>();
            try
            {
                Time.captureDeltaTime=.05f;
                for(int i=0;i<76;i++)
                {
                    if(i==32)elite.GetComponent<DamageReceiver>().ApplyDamage(new DamagePacket(-1,role==2?95:105));
                    if(i==65)Kill(elite);
                    yield return null;
                    poses.Add(view.Current);
                    Assert.AreEqual(radius,collider.radius);
                    if(i==12)
                    {
                        Time.timeScale=0;
                        var frozen=view.Current;
                        yield return null;
                        Assert.AreEqual(frozen,view.Current);
                        Time.timeScale=1;
                    }
                    CaptureCity(center+Vector2.right*1.35f,"live-"+role+"-"+i.ToString("D2"),2.65f,640);
                }
                Debug.Log("ART04 "+type+" "+string.Join(",",poses));
                Assert.IsTrue(poses.Contains(CityEliteArt.Pose.Cast));
                Assert.IsTrue(poses.Contains(CityEliteArt.Pose.Down));
            }
            finally{Time.captureDeltaTime=old;Time.timeScale=1;}
            map.Leave();
            yield return Until(()=>boot.Coordinator.Phase==RunPhase.Home);
        }

        [UnityTest] public IEnumerator CityArt_Police()=>ReviewBoss(0);

        [UnityTest]
        public IEnumerator CityArt_Rear([Values(0,1,2)] int district)
        {
            var run=boot.Coordinator;
            run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            run.StartRun(RunRequest.PracticeCityBoss(district));
            yield return Until(()=>run.Phase==RunPhase.InArena);
            var screen=Object.FindFirstObjectByType<StreetMapScreen>();
            yield return Until(()=>screen.Rooms[0].State.AliveCount==1);
            var boss=Object.FindFirstObjectByType<CityHeavyBoss>();
            var hero=screen.Player.GetComponent<Rigidbody2D>();
            screen.Player.GetComponent<DamageReceiver>().ApplyDamage(new DamagePacket(-1,1,protectionSecondsOverride:150));
            float old=Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime=.05f;
                for(int i=0;i<90;i++)
                {
                    float angle=90-48*Mathf.Cos(i*Mathf.PI/45);
                    Park(hero,(Vector2)boss.transform.position+(Vector2)(Quaternion.Euler(0,0,angle)*Vector3.right)*4);
                    yield return null;
                    CaptureCity(boss.transform.position,"rear-"+i.ToString("D2"),3.2f,640);
                }
            }
            finally {Time.captureDeltaTime=old;}
            screen.Leave();
            yield return Until(()=>run.Phase==RunPhase.Home);
        }

        private IEnumerator ReviewBoss(int district)
        {
            var run=boot.Coordinator;
            run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            run.StartRun(RunRequest.PracticeCityBoss(district));
            yield return Until(()=>run.Phase==RunPhase.InArena);
            var screen=Object.FindFirstObjectByType<StreetMapScreen>();
            yield return Until(()=>screen.Rooms[0].State.AliveCount==1);
            var boss=Object.FindFirstObjectByType<CityHeavyBoss>();
            var hp=boss.GetComponent<DamageReceiver>();
            var hero=screen.Player.GetComponent<Rigidbody2D>();
            screen.Player.GetComponent<DamageReceiver>().ApplyDamage(new DamagePacket(-1,1,protectionSecondsOverride:150));
            float old=Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime=.05f;
                Assert.That(boss.GetComponent<CircleCollider2D>().radius,Is.EqualTo(.83f));
                for(int i=0;i<8;i++)
                {
                    hero.position=boss.transform.position+Quaternion.Euler(0,0,i*45)*Vector3.right*1.32f;
                    yield return null;
                    yield return null;
                    Assert.That(boss.Portrait.sprite,Is.Not.Null);
                    Assert.That(boss.Portrait.transform.localScale.x,
                        Is.EqualTo((boss.ArtPhase=="Roll"?.92f:district==0?.9f:1)*boss.ProductionScale).Within(.001f));
                    Assert.That(boss.GetComponent<CircleCollider2D>().radius,Is.EqualTo(.83f));
                    var bodyOrder=hero.transform.Find("CITY Body").GetComponent<SpriteRenderer>().sortingOrder;
                    bool behind=hero.position.y>boss.transform.position.y+.025f && Mathf.Abs(hero.position.x-boss.Portrait.bounds.center.x)<boss.Portrait.bounds.extents.x+.75f &&
                        hero.position.y<boss.Portrait.bounds.max.y+1f;
                    Assert.AreEqual(!behind,bodyOrder>boss.Portrait.sortingOrder,"Depth should follow feet, not a permanent foreground priority.");
                    CaptureCity(boss.transform.position,"side-"+i,3,640);
                }
                for(int stage=1;stage<=3;stage++)
                {
                    if(stage>1) Apply(hp,200);
                    yield return Until(()=>boss.Stage==stage);
                    if(district==2) hero.position=(Vector2)boss.transform.position+Vector2.left*4;
                    string prev="";
                    int key=0;
                    int frames=district==1 && stage==3?240:district==2 && stage>=2?480:district==3 && stage==3?440:100;
                    for(int i=0;i<frames;i++)
                    {
                        yield return null;
                        Vector2 pos=boss.transform.position;
                        if(prev!=boss.ArtPhase)
                        {
                            prev=boss.ArtPhase;
                            CaptureCity(pos,"wide-"+stage+"-"+(key++)+"-"+prev,8.5f);
                        }
                        CaptureCity(pos+Vector2.up*.45f,"stage-"+stage+"-"+i.ToString("D3"),3,640);
                        if(i%10==0) foreach(var shot in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None))
                            Assert.That(shot.GetComponent<SpriteRenderer>().sortingOrder,Is.GreaterThan(6));
                    }
                }
                if(district==2)
                {
                    Assert.That(boss.Flocks,Is.EqualTo(2));
                    Assert.That(boss.RocketCount,Is.EqualTo(10));
                }
                Apply(hp,999);
                yield return null;
                Assert.That(boss==null || !boss.gameObject.activeInHierarchy || !boss.Portrait.enabled);
            }
            finally {Time.captureDeltaTime=old;}
            screen.Leave();
            yield return Until(()=>run.Phase==RunPhase.Home);
        }

        [UnityTest] public IEnumerator CityArt_Frost()=>ReviewBoss(1);
        [UnityTest] public IEnumerator CityArt_Giant()=>ReviewBoss(2);
        [UnityTest] public IEnumerator CityArt_Recluse()=>ReviewBoss(3);
        private static void CaptureCity(Vector2 center,string label,float size,int width=1280,int height=0)
        {
            if (SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            string test=TestContext.CurrentContext.Test.Name;
            Game.Diagnostics.CityVisualDiagnostics.EnsureTest(test);
            string scenario=CaptureScenario(label);
            if (!Game.Diagnostics.CityVisualDiagnostics.TryGetResultsRoot(out _)) return;
            var camera=Camera.main;
            var old=camera.transform.position;
            var zoom=camera.orthographicSize;
            var target=camera.targetTexture;
            var active=RenderTexture.active;
            if(height==0)height=width*9/16;
            var frame=RenderTexture.GetTemporary(width,height,24);
            var pixels=new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                camera.transform.position=new Vector3(center.x,center.y,old.z);
                camera.orthographicSize=size;
                camera.targetTexture=frame;
                camera.Render();
                RenderTexture.active=frame;
                pixels.ReadPixels(new Rect(0,0,width,height),0,0);
                byte[] png=pixels.EncodeToPNG();
                string directory=Game.Diagnostics.CityVisualDiagnostics.CaptureDirectory(scenario,
                    Game.Diagnostics.CityVisualDiagnostics.ScaleVariant,test);
                Game.Diagnostics.CityVisualDiagnostics.SavePng(label,png,width,height,center,size,
                    Time.time,Time.unscaledTime,scenario,variant:Game.Diagnostics.CityVisualDiagnostics.ScaleVariant,
                    seed:Game.Diagnostics.CityVisualDiagnostics.CurrentSeed,kind:"visual-gameplay",test:test);
                string error;
                Assert.That(Game.Diagnostics.CityVisualDiagnostics.ValidateGalleryLinks(directory,out error),Is.True,error);
            }
            finally
            {
                camera.targetTexture=target;
                camera.transform.position=old;
                camera.orthographicSize=zoom;
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(frame);
                Object.Destroy(pixels);
            }
        }

        private static string CaptureScenario(string label)
        {
            string[] parts=(label??"capture").Split('-');
            if(parts.Length>=3 && parts[0] is "zone" or "item" or "tier" or "stage") return parts[0]+"-"+parts[1];
            return parts.Length>=2 && parts[0] is "wide" or "side" or "motion" or "jump" or "roll" or "live" or "study" or "boss" or "hand"
                ? parts[0] : parts[0];
        }

        private IEnumerator StartVisualPreview(string label,int seed=0)
        {
            Game.Diagnostics.CityVisualDiagnostics.CurrentSeed=seed;
            var home = Object.FindFirstObjectByType<HomeScreen>();
            if (home.IsShowingResult) home.PrimaryButton.onClick.Invoke();
            home.FixedSeedInput.text = seed.ToString();
            FindPreviewButton("Карта города").onClick.Invoke();
            FindPreviewButton(label).onClick.Invoke();
            yield return Until(() => boot.Coordinator.Phase == RunPhase.InArena, boot.Coordinator.Error);
        }

        private static IEnumerator ClearVisualSegment(StreetMapScreen map)
        {
            var body = map.Player.GetComponent<Rigidbody2D>();
            for (int room = 0; room < 3; ++room) yield return ClearPreviewRoom(map, body, room);
            var final = map.Rooms[3];
            Park(body, StreetMapLayout.Rooms[4].Center);
            yield return Until(() => final.State.AliveCount == final.State.Plan.Waves[0].Spawns.Count);
            foreach (var enemy in Object.FindObjectsByType<EliteEnemy>(FindObjectsSortMode.None)) Kill(enemy);
            yield return Until(() => map.Portal.IsOpen);
        }

        private IEnumerator StartCity(int seed)
        {
            Game.Diagnostics.CityVisualDiagnostics.CurrentSeed=seed;
            var home = Object.FindFirstObjectByType<HomeScreen>();
            if (home.IsShowingResult) home.PrimaryButton.onClick.Invoke();
            home.FixedSeedInput.text = seed.ToString(System.Globalization.CultureInfo.InvariantCulture);
            home.Stage5CityButton.onClick.Invoke();
            yield return Until(() => boot.Coordinator.Phase == RunPhase.InArena, boot.Coordinator.Error);
        }

        private static string CityTestDirectory() => Path.Combine(Directory.GetParent(Application.dataPath).FullName,
            "TestResults", "Saves", "stage5-integration-" + Guid.NewGuid().ToString("N"));

        [UnityTest]
        public IEnumerator SeededHome_RejectsInvalidInputAndStartsAllOrdinaryEnemiesTogether()
        {
            var home = Object.FindFirstObjectByType<HomeScreen>();
            home.FixedSeedInput.text = "abc";
            home.SeededStreetButton.onClick.Invoke();
            Assert.That(boot.Coordinator.Phase, Is.EqualTo(RunPhase.Home));
            Assert.That(home.StreetError, Is.Not.Empty);
            string first = null;
            int? freshSeed = null;
            foreach (string input in new[] { "", null, "42" })
            {
                home = Object.FindFirstObjectByType<HomeScreen>();
                if (home.IsShowingResult) home.PrimaryButton.onClick.Invoke();
                home.FixedSeedInput.text = input ?? freshSeed.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
                home.SeededStreetButton.onClick.Invoke();
                yield return Until(() => boot.Coordinator.Phase == RunPhase.InArena);
                var plan = boot.Coordinator.CurrentRequest.FixedEncounter;
                Assert.That(plan, Is.Not.Null);
                var snapshot = string.Join("|", plan.Rooms.SelectMany(r => r.Waves)
                    .SelectMany(w => w.Spawns).Select(s => s.EnemyTypeId + "@" + s.PointId));
                if (input == "") { first = snapshot; freshSeed = plan.Seed; }
                else if (input == null) { Assert.That(plan.Seed, Is.EqualTo(freshSeed)); Assert.That(snapshot, Is.EqualTo(first)); }
                var screen = Object.FindFirstObjectByType<StreetMapScreen>();
                Assert.That(screen.Rooms.Take(3).All(r => r.State.Plan.Waves.Count == 1), Is.True);
                Assert.That(Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IEnemyTarget>(), Is.Empty);
                var room = screen.Rooms[0];
                var body = screen.Player.GetComponent<Rigidbody2D>();
                body.position = StreetMapLayout.Rooms[1].Center;
                yield return Until(() => room.State.AliveCount == room.State.Plan.Waves[0].Spawns.Count);
                var active = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IEnemyTarget>().ToArray();
                Assert.That(active.Length, Is.EqualTo(room.State.AliveCount));
                foreach (var enemy in active.Cast<MonoBehaviour>())
                {
                    var spawn = room.State.Plan.Waves[0].Spawns.Single(s => s.SpawnId == enemy.name);
                    string type = enemy is ShootingEnemy ? EnemyTypes.Shooter : enemy is JumpingEnemy ? EnemyTypes.Jumper : EnemyTypes.Melee;
                    Assert.That(type, Is.EqualTo(spawn.EnemyTypeId));
                }
                if (input == "42")
                {
                    foreach (var enemy in active.Cast<MonoBehaviour>()) Kill(enemy);
                    var secondRoom = screen.Rooms[1];
                    body.position = StreetMapLayout.Rooms[2].Center;
                    yield return Until(() => secondRoom.State.AliveCount == secondRoom.State.Plan.Waves[0].Spawns.Count);
                    var actors = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                        .OfType<IEnemyTarget>().Where(e => !e.IsDead).Cast<MonoBehaviour>().ToArray();
                    Assert.That(actors.Length, Is.InRange(6, 8));
                    Assert.That(secondRoom.Doors.All(d => d.IsClosed), Is.True);
                    Assert.That(actors.Select(a => a.name),
                        Is.EquivalentTo(secondRoom.State.Plan.Waves[0].Spawns.Select(s => s.SpawnId)));
                    foreach (var enemy in actors.Take(actors.Length - 1)) Kill(enemy);
                    Assert.That(secondRoom.State.AliveCount, Is.EqualTo(1));
                    Assert.That(secondRoom.Doors.All(d => d.IsClosed), Is.True);
                    Kill(actors.Last());
                    Assert.That(secondRoom.State.AliveCount, Is.Zero);
                    Assert.That(secondRoom.State.Phase, Is.EqualTo(RoomPhase.Cleared));
                    Assert.That(secondRoom.Doors.All(d => !d.IsClosed), Is.True);
                }
                screen.Leave();
                yield return Until(() => boot.Coordinator.Phase == RunPhase.Home);
            }
        }
        private static void Kill(MonoBehaviour enemy)
        {
            var packet = new DamagePacket(-1, 999);
            enemy.GetComponent<DamageReceiver>().ApplyDamage(in packet);
        }

        [UnityTest]
        public IEnumerator EliteAndPickups_TenSeededCyclesKeepRewardsAndMandatoryChildrenInsideRun()
        {
            var seenEliteTypes = new System.Collections.Generic.HashSet<string>();
            int completed = 0;
            for (int cycle = 0; cycle < 10; cycle++)
            {
                var home = Object.FindFirstObjectByType<HomeScreen>();
                if (home.IsShowingResult) home.PrimaryButton.onClick.Invoke();
                home.FixedSeedInput.text = (cycle == 0 ? 42 : cycle).ToString(System.Globalization.CultureInfo.InvariantCulture);
                home.SeededStreetButton.onClick.Invoke();
                yield return Until(() => boot.Coordinator.Phase == RunPhase.InArena);
                var map = Object.FindFirstObjectByType<StreetMapScreen>();
                var hero = map.Player;
                var body = hero.GetComponent<Rigidbody2D>();
                var receiver = hero.GetComponent<DamageReceiver>();
                string runId = boot.Coordinator.RunId;
                Assert.That(hero.ReadSnapshot().Magazine, Is.EqualTo(8));
                Assert.That(hero.ReadSnapshot().ReserveAmmo, Is.EqualTo(16));
                Assert.That(Object.FindObjectsByType<RoomPickup>(FindObjectsSortMode.None), Is.Empty);
                var projectile = new ProjectileSpawnRequest(body.position, Vector2.down, 1f, 30f, .1f, 0,
                    hero.GetComponent<ActorIdentity>().ActorId, CombatFaction.Player, new DamagePacket(-1, 1));
                Assert.That(hero.GetComponent<ProjectilePool>().TrySpawn(in projectile), Is.True);
                bool defeat = cycle == 8, abandon = cycle == 9;
                for (int index = 0; index < (defeat || abandon ? 2 : map.Rooms.Length); index++)
                {
                    var room = map.Rooms[index];
                    body.position = StreetMapLayout.Rooms[index + 1].Center;
                    yield return Until(() => room.State.AliveCount > 0);
                    if (index == 1 && (defeat || abandon))
                    {
                        Assert.That(room.State.AliveCount, Is.InRange(6, 8));
                        Assert.That(room.Doors.All(d => d.IsClosed), Is.True);
                        break;
                    }
                    if (index == 3)
                    {
                        var elites = Object.FindObjectsByType<EliteEnemy>(FindObjectsSortMode.None);
                        Assert.That(elites.Length, Is.EqualTo(3));
                        var expected = room.State.Plan.Waves[0].Spawns;
                        Assert.That(elites.Select(e => e.EnemyTypeId), Is.EquivalentTo(expected.Select(s => s.EnemyTypeId)));
                        Assert.That(elites.Select(e => e.EnemyTypeId).Distinct().Count(), Is.EqualTo(2));
                        foreach (var elite in elites)
                            Assert.That(StreetMapLayout.Rooms[4].Bounds.Contains(Vector2Int.FloorToInt(elite.transform.position)),
                                Is.True, "An elite must appear in its planned room.");
                        foreach (var elite in elites) seenEliteTypes.Add(elite.EnemyTypeId);
                        if (cycle == 0)
                        {
                            var grenadier = elites.OfType<SlimeGrenadier>().First();
                            Apply(grenadier.GetComponent<DamageReceiver>(), 100);
                            yield return Until(() => grenadier.SummonAttempts == 4);
                            var children = Object.FindObjectsByType<MiniSlime>(FindObjectsSortMode.None);
                            Assert.That(children.Length, Is.EqualTo(4));
                            foreach (var elite in elites) Kill(elite);
                            Assert.That(room.State.AliveCount, Is.EqualTo(4));
                            Assert.That(room.Doors.All(d => d.IsClosed), Is.True);
                            yield return new WaitForFixedUpdate();
                            Assert.That(grenadier.ActiveGrenades, Is.Zero);
                            foreach (var child in children) Kill(child);
                        }
                    }
                    yield return Until(() => room.State.Phase == RoomPhase.Cleared || room.State.AliveCount > 0);
                    float waveDeadline = Time.realtimeSinceStartup + 12f;
                    while (room.State.Phase != RoomPhase.Cleared)
                    {
                        Assert.That(Time.realtimeSinceStartup, Is.LessThan(waveDeadline), "Room stalled: " + room.RoomId);
                        foreach (var actor in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                            .OfType<IEnemyTarget>().Where(e => !e.IsDead).Cast<MonoBehaviour>()) Kill(actor);
                        yield return null;
                    }
                    if (room.State.Phase != RoomPhase.Cleared) break;
                    yield return new WaitForFixedUpdate();
                    var drops = Object.FindObjectsByType<RoomPickup>(FindObjectsSortMode.None)
                        .Where(p => p.PickupId.StartsWith(runId + "/" + room.RoomId + "/")).ToArray();
                    Assert.That(drops.Length, Is.EqualTo(index == 3 ? 3 : 1));
                    Assert.That(drops.Select(d => d.PickupId).Distinct().Count(), Is.EqualTo(drops.Length));
                    if (index == 0)
                    {
                        var before = hero.ReadSnapshot();
                        map.TryExit();
                        map.TryExit();
                        Assert.That(hero.ReadSnapshot().ReserveAmmo, Is.EqualTo(before.ReserveAmmo + 6));
                        Assert.That(hero.ReadSnapshot().Magazine, Is.EqualTo(before.Magazine));
                    }
                    if (index == 1)
                    {
                        map.TryExit();
                        Assert.That(drops[0].Remaining, Is.EqualTo(10));
                        Apply(receiver, 40);
                        map.TryExit();
                        Assert.That(hero.ReadSnapshot().Health, Is.EqualTo(100));
                    }
                    if (index == 2)
                    {
                        map.Pause();
                        map.TryExit();
                        Assert.That(drops[0].Remaining, Is.EqualTo(5));
                        map.Resume();
                        map.TryExit();
                        Assert.That(hero.ReadSnapshot().Armor, Is.EqualTo(5));
                    }
                }
                if (defeat) Apply(receiver, 999);
                else if (abandon) map.Leave();
                else
                {
                    Assert.That(map.Portal.IsOpen, Is.True);
                    body.position = map.Portal.transform.position;
                    yield return new WaitForFixedUpdate();
                    yield return null;
                    map.TryExit();
                    yield return null;
                    if (boot.Coordinator.Phase == RunPhase.InArena) map.TryExit();
                    completed++;
                }
                yield return Until(() => boot.Coordinator.Phase == RunPhase.Home);
                Assert.That(boot.Coordinator.LastOutcome, Is.EqualTo(defeat ? RunOutcome.Defeat : abandon ? RunOutcome.Abandoned : RunOutcome.Victory));
                Assert.That(Object.FindObjectsByType<RoomPickup>(FindObjectsSortMode.None), Is.Empty);
                Assert.That(Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None), Is.Empty);
            }
            Assert.That(completed, Is.EqualTo(8));
            Assert.That(seenEliteTypes.Count, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator NurseMist_RejectsHitsInSlimeAndReleasesOnlyItsOwnEffects()
        {
            yield return StartMap();
            var hero = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var statuses = hero.GetComponent<ActorStatusController>();
            var registry = Object.FindFirstObjectByType<TargetRegistry>();
            var assets = Resources.Load<Stage4CombatAssets>(Stage4CombatAssets.ResourceName);
            var nurse = (TeleportNurse)assets.CreateElite(EnemyTypes.TeleportNurse, null);
            nurse.transform.position = new Vector2(4, 0);
            nurse.Initialize(registry, hero);
            nurse.gameObject.SetActive(true);
            var hp = nurse.GetComponent<DamageReceiver>();
            Assert.That(hp.MaxHealth, Is.EqualTo(120));
            Apply(hp, 60);
            yield return Until(() => nurse.IsSlime);
            Assert.That(registry.Count, Is.Zero);
            Assert.That(Apply(hp, 15), Is.False);
            statuses.TryApply(new ActorStatusEffect(9001, "other", ActorStatusKind.Slow, 1f, true, .8f));
            yield return Until(() => statuses.Contains(nurse.ActorId, "mist_stun"));
            Assert.That(statuses.StunRemaining, Is.InRange(1.9f, 2f));
            Assert.That(hero.GetComponent<ActorMotor2D>().Permissions.CanAttack, Is.False);
            Assert.That(registry.Count, Is.EqualTo(1));
            yield return Until(() => statuses.StunRemaining <= 0);
            Assert.That(hero.GetComponent<ActorMotor2D>().Permissions.CanAttack, Is.True);
            Assert.That(statuses.Contains(nurse.ActorId, "mist_poison"), Is.True);
            Apply(hp, 999);
            Assert.That(statuses.Contains(nurse.ActorId, "mist_poison"), Is.False);
            Assert.That(statuses.Contains(nurse.ActorId, "mist_slow"), Is.False);
            Assert.That(statuses.Contains(9001, "other"), Is.True);
        }

        [UnityTest]
        public IEnumerator Shield_BlocksFrontProjectilesAndTriggersRamAt100Health()
        {
            yield return StartMap();
            var hero = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var assets = Resources.Load<Stage4CombatAssets>(Stage4CombatAssets.ResourceName);
            var guard = (ShieldShotgun)assets.CreateElite(EnemyTypes.ShieldShotgun, null);
            guard.transform.position = new Vector2(3, 0);
            guard.Initialize(Object.FindFirstObjectByType<TargetRegistry>(), hero);
            guard.gameObject.SetActive(true);
            var hp = guard.GetComponent<DamageReceiver>();
            int attacker = hero.GetComponent<ActorIdentity>().ActorId;
            var pool = hero.GetComponent<ProjectilePool>();
            int enemyLayer = 1 << guard.gameObject.layer;
            var front = new ProjectileSpawnRequest(new Vector2(1.5f, 0), Vector2.right, 30f, 1f,
                .1f, enemyLayer, attacker, CombatFaction.Player, new DamagePacket(attacker, 100));
            var rear = new ProjectileSpawnRequest(new Vector2(4.5f, 0), Vector2.left, 30f, 1f,
                .1f, enemyLayer, attacker, CombatFaction.Player,
                new DamagePacket(attacker, 25, protectionSecondsOverride: 0));
            Assert.That(hp.MaxHealth, Is.EqualTo(200f));
            Assert.That(pool.TrySpawn(in front), Is.True);
            yield return Until(() => pool.ActiveCount == 0);
            Assert.That(hp.Health, Is.EqualTo(200f));
            Assert.That(guard.SpecialUsed, Is.False);
            Assert.That(pool.TrySpawn(in rear), Is.True);
            yield return Until(() => pool.ActiveCount == 0);
            Assert.That(hp.Health, Is.EqualTo(175f), "The shot comes from behind while the hero stays in front.");
            hero.transform.position = new Vector2(5, 0);
            Physics2D.SyncTransforms();
            Apply(hp, 75, attacker);
            Assert.That(hp.Health, Is.EqualTo(100f));
            CreateTestWall(new Vector2(4, 0));
            yield return Until(() => guard.SpecialUsed);
            yield return new WaitForSeconds(1.1f);
            Assert.That(guard.GetComponent<Rigidbody2D>().position.x, Is.LessThan(3.3f), "The ram stops at World.");
            Assert.That(hero.ReadSnapshot().Armor, Is.EqualTo(30), "Charge and shotgun cannot hit through the wall.");
        }

        [UnityTest]
        public IEnumerator Nurse_DirectBoltBindsAndSlimeTimesOutBehindWorld()
        {
            yield return StartMap();
            var hero = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var assets = Resources.Load<Stage4CombatAssets>(Stage4CombatAssets.ResourceName);
            var registry = Object.FindFirstObjectByType<TargetRegistry>();
            var statuses = hero.GetComponent<ActorStatusController>();
            var nurse = (TeleportNurse)assets.CreateElite(EnemyTypes.TeleportNurse, null);
            nurse.transform.position = new Vector2(3f, 0);
            nurse.Initialize(registry, hero);
            nurse.gameObject.SetActive(true);
            yield return Until(() => statuses.Contains(nurse.ActorId, "bind_1"));
            float hitTime = Time.time;
            yield return new WaitForFixedUpdate();
            Assert.That(nurse.transform.Find("Unravelling bandages").GetComponent<SpriteRenderer>().enabled, Is.True);
            Assert.That(statuses.Contains(nurse.ActorId, "syringe_poison_1"), Is.True);
            var motor = hero.GetComponent<ActorMotor2D>();
            Assert.That(motor.Permissions.CanMove, Is.False);
            Assert.That(motor.Permissions.CanAttack, Is.False);
            Assert.That(Vector2.Distance(nurse.transform.position, hero.transform.position), Is.LessThanOrEqualTo(1.5f));
            yield return Until(() => motor.Permissions.CanMove);
            Assert.That(Time.time - hitTime, Is.InRange(.9f, 1.15f));
            float escapeDeadline = hitTime + 3.1f;
            while (Time.time < escapeDeadline)
            {
                Assert.That(motor.Permissions.CanMove && motor.Permissions.CanAttack, Is.True,
                    "The nurse must leave a chance to escape even if the hero stays within range.");
                yield return null;
            }
            yield return Until(() => statuses.Contains(nurse.ActorId, "bind_2"));
            Assert.That(Time.time - hitTime, Is.InRange(3.2f, 4f));
            var hp = nurse.GetComponent<DamageReceiver>();
            var body = nurse.GetComponent<Rigidbody2D>();
            body.position = new Vector2(3f, 0);
            CreateTestWall(new Vector2(1.2f, 0));
            Apply(hp, 80);
            yield return Until(() => nurse.IsSlime);
            float chaseStarted = Time.fixedTime;
            yield return new WaitForSeconds(1f);
            Assert.That(nurse.IsSlime, Is.True);
            Assert.That(body.position.x, Is.GreaterThan(1.5f));
            yield return Until(() => !nurse.IsSlime);
            Assert.That(Time.fixedTime - chaseStarted, Is.EqualTo(2.7f).Within(.10f));
            Assert.That(registry.Count, Is.EqualTo(1));
            Assert.That(statuses.Contains(nurse.ActorId, "mist_stun"), Is.False);
        }

        [UnityTest]
        public IEnumerator Pickups_RejectFullAndDeadReceiversAndKeepPartialReserve()
        {
            yield return StartMap();
            var hero = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var assets = Resources.Load<Stage4CombatAssets>(Stage4CombatAssets.ResourceName);
            int changes = 0;
            hero.Changed += _ => changes++;
            Assert.That(hero.TryAddReserve(78), Is.EqualTo(78));
            var ammo = assets.CreatePickup(PickupKind.Ammo, Vector2.zero, hero.transform.parent);
            ammo.Initialize("test", "room");
            Assert.That(ammo.TryCollect(hero), Is.EqualTo(2));
            Assert.That(ammo.Remaining, Is.EqualTo(4));
            Assert.That(hero.ReadSnapshot().ReserveAmmo, Is.EqualTo(96));
            Assert.That(hero.ReadSnapshot().Magazine, Is.EqualTo(8));
            Assert.That(ammo.TryCollect(hero), Is.Zero);
            Assert.That(hero.TryHeal(10), Is.Zero);
            Assert.That(hero.TryRepair(float.PositiveInfinity), Is.Zero);
            Assert.That(changes, Is.EqualTo(2));
            Apply(hero.GetComponent<DamageReceiver>(), 999);
            Assert.That(ammo.TryCollect(hero), Is.Zero);
            Assert.That(ammo.Remaining, Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator CityBossPractice_StartsOneBossAndLeavesTheProfileUntouched()
        {
            var run = boot.Coordinator;
            run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            long revision = run.Stage5.Session.Snapshot.Profile.Revision;
            for (int district = 0; district < 4; district++)
            {
                run.StartRun(RunRequest.PracticeCityBoss(district));
                yield return Until(() => run.Phase == RunPhase.InArena, run.Error);
                var screen = Object.FindFirstObjectByType<StreetMapScreen>();
                Assert.That(screen.Rooms, Has.Length.EqualTo(1));
                Assert.That(screen.Player.GetComponent<WeaponController>().CityBossPractice, Is.True);
                yield return Until(() => screen.Rooms[0].State.AliveCount == 1);
                Assert.That(Object.FindObjectsByType<CityHeavyBoss>(FindObjectsSortMode.None), Has.Length.EqualTo(1));
                screen.Leave();
                yield return Until(() => run.Phase == RunPhase.Home, run.Error);
            }
            Assert.That(run.Stage5.Session.Snapshot.Profile.Revision, Is.EqualTo(revision));
        }

        [UnityTest]
        public IEnumerator CityPhases_ExactThresholdsFrostAndDeathDuringTransition()
        {
            var run = boot.Coordinator;
            run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            for (int district=0;district<4;district++)
            {
                run.StartRun(RunRequest.PracticeCityBoss(district));
                yield return Until(()=>run.Phase==RunPhase.InArena);
                var screen=Object.FindFirstObjectByType<StreetMapScreen>();
                yield return Until(()=>screen.Rooms[0].State.AliveCount==1);
                var boss=Object.FindFirstObjectByType<CityHeavyBoss>();
                var receiver=boss.GetComponent<DamageReceiver>();
                var player=screen.Player.GetComponent<DamageReceiver>();
                player.ApplyDamage(new DamagePacket(-1,1,protectionSecondsOverride:100));
                Apply(receiver,200);
                Time.timeScale=4;
                yield return Until(()=>boss.Stage==2);
                if (district==1)
                {
                    var motor=screen.Player.GetComponent<ActorMotor2D>();
                    var body=screen.Player.GetComponent<Rigidbody2D>();
                    Park(body,(Vector2)boss.transform.position+Vector2.right*2);
                    yield return Until(()=>Mathf.Approximately(motor.FrostSpeed,.8f));
                    var dodge=screen.Player.GetComponent<PlayerDodgeController>();
                    Assert.IsTrue(dodge.TryRequestDodge(Vector2.right));
                    Assert.That(dodge.Step(.02f),Is.EqualTo(.192f).Within(.001f));
                    Park(body,screen.MapRooms[0].Center+Vector2.down*8);
                    yield return Until(()=>Mathf.Approximately(motor.FrostSpeed,1));
                }
                if (district==0)
                {
                    yield return Until(()=>Object.FindObjectsByType<CityShieldGuard>(FindObjectsSortMode.None).Length==2);
                    foreach(var guard in Object.FindObjectsByType<CityShieldGuard>(FindObjectsSortMode.None))
                    {
                        var hp=guard.GetComponent<DamageReceiver>();
                        Apply(hp,100);
                        Apply(hp,100);
                    }
                }
                Apply(receiver,200);
                Assert.That(receiver.Health,Is.EqualTo(200));
                yield return Until(()=>boss.Stage==3);
                if (district==0)
                    yield return Until(()=>Object.FindObjectsByType<CityShieldGuard>(FindObjectsSortMode.None).Count(g=>!g.IsDead)==4);
                var action=boss.ActionLabel;
                Time.timeScale=0;
                yield return new WaitForSecondsRealtime(.1f);
                Assert.That(boss.ActionLabel,Is.EqualTo(action));
                Time.timeScale=1;
                Apply(receiver,999);
                Assert.That(boss.Pending,Is.Zero);
                Assert.That(boss.Pools,Is.Zero);
                Assert.That(boss.VineCount,Is.Zero);
                yield return null;
                Assert.That(Object.FindObjectsByType<CityShieldGuard>(FindObjectsSortMode.None),Is.Empty);
                if (run.Phase==RunPhase.InArena) screen.Leave();
                yield return Until(()=>run.Phase==RunPhase.Home);
            }
        }

        [UnityTest]
        public IEnumerator CityPhases_QueuePauseSummonsAndCore()
        {
            var run = boot.Coordinator;
            run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            for (int district=0;district<4;district++)
            {
                run.StartRun(RunRequest.PracticeCityBoss(district));
                yield return Until(() => run.Phase == RunPhase.InArena);
                var screen = Object.FindFirstObjectByType<StreetMapScreen>();
                yield return Until(() => screen.Rooms[0].State.AliveCount == 1);
                var boss = Object.FindFirstObjectByType<CityHeavyBoss>();
                var hp = boss.GetComponent<DamageReceiver>();
                var player = screen.Player.GetComponent<DamageReceiver>();
                player.ApplyDamage(new DamagePacket(-1,1,protectionSecondsOverride:100));
                Assert.That(hp.Health, Is.EqualTo(600));
                Apply(hp,150);
                Apply(hp,300);
                Assert.That(boss.Pending,Is.EqualTo(2));
                Time.timeScale = 5;
                yield return Until(()=>boss.Stage==2,"Stage II "+district);
                Time.timeScale = 0;
                var action = boss.ActionLabel;
                yield return new WaitForSecondsRealtime(.1f);
                Assert.That(boss.ActionLabel,Is.EqualTo(action));
                Assert.That(boss.Pending,Is.EqualTo(1));
                Time.timeScale = 5;
                yield return Until(()=>boss.Stage==3,"Stage III "+district);
                if (district==0)
                {
                    Assert.That(Object.FindObjectsByType<CityShieldGuard>(FindObjectsSortMode.None).Length,Is.EqualTo(2));
                    yield return Until(()=>boss.SpinDegrees>=1080);
                    var guards=Object.FindObjectsByType<CityShieldGuard>(FindObjectsSortMode.None);
                    Assert.That(guards.Length,Is.EqualTo(6));
                    var guard=guards[0];
                    Assert.That(Apply(guard.GetComponent<DamageReceiver>(),30),Is.False);
                    Assert.That(guard.Shield,Is.Zero);
                    Assert.That(Apply(guard.GetComponent<DamageReceiver>(),40),Is.True);
                }
                if (district==1)
                {
                    yield return Until(()=>boss.Pools==5);
                    var body=screen.Player.GetComponent<Rigidbody2D>();
                    // Keep the witness outside every other batch, even when the first four push against it.
                    body.constraints=RigidbodyConstraints2D.FreezeAll;
                    Park(body,boss.PatchCenter(0));
                    yield return Until(()=>boss.Reinforcements==4);
                    Assert.IsTrue(Object.FindObjectsByType<CityBossRat>(FindObjectsSortMode.None).All(r=>r.Aggressive));
                    Park(body,screen.MapRooms[0].Center+new Vector2(6,0));
                    yield return Until(()=>boss.Reinforcements==8);
                    Park(body,screen.MapRooms[0].Center+new Vector2(-6,0));
                    yield return Until(()=>boss.Pools==15 && boss.Reinforcements==12);
                    var rats=Object.FindObjectsByType<CityBossRat>(FindObjectsSortMode.None);
                    Assert.That(rats.Length,Is.EqualTo(12));
                    Assert.That(rats.Count(r=>r.Batch==1),Is.EqualTo(4));
                    Assert.That(rats.Count(r=>r.Batch!=0 && r.Aggressive),Is.Zero,"Only the direct hit may alert rats before stepping into the second batch");
                    Kill(rats.First(r=>r.Batch==1));
                    Assert.That(rats.Count(r=>r.Batch==1 && !r.IsDead),Is.EqualTo(3));
                    yield return new WaitForSeconds(.65f);
                    var point=boss.PatchCenter(5);
                    Park(screen.Player.GetComponent<Rigidbody2D>(),point);
                    yield return new WaitForFixedUpdate();
                    yield return new WaitForFixedUpdate();
                    Assert.That(rats.Count(r=>r.Batch==1 && r.Aggressive && !r.IsDead),Is.EqualTo(3));
                    Assert.That(rats.Count(r=>r.Batch==2 && r.Aggressive),Is.Zero);
                }
                if (district==2)
                {
                    yield return Until(()=>boss.Flocks==2);
                    var flock=Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                        .Where(r=>r.name=="Ворон" && r.enabled).ToArray();
                    Assert.AreEqual(7,flock.Length);
                    Assert.IsTrue(flock.All(r=>r.sortingOrder==8));
                    Assert.That(boss.RocketCount,Is.EqualTo(10));
                    yield return new WaitForSeconds(5);
                    Assert.That(boss.Flocks,Is.EqualTo(2));
                }
                if (district==3)
                {
                    yield return Until(()=>boss.CoreOpen);
                    Debug.Log($"CITY flood coverage {boss.Coverage:P1}");
                    Assert.That(boss.Coverage,Is.InRange(.55f,.80f));
                    Assert.That(boss.Pools,Is.InRange(1,32));
                    Assert.That(boss.AdjustDamage(new DamagePacket(-1,100)),Is.EqualTo(150));
                    yield return Until(()=>!boss.CoreOpen);
                    Assert.That(boss.AdjustDamage(new DamagePacket(-1,100)),Is.EqualTo(100));
                    yield return Until(()=>boss.CoreOpen,"Absorption did not expose core");
                    Assert.That(boss.VineCount,Is.Zero);
                    Assert.That(boss.Pools,Is.Zero);
                    Assert.That(hp.Health,Is.EqualTo(150));
                }
                Apply(hp,999);
                Assert.That(boss.Pending,Is.Zero);
                Assert.That(boss.Pools,Is.Zero);
                Time.timeScale=1;
                yield return null;
                if (run.Phase==RunPhase.InArena) screen.Leave();
                yield return Until(()=>run.Phase==RunPhase.Home);
            }
        }

        [UnityTest]
        public IEnumerator CityMarketBoss_CrossingBothThresholdsCreatesHazardsAndDeathClearsThem()
        {
            yield return StartMap();
            var hero = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            Vector2 arena = StreetMapLayout.Rooms[4].Center;
            var boss = CityHeavyBoss.Create(hero.transform.parent, hero.GetComponent<ProjectilePool>().Template, 1, arena);
            boss.transform.position = arena + Vector2.up * 4;
            boss.Initialize(Object.FindFirstObjectByType<TargetRegistry>(), hero);
            boss.gameObject.SetActive(true);
            Assert.That(Apply(boss.GetComponent<DamageReceiver>(), 450), Is.True);
            yield return Until(() => GameObject.Find("Тухлая рыба") != null && boss.Reinforcements==4, "Fish phase did not follow the ice volleys.");
            Assert.That(Object.FindObjectsByType<CityBossRat>(FindObjectsSortMode.None).Length, Is.InRange(1, 4));
            Assert.That(Apply(boss.GetComponent<DamageReceiver>(), 999), Is.True);
            yield return null;
            Assert.That(GameObject.Find("Тухлая рыба"), Is.Null);
            Assert.That(Object.FindObjectsByType<CityBossRat>(FindObjectsSortMode.None), Is.Empty);
        }

        [UnityTest]
        public IEnumerator Grenadier_GrenadeStopsAtWorldAndOwnerDeathClearsHazards()
        {
            yield return StartMap();
            var hero = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var assets = Resources.Load<Stage4CombatAssets>(Stage4CombatAssets.ResourceName);
            var grenadier = (SlimeGrenadier)assets.CreateElite(EnemyTypes.SlimeGrenadier, null);
            grenadier.transform.position = new Vector2(3, 0);
            grenadier.Initialize(Object.FindFirstObjectByType<TargetRegistry>(), hero);
            grenadier.gameObject.SetActive(true);
            CreateTestWall(new Vector2(1.2f, 0));
            yield return Until(() => grenadier.ActiveGrenades == 1);
            yield return new WaitForSeconds(1.6f);
            Assert.That(hero.ReadSnapshot().Armor, Is.EqualTo(30));
            Assert.That(grenadier.ActiveGrenades, Is.Positive);
            Apply(grenadier.GetComponent<DamageReceiver>(), 999);
            Assert.That(grenadier.ActiveGrenades, Is.Zero);
            Assert.That(grenadier.SpecialUsed, Is.False, "Direct death must not start a special.");
        }

        private static CityDistrictEnemy District(string type, Vector2 position, RoomAttackBudget budget = null)
        {
            var player = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var actor = CityDistrictEnemy.Create(type, null, player.GetComponent<ProjectilePool>().Template);
            actor.transform.position = position;
            actor.Initialize(Object.FindFirstObjectByType<TargetRegistry>(), player);
            actor.RoomBudget = budget ?? new RoomAttackBudget();
            actor.EnableCoverNavigation();
            actor.gameObject.SetActive(true);
            Physics2D.SyncTransforms();
            return actor;
        }

        private static void MovePlayer(PlayerCombatFacade hero, Vector2 point)
        {
            hero.GetComponent<Rigidbody2D>().position = point;
            hero.transform.position = point;
            Physics2D.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator DistrictCart_HitOrWallExplosionNeverBoth()
        {
            yield return StartMap();
            var player = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var cart = District(EnemyTypes.CartPusher, Vector2.right * 4);
            CreateTestWall(Vector2.left * 1.5f);
            yield return new WaitForSeconds(1);
            Assert.That(player.ReadSnapshot().Armor, Is.EqualTo(19));
            Kill(cart);
            MovePlayer(player, Vector2.zero);
            District(EnemyTypes.CartPusher, Vector2.right * 4);
            yield return new WaitForSeconds(.3f);
            MovePlayer(player, Vector2.up * 2.5f);
            yield return new WaitForSeconds(.85f);
            Assert.That(player.ReadSnapshot().Armor, Is.EqualTo(19));
        }

        [UnityTest]
        public IEnumerator DistrictCart_DodgedCartExplodesNearWall()
        {
            yield return StartMap();
            var player = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            CreateTestWall(Vector2.left * 1.5f);
            District(EnemyTypes.CartPusher, Vector2.right * 4);
            yield return new WaitForSeconds(.25f);
            MovePlayer(player, Vector2.up * 1.2f);
            yield return new WaitForSeconds(.9f);
            Assert.That(player.ReadSnapshot().Armor, Is.EqualTo(17));
        }

        [UnityTest]
        public IEnumerator DistrictButcher_WarnsBeforeCircleThenHitsBehind()
        {
            yield return StartMap();
            var player = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var actor = District(EnemyTypes.MarketButcher, Vector2.right * 3);
            yield return Until(() => actor.transform.Find("Strike area") != null);
            Assert.That(player.ReadSnapshot().Armor, Is.EqualTo(30));
            MovePlayer(player, (Vector2)actor.transform.position + Vector2.right * 1.4f);
            yield return new WaitForSeconds(.4f);
            Assert.That(player.ReadSnapshot().Armor, Is.EqualTo(17));
            Kill(actor);
            MovePlayer(player, Vector2.zero);
            var second = District(EnemyTypes.MarketButcher, Vector2.right * 3);
            yield return Until(() => second.transform.Find("Strike area") != null);
            MovePlayer(player, Vector2.up * 3);
            yield return new WaitForSeconds(.4f);
            Assert.That(player.ReadSnapshot().Armor, Is.EqualTo(17));
        }

        [UnityTest]
        public IEnumerator DistrictCleaner_TurnsBetweenDistinctHalfCircles()
        {
            yield return StartMap();
            var player = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var actor = District(EnemyTypes.Cleaner, Vector2.right * 3);
            yield return Until(() => actor.transform.Find("Strike area") != null);
            MovePlayer(player, (Vector2)actor.transform.position + Vector2.right * 1.4f);
            yield return new WaitForSeconds(.47f);
            Assert.That(player.ReadSnapshot().Armor, Is.EqualTo(30));
            yield return new WaitForSeconds(.3f);
            Assert.That(player.ReadSnapshot().Armor, Is.EqualTo(22));
        }

        [UnityTest]
        public IEnumerator DistrictClerk_OneAimForAllThreeShots()
        {
            yield return StartMap();
            var player = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var actor = District(EnemyTypes.Clerk, Vector2.right * 4);
            yield return Until(() => actor.Shots == 1);
            float start = Time.fixedTime;
            MovePlayer(player, Vector2.up * 2);
            yield return Until(() => actor.Shots == 3);
            Assert.That(Time.fixedTime-start, Is.InRange(.34f,.49f));
            yield return new WaitForSeconds(.55f);
            Assert.That(player.ReadSnapshot().Armor, Is.EqualTo(30));
            yield return Until(() => player.ReadSnapshot().Armor < 30);
            Assert.That(player.ReadSnapshot().Armor, Is.EqualTo(25));
        }

        [UnityTest]
        public IEnumerator DistrictCover_DirectAndReflectedHit()
        {
            yield return StartMap();
            var hero = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var statuses = hero.GetComponent<ActorStatusController>();
            var actor = District(EnemyTypes.ManholeThrower, Vector2.right * 4);
            yield return Until(() => statuses.StunRemaining > 0);
            Assert.That(statuses.StunRemaining, Is.InRange(.43f, .51f));
            Assert.That(hero.ReadSnapshot().Armor, Is.EqualTo(19));
            Kill(actor);
            yield return new WaitForSeconds(.65f);
            CreateTestWall(Vector2.left * 3);
            actor = District(EnemyTypes.ManholeThrower, Vector2.right * 4);
            yield return new WaitForSeconds(.25f);
            MovePlayer(hero, Vector2.up * 2);
            yield return Until(() => actor.Bounces == 1);
            MovePlayer(hero, Vector2.zero);
            yield return Until(() => statuses.StunRemaining > 0);
            Assert.That(statuses.StunRemaining, Is.InRange(.23f,.31f));
            Assert.That(hero.ReadSnapshot().Armor, Is.EqualTo(11));
        }

        [UnityTest]
        public IEnumerator DistrictRats_ThreeOwnersShareSlotsAndReleaseOnDeath()
        {
            yield return StartMap();
            var budget = new RoomAttackBudget();
            var a = District(EnemyTypes.RatThrower, Vector2.right * 4, budget);
            var b = District(EnemyTypes.RatThrower, Vector2.left * 4, budget);
            var c = District(EnemyTypes.RatThrower, Vector2.up * 4, budget);
            CityBossRat[] Rats() => Object.FindObjectsByType<CityBossRat>(FindObjectsSortMode.None)
                .Where(r => !r.IsDead).ToArray();
            yield return new WaitForSeconds(.55f);
            Assert.That(budget.ReserveRat(), Is.True);
            Assert.That(budget.ReserveRat(), Is.False);
            budget.ReleaseRat();
            yield return Until(() => Rats().Length == 4);
            yield return new WaitForSeconds(.35f);
            Assert.That(Rats().Length, Is.EqualTo(4));
            Kill(Rats()[0]);
            yield return Until(() => Rats().Length == 4);
            Kill(a);
            Assert.That(Rats().Length, Is.InRange(2,3));
            Kill(b);
            Kill(c);
            Assert.That(Rats().Length, Is.Zero);
        }

        [UnityTest]
        public IEnumerator DistrictRatThrower_SeeksOpeningInsteadOfWaitingBehindCover()
        {
            yield return StartMap();
            CreateTestWall(Vector2.right * 2);
            var actor = District(EnemyTypes.RatThrower, Vector2.right * 4);
            yield return new WaitForSeconds(.8f);
            Assert.That(Mathf.Abs(actor.transform.position.y), Is.GreaterThan(.3f));
            Assert.That(Object.FindObjectsByType<CityBossRat>(FindObjectsSortMode.None), Is.Empty);
            yield return Until(() => Object.FindFirstObjectByType<CityBossRat>() != null);
        }

        [UnityTest]
        public IEnumerator DistrictSpecials_SeparateThresholdsAndPauseWithRoom()
        {
            yield return StartMap();
            var hero = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var assets = Resources.Load<Stage4CombatAssets>(Stage4CombatAssets.ResourceName);
            var budget = new RoomAttackBudget();
            var team = new EliteEnemy[2];
            for (int i=0;i<2;i++)
            {
                var elite = assets.CreateElite(EnemyTypes.SlimeGrenadier, null);
                elite.transform.position = Vector2.right * (i == 0 ? 4 : -4);
                elite.Initialize(Object.FindFirstObjectByType<TargetRegistry>(),hero);
                elite.RoomBudget = budget;
                elite.gameObject.SetActive(true);
                Apply(elite.GetComponent<DamageReceiver>(), 100);
                team[i] = elite;
            }
            yield return new WaitForSeconds(.25f);
            Assert.That(team.Count(e => e.SpecialUsed), Is.EqualTo(1));
            Time.timeScale = 0;
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(team.Count(e => e.SpecialUsed), Is.EqualTo(1));
            Time.timeScale = 1;
            yield return Until(() => team.All(e => e.SpecialUsed));
            Assert.That(team.Any(e => !e.SpecialInProgress), Is.True);
        }

        [UnityTest]
        public IEnumerator DistrictCover_ThreeBouncesThenSixCells()
        {
            yield return StartMap();
            var hero = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            CreateTestWall(Vector2.left * 3.9f);
            CreateTestWall(Vector2.right * 3.9f);
            var actor = District(EnemyTypes.ManholeThrower, Vector2.right * 2);
            yield return new WaitForSeconds(.25f);
            MovePlayer(hero, Vector2.up * 3);
            yield return Until(() => actor.Bounces == 3);
            var origin = actor.PayloadPosition;
            yield return Until(() => !actor.InFlight);
            Assert.That(Vector2.Distance(origin,actor.PayloadPosition), Is.EqualTo(6).Within(.35f));
            Assert.That(hero.ReadSnapshot().Armor, Is.EqualTo(30));
        }

        [UnityTest]
        public IEnumerator DistrictShotgun_MeasureFiveShotsAtTwoRanges()
        {
            yield return StartMap();
            var hero = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var hp = hero.GetComponent<DamageReceiver>();
            var assets = Resources.Load<Stage4CombatAssets>(Stage4CombatAssets.ResourceName);
            float near = 0;
            foreach (float distance in new[] { 1.6f, 4.5f })
            {
                var guard = (ShieldShotgun)assets.CreateElite(EnemyTypes.ShieldShotgun,null);
                guard.transform.position = Vector2.right * 3;
                guard.Initialize(Object.FindFirstObjectByType<TargetRegistry>(), hero);
                guard.gameObject.SetActive(true);
                // Trigger the ram against a temporary wall and isolate the following burst.
                CreateTestWall(Vector2.right * 2);
                Apply(guard.GetComponent<DamageReceiver>(),100);
                yield return new WaitForSeconds(.69f);
                var wall = GameObject.Find("Test World wall");
                wall.SetActive(false);
                var body = guard.GetComponent<Rigidbody2D>();
                body.constraints = RigidbodyConstraints2D.FreezeAll;
                body.position = Vector2.right * distance;
                Physics2D.SyncTransforms();
                float initial = hp.Health + hp.Armor;
                yield return Until(() => guard.BurstShots == 5);
                float loss = initial - hp.Health - hp.Armor;
                TestContext.WriteLine($"Shield burst {distance} cells, damage {loss}");
                Assert.That(loss, Is.Positive);
                if (near == 0) near = loss;
                else Assert.That(loss, Is.LessThan(near));
                Kill(guard);
                yield return new WaitForSeconds(.6f);
            }
        }

        [UnityTest]
        public IEnumerator DistrictTiming_CompareCleanerAndClerkEndpoints()
        {
            yield return StartMap();
            var hero = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            foreach (float interval in new[] { .3f, .4f })
            {
                var cleaner = District(EnemyTypes.Cleaner, Vector2.right * 3);
                cleaner.TurnSeconds = interval;
                yield return Until(() => cleaner.transform.Find("Strike area") != null);
                MovePlayer(hero, Vector2.up * 3);
                var warning = cleaner.transform.Find("Strike area").GetComponent<SpriteRenderer>();
                yield return Until(() => !warning.enabled);
                float first = Time.fixedTime;
                yield return Until(() => warning.enabled);
                yield return Until(() => !warning.enabled);
                Assert.That(Time.fixedTime-first, Is.EqualTo(interval).Within(.06f));
                Kill(cleaner);
                MovePlayer(hero, Vector2.zero);
            }
            foreach (float interval in new[] { .18f, .22f })
            {
                var clerk = District(EnemyTypes.Clerk, Vector2.right * 4);
                clerk.StapleSeconds = interval;
                yield return Until(() => clerk.Shots == 1);
                float first = Time.fixedTime;
                MovePlayer(hero, Vector2.up * 3);
                yield return Until(() => clerk.Shots == 3);
                Assert.That(Time.fixedTime-first, Is.EqualTo(2*interval).Within(.06f));
                Kill(clerk);
                MovePlayer(hero, Vector2.zero);
            }
        }

        [UnityTest]
        public IEnumerator CitySummons_TwoOwnersShareSixAndLastSlimeClearsOnce()
        {
            yield return StartMap();
            var hero = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var assets = Resources.Load<Stage4CombatAssets>(Stage4CombatAssets.ResourceName);
            var registry = Object.FindFirstObjectByType<TargetRegistry>();
            var room = new GameObject("Six summon test").AddComponent<RoomController>();
            var types = new[] { EnemyTypes.SlimeGrenadier, EnemyTypes.SlimeGrenadier, EnemyTypes.TeleportNurse };
            var points = types.Select((type, i) => new SpawnPoint("p"+i, i==0 ? -3 : i==1 ? 3 : 0,
                i==2 ? 3 : 0, 1, new[]{type})).ToArray();
            var description = new EncounterRoom("test", 0, 0, 12, 12, new RoomBudget(3,3,9,1,6), points, true);
            var wave = new WavePlan("all", 0, types.Select((type,i) =>
                new SpawnPlan("test/"+i, type, "p"+i, i==2 ? 0 : 3)));
            var team = types.Select(type => assets.CreateElite(type, room.transform)).ToArray();
            room.Configure("test",description,new RoomPlan("test",new[]{wave}),hero,registry,team,
                Array.Empty<DoorController>(),assets);
            int clears = 0;
            room.Cleared += _ => clears++;
            yield return Until(() => room.State.AliveCount == 3);
            Kill(team[2]);
            foreach (var owner in team.OfType<SlimeGrenadier>())
                Apply(owner.GetComponent<DamageReceiver>(),100);
            yield return Until(() => room.State.PendingCount == 0);
            var children = room.GetComponentsInChildren<MiniSlime>();
            Assert.That(children.Length,Is.EqualTo(6));
            Kill(team[0]);
            Kill(team[1]);
            foreach (var child in children.Take(5)) Kill(child);
            Assert.That(room.State.AliveCount,Is.EqualTo(1));
            Assert.That(clears,Is.Zero);
            Kill(children[5]);
            Kill(children[5]);
            Assert.That(room.State.Phase,Is.EqualTo(RoomPhase.Cleared));
            Assert.That(clears,Is.EqualTo(1));
        }

        private static void CreateTestWall(Vector2 point)
        {
            var wall = new GameObject("Test World wall", typeof(BoxCollider2D));
            wall.transform.position = point;
            wall.layer = LayerMask.NameToLayer("World");
            wall.GetComponent<BoxCollider2D>().size = new Vector2(.25f, 5f);
            Physics2D.SyncTransforms();
        }

        private static bool Apply(DamageReceiver receiver, float amount, int source = -1)
        {
            var packet = new DamagePacket(source, amount, protectionSecondsOverride: 0);
            return receiver.ApplyDamage(in packet).Applied;
        }

        [UnityTest]
        public IEnumerator Bootstrap_WalkEntireCorridorRouteWithPhysicsAndFollowingCamera()
        {
            yield return StartMap();
            var screen = Object.FindFirstObjectByType<StreetMapScreen>();
            var hero = screen.Player;
            Assert.That(hero.ReadSnapshot().Health, Is.EqualTo(100));
            Assert.That(hero.ReadSnapshot().Armor, Is.EqualTo(30));
            Assert.That(hero.ReadSnapshot().Magazine, Is.EqualTo(8));
            Assert.That(hero.ReadSnapshot().ReserveAmmo, Is.EqualTo(16));
            Assert.That(Object.FindObjectsByType<SandboxEnemy>(FindObjectsSortMode.None), Is.Empty, "Neighbor rooms must remain inactive until entered.");
            var motor = hero.GetComponent<ActorMotor2D>();
            motor.enabled = false;
            var commands = hero.gameObject.AddComponent<MapTestCommands>();
            motor.Configure(commands); motor.enabled = true;
            var body = hero.GetComponent<Rigidbody2D>();
            var waypoints = new[] { new Vector2(10, 0), new Vector2(23, 0), new Vector2(23, 12), new Vector2(23, 24), new Vector2(37, 24), new Vector2(51, 24), new Vector2(65, 24), new Vector2(83, 24) };
            int killed = 0;
            foreach (var destination in waypoints)
            {
                float deadline = Time.realtimeSinceStartup + 8;
                while (Vector2.Distance(body.position, destination) > .18f)
                {
                    Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Physical path blocked at " + body.position + " toward " + destination);
                    commands.Move = Vector2.ClampMagnitude((destination - body.position) * 3, 1);
                    foreach (var enemy in Object.FindObjectsByType<SandboxEnemy>(FindObjectsSortMode.None))
                    {
                        if (enemy.IsDead) continue;
                        var packet = new DamagePacket(-1, 999);
                        enemy.GetComponent<DamageReceiver>().ApplyDamage(in packet); killed++;
                    }
                    yield return null;
                }
            }
            commands.Move = Vector2.zero;
            yield return new WaitForFixedUpdate(); yield return null;
            Assert.That(killed, Is.EqualTo(8), "Six ordinary and two explicit final diagnostic enemies.");
            for (int index = 0; index < 5; index++) Assert.That(screen.HasVisited(index), Is.True);
            Assert.That(screen.CurrentRoomId, Is.EqualTo("elite"));
            Assert.That(screen.IsCombatReady, Is.False);
            Assert.That(boot.Coordinator.LastOutcome, Is.Null, "Elite placeholders must not award a win.");
            var camera = Object.FindFirstObjectByType<BoundedFollowCamera>();
            Assert.That(camera.transform.position.x, Is.GreaterThan(75));
            Assert.That((Vector2)camera.transform.position, Is.EqualTo(BoundedFollowCamera.Clamp(hero.transform.position, camera.Bounds, camera.GetComponent<Camera>().orthographicSize, camera.GetComponent<Camera>().aspect)));
            TestContext.WriteLine("S4_04B_WALK 8 waypoints; 5 rooms; 8 diagnostic melee; camera followed; real elite NOT READY.");
        }

        [UnityTest]
        public IEnumerator PhysicalWall_PauseLeaveAndNewAttemptKeepFreshHeroAndResult()
        {
            yield return StartMap();
            var screen = Object.FindFirstObjectByType<StreetMapScreen>();
            var hero = screen.Player;
            string firstId = boot.Coordinator.RunId;
            var motor = hero.GetComponent<ActorMotor2D>(); motor.enabled = false;
            var commands = hero.gameObject.AddComponent<MapTestCommands>(); motor.Configure(commands); motor.enabled = true;
            commands.Move = Vector2.left;
            yield return new WaitForSeconds(1.7f);
            commands.Move = Vector2.zero;
            var body = hero.GetComponent<Rigidbody2D>();
            Assert.That(body.position.x, Is.GreaterThan(-7));
            Assert.That(body.position.x, Is.LessThan(-6), "Hero must reach the wall and stop physically.");
            screen.Pause(); Vector2 stopped = body.position;
            commands.Move = Vector2.right;
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(body.position, Is.EqualTo(stopped));
            Assert.That(Time.timeScale, Is.Zero);
            screen.Resume(); commands.Move = Vector2.zero;
            screen.Leave(); screen.Leave();
            yield return Until(() => boot.Coordinator.Phase == RunPhase.Home);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(boot.Coordinator.LastOutcome, Is.EqualTo(RunOutcome.Abandoned));
            Assert.That(hero == null, Is.True);
            var home = Object.FindFirstObjectByType<HomeScreen>();
            Assert.That(home.IsShowingResult, Is.True);
            Assert.That(home.GetComponentInChildren<UnityEngine.UI.Text>().text, Does.StartWith("1-1:"));
            yield return StartMap();
            Assert.That(boot.Coordinator.RunId, Is.Not.EqualTo(firstId));
            Assert.That((Vector2)Object.FindFirstObjectByType<StreetMapScreen>().Player.transform.position, Is.EqualTo(StreetMapLayout.Entry));
        }

        [UnityTest]
        public IEnumerator HeroDeath_ReturnsHomeAndRetainsDefeatPriority()
        {
            yield return StartMap();
            var screen = Object.FindFirstObjectByType<StreetMapScreen>();
            boot.Coordinator.FinishRun(RunOutcome.Victory);
            var death = new DamagePacket(-1, 999);
            screen.Player.GetComponent<DamageReceiver>().ApplyDamage(in death);
            yield return Until(() => boot.Coordinator.Phase == RunPhase.Home);
            Assert.That(boot.Coordinator.LastOutcome, Is.EqualTo(RunOutcome.Defeat));
            Assert.That(Object.FindFirstObjectByType<StreetMapScreen>(), Is.Null);
        }
        private static IEnumerator Until(Func<bool> condition, string failure = "Scene flow timed out.")
        {
            float deadline = Time.realtimeSinceStartup + 20;
            while (!condition())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), failure);
                yield return null;
            }
        }
    }
}
