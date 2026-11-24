using System;
using System.Collections.Generic;

// =============================================================================================
// SISTEMA DE SESIONES DE MINIJUEGOS INDEPENDIENTES POR JUGADOR
// ---------------------------------------------------------------------------------------------
// Lógica pura C# (sin dependencias de UnityEngine) para poder verificarla con pruebas automáticas.
// Cada jugador tiene su PROPIA PlayerMinigameSession: minijuego, estado, temporizador, puntuación,
// progreso, resultado y finalización. Ninguna sesión lee ni escribe el estado de otra, salvo el
// minijuego cooperativo (OfrendaCoop), que comparte únicamente el CoopLink.
// =============================================================================================
namespace Huancas.Minigames
{
    public enum MinigameKind
    {
        Punteria = 0,      // La puntería del ciclista (fichas a objetivos andinos)
        RitmoAndes = 1,    // Ritmo de los Andes (zampoña, quena, charango, bombo)
        Aros = 2,          // El desafío de los aros (feria artesanal)
        Memoria = 3,       // Memoria de los Huancas (símbolos y señales de la carrera)
        Preparacion = 4,   // Preparación del campeón (herramientas y mantenimiento)
        OfrendaCoop = 5    // Ofrenda a la Pachamama (COOPERATIVO: requiere a los dos jugadores)
    }

    public enum SessionState { Idle = 0, WaitingPartner = 1, Playing = 2, Finished = 3 }

    /// <summary>Entrada de un único jugador en este fotograma (flancos "wasPressedThisFrame").</summary>
    public struct SessionInput
    {
        public bool Action, Up, Down, Left, Right, Cancel;
    }

    public sealed class SessionResult
    {
        public int PlayerId;
        public MinigameKind Kind;
        public int Score, Hits, Errors, MaxScore;
        public float Time;
        public int Medal; // 0 = ninguna, 1 = bronce, 2 = plata, 3 = oro
    }

    public sealed class RhythmNote { public int Lane; public float Time; public int State; } // 0 pendiente, 1 acierto, 2 fallo
    public sealed class AroTarget { public float X, Y, Radius; public int Points; public bool Ringed; public string Name; }
    public sealed class RepairTask { public string Problem; public int Tool; }

    public static class MinigameInfo
    {
        public static int MaxScore(MinigameKind k)
        {
            switch (k)
            {
                case MinigameKind.Punteria: return 240;
                case MinigameKind.RitmoAndes: return 420;
                case MinigameKind.Aros: return 350;
                case MinigameKind.Memoria: return 450;
                case MinigameKind.Preparacion: return 240;
                default: return 135;
            }
        }

        public static int MedalFor(MinigameKind k, int score)
        {
            float r = score / (float)MaxScore(k);
            if (r >= 0.75f) return 3;
            if (r >= 0.50f) return 2;
            if (r >= 0.25f) return 1;
            return 0;
        }

        public static bool IsCooperative(MinigameKind k) { return k == MinigameKind.OfrendaCoop; }

        public static string Title(MinigameKind k)
        {
            switch (k)
            {
                case MinigameKind.Punteria: return "LA PUNTERÍA DEL CICLISTA";
                case MinigameKind.RitmoAndes: return "RITMO DE LOS ANDES";
                case MinigameKind.Aros: return "EL DESAFÍO DE LOS AROS";
                case MinigameKind.Memoria: return "MEMORIA DE LOS HUANCAS";
                case MinigameKind.Preparacion: return "PREPARACIÓN DEL CAMPEÓN";
                default: return "OFRENDA A LA PACHAMAMA";
            }
        }

