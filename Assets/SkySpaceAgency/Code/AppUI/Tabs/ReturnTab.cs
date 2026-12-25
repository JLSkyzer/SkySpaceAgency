using System;
using System.Collections.Generic;
using SkySpaceAgency.Landing;
using SkySpaceAgency.Lift;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Pilot.Game;
using SkySpaceAgency.Return.Replay;
using SkySpaceAgency.Return.Session;
using UnityEngine.UIElements;
using SkySpaceAgency.AppUI.Localisation;

namespace SkySpaceAgency.AppUI
{
    /// <summary>
    /// RETURN (docs/design/ui/return.png): booster recovery (roadmap
    /// docs/superpowers/roadmap-booster-return-video-scripting.md). Built so far (R2.4): the return point box
    /// (R1: ReturnPlacesBlock; the places and each rocket's choice are saved in their own file
    /// &lt;mod&gt;/places/places.json, not as settings) and a live Start / Abort that fly a booster that is
    /// already in the air through separation, clearance, flip, the boostback burn when the case needs one, and
    /// the coast, then hand it to the Land pilot (entry guidance, landing burn, touch down onto the chosen place).
    /// The Return keeps following Land: the tab shows the pilot's status line (Land's own while it flies), the phase
    /// strip (entry burn, landing burn, landed), the three clearance checks and the refusal reasons, and Abort stops Land.
    /// Start and Abort are disabled without a pilot (the editor).
    /// R2.5, the tab live: a marker on the profile drawing follows the pilot's path progress; the Booster box, the recovery
    /// line, the Separate-at tile and the Landing tile show what the pilot read (and call the 600 m/s landing reserve a
    /// placeholder). The three switches (start on taking control, record, ditch at sea) belong to later steps: they stay
    /// disabled and say so. The "Planned" badge stays until a booster has landed in game.
    /// </summary>
    public class ReturnTab : AppTab
    {
        public ReturnTab(AppTabContext context) : base(context) { }
        public override string Code => "return";
        public override string Label => "Return";
        public override string Badge => "Planned";

        public const string PlannedMessage = ReturnLiveModel.PlannedPillText;
        public const string ActionNote = "Planned: Start flies separation, flip, boostback and coast, then hands over to Land for the entry and the landing";

        public static readonly string[] Phases = { "Separation", "Clearance", "Flip", "Boostback", "Entry burn", "Landing burn", "Landed" };

        public static readonly string[] Checks = { "Distance over 60 m", "Upper stage out of the plume", "Paths never closer than 40 m" };

        readonly List<VisualElement> _disabled = new();
        // The boxes and tiles that show what the pilot read: dimmed while there is nothing to show yet.
        readonly List<VisualElement> _live = new();
        VisualElement _foundBox, _foundDot;
        bool _dimmed;
        string _lastTitle, _lastDetail, _lastFound, _lastBudgetNote, _lastLiftNote;
        bool _lastFoundOk;
        string _lastKeep, _lastBoost, _lastLanding, _lastSeparate;

        readonly List<VisualElement> _checkDots = new();

        readonly string[] _lastDotState = new string[3];
        int _lastStep = -1;
        // The timeline's fill of the current step; the boostback's by the Δv spent since it began.
        readonly PhaseProgress _progress = new(), _boostback = new();
        string _lastNote;

        public AppPill PlannedPill { get; private set; }
        public AppButton AbortButton { get; private set; }
        /// <summary>The refusal reasons of the last Start, one per line (hidden when empty).</summary>
        public AppNote RefusalNote { get; private set; }
        /// <summary>What the budget counts, and what it does not yet (hidden when no pilot or no budget).</summary>
        public AppNote BudgetNote { get; private set; }
        /// <summary>Where the tiles' numbers come from when they are the Lift plan's (R3.4; hidden when they are not).</summary>
        public AppNote LiftPlanNote { get; private set; }
        /// <summary>The clearance sentence (what failed, or "every check passes").</summary>
        public AppNote ClearanceNote { get; private set; }
        public AppButton ReturnButton { get; private set; }
        public AppTile KeepTile { get; private set; }
        public AppTile SeparateTile { get; private set; }
        public AppTile BoostbackTile { get; private set; }
        public AppTile LandingTile { get; private set; }
        public Label StageTitle { get; private set; }
        public Label StageDetail { get; private set; }
        public Label FoundText { get; private set; }
        public ReturnPlacesBlock Places { get; private set; }
        public Label PointTitle => Places?.Title;
        public Label PointDetail => Places?.Detail;
        public ReturnProfileView ProfileView { get; private set; }
        public IReadOnlyList<VisualElement> DisabledControls => _disabled;

