using System;
using System.Collections.Generic;
using SkySpaceAgency.Return.Pilot.Game;
using UnityEngine.UIElements;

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
    /// Start and Abort are disabled without a pilot (the editor); every other control stays disabled, and the
    /// "Planned" badge stays until a booster has landed in game.
    /// </summary>
    public class ReturnTab : AppTab
    {
        public ReturnTab(AppTabContext context) : base(context) { }
        public override string Code => "return";
        public override string Label => "Return";
        public override string Badge => "Planned";

        public const string PlannedMessage = "Planned: Start flies the return to the end of the coast, then Land takes it down (not tested in game yet)";
        public const string ActionNote = "Planned: Start flies separation, flip, boostback and coast, then hands over to Land for the entry and the landing";

        public static readonly string[] Phases = { "Separation", "Clearance", "Flip", "Boostback", "Entry burn", "Landing burn", "Landed" };

        public static readonly string[] Checks = { "Distance over 60 m", "Upper stage out of the plume", "Paths never closer than 40 m" };

        readonly List<VisualElement> _disabled = new();
        readonly List<VisualElement> _checkDots = new();

        readonly string[] _lastDotState = new string[3];
        int _lastStep = -1;
        string _lastNote;

        public AppPill PlannedPill { get; private set; }
        public AppButton AbortButton { get; private set; }
        /// <summary>The refusal reasons of the last Start, one per line (hidden when empty).</summary>
        public AppNote RefusalNote { get; private set; }
        /// <summary>What the budget counts, and what it does not yet (hidden when no pilot or no budget).</summary>
        public AppNote BudgetNote { get; private set; }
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
            StageTitle = Ui.Label("Booster stage", "ssa-return-box__title");
            StageDetail = Ui.Label("chosen from the vessel's stages", "ssa-return-box__detail");
            stage.Add(StageTitle);
            stage.Add(StageDetail);
            booster.Add(Disable(stage));

            var found = Ui.Box("ssa-return-found");
            found.Add(Ui.Box("ssa-dot"));
            FoundText = Ui.Label("Recovery computer: looked for at separation", "ssa-return-found__text");
            found.Add(FoundText);
            booster.Add(Disable(found));

            // The live part: the places list, the box, the ways to get a place (return points, R1).
            Places = new ReturnPlacesBlock(Context);
            booster.Add(Places);

            RefusalNote = new AppNote();
            RefusalNote.Set("");
            booster.Add(RefusalNote);

            booster.Add(Disable(new AppSwitch("Start Return on taking control", false)));
            booster.Add(Disable(new AppSwitch("Record the booster", false)));
            booster.Add(Disable(new AppSwitch("Ditch at sea if short", false)));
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
            tiles.Add(KeepTile);
            tiles.Add(SeparateTile);
            tiles.Add(BoostbackTile);
            tiles.Add(LandingTile);
            budget.Add(Disable(tiles));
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
        }

        ReturnPilot Pilot => Context.Pilot<ReturnPilot>();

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
            try { Refresh(Pilot); }
            catch (Exception e) { Log($"tick: {e.GetType().Name}: {e.Message}"); }
        }

        // Buttons, status line, phase, clearance dots and notes from the pilot (nothing to show without one).
        void Refresh(ReturnPilot pilot)
        {
            if (pilot == null)
            {
                ReturnButton.SetEnabled(false);
                AbortButton.SetEnabled(false);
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

            // The refusal reasons of the last Start, one per line.
            RefusalNote.Set(!running && pilot.StartRefusal != null ? string.Join("\n", pilot.Refusals) : "");

            var view = running ? pilot.Clearance : ReturnClearanceView.Unknown();
            SetDot(0, view.Distance);
            SetDot(1, view.Plume);
            SetDot(2, view.Path);
            ClearanceNote.Set(running ? view.Text : "");

            var budget = pilot.Budget;
            if (budget != null && (running || pilot.HandedOff || pilot.HandedToLand))
            {
                KeepTile.SetValue(double.IsNaN(budget.NeededDv) ? "—" : budget.NeededDv.ToString("0"));
                BoostbackTile.SetValue(double.IsNaN(pilot.BoostbackDv) ? "—" : pilot.BoostbackDv.ToString("0"));
                BudgetNote.Set("Keep counts a 600 m/s landing reserve and no entry burn: Land flies the entry and the landing and sizes its own burns.");
            }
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
            FoundText.text = "Recovery Computer found (SM)";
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
