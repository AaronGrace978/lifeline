using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using static Lifeline.ConsoleSurface;

namespace Lifeline
{
    public sealed class DawnPanel : MonoBehaviour
    {
        private readonly PanelInput input = new PanelInput();
        private Camera viewer;
        private Transform station;
        private HabitatBoard board;
        private FlightEffects effects;
        private Instruments displays;
        private ConsoleSurface[] surfaces;
        private Mission mission;
        private ConsoleSurface pointer;
        private RawImage ghost;
        private Image dot;
        private bool grabbing;
        private bool centered;
        private float elapsed;
        private string network = "";
        private CancellationTokenSource request;
        private Task<ICopilot> pending;

        private void Start()
        {
            viewer = Camera.main;
            station = new GameObject("Mission control").transform;
            effects = new FlightEffects(station);
            board = new HabitatBoard(station, Edit);
            displays = new Instruments(station, Stage, Commit, ResetDraft, ChangeScenario);
            surfaces = new[] { board.Surface, displays.Telemetry, displays.Crew, displays.Copilot, displays.Timeline };
            pointer = new ConsoleSurface(station, "Controller reticle", 0, 0, 1, 128, 128, backing: false);
            ghost = pointer.Art("Scrubber", 4, 20, 120, 88);
            ghost.enabled = false;
            pointer.Box(52, 52, 24, 24, Ink);
            dot = pointer.Box(56, 56, 16, 16, White);
            Open(Crisis.Dawn);
        }

        private void Open(Crisis scenario)
        {
            elapsed = 0;
            mission = new Mission(scenario);
            StopRequest();
#if UNITY_EDITOR || UNITY_STANDALONE
            string key = System.Environment.GetEnvironmentVariable("OPENAI_API_KEY");
            if (!string.IsNullOrWhiteSpace(key))
            {
                network = "Checking live plans...";
                request = new CancellationTokenSource();
                pending = LiveCopilot.FetchAsync(mission.Board.Copy(), key, request.Token);
            }
#endif
            board.Selected = Module.Scrubber;
            Refresh();
        }

        private void StopRequest()
        {
            network = "";
            pending = null;
            request?.Cancel();
            request?.Dispose();
            request = null;
        }

        private void ChangeScenario() =>
            Open(mission.Board.Scenario == Crisis.Dawn ? Crisis.Whiteout : Crisis.Dawn);

        private void ResetDraft()
        {
            if (mission.Board.Finished) Open(mission.Board.Scenario);
            else Stage(-1);
        }

        private void Stage(int index)
        {
            mission.Stage(index);
            board.Selected = Module.Scrubber;
            Refresh();
        }

        private void Edit(Command command)
        {
            string rejection = mission.Edit(command);
            Refresh();
            board.Hint(rejection ?? "Draft updated    /    Forecast recalculated", rejection == null ? Mint : Red);
            input.Pulse(rejection == null ? .18f : .65f);
        }

        private void Commit()
        {
            if (mission.Board.Finished) { ResetDraft(); return; }
            mission.Commit();
            Refresh();
        }

        private void Refresh()
        {
            if (pending != null && (mission.Edited || mission.Running)) StopRequest();
            displays.Draw(mission, network);
            board.Draw(mission);
            var h = mission.Board;
            if (!mission.Running)
                board.Hint("Aim or use stick   /   Trigger selects   /   Hold and drag to move", White);
            else if (h.Finished)
                board.Hint($"SURVIVAL   {h.Score}/100     /     {h.Crew} of 6 crew returned", h.Crew > 0 ? Mint : Red);
            else if (h.Storm || h.Blackout != 0 || h.Oxygen < 90 || h.Heat < 90)
                board.Hint(h.Storm ? "DUST STORM    /    MAIN LINES DOWN" : "ALARM    /    LOW RESERVES", Red);
            else board.Hint("Flight locked   /   Monitoring life support", Mint);
        }

        private void Update()
        {
            input.Read(viewer);
            if (pending != null && pending.IsCompleted && !grabbing && !input.Pressed)
            {
                if (pending.Status == TaskStatus.RanToCompletion) mission.Offer(pending.Result);
                StopRequest();
                Refresh();
            }
            if (!centered || input.Recenter)
            {
                station.position = viewer.transform.position;
                station.rotation = Quaternion.Euler(0, viewer.transform.eulerAngles.y, 0);
                centered = true;
            }
            if (!viewer.stereoEnabled)
                viewer.fieldOfView = Mathf.Max(51, 2 * Mathf.Atan(.87f / viewer.aspect) * Mathf.Rad2Deg);

            if (mission.Running && !mission.Board.Finished)
            {
                elapsed += Time.deltaTime * 12;
                if (elapsed >= 1)
                {
                    while (elapsed >= 1 && !mission.Board.Finished)
                    {
                        mission.Tick();
                        elapsed--;
                    }
                    Refresh();
                }
            }
            Interact();
            effects.Update(mission);
        }

        private void Interact()
        {
            var ray = input.Aim;
            var point = ray.GetPoint(1.7f);
            Key hover = null;
            foreach (var surface in surfaces)
                if (surface.Hit(ray, out var hit, out hover)) { point = hit; break; }

            pointer.Root.position = point - ray.direction * .06f;
            pointer.Root.rotation = Quaternion.LookRotation(viewer.transform.forward, viewer.transform.up);
            dot.color = hover == null ? Muted : White;

            if (grabbing && input.Cancel)
            {
                grabbing = false;
                Refresh();
            }
            else if (grabbing)
            {
                int dock = hover?.Dock ?? -1;
                var move = new Command(ActionType.MoveModule, board.Selected, dock);
                bool origin = mission.Board.Dock(board.Selected) == dock;
                string error = mission.Board.Rejection(move);
                dot.color = origin ? White : error == null ? Mint : Red;
                ghost.color = new Color(dot.color.r, dot.color.g, dot.color.b, .8f);
                board.Hint(origin ? "Selected    /    Drag to move or release to inspect"
                    : error ?? $"Release to snap {board.Selected} to dock {dock}", dot.color);
                if (input.Released)
                {
                    grabbing = false;
                    if (origin) Refresh();
                    else Edit(move);
                }
            }
            else if (input.Pressed && hover != null)
            {
                if (hover.Dock < 0) hover.Select();
                else if (mission.Board.At(hover.Dock) is Module module)
                {
                    board.Selected = module;
                    grabbing = true;
                    ghost.texture = board.SelectedIcon;
                    input.Pulse(.2f);
                    Refresh();
                }
                else board.Hint("Hold a module first, then drag it here", Amber);
            }
            ghost.enabled = grabbing;
            foreach (var surface in surfaces) surface.Highlight(grabbing ? null : hover);
            if (grabbing && hover != null && hover.Dock >= 0) hover.Face.color = Color.Lerp(Ink, dot.color, .5f);
        }

        private void OnApplicationFocus(bool focus)
        {
            if (focus || mission == null) return;
            grabbing = false;
            centered = false;
            Refresh();
        }

        private void OnDestroy()
        {
            StopRequest();
            effects?.Dispose();
            if (station != null) Destroy(station.gameObject);
        }
    }
}