        public static string Hint(MinigameKind k)
        {
            switch (k)
            {
                case MinigameKind.Punteria: return "Lanza la ficha cuando la mira cruce el centro del blanco";
                case MinigameKind.RitmoAndes: return "Toca la nota cuando llegue a la línea dorada";
                case MinigameKind.Aros: return "1º fija el ángulo   2º fija la fuerza";
                case MinigameKind.Memoria: return "Mira la secuencia y repítela";
                case MinigameKind.Preparacion: return "Elige la herramienta correcta para cada avería";
                default: return "Cooperativo: toca solo en TU turno, sin romper la cadena";
            }
        }
    }

    /// <summary>Progreso INDIVIDUAL de un jugador (minijuegos completados, mejores puntajes y medallas).</summary>
    public sealed class PlayerProgress
    {
        public readonly int PlayerId;
        public readonly HashSet<MinigameKind> Completed = new HashSet<MinigameKind>();
        public readonly Dictionary<MinigameKind, int> Best = new Dictionary<MinigameKind, int>();
        public readonly Dictionary<MinigameKind, int> BestMedal = new Dictionary<MinigameKind, int>();
        public int Gold, Silver, Bronze;

        public PlayerProgress(int id) { PlayerId = id; }

        public bool IsDone(MinigameKind k) { return Completed.Contains(k); }
        public int CompletedCount { get { return Completed.Count; } }
        public bool AllIndividualDone
        {
            get
            {
                for (int i = 0; i < 5; i++) if (!Completed.Contains((MinigameKind)i)) return false;
                return true;
            }
        }

        public void Record(SessionResult r)
        {
            if (r == null || r.PlayerId != PlayerId) return;
            Completed.Add(r.Kind);
            int prevBest; Best.TryGetValue(r.Kind, out prevBest);
            if (r.Score > prevBest) Best[r.Kind] = r.Score;
            int prevMedal; BestMedal.TryGetValue(r.Kind, out prevMedal);
            if (r.Medal > prevMedal)
            {
                // Se reemplaza la medalla anterior de ese minijuego por la mejor lograda
                if (prevMedal == 3) Gold--; else if (prevMedal == 2) Silver--; else if (prevMedal == 1) Bronze--;
                if (r.Medal == 3) Gold++; else if (r.Medal == 2) Silver++; else if (r.Medal == 1) Bronze++;
                BestMedal[r.Kind] = r.Medal;
            }
        }
    }

    /// <summary>Vínculo cooperativo: es lo ÚNICO que comparten dos sesiones, y solo en el minijuego cooperativo.</summary>
    public sealed class CoopLink
    {
        public const int BeatCount = 12;
        public const float FirstBeat = 2.0f;
        public const float BeatGap = 0.9f;
        public const float Window = 0.38f;

        public readonly PlayerMinigameSession[] Members = new PlayerMinigameSession[2];
        public readonly int[] BeatState = new int[BeatCount]; // 0 pendiente, 1 acierto, 2 fallo
        public float Clock;
        public bool Running;
        public int Chain;

        public static float BeatTime(int i) { return FirstBeat + i * BeatGap; }
        public static int BeatOwner(int i) { return i % 2; }
        public static float EndTime { get { return BeatTime(BeatCount - 1) + Window + 0.4f; } }

        public void Join(PlayerMinigameSession s) { Members[s.PlayerId & 1] = s; }
        public void Leave(PlayerMinigameSession s)
        {
            int i = s.PlayerId & 1;
            if (Members[i] == s) Members[i] = null;
        }

        public bool PartnerPresent(int playerId)
        {
            var o = Members[1 - (playerId & 1)];
            return o != null && o.IsActive;
        }

