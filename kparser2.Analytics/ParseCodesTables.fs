namespace kparser2.Analytics

/// ParseCodes message IDs (0x14-0xBC) from legacy kparser — used for 0x28 effect MessageId only.
module ParseCodesTables =
    let private interactionEntries =
        [|
            0x14, InteractionType.Harm
            0x15, InteractionType.Harm
            0x16, InteractionType.Harm
            0x17, InteractionType.Aid
            0x18, InteractionType.Aid
            0x19, InteractionType.Harm
            0x1A, InteractionType.Harm
            0x1B, InteractionType.Harm
            0x1C, InteractionType.Harm
            0x1D, InteractionType.Harm
            0x1E, InteractionType.Aid
            0x1F, InteractionType.Aid
            0x20, InteractionType.Harm
            0x21, InteractionType.Harm
            0x22, InteractionType.Aid
            0x23, InteractionType.Aid
            0x24, InteractionType.Death
            0x25, InteractionType.Death
            0x26, InteractionType.Death
            0x27, InteractionType.Death
            0x28, InteractionType.Harm
            0x29, InteractionType.Harm
            0x2A, InteractionType.Aid
            0x2B, InteractionType.Aid
            0x2C, InteractionType.Death
            0x38, InteractionType.Aid
            0x39, InteractionType.Harm
            0x3B, InteractionType.Aid
            0x3C, InteractionType.Aid
            0x3D, InteractionType.Harm
            0x40, InteractionType.Aid
            0x41, InteractionType.Harm
            0x43, InteractionType.Harm
            0x44, InteractionType.Aid
            0x45, InteractionType.Aid
            0x69, InteractionType.Harm
            0x51, InteractionType.Aid
            0x55, InteractionType.Aid
            0x5A, InteractionType.Aid
            0x5B, InteractionType.Aid
            0x65, InteractionType.Aid
            0x66, InteractionType.Harm
            0x68, InteractionType.Harm
            0x6A, InteractionType.Aid
            0x6B, InteractionType.Harm
            0x6D, InteractionType.Harm
            0x6F, InteractionType.Aid
            0x70, InteractionType.Harm
            0x72, InteractionType.Harm
            0x79, InteractionType.Aid
            0x7A, InteractionType.Harm
            0x8D, InteractionType.Harm
            0xA2, InteractionType.Aid
            0xA3, InteractionType.Harm
            0xA4, InteractionType.Harm
            0xA5, InteractionType.Harm
            0xA6, InteractionType.Death
            0xA7, InteractionType.Death
            0xAB, InteractionType.Aid
            0xAE, InteractionType.Harm
            0xAF, InteractionType.Aid
            0xB5, InteractionType.Harm
            0xB6, InteractionType.Harm
            0xB7, InteractionType.Aid
            0xB9, InteractionType.Harm
            0xBA, InteractionType.Harm
            0xBB, InteractionType.Aid
            0xBC, InteractionType.Aid
        |]

    let private harmEntries =
        [|
            0x14, HarmType.Melee
            0x15, HarmType.Melee
            0x16, HarmType.Other
            0x19, HarmType.Melee
            0x1A, HarmType.Melee
            0x1B, HarmType.Other
            0x1C, HarmType.Melee
            0x1D, HarmType.Melee
            0x20, HarmType.Melee
            0x21, HarmType.Melee
            0x28, HarmType.Melee
            0x29, HarmType.Melee
            0x39, HarmType.Enfeeble
            0x3D, HarmType.Enfeeble
            0x41, HarmType.Enfeeble
            0x43, HarmType.Enfeeble
            0x44, HarmType.Enfeeble
            0x69, HarmType.Melee
            0xBB, HarmType.Other
            0x66, HarmType.Enfeeble
            0x68, HarmType.Ability
            0x6B, HarmType.Enfeeble
            0x6D, HarmType.Melee
            0x70, HarmType.Enfeeble
            0x72, HarmType.Weaponskill
            0x7A, HarmType.Other
            0x8D, HarmType.Other
            0xA3, HarmType.Melee
            0xA4, HarmType.Melee
            0xA5, HarmType.Spell
            0xAE, HarmType.Enfeeble
            0xB5, HarmType.Other
            0xB6, HarmType.Enfeeble
            0xB9, HarmType.Spell
            0xBA, HarmType.Other
        |]

    let private aidEntries =
        [|
            0x17, AidType.Recovery
            0x18, AidType.Recovery
            0x1E, AidType.Recovery
            0x1F, AidType.Recovery
            0x22, AidType.Recovery
            0x23, AidType.Recovery
            0x2A, AidType.Recovery
            0x2B, AidType.Recovery
            0x38, AidType.Enhance
            0x3B, AidType.Enhance
            0x3C, AidType.Enhance
            0x44, AidType.Enhance
            0x45, AidType.Enhance
            0x51, AidType.Item
            0x55, AidType.Item
            0x5A, AidType.Item
            0x5B, AidType.Item
            0x65, AidType.Enhance
            0x6A, AidType.Enhance
            0x6F, AidType.Enhance
            0x79, AidType.Item
            0xA2, AidType.Recovery
            0xAB, AidType.Item
            0xAF, AidType.Enhance
            0xB7, AidType.Enhance
            0xBB, AidType.Recovery
            0xBC, AidType.Recovery
        |]

    let private alternateCodes =
        Map.ofList
            [ 0x38, [ 0x40; 0x6A; 0x3C; 0xAA; 0x45 ]
              0x3C, [ 0x45 ]
              0x40, [ 0x38; 0xAF; 0x6A; 0x3C; 0xAA; 0x45 ]
              0x6A, [ 0x38; 0x40; 0x3C ]
              0x39, [ 0x45; 0x3B; 0x3D; 0x3F; 0xB6 ]
              0x3D, [ 0x39; 0x3B; 0x45; 0x3F; 0xB6 ]
              0x1C, [ 0x14; 0x19; 0x6D; 0xB9 ]
              0x1E, [ 0x14; 0x19 ]
              0x22, [ 0x19 ]
              0x6D, [ 0x1C; 0xB9 ] ]

    let interactionTypeMap =
        interactionEntries |> Array.map (fun (k, v) -> k, v) |> Map.ofArray

    let harmTypeMap = harmEntries |> Array.map (fun (k, v) -> k, v) |> Map.ofArray

    let aidTypeMap = aidEntries |> Array.map (fun (k, v) -> k, v) |> Map.ofArray

    let tryInteractionType messageId =
        Map.tryFind messageId interactionTypeMap

    let tryHarmType messageId = Map.tryFind messageId harmTypeMap

    let tryAidType messageId = Map.tryFind messageId aidTypeMap

    let resolveAlternateMessageId messageId =
        if Map.containsKey messageId interactionTypeMap then
            messageId
        else
            alternateCodes
            |> Map.tryFind messageId
            |> Option.defaultValue []
            |> List.tryFind (fun alt -> Map.containsKey alt interactionTypeMap)
            |> Option.defaultValue messageId