        protected override void OnBuild(AppPage page)
        {
            page.AddToClassList("ssa-return");

            // ---- Booster ----
            var booster = new AppCard("Booster");
            PlannedPill = new AppPill(StatusKind.Info, PlannedMessage);
            PlannedPill.AddToClassList("ssa-return__planned");
            booster.Add(PlannedPill);

            var stage = Ui.Box("ssa-return-box");
            StageTitle = Ui.Label(ReturnLiveModel.IdleStageTitle, "ssa-return-box__title");
            StageDetail = Ui.Label(ReturnLiveModel.IdleStageDetail, "ssa-return-box__detail");
            stage.Add(StageTitle);
            stage.Add(StageDetail);
            booster.Add(Live(stage));

            var found = Ui.Box("ssa-return-found");
            _foundDot = Ui.Box("ssa-dot");
            found.Add(_foundDot);
            FoundText = Ui.Label("", "ssa-return-found__text");
            found.Add(FoundText);
            _foundBox = found;
            booster.Add(Live(found));
            SetFound(ReturnLiveModel.RecoveryNotUsed, false);

            // The live part: the places list, the box, the ways to get a place (return points, R1).
            Places = new ReturnPlacesBlock(Context);
            booster.Add(Places);

            RefusalNote = new AppNote();
            RefusalNote.Set("");
            booster.Add(RefusalNote);

            // Return needs Redux's impact prediction in map and flight view; the player should not have to hunt for that menu.
            _impactBlock = new VisualElement();
            _impactNote = new AppNote();
            _impactNote.Set("Redux's impact prediction is off (or set to a fixed attitude): Return cannot fly to a point without it.");
            _impactBlock.Add(_impactNote);
            var impactRow = new AppButtonRow();
            ImpactButton = impactRow.Add("Turn on impact prediction", OnTurnOnImpact);
            ImpactButton.SetTip("Changes the game's settings: shows the impact prediction in the map and in flight view, and keeps your assumed attitude when it already works");
            _impactBlock.Add(impactRow);
            _impactBlock.style.display = DisplayStyle.None;
            booster.Add(_impactBlock);

            // Real settings: start on taking control (R4) and the flight recording and replay of the booster (R4b).
            var autoStart = AppBind.Switch("Start Return on taking control", ReturnSessionSettings.StartOnControl);
            autoStart.SetTip("After a separation, taking the booster with Redux's Fly starts the Return at once instead of waiting for the Return button");
            booster.Add(autoStart);
            var record = AppBind.Switch("Record the booster", ReplaySettings.RecordFlights);
            record.SetTip("Writes the booster's flight to the mod's flights folder while the Return flies it (5 Hz, nothing changes on screen)");
            booster.Add(record);
            var replay = AppBind.Switch("Replay the booster while in view", ReplaySettings.ReplayBooster);
            replay.SetTip("After the Return, the booster keeps flying its recorded flight in the mission while you can see it, then stands landed from its touchdown time. Off: Redux's own merge (the booster is only there once landed). Not tested in game yet");
            booster.Add(replay);
            var range = AppBind.Slider("Replay range", ReplaySettings.RangeKm, v => v.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " km", 1);
            range.SetTip("The replay of the booster ends when it is farther than this from the vessel you fly");
            booster.Add(range);
            // Planned, no settings key behind it: it stays disabled and says so.
            booster.Add(Planned(new AppSwitch("Ditch at sea if short", false)));
            booster.Add(new AppNote(ReturnLiveModel.PlannedSwitchesNote));
            page.Plan.Add(booster);

            // ---- Return profile ----
            var profile = new AppCard("Return profile", "side view, downrange", sky: true);
            ProfileView = new ReturnProfileView();
            profile.Add(ProfileView);
            page.View.Add(profile);

            // ---- Recovery budget ----
            var budget = new AppCard("Recovery budget");
            var tiles = Ui.Box("ssa-tiles");
            KeepTile = new AppTile("Δv to keep", "—", "m/s", AppTile.Kind.Gold);
            SeparateTile = new AppTile("Separate at", "—", "T+");
            BoostbackTile = new AppTile("Boostback", "—", "m/s");
            LandingTile = new AppTile("Landing", "—", "m/s");
            _lastKeep = _lastBoost = _lastLanding = _lastSeparate = ReturnLiveModel.Dash;
            tiles.Add(KeepTile);
            tiles.Add(SeparateTile);
            tiles.Add(BoostbackTile);
            tiles.Add(LandingTile);
            budget.Add(Live(tiles));
            budget.Add(Ui.Label("CLEARANCE AT SEPARATION", "ssa-section-title"));
            foreach (string check in Checks)
            {
                var row = Ui.Box("ssa-return-check");
                var dot = Ui.Box("ssa-dot", "ssa-dot--neutral");
                row.Add(dot);
                row.Add(Ui.Label(check, "ssa-return-check__text"));
                budget.Add(row);
                _checkDots.Add(dot);
            }
            ClearanceNote = new AppNote();
            ClearanceNote.Set("");
            budget.Add(ClearanceNote);
            BudgetNote = new AppNote();
            BudgetNote.Set("");
            budget.Add(BudgetNote);
            LiftPlanNote = new AppNote();
            LiftPlanNote.Set("");
            budget.Add(LiftPlanNote);
            budget.Add(Ui.Box("ssa-grow"));
            budget.Add(new AppPill(StatusKind.Info, "Engines light only when all checks pass"));
            page.Side.Add(budget);

            page.SetTimeline(Phases, 0);
            page.Timeline.AddToClassList("ssa-return__timeline");
            page.Actions.SetNote(ActionNote);
            // Live (R2.3): enabled by Tick from the pilot's state; without a pilot (the editor) they stay disabled.
            AbortButton = page.Actions.AddButton("Abort", AppButton.Kind.Abort, OnAbort);
            AbortButton.SetEnabled(false);
            ReturnButton = page.Actions.AddButton("Return", AppButton.Kind.Main, OnStart);
            ReturnButton.SetEnabled(false);
            SetDim(true);
        }

