using UnityEngine;

namespace Lifeline
{
    public sealed class DawnPanel : MonoBehaviour
    {
        private readonly ICopilot copilot = new CachedCopilot();
        private readonly PanelInput input = new PanelInput();
        private readonly Habitat[] starts = new Habitat[2];
        private readonly string[] choices = new string[4];
        private Transform head;
        private TextMesh panel;
        private Habitat habitat;
        private int cursor;
        private bool running;
        private float elapsed;

        private void Start()
        {
            var camera = new GameObject("Viewer").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.02f, .05f, .1f);
            head = camera.transform;
            panel = new GameObject("Mission control").AddComponent<TextMesh>();
            panel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            panel.GetComponent<MeshRenderer>().sharedMaterial = panel.font.material;
            panel.anchor = TextAnchor.MiddleCenter;
            panel.alignment = TextAlignment.Center;
            panel.fontSize = 64;
            panel.characterSize = .007f;
            panel.color = new Color(.65f, .95f, 1);
            panel.transform.position = Vector3.forward * 2;
            ResetFlight();
        }

        private void ResetFlight()
        {
            running = false;
            elapsed = 0;
            cursor = 0;
            habitat = new Habitat();
            var plans = copilot.Propose(habitat.Copy());
            Preview(0, plans.first);
            Preview(1, plans.second);
            Render();
        }

        private void Preview(int index, Plan plan)
        {
            if (!plan.TryPreview(habitat, out starts[index], out var result))
            {
                choices[index] = "Rejected by simulation";
                return;
            }
            choices[index] = plan.tradeoff + "   /   " + result.Crew + " survive";
        }

        private void Update()
        {
            input.Read(head, out int step, out bool select);
            if (running)
            {
                if (habitat.Finished)
                {
                    if (select) ResetFlight();
                    return;
                }
                elapsed += Time.deltaTime * 12;
                if (elapsed < 1) return;
                while (elapsed >= 1 && !habitat.Finished)
                {
                    habitat.Tick();
                    elapsed--;
                }
                Render();
                return;
            }

            if (step == 0 && !select) return;
            cursor = (cursor + step + choices.Length) % choices.Length;
            if (select)
            {
                if (cursor < 2 && starts[cursor] != null) habitat = starts[cursor].Copy();
                if (cursor == 2) habitat.TryApply(new Command(ActionType.ToggleOperatingMode, Module.Relay));
                if (cursor == 3) running = true;
            }
            Render();
        }

        private void Render()
        {
            int left = Habitat.Dawn - habitat.Seconds;
            string text = $"L I F E L I N E      /      DAWN  {left / 60:00}:{left % 60:00}\n" +
                $"CREW  {habitat.Crew}     POWER  {habitat.Power * 100 / Habitat.Capacity}%     " +
                $"O2  {habitat.Oxygen}     HEAT  {habitat.Heat}\n\n";
            for (int i = 0; i < 6; i++)
            {
                var m = (Module)i;
                string status = habitat.Standby(m) ? "idle" : habitat.Allocation(m).ToString();
                text += $"{m}  [{habitat.Dock(m)}]  {status}" + (i % 3 == 2 ? "\n" : "       ");
            }
            text += $"Bus  {habitat.Draw}/8     /     Docks 0-3 double support efficiency\n\n";
            if (habitat.Finished)
                text += $"Survival  {habitat.Score}/100\n{habitat.Debrief}\nTrigger to retry";
            else if (running)
                text += "Simulating at 12x";
            else
            {
                text += copilot.Source + "     /     Load a plan or run current settings\n";
                choices[2] = "Toggle relay standby";
                var preview = habitat.Copy();
                while (!preview.Finished) preview.Tick();
                choices[3] = $"Run current settings   /   {preview.Crew} survive";
                for (int i = 0; i < choices.Length; i++)
                    text += (cursor == i ? ">  " : "   ") + choices[i] + "\n";
                text += "\nStick up/down    /    Trigger to select";
            }
            panel.text = text;
        }
    }
}
