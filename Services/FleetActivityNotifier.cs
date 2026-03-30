using System;

namespace FleetManager.Services
{
    /// <summary>
    /// Signale les changements de données qui impactent la barre « activité récente » (pleins, entretiens, etc.).
    /// </summary>
    public sealed class FleetActivityNotifier
    {
        public event EventHandler? FleetActivityChanged;

        public void NotifyFleetActivityChanged()
        {
            FleetActivityChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