        /// <summary>Se llama UNA vez por fotograma desde el gestor del nivel (antes de las sesiones).</summary>
        public void Tick(float dt)
        {
            var a = Members[0];
            var b = Members[1];
            if (!Running)
            {
                if (a != null && b != null && a.State == SessionState.WaitingPartner && b.State == SessionState.WaitingPartner)
                {
                    Running = true;
                    Clock = 0f;
                    Chain = 0;
                    for (int i = 0; i < BeatCount; i++) BeatState[i] = 0;
                    a.StartCoopPlay();
                    b.StartCoopPlay();
                }
                return;
            }

            Clock += dt;
            for (int i = 0; i < BeatCount; i++)
            {
                if (BeatState[i] != 0) continue;
                var owner = Members[BeatOwner(i)];
                bool absent = owner == null || owner.State != SessionState.Playing;
                if (absent && Clock > BeatTime(i) + Window)
                {
                    BeatState[i] = 2;
                    Chain = 0;
                }
            }

            bool anyPlaying = (a != null && a.State == SessionState.Playing) || (b != null && b.State == SessionState.Playing);
            if (!anyPlaying) Running = false;
        }
    }

    /// <summary>Sesión de minijuego de UN jugador. Tiene todo su propio estado.</summary>
    public sealed class PlayerMinigameSession
    {
        public readonly int PlayerId;

        public MinigameKind Kind { get; private set; }
        public SessionState State { get; private set; }
        public float Elapsed { get; private set; }
        public float TimeLimit { get; private set; }
        public int Score { get; private set; }
        public int Hits { get; private set; }
        public int Errors { get; private set; }
        public string Feedback { get; private set; }
        public float FeedbackTimer { get; private set; }
        public int EventSeq { get; private set; }
        public int LastPoints { get; private set; }
        public SessionResult Result { get; private set; }
        public CoopLink Link { get; private set; }
        public int BoothId = -1; // puesto físico donde juega (lo usa el nivel para posicionar la cámara)

        public bool IsActive { get { return State == SessionState.Playing || State == SessionState.WaitingPartner; } }

        Random rng;

        // ---- Puntería ----
        public const int PunteriaThrows = 8;
        public float Cursor { get; private set; }
        public float TargetX { get; private set; }
        public int Throws { get; private set; }
        public float LastThrowCursor { get; private set; }
        float aimPhase;

        // ---- Aros ----
        public const int AroRings = 8;
        public int Stage { get; private set; }            // 0 = ángulo, 1 = fuerza
        public float AngleValue { get; private set; }
        public float PowerValue { get; private set; }
        public float LockedAngle { get; private set; }
        public int RingsLeft { get; private set; }
        public float LastLandX { get; private set; }
        public float LastLandY { get; private set; }
        public int LastHitTarget { get; private set; }
        public readonly List<AroTarget> Targets = new List<AroTarget>();
        float anglePhase, powerPhase;

        // ---- Ritmo ----
        public readonly List<RhythmNote> Notes = new List<RhythmNote>();

        // ---- Memoria ----
        public readonly List<int> MemSequence = new List<int>();
        public int MemRound { get; private set; }
        public int MemPhase { get; private set; }         // 0 muestra, 1 entrada, 2 pausa
        public int LitSymbol { get; private set; }
        public int MemInputIdx { get; private set; }
        public int Lives { get; private set; }
        float memClock, memTimer, litTimer;

        // ---- Preparación ----
        public readonly List<RepairTask> Tasks = new List<RepairTask>();
        public int TaskIdx { get; private set; }
        public float TaskTimer { get; private set; }
        int taskWrong;

        public PlayerMinigameSession(int playerId)
        {
            PlayerId = playerId;
            State = SessionState.Idle;
            Feedback = "";
        }

