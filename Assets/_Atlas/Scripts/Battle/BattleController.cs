using System;
using System.Collections;
using System.Collections.Generic;
using Atlas.Core;
using Atlas.Dialogue;
using Atlas.Exploration;
using Atlas.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace Atlas.Battle
{
    /// <summary>
    /// Turn-based "memory duel" against a level's boss. Locks the player, takes the camera, runs the turns from
    /// BattleModel and shows them with BattleHud, BattleVfx and BossPuppet.
    ///
    /// Scene wiring (done by Atlas > Battle > Setup Mesopotamia Battle): BossArena.onFightStarted -> Begin,
    /// onVictory -> BossArena.Clear, onDefeat -> BossArena.ResetArena, onUnlocked -> BossArena.Arm.
    /// The fight unlocks when the required nodes of <see cref="battleNode"/> are reached (or right away while
    /// <see cref="ignoreQuestRequirements"/> is on), and winning reaches that node.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class BattleController : MonoBehaviour
    {
        [Header("Content")]
        public BattleDefinition definition;

        [Header("Scene")]
        public BossPuppet boss;
        [Tooltip("Where the boss stands, facing the arena entrance. Defaults to the boss's own transform.")]
        public Transform bossPoint;
        [Tooltip("Where the player goes after losing (outside the arena trigger).")]
        public Transform respawnPoint;
        [Tooltip("Player's distance from the boss during the duel, in metres.")]
        [Min(4f)] public float duelDistance = 9f;
        public TMP_FontAsset titleFont;
        public TMP_FontAsset bodyFont;

        [Header("Quest connection")]
        [Tooltip("LevelDefinition node of this fight. Its required nodes unlock the arena; winning reaches it.")]
        public string battleNode = "battle";
        [Tooltip("TEST: unlocks the fight from the start, without the quests. Turn it off once the quests are done.")]
        public bool ignoreQuestRequirements = true;

        [Header("Testing")]
        [Tooltip("TEST: starts the fight as soon as Play is pressed.")]
        public bool startOnPlay;
        [Tooltip("TEST: gives every fragment and item of the fight, so Lembrar and Itens work without the quests.")]
        public bool grantTestRewards = true;
        [Tooltip("Editor and development builds only: this key starts the fight from anywhere. None = off.")]
        public Key testStartKey = Key.F9;
        [Tooltip("Editor and development builds only: this key plays every attack of this boss in a row, without a fight. None = off.")]
        public Key testAttacksKey = Key.F10;
        [Tooltip("Editor and development builds only: this key plays every battle animation of the player in a row (guard, attack, hit, Remember, victory, defeat), without a fight. None = off.")]
        public Key testPlayerKey = Key.F11;

        [Header("Events")]
        public UnityEvent onUnlocked = new UnityEvent();
        public UnityEvent onBattleStarted = new UnityEvent();
        public UnityEvent onVictory = new UnityEvent();
        public UnityEvent onDefeat = new UnityEvent();

        public bool IsUnlocked { get; private set; }
        public bool InBattle { get; private set; }
        public bool Won { get; private set; }
        public BattleModel Model { get; private set; }
        public BattleHud Hud => hud;
        /// <summary>Display index of the right answer while a question is open (for tests and tools).</summary>
        public int CorrectDisplayIndex { get; private set; } = -1;

        private const float SprintSpeed = 7f;
        private static readonly Color FragmentColor = new Color(0.35f, 0.55f, 1f);
        private static readonly Color HealColor = new Color(0.55f, 1f, 0.7f);

        private PlayerController player;
        private NavigatorFollower navigator;
        private CharacterController body;
        private PlayerCharacterVisual visual;
        private PlayerBattleAnimation moves;
        private PlayerDialogueInteractor interactor;
        private ThirdPersonCameraController exploreCamera;
        private WristPose wrist;
        private LevelSession session;
        private BattleHud hud;
        private BattleVfx vfx;
        private BossSpectacle spectacle;
        private BattleCamera cam;
        private Texture2D portraitTexture;
        private GameObject shieldWall;
        private Vector3 bossHome, duelSpot, forward, right;
        private float savedFov;
        private bool interactorWasEnabled, guardTipShown;

        private BattleDefinition Def => definition;

        // ---------- lifecycle and unlock ----------

        private void Start()
        {
            session = LevelSession.Current;
            player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                body = player.GetComponent<CharacterController>();
                visual = player.GetComponentInChildren<PlayerCharacterVisual>();
                moves = player.GetComponentInChildren<PlayerBattleAnimation>();
                interactor = player.GetComponent<PlayerDialogueInteractor>();
            }
            exploreCamera = FindFirstObjectByType<ThirdPersonCameraController>();
            navigator = FindFirstObjectByType<NavigatorFollower>();

            if (ignoreQuestRequirements) Unlock();
            else if (session != null)
            {
                session.State.NodeReached += OnNodeReached;
                CheckUnlock();
            }
            if (startOnPlay) StartCoroutine(StartWhenReady());
        }

        private void OnDestroy()
        {
            if (session != null) session.State.NodeReached -= OnNodeReached;
            if (InBattle) BattleStatus.Set(false);
            if (portraitTexture != null) Destroy(portraitTexture);
        }

        private void OnNodeReached(string nodeId) => CheckUnlock();

        private void CheckUnlock()
        {
            if (IsUnlocked || session == null || session.Definition == null) return;
            var node = session.Definition.FindNode(battleNode);
            if (node == null) return;
            foreach (var required in node.requiredNodes)
                if (!session.State.HasReached(required)) return;
            Unlock();
        }

        /// <summary>Arms the arena (onUnlocked). Quests can also call this directly.</summary>
        public void Unlock()
        {
            if (IsUnlocked) return;
            IsUnlocked = true;
            onUnlocked?.Invoke();
        }

        private void Update()
        {
            if (InBattle || Keyboard.current == null || !(Application.isEditor || Debug.isDebugBuild)) return;
            if (testStartKey != Key.None && Keyboard.current[testStartKey].wasPressedThisFrame) StartNow();
            else if (testAttacksKey != Key.None && Keyboard.current[testAttacksKey].wasPressedThisFrame) ShowAttacks();
            else if (testPlayerKey != Key.None && Keyboard.current[testPlayerKey].wasPressedThisFrame) ShowPlayerMoves();
        }

        private void LateUpdate()
        {
            if (!InBattle) return;
            if (cam != null) cam.Tick(Time.deltaTime);
            if (navigator != null && !navigator.enabled)
            {
                // Beside the player, off the over-the-shoulder line, with a slow float.
                Vector3 spot = At(duelSpot, 0.3f, -1.6f, 2.25f + Mathf.Sin(Time.time * 1.6f) * 0.08f);
                navigator.transform.position = Vector3.Lerp(navigator.transform.position, spot, 1f - Mathf.Exp(-4f * Time.deltaTime));
            }
        }

        /// <summary>Test shortcut: unlocks, moves the player into the arena and starts the fight.</summary>
        [ContextMenu("Start Battle Now")]
        public void StartNow()
        {
            if (!Application.isPlaying || InBattle) return;
            StartCoroutine(StartWhenReady());
        }

        private IEnumerator StartWhenReady()
        {
            yield return null; // other components finish Start (the arena listens to onUnlocked)
            SkipIntro();
            Unlock();
            ResolveDuelFrame();
            if (player != null) TeleportPlayer(duelSpot, Quaternion.LookRotation(forward));
            // Standing inside the arena trigger starts the fight through BossArena; if nothing is wired, start here.
            for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            if (!InBattle) Begin();
        }

        /// <summary>Test shortcut: every attack of this boss in a row, phase by phase, with no fight and no damage.</summary>
        [ContextMenu("Show All Attacks")]
        public void ShowAttacks()
        {
            if (!Application.isPlaying || InBattle || definition == null || player == null) return;
            StartCoroutine(ShowAttacksRoutine());
        }

        private IEnumerator ShowAttacksRoutine()
        {
            InBattle = true; // the arena must not start the real fight when the player lands in it
            SkipIntro();
            BattleStatus.Set(true);
            Vector3 back = player.transform.position;
            Quaternion facing = player.transform.rotation;
            EnsureRuntime();
            LockPlayer();
            yield return hud.FadeTo(1f, 0.25f);
            BattleFx.Warm();
            PlaceActors();
            cam.Cut(At(duelSpot, -3.3f, 1.55f, 1.9f), At(duelSpot, 6.5f, -1.1f, 1.7f), 50f);
            yield return hud.FadeTo(0f, 0.4f);
            var shown = new HashSet<BossMoveVisual>();
            foreach (var phase in Def.phases)
            foreach (var move in phase.moves)
            {
                if (!shown.Add(move.visual)) continue;
                boss.SetAura(phase.auraColor, 1f);
                yield return ShowMove(move, Recoil);
                hud.HideBanner();
                ShotPlayerTurn(0.8f);
                yield return Wait(1f);
            }
            End();
            TeleportPlayer(back, facing);
        }

        /// <summary>
        /// Test shortcut: the player's battle animations in a row, with this level's outfit and weapon: guard, attack,
        /// a hit taken from the boss's first move, Remember, the victory (the weapon dissolves) and the defeat fall.
        /// No fight, no damage, no quest state.
        /// </summary>
        [ContextMenu("Show Player Animations")]
        public void ShowPlayerMoves()
        {
            if (!Application.isPlaying || InBattle || definition == null || player == null) return;
            StartCoroutine(ShowPlayerMovesRoutine());
        }

        private IEnumerator ShowPlayerMovesRoutine()
        {
            InBattle = true; // the arena must not start the real fight when the player lands in it
            SkipIntro();
            BattleStatus.Set(true);
            Vector3 back = player.transform.position;
            Quaternion facing = player.transform.rotation;
            EnsureRuntime();
            LockPlayer();
            yield return hud.FadeTo(1f, 0.25f);
            BattleFx.Warm();
            PlaceActors();
            if (moves == null) Debug.LogWarning("[Battle] The player has no PlayerBattleAnimation: run Atlas > Player > Set Up Battle Animations In Levels.", this);
            Vector3 Front() => At(duelSpot, 3.1f, 1.7f, 1.55f);
            cam.Cut(Front(), At(duelSpot, 0f, 0f, 1f), 45f);
            yield return hud.FadeTo(0f, 0.4f);

            hud.ShowBanner("Guarda");
            yield return Wait(2.4f);

            hud.ShowBanner("Ataque");
            yield return Strike(() =>
            {
                vfx.Slash(boss.Chest, cam.Camera, Random.Range(-35f, 35f), BattleVfx.Hdr(new Color(1f, 0.9f, 0.7f), 3f));
                vfx.Burst(boss.Chest, BattleVfx.Hdr(new Color(1f, 0.75f, 0.4f), 3f), 26, 7f, 0.18f, 0.5f);
                boss.Hit(player.transform.position, 1f);
                cam.Shake(0.12f, 0.3f);
            });
            if (!RangedAttack) yield return RunTo(duelSpot, SprintSpeed);
            yield return TurnTo(bossHome, 0.25f);
            hud.HideBanner();
            yield return Wait(0.5f);

            var first = Def.phases.Length > 0 && Def.phases[0].moves.Length > 0 ? Def.phases[0].moves[0] : null;
            IEnumerator Hurt()
            {
                vfx.Burst(Chest(duelSpot), BattleVfx.Hdr(new Color(1f, 0.5f, 0.4f), 2.5f), 20, 4.5f, 0.16f, 0.5f);
                if (moves != null) moves.Hit();
                cam.Shake(0.2f, 0.35f);
                yield return Recoil();
            }
            if (first != null) yield return ShowMove(first, Hurt);
            else yield return Hurt();
            hud.HideBanner();
            ShotPlayerTurn(0.8f);
            yield return Wait(1f);

            hud.ShowBanner("Lembrar");
            yield return RememberCast();
            vfx.Burst(boss.Chest, BattleVfx.Hdr(new Color(1f, 0.8f, 0.45f), 3f), 44, 8f, 0.22f, 0.8f);
            boss.Hit(player.transform.position, 1.7f);
            cam.Shake(0.22f, 0.4f);
            yield return Wait(1f);
            hud.HideBanner();

            if (moves != null && (moves.CanWin || moves.HoldsWeapon))
            {
                hud.ShowBanner("Vitória");
                yield return PlayerVictory();
                yield return Wait(0.8f);
                hud.HideBanner();
                // The weapon back in the hand and the guard back on, behind black, for the fall.
                yield return hud.FadeTo(1f, 0.35f);
                moves.Exit();
                yield return null;
                yield return null; // the Animator must see Battle off before it is on again
                moves.Enter();
                cam.Cut(At(duelSpot, -3.3f, 1.55f, 1.9f), At(duelSpot, 6.5f, -1.1f, 1.7f), 50f);
                yield return Wait(0.8f);
                yield return hud.FadeTo(0f, 0.35f);
            }

            hud.ShowBanner("Derrota");
            float fall = moves != null ? moves.Defeat() : 0f;
            FallShot();
            yield return Wait(fall + 2.2f);
            hud.HideBanner();

            yield return hud.FadeTo(1f, 0.5f);
            boss.ResetPose();
            End();
            TeleportPlayer(back, facing);
            yield return hud.FadeTo(0f, 0.5f);
        }

        /// <summary>
        /// A test start can come while the opening cinematic still plays: end it now, or its animation events
        /// (EndIntro, EnableControl) would hand the player and the camera back in the middle of the fight.
        /// </summary>
        private void SkipIntro()
        {
            if (player != null && !player.enabled) player.EndIntro();
            if (exploreCamera != null && exploreCamera.TryGetComponent(out Animator intro) && intro.enabled) exploreCamera.EnableControl();
        }

        /// <summary>Starts the fight. BossArena.onFightStarted calls this.</summary>
        public void Begin()
        {
            if (InBattle) return;
            if (definition == null || player == null)
            {
                Debug.LogError("[Battle] Needs a BattleDefinition and a PlayerController in the scene.", this);
                return;
            }
            StartCoroutine(Run());
        }

        // ---------- flow ----------

        private IEnumerator Run()
        {
            InBattle = true;
            Won = false;
            guardTipShown = false;
            BattleStatus.Set(true);
            onBattleStarted?.Invoke();
            EnsureRuntime();
            LockPlayer();
            Model = new BattleModel(Def, Environment.TickCount, OwnedItems(), FlagOf, VisitedPois(),
                id => session != null && session.State.HasReached(id));
            attempts++;
            firstAttackDone = false;
            hud.SetupBars(Def.bossName, Def.bossBarLabel, Def.playerBarLabel, Model.PhaseMarks(), Model.BossMax, Model.PlayerMax);

            yield return hud.FadeTo(1f, 0.35f);
            BattleFx.Warm(); // the screen is black: the textures of the attacks can take their time
            PlaceActors();
            if (Model.Phase != null) boss.SetAura(Model.Phase.auraColor, 1f);
            StartCoroutine(CapturePortrait(1.2f));
            cam.Cut(At(bossHome, -6.5f, 3.6f, 0.9f), boss.Head, 42f);
            yield return hud.FadeTo(0f, 0.7f);

            cam.Move(At(bossHome, -4.6f, 2.1f, 1.5f), boss.Chest + Vector3.up * 0.3f, 3.4f);
            yield return hud.TitleCard(Def.bossName.ToUpperInvariant(), Def.bossTitle, 1.5f);
            yield return BossSays(Def.introLine);
            hud.HideLine();
            ShotPlayerTurn(1.1f);
            hud.ShowBars(true);
            yield return Wait(0.6f);
            // After a defeat the explanation is not repeated: Navin acknowledges the retry instead.
            if (attempts > 1 && !string.IsNullOrWhiteSpace(Def.retryNavigatorLine)) yield return NavinSays(Def.retryNavigatorLine);
            else yield return NavinSays(Def.tutorialNavigatorLine);
            hud.HideLine();

            while (Model.Outcome == BattleOutcome.Ongoing)
            {
                yield return PlayerTurn();
                if (Model.Outcome == BattleOutcome.Ongoing && Model.PendingQuiz != QuizKind.None) yield return Quizzes();
                if (Model.Outcome != BattleOutcome.Ongoing) break;
                yield return BossTurn();
            }

            if (Model.Outcome == BattleOutcome.Victory) yield return Victory();
            else yield return Defeat();
        }

        private IEnumerator PlayerTurn()
        {
            ShotPlayerTurn(0.9f);
            UpdateStatus();
            yield return Wait(0.55f); // the menu hangs from the player: let the camera arrive first
            while (true)
            {
                int choice = -1;
                var commands = new List<BattleOption>
                {
                    new BattleOption { label = Def.attackName, title = Def.attackName, description = Def.attackDescription },
                    new BattleOption { label = Def.memoryCommandName, title = Def.memoryCommandName, description = Def.memoryCommandDescription,
                        enabled = Model.CanRemember, detail = Count(Model.OwnedMemories().FindAll(m => !Model.IsUsed(m)).Count) },
                    new BattleOption { label = Def.itemCommandName, title = Def.itemCommandName, description = Def.itemCommandDescription,
                        enabled = Model.CanUseItem, detail = Count(Model.OwnedItems().FindAll(i => !Model.IsUsed(i)).Count) },
                };
                if (!Model.CanRemember) commands[1].description += $"\n<color=#C9BFAE><i>{Def.noMemoriesHint}</i></color>";
                yield return hud.Choose(commands, false, true, i => choice = i);

                if (choice == 0)
                {
                    yield return DoAttack();
                    yield break;
                }
                if (choice == 1)
                {
                    var memories = Model.OwnedMemories();
                    var options = memories.ConvertAll(m => new BattleOption
                    {
                        label = m.displayName, title = m.displayName, description = MemoryDescription(m),
                        enabled = !Model.IsUsed(m), detail = Model.IsUsed(m) ? "usado" : "",
                    });
                    int pick = -1;
                    yield return hud.Choose(options, true, false, i => pick = i);
                    if (pick < 0) continue;
                    yield return DoRemember(memories[pick]);
                    yield break;
                }
                if (choice == 2)
                {
                    var items = Model.OwnedItems();
                    var options = items.ConvertAll(it => new BattleOption
                    {
                        label = it.displayName, title = it.displayName, description = it.description,
                        enabled = !Model.IsUsed(it), detail = Model.IsUsed(it) ? "usado" : "",
                    });
                    int pick = -1;
                    yield return hud.Choose(options, true, false, i => pick = i);
                    if (pick < 0) continue;
                    yield return DoItem(items[pick]);
                    yield break;
                }
            }
        }

        private static string Count(int n) => n > 0 ? "×" + n : "";

        private string MemoryDescription(BattleMemory memory)
        {
            string text = memory.description;
            bool? flag = Model.FlagOf(memory);
            if (flag == true && memory.bonusIfFlagTrue != MemoryBonus.None) text += "\n<color=#E0B35F><i>Sua escolha na quest fortalece esta memória.</i></color>";
            else if (flag == false && memory.powerIfFlagFalse < memory.power) text += "\n<color=#D9786B><i>Sua escolha na quest enfraquece esta memória.</i></color>";
            return text;
        }

        // ---------- player actions ----------

        private int attempts;
        private bool firstAttackDone;

        private IEnumerator DoAttack()
        {
            var hit = Model.Attack();
            yield return Strike(() => LandAttack(hit));
            if (!firstAttackDone)
            {
                firstAttackDone = true;
                yield return NavinSays(Def.firstAttackNavigatorLine); // empty line = nothing said
            }
            if (!RangedAttack) yield return RunTo(duelSpot, SprintSpeed);
            yield return TurnTo(bossHome, 0.25f);
        }

        /// <summary>
        /// The defeat: a cut (a move from behind the player would sweep through the falling body) to the front, then a
        /// slow push in on where the body lands, a little ahead of the duel spot.
        /// </summary>
        private void FallShot()
        {
            Vector3 body = At(duelSpot, 0.6f, 0f, 0.4f);
            cam.Cut(At(duelSpot, 3.5f, 2.7f, 2.1f), body, 42f);
            cam.Move(At(duelSpot, 2.7f, 2.1f, 1.7f), body, 2.6f, 42f);
        }

        /// <summary>The bow: the player shoots from the duel spot and does not run back.</summary>
        private bool RangedAttack => moves != null && moves.CanAttack && moves.AttackIsRanged;

        /// <summary>
        /// The player's blow, up to the moment it lands (<paramref name="land"/>) and the clip's follow-through: the
        /// arrow from the duel spot, or the run to the boss and the outfit's own strike. Ends next to the boss for melee.
        /// </summary>
        private IEnumerator Strike(Action land)
        {
            var clip = moves != null && moves.CanAttack ? moves.AttackClip : null;
            bool ranged = clip != null && moves.AttackIsRanged;
            Vector3 mid = Vector3.Lerp(duelSpot, bossHome, 0.5f);
            cam.Move(At(mid, -1.5f, 7.2f, 2.3f), mid + Vector3.up * 1.4f, 0.7f, 50f);
            if (ranged)
            {
                // The bow: shot from the duel spot, the arrow flies the whole way.
                yield return TurnTo(bossHome, 0.2f);
                moves.Attack();
                yield return Wait(clip.release);
                yield return FlyArrow(moves.Projectile, boss.Chest);
                land();
                yield return Wait(Mathf.Max(0.45f, clip.length - clip.release - ArrowFlight));
            }
            else if (clip != null)
            {
                // The outfit's own blow. The clip lunges forward by itself: stop that much short.
                yield return RunTo(Ground(bossHome - forward * (1.1f + boss.Height * 0.22f + clip.forward)), SprintSpeed);
                moves.Attack();
                yield return Wait(Mathf.Max(0f, clip.impact));
                land();
                yield return Wait(Mathf.Max(0.45f, clip.length - clip.impact));
            }
            else
            {
                yield return RunTo(Ground(bossHome - forward * (1.1f + boss.Height * 0.22f)), SprintSpeed);
                land();
                yield return Wait(0.45f);
            }
        }

        private void LandAttack(BattleHit hit)
        {
            vfx.Slash(boss.Chest, cam.Camera, Random.Range(-35f, 35f), BattleVfx.Hdr(new Color(1f, 0.9f, 0.7f), 3f));
            vfx.Burst(boss.Chest, BattleVfx.Hdr(new Color(1f, 0.75f, 0.4f), 3f), 26, 7f, 0.18f, 0.5f);
            boss.Hit(player.transform.position, 1f);
            cam.Shake(0.12f, 0.3f);
            hud.PopNumber(boss.Chest + Vector3.up * 0.5f, hit.damage.ToString(), 0);
            if (hit.blocked > 0) hud.PopNumber(boss.Chest - Vector3.up * 0.3f, $"muralha −{hit.blocked}", 4);
            hud.SetBoss(Model.Boss, Model.BossMax);
        }

        private const float ArrowFlight = 0.22f;

        /// <summary>
        /// A copy of the arrow leaves the string where the animation lets go of it and flies to the target, point first
        /// (the animator's own arrow is hidden meanwhile and comes back nocked).
        /// </summary>
        private IEnumerator FlyArrow(Transform arrow, Vector3 target)
        {
            if (arrow == null) yield break;
            var copy = Instantiate(arrow.gameObject, arrow.position, arrow.rotation);
            copy.name = "Flying Arrow";
            copy.transform.localScale = arrow.lossyScale;
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            foreach (var c in copy.GetComponentsInChildren<Collider>(true)) Destroy(c);
            // Point first: the arrow's long axis, turned to whichever end already faces the target.
            Vector3 start = copy.transform.position, path = target - start;
            var mesh = copy.GetComponentInChildren<MeshFilter>();
            Vector3 size = mesh != null && mesh.sharedMesh != null ? mesh.sharedMesh.bounds.size : Vector3.up;
            Vector3 axis = size.x >= size.y && size.x >= size.z ? Vector3.right : size.y >= size.z ? Vector3.up : Vector3.forward;
            Vector3 along = (mesh != null ? mesh.transform : copy.transform).TransformDirection(axis);
            if (Vector3.Dot(along, path) < 0f) along = -along;
            Quaternion aim = Quaternion.FromToRotation(along, path.normalized) * copy.transform.rotation;
            Color trail = BattleVfx.Hdr(new Color(1f, 0.85f, 0.6f), 2.2f);
            for (float t = 0f; t < ArrowFlight; t += Time.deltaTime)
            {
                float k = t / ArrowFlight;
                copy.transform.position = Vector3.Lerp(start, target, k) + Vector3.up * (0.25f * 4f * k * (1f - k));
                copy.transform.rotation = Quaternion.Slerp(copy.transform.rotation, aim, 1f - Mathf.Exp(-30f * Time.deltaTime));
                vfx.Streak(copy.transform.position, -path.normalized * 2f, trail, 0.12f, 0.25f);
                yield return null;
            }
            Destroy(copy);
        }

        /// <summary>
        /// The bracelet comes up and the memory flies to the boss: the animator's Remember when there is one (raised,
        /// then let go on the push forward), otherwise the pause menu's arm pose. Ends as the memory reaches the boss.
        /// </summary>
        private IEnumerator RememberCast()
        {
            cam.Move(At(duelSpot, -2.4f, 1.2f, 1.25f), At(duelSpot, 6f, -0.4f, 2.6f), 0.7f, 48f);
            var clip = moves != null && moves.CanRemember ? moves.RememberClip : null;
            if (clip != null) moves.Remember();
            else if (wrist != null) wrist.Raise(true);
            yield return Wait(clip != null ? Mathf.Max(0.2f, clip.raised) : 0.5f);
            vfx.Burst(Bracelet(), BattleVfx.Hdr(FragmentColor, 3f), 18, 1.6f, 0.12f, 0.6f);
            vfx.Rise(duelSpot, BattleVfx.Hdr(FragmentColor, 2f), 26, 0.7f);
            vfx.Ring(duelSpot, BattleVfx.Hdr(FragmentColor, 2f), 1.8f, 0.6f);
            yield return Wait(clip != null ? Mathf.Max(0.2f, clip.release - clip.raised) : 0.35f);
            Vector3 bracelet = Bracelet();
            yield return vfx.Projectile(bracelet + (clip != null ? forward * 0.15f : Vector3.up * 0.25f), boss.Chest, FragmentColor, 0.55f, 1.6f);
            if (wrist != null) wrist.Raise(false);
        }

        private IEnumerator DoRemember(BattleMemory memory)
        {
            var hit = Model.Remember(memory);
            hud.ShowBanner(memory.displayName);
            yield return RememberCast();

            vfx.Burst(boss.Chest, BattleVfx.Hdr(new Color(1f, 0.8f, 0.45f), 3f), 44, 8f, 0.22f, 0.8f);
            vfx.Ring(bossHome, BattleVfx.Hdr(FragmentColor, 2f), 5f, 0.7f);
            boss.Hit(player.transform.position, 1.7f);
            cam.Shake(0.22f, 0.4f);
            hud.PopNumber(boss.Chest + Vector3.up * 0.7f, hit.damage.ToString(), hit.strong || hit.boosted ? 1 : 0);
            if (hit.blocked > 0) hud.PopNumber(boss.Chest - Vector3.up * 0.3f, $"muralha −{hit.blocked}", 4);
            hud.SetBoss(Model.Boss, Model.BossMax);
            yield return Wait(0.7f);
            hud.HideBanner();

            if (hit.strong && memory.bonusIfFlagTrue == MemoryBonus.ExtraPower)
                yield return NavinSays(memory.bonusLine); // the decision pays off: Navin says why the hit was strong
            if (hit.assistDamage > 0)
            {
                yield return NavinSays(memory.bonusLine);
                for (int side = -1; side <= 1; side += 2)
                    StartCoroutine(vfx.Projectile(At(duelSpot, 1.5f, side * 5f, 0.6f), boss.Chest, new Color(0.75f, 0.9f, 0.5f), 0.7f, 2.4f));
                yield return vfx.Projectile(At(duelSpot, -1f, 0f, 0.6f), boss.Chest, new Color(0.75f, 0.9f, 0.5f), 0.75f, 3f);
                boss.Hit(player.transform.position, 1f);
                vfx.Burst(boss.Chest, BattleVfx.Hdr(new Color(0.8f, 1f, 0.6f), 2.5f), 24, 6f, 0.18f, 0.6f);
                hud.PopNumber(boss.Chest + Vector3.up * 0.4f, hit.assistDamage.ToString(), 0);
                hud.SetBoss(Model.Boss, Model.BossMax);
                yield return Wait(0.6f);
            }
            if (hit.heal > 0)
            {
                yield return NavinSays(memory.bonusLine);
                vfx.Rise(duelSpot, BattleVfx.Hdr(HealColor, 2f), 40, 0.7f);
                hud.PopNumber(player.transform.position + Vector3.up * 2.1f, "+" + hit.heal, 2);
                hud.SetPlayer(Model.Player, Model.PlayerMax);
                yield return Wait(0.5f);
            }
            if (hit.shieldRaised)
            {
                // Guard: the ally from the quest takes a place beside the player; their shield takes the next blow.
                yield return NavinSays(memory.bonusLine);
                vfx.Ring(duelSpot, BattleVfx.Hdr(BattleHud.Gold, 2.4f), 2.4f, 0.7f);
                vfx.Rise(At(duelSpot, 0.6f, 1.1f, 0f), BattleVfx.Hdr(BattleHud.Gold, 2f), 30, 0.6f);
                if (shieldWall != null) Destroy(shieldWall);
                shieldWall = vfx.Aspis(Ground(duelSpot + forward * 1.1f + right * 0.5f), forward);
                yield return Wait(0.5f);
                UpdateStatus();
            }
            if (hit.counterDamage > 0)
            {
                yield return BossSays(memory.counterLine);
                bool hurting = true;
                IEnumerator Counter()
                {
                    yield return HurtPlayer(hit.counterDamage, false);
                    hurting = false;
                }
                yield return spectacle.Counter(Stage(), () => StartCoroutine(Counter()));
                while (hurting) yield return null;
            }
            hud.HideLine();
        }

        /// <summary>The bracelet on the left forearm, wherever the arm is now.</summary>
        private Vector3 Bracelet()
        {
            var rig = moves != null ? moves.Animator : null;
            if (rig != null && rig.isHuman && rig.GetBoneTransform(HumanBodyBones.LeftLowerArm) is Transform fore
                && rig.GetBoneTransform(HumanBodyBones.LeftHand) is Transform hand)
                return Vector3.Lerp(fore.position, hand.position, 0.8f);
            return wrist != null && wrist.IsReady ? wrist.BraceletTarget : Chest(player.transform.position);
        }

        private IEnumerator DoItem(BattleItem item)
        {
            var hit = Model.UseItem(item);
            cam.Move(At(duelSpot, 2.8f, 2f, 1.6f), Chest(duelSpot) - Vector3.up * 0.2f, 0.7f, 42f);
            hud.ShowBanner(item.displayName);
            yield return Wait(0.5f);
            switch (item.effect)
            {
                case BattleItemEffect.Heal:
                    vfx.Rise(duelSpot, BattleVfx.Hdr(HealColor, 2f), 44, 0.7f);
                    hud.PopNumber(player.transform.position + Vector3.up * 2.1f, "+" + hit.heal, 2);
                    hud.SetPlayer(Model.Player, Model.PlayerMax);
                    break;
                case BattleItemEffect.Shield:
                    if (shieldWall != null) Destroy(shieldWall);
                    shieldWall = vfx.ShieldWall(Ground(duelSpot + forward * 1.3f), forward);
                    break;
                case BattleItemEffect.Boost:
                    vfx.Ring(duelSpot, BattleVfx.Hdr(BattleHud.Gold, 2.5f), 2.2f, 0.7f);
                    vfx.Rise(duelSpot, BattleVfx.Hdr(BattleHud.Gold, 2f), 30, 0.5f);
                    break;
            }
            yield return Wait(1f);
            hud.HideBanner();
            UpdateStatus();
        }

        // ---------- boss ----------

        private IEnumerator BossTurn()
        {
            UpdateStatus();
            var turn = Model.BossAct();
            var move = turn.move;
            yield return ShowMove(move, () => HurtPlayer(turn.damage, turn.shielded));
            hud.HideBanner();
            UpdateStatus();
            if (move.guardPercent > 0 && !guardTipShown)
            {
                guardTipShown = true;
                yield return NavinSays($"Ele ergueu a {move.name}: seu próximo golpe vai perder força.");
                hud.HideLine();
            }
            yield return Wait(0.3f);
        }

        /// <summary>
        /// The whole show of one boss move: announced while the boss gathers power, performed, and
        /// <paramref name="onHit"/> started on the frame the blow lands. Ends when both are over.
        /// </summary>
        private IEnumerator ShowMove(BossMove move, Func<IEnumerator> onHit)
        {
            var stage = Stage();
            spectacle.BeginCharge(move.visual, stage);
            hud.ShowBanner(move.name);
            yield return Wait(0.7f);
            if (!string.IsNullOrWhiteSpace(move.line)) yield return BossSays(move.line, 1.2f);
            hud.HideLine();

            bool hurting = false;
            IEnumerator Hit()
            {
                hurting = true;
                if (onHit != null) yield return onHit();
                hurting = false;
            }
            yield return spectacle.Perform(move.visual, stage, () => StartCoroutine(Hit()));
            while (hurting) yield return null;
        }

        private DuelStage Stage() => new DuelStage
        {
            bossHome = bossHome, duelSpot = duelSpot, forward = forward, right = right, distance = duelDistance,
            boss = boss, cam = cam, ground = Ground,
            aura = Model != null && Model.Phase != null ? Model.Phase.auraColor : new Color(1f, 0.78f, 0.4f),
        };

        private IEnumerator HurtPlayer(int damage, bool shielded)
        {
            Vector3 chest = Chest(duelSpot);
            if (shielded)
            {
                vfx.Shatter(shieldWall);
                shieldWall = null;
                hud.PopNumber(chest + Vector3.up * 0.3f, "bloqueado", 4);
                cam.Shake(0.08f, 0.2f);
                yield return Wait(0.6f);
                yield break;
            }
            vfx.Burst(chest, BattleVfx.Hdr(new Color(1f, 0.5f, 0.4f), 2.5f), 20, 4.5f, 0.16f, 0.5f);
            if (moves != null) moves.Hit();
            hud.PopNumber(chest + Vector3.up * 0.4f, damage.ToString(), 3);
            hud.SetPlayer(Model.Player, Model.PlayerMax);
            cam.Shake(0.2f, 0.35f);
            yield return Recoil();
        }

        private IEnumerator Recoil()
        {
            Transform t = player.transform;
            Vector3 start = duelSpot;
            // With the animator's Hit the body already flinches: the push is only the blow's weight.
            float push = moves != null && moves.InBattle ? 0.2f : 0.45f;
            yield return Animate(0.09f, k => t.position = start - forward * push * k);
            yield return Animate(0.45f, k => t.position = start - forward * push * (1f - k * k * (3f - 2f * k)));
            t.position = start;
        }

        // ---------- quiz ----------

        private IEnumerator Quizzes()
        {
            while (Model.PendingQuiz != QuizKind.None && Model.Outcome == BattleOutcome.Ongoing)
            {
                var kind = Model.PendingQuiz;
                int phase = Model.PhaseIndex;
                ShotQuiz(1f);
                if (kind == QuizKind.PhaseChange) yield return boss.Stagger(Model.Phase != null ? Model.Phase.auraColor : Color.white);
                string intro = kind == QuizKind.Final ? Def.finalQuestionLine : Def.phases[phase + 1].quizLine;
                yield return BossSays(intro);
                hud.HideLine();

                int total = Model.QuizLength, number = 0;
                while (Model.PendingQuiz == kind && Model.PhaseIndex == phase && Model.Outcome == BattleOutcome.Ongoing)
                {
                    if (number > 0) ShotQuiz(0.8f);
                    var question = Model.NextQuestion();
                    if (question == null) break;
                    number++;
                    var order = Model.AnswerOrder(question);
                    var answers = new List<string>();
                    foreach (int i in order) answers.Add(question.answers[i]);
                    int correct = Array.IndexOf(order, question.correctIndex);
                    CorrectDisplayIndex = correct;
                    string header = kind == QuizKind.Final ? "ÚLTIMA PERGUNTA" : $"PROVA DE MEMÓRIA  ·  {number} / {total}";
                    int chosen = 0;
                    yield return hud.AskQuestion(header, question.question, answers, i => chosen = i);
                    CorrectDisplayIndex = -1;
                    var result = Model.Answer(question, order[chosen]);

                    string navin = $"<color=#9FEFFF><b>{NavigatorPersona.Name}:</b></color> ";
                    string feedback = result.correct
                        ? navin + "Isso! " + question.explanation
                        : navin + $"A resposta é <b>{question.answers[question.correctIndex]}</b>. {question.explanation}";
                    yield return hud.RevealAnswer(chosen, correct, feedback, 0.6f);
                    hud.HideQuiz();

                    if (result.correct) yield return MemoryStrike(result);
                    else
                    {
                        yield return BossSays(Def.wrongLine, 1.6f);
                        if (result.recovered > 0)
                        {
                            hud.SetBoss(Model.Boss, Model.BossMax);
                            boss.SetAura(Model.Phase != null ? Model.Phase.auraColor : Color.white, 1.8f);
                            yield return NavinSays(Def.bossRecoveredNavigatorLine);
                        }
                    }
                    hud.HideLine();
                }

                if (Model.Outcome != BattleOutcome.Ongoing) yield break;
                if (Model.PhaseIndex != phase && Model.Phase != null)
                {
                    cam.Move(At(bossHome, -6f, 2.4f, 1.6f), boss.Chest, 0.8f, 44f);
                    yield return boss.Stagger(Model.Phase.auraColor);
                    yield return BossSays(Model.Phase.openingLine);
                    hud.HideLine();
                }
            }
        }

        /// <summary>A right answer: the memory hits the boss hard.</summary>
        private IEnumerator MemoryStrike(AnswerResult result)
        {
            cam.Move(At(bossHome, -4.2f, 2.2f, 1.1f), boss.Chest + Vector3.up * 0.2f, 0.45f, 44f);
            yield return Wait(0.35f);
            Color gold = new Color(1f, 0.82f, 0.45f);
            vfx.Rise(bossHome, BattleVfx.Hdr(gold, 2.5f), 50, 1.5f);
            yield return vfx.Projectile(At(duelSpot, 0f, 0f, 3.5f), boss.Chest, gold, 0.45f, 2.5f);
            vfx.Burst(boss.Chest, BattleVfx.Hdr(gold, 3.5f), 60, 9f, 0.24f, 0.9f);
            vfx.Ring(bossHome, BattleVfx.Hdr(gold, 2.5f), 7f, 0.8f);
            vfx.Slash(boss.Chest, cam.Camera, 20f, BattleVfx.Hdr(gold, 3f), 3.4f);
            boss.Hit(player.transform.position, result.decisive ? 3f : 2.2f);
            cam.Shake(0.3f, 0.5f);
            if (result.damage > 0 || result.decisive)
                hud.PopNumber(boss.Head, result.decisive ? "MEMÓRIA!" : result.damage.ToString(), 1);
            hud.SetBoss(Model.Boss, Model.BossMax);
            if (result.heal > 0)
            {
                hud.PopNumber(player.transform.position + Vector3.up * 2.1f, "+" + result.heal, 2);
                hud.SetPlayer(Model.Player, Model.PlayerMax);
            }
            yield return Wait(0.8f);
            if (!result.decisive) yield return BossSays(Def.correctLine, 1.4f);
        }

        // ---------- endings ----------

        private IEnumerator Victory()
        {
            hud.HideMenu();
            cam.Cut(At(bossHome, -6.5f, -3.2f, 1.7f), boss.Chest, 44f);
            cam.Move(At(bossHome, -6f, 3.4f, 2.2f), boss.Chest, 6f);
            yield return boss.Defeat();
            hud.ShowBars(false);
            if (moves != null && (moves.CanWin || moves.HoldsWeapon))
            {
                yield return PlayerVictory();
                Vector3 mid = Vector3.Lerp(duelSpot, bossHome, 0.5f);
                cam.Move(At(mid, -1.5f, 7.2f, 2.3f), mid + Vector3.up * 1.4f, 1.4f, 50f); // both of them for the last words
            }
            yield return BossSays(Def.victoryLine);
            yield return NavinSays(Def.navigatorVictoryLine);
            hud.HideLine();
            Debug.Log($"[Battle] Won. Questions right: {Model.CorrectAnswers} of {Model.QuestionsAsked}.");
            yield return hud.TitleCard("MEMÓRIA RESTAURADA", $"{Model.CorrectAnswers} de {Model.QuestionsAsked} perguntas certas", 2.2f);
            Won = true;
            // Spent consumables are gone for good; the fight is over.
            if (session != null)
                foreach (var used in Model.UsedItems) session.State.RemoveItem(used.itemId);
            if (session != null) session.ReachNode(battleNode);
            End();
            // The beaten king leaves the arena: the one the story meets next (reached `battle`) stands elsewhere,
            // and two of him in the world at once is wrong. Defeat keeps him here for the retry.
            boss.gameObject.SetActive(false);
            onVictory?.Invoke();
        }

        private const float WeaponFade = 0.8f;

        /// <summary>
        /// The fight is won: the weapon has done what it was for and comes apart into light in the hand, then the
        /// shared salute plays with empty hands (it was animated without a weapon, the same for every outfit).
        /// </summary>
        private IEnumerator PlayerVictory()
        {
            bool weapon = moves.HoldsWeapon;
            Vector3 face = At(duelSpot, 0f, 0f, 1.15f);
            cam.Cut(At(duelSpot, 2.5f, 1.3f, 1.45f), face, 40f);
            cam.Move(At(duelSpot, 2.1f, 1.05f, 1.4f), face, 3.2f, 40f);
            if (weapon) StartCoroutine(DissolveWeapons(WeaponFade));
            yield return Wait(weapon ? WeaponFade * 0.5f : 0.2f);
            float salute = moves.Victory();
            yield return Wait(Mathf.Max(weapon ? WeaponFade * 0.5f : 0f, salute) + 0.6f);
        }

        private IEnumerator DissolveWeapons(float seconds)
        {
            Color light = BattleVfx.Hdr(Color.Lerp(FragmentColor, Color.white, 0.35f), 2.2f);
            foreach (var (from, to) in moves.HeldSegments())
                vfx.Burst(Vector3.Lerp(from, to, 0.5f), light, 12, 0.9f, 0.07f, 0.5f);
            moves.Vanish(seconds);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                foreach (var (from, to) in moves.HeldSegments())
                    vfx.Dissolve(from, to, light, 3);
                yield return null;
            }
        }

        private IEnumerator Defeat()
        {
            hud.HideMenu();
            // The animator's fall when there is one (the weapons drop as the knees give way): the camera looks down
            // at where the body lands, a little ahead of the duel spot, and the boss speaks once it is on the ground.
            float fall = moves != null ? moves.Defeat() : 0f;
            if (fall > 0f)
            {
                FallShot();
                yield return Wait(fall);
            }
            else cam.Move(At(duelSpot, 2.6f, 2.2f, 1.3f), Chest(duelSpot), 0.8f, 42f);
            yield return BossSays(Def.defeatLine);
            yield return NavinSays(Def.navigatorDefeatLine);
            hud.HideLine();
            yield return hud.FadeTo(1f, 0.9f);
            Debug.Log($"[Battle] Lost. Questions right: {Model.CorrectAnswers} of {Model.QuestionsAsked}.");
            boss.ResetPose();
            if (respawnPoint != null) TeleportPlayer(Ground(respawnPoint.position), Quaternion.LookRotation(forward));
            End();
            onDefeat?.Invoke();
            yield return hud.FadeTo(0f, 0.9f);
        }

        private void End()
        {
            hud.ShowBars(false);
            hud.HideMenu();
            hud.HideQuiz();
            hud.HideLine();
            hud.HideBanner();
            vfx.Screen.Clear();
            if (shieldWall != null) Destroy(shieldWall);
            UnlockPlayer();
            InBattle = false;
            BattleStatus.Set(false);
        }

        // ---------- lines ----------

        private IEnumerator BossSays(string text, float hold = -1f) => hud.Say(Def.bossName, text, BattleHud.Gold, hold);
        private IEnumerator NavinSays(string text, float hold = -1f) => hud.Say(NavigatorPersona.Name, text, BattleHud.NavinColor, hold);

        private void UpdateStatus()
        {
            var parts = new List<string>();
            if (Model.Shielded) parts.Add(Def.shieldStatus);
            if (Model.Boost > 0) parts.Add(string.Format(Def.boostStatus, Model.Boost));
            if (Model.GuardPercent > 0) parts.Add($"Muralha do rei: −{Model.GuardPercent}% no seu golpe");
            hud.SetStatus(string.Join("\n", parts));
        }

        // ---------- quest data ----------

        private IEnumerable<string> OwnedItems()
        {
            var items = new HashSet<string>();
            if (session != null) items.UnionWith(session.State.items);
            if (grantTestRewards)
            {
                foreach (var m in Def.memories) if (m != null) items.Add(m.itemId);
                foreach (var i in Def.items) if (i != null) items.Add(i.itemId);
            }
            return items;
        }

        private bool? FlagOf(string flag)
        {
            if (session != null && session.State.flags.TryGetValue(flag, out bool value)) return value;
            return null;
        }

        private IEnumerable<string> VisitedPois()
        {
            var ids = new List<string>();
            if (session != null) foreach (var poi in session.State.visitedPois) ids.Add(poi.id);
            return ids;
        }

        // ---------- scene ----------

        private void EnsureRuntime()
        {
            if (hud == null)
            {
                hud = new GameObject("Battle HUD").AddComponent<BattleHud>();
                hud.transform.SetParent(transform, false);
                hud.Build(titleFont, bodyFont);
                hud.menuAnchor = MenuAnchor;
            }
            if (vfx == null)
            {
                vfx = new GameObject("Battle VFX").AddComponent<BattleVfx>();
                vfx.transform.SetParent(transform, false);
                spectacle = new BossSpectacle(vfx);
            }
            if (boss == null) boss = PlaceholderBoss();
            var camera = exploreCamera != null ? exploreCamera.GetComponent<Camera>() : Camera.main;
            cam = new BattleCamera(camera);
            hud.worldCamera = camera;
        }

        private Vector2? MenuAnchor()
        {
            var camera = cam?.Camera;
            if (camera == null || player == null) return null;
            Vector3 screen = camera.WorldToScreenPoint(player.transform.position + Vector3.up * 1.45f + right * 0.55f);
            return screen.z > 0f ? (Vector2)screen : (Vector2?)null;
        }

        private BossPuppet PlaceholderBoss()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "Boss (missing model)";
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = new Vector3(1.2f, 1.6f, 1.2f);
            var anchor = new GameObject("Boss").transform;
            anchor.position = bossPoint != null ? bossPoint.position : transform.position;
            go.transform.SetParent(anchor, false);
            go.transform.localPosition = Vector3.up * 1.6f;
            Debug.LogWarning("[Battle] No boss assigned; using a capsule.", this);
            return anchor.gameObject.AddComponent<BossPuppet>();
        }

        private void ResolveDuelFrame()
        {
            Transform point = bossPoint != null ? bossPoint : boss != null ? boss.transform : transform;
            bossHome = point.position;
            forward = Vector3.ProjectOnPlane(-point.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            right = Vector3.Cross(Vector3.up, forward);
            duelSpot = Ground(bossHome - forward * duelDistance);
        }

        private void PlaceActors()
        {
            ResolveDuelFrame();
            TeleportPlayer(duelSpot, Quaternion.LookRotation(forward));
            boss.SetHome(bossHome, Quaternion.LookRotation(-forward));
            boss.ResetPose();
            if (Physics.Raycast(duelSpot + Vector3.up + forward * 2f, Vector3.down, out var floor, 4f, ~0, QueryTriggerInteraction.Ignore)
                && floor.collider.TryGetComponent(out Renderer tiles) && FloorMaterial(floor, tiles) is Material tile)
                vfx.TakeGround(BattleFx.AverageColor(tile));
        }

        /// <summary>The material under the hit: the arenas are merged meshes with one material per submesh.</summary>
        private static Material FloorMaterial(RaycastHit hit, Renderer renderer)
        {
            var materials = renderer.sharedMaterials;
            if (hit.collider is MeshCollider shape && shape.sharedMesh != null && hit.triangleIndex >= 0)
            {
                int index = hit.triangleIndex * 3;
                for (int i = 0; i < shape.sharedMesh.subMeshCount && i < materials.Length; i++)
                {
                    var part = shape.sharedMesh.GetSubMesh(i);
                    if (index >= part.indexStart && index < part.indexStart + part.indexCount && materials[i] != null) return materials[i];
                }
            }
            return renderer.sharedMaterial;
        }

        private void LockPlayer()
        {
            // Disable the interactor before flagging the player, so its OnDisable does not undo the flag.
            if (interactor != null)
            {
                interactorWasEnabled = interactor.enabled;
                interactor.enabled = false;
            }
            player.SetDialogueActive(true);
            player.ScriptedControl = true;
            if (body != null) body.enabled = false;
            if (!player.TryGetComponent(out wrist)) wrist = player.gameObject.AddComponent<WristPose>();
            SetRunSpeed(0f);
            if (moves != null) moves.Enter(); // guard stance, weapon in hand

            var camera = exploreCamera != null ? exploreCamera.GetComponent<Camera>() : Camera.main;
            savedFov = camera != null ? camera.fieldOfView : 60f;
            if (exploreCamera != null)
            {
                exploreCamera.SetDialogueActive(true); // unlocks the cursor and remembers its state
                exploreCamera.enabled = false;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (navigator != null) navigator.enabled = false;
        }

        private void UnlockPlayer()
        {
            if (wrist != null) wrist.Raise(false);
            if (moves != null) moves.Exit();
            SetRunSpeed(-1f);
            if (body != null) body.enabled = true;
            player.ScriptedControl = false;
            player.SetDialogueActive(false);
            if (interactor != null) interactor.enabled = interactorWasEnabled;
            if (cam?.Camera != null) cam.Camera.fieldOfView = savedFov;
            if (exploreCamera != null)
            {
                exploreCamera.enabled = true;
                exploreCamera.SetDialogueActive(false); // eases back to the orbit and restores the cursor
            }
            if (navigator != null) navigator.enabled = true;
        }

        /// <summary>Drives the run animation without PlayerController. Negative = hand control back.</summary>
        private void SetRunSpeed(float metresPerSecond)
        {
            if (visual != null) visual.ScriptedSpeed = metresPerSecond;
            else if (player.Animator != null && player.Animator.runtimeAnimatorController != null)
                player.Animator.SetFloat(player.speedParam, Mathf.Max(0f, metresPerSecond) / Mathf.Max(0.01f, player.WalkSpeed));
        }

        private void TeleportPlayer(Vector3 position, Quaternion rotation)
        {
            bool wasEnabled = body != null && body.enabled;
            if (wasEnabled) body.enabled = false;
            player.transform.SetPositionAndRotation(position, rotation);
            if (wasEnabled) body.enabled = true;
        }

        private IEnumerator RunTo(Vector3 target, float speed)
        {
            Transform t = player.transform;
            float current = 0f;
            while (true)
            {
                Vector3 delta = Vector3.ProjectOnPlane(target - t.position, Vector3.up);
                float distance = delta.magnitude;
                if (distance < 0.05f) break;
                current = Mathf.MoveTowards(current, speed, speed * 6f * Time.deltaTime);
                Vector3 direction = delta / distance;
                Vector3 next = t.position + direction * Mathf.Min(distance, current * Time.deltaTime);
                next.y = Mathf.Lerp(t.position.y, Ground(next).y, 1f - Mathf.Exp(-20f * Time.deltaTime));
                t.position = next;
                t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(direction), 1f - Mathf.Exp(-16f * Time.deltaTime));
                SetRunSpeed(current);
                yield return null;
            }
            t.position = Ground(target);
            SetRunSpeed(0f);
        }

        private IEnumerator TurnTo(Vector3 lookAt, float seconds)
        {
            Transform t = player.transform;
            Vector3 direction = Vector3.ProjectOnPlane(lookAt - t.position, Vector3.up);
            if (direction.sqrMagnitude < 0.01f) yield break;
            Quaternion from = t.rotation, to = Quaternion.LookRotation(direction);
            yield return Animate(seconds, k => t.rotation = Quaternion.Slerp(from, to, k * k * (3f - 2f * k)));
        }

        /// <summary>
        /// Snapshot of the player's face for the HUD card. Taken a moment after the teleport: until the character
        /// is skinned at its new place, its bounds are stale and a normal camera would cull it.
        /// </summary>
        private IEnumerator CapturePortrait(float delay)
        {
            yield return Wait(delay);
            var rig = visual != null ? visual.Animator : player.Animator;
            Transform head = rig != null && rig.isHuman ? rig.GetBoneTransform(HumanBodyBones.Head) : null;
            if (head == null) yield break;
            var target = RenderTexture.GetTemporary(256, 256, 24, RenderTextureFormat.ARGB32);
            var go = new GameObject("Portrait Camera");
            var c = go.AddComponent<Camera>();
            c.enabled = false; // renders once, below, never in the frame's own loop
            c.targetTexture = target;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0f, 0f, 0f, 0f);
            c.fieldOfView = 30f;
            c.nearClipPlane = 0.05f;
            c.farClipPlane = 1.8f;
            Vector3 face = head.position + Vector3.up * 0.07f;
            Transform t = player.transform;
            go.transform.position = face + t.forward * 0.95f + t.right * 0.35f + Vector3.up * 0.04f;
            go.transform.LookAt(face);
            // Cull with a frustum that contains everything; the far plane still keeps the background out.
            c.cullingMatrix = Matrix4x4.Ortho(-1000f, 1000f, -1000f, 1000f, 0.01f, 1000f) * c.worldToCameraMatrix;
            c.enabled = true; // URP draws nothing for a disabled camera
            c.Render();
            c.enabled = false;
            // Keep a still copy: the card shows one picture, and a camera target does not survive reliably.
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            if (portraitTexture == null) portraitTexture = new Texture2D(256, 256, TextureFormat.RGBA32, false) { name = "Battle Portrait" };
            portraitTexture.ReadPixels(new Rect(0f, 0f, 256f, 256f), 0, 0);
            portraitTexture.Apply();
            RenderTexture.active = previous;
            c.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Destroy(go);
            hud.SetPortrait(portraitTexture);
        }

        private void ShotQuiz(float seconds) =>
            cam.Move(At(bossHome, -6.2f, -0.4f, 1.5f), At(bossHome, 0f, -2.3f, boss.Height * 0.68f), seconds, 40f);

        private void ShotPlayerTurn(float seconds) =>
            cam.Move(At(duelSpot, -3.3f, 1.55f, 1.9f), At(duelSpot, 6.5f, -1.1f, 1.7f), seconds, 50f);

        private Vector3 At(Vector3 origin, float along, float side, float up) => origin + forward * along + right * side + Vector3.up * up;
        private static Vector3 Chest(Vector3 feet) => feet + Vector3.up * 1.3f;

        private Vector3 Ground(Vector3 point)
        {
            var hits = Physics.RaycastAll(point + Vector3.up * 3f, Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            Vector3 result = point;
            foreach (var hit in hits)
            {
                if (player != null && hit.transform.IsChildOf(player.transform)) continue;
                if (boss != null && hit.transform.IsChildOf(boss.transform)) continue;
                if (hit.distance < best)
                {
                    best = hit.distance;
                    result = hit.point;
                }
            }
            return result;
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        private static IEnumerator Animate(float seconds, Action<float> step)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                step(Mathf.Clamp01(t / seconds));
                yield return null;
            }
            step(1f);
        }
    }
}
