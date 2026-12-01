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
        private PlayerDialogueInteractor interactor;
        private ThirdPersonCameraController exploreCamera;
        private WristPose wrist;
        private LevelSession session;
        private BattleHud hud;
        private BattleVfx vfx;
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
            if (InBattle || testStartKey == Key.None || Keyboard.current == null) return;
            if ((Application.isEditor || Debug.isDebugBuild) && Keyboard.current[testStartKey].wasPressedThisFrame) StartNow();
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
            Vector3 strike = Ground(bossHome - forward * (1.1f + boss.Height * 0.22f));
            Vector3 mid = Vector3.Lerp(duelSpot, bossHome, 0.5f);
            cam.Move(At(mid, -1.5f, 7.2f, 2.3f), mid + Vector3.up * 1.4f, 0.7f, 50f);
            yield return RunTo(strike, SprintSpeed);

            vfx.Slash(boss.Chest, cam.Camera, Random.Range(-35f, 35f), BattleVfx.Hdr(new Color(1f, 0.9f, 0.7f), 3f));
            vfx.Burst(boss.Chest, BattleVfx.Hdr(new Color(1f, 0.75f, 0.4f), 3f), 26, 7f, 0.18f, 0.5f);
            boss.Hit(player.transform.position, 1f);
            cam.Shake(0.12f, 0.3f);
            hud.PopNumber(boss.Chest + Vector3.up * 0.5f, hit.damage.ToString(), 0);
            if (hit.blocked > 0) hud.PopNumber(boss.Chest - Vector3.up * 0.3f, $"muralha −{hit.blocked}", 4);
            hud.SetBoss(Model.Boss, Model.BossMax);
            yield return Wait(0.45f);
            if (!firstAttackDone)
            {
                firstAttackDone = true;
                yield return NavinSays(Def.firstAttackNavigatorLine); // empty line = nothing said
            }
            yield return RunTo(duelSpot, SprintSpeed);
            yield return TurnTo(bossHome, 0.25f);
        }

        private IEnumerator DoRemember(BattleMemory memory)
        {
            var hit = Model.Remember(memory);
            cam.Move(At(duelSpot, -2.4f, 1.2f, 1.25f), At(duelSpot, 6f, -0.4f, 2.6f), 0.7f, 48f);
            hud.ShowBanner(memory.displayName);
            if (wrist != null) wrist.Raise(true);
            yield return Wait(0.5f);
            Vector3 bracelet = wrist != null && wrist.IsReady ? wrist.BraceletTarget : Chest(player.transform.position);
            vfx.Burst(bracelet, BattleVfx.Hdr(FragmentColor, 3f), 18, 1.6f, 0.12f, 0.6f);
            vfx.Rise(duelSpot, BattleVfx.Hdr(FragmentColor, 2f), 26, 0.7f);
            vfx.Ring(duelSpot, BattleVfx.Hdr(FragmentColor, 2f), 1.8f, 0.6f);
            yield return Wait(0.35f);
            yield return vfx.Projectile(bracelet + Vector3.up * 0.25f, boss.Chest, FragmentColor, 0.55f, 1.6f);
            if (wrist != null) wrist.Raise(false);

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
                yield return boss.Cast(0.3f, () => vfx.Stream(boss.Chest, Chest(duelSpot), BattleVfx.Hdr(new Color(0.9f, 0.3f, 0.25f), 2f), 40, 0.6f));
                yield return HurtPlayer(hit.counterDamage, false);
            }
            hud.HideLine();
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
            // Side profile: both fighters in frame, so the move travels across the screen.
            Vector3 mid = Vector3.Lerp(duelSpot, bossHome, 0.5f);
            cam.Move(At(mid, -2.2f, -8.6f, 2.5f), mid + Vector3.up * 1.5f, 0.9f, 50f);
            hud.ShowBanner(move.name);
            yield return Wait(0.5f);
            if (!string.IsNullOrWhiteSpace(move.line)) yield return BossSays(move.line, 1.2f);
            hud.HideLine();

            Vector3 bossFront = Ground(bossHome - forward * 1.5f);
            Vector3 playerGround = duelSpot;
            bool hurt = false;
            switch (move.visual)
            {
                case BossMoveVisual.Wall:
                    yield return boss.Cast(0.35f, () => StartCoroutine(vfx.Bricks(bossFront, playerGround, 8, 0.55f)));
                    break;
                case BossMoveVisual.Lament:
                    yield return boss.Cast(0.7f, () =>
                    {
                        Color blue = BattleVfx.Hdr(new Color(0.3f, 0.45f, 1f), 1.3f);
                        vfx.Ring(bossHome, blue, 4f, 0.9f);
                        vfx.Ring(bossHome, blue * 0.7f, 7f, 1.3f);
                        vfx.Stream(boss.Chest, Chest(duelSpot), BattleVfx.Hdr(new Color(0.3f, 0.45f, 1f), 2.2f), 70, 0.75f);
                    });
                    break;
                case BossMoveVisual.Flood:
                    yield return boss.Cast(0.6f, () => StartCoroutine(vfx.Flood(bossFront, playerGround + forward * 0.5f, new Color(0.3f, 0.8f, 1f), 0.65f)));
                    break;
                case BossMoveVisual.Storm: // Susanoo: bolts falling on the player
                    yield return boss.Cast(0.6f, () =>
                    {
                        Color bolt = BattleVfx.Hdr(new Color(0.75f, 0.85f, 1f), 3f);
                        for (int i = 0; i < 5; i++)
                        {
                            Vector3 target = Chest(duelSpot) + right * Random.Range(-1.2f, 1.2f);
                            vfx.Stream(target + Vector3.up * (5f + i) + right * Random.Range(-0.5f, 0.5f), target, bolt, 14, 0.15f);
                        }
                        vfx.Ring(duelSpot, bolt, 3f, 0.5f);
                    });
                    break;
                case BossMoveVisual.Gale: // Susanoo: a grey-white wind sweeping across the player
                    yield return boss.Cast(0.5f, () =>
                    {
                        Color wind = BattleVfx.Hdr(new Color(0.82f, 0.88f, 0.92f), 1.8f);
                        for (int i = 0; i < 6; i++)
                            vfx.Stream(duelSpot - right * 8f + Vector3.up * (0.3f + i * 0.3f), duelSpot + right * 8f + Vector3.up * (0.3f + i * 0.3f), wind, 22, 0.55f);
                    });
                    break;
                case BossMoveVisual.Serpent: // Susanoo: eight heads of Yamata no Orochi
                    yield return boss.Cast(0.5f, () =>
                    {
                        Color red = BattleVfx.Hdr(new Color(0.55f, 0.05f, 0.08f), 2.2f);
                        for (int i = 0; i < 8; i++)
                            vfx.Stream(boss.Head + right * (i - 3.5f) * 0.45f, Chest(duelSpot), red, 16, 0.3f + i * 0.04f);
                    });
                    break;
                case BossMoveVisual.Bolt: // Zeus: one thunderbolt thrown from his hand, then the sky answers on the player
                    yield return boss.Cast(0.55f, () =>
                    {
                        Color white = BattleVfx.Hdr(new Color(0.85f, 0.9f, 1f), 4f);
                        vfx.Stream(boss.Head + Vector3.up * 0.6f, Chest(duelSpot), white, 26, 0.12f);
                        vfx.Stream(Chest(duelSpot) + Vector3.up * 9f, Chest(duelSpot), white, 18, 0.1f);
                        vfx.Burst(Chest(duelSpot), white, 36, 7f, 0.16f, 0.45f);
                        vfx.Ring(duelSpot, white, 2.6f, 0.4f);
                        cam.Shake(0.3f, 0.35f);
                    });
                    break;
                case BossMoveVisual.Thunder: // Zeus: thunder rolling out from him in rings along the floor
                    yield return boss.Cast(0.7f, () =>
                    {
                        Color pale = BattleVfx.Hdr(new Color(0.7f, 0.78f, 1f), 2.2f);
                        for (int i = 0; i < 4; i++) vfx.Ring(bossHome, pale * (1f - i * 0.18f), 3f + i * 3.2f, 0.5f + i * 0.2f);
                        vfx.Stream(boss.Chest, Chest(duelSpot), pale, 40, 0.45f);
                        cam.Shake(0.45f, 0.6f);
                    });
                    break;
                case BossMoveVisual.Judgement: // Zeus: golden beams falling around the player, the gods' verdict
                    yield return boss.Cast(0.8f, () =>
                    {
                        Color gold = BattleVfx.Hdr(new Color(1f, 0.82f, 0.4f), 3f);
                        for (int i = 0; i < 6; i++)
                        {
                            Vector3 around = duelSpot + Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward * 1.8f;
                            vfx.Stream(around + Vector3.up * 10f, around, gold, 14, 0.25f + i * 0.05f);
                        }
                        vfx.Ring(duelSpot, gold, 2.2f, 0.8f);
                        vfx.Rise(duelSpot, gold, 30, 0.6f);
                    });
                    break;
                default:
                    hurt = true; // the hit lands at the end of the dash
                    yield return boss.Lunge(duelSpot, duelDistance * 0.45f, () => StartCoroutine(HurtPlayer(turn.damage, turn.shielded)));
                    yield return Wait(0.2f);
                    break;
            }
            if (!hurt) yield return HurtPlayer(turn.damage, turn.shielded);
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
            hud.PopNumber(chest + Vector3.up * 0.4f, damage.ToString(), 3);
            hud.SetPlayer(Model.Player, Model.PlayerMax);
            cam.Shake(0.2f, 0.35f);
            yield return Recoil();
        }

        private IEnumerator Recoil()
        {
            Transform t = player.transform;
            Vector3 start = duelSpot;
            yield return Animate(0.09f, k => t.position = start - forward * 0.45f * k);
            yield return Animate(0.45f, k => t.position = start - forward * 0.45f * (1f - k * k * (3f - 2f * k)));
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

        private IEnumerator Defeat()
        {
            hud.HideMenu();
            cam.Move(At(duelSpot, 2.6f, 2.2f, 1.3f), Chest(duelSpot), 0.8f, 42f);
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
