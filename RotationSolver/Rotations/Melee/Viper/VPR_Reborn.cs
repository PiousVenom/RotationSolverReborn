namespace RotationSolver.Rotations.Melee.Viper;

[Rotation("Reborn", CombatType.PvE, GameVersion = "7.58", RotationType = RotationType.Reborn)]
[SourceCode(Path = "main/Rotations/Melee/Viper/VPR_Reborn.cs")]

public sealed class VPR_Reborn : ViperRotation
{
	#region Config Options

	[RotationConfig(CombatType.PvE, Name = "Hold one charge of Uncoiled Fury after burst for movement")]
	public bool BurstUncoiledFuryHold { get; set; } = false;

	[RotationConfig(CombatType.PvE, Name = "Use up all charges of Uncoiled Fury if you have used Tincture/Gemdraught (Overrides next option)")]
	public bool MedicineUncoiledFury { get; set; } = true;

	[RotationConfig(CombatType.PvE, Name = "Allow Uncoiled Fury and Writhing Snap to overwrite oGCDs when at range")]
	public bool UFGhosting { get; set; } = true;

	[Range(1, 3, ConfigUnitType.None, 1)]
	[RotationConfig(CombatType.PvE, Name = "How many charges of Uncoiled Fury needs to be at before be used inside of melee (Ignores burst, leave at 3 to hold charges for out of melee uptime or burst only)")]
	public int MaxUncoiledStacksUser { get; set; } = 3;

	[Range(1, 30, ConfigUnitType.None, 1)]
	[RotationConfig(CombatType.PvE, Name = "How long on the status time for Swift needs to be to allow reawaken use (one Reawaken chain takes about 11.2s at a 2.12 GCD, so below 12 can drop the buff)")]
	public int SwiftTimer { get; set; } = 13;

	[Range(1, 30, ConfigUnitType.None, 1)]
	[RotationConfig(CombatType.PvE, Name = "How long on the status time for Hunt needs to be to allow reawaken use (one Reawaken chain takes about 11.2s at a 2.12 GCD, so below 12 can drop the buff)")]
	public int HuntersTimer { get; set; } = 13;

	[Range(0, 120, ConfigUnitType.None, 5)]
	[RotationConfig(CombatType.PvE, Name = "How long has to pass on Serpents Ire's cooldown before the rotation starts pooling gauge for burst. Leave this alone if you dont know what youre doing. (While pooling it still spends at 90+ gauge, but only if the Reawaken finishes before Serpent's Ire is ready)")]
	public int ReawakenDelayTimer { get; set; } = 75;

	[RotationConfig(CombatType.PvE, Name = "Use Tincture/Gemdraught in burst (opener after Vicewinder, then right before the Serpent's Ire Reawaken)")]
	public bool BurstMed { get; set; } = false;

	[RotationConfig(CombatType.PvE, Name = "Restrict GCD use if Serpent's Tail, Twinblood, or Twinfang oGCDs can be used")]
	public bool AbilityPrio2 { get; set; } = true;
	#endregion

	#region Tracking Properties
	// 0 = none, 1 = Hunter's Coil, 2 = Swiftskin's Coil.
	// Locks in the position-based Coil choice so the predicted positional doesn't flip while the player repositions.
	private int _coilChoice = 0;

	// True when Serpent's Ire will actually be pressed: mirrors AttackAbility, the global "use abilities" switch
	// and Ire's own time-to-kill setting, so an Ire that is never pressed never makes the rotation hold Vicewinder or gauge.
	private bool IreWillBeUsed => IsBurst && Service.Config.UseAbility
		&& SerpentsIrePvE.EnoughLevel && SerpentsIrePvE.IsEnabled
		&& (!SerpentsLineageTrait.EnoughLevel || ReawakenPvE.IsEnabled)
		&& (SerpentsIrePvE.Config.TimeToKill <= 0 || !DataCenter.IsAverageTTKKnown || DataCenter.AverageTTK >= SerpentsIrePvE.Config.TimeToKill);

	// The guide uses only dual wield GCDs in the ~10s before Serpent's Ire, and a twinblade combo
	// started while Reawaken is otherwise ready blocks it (NODREAD) for two Coil GCDs.
	private bool HoldTwinbladeForBurst
	{
		get
		{
			if (!IreWillBeUsed)
			{
				return false;
			}

			if (SerpentsIrePvE.Cooldown.WillHaveOneCharge(10))
			{
				return true;
			}

			return HasReadyToReawaken && SwiftTime > SwiftTimer && HuntersTime > HuntersTimer;
		}
	}

