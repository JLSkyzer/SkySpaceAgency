using System;
using System.Collections.Generic;
using System.Globalization;
using KSP.Game;
using SkySpaceAgency.Landing;
using SkySpaceAgency.Return;
using UnityEngine;
using UnityEngine.UIElements;

namespace SkySpaceAgency.AppUI
{
    /// <summary>
    /// The live "Return point" box of the Return tab (return points, R1; spec 2026-12-11-return-points-design.md):
    /// the dropdown of the places of the rocket's body (choosing one is "use for this rocket"), the gold box
    /// (name, then "lat · lon · distance from the pad"), the five ways to get a place (list, Here, Coordinates,
    /// Pick on map, Pick in view), Rename and Delete for the chosen place, and a note line for the guards.
    /// What the box shows is decided by the pure ReturnPlacesModel; the reads are PlaceReads, the list and its file
    /// ReturnPlaces. Nothing here is a settings key: the places live in their own file.
    /// The block reads the game only while its tab is shown (the tab's Tick) and does nothing without the game.
    /// </summary>
    public class ReturnPlacesBlock : VisualElement
    {
        public const string PickMapText = "Pick on map";
        public const string PickViewText = "Pick in view";
        const string MapWaitingText = "Click the body… (Esc)";
        const string MapOpeningText = "Opening the map…";
        const string ViewWaitingText = "Click the ground… (Esc)";
        const string DeleteText = "Delete";
        const string DeleteConfirmText = "Confirm delete";
        const string OnClass = "ssa-return-button--on";
        const string AlertClass = "ssa-return-note--alert";
        const float RefreshSeconds = 0.5f;
        const float TerrainSeconds = 10f;
        const float DeleteArmSeconds = 4f;
        const float NoteSeconds = 15f;
        const float MapOpenTimeout = 3f;

        enum EditMode { None, Add, Rename }

        readonly AppTabContext _context;

        public AppDropdown List { get; }
        public Label Title { get; }
        public Label Detail { get; }
        public Label FromVesselLine { get; }
        public AppButton PickMap { get; }
        public AppButton PickView { get; }
        public AppButton Here { get; }
        public AppButton Coordinates { get; }
        public AppButton Rename { get; }
        public AppButton Delete { get; }
        public AppNote Note { get; } = new AppNote();
        public VisualElement EditPanel { get; }
        public AppTextField NameField { get; }
        public VisualElement CoordinateFields { get; }
        public AppField Latitude { get; }
        public AppField Longitude { get; }
        public AppButton Confirm { get; }
        public AppButton CancelEdit { get; }

        ReturnDropdownModel _dropdown;
        ReturnPointView _view = new ReturnPointView();
        ReturnPlace _chosen;
        string _vesselGuid;
        EditMode _mode = EditMode.None;
        bool _dirty = true;
        float _nextRefresh;
        float _deleteArmedUntil = -1f;
        bool _mapPending;
        float _mapDeadline;
        string _pickGuid;
        string _actionNote;
        ReturnNoteKind _actionKind;
        float _actionNoteUntil;
        string _radiusBody;
        double _radius = double.NaN;
        string _terrainKey;
        double? _terrain;
        float _terrainAt;

