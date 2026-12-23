using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Feedback;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 4.7: Guarda pesado de criogenia (golpe de perto com aviso e salto de queda marcada) e lampejos de rosto no setor 3.
    /// O comportamento está em <c>Enemies/GuardEnemy</c> e as regras puras em <c>Core/GuardJump</c> e <c>Core/FaceFlash</c>; aqui ficam os
    /// números (<c>AjustesGuarda</c>), o molde montado em código, a mistura do setor 3, os lampejos, a fumaça e as capturas.
    /// </summary>
    public static class Etapa4_7
    {
        const string CaptureDir = @"C:\Projects\lastResort-builds\capturas-4-7";

        // ================================================================== Dados

        static void GuardDefaults(EnemyTuning t)
        {
            t.maxHealth = 200;
            t.staggerTime = 0.2f;
            t.knockbackTaken = 0.25f;
            t.armoredWhileAttacking = true;
            t.moveSpeed = 2.3f;
            t.acceleration = 9f;
            t.turnSpeed = 90f; // grande: sair do alcance dele de lado é a resposta ao golpe de perto
            t.attackRange = 2.5f;
            t.attackCooldown = 1.3f;
            t.trackFraction = 0.5f;
            t.firstAttackDelay = 1.5f;
            t.melee = new MeleeAttackData
            {
                timing = new AttackTiming(0.85f, 0.15f, 0.95f), // aviso de 0,85 s; a recuperação é a janela de punir
                damage = 26, reach = 1.3f, radius = 1.5f, arcDegrees = 160f, knockback = 12f, lungeDistance = 0.4f,
            };
            // Salto: números do EnemyTuning (jumpTiming 1,2 s de aviso, 0,5 s de voo, 1,7 s aberto; marca fixa depois de 35% do aviso).
        }

        /// <summary>Guarda pesado: enorme, ombros largos, tanque de criogenia nas costas, andar de pisada pesada.</summary>
        public static GuardEnemy BuildGuardTemplate(EnemyBrain chaser)
        {
            var tuning = Etapa3_2.LoadOrCreateTuning("AjustesGuarda", GuardDefaults);
            var b = Etapa4_4.NewBase(chaser, "Molde Guarda pesado", tuning, 0.85f, 3.0f);
            var col = b.root.GetComponent<CapsuleCollider>();
            col.height = 2.9f;
            col.center = new Vector3(0f, 1.45f, 0f);
            b.root.GetComponent<NavMeshAgent>().height = 3f;

            var tankMat = Etapa4_4.Mat("TanqueCriogenia", new Color(0.45f, 0.62f, 0.7f));
            var ringMat = Etapa4_4.Mat("GuardaAlvoAnel", new Color(0.6f, 0.2f, 0.1f));
            var fillMat = Etapa4_4.Mat("GuardaAlvoMiolo", new Color(1f, 0.55f, 0.1f));
            var P = PrimitiveType.Capsule;
            var body = new List<Renderer>
            {
                Etapa3_2.Part(P, "Tronco", b.pivot, new Vector3(0f, 1.55f, 0f), new Vector3(1.0f, 0.85f, 0.75f), Vector3.zero, b.silhouette),
                Etapa3_2.Part(PrimitiveType.Sphere, "Cabeca", b.pivot, new Vector3(0f, 2.6f, 0.05f), Vector3.one * 0.4f, Vector3.zero, b.silhouette),
                Etapa3_2.Part(PrimitiveType.Sphere, "Ombro E", b.pivot, new Vector3(-0.72f, 2.18f, 0f), Vector3.one * 0.5f, Vector3.zero, b.silhouette),
                Etapa3_2.Part(PrimitiveType.Sphere, "Ombro D", b.pivot, new Vector3(0.72f, 2.18f, 0f), Vector3.one * 0.5f, Vector3.zero, b.silhouette),
                Etapa3_2.Part(P, "Braco E", b.pivot, new Vector3(-0.82f, 1.4f, 0.05f), new Vector3(0.34f, 0.62f, 0.34f), new Vector3(0f, 0f, 6f), b.silhouette),
                Etapa3_2.Part(P, "Braco D", b.pivot, new Vector3(0.82f, 1.4f, 0.05f), new Vector3(0.34f, 0.62f, 0.34f), new Vector3(0f, 0f, -6f), b.silhouette),
                Etapa3_2.Part(P, "Perna E", b.pivot, new Vector3(-0.3f, 0.52f, 0f), new Vector3(0.4f, 0.55f, 0.4f), Vector3.zero, b.silhouette),
                Etapa3_2.Part(P, "Perna D", b.pivot, new Vector3(0.3f, 0.52f, 0f), new Vector3(0.4f, 0.55f, 0.4f), Vector3.zero, b.silhouette),
            };
            var tank = Etapa3_2.Part(PrimitiveType.Cylinder, "Tanque", b.pivot, new Vector3(0f, 1.75f, -0.62f), new Vector3(0.5f, 0.62f, 0.5f), Vector3.zero, tankMat);
            body.Add(tank); // o tanque também tinge ao levar golpe
            Etapa4_4.AddEye(b, new Vector3(0.07f, 2.62f, 0.26f), 0.09f);
            Etapa3.Set(b.root.GetComponent<BodyTint>(), ("renderers", body.ToArray()));

            // A marca da queda: anel fixo e miolo que enche com o aviso (o GuardEnemy a solta do corpo durante o salto).
            var marker = new GameObject("Alvo").transform;
            marker.SetParent(b.root.transform, false);
            marker.gameObject.layer = b.root.layer;
            var ring = Etapa3_2.Part(PrimitiveType.Cylinder, "Anel", marker, Vector3.zero, new Vector3(5.2f, 0.01f, 5.2f), Vector3.zero, ringMat);
            var fill = Etapa3_2.Part(PrimitiveType.Cylinder, "Miolo", marker, new Vector3(0f, 0.012f, 0f), new Vector3(0.01f, 0.012f, 0.01f), Vector3.zero, fillMat);
            foreach (var r in new[] { ring, fill }) r.shadowCastingMode = ShadowCastingMode.Off;
            marker.gameObject.SetActive(false);

            var brain = b.root.AddComponent<GuardEnemy>();
            Etapa3.Set(brain, ("tuning", tuning), ("warningVisual", b.warning), ("sightBlockers", b.sight), ("targetMask", b.targets),
                ("marker", marker), ("markerRing", ring.transform), ("markerFill", fill.transform));
            Etapa4_4.Gait(b, 0.55f, 7f, 0.1f, 3f);
            return brain;
        }

        // ================================================================== Setor 3

        /// <summary>
        /// Mistura do setor 3 (decisão do dono de 2026-12-19): Guarda pesado (no máximo 1 por onda), Perseguidor, Aríete e muitos Civis (até 4,
        /// contra 1 no setor 2). O Atirador fica de fora: a decisão não o lista, e na 4.4 ele ficara só porque as salas provisórias têm pontos dele;
        /// agora os pontos dele viram Perseguidores (<c>replaceShooters</c>). Os lampejos de rosto ligam só aqui.
        /// </summary>
        internal static void Wire(GameObject sala, RoomLoader loader, RoomDirector director, Etapa4_1.EnemyTypes types, SectorCatalog campaign)
        {
            var third = campaign.sectors.First(s => s.number == 3);
            third.mix = new WaveMix
            {
                active = true, replaceShooters = true, guardMaxPerWave = 1, guardChance = 0.6f,
                civilianMinRoom = 1, civilianRoomChance = 1f, civilianMaxPerWave = 4,
            };
            third.faceFlash = FaceFlashRules.Sector3;
            if (!third.enemies.Contains(types.guard)) third.enemies = third.enemies.Concat(new[] { types.guard }).ToArray();
            EditorUtility.SetDirty(third);
            AssetDatabase.SaveAssets();
            Etapa3.Set(sala.AddComponent<FaceFlashDirector>(), ("loader", loader), ("director", director));
        }

        // ================================================================== Fumaça

        static void Teleport(PlayerController player, Vector3 point)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = point + Vector3.up * 0.05f;
            body.enabled = true;
        }

        static void Hit(EnemyBrain enemy, int damage, Vector3 direction) =>
            enemy.Combatant.ReceiveHit(new HitInfo(Team.Player, damage, direction, 0f));

        static bool WarnOn(EnemyBrain e) { var w = e != null ? e.transform.Find("Aviso") : null; return w != null && w.gameObject.activeSelf; }

        static Vector3? DoorOf(RoomDirector director) => director.Exit != null ? director.Exit.transform.position : (Vector3?)null;

        static EnemyBrain SpawnIdle(RoomLoader loader, RoomDirector director, Vector3 near)
        {
            var at = NavMesh.SamplePosition(near, out var hit, 3f, NavMesh.AllAreas) ? hit.position : near;
            var e = Object.Instantiate(loader.PickTemplate(EnemyRole.Civilian, 0), at, Quaternion.identity);
            e.gameObject.SetActive(true);
            e.enabled = false; // parado: o teste dos lampejos não quer golpes
            director.Register(e);
            return e;
        }

        static bool OnMesh(Vector3 p, float reach = 0.4f) =>
            NavMesh.SamplePosition(p, out var hit, reach, NavMesh.AllAreas)
            && new Vector2(hit.position.x - p.x, hit.position.z - p.z).magnitude <= reach;

        /// <summary>Ponto da malha a <paramref name="distance"/> do <paramref name="from"/>, com linha de visão livre; o primeiro do círculo que serve.</summary>
        static bool SeenSpot(Vector3 from, float distance, int sightMask, Vector3? avoid, out Vector3 spot)
        {
            for (int k = 0; k < 24; k++)
            {
                float a = k * Mathf.PI / 12f;
                var want = from + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * distance;
                if (!NavMesh.SamplePosition(want, out var hit, 1f, NavMesh.AllAreas)) continue;
                if (Vector3.Distance(hit.position, from) < distance - 0.6f) continue;
                if (avoid.HasValue && Vector3.Distance(hit.position, avoid.Value) < 7f) continue; // longe da porta: a queda valida cai perto do jogador
                if (Physics.Linecast(from + Vector3.up, hit.position + Vector3.up, sightMask, QueryTriggerInteraction.Ignore)) continue;
                spot = hit.position;
                return true;
            }
            spot = from;
            return false;
        }

        /// <summary>
        /// Sem -quit. Pelo atalho <c>-lr-teste guarda</c> (pasta temporária): a onda 1 traz Guarda, Perseguidor, Aríete e 2 Civis longe do jogador;
        /// o salto avisa (marca) antes de causar dano, a marca fixa a tempo de sair (&gt;= 0,6 s), a queda é em ponto válido da malha e longe da porta,
        /// o golpe da queda fere 32 e o Guarda fica aberto depois; o golpe de perto avisa antes de ferir 26; e os lampejos de rosto: cabeça e rosto
        /// trocam, não se repetem em sequência e a cabeça volta ao normal, inclusive se a sombra morre no meio.
        /// </summary>
        public static void SmokeTest()
        {
            const float Timeout = 150f;
            const int Big = 100000;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-4-7-" + System.Guid.NewGuid().ToString("N"));
            float start = -1f, since = 0f, stepAt = 0f;
            int step = 0, phase = 0, navWarnings = 0;
            bool inGame = false, done = false;
            Application.LogCallback hook = (text, stack, type) => { if (type == LogType.Warning && text.Contains("fora da NavMesh")) navWarnings++; };
            Application.logMessageReceived += hook;

            GuardEnemy guard = null;
            EnemyBrain anchor = null, civil = null;
            int sight = 0;
            float radius = 2.6f;
            Vector2 lockedLanding = Vector2.zero;
            bool sawMark = false, sawLocked = false, sawFlying = false, damagedEarly = false, landed = false, sawWarn = false, landedMoved = false, landedInside = false;
            float markAt = -1f, lockedAt = -1f, landedAt = -1f;
            Vector3 landPos = Vector3.zero;
            FaceFlashDirector flashes = null;
            LastResort.Style.PersonLook deadLook = null;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Etapa4_7", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout) { errors.Add("Tempo esgotado no passo " + step + "/" + phase); Finish(errors); return; }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var loader = Object.FindAnyObjectByType<RoomLoader>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (!inGame)
                {
                    if (menu == null || frame < 3) return;
                    TestStart.Activate(TestStartMode.Guard, folder);
                    menu.StartTestIfPending();
                    inGame = true;
                    since = now;
                    return;
                }
                if (director == null || player == null || loader == null || now - since < 1f) return;
                if (memory != null && memory.IsShowing) memory.Skip();

                switch (step)
                {
                    case 0: // composição da onda 1
                    {
                        var guards = Object.FindObjectsByType<GuardEnemy>();
                        var civils = Object.FindObjectsByType<CivilianEnemy>();
                        var chasers = Object.FindObjectsByType<ChaserEnemy>();
                        var rams = Object.FindObjectsByType<RamEnemy>();
                        Debug.Log("[Etapa4_7] Onda 1: guarda " + guards.Length + ", civis " + civils.Length + ", perseguidor " + chasers.Length + ", aríete " + rams.Length);
                        if (guards.Length != 1 || civils.Length != 2 || chasers.Length != 1 || rams.Length != 1) { errors.Add("Composição da onda 1 errada"); Finish(errors); return; }
                        foreach (var e in Object.FindObjectsByType<EnemyBrain>())
                            if (e.gameObject.activeInHierarchy && Vector3.Distance(e.transform.position, player.transform.position) < 3f)
                                errors.Add(e.name + " nasceu a menos de 3 m do jogador");
                        guard = guards[0];
                        if (guard.Combatant.Health.Max != 200) errors.Add("Vida do Guarda " + guard.Combatant.Health.Max);
                        radius = ((EnemyTuning)new SerializedObject(guard).FindProperty("tuning").objectReferenceValue).jumpRadius;
                        anchor = rams[0];
                        anchor.enabled = false; // só para a sala não limpar
                        civil = civils[0];
                        civil.enabled = false;
                        civils[1].enabled = false;
                        chasers[0].enabled = false;
                        // Desligar o cérebro não para o agente: ele seguiria até o último destino, esbarrando no Guarda.
                        foreach (var parked in new EnemyBrain[] { anchor, civil, civils[1], chasers[0] })
                        {
                            var agent = parked.GetComponent<NavMeshAgent>();
                            if (agent.isOnNavMesh) agent.ResetPath();
                            agent.velocity = Vector3.zero;
                        }
                        Object.FindAnyObjectByType<RoomWaves>()?.SkipRemaining();
                        player.Combatant.Health.Reset(Big);
                        sight = new SerializedObject(guard).FindProperty("sightBlockers").intValue;
                        guard.enabled = false;
                        if (!SeenSpot(guard.transform.position, 7f, sight, DoorOf(director), out var spot) && !SeenSpot(guard.transform.position, 6f, sight, DoorOf(director), out spot))
                        { errors.Add("Sem ponto livre a 7 m do Guarda"); Finish(errors); return; }
                        Teleport(player, spot);
                        guard.enabled = true;
                        step = 1; stepAt = now;
                        return;
                    }
                    case 1: // o salto
                    {
                        var exit = director.Exit != null ? new Vector2(director.Exit.transform.position.x, director.Exit.transform.position.z) : new Vector2(1e6f, 1e6f);
                        bool marker = guard.MarkerVisible;
                        if (marker && !sawMark) { sawMark = true; markAt = now; }
                        if (marker && guard.LandingLocked && !sawLocked)
                        {
                            sawLocked = true; lockedAt = now; lockedLanding = guard.Landing;
                            var p3 = new Vector3(lockedLanding.x, guard.transform.position.y, lockedLanding.y);
                            if (!OnMesh(p3)) errors.Add("A queda marcada fora da malha em " + lockedLanding);
                            if (Vector2.Distance(lockedLanding, exit) < 3.4f) errors.Add("A queda marcada no vão da porta");
                        }
                        if (sawLocked && !landed && marker && Vector2.Distance(guard.Landing, lockedLanding) > 0.01f) errors.Add("A marca andou depois de fixa");
                        if (guard.IsFlying) sawFlying = true;
                        if (sawMark && !sawFlying && player.Combatant.Health.Current < Big) damagedEarly = true;
                        if (sawFlying && !guard.IsFlying && !landed)
                        {
                            landed = true; landedAt = now; landPos = guard.transform.position;
                            landedInside = Vector2.Distance(lockedLanding, new Vector2(player.transform.position.x, player.transform.position.z)) <= radius;
                            var d = Vector2.Distance(new Vector2(landPos.x, landPos.z), lockedLanding);
                            if (d > 0.7f) errors.Add("Pousou a " + d.ToString("0.0") + " m da marca");
                        }
                        if (landed)
                        {
                            if (Vector3.Distance(guard.transform.position, landPos) > 0.4f) landedMoved = true;
                            if (now - landedAt > 1.2f)
                            {
                                int lost = Big - player.Combatant.Health.Current;
                                bool inside = landedInside;
                                Debug.Log("[Etapa4_7] Salto: marca " + (lockedAt - markAt).ToString("0.00") + " s até fixar, fixa " + (landedAt - lockedAt).ToString("0.00") + " s antes da queda, dano " + lost + " (jogador " + (inside ? "dentro" : "fora") + ")");
                                if (landedAt - lockedAt < 0.6f) errors.Add("Pouco tempo para sair depois de fixa: " + (landedAt - lockedAt).ToString("0.00") + " s");
                                if (damagedEarly) errors.Add("O jogador foi ferido antes da queda");
                                if (inside && lost != 32) errors.Add("A queda feriu " + lost + " em vez de 32");
                                if (!inside && lost != 0) errors.Add("A queda feriu quem estava fora da área: " + lost);
                                if (landedMoved) errors.Add("O Guarda não ficou aberto depois da queda (andou)");
                                player.Combatant.Health.Reset(Big);
                                step = 2; stepAt = now; phase = 0;
                            }
                            return;
                        }
                        if (now - stepAt > 20f) { errors.Add("O Guarda não saltou em 20 s (marca " + sawMark + ", fixa " + sawLocked + ", voo " + sawFlying + "; distância " + Vector3.Distance(guard.transform.position, player.transform.position).ToString("0.0") + ", perda " + (Big - player.Combatant.Health.Current) + ", atacando " + guard.IsAttacking + ", porta a " + (director.Exit != null ? Vector3.Distance(player.transform.position, director.Exit.transform.position).ToString("0.0") : "-") + ", y guarda " + guard.transform.position.y.ToString("0.00") + ", ativo " + guard.enabled + ")"); Finish(errors); }
                        return;
                    }
                    case 2: // golpe de perto
                    {
                        if (phase == 0)
                        {
                            guard.enabled = false;
                            var want = guard.transform.position + guard.transform.forward * 1.7f;
                            Teleport(player, NavMesh.SamplePosition(want, out var hit, 1.5f, NavMesh.AllAreas) ? hit.position : want);
                            guard.enabled = true;
                            sawWarn = false;
                            phase = 1; stepAt = now;
                            return;
                        }
                        if (WarnOn(guard)) sawWarn = true;
                        int lost = Big - player.Combatant.Health.Current;
                        if (lost > 0 && !sawWarn) { errors.Add("O golpe de perto feriu sem aviso"); Finish(errors); return; }
                        if (lost > 0)
                        {
                            Debug.Log("[Etapa4_7] Golpe de perto: avisou e feriu " + lost);
                            if (lost != 26) errors.Add("O golpe de perto feriu " + lost + " em vez de 26");
                            step = 3; stepAt = now; phase = 0;
                            return;
                        }
                        if (now - stepAt > 12f) { errors.Add("O Guarda não golpeou de perto em 12 s"); Finish(errors); }
                        return;
                    }
                    case 3: // lampejos de rosto
                    {
                        if (phase == 0)
                        {
                            Hit(guard, Big, Vector3.forward);
                            civil = SpawnIdle(loader, director, player.transform.position + new Vector3(2f, 0f, 2f));
                            flashes = Object.FindAnyObjectByType<FaceFlashDirector>();
                            if (flashes == null) { errors.Add("Sem FaceFlashDirector na cena"); Finish(errors); return; }
                            if (flashes.Enabled) errors.Add("Os lampejos ligados fora do setor 3");
                            flashes.Configure(FaceFlashRules.Sector3, 7);
                            phase = 1; stepAt = now;
                            return;
                        }
                        if (now - stepAt < 0.4f) return;
                        var look = phase == 3 ? deadLook : civil.GetComponentInChildren<LastResort.Style.PersonLook>(); // no modelo novo o rosto é dele: a sombra larga a cabeça
                        if (phase == 1)
                        {
                            if (!flashes.TryFlashNow(civil, 0.3f, Time.time)) { errors.Add("O lampejo não começou (habilitado " + flashes.Enabled + ", atacando " + civil.IsAttacking + ", morto " + civil.Combatant.IsDead + ", cabeça " + (civil.transform.Find("Visual/Cabeca") != null) + ", avisando " + Object.FindObjectsByType<EnemyBrain>().Count(x => x.enabled && !x.Combatant.IsDead && x.IsWindingUp) + ")"); Finish(errors); return; }
                            if (look == null || !look.FaceShown) errors.Add("O lampejo não mostrou o rosto do modelo");
                            if (flashes.TryFlashNow(civil, 0.3f, Time.time)) errors.Add("Dois lampejos ao mesmo tempo");
                            phase = 2; stepAt = now;
                            return;
                        }
                        if (phase == 2)
                        {
                            if (look == null || look.FaceShown) errors.Add("A cabeça não voltou ao normal depois do lampejo");
                            if (flashes.TryFlashNow(civil, 0.3f, Time.time)) errors.Add("Lampejos em sequência (sem a pausa)");
                            flashes.Configure(FaceFlashRules.Sector3, 9);
                            civil = SpawnIdle(loader, director, player.transform.position + new Vector3(-2f, 0f, 2f));
                            deadLook = civil.GetComponentInChildren<LastResort.Style.PersonLook>();
                            if (!flashes.TryFlashNow(civil, 5f, Time.time)) { errors.Add("O lampejo na segunda sombra não começou"); Finish(errors); return; }
                            civil.enabled = true; // religado só para o diretor ouvir a morte
                            Hit(civil, Big, Vector3.forward); // morre no meio do lampejo
                            phase = 3; stepAt = now;
                            return;
                        }
                        if (phase == 3)
                        {
                            if (look != null && look.FaceShown) errors.Add("O rosto ficou aceso depois da morte no meio do lampejo");
                            Debug.Log("[Etapa4_7] Lampejos: troca, pausa e volta ao normal conferidas");
                            step = 4; stepAt = now;
                        }
                        return;
                    }
                    case 4:
                        foreach (var e in Object.FindObjectsByType<EnemyBrain>())
                            if (!e.Combatant.IsDead) { e.enabled = true; Hit(e, Big, Vector3.forward); } // desligado, o cérebro não ouve a própria morte
                        step = 5; stepAt = now;
                        return;
                    case 5:
                        if (now - stepAt < 1.5f) return;
                        if (director.Status != RoomDirector.Outcome.Cleared) errors.Add("A sala não ficou limpa: " + director.Status);
                        Finish(errors);
                        return;
                }
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Application.logMessageReceived -= hook;
                if (navWarnings > 0) errors.Add("Avisos de NavMesh: " + navWarnings);
                Debug.Log("[Etapa4_7] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa4_7] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        // ================================================================== Capturas

        static Vector3 Spot(Vector3 from, float x, float z)
        {
            var want = from + new Vector3(x, 0f, z);
            return NavMesh.SamplePosition(want, out var hit, 2f, NavMesh.AllAreas) ? hit.position : want;
        }

        /// <summary>
        /// Capturas do Guarda (atalho <c>-lr-teste guarda</c>): a onda, ele ao lado do Perseguidor, do Aríete, do Escudeiro, do Civil e do chefão 1,
        /// de perto, o aviso do salto, a queda e o golpe de perto. Com o argumento <c>-lr-setor3</c>: uma onda cheia do setor 3 e um lampejo.
        /// </summary>
        public static void Capturas()
        {
            Directory.CreateDirectory(CaptureDir);
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-captura-" + System.Guid.NewGuid().ToString("N"));
            bool sector3 = System.Environment.GetCommandLineArgs().Contains("-lr-setor3");
            float start = -1f, since = 0f, shotAt = -1f, lockSeen = -1f, flySeen = -1f;
            int shot = 0;
            bool inGame = false, done = false, prepared = false, reloaded = false;
            Vector3 entry = Vector3.zero;
            GuardEnemy guard = null;
            var line = new List<EnemyBrain>();

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Capturas4_7", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 150f) { errors.Add("Tempo esgotado na captura " + shot); Finish(errors); return; }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var loader = Object.FindAnyObjectByType<RoomLoader>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (!inGame)
                {
                    if (menu == null || frame < 3) return;
                    TestStart.Activate(sector3 ? TestStartMode.Sector3 : TestStartMode.Guard, folder);
                    menu.StartTestIfPending();
                    inGame = true;
                    since = now;
                    return;
                }
                if (director == null || player == null || loader == null || now - since < 1.5f) return;
                if (memory != null && memory.IsShowing) { memory.Skip(); return; }
                if (sector3 && !reloaded)
                {
                    // O setor 3 abre na entrada vazia: avança duas salas na sequência e recarrega a cena para montar a sala de combate.
                    RunState.Advance(-1); RunState.Advance(-1);
                    reloaded = true; since = now;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                    return;
                }
                if (!prepared)
                {
                    player.Combatant.Health.Reset(100000);
                    entry = player.transform.position;
                    prepared = true;
                    return;
                }
                if (sector3) { SectorShots(); return; }
                switch (shot)
                {
                    case 0: // a onda 1 solta, com o Guarda por perto
                        if (shotAt < 0f) shotAt = now;
                        if (now - shotAt > 2.2f) { Capture("01_onda_do_guarda.png"); shot++; shotAt = -1f; }
                        return;
                    case 1: // em fila, parados: Perseguidor, Aríete, Guarda, Escudeiro, Civil, chefão 1
                        if (shotAt < 0f)
                        {
                            foreach (var e in Object.FindObjectsByType<EnemyBrain>())
                            {
                                e.enabled = false;
                                var a = e.GetComponent<NavMeshAgent>();
                                if (a.enabled) a.ResetPath();
                                Object.Destroy(e.gameObject);
                            }
                            line.Clear();
                            var roles = new[] { EnemyRole.Light, EnemyRole.Heavy, EnemyRole.Guard, EnemyRole.Shield, EnemyRole.Civilian, EnemyRole.Boss };
                            var xs = new[] { -6.2f, -4.2f, -1.6f, 1.3f, 3.0f, 5.6f };
                            for (int i = 0; i < roles.Length; i++)
                            {
                                var template = loader.PickTemplate(roles[i], 0);
                                if (template == null) continue;
                                var e = Object.Instantiate(template, Spot(entry, xs[i], 2.8f), Quaternion.Euler(0f, 180f, 0f));
                                e.gameObject.SetActive(true);
                                director.Register(e);
                                line.Add(e);
                                if (roles[i] == EnemyRole.Guard) guard = (GuardEnemy)e;
                            }
                            Teleport(player, entry);
                            shotAt = now;
                            return;
                        }
                        foreach (var e in line) if (e != null) e.enabled = false;
                        if (now - shotAt > 1.2f) { Capture("02_guarda_e_os_outros.png"); shot++; shotAt = now; }
                        return;
                    case 2: // de perto, só o Guarda
                        if (now - shotAt < 0.3f) return;
                        Teleport(player, guard.transform.position + new Vector3(2.8f, 0f, 3.4f));
                        shotAt = now; shot++;
                        return;
                    case 3:
                        if (now - shotAt > 0.8f) { Capture("03_guarda_de_perto.png"); shot++; shotAt = now; }
                        return;
                    case 4: // deixa o Guarda sozinho e o jogador a 7 m, para o salto
                    {
                        foreach (var e in line) if (e != null && e != guard) Object.Destroy(e.gameObject);
                        int sight = new SerializedObject(guard).FindProperty("sightBlockers").intValue;
                        guard.enabled = false;
                        if (SeenSpot(guard.transform.position, 7f, sight, DoorOf(director), out var spot)) Teleport(player, spot);
                        guard.enabled = true;
                        shotAt = now; shot++;
                        return;
                    }
                    case 5: // aviso do salto: a marca já fixa e enchendo
                        if (guard.MarkerVisible && guard.CurrentMode == GuardEnemy.Mode.Jump && guard.LandingLocked)
                        {
                            if (lockSeen < 0f) lockSeen = now;
                            if (now - lockSeen > 0.35f) { Capture("04_aviso_do_salto.png"); shot++; shotAt = now; }
                        }
                        else if (now - shotAt > 15f) { errors.Add("Sem salto para capturar"); Finish(errors); }
                        return;
                    case 6: // a queda: logo depois de pousar
                        if (guard.IsFlying) flySeen = now;
                        else if (flySeen > 0f && now - flySeen > 0.25f) { Capture("05_queda.png"); shot++; shotAt = now; }
                        else if (now - shotAt > 15f) { errors.Add("Sem queda para capturar"); Finish(errors); }
                        return;
                    case 7: // golpe de perto: espera o Guarda se recuperar e o põe de frente para o jogador
                        if (now - shotAt < 3f) return;
                        guard.enabled = false;
                        Teleport(player, guard.transform.position + guard.transform.forward * 1.9f);
                        guard.enabled = true;
                        shotAt = now; shot++;
                        return;
                    case 8:
                        if (WarnOn(guard) && guard.CurrentMode == GuardEnemy.Mode.Slam) { Capture("06_golpe_de_perto.png"); shot++; shotAt = now; }
                        else if (now - shotAt > 10f) { errors.Add("Sem golpe de perto para capturar"); Finish(errors); }
                        return;
                    default:
                        if (now - shotAt > 1.5f) Finish(errors);
                        return;
                }

                void SectorShots()
                {
                    switch (shot)
                    {
                        case 0:
                            if (shotAt < 0f) shotAt = now;
                            if (now - shotAt > 2.5f) { Capture("07_onda_cheia_setor3.png"); shot++; shotAt = now; }
                            return;
                        case 1: // um lampejo num Civil, de perto
                        {
                            var flashes = Object.FindAnyObjectByType<FaceFlashDirector>();
                            var civil = Object.FindObjectsByType<CivilianEnemy>().FirstOrDefault(c => !c.Combatant.IsDead);
                            if (civil == null) { errors.Add("Sem Civil para o lampejo"); Finish(errors); return; }
                            foreach (var e in Object.FindObjectsByType<EnemyBrain>()) e.enabled = false;
                            flashes.Configure(FaceFlashRules.Sector3, 3);
                            Teleport(player, civil.transform.position + new Vector3(2.2f, 0f, 2.6f));
                            if (!flashes.TryFlashNow(civil, 2f, Time.time)) { errors.Add("O lampejo não começou"); Finish(errors); return; }
                            shotAt = now; shot++;
                            return;
                        }
                        case 2:
                            if (now - shotAt > 0.5f) { Capture("08_lampejo.png"); shot++; shotAt = now; }
                            return;
                        default:
                            if (now - shotAt > 1.5f) Finish(errors);
                            return;
                    }
                }
            }, null);

            void Capture(string name)
            {
                var window = EditorWindow.GetWindow(System.Type.GetType("UnityEditor.GameView,UnityEditor"));
                window.position = new Rect(0, 0, 1920, 1110);
                window.Repaint();
                ScreenCapture.CaptureScreenshot(Path.Combine(CaptureDir, name));
            }

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Capturas4_7] Capturas em " + CaptureDir + "; erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Capturas4_7] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }
    }
}