	public override void DisplayRotationStatus()
	{
		ImGui.Text($"No Last Combo Action: {IsNoActionCombo()}");
		ImGui.Text($"Locked Coil Choice: {(_coilChoice == 1 ? "Hunter's Coil" : _coilChoice == 2 ? "Swiftskin's Coil" : "None")}");
	}
	#endregion

	#region Additional oGCD Logic
	[RotationDesc]
	protected override bool EmergencyAbility(IAction nextGCD, out IAction? act)
	{
		//Reawaken Combo
		if (HasReawakenedActive)
		{
			if (FourthLegacyPvE.CanUse(out act))
			{
				return true;
			}

			if (ThirdLegacyPvE.CanUse(out act))
			{
				return true;
			}

			if (SecondLegacyPvE.CanUse(out act))
			{
				return true;
			}

			if (FirstLegacyPvE.CanUse(out act))
			{
				return true;
			}
		}

		// Uncoiled Fury Combo
		switch ((HasPoisedFang, HasPoisedBlood))
		{
			case (true, _):
				if (UncoiledTwinfangPvE.CanUse(out act))
				{
					return true;
				}

				break;
			case (_, true):
				if (UncoiledTwinbloodPvE.CanUse(out act))
				{
					return true;
				}

				break;
			case (false, false):
				if (TimeSinceLastAction.TotalSeconds < 2)
				{
					break;
				}

				if (UncoiledTwinfangPvE.CanUse(out act))
				{
					return true;
				}

				if (UncoiledTwinbloodPvE.CanUse(out act))
				{
					return true;
				}

				break;
		}

		// AOE Dread Combo
		switch ((HasFellHuntersVenom, HasFellSkinsVenom))
		{
			case (true, _):
				if (TwinfangThreshPvE.CanUse(out act))
				{
					return true;
				}

				break;
			case (_, true):
				if (TwinbloodThreshPvE.CanUse(out act))
				{
					return true;
				}

				break;
			case (false, false):
				if (TimeSinceLastAction.TotalSeconds < 2)
				{
					break;
				}

				if (TwinfangThreshPvE.CanUse(out act))
				{
					return true;
				}

				if (TwinbloodThreshPvE.CanUse(out act))
				{
					return true;
				}

				break;
		}

		// Single Target Dread Combo
		switch ((HasHunterVenom, HasSwiftVenom))
		{
			case (true, _):
				if (TwinfangBitePvE.CanUse(out act))
				{
					return true;
				}

				break;
			case (_, true):
				if (TwinbloodBitePvE.CanUse(out act))
				{
					return true;
				}

				break;
			case (false, false):
				if (TimeSinceLastAction.TotalSeconds < 2)
				{
					break;
				}

				if (TwinfangBitePvE.CanUse(out act))
				{
					return true;
				}

				if (TwinbloodBitePvE.CanUse(out act))
				{
					return true;
				}

				break;
		}

		////Serpent Combo oGCDs
		if (LastLashPvE.CanUse(out act))
		{
			return true;
		}

		if (DeathRattlePvE.CanUse(out act))
		{
			return true;
		}

		// Pot so the 30s window covers both Reawakens and the Uncoiled Furies after them:
		// right after Vicewinder in the opener, otherwise right before the Ready to Reawaken Reawaken.
		if (InCombat && NoAbilityReady && BurstMed && HasReadyToReawaken
			&& (DreadCombo == DreadCombo.Dreadwinder || nextGCD.IsTheSameTo(false, ActionID.ReawakenPvE))
			&& UseBurstMedicine(out act))
		{
			return true;
		}

		return base.EmergencyAbility(nextGCD, out act);
	}

	[RotationDesc]
	protected override bool MoveForwardAbility(IAction nextGCD, out IAction? act)
	{
		if (SlitherPvE.CanUse(out act))
		{
			return true;
		}
		return base.MoveForwardAbility(nextGCD, out act);
	}