        public ReturnPlacesBlock(AppTabContext context)
        {
            _context = context ?? AppTabContext.Editor();
            AddToClassList("ssa-return-point");
            name = "return-point";

            Add(Ui.Label("Return point", "ssa-field__label"));

            List = new AppDropdown(null, new List<string> { ReturnPlacesModel.NoneLabel }, 0);
            List.name = "return-place-list";
            List.changed += OnListChanged;
            Add(List);

            var box = Ui.Box("ssa-return-box", "ssa-return-box--gold");
            Title = Ui.Label("", "ssa-return-box__title");
            Detail = Ui.Label("", "ssa-return-box__detail");
            FromVesselLine = Ui.Label("", "ssa-return-box__detail");
            box.Add(Title);
            box.Add(Detail);
            box.Add(FromVesselLine);
            Add(box);

            var ways = new AppButtonRow();
            PickMap = ways.Add(PickMapText, OnPickMap);
            PickView = ways.Add(PickViewText, OnPickView);
            Here = ways.Add("Here", OnHere);
            Coordinates = ways.Add("Coordinates", () => ToggleEdit(EditMode.Add));
            Add(ways);

            var edit = new AppButtonRow();
            Rename = edit.Add("Rename", () => ToggleEdit(EditMode.Rename));
            Delete = edit.Add(DeleteText, OnDelete);
            Add(edit);

            EditPanel = Ui.Box("ssa-return-edit");
            NameField = new AppTextField("Name", "", "Name of the place");
            NameField.Input.maxLength = PlaceRules.MaxNameLength;
            EditPanel.Add(NameField);
            CoordinateFields = Ui.Box("ssa-fields");
            Latitude = new AppField("Latitude", 0f, "°", "0.0000");
            Longitude = new AppField("Longitude", 0f, "°", "0.0000");
            Longitude.AddToClassList("ssa-field--last");
            CoordinateFields.Add(Latitude);
            CoordinateFields.Add(Longitude);
            EditPanel.Add(CoordinateFields);
            var confirm = new AppButtonRow();
            Confirm = confirm.Add("Add", OnConfirm);
            CancelEdit = confirm.Add("Cancel", () => CloseEdit());
            EditPanel.Add(confirm);
            Add(EditPanel);

            Add(Note);
            Note.Set("");

            CloseEdit();
            ApplyView(ReturnPlacesModel.Build(new ReturnPointInput()));
            SetDropdown(ReturnPlacesModel.Dropdown(null, null));
            ApplyEnabled(false, false, false, false);
        }

        // ---- the tab's hooks ----

        /// <summary>The window closed: a pick that waits for a click is dropped, a pending delete is disarmed.</summary>
        public void OnWindowClosed()
        {
            _mapPending = false;
            ReturnPlaces.CancelPickers("window closed");
            DisarmDelete();
            UpdatePickButtons();
        }

        /// <summary>Every frame while the tab is shown. Without the game (the editor, the harness) nothing is read.</summary>
        public void Tick()
        {
            if (!_context.InGame)
                return;
            try
            {
                float now = Time.realtimeSinceStartup;
                TickMapPending(now);
                if (_deleteArmedUntil >= 0 && now > _deleteArmedUntil)
                    DisarmDelete();
                UpdatePickButtons();
                if (!_dirty && now < _nextRefresh)
                    return;
                _dirty = false;
                _nextRefresh = now + RefreshSeconds;
                Refresh(now);
            }
            catch (Exception e)
            {
                ReturnPlaces.Warn("tab refresh failed: " + e.GetType().Name + ": " + e.Message);
            }
        }

        /// <summary>The mockup's values (return.png), for the captures: the pad, with the barge in the list.</summary>
        public void ShowSample()
        {
            Title.text = "KSC · Landing pad 1";
            Detail.text = "0.10° S · 74.56° W · 2.3 km from the pad";
            FromVesselLine.text = "";
            FromVesselLine.style.display = DisplayStyle.None;
            var sample = new ReturnDropdownModel();
            sample.Labels.Add(ReturnPlacesModel.NoneLabel);
            sample.Labels.Add(PlaceReads.PadName);
            sample.Labels.Add(PlaceReads.BargeName);
            sample.Places.Add(null);
            sample.Places.Add(null);
            sample.Places.Add(null);
            sample.Selected = 1;
            SetDropdown(sample);
            Note.Set("");
        }

        // ---- reading the game and showing it ----

        void Refresh(float now)
        {
            ReturnPlaces.RefreshBuiltIns();
            PlaceStore store = ReturnPlaces.Store;

            bool hasVessel = PlaceReads.Vessel(out string body, out double lat, out double lon, out string guid, out _);
            if (guid != _vesselGuid)
            {
                _vesselGuid = guid;
                _actionNote = null;
                DisarmDelete();
                _terrainKey = null;
            }

            var input = new ReturnPointInput { HasVessel = hasVessel, VesselBody = body, VesselLatitude = lat, VesselLongitude = lon };
            IReadOnlyList<ReturnPlace> forBody = hasVessel ? store.PlacesFor(body) : new List<ReturnPlace>();
            ReturnPlace chosen = null;
            if (hasVessel)
            {
                chosen = store.ChoiceFor(guid);
                input.ChosenId = store.ChoiceIdFor(guid);
            }
            input.Chosen = chosen;
            input.Pad = store.Find(ReturnPlace.PadId);
            if (chosen != null)
            {
                input.ChosenBodyRadius = RadiusOf(chosen.Body);
                if (PlaceRules.SameBody(chosen.Body, body))
                    input.TerrainHeight = TerrainOf(chosen, now);
            }

            _chosen = chosen;
            ApplyView(ReturnPlacesModel.Build(input));
            SetDropdown(ReturnPlacesModel.Dropdown(forBody, chosen));
            bool mapAvailable = false;
            try { mapAvailable = ReduxPlacement.Available; }
            catch (Exception) { }
            ApplyEnabled(hasVessel, mapAvailable, _view.CanRename, _view.CanDelete);
            ShowNote(now);
        }

