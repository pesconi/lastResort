using System;
using System.Collections;
using System.Collections.Generic;
using LastResort.Player;
using LastResort.Room;
using UnityEngine;

namespace LastResort.Diagnostics
{
    /// <summary>
    /// Volta pela maquete do final novo (<see cref="FinalMock"/>), igual no Editor e no <c>.exe</c>: em três pontos do corredor e em cada
    /// inclinação tira uma foto, conta as cápsulas que aparecem e confere que nada tapa o jogador, a esposa nem o botão.
    /// Só depois da memória 21, para nada parar o jogo no meio.
    /// </summary>
    public static class FinalMockRun
    {
        /// <summary>Uma cápsula conta como vista com um quarto da tampa à mostra.</summary>
        public const float SeenShare = 0.25f;

        public static IEnumerator Tour(FinalScene final, PlayerController hero, Func<string, IEnumerator> shot, List<string> errors)
        {
            var mock = FinalMock.Instance;
            var wife = final.Room.Wife.position;
            var stops = new (string name, Vector3 at)[]
            {
                ("a-inicio", new Vector3(0f, 0f, wife.z - 7f)),
                ("b-esposa", new Vector3(-0.8f, 0f, wife.z - 1.6f)),
                ("c-botao", final.Room.Button.position - Vector3.forward),
            };
            foreach (var stop in stops)
            {
                FinalRun.Put(hero, stop.at);
                yield return new WaitForSecondsRealtime(1.5f); // a câmera desliza até ele
                for (int i = 0; i < FinalMock.Tilts.Length; i++)
                {
                    mock.SetTilt(i);
                    yield return null;
                    var camera = Camera.main;
                    int Count(Predicate<FinalMock.Pod> which) => mock.CountVisible(camera, SeenShare, which);
                    Debug.Log($"[Maquete] {stop.name} {mock.Tilt:0} graus: {Count(null)} de {FinalMock.Total} na tela (atrás {Count(p => !p.front)}, frente {Count(p => p.front)}; " +
                        $"atrás por andar {Count(p => !p.front && p.tier == 0)}/{Count(p => !p.front && p.tier == 1)}/{Count(p => !p.front && p.tier == 2)}, " +
                        $"frente por andar {Count(p => p.front && p.tier == 0)}/{Count(p => p.front && p.tier == 1)}/{Count(p => p.front && p.tier == 2)}; destaque {Count(p => p.near)} de 7)");
                    var toCamera = -camera.transform.forward;
                    foreach (var (what, at) in new[] { ("o jogador", hero.transform.position), ("a esposa", wife), ("o botão", final.Room.Button.position) })
                        foreach (float height in new[] { 0.05f, 0.6f, 1.2f })
                            if (mock.Covered(new Vector3(at.x, height, at.z), toCamera)) errors.Add($"{what} tapado a {height} m em {stop.name}, {mock.Tilt:0} graus");
                    yield return shot(stop.name + "-" + mock.Tilt.ToString("0"));
                }
            }
            mock.SetTilt(FinalMock.Recommended);
        }

        /// <summary>Anda do começo do corredor até perto do botão pela entrada do jogo, com a física e a câmera de verdade.</summary>
        public static IEnumerator Walk(FinalScene final, PlayerController hero, Action<float> frame, float seconds)
        {
            var reader = hero.GetComponent<PlayerInputReader>();
            var camera = Camera.main.transform;
            var ahead = Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized;
            float first = final.Room.Wife.position.z - 7f, last = final.Room.Button.position.z - 1.2f, left = seconds;
            while (left > 0f)
            {
                FinalRun.Put(hero, new Vector3(-0.6f, 0f, first));
                reader.Script(new Vector2(camera.right.z, ahead.z), Vector2.zero);
                yield return null; // o salto de volta não conta
                float lap = 5f;
                while (hero.transform.position.z < last && lap > 0f && left > 0f)
                {
                    yield return null;
                    frame(Time.unscaledDeltaTime * 1000f);
                    lap -= Time.unscaledDeltaTime;
                    left -= Time.unscaledDeltaTime;
                }
                if (lap <= 0f) Debug.LogWarning("[Final] andando: parou em z " + hero.transform.position.z);
            }
            reader.EndScript();
        }
    }
}
