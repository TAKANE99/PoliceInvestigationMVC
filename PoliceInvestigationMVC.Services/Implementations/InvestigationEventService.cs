using PoliceInvestigationMVC.Models;

namespace PoliceInvestigationMVC.Services.Implementations
{
    public class InvestigationEventService
    {
        public event EventHandler<Investigation>? InvestigationCreated;

        public void NotifyInvestigationCreated(Investigation investigation)
        {
            InvestigationCreated?.Invoke(this, investigation);
        }
    }
}
