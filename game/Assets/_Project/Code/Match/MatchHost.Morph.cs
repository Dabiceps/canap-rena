using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Match
{
    /// <summary>The body of a metamorphosed player is shown at its size (the Giant): the agent's transform carries the model.</summary>
    public sealed partial class MatchHost
    {
        void LateUpdate()
        {
            for (int i = 0; i < players.Length; i++)
            {
                var agent = players[i];
                if (agent == null || agent.Simulation == null) continue;
                float target = agent.Simulation.MorphScale;
                float now = agent.transform.localScale.x;
                if (Mathf.Approximately(now, target)) continue;
                agent.transform.localScale = Vector3.one * Mathf.MoveTowards(now, target, 3f * Time.deltaTime);
            }
        }
    }
}
