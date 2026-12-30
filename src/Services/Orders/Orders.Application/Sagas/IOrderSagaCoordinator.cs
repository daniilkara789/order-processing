using System.Threading;
using System.Threading.Tasks;

using Orders.Domain.Entities;

namespace Orders.Application.Sagas
{
    /// <summary>
    /// Starts and cancels the processing of an order. The caller saves the changes
    /// </summary>
    public interface IOrderSagaCoordinator
    {
        public void Start(Order order);

        public Task CancelAsync(Order order, CancellationToken cancellationToken);
    }
}
