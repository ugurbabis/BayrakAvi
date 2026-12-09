using BayrakAvi.Controls;
using BayrakAvi.Models;
using BayrakAvi.Services;

namespace BayrakAvi;

// Arcade modes with their own board rules (Match, Reflex), and the decoys of Fake Flag.
// Sudden Death, Speed Shuffle and Time Attack use the normal round flow in MainPage.xaml.cs.
public partial class MainPage
{
    int gameId;   // changes when a game starts or is left, so a running Reflex loop knows to stop

    // ---------- Fake Flag ----------

    /// <summary>Puts a different flag under every other hole, shows them all for a moment, then closes the lids.</summary>
    async Task ShowDecoysAsync()
    {
        var others = FlagDesign.All.Select(f => f.Code).Where(code => code != GameSettings.FlagCode).ToArray();
        foreach (var hole in holes)
            hole.FlagCode = hole.Number == game.FlagHole ? null : others[Random.Shared.Next(others.Length)];
        int showMs = game.HoleCount switch { 4 => 1300, 6 => 1600, _ => 1900 };
        await Task.WhenAll(holes.Select(hole => hole.PeekAsync(showMs)));
    }

    // ---------- Own boards: Match and Reflex ----------

    // Match
    const int MatchPairPoints = 100, MatchMissPenalty = 15;
    HoleView? firstOpen;               // the first hole of the pair being tried
    readonly HashSet<HoleView> matched = [];
    int matchMoves, matchPairs;

    // Reflex
    const int ReflexLives = 3;
    int lives, hits;
    long reactionTotalMs;
    HoleView? popped;                  // the hole whose flag is up right now
    TaskCompletionSource<bool>? popTap;
    readonly System.Diagnostics.Stopwatch popClock = new();

    void StartOwnBoardGame()
    {
        int count = Mode == GameMode.Match ? GameSettings.HoleCount switch { 4 => 4, 6 => 6, _ => 8 } : GameSettings.HoleCount;
        if (holes.Length != count) BuildBoard(count);
        foreach (var hole in holes) hole.Reset();
        GuessCard.IsVisible = false;
        PlayerLabel.Text = player;
        ShowCard(null);

        if (Mode == GameMode.Match) StartMatch();
        else _ = RunReflexAsync(gameId);
    }

    void RefreshOwnBoardStats()
    {
        PointsLabel.FormattedText = new FormattedString
        {
            Spans = { new Span { Text = OwnBoardScore.ToString(), FontFamily = "Display", FontSize = 22, TextColor = Res("Text") } },
        };
        TriesLabel.Text = Mode == GameMode.Match ? $"{matched.Count / 2}/{matchPairs}" : $"{lives}/{ReflexLives}";
    }

    int OwnBoardScore => Mode == GameMode.Match ? MatchScore : roundScores.Sum();

    // ---------- Match ----------

    /// <summary>Each flag hides under two holes; find the pairs. Every wrong pair costs points.</summary>
    void StartMatch()
    {
        matchPairs = holes.Length / 2;
        var codes = FlagDesign.All.Select(f => f.Code).OrderBy(_ => Random.Shared.Next()).Take(matchPairs).ToList();
        var deck = codes.Concat(codes).OrderBy(_ => Random.Shared.Next()).ToArray();
        for (int i = 0; i < holes.Length; i++) holes[i].FlagCode = deck[i];

        matched.Clear();
        firstOpen = null;
        matchMoves = 0;
        busy = false;
        Sfx.Play("shuffle");
        clock.Start();
        ticker.Start();
        RefreshStats();
    }

    int MatchScore => Math.Max(10, matchPairs * MatchPairPoints - (matchMoves - matched.Count / 2) * MatchMissPenalty);

    async Task OpenMatchHoleAsync(HoleView hole)
    {
        if (busy || !clock.IsRunning || matched.Contains(hole) || hole == firstOpen) return;

        Sfx.Play("open");
        if (firstOpen is null)
        {
            firstOpen = hole;
            await hole.ShowFlagAsync(20);
            return;
        }

        busy = true;
        var first = firstOpen;
        firstOpen = null;
        matchMoves++;
        await hole.ShowFlagAsync(20);

        if (first.FlagCode == hole.FlagCode)
        {
            matched.Add(first);
            matched.Add(hole);
            Sfx.Play("found");
            await Task.WhenAll(first.GlowAsync(), hole.GlowAsync());
        }
        else
        {
            Sfx.Play("empty");
            await Task.Delay(650);
            await Task.WhenAll(first.CloseAsync(15), hole.CloseAsync(15));
        }
        RefreshStats();
        busy = false;

        if (matched.Count == holes.Length)
        {
            roundScores.Add(MatchScore);
            await EndArcadeGameAsync(T["AllPairs"], T.Format("Moves", matchMoves));
        }
    }

    // ---------- Reflex ----------

    /// <summary>
    /// Lids pop open one at a time. Tap the hole while its flag is up: a faster tap scores more.
    /// A missed flag or a tap on the wrong hole costs a life; every hit makes the next pop shorter.
    /// </summary>
    async Task RunReflexAsync(int id)
    {
        lives = ReflexLives;
        hits = 0;
        reactionTotalMs = 0;
        int windowMs = 1100;
        clock.Start();
        ticker.Start();
        RefreshStats();
        await Task.Delay(700);

        while (id == gameId && lives > 0)
        {
            if (CurrentCard() is not null)   // results list open: wait
            {
                await Task.Delay(200);
                continue;
            }

            var hole = holes[Random.Shared.Next(holes.Length)];
            await hole.ShowFlagAsync(8);
            popped = hole;
            popTap = new TaskCompletionSource<bool>();
            popClock.Restart();
            bool hit = await Task.WhenAny(popTap.Task, Task.Delay(windowMs)) == popTap.Task && popTap.Task.Result;
            long reactionMs = popClock.ElapsedMilliseconds;
            popped = null;
            if (id != gameId) return;

            if (hit)
            {
                hits++;
                reactionTotalMs += reactionMs;
                roundScores.Add(Math.Clamp(100 - (int)(reactionMs / 10), 10, 100));
                windowMs = Math.Max(380, windowMs * 93 / 100);
                Sfx.Play("found");
                await hole.GlowAsync();
            }
            else
            {
                LoseLife();   // the flag went down untapped, or a wrong hole was tapped
            }
            RefreshStats();
            await hole.CloseAsync(8);
            hole.Reset();
            await Task.Delay(Random.Shared.Next(250, 750));
        }

        if (id == gameId)
        {
            long average = hits == 0 ? 0 : reactionTotalMs / hits;
            await EndArcadeGameAsync(T["GameOver"], T.Format("Hits", hits, average));
        }
    }

    void ReflexTap(HoleView hole)
    {
        if (!clock.IsRunning || lives <= 0) return;
        if (hole == popped && popTap is { Task.IsCompleted: false })
        {
            popTap.TrySetResult(true);
            return;
        }
        if (popTap is { Task.IsCompleted: false }) popTap.TrySetResult(false);   // wrong hole: the loop takes a life
        else if (popped is null) LoseLife();                                      // tapped with no flag up
    }

    void LoseLife()
    {
        lives = Math.Max(0, lives - 1);
        Sfx.Play("empty");
        RefreshStats();
    }
}
