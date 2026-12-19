using System;
using System.Linq;
using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Starts and stops RunSession, forwards step commands and displays progress, errors and active blocks
    /// in the panel.
    /// </summary>
    public partial class CodecraftBlockEditor
    {
        public void Stop()
        {
            Runner?.Dispose();
            Runner = null;
            if (ObjectInterface)
                ObjectInterface.ClearSpeech();
            RefreshRunIcon();
            Status("Stopped · all pending actions cancelled");
        }

        public void Run()
        {
            var log = PanelView ? PanelView.debugWindow : null;
            try
            {
                if (log) log.Clear();
                Settings = CodecraftSettings.Require();
                Stop();
                Runner = new RunSession(Session.Document, Session.Catalog, ObjectInterface.Host, Extensions,
                    options: Settings.CreateRunOptions(), game: Session.Game);
                if (log) log.Watch(Runner, Session.Catalog);
                RefreshRunIcon();
                Status("Running a snapshot · edits apply on the next run");
            }
            catch (Exception e)
            {
                if (log) log.Error(ObjectInterface.targetObject ? ObjectInterface.targetObject.name : "null", e.Message);
                Status(e.Message, true);
            }
        }

        public void ResetTarget()
        {
            Stop();
            ObjectInterface.ResetTarget();
        }

        void RefreshExecutionStatus()
        {
            RefreshRunIcon();
            if (!runState)
                return;
            var error = Runner?.Fibers.FirstOrDefault(flow => flow.error != null)?.error;
            if (error != null)
                runState.text = BlockPresentation.Chrome("ERROR") + "\n" + error;
            else if (Runner == null)
                runState.text = BlockPresentation.Chrome("READY TO RUN");
            else if (Runner.Paused)
                runState.text = BlockPresentation.Chrome("PAUSED");
            else if (Runner.Running)
                runState.text = BlockPresentation.Chrome("RUNNING") + "  ·  " + Runner.Fibers.Count(flow => !flow.done) + " " + BlockPresentation.Chrome("flows");
            else
                runState.text = BlockPresentation.Chrome("FINISHED");
        }

        void UpdateExecutionHighlights()
        {
            if (Runner == null)
                return;
            foreach (var entry in renderer.Views)
            {
                bool running = Runner.Running && Runner.Fibers.Any(flow => !flow.done && flow.blockId == entry.Key);
                bool failed = Runner.Fibers.Any(flow => flow.error != null && flow.blockId == entry.Key);
                var node = Session.Document.Get(entry.Key);
                var color = BlockColor(Session.Catalog[node.type], node.disabled);
                if (failed)
                    color = CurrentTheme.states.errorColor;
                else if (running)
                    color = Color.Lerp(color, CurrentTheme.states.runningColor, CurrentTheme.states.runningBlend);
                if (entry.Value.shape.color != color)
                    entry.Value.shape.color = color;
            }
        }

        public void StepOnce()
        {
            if (Runner == null || !Runner.Running)
                Run();
            Runner?.Step();
            RefreshRunIcon();
        }

        public void ToggleRun()
        {
            if (Runner != null && Runner.Running)
                Runner.Paused = !Runner.Paused;
            else
                Run();
            RefreshRunIcon();
        }

        void RefreshRunIcon()
        {
            if (!PanelView || !PanelView.runIcon)
                return;
            bool playing = Runner != null && Runner.Running && !Runner.Paused;
            PanelView.runIcon.overrideSprite = playing ? PanelView.pauseSprite : null;
        }
    }
}