	[RotationDesc]
	protected override bool HealSingleAbility(IAction nextGCD, out IAction? act)
	{
		if (NoAbilityReady && SecondWindPvE.CanUse(out act))
		{
			return true;
		}

		if (NoAbilityReady && BloodbathPvE.CanUse(out act))
		{
			return true;
		}

		return base.HealSingleAbility(nextGCD, out act);
	}

	[RotationDesc]
	protected sealed override bool DefenseAreaAbility(IAction nextGCD, out IAction? act)
	{
		if (NoAbilityReady && FeintPvE.CanUse(out act))
		{
			return true;
		}

		return base.DefenseAreaAbility(nextGCD, out act);
	}

	[RotationDesc]
	protected sealed override bool AntiKnockbackAbility(IAction nextGCD, out IAction? act)
	{
		if (NoAbilityReady && ArmsLengthPvE.CanUse(out act))
		{
			return true;
		}

		return base.AntiKnockbackAbility(nextGCD, out act);
	}

	[RotationDesc]
	protected sealed override bool InterruptAbility(IAction nextGCD, out IAction? act)
	{
		if (NoAbilityReady && LegSweepPvE.CanUse(out act))
		{
			return true;
		}

		return base.InterruptAbility(nextGCD, out act);
	}
	#endregion

	#region oGCD Logic

	protected override bool AttackAbility(IAction nextGCD, out IAction? act)
	{
		if (IsBurst)
		{
			if (!SerpentsLineageTrait.EnoughLevel)
			{
				if (SerpentsIrePvE.CanUse(out act))
				{
					return true;
				}
			}

			if (SerpentsLineageTrait.EnoughLevel && ReawakenPvE.IsEnabled)
			{
				if (SerpentsIrePvE.CanUse(out act))
				{
					return true;
				}
			}
		}

		return base.AttackAbility(nextGCD, out act);
	}
	#endregion

