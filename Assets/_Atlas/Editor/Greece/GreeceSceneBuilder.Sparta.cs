using System.Collections.Generic;
using Atlas.Core;
using UnityEditor;
using UnityEngine;
using A = Atlas.EditorTools.Greece.GreeceArchitecture;

namespace Atlas.EditorTools.Greece
{
    /// <summary>Sparta (villages, training ground, mess hall, acropolis, sanctuary of Artemis Orthia) and the boss arena.</summary>
    public static partial class GreeceSceneBuilder
    {
        private static bool SpartaReserved(Vector2 p, float margin)
        {
            if (RectRamp(p, AgogeCenter, AgogeSize * 0.5f + Vector2.one * margin, 0.01f) < 1f) return true;
            if (RectRamp(p, MessHallCenter + V(0f, 2.5f), V(12f + margin, 8f + margin), 0.01f) < 1f) return true;
            if (Vector2.Distance(p, SpartaAcroCenter) < SpartaAcroFalloff + margin) return true;
            if (Vector2.Distance(p, SpartaSquare) < 11f + margin) return true;
            return RectRamp(p, ArtemisCenter + V(8f, 0f), V(20f + margin, 14f + margin), 0.01f) < 1f;
        }

        private static void BuildSparta(Transform parent)
        {
            var sparta = Group("Esparta", parent);
            int seed = 50;
            foreach (var (name, center) in Villages)
            {
                var rng = new System.Random(seed++);
                var b = new MeshBuilder();
                var lots = new List<Lot>();
                AddProp(b, center, 0f, A.Well);
                // Houses round a small square, their walled yards towards it.
                bool Allowed(Vector2 q) =>
                    !SpartaReserved(q, 2f) && RiverDistanceAt(q) > 16f && CoastDistanceAt(q) > 8f && !InField(q) && GroundAt(q) - GroundY < 3f;
                for (int attempt = 0; attempt < 2500 && lots.Count < 11; attempt++)
                {
                    float angle = A.Range(rng, 0f, Mathf.PI * 2f), radius = A.Range(rng, 10f, 25f);
                    var p = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    float yaw = YawTo(p, center) + A.Range(rng, -15f, 15f);
                    // The footprint covers the house (6 m deep) and the yard in front of it.
                    var lot = new Lot(p, 9.5f, 12.5f, yaw);
                    lot.center += lot.forward * 3f;
                    if (!TryLot(lot, Allowed, lots)) continue;
                    b.Push(new Vector3(p.x, MinGround(p, 4f), p.y), Quaternion.Euler(0f, yaw, 0f));
                    A.CountryHouse(b, rng);
                    b.Pop();
                }
                AddProp(b, center + V(7f, -5f), YawTo(center + V(7f, -5f), center), A.WaysideShrine);
                AddProp(b, center + V(-6f, 6f), 30f, b2 => A.Cart(b2, rng.NextDouble() < 0.5));
                if (b.VertexCount > 0) Emit(b, "Vilarejo de " + name, "SpartaVillage" + name, sparta, Vector3.zero, Quaternion.identity);
            }

            var field = new MeshBuilder();
            A.TrainingGround(field, AgogeSize.x, AgogeSize.y);
            Emit(field, "Campo de Treino (Agogê)", "TrainingGround", sparta, Ground(AgogeCenter), Quaternion.identity);

            var hall = new MeshBuilder();
            A.MessHall(hall);
            Emit(hall, "Sissítio (Refeitório Comum)", "MessHall", sparta, Ground(MessHallCenter), Quaternion.identity);

            // The village square: a herm, an altar, benches and two stalls.
            var square = new MeshBuilder();
            AddProp(square, SpartaSquare + V(0f, 3f), 0f, A.Altar);
            AddProp(square, SpartaSquare + V(-6f, -4f), 40f, A.Herm);
            AddProp(square, SpartaSquare + V(6f, -5f), 0f, A.Bench);
            AddProp(square, SpartaSquare + V(-7f, 4f), 90f, b => A.MarketStall(b, Slot.ClothRed));
            AddProp(square, SpartaSquare + V(7f, 5f), -90f, b => A.MarketStall(b, Slot.ClothOchre));
            AddProp(square, SpartaSquare + V(1f, -7f), 0f, A.Well);
            Emit(square, "Praça de Esparta", "SpartaSquare", sparta, Vector3.zero, Quaternion.identity);

            var acropolis = Group("Acrópole de Esparta", sparta);
            var bronzeHouse = new MeshBuilder();
            float floor = A.Temple(bronzeHouse, new A.TempleSpec
            {
                width = 9f, length = 16f, columnsFront = 4, columnsSide = 6, columnHeight = 4.2f, columnRadius = 0.4f,
                steps = 3, stepHeight = 0.22f, stepDepth = 0.45f, cella = true,
                stoneSlot = Slot.Limestone, roofSlot = Slot.Roof, trimSlot = Slot.Bronze,
            });
            // Bronze plates on the walls of the cella ("of the Bronze House").
            for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 5; i++)
                bronzeHouse.Box(new Vector3(s * 2.8f, floor + 2.2f, Mathf.Lerp(-4.6f, 4.6f, i / 4f)), new Vector3(0.05f, 1.6f, 1.7f), Slot.Bronze);
            Emit(bronzeHouse, "Templo de Atena Calcieco", "AthenaChalkioikos", acropolis,
                new Vector3(SpartaAcroCenter.x, GroundY + SpartaAcroHeight, SpartaAcroCenter.y), Quaternion.Euler(0f, 90f, 0f));
            var acroAltar = new MeshBuilder();
            A.Altar(acroAltar);
            Emit(acroAltar, "Altar", "SpartaAcropolisAltar", acropolis, new Vector3(SpartaAcroCenter.x + 12.5f, GroundY + SpartaAcroHeight, SpartaAcroCenter.y), Quaternion.Euler(0f, 90f, 0f));

