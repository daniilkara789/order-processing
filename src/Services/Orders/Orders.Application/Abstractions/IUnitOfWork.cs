using System.Threading;
using System.Threading.Tasks;

namespace Orders.Application.Abstractions
{
    public interface IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken cancellationToken);
    }
}