        ReturnPilot Pilot => Context.Pilot<ReturnPilot>();

        VisualElement _impactBlock;
        AppNote _impactNote;
        int _impactCountdown;
        public AppButton ImpactButton { get; private set; }

        // About once a second: a settings read, nothing else.
        void RefreshImpactSettings()
        {
            if (--_impactCountdown > 0) return;
            _impactCountdown = 60;
            _impactBlock.style.display = ReduxImpactPrediction.AtmoSettingsProblem() != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void OnTurnOnImpact()
        {
            try
            {
                bool saved = ReduxImpactPrediction.TurnOn();
                Log("impact prediction turned on in map and flight view" + (saved ? "" : " (the settings file could not be written)"));
                _impactCountdown = 0;
                RefreshImpactSettings();
            }
            catch (Exception e) { Log($"turn on impact prediction: {e.GetType().Name}: {e.Message}"); }
        }

        public override bool IsRunning => Pilot?.isRunning ?? false;

        void OnStart()
        {
            var pilot = Pilot;
            if (pilot == null) return;
            try { pilot.TryStart(); }
            catch (Exception e) { Log($"start: {e.GetType().Name}: {e.Message}"); }
            Refresh(pilot);
        }

        void OnAbort()
        {
            var pilot = Pilot;
            if (pilot == null) return;
            try { pilot.Abort("the Abort button"); }
            catch (Exception e) { Log($"abort: {e.GetType().Name}: {e.Message}"); }
            Refresh(pilot);
        }

        static void Log(string text) => ModIdentity.Logger("Return").LogInfo("[Return] new tab: " + text);

        public override void Tick()
        {
            Places?.Tick();
            try
            {
                if (Pilot != null) RefreshImpactSettings();
                Refresh(Pilot);
            }
            catch (Exception e) { Log($"tick: {e.GetType().Name}: {e.Message}"); }
        }

        // Buttons, status line, phase, clearance dots, notes, the booster boxes, the tiles and the marker from the pilot
        // (nothing to show without one).
        void Refresh(ReturnPilot pilot)
        {
            if (pilot == null)
            {
                ReturnButton.SetEnabled(false);
                AbortButton.SetEnabled(false);
                ProfileView.SetMarker(double.NaN);
                return;
            }
            bool running = pilot.isRunning;
            ReturnButton.SetEnabled(!running);
            AbortButton.SetEnabled(running);

            string note = pilot.StatusText;
            // While Land flies the run (pilot.Following) the pilot stays running: Abort stays enabled and stops Land, the phase
            // line and the strip follow Land's own phase.
            bool hasStory = running || pilot.HandedOff || pilot.HandedToLand || pilot.StartRefusal != null || pilot.Phase != SkySpaceAgency.Return.Pilot.ReturnPhase.Idle;
            string shown = hasStory && !string.IsNullOrEmpty(note) ? note : ActionNote;
            if (shown != _lastNote)
            {
                Page.Actions.SetNote(shown);
                _lastNote = shown;
            }

            int step = hasStory ? pilot.UiStep : 0;
            if (step != _lastStep)
            {
                Page.SetTimeline(Phases, Math.Max(0, step));
                _lastStep = step;
            }
            Page.SetTimelineProgress(PhaseFill(pilot, hasStory ? step : -1));

            // The refusal reasons of the last Start, one per line.
            RefusalNote.Set(!running && pilot.StartRefusal != null ? string.Join("\n", pilot.Refusals) : "");

            var view = running ? pilot.Clearance : ReturnClearanceView.Unknown();
            SetDot(0, view.Distance);
            SetDot(1, view.Plume);
            SetDot(2, view.Path);
            ClearanceNote.Set(running ? view.Text : "");

            RefreshLive(pilot, running);
        }

        float PhaseFill(ReturnPilot pilot, int step)
        {
            if (step < 0)
            {
                _progress.Reset();
                _boostback.Reset();
                return 0;
            }
            float spent = 0;
            if (pilot.Phase == SkySpaceAgency.Return.Pilot.ReturnPhase.Boostback)
            {
                var dv = Context.Plugin?.current_vessel?.VesselComponent?.VesselDeltaV;
                spent = _boostback.Over("boostback", dv != null ? dv.TotalDeltaVActual : double.NaN, -pilot.BoostbackDv);
            }
            return _progress.Set(step.ToString(), ReturnLiveModel.PhaseFill(pilot.Phase, pilot.PathProgress, spent));
        }

        // R2.5: the live boxes. Everything comes from the pilot's own properties (filled at Start and by its existing reads):
        // nothing here reads the game, and a box is only written when its text changed.
        void RefreshLive(ReturnPilot pilot, bool running)
        {
            BoosterFacts facts = pilot.Booster;
            bool ranOrRefused = running || pilot.HandedOff || pilot.HandedToLand || pilot.Phase != ReturnPhase.Idle;
            var budget = pilot.Budget;
            bool budgetShown = budget != null && ranOrRefused;
            // R3.4: with no budget of the Return pilot's own, the plan Lift made for this run (when it made one) fills the tiles. Read-only data,
            // labelled as Lift's; the Return pilot's numbers replace it as soon as it has them.
            LiftPlanNumbers lift = budgetShown ? null : LiftNumbers();
            bool liftShown = lift != null && lift.Any;
            SetDim(!ranOrRefused && !facts.HasVessel && facts.Recovery == RecoveryLookup.NotRead && !liftShown);

            SetText(StageTitle, ReturnLiveModel.StageTitle(facts), ref _lastTitle);
            SetText(StageDetail, ReturnLiveModel.StageDetail(facts), ref _lastDetail);
            string foundText = ReturnLiveModel.RecoveryLine(facts, out bool foundOk);
            if (foundText != _lastFound || foundOk != _lastFoundOk)
                SetFound(foundText, foundOk);

            SetTile(KeepTile, budgetShown ? ReturnLiveModel.Dv(budget.NeededDv) : liftShown ? lift.Keep : ReturnLiveModel.Dash, null, ref _lastKeep);
            SetTile(BoostbackTile, budgetShown ? ReturnLiveModel.Dv(pilot.BoostbackDv) : liftShown ? lift.Boostback : ReturnLiveModel.Dash, null, ref _lastBoost);
            SetTile(LandingTile, budgetShown ? ReturnLiveModel.Dv(pilot.LandingDvPlaceholder) : liftShown ? lift.Landing : ReturnLiveModel.Dash,
                budgetShown || liftShown ? ReturnLiveModel.LandingUnit : "m/s", ref _lastLanding);
            string separate = ReturnLiveModel.SeparateAt(facts);
            if (separate == ReturnLiveModel.Dash && liftShown) separate = lift.Separation;
            SetTile(SeparateTile, separate, null, ref _lastSeparate);
            SetText(BudgetNote, budgetShown ? ReturnLiveModel.BudgetNote(pilot.LandingDvPlaceholder) : "", ref _lastBudgetNote);
            SetText(LiftPlanNote, liftShown ? lift.Note : "", ref _lastLiftNote);

            ProfileView.SetMarker(ReturnLiveModel.MarkerProgress(pilot.Phase, pilot.PathProgress));
        }

        // The numbers of the plan Lift made for the current or last run, or null (no Lift pilot, no plan, nothing computed). Never throws.
        LiftPlanNumbers LiftNumbers()
        {
            try
            {
                LiftReturnPlan plan = Context.Pilot<LiftPilot>()?.return_plan;
                return plan?.Result == null ? null : LiftReturnUiModel.ForReturnTab(plan.Result, plan.PlaceName);
            }
            catch (Exception)
            {
                return null;
            }
        }

        static void SetText(Label label, string text, ref string last)
        {
            if (text == last) return;
            last = text;
            if (label is AppNote note) note.Set(text);
            else label.text = text;
        }

        static void SetTile(AppTile tile, string value, string unit, ref string last)
        {
            string key = value + "|" + unit;
            if (key == last) return;
            last = key;
            tile.SetValue(value, unit);
        }

        void SetFound(string text, bool ok)
        {
            _lastFound = text;
            _lastFoundOk = ok;
            FoundText.text = text;
            _foundBox?.EnableInClassList("ssa-return-found--neutral", !ok);
            _foundDot?.EnableInClassList("ssa-dot--neutral", !ok);
        }

        void SetDot(int index, CheckState state)
        {
            if (index < 0 || index >= _checkDots.Count) return;
            string want = state.ToString();
            if (_lastDotState[index] == want) return;
            _lastDotState[index] = want;
            var dot = _checkDots[index];
            dot.RemoveFromClassList("ssa-dot--neutral");
            dot.RemoveFromClassList("ssa-dot--alert");
            if (state == CheckState.Unknown) dot.AddToClassList("ssa-dot--neutral");
            else if (state == CheckState.Fail) dot.AddToClassList("ssa-dot--alert");
        }

        public override void OnWindowClosed() => Places?.OnWindowClosed();

        // A box or tile that shows what the pilot read: dimmed while there is nothing yet.
        T Live<T>(T e) where T : VisualElement
        {
            _live.Add(e);
            return e;
        }

        void SetDim(bool dim)
        {
            if (dim == _dimmed) return;
            _dimmed = dim;
            foreach (var e in _live) e.EnableInClassList("ssa-return--dim", dim);
        }

        // A switch of a later step of the roadmap: disabled, and it says why.
        T Planned<T>(T e) where T : VisualElement
        {
            e.SetTip(ReturnLiveModel.PlannedSwitchTip);
            return Disable(e);
        }

        T Disable<T>(T e) where T : VisualElement
        {
            e.SetEnabled(false);
            e.AddToClassList("ssa-return--disabled");
            _disabled.Add(e);
            return e;
        }

        /// <summary>The mockup's values (return.png), for the captures: still planned, only the return point is live.</summary>
        public override void ShowSample()
        {
            StageTitle.text = "Stage 1 · booster";
            StageDetail.text = "3 engines · grid fins · legs";
            Places.ShowSample();
            SetFound("Recovery Computer found (SM)", true);
            SetDim(false);
            KeepTile.SetValue("640");
            SeparateTile.SetValue("2:24");
            BoostbackTile.SetValue("310");
            LandingTile.SetValue("260");
            foreach (var d in _checkDots) d.RemoveFromClassList("ssa-dot--neutral");
            Page.SetTimeline(Phases, 1);
            // The capture shows the mockup's look: the main button enabled (it does nothing, there is no pilot).
            ReturnButton.SetEnabled(true);
        }
    }
}
