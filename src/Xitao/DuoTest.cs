// Standalone regression suite. Build beside Duo.cs with Roslyn:
// csc /nologo /codepage:65001 /out:DuoTest.exe Duo.cs DuoTest.cs
// Uses only disposable, uniquely named test channels. Does not start a pet.
using System;
using System.Diagnostics;
using System.Threading;

static class DuoTest {
    static int checks, cases, failed;
    static readonly int[] Duets = { 1, 2, 3, 5, 6, 7, 8, 9, 10, 11 };
    static readonly int[] Cheers = { 4, 12, 13, 14, 15 };
    static bool Duet(int id) { return Array.IndexOf(Duets, id) >= 0; }
    static bool Cheer(int id) { return Array.IndexOf(Cheers, id) >= 0; }
    // Black-box shuffle check. No reliance on a seed or any particular permutation.
    sealed class Pool {
        readonly int all;
        int seen, previous;
        public int rounds;
        public Pool(int[] ids) { foreach (int id in ids) all |= 1 << id; }
        public void Draw(int id) {
            int bit = 1 << id;
            Check(id > 0 && id <= 15 && (all & bit) != 0, "wrong pool: " + id);
            Check(id != previous, "adjacent repeat at round " + rounds + ": " + id);
            Check((seen & bit) == 0, "duplicate before pool emptied: " + id);
            previous = id; seen |= bit;
            if (seen == all) { ++rounds; seen = 0; }
        }
    }
    static void Check(bool condition, string label) {
        ++checks;
        if (!condition) throw new Exception(label);
    }
    static void Run(string name, Action test) {
        ++cases;
        try { test(); Console.WriteLine("PASS " + name); }
        catch (Exception e) { ++failed; Console.WriteLine("FAIL " + name + " - " + e); }
    }

    // Replies may briefly divert the gaze or change the expression, never replace the job pose.
    static bool SafeReply(DuoFrame f, bool worker) {
        return f.Active && f.IsReply && Cheer(f.Scene) && f.Butterfly == worker &&
               f.Hop == 0 && f.Twirl == 0 && f.Step == 0 && f.Bite == 0 && f.Wave == 0 &&
               f.Book == 0 && f.Doze == 0 && f.Die == 0 && f.Weight >= 0 && f.Weight <= 1;
    }

    sealed class Spot {
        public int x, y, size = 300;
        public bool visible = true, ready = true, auto = true, asleep, busy;
        public int invite, seen;
        public string message;
        public DuoFrame frame;
        public void Working(bool value) { busy = value; ready = !value; }
    }
    sealed class Pair {
        public DuoLink.Board board;
        public long now = 12345678;
        public readonly Spot w = new Spot(), b = new Spot { x = 245 };
        public void Tick(bool butterfly) {
            Spot p = butterfly ? b : w;
            p.frame = DuoLink.Advance(ref board, butterfly, now, p.x, p.y, p.size,
                    p.visible, p.ready, p.auto, p.asleep, p.invite, out p.message, p.busy);
            p.invite = 0;
            if (p.frame.Active) {
                ++p.seen;
                if (p.busy ? !SafeReply(p.frame, butterfly) : p.frame.IsReply)
                    throw new Exception("unexpected action for work status in scene " + p.frame.Scene);
            }
        }
        public void Both() { Tick(false); Tick(true); }
        public void For(long milliseconds) {
            long end = now + milliseconds;
            while (now < end) { now = Math.Min(now + 53, end); Both(); }
        }
        public void Scene(int scene) {
            Check(w.frame.Scene == scene && b.frame.Scene == scene, "expected both in scene " + scene);
            if (scene != 0) {
                Check(w.frame.Time == b.frame.Time, "phase mismatch");
                Check(!w.frame.Butterfly && b.frame.Butterfly, "reversed roles");
                Check(w.frame.Side * b.frame.Side == -1 &&
                      (scene > 3 || w.frame.LookX * b.frame.LookX < 0),
                      "must face each other");
            }
        }
        public int Shared(int previous = 0) {
            int id = w.frame.Scene;
            Check(Duet(id) && id != previous, "unexpected duet " + id + " after " + previous);
            Scene(id);
            return id;
        }
        public void Start() { Both(); For(1000); Scene(1); }
        public Spot Pet(bool butterfly) { return butterfly ? b : w; }
        public void Quiet(long ms) {
            int before = w.seen + b.seen;
            For(ms);
            Check(before == w.seen + b.seen, "unexpected frame during " + ms + " ms quiet period");
            Scene(0);
        }
        public int Support(bool worker, int expected = 4) {
            Spot idle = Pet(!worker), job = Pet(worker);
            Check(job.busy && SafeReply(job.frame, worker), "worker missing a safe reply");
            Check(idle.ready && Cheer(idle.frame.Scene) && !idle.frame.IsReply && idle.frame.Butterfly == !worker,
                  "only the idle partner should cheer");
            Check(job.frame.Scene == idle.frame.Scene && job.frame.Time == idle.frame.Time,
                  "reply and support must share one scene clock");
            if (expected != 0) Check(idle.frame.Scene == expected, "expected cheer " + expected);
            if (idle.frame.Scene == 4)
                Check(idle.frame.LookX * (Pet(worker).x - idle.x) > 0, "cheering in wrong direction");
            return idle.frame.Scene;
        }
        public void BeginWork(bool worker) {
            Pet(worker).Working(true);
            Both(); Quiet(1199); For(1); Support(worker);
        }
    }

