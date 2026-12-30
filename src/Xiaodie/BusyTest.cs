// Compile in place of PoseTest.cs with /define:POSE_TEST, GL.cs, Rig.cs, Stage.cs,
// Duo.cs and the same shader and image resources as the pet. No client or IPC.
using System;

static class PoseTest {
    static readonly bool butterfly = Stage.labels.ContainsKey("processing");
    static int draws, frames, cases, failed, broken, errors, idleBusy, postIdle, postBusy, replyErrors;
    static BodyPose pose;
    static bool solid;
    public static void Track(int id, double alpha) {
        draws++; pose = (BodyPose)id; solid &= alpha == 1;
    }
    static void Frame(Stage s, double now) {
        draws = 0; solid = true;
        s.Render(now); ++frames;
        if (draws != 1 || !solid) ++broken;
    }
    static BodyPose Prop(string state, BodyPose previous) {
        if (state == "read") return BodyPose.Book;
        if (state == "work" || state == "write" || state == "paint") return BodyPose.Laptop;
        return previous;
    }
    static void Replay(string first, string next, int scene = 4, int change = 104, bool interrupt = false) {
        if (!Stage.labels.ContainsKey(first) || !Stage.labels.ContainsKey(next)) return;
        ++cases;
        int before = errors + broken + replyErrors, firstBad = -1, idle = 0;
        BodyPose expected = BodyPose.Laptop;
        using (var s = new Stage()) {
            s.Resize(176);
            // 20 fps. Start at nonzero app uptime. Frame 104 is the first frame after the reply.
            for (int i = 0; i <= 124; ++i) {
                double elapsed = i / 20.0, now = 1 + elapsed;
                string state = i < change ? first : next;
                expected = Prop(state, expected);
                s.SetState(state, 1, elapsed, now);
                if (interrupt && i == 51) s.React("pat", now, 1.1);
                s.drag = interrupt && i >= 93 && i < 107;
                s.duo = interrupt && i > 51 ? default(DuoFrame)
                    : DuoFrame.SampleReply(butterfly, scene, elapsed, butterfly ? -.8 : .8, .09);
                Frame(s, now);
                if (s.pet.Reply.IsReply != (i < 104 && (!interrupt || i < 51))) ++replyErrors;
                if (i >= 104) ++postBusy;
                if (pose == BodyPose.Idle) { ++idle; ++idleBusy; if (i >= 104) ++postIdle; }
                if (pose != expected) { ++errors; if (firstBad < 0) firstBad = i; }
            }
            // End the task, then start a different one with an initially ambiguous phase.
            for (int i = 0; i < 14; ++i) {
                double now = 7.25 + i / 20.0;
                s.SetState("idle", 0, 0, now); s.duo = default(DuoFrame); Frame(s, now);
                if (i >= 8 && pose != BodyPose.Idle) ++errors;
            }
            for (int i = 0; i < 8; ++i) {
                double now = 7.95 + i / 20.0;
                s.SetState("think", 1, i / 20.0, now); Frame(s, now);
                if (pose != BodyPose.Laptop) ++errors;
            }
        }
        int delta = errors + broken + replyErrors - before;
        if (delta != 0) ++failed;
        Console.WriteLine("{0} {1}->{2} at {3:F2}s scene={4}{5} idle={6} firstWrong={7} errors={8}",
            delta == 0 ? "PASS" : "FAIL", first, next, change / 20.0, scene, interrupt ? " manual" : "",
            idle, firstBad < 0 ? "-" : (firstBad / 20.0).ToString("F2"), delta);
    }
    [STAThread] static int Main() {
        GL.Init();
        try {
            foreach (string phase in new[] { "think", "processing", "retry", "waiting" }) {
                Replay("work", phase);
                Replay("read", phase, 12, 60);
                Replay(phase, phase, 13);
            }
            Replay("work", "work");
            Replay("read", "write", 14, 104);
            Replay("write", "read", 15, 104);
            Replay("paint", "think", 14, 102);
            Replay("work", "think", 4, 34, true);
            Replay("read", "retry", 12, 34, true);
            Console.WriteLine("{0} cases={1} failed={2} frames={3} idleDuringTask={4} postReplyIdle={5}/{6} poseErrors={7} badLayers={8} wrongReply={9}",
                butterfly ? "Xiaodie" : "Xitao", cases, failed, frames, idleBusy, postIdle, postBusy, errors, broken, replyErrors);
            return failed == 0 ? 0 : 1;
        } finally { GL.Release(); }
    }
}
