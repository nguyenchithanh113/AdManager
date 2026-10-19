using System;
using SDKPro.Core.Ads;

static class Program
{
    static int checks;
    static void Check(bool condition, string label)
    {
        if (!condition) throw new Exception(label);
        checks++;
    }
    static void Main()
    {
        var request = new FullscreenAdRequest();
        int success = 0, failure = 0, stolen = 0;
        Check(request.TryBegin(() => success++, () => failure++), "first request");
        Check(!request.TryBegin(() => stolen++, null), "overlap rejected");
        request.Complete(true);
        request.Complete(true);
        Check(success == 1 && stolen == 0 && !request.IsActive, "close exactly once, original owner");
        Check(request.TryBegin(() => success++, () => failure++), "second interstitial accepted");
        request.Complete(true);
        Check(success == 2, "second interstitial completes");
        request.TryBegin(() => success++, () => failure++);
        request.Complete(false);
        Check(success == 2 && failure == 1, "display failure never rewards");
        request.TryBegin(() => success++, () => failure++);
        request.GrantReward();
        request.GrantReward();
        Check(success == 3 && request.IsActive, "reward once, occupied until close");
        request.Complete(false);
        Check(failure == 1 && !request.IsActive, "earned close is not failure");
        request.TryBegin(() => success++, () => failure++);
        request.Complete(false);
        request.GrantReward();
        Check(failure == 2 && success == 3, "unearned close fails and late reward ignored");
        request.TryBegin(() => throw new Exception("consumer"), null);
        try { request.Complete(true); } catch (Exception) { }
        Check(!request.IsActive, "throwing close consumer does not strand state");
        request.TryBegin(() => throw new Exception("consumer"), () => failure++);
        try { request.GrantReward(); } catch (Exception) { }
        request.Complete(false);
        Check(!request.IsActive && failure == 2, "throwing reward consumer remains exactly once");
        request.TryBegin(() => request.TryBegin(() => success++, null), null);
        request.Complete(true);
        Check(request.IsActive, "completion clears before reentrant request");
        request.Complete(true);
        Check(success == 4, "reentrant callback retained");
        request.TryBegin(null, null);
        request.GrantReward();
        request.Complete(false);
        Check(!request.IsActive, "optional callbacks");
        request.TryBegin(() => success++, () => failure++);
        request.Clear();
        request.Complete(true);
        Check(success == 4 && failure == 2, "teardown drops stale callbacks");
        Console.WriteLine($"PASS: {checks} fullscreen request regression checks (no Unity Play Mode).");
    }
}