    static void Sequence() {
        var p = new Pair();
        p.Both(); p.For(759); p.Scene(0);
        Check(p.board.Scene == 0, "started without settling");
        p.For(1); p.Scene(0);
        Check(p.board.Scene == 1 && p.board.Start > p.now, "missing synchronized lead-in");
        p.For(p.board.Start - p.now); p.Scene(1);
        var pool = new Pool(Duets);
        for (int i = 1; i <= 50; ++i) {
            int scene = p.Shared();
            pool.Draw(scene);
            p.For(DuoFrame.LengthMs - 1); p.Scene(scene);
            p.For(1); p.Scene(0);
            Check(p.board.NextAt > p.now + 45000, "automatic scenes should have a long pause");
            if (i == 50) break;
            p.For(p.board.NextAt - p.now - 1); p.Scene(0);
            Check(p.board.Scene == 0, "early repeat");
            p.For(1); p.For(p.board.Start - p.now);
        }
        Check(pool.rounds == 5, "incomplete automatic duet cycles");
    }
    static void Geometry() {
        var p = new Pair();
        // Opposite order, unequal sizes, second monitor above and left of the origin.
        p.w.x = -570; p.w.size = 540; p.w.y = -620;
        p.b.x = -671; p.b.size = 176; p.b.y = -307;
        p.Start();
        Check(p.b.frame.Side == 1 && p.w.frame.Side == -1, "left/right");
        Check(p.w.frame.LookY < 0 && p.b.frame.LookY > 0, "vertical gaze");
        Check(Math.Abs(p.b.frame.Gap * p.b.size - p.w.frame.Gap * p.w.size) < 1e-6, "gap");
        p.b.x = -155;
        p.For(55); p.Scene(1);
        Check(p.b.frame.Side == -1 && p.w.frame.Side == 1, "swapped left/right");
        p.b.y -= 200; p.For(55); p.Scene(0);
        Check(p.board.Near == 0, "different shelves");
        p = new Pair(); p.b.x = 0;
        p.Both(); p.For(2000); p.Scene(0);
        p.b.x = 330; p.For(2000); p.Scene(0);
        p.b.x = 300; p.For(1100); p.Scene(1);
        p.b.x = 330; p.For(100); p.Scene(1);
        p.b.x = 350; p.For(100); p.Scene(0);
        Check(p.board.Near == 0, "distance hysteresis");
    }
    static void DragAndClicks() {
        var p = new Pair(); p.Start();
        p.w.ready = false; p.w.x = 900; p.Both(); p.Scene(0);
        Check(p.board.Near == 0 && p.board.NextAt == 0, "drag away resets encounter");
        p.w.x = 0; p.For(1300); p.Scene(0);
        p.w.ready = true; p.For(1100); p.Shared(1);
        for (int i = 0; i < 60; ++i) {
            p.b.ready = false; p.For(80); p.Scene(0);
            p.b.ready = true; p.For(140); p.Scene(0);
        }
        p.w.invite = 2; p.Both(); p.For(900); p.Scene(2);
        p.b.ready = false; p.For(100); p.Scene(0);
        Check(p.board.Scene == 0, "click did not stop snack");
        p.b.ready = true; p.For(p.board.NextAt - p.now + 500); p.Shared(2);
    }
    static void BusyAndSleep() {
        var p = new Pair(); p.b.ready = false; p.Both(); p.For(2000); p.Scene(0);
        p.w.invite = 2; p.Both();
        Check(!String.IsNullOrEmpty(p.w.message), "busy invite feedback");
        p.b.ready = true; p.For(700); p.Scene(0);
        p.For(400); p.Scene(1);
        p.w.ready = false; p.Both(); p.Scene(0);
        p.For(86000); p.Scene(0);
        p.w.ready = true; p.b.asleep = true; p.Quiet(80000);
        p.b.asleep = false; p.For(1100); p.Shared(1);
        p.b.ready = false; p.For(100); p.Scene(0);
    }
    static void ExpiryAndTray() {
        foreach (bool missing in new[] { false, true }) {
            var p = new Pair(); p.Start();
            Spot gone = missing ? p.b : p.w;
            gone.visible = false; p.Tick(missing); p.Tick(!missing); p.Scene(0);
            Check(p.board.Near == 0, "hidden pet remained visible");
            gone.visible = true; p.Both(); p.For(1000); p.Shared();
            p.now += 881; p.Tick(!missing);
            Check(p.board.Scene == 0 && p.board.Near == 0, "expired peer still active");
            p.Tick(missing); p.Scene(0); p.For(1000); p.Shared();
            // One side stalls. The surviving endpoint continues to tick on its own.
            for (int i = 0; i < 15; ++i) { p.now += 100; p.Tick(!missing); }
            Check(p.board.Scene == 0 && p.board.Near == 0, "stalled partner");
            p.Tick(missing); p.Scene(0); p.For(1100); p.Shared();
            p.now += 70000; p.Tick(missing); p.Tick(!missing); p.Scene(0);
            Check(p.board.NextAt == 0, "resume must start fresh");
        }
    }
    static void Timing() {
        var p = new Pair();
        // Different launch times and refresh rates, shared monotonic time.
        for (int i = 0; i < 50; ++i) { p.now += 80; p.Tick(true); }
        p.now += 7200000;
        bool played = false;
        for (int i = 0; i < 420; ++i) {
            p.now += 17;
            p.Tick(false);
            if (i % 5 == 0) {
                p.Tick(true);
                if (p.b.frame.Active && p.w.frame.Active) { p.Scene(1); played = true; }
            } else if (p.w.frame.Active && p.b.frame.Active) {
                Check(Math.Abs(p.w.frame.Time - p.b.frame.Time) <= .069, "animation drift");
            }
        }
        Check(played, "different update rates never met");
        p.Scene(0);
    }
    static void Manual() {
        foreach (bool sender in new[] { false, true }) {
            var p = new Pair(); Spot self = sender ? p.b : p.w;
            self.auto = false; self.invite = 2; p.Tick(sender);
            Check(!String.IsNullOrEmpty(self.message), "absent invite feedback");
            p.b.x = 500; p.Both(); self.invite = 3; p.Tick(sender);
            Check(!String.IsNullOrEmpty(self.message), "distant invite feedback");
            p.b.x = 250; p.For(4000); p.Scene(0);
            foreach (int i in Duets) {
                self.invite = i; p.Tick(sender); p.For(1000); p.Scene(i);
                Check(self.message == null, "message stuck after successful invite");
                p.For(DuoFrame.LengthMs); p.Scene(0);
            }
            p.For(90000); p.Scene(0);
            self.auto = true; p.For(1100); p.Shared(11);
        }
    }
    static void Choreography() {
        for (int scene = 1; scene <= 15; ++scene) {
            foreach (bool b in new[] { false, true }) {
                Check(!DuoFrame.Sample(b, scene, -.01, 1, 0).Active, "early pose");
                Check(!DuoFrame.Sample(b, scene, DuoFrame.LengthMs * .001, 1, 0).Active, "late pose");
                bool snackSeen = false, openingSeen = false;
                for (int t = 0; t < DuoFrame.LengthMs; t += 10) {
                    var f = DuoFrame.Sample(b, scene, t * .001, b ? -1 : 1, 0);
                    Check(f.Active && !f.IsReply && f.Scene == scene && f.Butterfly == b,
                          "scene or role lost during motion " + scene);
                    if (scene == 4) {
                        Check(f.Active && f.Scene == 4 && f.Butterfly == b, "wrong support pose");
                        Check(f.Bite >= 0 && f.Bite <= 1 && (f.Bite == 0 || (t >= 2770 && t <= 4780)),
                              "support food outside the second gesture at " + t);
                        Check(f.Bite * f.Smile == 0 && f.Bite * f.Wave == 0,
                              "support food overlaps wave or smile at " + t);
                        if (f.Bite > .5) snackSeen = true;
                        if (t < 2770 && !String.IsNullOrEmpty(f.Line)) openingSeen = true;
                    }
                    Check(f.Weight >= 0 && f.Weight <= 1 && f.Wave * f.Bite == 0,
                          "overlap or invalid pose");
                }
                if (scene == 4)
                    Check(snackSeen && openingSeen, "missing opening encouragement or later food offer");
            }
        }
        var w = DuoFrame.Sample(false, 1, .8, 1, 0);
        var bfly = DuoFrame.Sample(true, 1, .8, -1, 0);
        Check(w.Wave > .9 && bfly.Wave == 0, "greeting order");
        Check(DuoFrame.Sample(true, 1, 2.2, -1, 0).Wave > .9, "answer");
        Check(DuoFrame.Sample(true, 2, 1, -1, 0).Bite > .9 &&
              DuoFrame.Sample(false, 2, 1, 1, 0).Bite == 0, "cake first");
        Check(DuoFrame.Sample(false, 2, 2.4, 1, 0).Bite > .9, "rice in return");
        Check(DuoFrame.Sample(true, 3, 3.15, -1, 0).Hop > .2 &&
              DuoFrame.Sample(false, 3, 3.15, 1, 0).Hop > .2, "joint jump");
    }
    static void ReplyPoses() {
        foreach (bool worker in new[] { false, true }) {
            foreach (int duet in Duets)
                Check(!DuoFrame.SampleReply(worker, duet, 3, 1, 0).Active, "reply to an ordinary duet");
            foreach (int id in Cheers) {
                Check(!DuoFrame.SampleReply(worker, id, -.001, 1, 0).Active, "premature reply");
                Check(!DuoFrame.SampleReply(worker, id, 5.2, 1, 0).Active, "reply survived scene");
                foreach (double side in new[] { -1d, 1d }) {
                    bool looked = false, spoke = false;
                    for (int ms = 0; ms < DuoFrame.LengthMs; ms += 10) {
                        double time = ms * .001;
                        var f = DuoFrame.SampleReply(worker, id, time, side * .8, side * .1);
                        Check(SafeReply(f, worker) && f.Scene == id && f.Time == time,
                              "unsafe or out-of-sync reply " + id + " at " + ms);
                        if (f.Weight > .01) {
                            Check(f.LookX * side > 0, "reply gaze away from helper");
                            looked = true;
                        }
                        if (!String.IsNullOrWhiteSpace(f.Line)) {
                            Check(ms >= 500, "worker answered before the scene began");
                            if (ms >= 1500) spoke = true;
                        }
                    }
                    Check(looked && spoke, "no reply line or glance, scene " + id);
                }
            }
        }
    }
    static Pair ReplyPair(bool worker, int id) {
        var p = ManualPair(id);
        // Keep feet aligned on a negative screen, with a different size for each partner.
        p.Pet(worker).Working(true); p.Pet(worker).size = 320;
        p.Pet(!worker).size = 240; p.Pet(!worker).y = 69;
        p.Pet(worker).x = -700; p.Pet(!worker).x = id % 2 == 0 ? -895 : -455;
        p.Both();
        p.Pet(!worker).invite = id; p.Tick(!worker); p.Tick(worker);
        p.Support(worker, id);
        return p;
    }
    static void ReplyTimeline() {
        foreach (bool worker in new[] { false, true }) {
            foreach (int id in Cheers) {
                var p = ReplyPair(worker, id);
                Spot job = p.Pet(worker), helper = p.Pet(!worker);
                long start = p.now;
                bool spoke = false;
                // 13 ms and 65 ms update intervals on the same clock.
                for (int step = 0; step < 400; ++step) {
                    p.now = start + 13 * step; p.Tick(!worker);
                    Check(!helper.frame.IsReply && helper.frame.Scene == id, "helper lost original action");
                    if (step % 5 != 0) continue;
                    p.Tick(worker); p.Support(worker, id);
                    double elapsed = (p.now - start) * .001;
                    Check(job.frame.Time == elapsed, "worker used local frame count");
                    var sample = DuoFrame.SampleReply(worker, id, elapsed,
                        (helper.x + helper.size * .5 - job.x - job.size * .5) / job.size,
                        (helper.y + helper.size * (worker ? .39 : .30)
                         - job.y - job.size * (worker ? .30 : .39)) / job.size);
                    Check(sample.Line == job.frame.Line && sample.Weight == job.frame.Weight,
                          "Advance returned a different reply than SampleReply");
                    if (job.frame.Weight > .01)
                        Check(job.frame.LookX * (helper.x - job.x) > 0, "wrong side after scaling");
                    if (!String.IsNullOrEmpty(job.frame.Line)) spoke = true;
                }
                Check(spoke, "live reply did not reach dialogue");
                p.now = start + 5199; p.Both(); p.Support(worker, id);
                p.now++; p.Both(); p.Scene(0); p.Quiet(600);
            }
        }
    }
    static void ReplyRecovery() {
        foreach (bool worker in new[] { false, true }) {
            foreach (int id in Cheers) {
                var p = ReplyPair(worker, id);
                Spot job = p.Pet(worker), helper = p.Pet(!worker);
                for (int reason = 0; reason < 7; ++reason) {
                    p.For(2900); p.Support(worker, id);
                    switch (reason) {
                        case 0: job.busy = false; break; // worker clicked, not idle
                        case 1: helper.ready = false; break;
                        case 2: helper.Working(true); break;
                        case 3: job.Working(false); break;
                        case 4: job.visible = false; break;
                        case 5: helper.visible = false; break;
                        case 6: p.now += 881; break;
                    }
                    p.Both(); p.Both(); p.Scene(0); p.Quiet(600);
                    job.Working(true); helper.Working(false); job.visible = helper.visible = true;
                    p.Both(); p.Quiet(200);
                    helper.invite = id; p.Tick(!worker); p.Tick(worker); p.Support(worker, id);
                    Check(job.frame.Time == 0 && String.IsNullOrEmpty(job.frame.Line),
                          "resumed an obsolete response after interruption");
                }
                job.Working(false); helper.Working(true); p.Both(); p.Both(); p.Scene(0);
                job.invite = id; p.Tick(worker); p.Tick(!worker); p.For(3100);
                p.Support(!worker, id);
                helper.Working(false); p.Both(); p.Both(); p.Scene(0);
                job.invite = 1; p.Tick(worker); p.For(800); p.Scene(1);
                Check(!job.frame.IsReply && !helper.frame.IsReply, "reply leaked into ordinary duet");
            }
        }
    }
    static void SupportTiming() {
        foreach (bool worker in new[] { false, true }) {
            var p = new Pair();
            p.BeginWork(worker);
            long elapsed = (long)Math.Round(p.Pet(!worker).frame.Time * 1000);
            Check(elapsed >= 0 && elapsed <= 299, "cheer began before 1200 ms of steady work");
            p.For(5199 - elapsed); p.Support(worker);
            p.For(1); p.Scene(0);
            p.Quiet(24799);
            // No earlier greeting, so finishing work should start the ordinary greeting schedule.
            p.Pet(worker).Working(false); p.Tick(worker); p.Tick(!worker);
            p.Quiet(760); p.Quiet(134); p.For(1); p.Scene(1);
        }
    }
    static void SupportCooldown() {
        foreach (bool worker in new[] { false, true }) {
            var p = new Pair();
            Spot job = p.Pet(worker), helper = p.Pet(!worker);
            p.Start(); p.For(5500); p.Scene(0);
            long next = p.board.NextAt;
            p.BeginWork(worker);
            Check(p.board.NextAt == next, "support consumed greeting cooldown");
            p.For(5400); p.Scene(0);
            job.Working(false); helper.Working(true);
            p.Both(); p.Quiet(1199); p.For(300);
            Check(p.Support(!worker, 0) != 4, "role swap reused the first cheer");
            p.For(5400); p.Scene(0);
            // Returning to the first worker must respect her cooldown, even after a role swap.
            job.Working(true); helper.Working(false); p.Both(); p.Quiet(10000);
            job.Working(false); p.Both();
            p.Quiet(next - p.now - 1); p.For(500); p.Shared(1);
        }
    }
    static void SupportInterrupted() {
        foreach (bool worker in new[] { false, true }) {
            for (int reason = 0; reason < 8; ++reason) {
                var p = new Pair();
                p.BeginWork(worker);
                Spot job = p.Pet(worker), helper = p.Pet(!worker);
                switch (reason) {
                    case 0: helper.ready = false; break; // pointer, menu or dragging in place
                    case 1: helper.visible = false; break;
                    case 2: job.visible = false; break;
                    case 3: job.x += 1000; break;
                    case 4: job.Working(false); break;
                    case 5: helper.Working(true); break;
                    case 6: job.busy = false; break; // worker clicked, still unavailable
                    case 7: p.now += 881; p.Tick(!worker);
                            Check(!helper.frame.Active, "stale worker still receiving cheers");
                            continue;
                }
                p.Both(); p.Both(); p.Scene(0);
                p.Quiet(reason == 4 ? 700 : 2200);
            }
            // Work starts in the middle of a normal scene: stop it, then cheer from one side.
            var active = new Pair(); active.Start();
            active.Pet(worker).Working(true); active.Tick(worker); active.Tick(!worker);
            active.Scene(0); active.Quiet(1199); active.For(300); active.Support(worker);
            active.Pet(worker).Working(false); active.Pet(!worker).Working(true);
            active.Both(); active.Both(); active.Scene(0);
            active.Quiet(1199); active.For(300);
            Check(active.Support(!worker, 0) != 4, "role swap restarted the first cheer");
        }
    }
    static void SupportEligibility() {
        foreach (bool worker in new[] { false, true }) {
            var p = new Pair(); Spot job = p.Pet(worker), helper = p.Pet(!worker);
            // ready=false alone means a user interaction, not a work status.
            job.ready = false; p.Both(); p.Quiet(8000);
            job.Working(true); helper.Working(true); p.Both(); p.Quiet(8000);
            helper.Working(false); helper.asleep = true; p.Both(); p.Quiet(8000);
            helper.asleep = false; helper.ready = false; p.Both(); p.Quiet(8000);
            helper.ready = true; p.Both(); p.Quiet(1199); p.For(300); p.Support(worker);
            // Alternating short task bursts must not add up to a sustained job.
            p = new Pair(); job = p.Pet(worker);
            for (int burst = 0; burst < 8; ++burst) {
                job.Working(true); p.Both(); p.Quiet(1050);
                job.Working(false); p.Both(); p.Quiet(350);
            }
            p.BeginWork(worker);
        }
    }
    static void SupportManual() {
        foreach (bool worker in new[] { false, true }) {
            foreach (bool disabled in new[] { false, true }) {
                var p = new Pair();
                p.Pet(disabled).auto = false;
                Spot job = p.Pet(worker), helper = p.Pet(!worker);
                job.Working(true); p.Both(); p.Quiet(10000);
                job.invite = 4; p.Tick(worker); p.Quiet(500);
                helper.invite = 1; p.Tick(!worker); p.Quiet(500);
                helper.invite = 4; p.Tick(!worker); p.For(400); p.Support(worker);
                p.For(5400); p.Quiet(80000);
                helper.invite = 4; p.Tick(!worker); p.For(400); p.Support(worker);
                job.Working(false); p.Both(); p.Both(); p.Quiet(1800);
                helper.invite = 4; p.Tick(!worker); p.Quiet(1000);
            }
        }
    }
    static void CheckDice(DuoFrame w, DuoFrame b, int expected) {
        Check(w.Scene == 11 && b.Scene == 11 && w.Die >= 1 && w.Die <= 6 && b.Die >= 1 && b.Die <= 6,
              "die outside 1..6");
        Check((w.Die - 1) + 6 * (b.Die - 1) == expected, "dice did not match the shared result");
        Check((w.Smile > .5) == (w.Die >= b.Die) && (b.Smile > .5) == (b.Die >= w.Die),
              "wrong winner's reaction");
        if (w.Die == b.Die) Check(w.Line == "真巧呀～" && b.Line == "一样大！", "wrong tie dialogue");
        else {
            var win = w.Die > b.Die ? w : b;
            var lose = w.Die < b.Die ? w : b;
            Check(win.Line == "我赢啦！" && lose.Line == "再来一局！", "winner and loser disagree");
        }
    }
    static void Dice() {
        for (int i = 0; i < 36; ++i) {
            foreach (double dx in new[] { -1d, 1d }) {
                var w = DuoFrame.Sample(false, 11, 3.6, dx, 0, i);
                var b = DuoFrame.Sample(true, 11, 3.6, -dx, 0, i);
                CheckDice(w, b, i);
            }
        }
        var p = ManualPair(104);
        for (int i = 0; i < 40; ++i) {
            bool sender = i % 2 == 1;
            p.Both(); p.Pet(sender).invite = 11; p.Tick(sender); p.For(700);
            p.Scene(11);
            int fixedRoll = p.board.Variation;
            int w = p.w.frame.Die, b = p.b.frame.Die;
            p.For(3000);
            Check(w == p.w.frame.Die && b == p.b.frame.Die, "dice changed during one play");
            CheckDice(p.w.frame, p.b.frame, fixedRoll);
            p.For(2000); p.Scene(0);
        }
    }
    static void AutoSupportShuffle() {
        foreach (bool swap in new[] { false, true }) {
            var p = new Pair();
            var pool = new Pool(Cheers);
            for (int i = 0; i < 25; ++i) {
                bool worker = swap && i % 2 == 1;
                p.Pet(worker).Working(true); p.Pet(!worker).Working(false);
                p.Both();
                long limit = p.now + 100000;
                while (!p.Pet(!worker).frame.Active && p.now < limit) p.For(230);
                int scene = p.Support(worker, i == 0 ? 4 : 0);
                pool.Draw(scene);
                p.For(5350); p.Scene(0);
            }
            Check(pool.rounds == 5, "support rotation incomplete");
        }
    }
    static void Revisit() {
        var d = new Pool(Duets); var c = new Pool(Cheers);
        var p = new Pair();
        // The same board survives all visits. Alternate who is on the left each time.
        for (int i = 0; i < 30; ++i) {
            bool worker = (i % 2) == 0;
            p.w.x = worker ? 0 : 245; p.b.x = worker ? 245 : 0;
            p.Both(); p.For(1000); d.Draw(p.Shared());
            if (i == 0) p.Scene(1);
            p.For(5500);
            p.Pet(worker).Working(true); p.Both(); p.For(1500);
            c.Draw(p.Support(worker, i == 0 ? 4 : 0));
            p.For(5500);
            p.w.x = -800; p.Both(); p.Both(); p.Scene(0);
            p.Pet(worker).Working(false); p.Quiet(90000);
        }
        Check(d.rounds == 3 && c.rounds == 6, "separation reset the shuffled pools");
    }
    // Switch roles and advertise both new statuses before sending an invitation.
    static int Request(Pair p, bool support, bool sender, int invite) {
        p.Pet(sender).Working(false); p.Pet(!sender).Working(support);
        p.Both();
        p.Pet(sender).invite = invite; p.Tick(sender); p.For(300);
        int actual = support ? p.Support(!sender, 0) : p.Shared();
        if (invite != 99) Check(actual == invite, "explicit invitation ignored: " + invite);
        p.For(DuoFrame.LengthMs); p.Scene(0);
        return actual;
    }
    static Pair ManualPair(int index) {
        var p = new Pair();
        p.now += (long)index * 7919;
        p.w.auto = p.b.auto = false;
        return p;
    }
    static void ForcedShuffle() {
        var p = ManualPair(1);
        var d = new Pool(Duets); var c = new Pool(Cheers);
        for (int i = 0; i < 100; ++i) {
            bool sender = (i % 2) == 1;
            d.Draw(Request(p, false, sender, 99));
            c.Draw(Request(p, true, !sender, 99));
        }
        Check(d.rounds == 10 && c.rounds == 20, "forced pools leaked into one another");
        // A user asking for surprise on first contact may see other scenes than 1 or 4.
        bool variedDuet = false, variedCheer = false;
        for (int i = 0; i < 64; ++i) {
            bool sender = i % 2 == 0;
            if (Request(ManualPair(i), false, sender, 99) != 1) variedDuet = true;
            if (Request(ManualPair(i), true, sender, 99) != 4) variedCheer = true;
        }
        Check(variedDuet && variedCheer, "forced surprise always returned the introductory scene");
    }
    static void ExplicitThenRandom() {
        foreach (bool support in new[] { false, true }) {
            foreach (bool sender in new[] { false, true }) {
                var p = ManualPair(39);
                foreach (int id in support ? Cheers : Duets) {
                    Request(p, support, sender, id);
                    Request(p, support, sender, id); // explicit replays remain allowed
                    Check(Request(p, support, !sender, 99) != id, "random repeated explicit scene " + id);
                }
                // Pick every scene manually against a fresh board, then ask for an automatic scene.
                foreach (int id in support ? Cheers : Duets) {
                    p = ManualPair(id);
                    Request(p, support, sender, id);
                    p.Quiet(100000); p.w.auto = p.b.auto = true; p.Both(); p.For(1550);
                    int next = support ? p.Support(!sender, 0) : p.Shared();
                    Check(next != id, "automatic scene repeated manual scene " + id);
                }
            }
        }
    }
    static void InvalidInvites() {
        foreach (bool sender in new[] { false, true }) {
            var p = ManualPair(77);
            Spot self = p.Pet(sender), target = p.Pet(!sender);
            p.Both();
            foreach (int id in Cheers) {
                self.invite = id; p.Tick(sender); p.Scene(0); p.Quiet(500);
            }
            target.Working(true); p.Both();
            foreach (int id in Duets) {
                self.invite = id; p.Tick(sender); p.Scene(0); p.Quiet(500);
            }
            foreach (int id in new[] { 1, 4, 9, 12, 15, 99 }) {
                target.invite = id; p.Tick(!sender); p.Scene(0); p.Quiet(500);
            }
            self.Working(true); p.Both(); self.invite = 99; p.Tick(sender); p.Quiet(500);
            self.Working(false); target.Working(false); target.ready = false;
            p.Both(); self.invite = 99; p.Tick(sender); p.Quiet(500);
            target.ready = true; target.visible = false;
            p.Both(); self.invite = 99; p.Tick(sender); p.Quiet(500);
            target.visible = true; target.x = -1500;
            p.Both(); self.invite = 99; p.Tick(sender); p.Quiet(500);
        }
    }
    static string Channel(Guid id) { return @"Local\DuoTest_" + id.ToString("N"); }
    static string Channel() { return Channel(Guid.NewGuid()); }
    static DuoFrame Step(DuoLink link, bool butterfly, bool ready = true, bool visible = true,
                         bool busy = false) {
        return link.Update(butterfly ? -540 : -800, -400, 300, visible, ready, false, busy);
    }
    static int WaitFor(DuoLink w, DuoLink b, int scene) {
        var watch = Stopwatch.StartNew();
        do {
            var wf = Step(w, false);
            var bf = Step(b, true);
            if (Duet(wf.Scene) && wf.Scene == bf.Scene && (scene == 99 || wf.Scene == scene)) {
                Check(Math.Abs(wf.Time - bf.Time) < .13, "different real-time phases");
                return wf.Scene;
            }
            Thread.Sleep(18);
        } while (watch.ElapsedMilliseconds < 3500);
        throw new Exception("real channel timeout, wanted scene " + scene);
    }
    static void SharedMemory() {
        string channel = Channel();
        using (var w = new DuoLink(false, channel))
        using (var other = new DuoLink(true, Channel())) {
            w.Automatic = false;
            Step(w, false); Step(other, true); w.Invite(2); Step(w, false);
            Check(!String.IsNullOrEmpty(w.Message), "unrelated channel leaked");
            using (var b = new DuoLink(true, channel)) {
                Step(b, true); w.Invite(2); Step(w, false);
                WaitFor(w, b, 2);
                Check(!Step(other, true).Active, "test channels crossed");
                Check(!Step(b, true, false).Active && !Step(w, false).Active, "busy cancel");
                Step(b, true); b.Invite(3); WaitFor(w, b, 3);
                Check(!Step(w, false, true, false).Active && !Step(b, true).Active, "hide cancel");
                Step(w, false); b.Invite(1); WaitFor(w, b, 1);
            }
            Check(!Step(w, false).Active, "Dispose left encounter active");
            w.Automatic = true;
            using (var b = new DuoLink(true, channel)) {
                WaitFor(w, b, 99);
                Thread.Sleep(950);
                Check(!Step(w, false).Active && !Step(b, true).Active, "stale mapping");
                WaitFor(w, b, 99);
            }
        }
    }
    static void SupportMemory() {
        foreach (bool worker in new[] { false, true }) {
            string channel = Channel();
            using (var job = new DuoLink(worker, channel))
            using (var helper = new DuoLink(!worker, channel)) {
                helper.Automatic = false;
                Step(job, worker, false, true, true); Step(helper, !worker);
                int previous = 0;
                foreach (int id in new[] { 4, 12, 13, 14, 15, 99, 99 }) {
                    Step(job, worker, false, true, true);
                    helper.Invite(id);
                    var watch = Stopwatch.StartNew();
                    DuoFrame f, work;
                    do {
                        f = Step(helper, !worker);
                        work = Step(job, worker, false, true, true);
                        if (f.Active && work.Active) break;
                        Thread.Sleep(12);
                    } while (watch.ElapsedMilliseconds < 1500);
                    Check(Cheer(f.Scene) && !f.IsReply && f.Butterfly == !worker, "manual support via Update");
                    Check(SafeReply(work, worker) && f.Scene == work.Scene &&
                          Math.Abs(work.Time - f.Time) < .13, "missing or late worker reply via Update");
                    Check(id == 99 ? f.Scene != previous : f.Scene == id, "wrong cheer via Update");
                    previous = f.Scene;
                    Check(!Step(job, worker).Active && !Step(helper, !worker).Active,
                          "support via Update continued after work ended");
                }
            }
        }
    }
    static void RandomMemory() {
        string channel = Channel();
        using (var w = new DuoLink(false, channel))
        using (var b = new DuoLink(true, channel)) {
            w.Automatic = b.Automatic = false;
            Step(w, false); Step(b, true);
            foreach (int invalid in new[] { -1, 0, 16, 98, 100, Int32.MaxValue }) {
                w.Invite(invalid);
                Check(!Step(w, false).Active && !Step(b, true).Active, "accepted invalid scene");
            }
            var pool = new Pool(Duets);
            for (int i = 0; i < Duets.Length; ++i) {
                (i % 2 == 0 ? w : b).Invite(99);
                pool.Draw(WaitFor(w, b, 99));
                Step(w, false, false); Step(b, true); Step(w, false);
            }
            Check(pool.rounds == 1, "incomplete real-channel duet round");
            w.Invite(11); WaitFor(w, b, 11);
        }
    }
    static long Origin(DuoFrame f) {
        return (long)(Stopwatch.GetTimestamp() * (1000.0 / Stopwatch.Frequency) - f.Time * 1000);
    }
    // The helper only accepts a GUID. An arbitrary channel name can never be supplied.
    static int Partner(string token) {
        Guid id;
        if (!Guid.TryParseExact(token, "N", out id)) return 2;
        using (var b = new DuoLink(true, Channel(id))) {
            b.Automatic = false;
            Step(b, true);
            Console.WriteLine("ready");
            var watch = Stopwatch.StartNew();
            do {
                var frame = Step(b, true);
                if (Duet(frame.Scene) && frame.Time > .45) {
                    Console.WriteLine(Origin(frame));
                    Console.WriteLine(frame.Scene);
                    return 0;
                }
                Thread.Sleep(26);
            } while (watch.ElapsedMilliseconds < 4500);
            return 1;
        }
    }
    static void CrossProcess() {
        Guid id = Guid.NewGuid();
        using (var w = new DuoLink(false, Channel(id))) {
            w.Automatic = false;
            Step(w, false);
            var info = new ProcessStartInfo(typeof(DuoTest).Assembly.Location,
                                            "--partner " + id.ToString("N")) {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true
            };
            using (var child = Process.Start(info)) {
                Check(child.StandardOutput.ReadLine() == "ready", "test partner did not start");
                w.Invite(99);
                var watch = Stopwatch.StartNew();
                long start = 0;
                int idSeen = 0;
                do {
                    var frame = Step(w, false);
                    if (Duet(frame.Scene)) { start = Origin(frame); idSeen = frame.Scene; break; }
                    Thread.Sleep(12);
                } while (watch.ElapsedMilliseconds < 2800);
                Check(child.WaitForExit(5000) && child.ExitCode == 0, "test partner missed cue");
                long peerStart;
                Check(start != 0 && long.TryParse(child.StandardOutput.ReadLine(), out peerStart)
                      && Math.Abs(start - peerStart) < 100, "different animation epochs");
                Check(child.StandardOutput.ReadLine() == idSeen.ToString(), "different random scene IDs");
                Check(!Step(w, false).Active, "test partner did not leave");
            }
        }
    }
    static int ReplyPartner(string token, bool worker) {
        Guid id;
        if (!Guid.TryParseExact(token, "N", out id)) return 2;
        using (var job = new DuoLink(worker, Channel(id))) {
            job.Automatic = false;
            Step(job, worker, false, true, true);
            Console.WriteLine("ready");
            var watch = Stopwatch.StartNew();
            do {
                var f = Step(job, worker, false, true, true);
                if (f.Active) {
                    if (!SafeReply(f, worker)) return 3;
                    if (f.Time >= 1 && !String.IsNullOrWhiteSpace(f.Line)) {
                        Console.WriteLine(Origin(f));
                        Console.WriteLine(f.Scene);
                        return 0;
                    }
                }
                Thread.Sleep(31);
            } while (watch.ElapsedMilliseconds < 6400);
            return 1;
        }
    }
    static void CrossProcessReplies() {
        foreach (bool worker in new[] { false, true }) {
            Guid id = Guid.NewGuid();
            using (var helper = new DuoLink(!worker, Channel(id))) {
                helper.Automatic = false;
                Step(helper, !worker);
                var info = new ProcessStartInfo(typeof(DuoTest).Assembly.Location,
                      (worker ? "--busy-b " : "--busy-w ") + id.ToString("N")) {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true
                };
                using (var child = Process.Start(info)) {
                    Check(child.StandardOutput.ReadLine() == "ready", "worker did not start");
                    helper.Invite(worker ? 99 : 4);
                    var watch = Stopwatch.StartNew();
                    int scene = 0;
                    long start = 0;
                    while (!child.HasExited && watch.ElapsedMilliseconds < 7400) {
                        var f = Step(helper, !worker);
                        if (f.Active) {
                            if (!Cheer(f.Scene) || f.IsReply || (scene != 0 && scene != f.Scene))
                                throw new Exception("helper lost its scene while worker responded");
                            if (scene == 0) { scene = f.Scene; start = Origin(f); }
                        }
                        Thread.Sleep(15);
                    }
                    Check(child.WaitForExit(1000) && child.ExitCode == 0, "worker did not send a reply");
                    long peerStart;
                    Check(start != 0 && long.TryParse(child.StandardOutput.ReadLine(), out peerStart)
                          && Math.Abs(start - peerStart) < 100, "reply and action used different clocks");
                    Check(child.StandardOutput.ReadLine() == scene.ToString(), "worker replied to wrong action");
                    Check(!Step(helper, !worker).Active, "support continued after worker exited");
                }
            }
        }
    }
    static int Main(string[] args) {
        if (args.Length == 2 && (args[0] == "--busy-b" || args[0] == "--busy-w"))
            return ReplyPartner(args[1], args[0] == "--busy-b");
        if (args.Length != 0)
            return args.Length == 2 && args[0] == "--partner" ? Partner(args[1]) : 2;
        Run("initial greeting, cooldown, rotation", Sequence);
        Run("order, size, negative coordinates, distance hysteresis", Geometry);
        Run("drag, rapid clicks, return", DragAndClicks);
        Run("busy, idle, sleep", BusyAndSleep);
        Run("tray, stale endpoint, resume", ExpiryAndTray);
        Run("different launch times and refresh rates", Timing);
        Run("automatic toggle, invitations, hints", Manual);
        Run("pose and timing boundaries", Choreography);
        Run("all 36 dice pairs, ties, dialogue and stable results", Dice);
        Run("support and reply, trigger delay, duration and cooldown", SupportTiming);
        Run("all reply poses, gaze and dialogue without work interruptions", ReplyPoses);
        Run("reply timeline, unequal frame rates, size, position and role", ReplyTimeline);
        Run("click, hide, both busy, rejoin, role reversal and idle recovery", ReplyRecovery);
        Run("support role swaps and independent dialogue cooldown", SupportCooldown);
        Run("interrupt support, transfer from greeting to work", SupportInterrupted);
        Run("sleep, both busy, short bursts, pointer activity", SupportEligibility);
        Run("manual support with automatic mode disabled", SupportManual);
        Run("automatic support shuffle across both directions", AutoSupportShuffle);
        Run("automatic shuffle survives repeated detach and reunion", Revisit);
        Run("interleaved random invitations and pool boundaries", ForcedShuffle);
        Run("exact invitations and next random choice", ExplicitThenRandom);
        Run("rejected wrong-pool invitations and inactive partners", InvalidInvites);
        Run("support and reply via Update and Invite on private channels", SupportMemory);
        Run("manual random round via real test channels", RandomMemory);
        Run("real Update, isolated channels, disposal and rejoin", SharedMemory);
        Run("two processes, shared clock and manual invitation", CrossProcess);
        Run("worker replies across processes in both directions", CrossProcessReplies);
        Console.WriteLine("{0} cases, {1} checks, {2} failed", cases, checks, failed);
        return failed == 0 ? 0 : 1;
    }
}
