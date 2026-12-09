using PoliceInvestigationMVC.Exceptions;

namespace PoliceInvestigationMVC.Exceptions
{
    public class InvestigationException : Exception
    {
        public InvestigationException(string message): base(message)
        {
        }
    }
}