            var sanctuary = Group("Santuário de Ártemis Órtia", sparta);
            var artemis = new MeshBuilder();
            A.Temple(artemis, new A.TempleSpec
            {
                width = 7f, length = 16f, columnsFront = 4, frontOnly = true, columnHeight = 4.6f, columnRadius = 0.38f,
                steps = 2, stepHeight = 0.22f, stepDepth = 0.45f, cella = true,
                stoneSlot = Slot.Limestone, roofSlot = Slot.Roof, trimSlot = Slot.Red,
            });
            Emit(artemis, "Templo de Ártemis Órtia", "ArtemisOrthia", sanctuary, Ground(ArtemisCenter), Quaternion.Euler(0f, 90f, 0f));
            var altar = new MeshBuilder();
            A.Altar(altar);
            altar.Push(new Vector3(0f, 0f, 2.6f), Quaternion.identity);
            A.Altar(altar);
            altar.Pop();
            // Offering tables with small terracotta masks and figurines.
            for (int t = 0; t < 2; t++)
            {
                var table = new Vector3(-4.5f, 0f, -1.5f + t * 5.6f);
                altar.Block(table, new Vector3(0.6f, 0.85f, 2.2f), Slot.Wood);
                for (int i = 0; i < 5; i++)
                {
                    var q = table + new Vector3(0f, 0.85f, -0.85f + i * 0.42f);
                    if (i % 2 == 0) altar.Blob(q + Vector3.up * 0.13f, new Vector3(0.1f, 0.13f, 0.05f), 0f, i, Slot.Roof, 2, 6);
                    else altar.Cylinder(q, 0.05f, 0.03f, 0.22f, 6, Slot.Fieldstone);
                }
            }
            Emit(altar, "Altares e Oferendas", "ArtemisAltar", sanctuary, Ground(ArtemisCenter + V(17f, 0f)), Quaternion.Euler(0f, 90f, 0f));
        }

        // ------------------------------------------------------------------ boss arena

        private static void BuildArena(Transform parent)
        {
            var group = Group("Arena do Chefe", parent);
            float top = GroundY + ArenaHeight;

            var stair = new MeshBuilder();
            foreach (var piece in ArenaStair)
            {
                StairSteps(stair, piece, Slot.Paving);
                StairWalls(stair, piece, Slot.Limestone);
            }
            Emit(stair, "Escadaria em Zigue-zague", "ArenaStair", group, Vector3.zero, Quaternion.identity);

            // The ruins' doorway is at their local +X end: turned to face the stair, which arrives from the west.
            var ruins = new MeshBuilder();
            A.ArenaRuins(ruins, new System.Random(4242), ArenaPlatformSize.x, ArenaPlatformSize.y);
            Emit(ruins, "Plataforma e Ruínas", "ArenaRuins", group, new Vector3(ArenaCenter.x, top, ArenaCenter.y), Quaternion.Euler(0f, 180f, 0f));

            // Fallen drums and blocks on the slopes.
            var debris = new MeshBuilder();
            var rng = new System.Random(99);
            int placed = 0;
            for (int i = 0; i < 600 && placed < 24; i++)
            {
                float angle = A.Range(rng, 0f, Mathf.PI * 2f), d = A.Range(rng, 1.08f, 1.5f);
                var p = ArenaCenter + new Vector2(Mathf.Cos(angle) * ArenaRadii.x * d, Mathf.Sin(angle) * ArenaRadii.y * d);
                if (p.x < ArenaCenter.x - 10f && Mathf.Abs(p.y - ArenaStairZ) < 22f) continue; // keep the stair face clear
                Vector3 g = Ground(p) - Vector3.up * 0.3f;
                if (rng.NextDouble() < 0.7) A.FallenDrum(debris, g, 0.55f, A.Range(rng, 0.9f, 1.8f), A.Range(rng, 0f, 360f));
                else debris.Box(g + Vector3.up * 0.3f, new Vector3(A.Range(rng, 0.8f, 1.6f), 0.7f, A.Range(rng, 0.6f, 1.2f)),
                    Quaternion.Euler(A.Range(rng, -15f, 15f), A.Range(rng, 0f, 360f), A.Range(rng, -15f, 15f)), Slot.Limestone);
                placed++;
            }
            Emit(debris, "Escombros nas Encostas", "ArenaSlopeDebris", group, Vector3.zero, Quaternion.identity, false);

            BuildArenaFight(group, top);
        }