        // ------------------------------------------------------------------------------------
        // Ciclo de vida
        // ------------------------------------------------------------------------------------
        public void Begin(MinigameKind kind, int seed, CoopLink link = null)
        {
            if (IsActive) return; // no se puede iniciar un segundo minijuego sobre la misma sesión
            Kind = kind;
            rng = new Random(seed);
            Elapsed = 0f;
            Score = 0; Hits = 0; Errors = 0;
            Feedback = ""; FeedbackTimer = 0f;
            EventSeq = 0; LastPoints = 0;
            Result = null;
            Link = null;
            Notes.Clear(); MemSequence.Clear(); Tasks.Clear(); Targets.Clear();

            switch (kind)
            {
                case MinigameKind.Punteria:
                    TimeLimit = 60f; Throws = 0; aimPhase = 0f; Cursor = 0f; TargetX = 0f;
                    break;
                case MinigameKind.RitmoAndes:
                    BuildRhythm();
                    break;
                case MinigameKind.Aros:
                    TimeLimit = 75f; Stage = 0; RingsLeft = AroRings; anglePhase = 0f; powerPhase = 0f;
                    AngleValue = 0f; PowerValue = 0f; LastHitTarget = -1;
                    Targets.Add(new AroTarget { X = -0.65f, Y = 0.40f, Radius = 0.17f, Points = 20, Name = "Cántaro" });
                    Targets.Add(new AroTarget { X = 0.30f, Y = 0.55f, Radius = 0.17f, Points = 30, Name = "Botella de chicha" });
                    Targets.Add(new AroTarget { X = -0.15f, Y = 0.75f, Radius = 0.15f, Points = 40, Name = "Llama de barro" });
                    Targets.Add(new AroTarget { X = 0.65f, Y = 0.85f, Radius = 0.13f, Points = 60, Name = "Ekeko dorado" });
                    break;
                case MinigameKind.Memoria:
                    TimeLimit = 180f; MemRound = 1; Lives = 3; LitSymbol = -1;
                    StartMemoryRound();
                    break;
                case MinigameKind.Preparacion:
                    BuildRepairTasks();
                    break;
                case MinigameKind.OfrendaCoop:
                    if (link == null) throw new ArgumentNullException("link", "El minijuego cooperativo requiere un CoopLink");
                    Link = link;
                    TimeLimit = CoopLink.EndTime + 2f;
                    link.Join(this);
                    State = SessionState.WaitingPartner;
                    Feedback = "Esperando a tu compañero en la ofrenda...";
                    FeedbackTimer = 999f;
                    return;
            }
            State = SessionState.Playing;
        }

        internal void StartCoopPlay()
        {
            State = SessionState.Playing;
            Elapsed = 0f;
            Feedback = PlayerId == 0 ? "¡Tu turno cuando brille la ofrenda dorada!" : "¡Tu turno cuando brille la ofrenda turquesa!";
            FeedbackTimer = 2.5f;
        }

        public void Cancel()
        {
            if (Link != null) Link.Leave(this);
            State = SessionState.Idle;
            Result = null;
        }

        /// <summary>Descarta el resultado (el nivel ya lo registró) y deja la sesión lista para otro minijuego.</summary>
        public void Reset()
        {
            if (Link != null) Link.Leave(this);
            Link = null;
            State = SessionState.Idle;
            Result = null;
        }

        void Finish()
        {
            if (State == SessionState.Finished) return;
            State = SessionState.Finished;
            if (Link != null) Link.Leave(this);
            int max = MinigameInfo.MaxScore(Kind);
            Result = new SessionResult
            {
                PlayerId = PlayerId,
                Kind = Kind,
                Score = Score,
                Hits = Hits,
                Errors = Errors,
                MaxScore = max,
                Time = Elapsed,
                Medal = MinigameInfo.MedalFor(Kind, Score)
            };
        }

        void Say(string msg, float seconds = 1.6f) { Feedback = msg; FeedbackTimer = seconds; }

        void Event(int points)
        {
            EventSeq++;
            LastPoints = points;
        }

        // ------------------------------------------------------------------------------------
        // Actualización
        // ------------------------------------------------------------------------------------
        public void Tick(float dt, SessionInput inp)
        {
            if (State == SessionState.Idle || State == SessionState.Finished) return;
            if (FeedbackTimer < 900f) FeedbackTimer = Math.Max(0f, FeedbackTimer - dt);
            if (inp.Cancel) { Cancel(); return; }
            if (State == SessionState.WaitingPartner) return; // CoopLink.Tick nos pasa a Playing

            Elapsed += dt;
            switch (Kind)
            {
                case MinigameKind.Punteria: TickPunteria(dt, inp); break;
                case MinigameKind.RitmoAndes: TickRitmo(dt, inp); break;
                case MinigameKind.Aros: TickAros(dt, inp); break;
                case MinigameKind.Memoria: TickMemoria(dt, inp); break;
                case MinigameKind.Preparacion: TickPreparacion(dt, inp); break;
                case MinigameKind.OfrendaCoop: TickCoop(inp); break;
            }
            if (State == SessionState.Playing && Elapsed >= TimeLimit) Finish();
        }