        double RadiusOf(string bodyName)
        {
            if (_radiusBody != bodyName)
            {
                _radiusBody = bodyName;
                _radius = PlaceReads.BodyRadius(bodyName, out double r, out _) ? r : double.NaN;
            }
            return _radius;
        }

        // The terrain is read when the chosen place changes, then again every few seconds: it may load later.
        double? TerrainOf(ReturnPlace place, float now)
        {
            string key = place.Id;
            if (key != _terrainKey || now - _terrainAt > TerrainSeconds)
            {
                _terrainKey = key;
                _terrainAt = now;
                _terrain = PlaceReads.TerrainHeight(place.Body, place.Latitude, place.Longitude, out double h, out _) ? h : (double?)null;
            }
            return _terrain;
        }

        void ApplyView(ReturnPointView view)
        {
            _view = view;
            Title.text = view.Title;
            Detail.text = view.Detail;
            FromVesselLine.text = view.FromVessel;
            FromVesselLine.style.display = string.IsNullOrEmpty(view.FromVessel) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        void ApplyEnabled(bool vessel, bool map, bool canRename, bool canDelete)
        {
            PickMap.SetEnabled(map);
            PickView.SetEnabled(vessel);
            Here.SetEnabled(vessel);
            Coordinates.SetEnabled(vessel);
            Rename.SetEnabled(canRename);
            Delete.SetEnabled(canDelete);
        }

        void SetDropdown(ReturnDropdownModel dropdown)
        {
            _dropdown = dropdown;
            List<string> old = List.Input.choices;
            bool same = old != null && old.Count == dropdown.Labels.Count;
            for (int i = 0; same && i < old.Count; i++)
                same = old[i] == dropdown.Labels[i];
            if (!same)
                List.Input.choices = new List<string>(dropdown.Labels);
            string shown = dropdown.Labels[Mathf.Clamp(dropdown.Selected, 0, dropdown.Labels.Count - 1)];
            if (List.Value != shown)
                List.Input.SetValueWithoutNotify(shown);
        }

        void ShowNote(float now)
        {
            string text = _view.Note;
            ReturnNoteKind kind = _view.NoteKind;
            if (_actionNote != null && now < _actionNoteUntil)
            {
                text = _actionNote;
                kind = _actionKind;
            }
            string warning = ReturnPlaces.SaveWarning;
            if (!string.IsNullOrEmpty(warning))
            {
                text = string.IsNullOrEmpty(text) ? warning : text + "\n" + warning;
                kind = ReturnNoteKind.Warning;
            }
            Note.Set(text);
            Note.EnableInClassList(AlertClass, kind == ReturnNoteKind.Warning);
        }

        void Say(string text, ReturnNoteKind kind = ReturnNoteKind.Info)
        {
            _actionNote = text;
            _actionKind = kind;
            _actionNoteUntil = Time.realtimeSinceStartup + NoteSeconds;
            _dirty = true;
            ShowNote(Time.realtimeSinceStartup);
        }

        // ---- the list: choosing a place is "use for this rocket" ----

        void OnListChanged(int index)
        {
            try
            {
                ReturnDropdownModel dd = _dropdown;
                if (dd == null || index < 0 || index >= dd.Places.Count)
                    return;
                if (!PlaceReads.Vessel(out string body, out _, out _, out string guid, out string reason))
                {
                    Say("No active vessel: " + reason + ".", ReturnNoteKind.Warning);
                    return;
                }
                ReturnPlace place = dd.Places[index];
                if (place == null)
                {
                    if (ReturnPlaces.ClearChoice(guid))
                        Say("This rocket has no return point any more.");
                    _dirty = true;
                    return;
                }
                string refusal = ReturnPlacesModel.ChooseRefusal(place, body);
                if (refusal != null)
                {
                    ReturnPlaces.Log("choose refused: " + refusal);
                    Say(refusal, ReturnNoteKind.Warning);
                    return;
                }
                if (ReturnPlaces.Choose(guid, place.Id))
                    Say("'" + place.Name + "' is the return point of this rocket.");
                _dirty = true;
            }
            catch (Exception e)
            {
                ReturnPlaces.Warn("choose failed: " + e.GetType().Name + ": " + e.Message);
                _dirty = true;
            }
        }

        // ---- the ways to get a place ----

        void OnHere()
        {
            if (!PlaceReads.Vessel(out string body, out double lat, out double lon, out _, out string reason))
            {
                Say("No vessel position: " + reason + ".", ReturnNoteKind.Warning);
                return;
            }
            ReturnPlaces.Log("here: " + body + " latitude " + lat.ToString("0.00000", CultureInfo.InvariantCulture)
                + " longitude " + lon.ToString("0.00000", CultureInfo.InvariantCulture));
            AddPlace(PlaceKind.Captured, body, lat, lon, null);
        }

        // The typed place: the vessel's body, the two fields, the optional name (empty = an automatic name).
        void AddTyped()
        {
            if (!PlaceReads.Vessel(out string body, out _, out _, out _, out string reason))
            {
                Say("A typed place needs the rocket's body: " + reason + ".", ReturnNoteKind.Warning);
                return;
            }
            double lat = Latitude.Input.value;
            double lon = Longitude.Input.value;   // not normalised: out of -180..180 is refused as BadLongitude
            if (AddPlace(PlaceKind.Typed, body, lat, lon, NameField.Input.value))
                CloseEdit();
        }

        // Validates, adds, chooses for this rocket when the place is on its body, and says what happened.
        // True when the place was added.
        bool AddPlace(PlaceKind kind, string body, double lat, double lon, string name)
        {
            try
            {
                PlaceStore store = ReturnPlaces.Store;
                PlaceReads.Vessel(out string vesselBody, out _, out _, out string guid, out _);
                var names = new List<string>();
                foreach (ReturnPlace p in store.All)
                    names.Add(p.Name);
                string n = string.IsNullOrWhiteSpace(name) ? ReturnPlacesModel.AutoName(kind, body, names) : name;

                double? terrain = null;
                if (PlaceRules.SameBody(body, vesselBody) && PlaceReads.TerrainHeight(body, lat, lon, out double h, out _))
                    terrain = h;

                PlaceVerdict verdict = PlaceRules.Validate(n, body, lat, lon, vesselBody, terrain, names);
                if (!PlaceRules.CanSave(verdict))
                {
                    string why = PlaceRules.Describe(verdict & PlaceRules.SaveBlockers);
                    ReturnPlaces.Warn("not added: " + why);
                    Say("Not added: " + why + ".", ReturnNoteKind.Warning);
                    return false;
                }
                ReturnPlace added = ReturnPlaces.Add(ReturnPlace.Create(n, kind, body, lat, lon), out string error);
                if (added == null)
                {
                    Say("Not added: " + error + ".", ReturnNoteKind.Warning);
                    return false;
                }
                bool chosen = guid != null && PlaceRules.CanChoose(verdict) && ReturnPlaces.Choose(guid, added.Id);
                Say(ReturnPlacesModel.AddedNote(added, chosen, vesselBody, terrain),
                    ReturnPlacesModel.HasSeaWarning(added, terrain) ? ReturnNoteKind.Warning : ReturnNoteKind.Info);
                return true;
            }
            catch (Exception e)
            {
                ReturnPlaces.Warn("add failed: " + e.GetType().Name + ": " + e.Message);
                Say("The place could not be added: " + e.Message, ReturnNoteKind.Warning);
                return false;
            }
        }

        // ---- picks (map and flight view) ----

        void OnPickMap()
        {
            if (_mapPending || ReturnPlaces.Map.Waiting)
            {
                CancelMapPick("cancelled from the button");
                return;
            }
            if (ReturnPlaces.View.Waiting)
                ReturnPlaces.View.Cancel();
            bool available = false;
            try { available = ReduxPlacement.Available; }
            catch (Exception) { }
            if (!available)
            {
                Say("Map picking is not available in this game version.", ReturnNoteKind.Warning);
                return;
            }
            _actionNote = null;
            PlaceReads.Vessel(out _, out _, out _, out _pickGuid, out _);
            // Redux's placement works in the map: from the flight view, bring the map up first (as the Land tab does).
            if (PlaceReads.State() == GameState.FlightView)
            {
                if (PlaceReads.OpenMap(out _))
                {
                    _mapPending = true;
                    _mapDeadline = Time.realtimeSinceStartup + MapOpenTimeout;
                    UpdatePickButtons();
                    return;
                }
                Say("Open the map (M), then click the body.");
            }
            StartMapPick();
        }

        void StartMapPick()
        {
            _mapPending = false;
            ReturnPlaces.Map.Begin((body, lat, lon) => OnPicked("map", body, lat, lon), reason => OnPickFailed("map", reason));
            UpdatePickButtons();
        }

        void TickMapPending(float now)
        {
            if (!_mapPending)
                return;
            PlaceReads.Vessel(out _, out _, out _, out string guid, out _);
            GameState? state = PlaceReads.State();
            if (guid != _pickGuid)
                CancelMapPick("vessel changed");
            else if (state != GameState.FlightView && state != GameState.Map3DView)
                CancelMapPick("left flight and map view");
            else if (state == GameState.Map3DView)
                StartMapPick();
            else if (now > _mapDeadline)
            {
                ReturnPlaces.Log("the map view did not open, starting the map pick anyway.");
                Say("Open the map (M), then click the body.");
                StartMapPick();
            }
        }

        void CancelMapPick(string reason)
        {
            bool was = _mapPending || ReturnPlaces.Map.Waiting;
            _mapPending = false;
            ReturnPlaces.Map.Cancel();
            if (was)
                ReturnPlaces.Log("map pick cancelled (" + reason + ").");
            UpdatePickButtons();
        }

        void OnPickView()
        {
            if (ReturnPlaces.View.Waiting)
            {
                ReturnPlaces.View.Cancel();
                UpdatePickButtons();
                return;
            }
            if (_mapPending || ReturnPlaces.Map.Waiting)
                CancelMapPick("another pick started");
            GameState? state = PlaceReads.State();
            if (state != null && state != GameState.FlightView)
            {
                Say("Pick in view works in the flight view: close the map first.", ReturnNoteKind.Warning);
                return;
            }
            if (!PlaceReads.Vessel(out _, out _, out _, out _, out string reason))
            {
                Say("Picking in the view needs an active vessel: " + reason + ".", ReturnNoteKind.Warning);
                return;
            }
            _actionNote = null;
            ViewPlacePicker.IsOverModUi = IsOverWindow;
            ReturnPlaces.View.Begin((body, lat, lon) => OnPicked("view", body, lat, lon), r => OnPickFailed("view", r));
            UpdatePickButtons();
        }

        void OnPicked(string via, string body, double lat, double rawLon)
        {
            try
            {
                double lon = PlaceGeometry.NormalizeLongitude(rawLon);
                ReturnPlaces.Log(string.Format(CultureInfo.InvariantCulture, "{0} pick: {1}, latitude {2:0.00000}, longitude {3:0.00000}", via, body, lat, lon));
                if (string.IsNullOrWhiteSpace(body) || double.IsNaN(lat) || double.IsInfinity(lat) || double.IsNaN(lon))
                {
                    Say("The " + via + " pick gave an unusable position: ignored.", ReturnNoteKind.Warning);
                    return;
                }
                AddPlace(PlaceKind.Picked, body, lat, lon, null);
            }
            finally
            {
                _dirty = true;
                UpdatePickButtons();
            }
        }

        void OnPickFailed(string via, string reason)
        {
            if (reason == "cancelled")
                ReturnPlaces.Log(via + " pick cancelled.");
            else
            {
                ReturnPlaces.Warn(via + " pick failed: " + reason);
                Say(reason, ReturnNoteKind.Warning);
            }
            _dirty = true;
            UpdatePickButtons();
        }

        void UpdatePickButtons()
        {
            string map = _mapPending ? MapOpeningText : ReturnPlaces.Map.Waiting ? MapWaitingText : PickMapText;
            string view = ReturnPlaces.View.Waiting ? ViewWaitingText : PickViewText;
            if (PickMap.Text != map)
                PickMap.Text = map;
            if (PickView.Text != view)
                PickView.Text = view;
        }

        // True when a screen point (Input.mousePosition, origin bottom-left) is over the mod's own window: a click
        // there must not pick the ground behind it. Any failure answers false (the pick then accepts the click).
        bool IsOverWindow(Vector2 screen)
        {
            try
            {
                IPanel p = panel;
                if (p == null)
                    return false;
                VisualElement root = this;
                for (VisualElement e = parent; e != null; e = e.parent)
                    if (e.ClassListContains("ssa-app"))
                        root = e;
                Vector2 at = RuntimePanelUtils.ScreenToPanel(p, new Vector2(screen.x, Screen.height - screen.y));
                VisualElement hit = p.Pick(at);
                return hit != null && (hit == root || root.Contains(hit));
            }
            catch (Exception)
            {
                return false;
            }
        }

        // ---- the edit panel (Coordinates: add by typing; Rename) and Delete ----

        void ToggleEdit(EditMode mode)
        {
            if (_mode == mode)
            {
                CloseEdit();
                return;
            }
            _mode = mode;
            if (mode == EditMode.Rename)
            {
                if (_chosen == null || _chosen.BuiltIn)
                {
                    _mode = EditMode.None;
                    return;
                }
                NameField.Input.SetValueWithoutNotify(_chosen.Name);
            }
            else
            {
                NameField.Input.SetValueWithoutNotify("");
            }
            ShowEdit();
        }

        void CloseEdit()
        {
            _mode = EditMode.None;
            ShowEdit();
        }

        void ShowEdit()
        {
            EditPanel.style.display = _mode == EditMode.None ? DisplayStyle.None : DisplayStyle.Flex;
            CoordinateFields.style.display = _mode == EditMode.Add ? DisplayStyle.Flex : DisplayStyle.None;
            Confirm.Text = _mode == EditMode.Rename ? "Rename" : "Add";
            Coordinates.EnableInClassList(OnClass, _mode == EditMode.Add);
            Rename.EnableInClassList(OnClass, _mode == EditMode.Rename);
        }

        void OnConfirm()
        {
            try
            {
                if (_mode == EditMode.Add)
                {
                    AddTyped();
                }
                else if (_mode == EditMode.Rename && _chosen != null)
                {
                    string oldName = _chosen.Name;
                    if (ReturnPlaces.Rename(_chosen.Id, NameField.Input.value, out string error))
                    {
                        Say("'" + oldName + "' is now '" + PlaceRules.CleanName(NameField.Input.value) + "'.");
                        CloseEdit();
                    }
                    else
                    {
                        Say("Not renamed: " + error + ".", ReturnNoteKind.Warning);
                    }
                }
            }
            catch (Exception e)
            {
                ReturnPlaces.Warn("edit failed: " + e.GetType().Name + ": " + e.Message);
                Say("The change failed: " + e.Message, ReturnNoteKind.Warning);
            }
        }

        // Two presses, a few seconds apart: no dialog, no accidental delete.
        void OnDelete()
        {
            ReturnPlace place = _chosen;
            if (place == null || place.BuiltIn)
                return;
            if (_deleteArmedUntil < 0)
            {
                _deleteArmedUntil = Time.realtimeSinceStartup + DeleteArmSeconds;
                Delete.Text = DeleteConfirmText;
                Say("Press Delete again to remove '" + place.Name + "' for every rocket.");
                return;
            }
            DisarmDelete();
            if (ReturnPlaces.Remove(place.Id, out string error))
                Say("Deleted '" + place.Name + "'; the rockets that aimed at it have no return point any more.");
            else
                Say("Not deleted: " + error + ".", ReturnNoteKind.Warning);
            _dirty = true;
        }

        void DisarmDelete()
        {
            _deleteArmedUntil = -1f;
            if (Delete.Text != DeleteText)
                Delete.Text = DeleteText;
        }
    }
}
