using System;
using System.Collections.Generic;
using Huancas.Minigames;

// Pruebas automáticas del sistema de sesiones independientes por jugador.
// Ejecutar:  dotnet run --project Tools/SessionTests
static class Program
{
    static int passed, failed;

    static void Check(string name, bool ok, string detail = "")
    {
        if (ok) { passed++; Console.WriteLine("  [OK]   " + name); }
        else { failed++; Console.WriteLine("  [FALLO] " + name + (detail.Length > 0 ? "  -> " + detail : "")); }
    }

    const float DT = 0.01f;

    static SessionInput Dir(int sym)
    {
        var i = new SessionInput();
        if (sym == 0) i.Up = true; else if (sym == 1) i.Right = true; else if (sym == 2) i.Down = true; else i.Left = true;
        return i;
    }

    // Bots "perfectos": leen el estado interno de SU sesión y actúan en el momento justo
    static SessionInput Bot(PlayerMinigameSession s, CoopLink link)
    {
        var inp = new SessionInput();
        if (s.State != SessionState.Playing) return inp;
        switch (s.Kind)
        {
            case MinigameKind.Punteria:
                inp.Action = Math.Abs(s.Cursor - s.TargetX) < 0.05f;
                break;
            case MinigameKind.RitmoAndes:
                foreach (var n in s.Notes)
                    if (n.State == 0 && Math.Abs(s.Elapsed + DT - n.Time) < DT * 0.6f)
                    {
                        int[] laneToSym = { 3, 2, 0, 1 }; // carril 0 izq, 1 abajo, 2 arriba, 3 der
                        return Dir(laneToSym[n.Lane]);
                    }
                break;
            case MinigameKind.Aros:
                {
                    AroTarget t = null;
                    foreach (var c in s.Targets) if (!c.Ringed && (t == null || c.Points > t.Points)) t = c;
                    if (t == null) t = s.Targets[0];
                    if (s.Stage == 0) inp.Action = Math.Abs(s.AngleValue - t.X) < 0.02f;
                    else inp.Action = Math.Abs(s.PowerValue - t.Y) < 0.02f;
                    break;
                }
            case MinigameKind.Memoria:
                if (s.MemPhase == 1 && s.MemInputIdx < s.MemSequence.Count) return Dir(s.MemSequence[s.MemInputIdx]);
                break;
            case MinigameKind.Preparacion:
                if (s.TaskIdx < s.Tasks.Count) return Dir(s.Tasks[s.TaskIdx].Tool);
                break;
            case MinigameKind.OfrendaCoop:
                for (int i = 0; i < CoopLink.BeatCount; i++)
                    if (CoopLink.BeatOwner(i) == s.PlayerId && link.BeatState[i] == 0 &&
                        Math.Abs(link.Clock - CoopLink.BeatTime(i)) < DT * 0.6f) inp.Action = true;
                break;
        }
        return inp;
    }

    static void Step(PlayerMinigameSession[] ss, CoopLink link, bool[] useBot, SessionInput[] manual = null)
    {
        link.Tick(DT);
        for (int p = 0; p < ss.Length; p++)
        {
            SessionInput inp = useBot[p] ? Bot(ss[p], link) : (manual != null ? manual[p] : default(SessionInput));
            ss[p].Tick(DT, inp);
        }
    }

    static void RunUntil(PlayerMinigameSession[] ss, CoopLink link, bool[] useBot, Func<bool> done, float maxSeconds = 300f)
    {
        int frames = (int)(maxSeconds / DT);
        for (int f = 0; f < frames && !done(); f++) Step(ss, link, useBot);
    }

    static PlayerMinigameSession[] NewPair() { return new[] { new PlayerMinigameSession(0), new PlayerMinigameSession(1) }; }

