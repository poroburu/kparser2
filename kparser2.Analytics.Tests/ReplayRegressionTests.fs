namespace kparser2.Analytics.Tests

open System
open System.IO
open System.Text.Json
open System.Threading
open System.Threading.Tasks
open Xunit
open kparser2.Abstractions
open kparser2.Core

[<Collection("EntityRegistry")>]
type ReplayRegressionTests() =
    static let root = Path.Combine(AppContext.BaseDirectory, "fixtures", "sessions")

    // Counts for the committed inputs, not claims of game accuracy. Damage
    // includes all actors and targets. XP counts awards, not fight attribution.
    static let cases =
        // name                   events   HP  fights  XP  chat loot uses
        [ "bcmn30_petrifying_pair", 144, 3081, 2,   0, 1, 0, 9
          "bst_camp_multi",         109, 4536, 2, 295, 1, 2, 0
          "bst_loot_name",          197, 7397, 2, 470, 3, 2, 0
          "chat_self_say",            0,    0, 0,   0, 2, 0, 0
          "chat_xp",                  2,    0, 0, 330, 1, 0, 0
          "chat_yell",                0,    0, 0,   0, 1, 0, 0
          "chat_yell_live",           0,    0, 0,   0, 3, 0, 0
          "combat_action",            2,  175, 0,   0, 0, 0, 0
          "combat_basic",             1,    0, 0,   0, 0, 0, 0
          "combat_buff",              1,    0, 0,   0, 0, 0, 0
          "combat_counters",          2,  108, 0,   0, 0, 0, 0
          "combat_cover",             1,    0, 0,   0, 0, 0, 0
          "combat_death",             2,    0, 0,   0, 0, 0, 0
          "combat_defense",           2,    0, 0,   0, 0, 0, 0
          "combat_drain",             1,   50, 0,   0, 0, 0, 0
          "combat_enfeeble",          1,    0, 0,   0, 0, 0, 0
          "combat_failures",          2,    0, 0,   0, 0, 0, 0
          "combat_ja",                1,   80, 0,   0, 0, 0, 0
          "combat_kill_xp",           4,   55, 1, 150, 1, 0, 0
          "combat_magic_live",       26,    0, 0,   0, 0, 0, 0
          "combat_melee_hits",        3,  466, 1,   0, 0, 0, 0
          "combat_misses",            2,    0, 1,   0, 0, 0, 0
          "combat_prepare",           0,    0, 0,   0, 0, 0, 0
          "combat_ranged",            2,  247, 0,   0, 0, 0, 0
          "combat_recovery",          2,    0, 0,   0, 0, 0, 0
          "combat_skillchain",        2,  100, 0,   0, 0, 0, 0
          "combat_spikes",            2,   29, 1,   0, 0, 0, 0
          "combat_tp_drain",          2,   90, 0,   0, 0, 0, 0
          "item_drop",                0,    0, 0,   0, 0, 4, 0
          "login",                    0,    0, 0,   0, 1, 0, 0
          "sample",                   0,    0, 0,   0, 1, 1, 0 ]

    static member Cases =
        cases |> Seq.map (fun (name, events, hp, fights, xp, chat, loot, uses) ->
            [| box name; box events; box hp; box fights; box xp; box chat; box loot; box uses |])

    [<Fact>]
    member _.``every bundled session has one reviewed baseline``() =
        let expected = cases |> List.map (fun (name, _, _, _, _, _, _, _) -> name) |> List.sort
        let actual = Directory.GetFiles(root, "*.ndjson") |> Array.map Path.GetFileNameWithoutExtension |> Array.sort
        Assert.Equal<string>(expected, actual)

    [<Theory; MemberData("Cases"); Trait("Category", "Integration")>]
    member _.``replay to completion and reopen the exported report``
        (name: string, events: int, hp: int, fights: int, xp: int, chat: int, loot: int, uses: int) =
        task {
            // Keep synchronous waits off xUnit's synchronization context.
            let replay () =
                use session = PacketSessionFactory.fromReplayDefault(Path.Combine(root, name + ".ndjson"))
                session.WaitForReplayComplete()
                (session :> IAnalyticsSession).GetSnapshot()

            let! snapshot = Task.Run(replay).WaitAsync(TimeSpan.FromSeconds(30.0))
            Assert.Equal(events, snapshot.Interactions.Count)
            Assert.Equal(hp, snapshot.Interactions |> Seq.sumBy (fun i -> if i.IsHpDamage then i.Value else 0))
            Assert.Equal(fights, snapshot.Battles.Count)
            Assert.Equal(xp, snapshot.ExperienceRecords |> Seq.sumBy (fun r -> r.ExperiencePoints))
            Assert.Equal(chat, snapshot.ChatMessages.Count)
            Assert.Equal(loot, snapshot.LootRecords.Count)
            Assert.Equal(uses, snapshot.ItemUses.Count)

            let path = Path.GetTempFileName()
            try
                let exporter = FileReportExporter() :> IReportExporter
                let importer = FileReportImporter() :> IReportImporter
                do! exporter.ExportAsync(path, snapshot, name, CancellationToken.None)
                let! restored = importer.ImportAsync(path, CancellationToken.None)
                Assert.Equal(JsonSerializer.Serialize(snapshot), JsonSerializer.Serialize(restored))
            finally
                File.Delete(path)
        }