/// LandSandBoat MsgBasic values for 0x29 GP_SERV_COMMAND_BATTLE_MESSAGE.
module MsgBasicCatalog =
    let ExperiencePointsGained = 8
    // Windower BtlMess 9; live Horizon 0x002D Data = new level. Not limit points (371).
    let AttainsLevel = 9
    let MagicRecoversHP = 7
    let DefeatsTarget = 6
    let FallsToGround = 20
    let ExpChain = 253
    let AttackHits = 1
    // xi.msg.basic SPIKES_EFFECT_DMG. Other react ids are not spike HP.
    let SpikesEffectDmg = 44
    let AttackMisses = 15
    let TargOutOfRange = 4
    let UnableToSeeTarg = 5
    let LoseSight = 36
    let CannotSee = 217
    let TargetRecoversHPSimple = 24
    let MagicDmg = 2
    let MagicBurstDamage = 252
    // xi.msg.basic drain cluster; live Horizon 0x28 cmd 4 used MAGIC_DRAIN_MP (228).
    let SkillRecoversMp = 224
    let SkillDrainMp = 225
    let SkillDrainTp = 226
    // Live Digest: 0x28 command 11 message 187. Same number as chatline code 0xBB.
    let SkillDrainHp = 187
    let MagicDrainHp = 227
    let MagicDrainMp = 228
    // xi.msg.basic additional-effect procs. Live 20260921 Bloody Bolt: proc_message 161, proc_value is HP drained.
    let AddEffectMpHeal = 152
    let AddEffectStatus = 160
    let AddEffectHpDrain = 161
    let AddEffectMpDrain = 162
    let AddEffectStatus2 = 164
    let AddEffectTpDrain = 165
    let AddEffectSelfBuff = 166
    let AddEffectHpHeal = 167
    // Live 20260921: Souleater finish is command 6, message 100, param = effect id 63.
    let UsesJobAbility = 100
    // Live 20260921: Weapon Bash finish is command 3, message 110, param = damage.
    let UsesAbilityTakesDamage = 110
    // JA_MISS_2: Horizon command 3 used ability ID 66 (Jump) on a miss.
    let JobAbilityMissWithTarget = 324
    // xi.msg.basic MAGIC_ABSORB_*; live stop 20260919_105549 cmd 4 used 329-332 (STR/DEX/VIT/AGI).
    let MagicAbsorbStr = 329
    let MagicAbsorbDex = 330
    let MagicAbsorbVit = 331
    let MagicAbsorbAgi = 332
    let MagicAbsorbInt = 333
    let MagicAbsorbMnd = 334
    let MagicAbsorbChr = 335
    let MagicNoEffect = 75
    let MagicFail = 114
    let MagicGainEffect = 230
    let DisappearNum = 231
    let MagicEnfeebIs = 236
    let MagicEnfeeb = 237
    // Live Horizon 0x28 cmd 4: status-remove finish (xi.msg.basic MAGIC_REMOVE_EFFECT / MAGIC_ERASE).
    let MagicRemoveEffect = 83
    let JaRemoveEffect = 123
    let SkillErase = 159
    let JaRemoveEffect2 = 321
    let MagicErase = 341
    let MagicRemoveEffect2 = 571
    // xi.msg.basic status region (LandSandBoat scripts/enum/msg.lua); live Horizon 0x29 used 206.
    let IsStatus = 203
    let IsNoLongerStatus = 204
    let GainsEffectOfStatus = 205
    let StatusWearsOff = 206
    // Cast interrupted / cannot-cast cluster; live Horizon 0x29 used 16 next to magic cmd 8/4.
    let IsInterrupted = 16
    let MagicUnableToCast = 17
    let MagicUnableToCast2 = 18
    let NotEnoughMp = 34
    let NoNinjaTools = 35
    let MagicCannotCast = 47
    let MagicCannotBeCast = 48
    let UnableToCastSpells = 49
    // Job-ability / pet-call blocked; live camp used 88 and 337 next to Call Beast.
    let UnableToUseJa = 87
    let UnableToUseJa2 = 88
    let TimeLeft = 202
    let NoJugPetItem = 337
    let MustHaveFood = 347
    // /check evasion-defense lines; Windower BtlMess 170-178, LSB enum has a hole here. Live camp used 176-178.
    let CheckHighEvaDef = 170
    let CheckLowEvaDef = 178
    // Live club skillups: 0x29 message 38 rises, 53 reaches a level.
    let SkillGain = 38
    let SkillLevelUp = 53

    let private isCastInterruptedOrBlocked n =
        n = IsInterrupted
        || n = MagicUnableToCast
        || n = MagicUnableToCast2
        || n = NotEnoughMp
        || n = NoNinjaTools
        || n = MagicCannotCast
        || n = MagicCannotBeCast
        || n = UnableToCastSpells

    let private isActionBlocked n =
        isCastInterruptedOrBlocked n
        || n = UnableToUseJa
        || n = UnableToUseJa2
        || n = NoJugPetItem
        || n = MustHaveFood

    let private isCheckEvasionDefense n =
        n >= CheckHighEvaDef && n <= CheckLowEvaDef

    let TooFarAway = 78
    let TooFarAway2 = 328
    let CannotAttackTarget = 446

    let private isTargetingBlocked n =
        n = TargOutOfRange
        || n = UnableToSeeTarg
        || n = LoseSight
        || n = CannotSee
        || n = TooFarAway
        || n = TooFarAway2
        || n = CannotAttackTarget

    let private isMagicDrain n =
        n = MagicDrainHp
        || n = MagicDrainMp

    /// MP transferred by Aspir (228) or skill drain (225). Keep the rows; do not count as HP.
    let isMpResourceTransfer n =
        n = MagicDrainMp || n = SkillDrainMp

    /// MP or skill TP (226) moved by a finish. Keep the rows; do not count the amount as HP.
    let isNonHpResourceTransfer n =
        isMpResourceTransfer n || n = SkillDrainTp

    /// Additional-effect proc messages that move HP, MP, or TP. Not additional damage.
    let isResourceDrainProc n =
        n = AddEffectHpDrain || n = AddEffectMpDrain || n = AddEffectTpDrain

    /// Proc values that are not additional HP damage: resource transfer, heals, and status ids.
    let isNonDamageProc n =
        isResourceDrainProc n
        || n = AddEffectMpHeal
        || n = AddEffectHpHeal
        || n = AddEffectStatus
        || n = AddEffectStatus2
        || n = AddEffectSelfBuff

    // Live 329-332 carry status ids 136-139, not damage amounts.
    let private isStatAbsorb n = n >= MagicAbsorbStr && n <= MagicAbsorbChr

    let private isSkillDrain n =
        n = SkillDrainMp || n = SkillDrainTp

    let private isStatusErase n =
        n = MagicRemoveEffect
        || n = JaRemoveEffect
        || n = SkillErase
        || n = JaRemoveEffect2
        || n = MagicErase
        || n = MagicRemoveEffect2
        || n = DisappearNum

    /// 0x28 BattleResult.message uses xi.msg.basic, not kparser chatline ParseCodes.
    let tryClassifyAction messageId =
        match messageId with
        | n when n = MagicRecoversHP || n = TargetRecoversHPSimple || n = SkillRecoversMp ->
            Some(InteractionType.Aid, None, Some AidType.Recovery)
        | n when n = MagicGainEffect || isStatusErase n ->
            Some(InteractionType.Aid, None, Some AidType.Enhance)
        | n when n = MagicNoEffect || n = MagicFail -> Some(InteractionType.Aid, None, Some AidType.Enhance)
        | n when n = MagicDmg || n = MagicBurstDamage || isMagicDrain n ->
            Some(InteractionType.Harm, Some HarmType.Spell, None)
        | n when n = UsesJobAbility -> Some(InteractionType.Unknown, None, None)
        | n when n = UsesAbilityTakesDamage -> Some(InteractionType.Harm, Some HarmType.Ability, None)
        | n when isSkillDrain n -> Some(InteractionType.Harm, Some HarmType.Ability, None)
        | n when n = MagicEnfeebIs || n = MagicEnfeeb || isStatAbsorb n -> Some(InteractionType.Harm, Some HarmType.Enfeeble, None)
        | n when isTargetingBlocked n -> Some(InteractionType.Unknown, None, None)
        | n when
            n = IsStatus
            || n = IsNoLongerStatus
            || n = GainsEffectOfStatus
            || n = StatusWearsOff
            ->
            Some(InteractionType.Aid, None, Some AidType.Enhance)
        | n when n = TimeLeft -> Some(InteractionType.Unknown, None, None)
        | n when isActionBlocked n -> Some(InteractionType.Unknown, None, None)
        | n when isCheckEvasionDefense n -> Some(InteractionType.Unknown, None, None)
        | n when n = SkillGain || n = SkillLevelUp -> Some(InteractionType.Unknown, None, None)
        | _ -> None

    let classify (messageNum: int) (messageType: int) =
        match messageNum with
        | n when n = DefeatsTarget || n = FallsToGround -> InteractionType.Death, None, None
        | n when n = MagicRecoversHP || n = TargetRecoversHPSimple || n = SkillRecoversMp ->
            InteractionType.Aid, None, Some AidType.Recovery
        | n when n = ExperiencePointsGained || n = ExpChain || n = AttainsLevel ->
            InteractionType.Unknown, None, None
        | n when n = AttackHits -> InteractionType.Harm, Some HarmType.Melee, None
        | n when n = MagicDmg || n = MagicBurstDamage || isMagicDrain n ->
            InteractionType.Harm, Some HarmType.Spell, None
        | n when isStatAbsorb n -> InteractionType.Harm, Some HarmType.Enfeeble, None
        | n when isSkillDrain n -> InteractionType.Harm, Some HarmType.Ability, None
        | n when n = MagicGainEffect || isStatusErase n ->
            InteractionType.Aid, None, Some AidType.Enhance
        | n when n = AttackMisses -> InteractionType.Harm, Some HarmType.Melee, None
        | n when isTargetingBlocked n -> InteractionType.Unknown, None, None
        | n when
            n = IsStatus
            || n = IsNoLongerStatus
            || n = GainsEffectOfStatus
            || n = StatusWearsOff
            ->
            InteractionType.Aid, None, Some AidType.Enhance
        | n when n = TimeLeft -> InteractionType.Unknown, None, None
        | n when isActionBlocked n -> InteractionType.Unknown, None, None
        | n when isCheckEvasionDefense n -> InteractionType.Unknown, None, None
        | n when n = SkillGain || n = SkillLevelUp -> InteractionType.Unknown, None, None
        | _ when messageType >= 4 -> InteractionType.Aid, None, Some AidType.Enhance
        | _ -> InteractionType.Unknown, None, None

    let isExperienceMessage messageNum =
        messageNum = ExperiencePointsGained || messageNum = ExpChain

    let messageLabel messageNum =
        match messageNum with
        | 8 -> "Experience Points"
        | 9 -> "Attains Level"
        | 253 -> "EXP Chain"
        | 6 -> "Defeats Target"
        | 20 -> "Falls to Ground"
        | 7 -> "Magic Recovers HP"
        | 1 -> "Attack Hits"
        | 252 -> "Magic Burst"
        | 83 -> "Magic Remove Effect"
        | 123 -> "Ability Remove Effect"
        | 159 -> "Skill Erase"
        | 231 -> "Effects Disappear"
        | 321 -> "Ability Remove Effect"
        | 341 -> "Magic Erase"
        | 571 -> "Magic Remove Effect"
        | 78 -> "Too Far Away"
        | 328 -> "Too Far Away"
        | 446 -> "Cannot Attack Target"
        | 224 -> "Skill Recovers MP"
        | 225 -> "Skill Drain MP"
        | 226 -> "Skill Drain TP"
        | 187 -> "Skill Drain HP"
        | 227 -> "Magic Drain HP"
        | 228 -> "Magic Drain MP"
        | 329 -> "Magic Absorb STR"
        | 330 -> "Magic Absorb DEX"
        | 331 -> "Magic Absorb VIT"
        | 332 -> "Magic Absorb AGI"
        | 333 -> "Magic Absorb INT"
        | 334 -> "Magic Absorb MND"
        | 335 -> "Magic Absorb CHR"
        | 15 -> "Attack Misses"
        | 4 -> "Out Of Range"
        | 5 -> "Unable To See Target"
        | 36 -> "Lose Sight"
        | 217 -> "Cannot See"
        | 203 -> "Is Status"
        | 204 -> "No Longer Status"
        | 205 -> "Gains Effect"
        | 206 -> "Status Wears Off"
        | 16 -> "Casting Interrupted"
        | 17
        | 18 -> "Unable To Cast"
        | 34 -> "Not Enough MP"
        | 35 -> "No Ninja Tools"
        | 47
        | 48 -> "Cannot Cast"
        | 49 -> "Unable To Cast Spells"
        | 87
        | 88 -> "Unable To Use Job Ability"
        | 202 -> "Time Left"
        | 337 -> "No Jug Pet Item"
        | 347 -> "Must Have Pet Food"
        | 170 -> "Check High Evasion And Defense"
        | 171 -> "Check High Evasion"
        | 172 -> "Check High Evasion Low Defense"
        | 173 -> "Check High Defense"
        | 174 -> "Check"
        | 175 -> "Check Low Defense"
        | 176 -> "Check Low Evasion High Defense"
        | 177 -> "Check Low Evasion"
        | 178 -> "Check Low Evasion And Defense"
        | 38 -> "Skill Gain"
        | 53 -> "Skill Level Up"
        | n -> $"MsgBasic-{n}"