    static void Main()
    {
        Console.WriteLine("=== PRUEBAS DE INDEPENDENCIA DE JUGADORES ===");

        // 1. J1 entra al minijuego 1 y J2 permanece explorando
        {
            var ss = NewPair(); var link = new CoopLink();
            ss[0].Begin(MinigameKind.Punteria, 1);
            for (int i = 0; i < 300; i++) Step(ss, link, new[] { true, false });
            Check("1. J1 juega el minijuego 1 y la sesión de J2 sigue libre (Idle, sin tiempo ni puntos)",
                ss[0].State == SessionState.Playing || ss[0].State == SessionState.Finished,
                "J1=" + ss[0].State);
            Check("   J2 no fue arrastrado: Idle, Elapsed=0, Score=0",
                ss[1].State == SessionState.Idle && ss[1].Elapsed == 0f && ss[1].Score == 0 && ss[1].BoothId == -1);
        }

        // 2. J2 entra al minijuego 3 mientras J1 sigue jugando el 1
        {
            var ss = NewPair(); var link = new CoopLink();
            ss[0].Begin(MinigameKind.Punteria, 11);
            for (int i = 0; i < 200; i++) Step(ss, link, new[] { true, false });
            float j1ElapsedBefore = ss[0].Elapsed;
            ss[1].Begin(MinigameKind.Aros, 22);
            for (int i = 0; i < 100; i++) Step(ss, link, new[] { true, true });
            Check("2. J2 inicia el minijuego 3 (Aros) mientras J1 sigue en el 1 (Puntería)",
                ss[1].Kind == MinigameKind.Aros && ss[0].Kind == MinigameKind.Punteria);
            Check("   J1 no se reinició ni cambió de minijuego al entrar J2", ss[0].Elapsed > j1ElapsedBefore);
            Check("   Cada jugador tiene su propio temporizador",
                Math.Abs(ss[1].Elapsed - 1.0f) < 0.05f && ss[0].Elapsed > 2.9f,
                "J1=" + ss[0].Elapsed + " J2=" + ss[1].Elapsed);
        }

        // 3. Ambos juegan el MISMO minijuego en instancias independientes
        {
            var ss = NewPair(); var link = new CoopLink();
            ss[0].Begin(MinigameKind.Punteria, 5);
            ss[1].Begin(MinigameKind.Punteria, 5);
            RunUntil(ss, link, new[] { true, false }, () => ss[0].State == SessionState.Finished);
            Check("3. Mismo minijuego en instancias independientes: J1 termina con puntos",
                ss[0].State == SessionState.Finished && ss[0].Score >= 120, "J1 score=" + ss[0].Score);
            Check("   J2 (que no tocó nada) conserva 0 puntos, 0 lanzamientos y sigue jugando",
                ss[1].State == SessionState.Playing && ss[1].Score == 0 && ss[1].Throws == 0,
                "J2=" + ss[1].State + " score=" + ss[1].Score);
        }

        // 4. J2 finaliza antes que J1 / J1 finaliza antes que J2 (resultados independientes)
        {
            var ss = NewPair(); var link = new CoopLink();
            ss[0].Begin(MinigameKind.Memoria, 3);
            ss[1].Begin(MinigameKind.Preparacion, 4);
            RunUntil(ss, link, new[] { false, true }, () => ss[1].State == SessionState.Finished);
            Check("4a. J2 finaliza antes que J1 (Preparación del campeón)", ss[1].State == SessionState.Finished && ss[1].Result != null);
            Check("    J1 sigue jugando su Memoria sin resultado ni cambios", ss[0].State == SessionState.Playing && ss[0].Result == null);
            int j2Score = ss[1].Result.Score;
            RunUntil(ss, link, new[] { true, false }, () => ss[0].State == SessionState.Finished);
            Check("4b. J1 finaliza después; el resultado de J2 no se modifica",
                ss[0].State == SessionState.Finished && ss[1].Result.Score == j2Score);
            Check("    Puntuaciones independientes (J1=" + ss[0].Result.Score + ", J2=" + ss[1].Result.Score + ")",
                ss[0].Result.PlayerId == 0 && ss[1].Result.PlayerId == 1);
        }

        // 5. Cancelar de J1 no afecta a J2
        {
            var ss = NewPair(); var link = new CoopLink();
            ss[0].Begin(MinigameKind.Aros, 8);
            ss[1].Begin(MinigameKind.Aros, 8);
            for (int i = 0; i < 100; i++) Step(ss, link, new[] { false, false });
            float e2 = ss[1].Elapsed;
            ss[0].Tick(DT, new SessionInput { Cancel = true });
            for (int i = 0; i < 50; i++) Step(ss, link, new[] { false, false });
            Check("5. J1 sale del minijuego: J1 vuelve a Idle y J2 continúa su partida",
                ss[0].State == SessionState.Idle && ss[1].State == SessionState.Playing && ss[1].Elapsed > e2);
        }

        // 6. No se puede iniciar un segundo minijuego sobre una sesión activa
        {
            var s = new PlayerMinigameSession(0);
            s.Begin(MinigameKind.Memoria, 1);
            s.Begin(MinigameKind.Punteria, 2);
            Check("6. Una sesión activa ignora un segundo Begin()", s.Kind == MinigameKind.Memoria);
        }

        // 7. Cooperativo: requiere a los dos
        {
            var ss = NewPair(); var link = new CoopLink();
            ss[0].Begin(MinigameKind.OfrendaCoop, 1, link);
            for (int i = 0; i < 300; i++) Step(ss, link, new[] { false, false });
            Check("7a. Cooperativo: con un solo jugador la ofrenda NO empieza (espera compañero)",
                ss[0].State == SessionState.WaitingPartner && !link.Running);
            ss[1].Begin(MinigameKind.OfrendaCoop, 2, link);
            Step(ss, link, new[] { false, false });
            Check("7b. Al unirse el segundo jugador empiezan los dos", ss[0].State == SessionState.Playing && ss[1].State == SessionState.Playing);
            RunUntil(ss, link, new[] { true, true }, () => ss[0].State == SessionState.Finished && ss[1].State == SessionState.Finished);
            Check("7c. Con los dos jugando la ofrenda se completa con medalla de oro para ambos",
                ss[0].Result != null && ss[1].Result != null && ss[0].Result.Medal == 3 && ss[1].Result.Medal == 3,
                "J1=" + (ss[0].Result == null ? -1 : ss[0].Result.Score) + " J2=" + (ss[1].Result == null ? -1 : ss[1].Result.Score));
        }
        {
            var ss = NewPair(); var link = new CoopLink();
            ss[0].Begin(MinigameKind.OfrendaCoop, 1, link);
            ss[1].Begin(MinigameKind.OfrendaCoop, 2, link);
            RunUntil(ss, link, new[] { true, false }, () => ss[0].State == SessionState.Finished && ss[1].State == SessionState.Finished);
            Check("7d. Si solo uno participa NO puede completar la actividad cooperativa por su cuenta",
                ss[0].Result != null && ss[0].Result.Medal < 3 && ss[1].Result.Score == 0,
                "J1=" + ss[0].Result.Score + " medalla=" + ss[0].Result.Medal);
        }

        // 8. Cada minijuego individual es completable (la IA perfecta consigue al menos plata)
        foreach (MinigameKind k in new[] { MinigameKind.Punteria, MinigameKind.RitmoAndes, MinigameKind.Aros, MinigameKind.Memoria, MinigameKind.Preparacion })
        {
            var ss = NewPair(); var link = new CoopLink();
            ss[0].Begin(k, 77);
            RunUntil(ss, link, new[] { true, false }, () => ss[0].State == SessionState.Finished);
            var r = ss[0].Result;
            Check("8. " + MinigameInfo.Title(k) + ": se completa (puntos " + (r == null ? -1 : r.Score) + "/" + MinigameInfo.MaxScore(k) + ", medalla " + (r == null ? -1 : r.Medal) + ")",
                r != null && r.Medal >= 2);
        }

        // 9. Progresión independiente: orden libre y distinto, 5 desafíos cada uno
        {
            var pr = new[] { new PlayerProgress(0), new PlayerProgress(1) };
            var order0 = new[] { MinigameKind.Punteria, MinigameKind.Aros, MinigameKind.RitmoAndes, MinigameKind.Preparacion, MinigameKind.Memoria };
            var order1 = new[] { MinigameKind.RitmoAndes, MinigameKind.Punteria, MinigameKind.Memoria, MinigameKind.Aros, MinigameKind.Preparacion };
            var ss = NewPair(); var link = new CoopLink();
            for (int step = 0; step < 5; step++)
            {
                // J1 y J2 juegan en paralelo cada uno su propio minijuego distinto
                ss[0].Begin(order0[step], 100 + step);
                ss[1].Begin(order1[step], 200 + step);
                RunUntil(ss, link, new[] { true, true }, () => ss[0].State == SessionState.Finished && ss[1].State == SessionState.Finished);
                pr[0].Record(ss[0].Result); pr[1].Record(ss[1].Result);
                if (step == 1)
                    Check("9a. A mitad de camino cada jugador lleva SU propio progreso (J1=" + pr[0].CompletedCount + ", J2=" + pr[1].CompletedCount + ")",
                        pr[0].CompletedCount == 2 && pr[1].CompletedCount == 2 && pr[0].IsDone(MinigameKind.Aros) && !pr[1].IsDone(MinigameKind.Aros));
                ss[0].Reset(); ss[1].Reset();
            }
            Check("9b. J1 completó sus cinco desafíos en su orden", pr[0].AllIndividualDone);
            Check("9c. J2 completó sus cinco desafíos en su orden", pr[1].AllIndividualDone);
            Check("9d. Medallas guardadas individualmente (J1 O/P/B = " + pr[0].Gold + "/" + pr[0].Silver + "/" + pr[0].Bronze + ", J2 = " + pr[1].Gold + "/" + pr[1].Silver + "/" + pr[1].Bronze + ")",
                pr[0].Gold + pr[0].Silver + pr[0].Bronze == 5 && pr[1].Gold + pr[1].Silver + pr[1].Bronze == 5);

            // Que J1 termine todo no completa nada de J2
            var solo0 = new PlayerProgress(0); var solo1 = new PlayerProgress(1);
            var s0 = new PlayerMinigameSession(0);
            s0.Begin(MinigameKind.Preparacion, 5);
            var link2 = new CoopLink();
            for (int f = 0; f < 20000 && s0.State != SessionState.Finished; f++) s0.Tick(DT, Bot(s0, link2));
            solo0.Record(s0.Result);
            solo1.Record(s0.Result); // intento de registrar el resultado de J1 en el progreso de J2 -> debe rechazarse
            Check("9e. El resultado de J1 jamás completa los desafíos de J2", solo0.CompletedCount == 1 && solo1.CompletedCount == 0);
        }

        // 10. Tiempo agotado: finaliza solo esa sesión
        {
            var ss = NewPair(); var link = new CoopLink();
            ss[0].Begin(MinigameKind.Aros, 1);
            ss[1].Begin(MinigameKind.Memoria, 1);
            for (int i = 0; i < 8000; i++) Step(ss, link, new[] { false, false });
            Check("10. Al agotarse el tiempo de Aros (75 s) solo J1 finaliza; Memoria de J2 (180 s) sigue activa",
                ss[0].State == SessionState.Finished && ss[1].State == SessionState.Playing);
        }

        Console.WriteLine();
        Console.WriteLine("RESULTADO: " + passed + " correctas, " + failed + " fallidas");
        Environment.Exit(failed == 0 ? 0 : 1);
    }
}