	#region GCD Logic
	protected override bool GeneralGCD(out IAction? act)
	{
		if (AbilityPrio2 &&
			!NoAbilityReady)
		{
			if ((UFGhosting || (!UFGhosting && NoAbilityReady)) && !HasHostilesInRange && UncoiledFuryPvE.CanUse(out act, usedUp: true))
			{
				return true;
			}

			if ((UFGhosting || (!UFGhosting && NoAbilityReady)) && !HasHostilesInRange && WrithingSnapPvE.CanUse(out act))
			{
				return true;
			}

			return base.GeneralGCD(out act);
		}

		////Reawaken Combo
		if (OuroborosPvE.CanUse(out act))
		{
			return true;
		}

		if (FourthGenerationPvE.CanUse(out act))
		{
			return true;
		}

		if (ThirdGenerationPvE.CanUse(out act))
		{
			return true;
		}

		if (SecondGenerationPvE.CanUse(out act))
		{
			return true;
		}

		if (FirstGenerationPvE.CanUse(out act))
		{
			return true;
		}

		// Standard Double Reawaken: one dual wield GCD between Serpent's Ire and the first Reawaken,
		// so the second Ouroboros lands inside party buffs. A dying target gets the immediate version.
		// GCDTime(1) is the GCD rolling when Ire is weaved; the 0.5s pad tolerates a late press of the next GCD.
		var targetIsDying = CurrentTarget?.IsDying() ?? false;
		var delayReawakenAfterIre = HasReadyToReawaken && !targetIsDying
			&& SerpentsIrePvE.Cooldown.JustUsedAfter(GCDTime(1, 0.5f));

		// Pool gauge for Serpent's Ire from ReawakenDelayTimer seconds into its cooldown until it is pressed.
		// Pooling also covers the moment Ire is ready but not yet pressed, so a gauge Reawaken cannot jump ahead of it.
		var ireCooldown = SerpentsIrePvE.Cooldown;
		var poolingForIre = IreWillBeUsed && !HasReadyToReawaken
			&& (!ireCooldown.IsCoolingDown || ireCooldown.ElapsedAfter(ReawakenDelayTimer));

		// Overflow spend while pooling, only when the chain plus one GCD ends before Ire comes up:
		// the Legacy weaves leave no slot for Ire, so a later chain would push Ire late.
		var overflowReawaken = SerpentOffering >= 90 && ireCooldown.IsCoolingDown
			&& ireCooldown.RecastTimeRemainOneCharge > GCDTime(7);

		// Check if player meets Serpents Ire requirements, then check buff timers.
		// No live combo means there is no dual wield combo for Reawaken to outlast.
		if ((LiveComboTime <= 0 || LiveComboTime > GCDTime(6)) && !delayReawakenAfterIre
			&& (!poolingForIre || overflowReawaken)
			&& SwiftTime > SwiftTimer && HuntersTime > HuntersTimer)
		{
			// If all above conditions are met, attempt to use Reawaken.
			if (IsBurst && ReawakenPvE.CanUse(out act, skipComboCheck: true))
			{
				return true;
			}
		}

		// At the coil cap Vicewinder is blocked, and with Hunter's Instinct missing the buff check below never lets a
		// coil go (a missing buff counts as ending). Spend one so Vicewinder can follow; its Hunter's Coil reapplies the buff.
		// GCDTime(5) leaves room for Vicewinder's own combo-time check after this Uncoiled Fury.
		// NODREAD, Anguine Tribute and the 90 gauge limit mirror Vicewinder's ActionCheck, so this never fires
		// mid twinblade combo (between Vicewinder and Hunter's Coil) or when Vicewinder is blocked for another reason.
		if (RattlingCoilStacks >= MaxRattling && !IsHunter && IsSwift && VicewinderPvE.Cooldown.CurrentCharges > 0
			&& NODREAD && AnguineTributeStacks == 0 && SerpentOffering <= 90
			&& LiveComboTime > GCDTime(5) && NoAbilityReady
			&& UncoiledFuryPvE.CanUse(out act, usedUp: true))
		{
			return true;
		}

		if (LiveComboTime > GCDTime(1) && !WillSwiftEnd && !WillHunterEnd)
		{
			// Uncoiled Fury Overcap protection
			var isTargetBoss = CurrentTarget?.IsBossFromTTK() ?? false;
			if ((MaxRattling == RattlingCoilStacks || RattlingCoilStacks >= MaxUncoiledStacksUser || (isTargetBoss && targetIsDying && RattlingCoilStacks > 0)) && !HasReadyToReawaken && NoAbilityReady)
			{
				if (UncoiledFuryPvE.CanUse(out act, usedUp: true))
				{
					return true;
				}
			}

			if (MedicineUncoiledFury && StatusHelper.PlayerHasStatus(true, StatusID.Medicated) && !HasReadyToReawaken && NoAbilityReady)
			{
				if (UncoiledFuryPvE.CanUse(out act, usedUp: true))
				{
					return true;
				}
			}

			if ((RattlingCoilStacks > 1
				|| !BurstUncoiledFuryHold)
				&& SerpentsIrePvE.Cooldown.JustUsedAfter(30)
				&& !HasReadyToReawaken
				&& NoAbilityReady)
			{
				if (UncoiledFuryPvE.CanUse(out act, usedUp: true))
				{
					return true;
				}
			}
		}

		////AOE Dread Combo
		if (PitActive)
		{
			if (HasHunterAndSwift)
			{
				if (WillSwiftEnd)
				{
					if (SwiftskinsDenPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true, skipAoeCheck: true))
					{
						return true;
					}
				}

				if (WillHunterEnd)
				{
					if (HuntersDenPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true, skipAoeCheck: true))
					{
						return true;
					}
				}

				switch (HunterOrSwiftEndsFirst)
				{
					case "Hunter":
						if (HuntersDenPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true, skipAoeCheck: true))
						{
							return true;
						}

						break;
					case "Swift":
						if (SwiftskinsDenPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true, skipAoeCheck: true))
						{
							return true;
						}