        // ---- Puntería del ciclista ----
        void TickPunteria(float dt, SessionInput inp)
        {
            aimPhase += dt * (1.7f + 0.22f * Throws);
            Cursor = (float)Math.Sin(aimPhase);
            if (!inp.Action) return;

            float off = Math.Abs(Cursor - TargetX);
            int pts = off < 0.10f ? 30 : (off < 0.25f ? 20 : (off < 0.45f ? 10 : 0));
            LastThrowCursor = Cursor;
            Throws++;
            if (pts > 0)
            {
                Hits++; Score += pts;
                Say(pts == 30 ? "¡EN EL CENTRO! +30" : "¡Buen tiro! +" + pts);
            }
            else
            {
                Errors++;
                Say("Fallaste el blanco");
            }
            Event(pts);
            TargetX = (float)(rng.NextDouble() - 0.5);
            if (Throws >= PunteriaThrows) Finish();
        }

        // ---- Ritmo de los Andes ----
        void BuildRhythm()
        {
            int last = -1, repeat = 0;
            for (int i = 0; i < 28; i++)
            {
                int lane = rng.Next(4);
                if (lane == last && ++repeat >= 2) { lane = (lane + 1 + rng.Next(3)) % 4; repeat = 0; }
                if (lane != last) repeat = 0;
                last = lane;
                Notes.Add(new RhythmNote { Lane = lane, Time = 2.0f + 0.7f * i });
            }
            TimeLimit = Notes[Notes.Count - 1].Time + 2f;
        }

        const float RhythmWindow = 0.28f;
        const float RhythmPerfect = 0.12f;

        void HitLane(int lane)
        {
            RhythmNote best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < Notes.Count; i++)
            {
                var n = Notes[i];
                if (n.State != 0 || n.Lane != lane) continue;
                float d = Math.Abs(Elapsed - n.Time);
                if (d <= RhythmWindow && d < bestD) { best = n; bestD = d; }
            }
            if (best != null)
            {
                best.State = 1;
                int pts = bestD <= RhythmPerfect ? 15 : 8;
                Hits++; Score += pts;
                Say(pts == 15 ? "¡PERFECTO! +15" : "Bien +8", 0.8f);
                Event(pts);
            }
            else
            {
                Errors++; Score = Math.Max(0, Score - 3);
                Say("Fuera de compás", 0.8f);
                Event(-3);
            }
        }

        void TickRitmo(float dt, SessionInput inp)
        {
            if (inp.Left) HitLane(0);
            if (inp.Down) HitLane(1);
            if (inp.Up) HitLane(2);
            if (inp.Right) HitLane(3);

            bool allResolved = true;
            for (int i = 0; i < Notes.Count; i++)
            {
                var n = Notes[i];
                if (n.State == 0 && Elapsed > n.Time + RhythmWindow)
                {
                    n.State = 2; Errors++;
                    Say("Nota perdida", 0.7f);
                    Event(0);
                }
                if (n.State == 0) allResolved = false;
            }
            if (allResolved) Finish();
        }

