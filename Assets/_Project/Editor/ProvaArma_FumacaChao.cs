using System.Collections.Generic;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Feedback;
using LastResort.Hud;
using LastResort.Room;
using LastResort.Style;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>Segunda metade da fumaça da arma: o cano que se pega, conta, quebra e atravessa a porta, e o rifle que recusa.</summary>
    public static partial class ProvaArma
    {
        static ArtProofKit Kit => Resources.Load<ArtProofKit>(ArtProof.KitPath);

        static void Kill(Combatant who)
        {
            who.Health.Reset(20);
            who.ReceiveHit(new HitInfo(Team.Player, 20, Vector3.forward, 0f, "fumaça"));
        }

        static bool PipeShown(Ring ring) => PipeSkin(ring).enabled;

        static SkinnedMeshRenderer PipeSkin(Ring ring) => ring.bridge.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s => s.name == "Cano");

        /// <summary>Quantos canos se veem agora, no chão, no ar e na mão: tem de ser sempre um.</summary>
        static int PipesSeen(Ring ring) => FloorWeapon.All.Count + (ring.player.GetComponent<WeaponPickup>().Flying != null ? 1 : 0) + (PipeShown(ring) ? 1 : 0);

        /// <summary>Pega o cano num caso: mede quando sai do chão, quando chega, o maior salto num quadro e se algum quadro teve zero ou dois canos.</summary>
        static IEnumerable<float> PickCase(Ring ring, WeaponDropData drop, string name, float start, Vector2 stick, System.Action soon, List<string> errors)
        {
            var pickup = ring.player.GetComponent<WeaponPickup>();
            Vector3 view = CombatMath.Flatten(Camera.main.transform.forward), right = Vector3.Cross(Vector3.up, view);
            Vector3 way = stick == Vector2.zero ? view : (view * stick.y + right * stick.x).normalized;
            ring.player.SetWeapon(Kit.weapon);
            ClearFloor();
            ring.Reset();
            ring.Aim(way);
            foreach (float w in Frames(40)) yield return w;
            PlacePlayer(ring.player, ring.home - way * start);
            var item = FloorWeapon.Place(drop, ring.home, 30f);
            ring.Aim(way, stick);
            Vector3 last = WeaponCarrier.Center(item.GetComponentInChildren<Renderer>());
            int left = -1, arrived = -1, wrong = 0;
            float jump = 0f;
            string steps = "";
            for (int f = 0; f < 50; f++)
            {
                yield return 0f;
                if (PipesSeen(ring) != 1) wrong++;
                if (left < 0 && pickup.Flying != null)
                {
                    left = f;
                    soon?.Invoke();
                }
                if (arrived < 0 && PipeShown(ring)) arrived = f;
                Vector3 now = PipeShown(ring) ? WeaponCarrier.Center(PipeSkin(ring)) : pickup.Flying != null ? pickup.Flying.Body.position : last;
                if (arrived < 0 || arrived == f) { jump = Mathf.Max(jump, Vector3.Distance(now, last)); steps += $" {Vector3.Distance(now, last):F2}"; }
                last = now;
            }
            int leftover = Object.FindObjectsByType<FloorWeapon>().Length;
            Debug.Log($"[ProvaArma] pegar {name}: saiu no quadro {left}, chegou {arrived - left} depois, maior salto {jump:F2} m, quadros{steps[^Mathf.Min(steps.Length, 50)..]}");
            if (left < 0 || arrived < left || arrived - left > 9 || wrong > 0 || leftover > 0 || jump > 0.45f || ring.player.HeldPiece != "Cano")
                errors.Add($"Pegar {name}: saiu {left}, chegou {arrived}, salto {jump:F2}, quadros com zero ou dois canos {wrong}, sobras {leftover}, na mão {ring.player.HeldPiece}");
        }

        /// <summary>O rifle encostado em cada parede e canto da sala, com o jogador ao lado e o aviso na tela: chama a cada lugar, depois de conferir.</summary>
        static IEnumerable<float> PanelAtEdges(Ring ring, WeaponDropData drop, List<string> errors, System.Func<string, IEnumerable<float>> each)
        {
            var pickup = ring.player.GetComponent<WeaponPickup>();
            Vector3 view = CombatMath.Flatten(Camera.main.transform.forward), right = Vector3.Cross(Vector3.up, view);
            foreach (var (name, side) in new[] { ("cima", Vector2.up), ("baixo", Vector2.down), ("esquerda", Vector2.left), ("direita", Vector2.right),
                ("cima-direita", Vector2.one), ("cima-esquerda", new Vector2(-1f, 1f)), ("baixo-direita", new Vector2(1f, -1f)), ("baixo-esquerda", -Vector2.one) })
            {
                Vector3 way = (view * side.y + right * side.x).normalized;
                NavMesh.SamplePosition(ring.home, out var from, 3f, NavMesh.AllAreas);
                NavMesh.Raycast(from.position, from.position + way * 60f, out var wall, NavMesh.AllAreas);
                ClearFloor();
                ring.Reset();
                PlacePlayer(ring.player, new Vector3(wall.position.x, ring.home.y, wall.position.z) - way * 0.9f);
                ring.Aim(way);
                foreach (float w in Frames(70)) yield return w; // a câmera desliza até ele
                var item = FloorWeapon.Place(drop, new Vector3(wall.position.x, ring.home.y, wall.position.z) - way * 0.2f, 70f);
                foreach (var foe in ring.dummies) foe.transform.position = ring.home + Vector3.down * 50f;
                yield return 0f;
                pickup.Panel.Show(item);
                foreach (float w in Frames(6)) yield return w;
                var size = ((RectTransform)GameObject.Find("RecusaDaArma").transform).rect.size;
                var area = pickup.Panel.Area;
                var gun = RefusalSpot.WeaponArea(RefusalPanel.OnCanvas(Camera.main, size, item.transform.position));
                var body = RefusalSpot.BodyArea(RefusalPanel.OnCanvas(Camera.main, size, ring.player.transform.position + Vector3.up * 0.9f));
                if (area.xMin < 0f || area.yMin < 0f || area.xMax > size.x || area.yMax > size.y || area.Overlaps(gun) || area.Overlaps(body) || pickup.RefusalText == "")
                    errors.Add($"Aviso na parede {name}: {area} na tela {size}, arma em {gun}, jogador em {body}, texto '{pickup.RefusalText}'");
                if (each != null) foreach (float w in each(name)) yield return w;
            }
            ClearFloor();
        }

        static void ClearFloor()
        {
            foreach (var item in FloorWeapon.All.ToArray()) Object.DestroyImmediate(item.gameObject);
        }

        /// <summary>Anda reto e devolve quanto andou por quadro (para provar que nada lhe tira o controle).</summary>
        static IEnumerable<float> Walk(Ring ring, int frames, System.Action<int, float> each)
        {
            for (int f = 0; f < frames; f++)
            {
                Vector3 was = ring.player.transform.position;
                yield return 0f;
                each(f, Vector3.Distance(was, ring.player.transform.position) / Dt);
            }
        }

        static IEnumerator<float> FloorScript(List<string> errors, Ring ring)
        {
            void Expect(bool ok, string what) { if (!ok) errors.Add(what); }
            var kit = Kit;
            var pipeDrop = kit.DropOf(EnemyRole.Civilian);
            var rifleDrop = kit.DropOf(EnemyRole.Ranged);
            var pipe = pipeDrop.weapon;
            var player = ring.player;
            var hud = Object.FindAnyObjectByType<CombatHud>();
            var pickup = player.GetComponent<WeaponPickup>();
            Vector3 view = CombatMath.Flatten(Camera.main.transform.forward);

            // O Civil morre e o cano fica no chão, perto do corpo; de longe não se pega.
            ring.Reset();
            ring.Aim(view);
            foreach (float w in Frames(30)) yield return w;
            ring.Place(3f, 0f, 1);
            var body = ring.dummies[1];
            yield return 0f; // o modelo só se solta no lugar certo depois de um quadro desenhado ali
            Kill(body.Combatant);
            foreach (float w in Frames(20)) yield return w;
            Expect(FloorWeapon.All.Count == 0, "O cano caiu antes do corpo");
            foreach (float w in Frames(50)) yield return w;
            Expect(FloorWeapon.All.Count == 1 && FloorWeapon.All[0].Data == pipeDrop, "O Civil devia deixar o cano: " + FloorWeapon.All.Count);
            if (FloorWeapon.All.Count != 1) yield break;
            var onFloor = FloorWeapon.All[0];
            float away = Vector3.Distance(new Vector3(onFloor.transform.position.x, ring.home.y, onFloor.transform.position.z), ring.home + ring.ahead * 3f);
            Expect(away < 2f, $"O cano caiu a {away:F1} m do corpo");
            Expect(player.HeldPiece == null && !PipeShown(ring), "Pegou de longe");

            // Correndo por cima: pega sem perder um passo, e a HUD mostra.
            onFloor.transform.position = new Vector3(ring.home.x, onFloor.transform.position.y, ring.home.z) + view * 1f;
            PlacePlayer(player, ring.home - view * 1.6f);
            ring.Aim(view, Vector2.up);
            float slowest = 99f, fastest = 0f;
            int takenAt = -1;
            bool gesture = false;
            foreach (float w in Walk(ring, 34, (f, speed) =>
            {
                if (takenAt < 0 && player.HeldPiece == "Cano") takenAt = f;
                if (f > 8) { slowest = Mathf.Min(slowest, speed); fastest = Mathf.Max(fastest, speed); }
                gesture |= takenAt >= 0 && pickup.Flying != null;
            })) yield return w;
            Debug.Log($"[ProvaArma] pegou no quadro {takenAt}, passo de {slowest:F2} a {fastest:F2} m/s");
            Expect(takenAt > 0 && gesture, "Devia pegar o cano correndo: quadro " + takenAt + ", gesto " + gesture);
            Expect(fastest - slowest < 0.2f && slowest > 1f, $"O passo mudou ao pegar: {slowest:F2} a {fastest:F2}");
            Expect(player.Weapon == pipe && PipeShown(ring) && FloorWeapon.All.Count == 0, "Cano na mão e fora do chão: " + player.WeaponName + ", " + PipeShown(ring) + ", " + FloorWeapon.All.Count);
            Expect(hud.WeaponText == "Cano" && hud.WeaponDrawing is PipeGlyph && hud.WeaponMarks == (4, 4), "HUD com o cano: " + hud.WeaponText + " " + hud.WeaponMarks);

            // Parado, na diagonal, com golpe logo depois e com esquiva no meio: sempre um cano só, do chão até a mão.
            foreach (float w in PickCase(ring, pipeDrop, "correndo", 2f, Vector2.up, null, errors)) yield return w;
            foreach (float w in PickCase(ring, pipeDrop, "parado", 0.3f, Vector2.zero, null, errors)) yield return w;
            foreach (float w in PickCase(ring, pipeDrop, "diagonal", 2f, Vector2.one, null, errors)) yield return w;
            foreach (float w in PickCase(ring, pipeDrop, "esquivando", 2f, Vector2.up, () => ring.input.ScriptDodge(), errors)) yield return w;
            string struck = null;
            foreach (float w in PickCase(ring, pipeDrop, "golpeando", 2f, Vector2.up, () =>
            {
                ring.input.ScriptAttack();
                struck = player.WeaponName;
            }, errors)) yield return w;
            Expect(struck == "Cano" && player.Wear.Left == 4, "O golpe logo depois de tocar já é do cano: " + struck + ", " + player.Wear.Left);

            // Com um cano na mão, o outro fica onde está e a arma travada nem é tentada.
            ring.Reset();
            ring.Aim(view);
            FloorWeapon.Place(pipeDrop, ring.home, 0f);
            FloorWeapon.Place(rifleDrop, ring.home + view * 0.8f, 0f);
            foreach (float w in Frames(40)) yield return w;
            Expect(FloorWeapon.All.Count == 2 && FloorWeapon.All.All(i => !i.Refused) && pickup.RefusalText == "", "Com o cano na mão nada devia acontecer no chão");
            ClearFloor();

            // Golpe no vazio não gasta. Os que acertam gastam um cada, em sequência, e o quarto quebra: o seguinte já é soco.
            var seen = new List<Seen>();
            foreach (float w in Watch(ring, seen, 60, f => f == 0)) yield return w;
            Expect(player.Wear.Left == 4, "Golpe no vazio gastou o cano: " + player.Wear.Left);
            seen.Clear();
            int broke = 0;
            float brokeAt = -1f, hold = 0f;
            void OnBroke(WeaponData _) { broke++; brokeAt = hold; }
            player.WeaponBroke += OnBroke;
            ring.Reset();
            ring.Place(1.3f);
            foreach (float w in Frames(20)) yield return w;
            foreach (float w in Watch(ring, seen, 170, f => { hold = f * Dt; return f % 6 == 0; }, _ => ring.Place(1.2f))) yield return w;
            player.WeaponBroke -= OnBroke;
            Debug.Log("[ProvaArma] cano: " + Text(seen) + $"; quebrou em {brokeAt:F2} s");
            Expect(seen.Count >= 6 && seen.Take(6).Select(s => s.clip).SequenceEqual(new[] { "cano1", "cano2", "cano1", "cano2", "soco1", "soco2" }), "Sequência do cano: " + Text(seen));
            Expect(seen.Count >= 5 && seen.Take(5).Select(s => s.damage).SequenceEqual(new[] { 34, 46, 34, 46, 16 }), "Dano do cano: " + Text(seen));
            Expect(broke == 1, "Quebrou " + broke + " vezes");
            Expect(player.WeaponName == "Punhos" && !PipeShown(ring) && hud.WeaponText == "Punhos" && hud.WeaponMarks.total == 0, "Depois de quebrar: " + hud.WeaponText + " " + hud.WeaponMarks);
            if (seen.Count >= 4) Debug.Log($"[ProvaArma] cano: {(34 + 46) / (seen[2].at - seen[0].at):F0} de dano por segundo");

            // Um golpe que pega dois inimigos conta um só.
            player.SetWeapon(pipe);
            ring.Reset();
            foreach (float w in Frames(60)) yield return w;
            var second = Foes.FirstOrDefault(f => !ring.dummies.Contains(f)) ?? ring.dummies.Skip(2).FirstOrDefault();
            if (second != null)
            {
                int i = ring.dummies.IndexOf(second);
                ring.Place(1.2f, -0.5f);
                ring.Place(1.2f, 0.5f, i);
                seen.Clear();
                foreach (float w in Watch(ring, seen, 50, f => f == 0)) yield return w;
                Expect(ring.Lost() == 34 && ring.Lost(i) == 34 && player.Wear.Left == 3, $"Dois num golpe: {ring.Lost()} e {ring.Lost(i)}, restam {player.Wear.Left}");
            }
            else Expect(false, "Falta um terceiro Civil para o golpe em dois");

            // Alcance de cada golpe do cano, como o dos socos.
            for (int which = 0; which < 2; which++)
            {
                float far = 0f, near = 0f;
                for (float d = 1.6f; d < 2.8f; d += 0.1f)
                {
                    player.SetWeapon(pipe);
                    ring.Reset();
                    foreach (float w in Frames(30)) yield return w;
                    int wanted = which;
                    float at = d;
                    seen.Clear();
                    foreach (float w in Watch(ring, seen, 30 + which * 26, f => f < 2 + which * 20 && f % 6 == 0, s => { if (s == wanted) ring.Place(at); })) yield return w;
                    if (ring.Lost() == pipe.strikes[which].attack.damage) far = d; else if (near == 0f) near = d;
                    foreach (float w in Frames(30)) yield return w;
                }
                var a = pipe.strikes[which].attack;
                float radius = ring.Foe.GetComponent<CapsuleCollider>() != null ? ring.Foe.GetComponent<CapsuleCollider>().radius : 0.4f, limit = a.reach + a.radius + a.lungeDistance + radius;
                Debug.Log($"[ProvaArma] alcance do {pipe.strikes[which].clip}: acerta até {far:F1} m, erra a partir de {near:F1} m (limite {limit:F2})");
                Expect(far >= limit - 0.3f && far <= limit + 0.01f && near > far && near - far < 0.11f, $"Alcance do {pipe.strikes[which].clip}: {far:F1} / {near:F1}, limite {limit:F2}");
            }

            // No meio do golpe e da esquiva nada se pega; acabou, pega.
            player.SetWeapon(kit.weapon);
            ring.Reset();
            foreach (float w in Frames(60)) yield return w;
            ring.input.ScriptAttack();
            foreach (float w in Frames(3)) yield return w;
            FloorWeapon.Place(pipeDrop, player.transform.position, 0f);
            bool early = false;
            for (int f = 0; f < 80 && player.HeldPiece == null; f++)
            {
                bool busy = !player.IsFree;
                yield return 0f;
                early |= busy && !player.IsFree && player.HeldPiece != null;
            }
            Expect(!early && player.HeldPiece == "Cano", "Pegar no meio do golpe: " + early + ", " + player.HeldPiece);
            // Atacar no meio do gesto de pegar: o golpe sai na hora, já com o cano.
            ring.Place(1.2f);
            ring.input.ScriptAttack();
            foreach (float w in Frames(2)) yield return w;
            Expect(player.StrikeClip == "cano1" && player.Phase == AttackPhase.Windup && ring.bridge.Act == CharacterAct.Strike, "Golpe logo depois de pegar: " + player.StrikeClip + " " + ring.bridge.Act);
            foreach (float w in Frames(60)) yield return w;
            Expect(player.Wear.Left == 3, "Restam " + player.Wear.Left);

            // Atravessa a porta com os golpes que restam; tentativa nova começa de punhos.
            ArteA1.NextRoom();
            foreach (float w in Frames(40)) yield return w;
            Expect(Player != player && Player.WeaponName == "Cano" && Player.Wear.Left == 3 && Object.FindAnyObjectByType<CombatHud>().WeaponMarks == (3, 4), "Sala seguinte: " + Player.WeaponName + " " + Player.Wear.Left);
            RunState.Reprint();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            foreach (float w in Frames(40)) yield return w;
            Expect(Player.WeaponName == "Punhos" && !Player.Wear.Breakable, "Tentativa nova: " + Player.WeaponName);

            foreach (float w in ArteA1.Steps(RefusalScript(errors))) yield return w;
        }

        static IEnumerator<float> RefusalScript(List<string> errors)
        {
            void Expect(bool ok, string what) { if (!ok) errors.Add(what); }
            var rifleDrop = Kit.DropOf(EnemyRole.Ranged);

            // Uma sala com os cinco tipos: um Atirador de verdade morre e deixa o rifle.
            ArtProof.OnlyCivilians = false;
            ArteA1.NextRoom();
            foreach (float w in Frames(40)) yield return w;
            Player.Combatant.GodMode = true;
            ShooterEnemy shooter = null;
            for (int f = 0; f < 1200 && shooter == null; f++)
            {
                shooter = Object.FindObjectsByType<ShooterEnemy>().FirstOrDefault(s => !s.Combatant.IsDead);
                if (shooter == null && f % 30 == 0)
                    foreach (var foe in Object.FindObjectsByType<EnemyBrain>().Where(b => !b.Combatant.IsDead)) Kill(foe.Combatant);
                yield return 0f;
            }
            Expect(shooter != null, "Nenhum Atirador apareceu na sala mista");
            if (shooter == null) yield break;
            foreach (var f in Object.FindObjectsByType<CombatFeedback>()) f.enabled = false; // o congelamento do impacto usa o relógio real
            foreach (var foe in Object.FindObjectsByType<EnemyBrain>())
            {
                foe.enabled = false;
                if (foe.TryGetComponent(out NavMeshAgent agent)) agent.enabled = false;
            }
            ClearFloor();
            Vector3 fell = shooter.transform.position;
            Kill(shooter.Combatant);
            foreach (float w in Frames(70)) yield return w;
            var rifle = FloorWeapon.All.FirstOrDefault(i => i.Data == rifleDrop);
            Expect(rifle != null && Vector3.Distance(rifle.transform.position, new Vector3(fell.x, rifle.transform.position.y, fell.z)) < 2f, $"O Atirador devia deixar o rifle: morto em {fell}, no chão {string.Join(", ", FloorWeapon.All.Select(i => i.Data.name + i.transform.position))}");
            ClearFloor();

            // Correndo por ele: a mão se estende, a arma recusa, e o passo não muda.
            ArtProof.OnlyCivilians = true;
            ArteA1.NextRoom();
            foreach (float w in Frames(60)) yield return w;
            var ring = new Ring();
            var player = ring.player;
            var pickup = player.GetComponent<WeaponPickup>();
            Vector3 view = CombatMath.Flatten(Camera.main.transform.forward);
            ClearFloor();
            foreach (float w in Frames(500)) yield return w; // o intervalo entre recusas, se alguma saiu na sala mista
            rifle = FloorWeapon.Place(rifleDrop, ring.home + view * 0.6f, 30f);
            PlacePlayer(player, ring.home - view * 2.2f);
            ring.Aim(view, Vector2.up);
            float slowest = 99f, fastest = 0f, arm = 0f;
            int refusedAt = -1;
            string text = "";
            bool running = true, readFirst = false;
            foreach (float w in Walk(ring, 44, (f, speed) =>
            {
                readFirst |= pickup.Reading && !rifle.Refused;
                if (refusedAt < 0 && rifle.Refused) refusedAt = f;
                if (f > 8) { slowest = Mathf.Min(slowest, speed); fastest = Mathf.Max(fastest, speed); running &= ring.bridge.Act == CharacterAct.Move; }
                arm = Mathf.Max(arm, ring.bridge.ArmWeight);
                if (pickup.RefusalText != "") text = pickup.RefusalText;
            })) yield return w;
            Debug.Log($"[ProvaArma] recusa no quadro {refusedAt}, braço {arm:F2}, passo de {slowest:F2} a {fastest:F2} m/s, texto '{text}'");
            Expect(refusedAt > 0 && rifle.ShowingRefusal && arm > 0.95f && running, $"Recusa correndo: quadro {refusedAt}, braço {arm:F2}, correndo {running}");
            Expect(readFirst, "A arma devia ler a mão antes de acusar");
            Expect(text == "MATERIAL GENÉTICO DESCONHECIDO", "Texto da recusa: " + text);
            Expect(fastest - slowest < 0.2f && slowest > 1f, $"O passo mudou na recusa: {slowest:F2} a {fastest:F2}");
            Expect(player.WeaponName == "Punhos" && FloorWeapon.All.Contains(rifle), "O rifle não pode sair do chão");
            foreach (float w in Frames(24)) yield return w;
            Expect(!pickup.Reading && ring.bridge.ArmWeight < 0.05f, $"Depois da recusa o braço volta ao corpo: {ring.bridge.ArmWeight:F2}");

            // A luta segue: durante o sinal, o soco sai e acerta. O segundo rifle espera o intervalo; o primeiro nunca mais recusa.
            ring.Reset();
            ring.Aim(view);
            rifle.transform.position = ring.home;
            var other = FloorWeapon.Place(rifleDrop, ring.home + view * 0.7f, 0f);
            ring.Place(1.1f);
            var seen = new List<Seen>();
            foreach (float w in Watch(ring, seen, 60, f => f == 0)) yield return w;
            Expect(seen.Count == 1 && seen[0].damage == 16, "Soco durante a recusa: " + Text(seen));
            Expect(!other.Refused, "Duas recusas coladas");
            ring.Reset();
            float waited = 0f;
            while (!other.Refused && waited < 10f) { yield return 0f; waited += Dt; }
            Expect(other.Refused && waited > 4f, $"A segunda recusa saiu depois de {waited:F1} s");
            Object.DestroyImmediate(other.gameObject);
            bool again = false;
            for (int f = 0; f < 540; f++) { yield return 0f; again |= f > 120 && (rifle.ShowingRefusal || ring.bridge.ArmBusy); }
            Expect(!again, "O mesmo rifle recusou duas vezes");

            // O golpe corta o gesto antes do toque: não conta, e ela tenta de novo depois.
            var third = FloorWeapon.Place(rifleDrop, ring.home + view * 0.7f, 0f);
            for (int f = 0; f < 30 && !ring.bridge.ArmBusy; f++) yield return 0f;
            ring.input.ScriptAttack();
            foreach (float w in Frames(4)) yield return w;
            Expect(!third.Refused && !ring.bridge.ArmBusy && ring.bridge.Act == CharacterAct.Strike, "O golpe devia cortar a mão estendida");
            foreach (float w in Frames(70)) yield return w;
            Expect(third.Refused, "Depois do golpe ela devia tentar de novo");

            foreach (float w in PanelAtEdges(ring, rifleDrop, errors, null)) yield return w;

            // Trocar de sala com o cano no ar: ele fica na mão, sem sobra.
            ring.Reset();
            ring.Aim(view);
            foreach (float w in Frames(40)) yield return w;
            FloorWeapon.Place(Kit.DropOf(EnemyRole.Civilian), player.transform.position + view * 0.4f, 0f);
            for (int f = 0; f < 10 && pickup.Flying == null; f++) yield return 0f;
            Expect(pickup.Flying != null, $"O cano devia estar no ar: livre {player.IsFree}, na mão {player.HeldPiece}, lendo {pickup.Reading}, frente {Vector3.Dot(player.transform.forward, view):F2}, no chão {FloorWeapon.All.Count}, tempo {Time.timeScale}");
            ArteA1.NextRoom();
            foreach (float w in Frames(60)) yield return w;
            ring = new Ring(); // a sala nova tem outro jogador
            player = ring.player;
            pickup = player.GetComponent<WeaponPickup>();
            Expect(player.HeldPiece == "Cano" && PipeShown(ring) && pickup.Flying == null && Object.FindObjectsByType<FloorWeapon>().Length == 0, "Sala trocada no meio do voo: " + player.HeldPiece + ", " + PipeShown(ring));
            player.SetWeapon(Kit.weapon);
            ClearFloor();
        }
    }
}