						break;
					case "Equal":
					case null:
					default:
						if (HuntersDenPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true, skipAoeCheck: true))
						{
							return true;
						}

						if (SwiftskinsDenPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true, skipAoeCheck: true))
						{
							return true;
						}

						break;
				}
			}
			if (!HasHunterAndSwift)
			{
				if (!IsSwift)
				{
					if (SwiftskinsDenPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true, skipAoeCheck: true))
					{
						return true;
					}
				}

				if (!IsHunter)
				{
					if (HuntersDenPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true, skipAoeCheck: true))
					{
						return true;
					}
				}
			}
		}

		if (!PitActive)
		{
			if (SwiftskinsDenPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true, skipAoeCheck: true))
			{
				return true;
			}

			if (HuntersDenPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true, skipAoeCheck: true))
			{
				return true;
			}
		}

		// Use Vicepit on cooldown, except while holding for burst; a full set of charges is used anyway.
		if (LiveComboTime > GCDTime(3) && IsSwift && VicepitPvE.Cooldown.CurrentCharges > 0
			&& (!HoldTwinbladeForBurst || VicepitPvE.Cooldown.CurrentCharges >= VicepitPvE.Cooldown.MaxCharges))
		{
			if (VicepitPvE.CanUse(out act, usedUp: true))
			{
				return true;
			}
		}

		//AOE Serpent Combo
		// aoe 3
		switch ((HasGrimHunter, HasGrimSkin))
		{
			case (true, _):
				if (JaggedMawPvE.CanUse(out act, skipAoeCheck: true, skipStatusProvideCheck: true, skipComboCheck: true))
				{
					return true;
				}

				break;
			case (_, true):
				if (BloodiedMawPvE.CanUse(out act, skipAoeCheck: true, skipStatusProvideCheck: true, skipComboCheck: true))
				{
					return true;
				}

				break;
			case (false, false):
				if (JaggedMawPvE.CanUse(out act, skipAoeCheck: true, skipStatusProvideCheck: true, skipComboCheck: true))
				{
					return true;
				}

				if (BloodiedMawPvE.CanUse(out act, skipAoeCheck: true, skipStatusProvideCheck: true, skipComboCheck: true))
				{
					return true;
				}

				break;
		}

		// aoe 2
		if (SwiftskinsBitePvE.EnoughLevel)
		{
			if (HasHunterAndSwift)
			{
				switch (HunterOrSwiftEndsFirst)
				{
					case "Hunter":
						if (HuntersBitePvE.CanUse(out act, skipAoeCheck: true, skipStatusProvideCheck: true, skipComboCheck: true))
						{
							return true;
						}

						break;
					case "Swift":
						if (SwiftskinsBitePvE.CanUse(out act, skipAoeCheck: true, skipStatusProvideCheck: true, skipComboCheck: true))
						{
							return true;
						}

						break;
					case "Equal":
					case null:
					default:
						if (SwiftskinsBitePvE.CanUse(out act, skipAoeCheck: true, skipStatusProvideCheck: true, skipComboCheck: true))
						{
							return true;
						}

						break;
				}
			}

			if (!HasHunterAndSwift)
			{
				if (!IsHunter && !IsSwift)
				{
					if (SwiftskinsBitePvE.CanUse(out act, skipAoeCheck: true, skipStatusProvideCheck: true, skipComboCheck: true))
					{
						return true;
					}
				}

				if (!IsSwift)
				{
					if (SwiftskinsBitePvE.CanUse(out act, skipAoeCheck: true, skipStatusProvideCheck: true, skipComboCheck: true))
					{
						return true;
					}
				}

				if (!IsHunter)
				{
					if (HuntersBitePvE.CanUse(out act, skipAoeCheck: true, skipStatusProvideCheck: true, skipComboCheck: true))
					{
						return true;
					}
				}
			}
		}
		if (!SwiftskinsBitePvE.EnoughLevel)
		{
			if (HuntersBitePvE.CanUse(out act, skipAoeCheck: true, skipStatusProvideCheck: true, skipComboCheck: true))
			{
				return true;
			}
		}

		// aoe 1
		if (!FlankstingStrikePvE.EnoughLevel || IsNoActionCombo() || IsLastComboAction(ActionID.FlankstingStrikePvE, ActionID.FlanksbaneFangPvE, ActionID.HindstingStrikePvE, ActionID.HindsbaneFangPvE, ActionID.JaggedMawPvE, ActionID.BloodiedMawPvE))
		{
			switch ((HasSteel, HasReavers))
			{
				case (true, _):
					if (SteelMawPvE.CanUse(out act))
					{
						return true;
					}

					break;
				case (_, true):
					if (ReavingMawPvE.CanUse(out act))
					{
						return true;
					}

					break;
				case (false, false):
					if (ReavingMawPvE.CanUse(out act))
					{
						return true;
					}

					if (SteelMawPvE.CanUse(out act))
					{
						return true;
					}

					break;
			}
		}

		////Single Target Dread Combo
		// Try using Coil thats buff provided will end soon
		// then try using Coil that you can hit positional on
		// then try using Coil that will end first
		var canHunterCoil = HuntersCoilPvE.CanUse(out var hunterCoilAct, skipStatusProvideCheck: true);
		var canSwiftCoil = SwiftskinsCoilPvE.CanUse(out var swiftCoilAct, skipStatusProvideCheck: true);

		if (DreadActive)
		{
			// Clear the locked Coil choice once a Coil has actually been cast.
			if (_coilChoice != 0 && IsLastGCD(true, HuntersCoilPvE, SwiftskinsCoilPvE))
			{
				_coilChoice = 0;
			}

			if (HasHunterAndSwift)
			{
				if (WillSwiftEnd && canSwiftCoil)
				{
					act = swiftCoilAct;
					return true;
				}

				if (WillHunterEnd && canHunterCoil)
				{
					act = hunterCoilAct;
					return true;
				}

				// Honor a previously locked choice so the predicted positional doesn't change while repositioning.
				if (_coilChoice == 1 && canHunterCoil)
				{
					act = hunterCoilAct;
					return true;
				}

				if (_coilChoice == 2 && canSwiftCoil)
				{
					act = swiftCoilAct;
					return true;
				}

				if (canHunterCoil && HuntersCoilPvE.Target.Target != null && CanHitPositional(EnemyPositional.Flank, HuntersCoilPvE.Target.Target))
				{
					_coilChoice = 1;
					act = hunterCoilAct;
					return true;
				}

				if (canSwiftCoil && SwiftskinsCoilPvE.Target.Target != null && CanHitPositional(EnemyPositional.Rear, SwiftskinsCoilPvE.Target.Target))
				{
					_coilChoice = 2;
					act = swiftCoilAct;
					return true;
				}

				switch (HunterOrSwiftEndsFirst)
				{
					case "Hunter":
						if (canHunterCoil)
						{
							act = hunterCoilAct;
							return true;
						}

						break;
					case "Swift":
						if (canSwiftCoil)
						{
							act = swiftCoilAct;
							return true;
						}

						break;
					case "Equal":
					case null:
					default:
						if (canHunterCoil)
						{
							act = hunterCoilAct;
							return true;
						}

						if (canSwiftCoil)
						{
							act = swiftCoilAct;
							return true;
						}

						break;
				}
			}

			if (!HasHunterAndSwift)
			{
				if (!IsHunter && !IsSwift)
				{
					// Honor a previously locked choice so the predicted positional doesn't change while repositioning.
					if (_coilChoice == 1 && canHunterCoil)
					{
						act = hunterCoilAct;
						return true;
					}

					if (_coilChoice == 2 && canSwiftCoil)
					{
						act = swiftCoilAct;
						return true;
					}

					if (canHunterCoil && HuntersCoilPvE.Target.Target != null && CanHitPositional(EnemyPositional.Flank, HuntersCoilPvE.Target.Target))
					{
						_coilChoice = 1;
						act = hunterCoilAct;
						return true;
					}

					if (canSwiftCoil && SwiftskinsCoilPvE.Target.Target != null && CanHitPositional(EnemyPositional.Rear, SwiftskinsCoilPvE.Target.Target))
					{
						_coilChoice = 2;
						act = swiftCoilAct;
						return true;
					}

					if (canHunterCoil)
					{
						act = hunterCoilAct;
						return true;
					}

					if (canSwiftCoil)
					{
						act = swiftCoilAct;
						return true;
					}
				}

				if (!IsSwift && canSwiftCoil)
				{
					act = swiftCoilAct;
					return true;
				}

				if (!IsHunter && canHunterCoil)
				{
					act = hunterCoilAct;
					return true;
				}
			}
		}

		if (!DreadActive)
		{
			_coilChoice = 0;

			if (canHunterCoil)
			{
				act = hunterCoilAct;
				return true;
			}

			if (canSwiftCoil)
			{
				act = swiftCoilAct;
				return true;
			}
		}

		// Use Vicewinder on cooldown, except while holding for burst; a full set of charges is used anyway.
		if (LiveComboTime > GCDTime(3) && IsSwift
			&& (!HoldTwinbladeForBurst || VicewinderPvE.Cooldown.CurrentCharges >= VicewinderPvE.Cooldown.MaxCharges))
		{
			if (VicewinderPvE.CanUse(out act, usedUp: true))
			{
				return true;
			}
		}

		//Single Target Serpent Combo
		// st 3
		switch ((HasHindstung, HasHindsbane, HasFlankstung, HasFlanksbane))
		{
			case (true, _, _, _):
				if (HindstingStrikePvE.CanUse(out act, skipStatusProvideCheck: true))
				{
					return true;
				}

				break;
			case (_, true, _, _):
				if (HindsbaneFangPvE.CanUse(out act, skipStatusProvideCheck: true))
				{
					return true;
				}

				break;
			case (_, _, true, _):
				if (FlankstingStrikePvE.CanUse(out act, skipStatusProvideCheck: true))
				{
					return true;
				}

				break;
			case (_, _, _, true):
				if (FlanksbaneFangPvE.CanUse(out act, skipStatusProvideCheck: true))
				{
					return true;
				}

				break;
			case (false, false, false, false):
				if (HindstingStrikePvE.CanUse(out act, skipStatusProvideCheck: true))
				{
					return true;
				}

				if (HindsbaneFangPvE.CanUse(out act, skipStatusProvideCheck: true))
				{
					return true;
				}

				if (FlankstingStrikePvE.CanUse(out act, skipStatusProvideCheck: true))
				{
					return true;
				}

				if (FlanksbaneFangPvE.CanUse(out act, skipStatusProvideCheck: true))
				{
					return true;
				}

				break;
		}

		// st 2
		if (SwiftskinsStingPvE.EnoughLevel)
		{
			if (HasHunterAndSwift)
			{
				if (HasHind || HasFlank)
				{
					if (HasHind)
					{
						if (SwiftskinsStingPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true))
						{
							return true;
						}
					}

					if (HasFlank)
					{
						if (HuntersStingPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true))
						{
							return true;
						}
					}
				}

				if (!HasHind && !HasFlank)
				{
					switch (HunterOrSwiftEndsFirst)
					{
						case "Hunter":
							if (HuntersStingPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true))
							{
								return true;
							}

							break;
						case "Swift":
							if (SwiftskinsStingPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true))
							{
								return true;
							}

							break;
						case "Equal":
						case null:
						default:
							if (SwiftskinsStingPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true))
							{
								return true;
							}

							break;
					}
				}
			}

			if (!HasHunterAndSwift)
			{
				if (HasHind || HasFlank)
				{
					if (HasHind)
					{
						if (SwiftskinsStingPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true))
						{
							return true;
						}
					}

					if (HasFlank)
					{
						if (HuntersStingPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true))
						{
							return true;
						}
					}
				}

				if (!HasHind && !HasFlank)
				{
					if (!IsHunter && !IsSwift)
					{
						if (SwiftskinsStingPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true))
						{
							return true;
						}
					}

					if (!IsSwift)
					{
						if (SwiftskinsStingPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true))
						{
							return true;
						}
					}

					if (!IsHunter)
					{
						if (HuntersStingPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true))
						{
							return true;
						}
					}
				}
			}
		}
		if (!SwiftskinsStingPvE.EnoughLevel)
		{
			if (HuntersStingPvE.CanUse(out act, skipStatusProvideCheck: true, skipComboCheck: true))
			{
				return true;
			}
		}

		// st 1
		if (!JaggedMawPvE.EnoughLevel || IsNoActionCombo() || IsLastComboAction(ActionID.FlankstingStrikePvE, ActionID.FlanksbaneFangPvE, ActionID.HindstingStrikePvE, ActionID.HindsbaneFangPvE, ActionID.JaggedMawPvE, ActionID.BloodiedMawPvE))
		{
			switch ((HasSteel, HasReavers))
			{
				case (true, _):
					if (SteelFangsPvE.CanUse(out act))
					{
						return true;
					}

					break;
				case (_, true):
					if (ReavingFangsPvE.CanUse(out act))
					{
						return true;
					}

					break;
				case (false, false):
					if (ReavingFangsPvE.CanUse(out act))
					{
						return true;
					}

					if (SteelFangsPvE.CanUse(out act))
					{
						return true;
					}

					break;
			}
		}

		//Ranged
		if ((UFGhosting || (!UFGhosting && NoAbilityReady)) && UncoiledFuryPvE.CanUse(out act, usedUp: true))
		{
			return true;
		}

		if ((UFGhosting || (!UFGhosting && NoAbilityReady)) && WrithingSnapPvE.CanUse(out act))
		{
			return true;
		}

		return base.GeneralGCD(out act);
	}
	#endregion
}