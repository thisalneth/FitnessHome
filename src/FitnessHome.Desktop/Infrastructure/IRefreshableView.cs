using System.Threading;
using System.Threading.Tasks;

namespace fitness_home.Infrastructure
{
    public interface IRefreshableView
    {
        Task RefreshDataAsync(CancellationToken ct = default);
    }

    public sealed class FitnessHomeApplicationContext : System.Windows.Forms.ApplicationContext
    {
        public FitnessHomeApplicationContext() { }
    }
}