        /// <summary>BossArena wiring like Mesopotamia's: trigger, rising gate on the stair, fight blockers, spawn points. Disarmed.</summary>
        private static void BuildArenaFight(Transform group, float top)
        {
            float floor = top + 0.4f;
            var topLanding = ArenaStair[ArenaStair.Length - 1];
            float landingZ = (topLanding.min.y + topLanding.max.y) * 0.5f;
            float landingWidth = topLanding.max.y - topLanding.min.y + 0.8f;

            // Stone slab buried in the top landing; BossArena raises it 6.3 m to close the stair during the fight.
            var slab = new MeshBuilder();
            slab.Block(Vector3.zero, new Vector3(0.8f, 6.3f, landingWidth), Slot.Limestone);
            var gate = Emit(slab, "Portão da Arena", "ArenaGate", group, new Vector3(ArenaEdgeX, top - 6.35f, landingZ), Quaternion.identity, false);
            GameObjectUtility.SetStaticEditorFlags(gate, (StaticEditorFlags)0); // it moves
            var gateCollider = gate.AddComponent<BoxCollider>();
            gateCollider.center = new Vector3(0f, 3.15f, 0f);
            gateCollider.size = new Vector3(0.8f, 6.3f, landingWidth);

            // Invisible walls around the platform, switched on only during the fight.
            var blockers = new GameObject("Barreiras da Luta");
            blockers.transform.SetParent(group, false);
            float hx = ArenaPlatformSize.x * 0.5f + 1.5f, hz = ArenaPlatformSize.y * 0.5f + 1.5f;
            Barrier(blockers.transform, new Vector3(ArenaCenter.x, floor + 3f, ArenaCenter.y + hz), new Vector3(hx * 2f, 8f, 1f));
            Barrier(blockers.transform, new Vector3(ArenaCenter.x, floor + 3f, ArenaCenter.y - hz), new Vector3(hx * 2f, 8f, 1f));
            Barrier(blockers.transform, new Vector3(ArenaCenter.x + hx, floor + 3f, ArenaCenter.y), new Vector3(1f, 8f, hz * 2f));
            Barrier(blockers.transform, new Vector3(ArenaCenter.x - hx, floor + 3f, ArenaCenter.y), new Vector3(1f, 8f, hz * 2f));

            var bossPoint = new GameObject("Ponto do Chefe").transform;
            bossPoint.SetParent(group, false);
            bossPoint.SetPositionAndRotation(new Vector3(ArenaCenter.x + 16f, floor, ArenaCenter.y), Quaternion.LookRotation(Vector3.left));
            var playerPoint = new GameObject("Ponto do Jogador").transform;
            playerPoint.SetParent(group, false);
            playerPoint.SetPositionAndRotation(new Vector3(ArenaCenter.x - 14f, floor, ArenaCenter.y), Quaternion.LookRotation(Vector3.right));

            var trigger = new GameObject("Gatilho da Luta");
            trigger.transform.SetParent(group, false);
            trigger.transform.position = new Vector3(ArenaCenter.x + 3f, floor + 2.5f, ArenaCenter.y);
            var box = trigger.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(ArenaPlatformSize.x - 14f, 5f, ArenaPlatformSize.y - 4f);
            var arena = trigger.AddComponent<BossArena>();
            var serialized = new SerializedObject(arena);
            serialized.FindProperty("armed").boolValue = false; // like Mesopotamia: arm it once the battle exists
            var gates = serialized.FindProperty("gates");
            gates.arraySize = 1;
            gates.GetArrayElementAtIndex(0).objectReferenceValue = gate.transform;
            serialized.FindProperty("gateTravel").floatValue = 6.3f;
            serialized.FindProperty("fightBlockers").objectReferenceValue = blockers;
            serialized.FindProperty("bossSpawnPoint").objectReferenceValue = bossPoint;
            serialized.FindProperty("playerStartPoint").objectReferenceValue = playerPoint;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
