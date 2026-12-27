namespace kparser2.Analytics

open kparser2.Decoders

module BattleMessageCatalog =
    /// 0x28 cmd_no start packets (XiPackets GP_SERV_COMMAND_BATTLE2). Not damage.
    let isActionStartCommand commandNo =
        match commandNo with
        | 7 // skill start
        | 8 // magic start
        | 9 // item start
        | 10 // ability start
        | 12 -> // ranged start
            true
        | _ -> false

    let private harmFromCommand (commandNo: int) (miss: int) (value: int) =
        if miss <> 0 && value = 0 then
            InteractionType.Harm,
            Some(
                match commandNo with
                | 1 -> HarmType.Melee
                | 2 -> HarmType.Ranged
                | n when n >= 3 && n <= 6 -> HarmType.Spell
                | n when n >= 7 -> HarmType.Weaponskill
                | _ -> HarmType.Other
            ),
            None
        elif value > 0 then
            let harmType =
                match commandNo with
                | 1 -> HarmType.Melee
                | 2 -> HarmType.Ranged
                | 3 -> HarmType.Ranged
                | n when n >= 4 && n <= 6 -> HarmType.Spell
                | n when n >= 7 && n <= 12 -> HarmType.Weaponskill
                | n when n >= 13 -> HarmType.Ability
                | _ -> HarmType.Other

            InteractionType.Harm, Some harmType, None
        else
            InteractionType.Unknown, None, None

    // Command 3 shares IDs between weapon skills and offensive job abilities.
    let private isJobAbilityFinish commandNo messageId =
        commandNo = 3
        && (messageId = MsgBasicCatalog.UsesAbilityTakesDamage || messageId = MsgBasicCatalog.JobAbilityMissWithTarget)

    let classifyActionEffect (commandNo: int) (messageId: int) (miss: int) (value: int) =
        if isActionStartCommand commandNo then
            InteractionType.Unknown, None, None
        elif commandNo = 5 then
            InteractionType.Aid, None, Some AidType.Item
        // Wire message ids are not legacy chat ParseCodes. Live BST captures
        // and server/scripts/enum/msg.lua: 67=HIT_CRIT, 185=DAMAGE.
        // XiPackets 0x28: command 3 finishes a WS, 11 a monster/pet skill.
        elif commandNo = 1 && messageId = 67 then
            InteractionType.Harm, Some HarmType.Melee, None
        elif isJobAbilityFinish commandNo messageId then
            InteractionType.Harm, Some HarmType.Ability, None
        elif commandNo = 3 && messageId = 185 then
            InteractionType.Harm, Some HarmType.Weaponskill, None
        elif commandNo = 11 && messageId = 185 then
            InteractionType.Harm, Some HarmType.Ability, None
        elif (commandNo = 1 || commandNo = 11) && messageId = 31 && miss <> 0 then
            InteractionType.Harm, Some(if commandNo = 1 then HarmType.Melee else HarmType.Ability), None
        elif commandNo = 6 && messageId = 102 then
            InteractionType.Aid, None, Some AidType.Recovery
        elif commandNo = 11 && messageId = 186 then
            InteractionType.Aid, None, Some AidType.Enhance
        elif commandNo = 11 && (messageId = 242 || messageId = 277) then
            InteractionType.Harm, Some HarmType.Enfeeble, None
        elif commandNo = 11 && (messageId = 264 || messageId = 189 || messageId = 283) then
            InteractionType.Harm, Some HarmType.Ability, None
        // Live Digest. Wire 187 is SKILL_DRAIN_HP. Command 1 still uses chatline 0xBB below.
        elif commandNo = 11 && messageId = MsgBasicCatalog.SkillDrainHp then
            InteractionType.Harm, Some HarmType.Ability, None
        elif commandNo = 4 && messageId = 106 then
            InteractionType.Unknown, None, None
        elif messageId >= 420 && messageId <= 429 then
            InteractionType.Aid, None, Some AidType.Enhance
        elif messageId = 0xBB && value > 0 then
            InteractionType.Harm, Some HarmType.Other, None
        elif messageId > 0 then
            let resolvedId = ParseCodesTables.resolveAlternateMessageId messageId

            match ParseCodesTables.tryInteractionType resolvedId with
            | Some interactionType ->
                let harmType =
                    if interactionType = InteractionType.Harm then
                        let fromMessage = ParseCodesTables.tryHarmType resolvedId

                        let fromCommand =
                            match commandNo with
                            | 1 -> Some HarmType.Melee
                            | 2 -> Some HarmType.Ranged
                            | 3 -> Some HarmType.Ranged
                            | n when n >= 4 && n <= 6 -> Some HarmType.Spell
                            | n when n >= 7 && n <= 12 -> Some HarmType.Weaponskill
                            | n when n >= 13 -> Some HarmType.Ability
                            | _ -> Some HarmType.Other

                        match fromMessage, fromCommand with
                        | Some HarmType.Melee, Some HarmType.Ranged -> Some HarmType.Ranged
                        | Some HarmType.Melee, Some HarmType.Spell -> Some HarmType.Spell
                        | Some ht, _ -> Some ht
                        | None, hc -> hc
                    else
                        None

                let aidType =
                    if interactionType = InteractionType.Aid then
                        ParseCodesTables.tryAidType resolvedId
                    else
                        None

                interactionType, harmType, aidType
            | None ->
                match MsgBasicCatalog.tryClassifyAction messageId with
                | Some classified -> classified
                | None -> harmFromCommand commandNo miss value
        else
            harmFromCommand commandNo miss value

    let classifyCombatMessage (messageNum: int) (messageType: int) =
        MsgBasicCatalog.classify messageNum messageType

    /// Back-compat alias used by tests.
    let classifyHarm = classifyActionEffect

    let successLabel miss =
        match miss with
        | 0 -> "hit"
        | 1 -> "miss"
        | 2 -> "guard"
        | 3 -> "parry"
        | 4 -> "block"
        | 9 -> "evade"
        | n -> $"state-{n}"

    let successLabelForEffect (messageId: int) (miss: int) (value: int) =
        if messageId = 31 && miss <> 0 then "shadow-absorb"
        elif messageId = 106 then "intimidated"
        elif messageId = 189 || messageId = 283 then "no-effect"
        elif value = 0 && (messageId = 0x44 || messageId = 0x43 || messageId = 0x3B || messageId = 0x45 || messageId = MsgBasicCatalog.MagicNoEffect || messageId = MsgBasicCatalog.MagicFail) then
            "no-effect"
        elif value = 0 && messageId = 0x69 then
            "anticipate"
        elif value = 0 && (messageId = 0x1A || messageId = 0x1D) && miss = 0 then
            "shadow-absorb"
        else
            successLabel miss

    let actionName commandNo commandArg messageId =
        if isActionStartCommand commandNo then
            match commandNo with
            | 7 -> "Skill"
            | 8 -> "Magic"
            | 9 -> "Item"
            | 10 -> "Ability"
            | 12 -> "Ranged"
            | n -> $"cmd-{n}"
        elif isJobAbilityFinish commandNo messageId then
            ActionLookup.tryGetName commandArg |> Option.defaultValue $"ability-{commandArg}"
        elif commandNo = 3 then
            ActionLookup.tryWeaponSkillName commandArg |> Option.defaultValue $"weaponskill-{commandArg}"
        elif commandNo = 11 then
            ActionLookup.tryMonsterSkillName commandArg |> Option.defaultValue $"monster-skill-{commandArg}"
        elif commandNo = 4 then
            SpellLookup.tryGetName commandArg |> Option.defaultValue $"spell-{commandArg}"
        elif commandNo = 5 then
            ItemLookup.tryGetName commandArg |> Option.defaultValue $"item-{commandArg}"
        else
            match ActionLookup.tryGetName commandArg with
            | Some name -> name
            | None ->
                match ActionLookup.tryGetName commandNo with
                | Some name -> name
                | None ->
                    match messageId with
                    | 0 -> $"cmd-{commandNo}"
                    | id -> $"msg-{id}"

    let defensiveBuffNames =
        Set.ofList
            [ "Protect"
              "Protect II"
              "Protect III"
              "Protect IV"
              "Protect V"
              "Shell"
              "Shell II"
              "Shell III"
              "Shell IV"
              "Shell V"
              "Phalanx"
              "Phalanx II"
              "Blink"
              "Stoneskin"
              "Aquaveil"
              "Haste"
              "Refresh"
              "Regen"
              "Barrier"
              "Crusade"
              "Sentinel"
              "Defender"
              "Migawari"
              "Fan Dance"
              "Third Eye"
              "Seigan"
              "Blaze Spikes"
              "Ice Spikes"
              "Shock Spikes" ]

    let isDefensiveBuff (actionName: string) =
        defensiveBuffNames.Contains actionName
        || actionName.Contains("Protect", System.StringComparison.OrdinalIgnoreCase)
        || actionName.Contains("Shell", System.StringComparison.OrdinalIgnoreCase)
        || actionName.Contains("Phalanx", System.StringComparison.OrdinalIgnoreCase)

    let isThiefAction (actionName: string) =
        actionName.Contains("Sneak Attack", System.StringComparison.OrdinalIgnoreCase)
        || actionName.Contains("Trick Attack", System.StringComparison.OrdinalIgnoreCase)
        || actionName.Contains("Hide", System.StringComparison.OrdinalIgnoreCase)

    let isCorsairRoll (actionName: string) =
        actionName.Contains("Roll", System.StringComparison.OrdinalIgnoreCase)
        || actionName.Contains("Double-Up", System.StringComparison.OrdinalIgnoreCase)
        || actionName.Contains("Double Up", System.StringComparison.OrdinalIgnoreCase)