        // ---- Desafío de los aros ----
        void TickAros(float dt, SessionInput inp)
        {
            int used = AroRings - RingsLeft;
            if (Stage == 0)
            {
                anglePhase += dt * (1.5f + 0.10f * used);
                AngleValue = (float)Math.Sin(anglePhase);
                if (inp.Action) { LockedAngle = AngleValue; Stage = 1; powerPhase = -(float)(Math.PI / 2.0); }
            }
            else
            {
                powerPhase += dt * (1.8f + 0.12f * used);
                PowerValue = 0.5f + 0.5f * (float)Math.Sin(powerPhase);
                if (inp.Action) ThrowRing();
            }
        }

        void ThrowRing()
        {
            float x = LockedAngle, y = PowerValue;
            LastLandX = x; LastLandY = y;
            int idx = -1; float bestD = float.MaxValue;
            for (int i = 0; i < Targets.Count; i++)
            {
                var t = Targets[i];
                if (t.Ringed) continue;
                float dx = x - t.X, dy = y - t.Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d <= t.Radius && d < bestD) { idx = i; bestD = d; }
            }
            LastHitTarget = idx;
            RingsLeft--;
            Stage = 0;
            anglePhase = 0f;
            if (idx >= 0)
            {
                var t = Targets[idx];
                t.Ringed = true; Hits++; Score += t.Points;
                Say("¡Aro en " + t.Name + "! +" + t.Points);
                Event(t.Points);
                bool all = true;
                for (int i = 0; i < Targets.Count; i++) if (!Targets[i].Ringed) all = false;
                if (all)
                {
                    Score += 25;
                    for (int i = 0; i < Targets.Count; i++) Targets[i].Ringed = false;
                    Say("¡Cuatro de cuatro! Bonificación +25", 2.2f);
                }
            }
            else
            {
                Errors++;
                Say("El aro cayó al suelo");
                Event(0);
            }
            if (RingsLeft <= 0) Finish();
        }

        // ---- Memoria de los Huancas ----
        void StartMemoryRound()
        {
            int need = 2 + MemRound;
            while (MemSequence.Count < need) MemSequence.Add(rng.Next(4));
            MemPhase = 0;
            memClock = -0.8f;
            MemInputIdx = 0;
            LitSymbol = -1;
        }

        void TickMemoria(float dt, SessionInput inp)
        {
            if (litTimer > 0f) { litTimer -= dt; if (litTimer <= 0f && MemPhase == 1) LitSymbol = -1; }

            if (MemPhase == 0)
            {
                memClock += dt;
                int len = 2 + MemRound;
                if (memClock < 0f) { LitSymbol = -1; return; }
                int idx = (int)(memClock / 0.8f);
                if (idx >= len) { MemPhase = 1; MemInputIdx = 0; LitSymbol = -1; Say("¡Ahora repítela!", 1.2f); return; }
                LitSymbol = (memClock % 0.8f) < 0.55f ? MemSequence[idx] : -1;
                return;
            }

            if (MemPhase == 2)
            {
                memTimer -= dt;
                if (memTimer <= 0f)
                {
                    if (MemRound > 6) { Finish(); return; }
                    StartMemoryRound();
                }
                return;
            }

            int sym = inp.Up ? 0 : (inp.Right ? 1 : (inp.Down ? 2 : (inp.Left ? 3 : -1)));
            if (sym < 0) return;
            LitSymbol = sym; litTimer = 0.25f;
            if (sym == MemSequence[MemInputIdx])
            {
                Hits++; Score += 10; MemInputIdx++;
                Event(10);
                if (MemInputIdx >= MemSequence.Count)
                {
                    Score += 20;
                    Say("¡Secuencia completa! +20");
                    MemRound++;
                    MemPhase = 2; memTimer = 1.0f; LitSymbol = -1;
                }
            }
            else
            {
                Errors++; Lives--;
                Event(0);
                Say(Lives > 0 ? "Símbolo equivocado. Te quedan " + Lives + " intentos" : "Sin intentos");
                if (Lives <= 0) { Finish(); return; }
                MemPhase = 2; memTimer = 1.0f; LitSymbol = -1;
            }
        }

        // ---- Preparación del campeón ----
        // Herramientas: 0 = Llave (↑), 1 = Bomba y parche (→), 2 = Aceite (↓), 3 = Destornillador (←)
        static readonly string[] ProblemText =
        {
            "Tuerca del eje floja", "Neumático sin aire", "Cadena seca y chirriante", "Tornillo del freno suelto",
            "Pinchazo en la llanta", "Pedal flojo", "Cadena oxidada", "Asiento desajustado (tuerca)",
            "Rueda con poco aire", "Tornillo del cambio desajustado"
        };
        static readonly int[] ProblemTool = { 0, 1, 2, 3, 1, 0, 2, 0, 1, 3 };

        void BuildRepairTasks()
        {
            var pool = new List<int>();
            for (int i = 0; i < ProblemText.Length; i++) pool.Add(i);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                int t = pool[i]; pool[i] = pool[j]; pool[j] = t;
            }
            for (int i = 0; i < 8; i++)
                Tasks.Add(new RepairTask { Problem = ProblemText[pool[i]], Tool = ProblemTool[pool[i]] });
            TimeLimit = 60f; TaskIdx = 0; TaskTimer = 0f; taskWrong = 0;
        }

        void TickPreparacion(float dt, SessionInput inp)
        {
            TaskTimer += dt;
            int tool = inp.Up ? 0 : (inp.Right ? 1 : (inp.Down ? 2 : (inp.Left ? 3 : -1)));
            if (tool < 0) return;

            var task = Tasks[TaskIdx];
            if (tool == task.Tool)
            {
                int bonus = TaskTimer < 3f ? (int)Math.Round(10f * (1f - TaskTimer / 3f)) : 0;
                int pts = 20 + bonus;
                Hits++; Score += pts;
                Say("¡Reparado! +" + pts);
                Event(pts);
                AdvanceTask();
            }
            else
            {
                Errors++; taskWrong++;
                Score = Math.Max(0, Score - 5);
                Event(-5);
                if (taskWrong >= 2) { Say("Esa avería se pasa al siguiente turno"); AdvanceTask(); }
                else Say("Herramienta equivocada -5");
            }
        }

        void AdvanceTask()
        {
            TaskIdx++; TaskTimer = 0f; taskWrong = 0;
            if (TaskIdx >= Tasks.Count) Finish();
        }

        // ---- Ofrenda a la Pachamama (cooperativo) ----
        void TickCoop(SessionInput inp)
        {
            var link = Link;
            if (link == null) { Finish(); return; }

            for (int i = 0; i < CoopLink.BeatCount; i++)
            {
                if (CoopLink.BeatOwner(i) != PlayerId || link.BeatState[i] != 0) continue;
                if (link.Clock > CoopLink.BeatTime(i) + CoopLink.Window)
                {
                    link.BeatState[i] = 2; link.Chain = 0; Errors++;
                    Say("¡Se rompió la cadena!", 1.0f);
                    Event(0);
                }
            }

            if (inp.Action)
            {
                int idx = -1; float bestD = float.MaxValue;
                for (int i = 0; i < CoopLink.BeatCount; i++)
                {
                    if (CoopLink.BeatOwner(i) != PlayerId || link.BeatState[i] != 0) continue;
                    float d = Math.Abs(link.Clock - CoopLink.BeatTime(i));
                    if (d <= CoopLink.Window && d < bestD) { idx = i; bestD = d; }
                }
                if (idx >= 0)
                {
                    link.BeatState[idx] = 1; link.Chain++;
                    int pts = 10 + Math.Min(link.Chain, 10) * 2;
                    Hits++; Score += pts;
                    Say("¡Ofrenda entregada! Cadena x" + link.Chain);
                    Event(pts);
                }
                else
                {
                    Errors++; Score = Math.Max(0, Score - 2);
                    Say("Aún no es tu turno", 0.8f);
                    Event(-2);
                }
            }

            if (link.Clock > CoopLink.EndTime) Finish();
        }
    }
}
