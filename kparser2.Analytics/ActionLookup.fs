namespace kparser2.Analytics

open System
open System.Collections.Generic
open System.IO
open System.Text.Json

module ActionLookup =
    let private loadNames fileName =
        let candidates =
            [ Path.Combine(AppContext.BaseDirectory, "data", fileName)
              Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "data", fileName)) ]

        candidates
        |> List.tryFind File.Exists
        |> Option.bind (fun path ->
            try
                File.ReadAllText path
                |> JsonSerializer.Deserialize<Dictionary<int, string>>
                |> Option.ofObj
            with
            | :? IOException
            | :? UnauthorizedAccessException
            | :? JsonException -> None)
        |> Option.defaultWith (fun () -> Dictionary<int, string>())

    let private tryName (names: Dictionary<int, string>) id =
        match names.TryGetValue id with
        | true, name when not (String.IsNullOrWhiteSpace name) -> Some name
        | _ -> None

    // The same wire ID can identify a different action in each command family.
    let tryGetName = tryName (loadNames "actions.json")
    let tryWeaponSkillName = tryName (loadNames "weapon_skills.json")
    let tryMonsterSkillName = tryName (loadNames "mob_skills.json")
